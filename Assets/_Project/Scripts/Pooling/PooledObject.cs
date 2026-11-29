using UnityEngine;

namespace SquadRush.Pooling
{
    /// <summary>
    /// Added automatically by <see cref="ObjectPooler"/> to every pooled instance.
    /// Remembers the source prefab and caches IPoolable callbacks (no GetComponent per spawn).
    /// Do not add this manually.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PooledObject : MonoBehaviour
    {
        public GameObject SourcePrefab { get; private set; }
        public bool IsInPool { get; internal set; }

        private IPoolable[] _poolables;

        internal void Init(GameObject sourcePrefab)
        {
            SourcePrefab = sourcePrefab;
            _poolables = GetComponentsInChildren<IPoolable>(true);
        }

        internal void NotifySpawned()
        {
            for (int i = 0; i < _poolables.Length; i++) _poolables[i].OnSpawnedFromPool();
        }

        internal void NotifyReturned()
        {
            for (int i = 0; i < _poolables.Length; i++) _poolables[i].OnReturnedToPool();
        }

        /// <summary>Convenience: return this object to its pool.</summary>
        public void ReturnToPool()
        {
            if (ObjectPooler.Instance != null) ObjectPooler.Instance.Despawn(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
