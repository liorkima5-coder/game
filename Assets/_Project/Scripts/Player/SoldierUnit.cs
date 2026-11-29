using UnityEngine;
using SquadRush.Pooling;

namespace SquadRush.Player
{
    /// <summary>
    /// A single squad member. Has NO Update(): <see cref="SquadController"/> ticks all units
    /// in one loop (35 Update calls → 1), which is measurably cheaper on mid-range phones.
    /// Phase 2: HeavyUnit will derive from this with unitValue = 10.
    /// </summary>
    [DisallowMultipleComponent]
    public class SoldierUnit : MonoBehaviour, IPoolable
    {
        [Tooltip("Where bullets spawn. Defaults to this transform.")]
        [SerializeField] private Transform muzzle;

        [Tooltip("How many 'normal soldiers' this unit is worth (Heavy/Tank = 10 in Phase 2).")]
        [SerializeField, Min(1)] private int unitValue = 1;

        [Tooltip("Scale the unit pops in from when it joins the squad.")]
        [SerializeField, Range(0f, 1f)] private float spawnScale = 0.2f;

        public int UnitValue => unitValue;
        public Vector3 SlotLocalPosition { get; private set; }
        public Vector3 MuzzlePosition => _muzzle.position;
        public bool InSquad { get; private set; }

        private Transform _t;
        private Transform _muzzle;
        private Vector3 _baseScale;
        private float _fireCooldown;

        protected virtual void Awake()
        {
            _t = transform;
            _muzzle = muzzle != null ? muzzle : _t;
            _baseScale = _t.localScale;
        }

        /// <summary>Attach to the squad's formation root and start flying toward the slot.</summary>
        public void JoinSquad(Transform formationRoot, Vector3 spawnLocalPosition, float initialFireCooldown)
        {
            _t.SetParent(formationRoot, false);
            _t.localPosition = spawnLocalPosition;
            _t.localRotation = Quaternion.identity;
            _t.localScale = _baseScale * spawnScale;

            SlotLocalPosition = spawnLocalPosition;
            _fireCooldown = initialFireCooldown;
            InSquad = true;
        }

        public void SetSlot(Vector3 slotLocalPosition) => SlotLocalPosition = slotLocalPosition;

        /// <param name="lerpFactor">Frame-rate independent factor computed once by the squad.</param>
        public void TickMovement(float lerpFactor)
        {
            _t.localPosition = Vector3.LerpUnclamped(_t.localPosition, SlotLocalPosition, lerpFactor);
            _t.localScale = Vector3.LerpUnclamped(_t.localScale, _baseScale, lerpFactor);
        }

        /// <summary>Returns true when this unit should fire this frame (max one shot per frame).</summary>
        public bool TickFire(float deltaTime, float fireInterval)
        {
            _fireCooldown -= deltaTime;
            if (_fireCooldown > 0f) return false;

            _fireCooldown += fireInterval;
            if (_fireCooldown < 0f) _fireCooldown = 0f; // don't "bank" shots after a hitch
            return true;
        }

        public virtual void OnSpawnedFromPool() { }

        public virtual void OnReturnedToPool()
        {
            InSquad = false;
            if (_t != null) _t.localScale = _baseScale;
        }
    }
}
