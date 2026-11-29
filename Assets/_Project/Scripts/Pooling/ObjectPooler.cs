using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquadRush.Pooling
{
    /// <summary>
    /// Generic prefab-keyed object pool. All Instantiate() calls happen in Awake (prewarm).
    /// During gameplay, Spawn/Despawn only toggle SetActive and reposition — zero GC.
    /// If a pool runs dry and growth is allowed, it instantiates and logs a warning so you
    /// can raise the prewarm count (watch the Console while play-testing).
    /// </summary>
    [DefaultExecutionOrder(-900)]
    [DisallowMultipleComponent]
    public sealed class ObjectPooler : MonoBehaviour
    {
        [Serializable]
        public struct PoolConfig
        {
            public GameObject prefab;
            [Min(1)] public int prewarmCount;
        }

        public static ObjectPooler Instance { get; private set; }

        [SerializeField] private PoolConfig[] pools = Array.Empty<PoolConfig>();
        [Tooltip("If a pool is empty, instantiate a new instance (with a warning) instead of returning null.")]
        [SerializeField] private bool allowGrowth = true;

        private readonly Dictionary<GameObject, Stack<PooledObject>> _available =
            new Dictionary<GameObject, Stack<PooledObject>>(16);
        private readonly Dictionary<GameObject, Transform> _containers =
            new Dictionary<GameObject, Transform>(16);
        private readonly HashSet<PooledObject> _active = new HashSet<PooledObject>();
        private readonly List<PooledObject> _despawnBuffer = new List<PooledObject>(256);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            for (int i = 0; i < pools.Length; i++)
            {
                if (pools[i].prefab == null) continue;
                Prewarm(pools[i].prefab, pools[i].prewarmCount);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ───────────────────────── Public API ─────────────────────────

        /// <summary>Creates (or tops up) a pool. Call only during loading, never mid-gameplay.</summary>
        public void Prewarm(GameObject prefab, int count)
        {
            Stack<PooledObject> stack = GetOrCreatePool(prefab, count);
            int missing = count - stack.Count;
            for (int i = 0; i < missing; i++) stack.Push(CreateInstance(prefab));
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null) return null;

            if (!_available.TryGetValue(prefab, out Stack<PooledObject> stack))
            {
                Debug.LogWarning($"[ObjectPooler] '{prefab.name}' is not registered. Add it to the pools list to avoid runtime Instantiate.", this);
                stack = GetOrCreatePool(prefab, 8);
            }

            PooledObject po;
            if (stack.Count > 0)
            {
                po = stack.Pop();
            }
            else
            {
                if (!allowGrowth) return null;
                Debug.LogWarning($"[ObjectPooler] Pool '{prefab.name}' exhausted — growing. Increase its prewarm count.", this);
                po = CreateInstance(prefab);
            }

            Transform t = po.transform;
            if (parent != null) t.SetParent(parent, false);
            t.SetPositionAndRotation(position, rotation);

            po.IsInPool = false;
            _active.Add(po);
            po.gameObject.SetActive(true);
            po.NotifySpawned();
            return po.gameObject;
        }

        /// <summary>Typed spawn: pass the prefab's component, get the instance's component back.</summary>
        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
        {
            if (prefab == null) return null;
            GameObject go = Spawn(prefab.gameObject, position, rotation, parent);
            return go != null ? go.GetComponent<T>() : null;
        }

        public void Despawn(GameObject instance)
        {
            if (instance == null) return;

            if (!instance.TryGetComponent(out PooledObject po))
            {
                Debug.LogWarning($"[ObjectPooler] '{instance.name}' was not spawned by the pool. Destroying instead.", instance);
                Destroy(instance);
                return;
            }

            if (po.IsInPool) return; // double-despawn guard

            po.NotifyReturned();
            po.IsInPool = true;
            instance.SetActive(false);

            Transform container = _containers[po.SourcePrefab];
            if (instance.transform.parent != container) instance.transform.SetParent(container, false);

            _active.Remove(po);
            _available[po.SourcePrefab].Push(po);
        }

        /// <summary>Returns every active pooled object (level reset / scene cleanup).</summary>
        public void DespawnAll()
        {
            _despawnBuffer.Clear();
            foreach (PooledObject po in _active) _despawnBuffer.Add(po);
            for (int i = 0; i < _despawnBuffer.Count; i++) Despawn(_despawnBuffer[i].gameObject);
            _despawnBuffer.Clear();
        }

        public int ActiveCount => _active.Count;

        // ───────────────────────── Internals ─────────────────────────

        private Stack<PooledObject> GetOrCreatePool(GameObject prefab, int capacity)
        {
            if (_available.TryGetValue(prefab, out Stack<PooledObject> stack)) return stack;

            var container = new GameObject($"Pool_{prefab.name}").transform;
            container.SetParent(transform, false);
            _containers.Add(prefab, container);

            stack = new Stack<PooledObject>(Mathf.Max(capacity, 8));
            _available.Add(prefab, stack);
            return stack;
        }

        private PooledObject CreateInstance(GameObject prefab)
        {
            GameObject go = Instantiate(prefab, _containers[prefab]);
            go.name = prefab.name;
            go.SetActive(false);

            if (!go.TryGetComponent(out PooledObject po)) po = go.AddComponent<PooledObject>();
            po.Init(prefab);
            po.IsInPool = true;
            return po;
        }
    }
}
