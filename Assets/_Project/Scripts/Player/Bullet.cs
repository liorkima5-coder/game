using UnityEngine;
using SquadRush.Core;
using SquadRush.Pooling;

namespace SquadRush.Player
{
    /// <summary>
    /// Pooled projectile. No Rigidbody / Collider: it moves manually and uses a SphereCast
    /// along its path every frame, so it never tunnels through thin gates at high speed
    /// and costs far less than physics bodies.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Bullet : MonoBehaviour, IPoolable
    {
        [SerializeField, Min(0.01f)] private float radius = 0.12f;
        [Tooltip("Optional. Cleared on launch so it doesn't streak from its previous position.")]
        [SerializeField] private TrailRenderer trail;

        private Transform _t;
        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _remainingDistance;
        private int _hitMask;
        private bool _flying;

        private void Awake() => _t = transform;

        public void Launch(Vector3 direction, float speed, float damage, float range, LayerMask hitMask)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _remainingDistance = range;
            _hitMask = hitMask.value;
            _flying = true;

            if (trail != null) trail.Clear();
        }

        private void Update()
        {
            if (!_flying) return;

            float step = _speed * Time.deltaTime;
            if (step <= 0f) return; // paused

            Vector3 position = _t.position;

            if (Physics.SphereCast(position, radius, _direction, out RaycastHit hit, step, _hitMask,
                    QueryTriggerInteraction.Collide))
            {
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive) target.TakeDamage(_damage, hit.point);
                Despawn();
                return;
            }

            _t.position = position + _direction * step;
            _remainingDistance -= step;
            if (_remainingDistance <= 0f) Despawn();
        }

        private void Despawn()
        {
            _flying = false;
            if (ObjectPooler.Instance != null) ObjectPooler.Instance.Despawn(gameObject);
            else gameObject.SetActive(false);
        }

        public void OnSpawnedFromPool() { }

        public void OnReturnedToPool() => _flying = false;
    }
}
