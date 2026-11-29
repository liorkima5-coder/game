using System;
using System.Collections.Generic;
using UnityEngine;
using SquadRush.Core;
using SquadRush.Pooling;

namespace SquadRush.Player
{
    /// <summary>
    /// Owns the whole army: forward auto-run, one-thumb horizontal drag, sunflower-spiral
    /// formation, and centralized auto-fire for every unit (single Update loop).
    ///
    /// Hierarchy:
    ///   Squad (this, + kinematic Rigidbody)
    ///     └─ Formation (empty child; soldiers get parented here at runtime)
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class SquadController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SoldierUnit soldierPrefab;
        [SerializeField] private Bullet bulletPrefab;
        [Tooltip("Parent for soldiers. Defaults to this transform.")]
        [SerializeField] private Transform formationRoot;

        [Header("Squad")]
        [SerializeField, Min(1)] private int startingSoldiers = 5;
        [SerializeField, Min(1)] private int maxSoldiers = 500;

        [Header("Movement")]
        [SerializeField] private float forwardSpeed = 6f;
        [Tooltip("Half of the playable track width (track 8 wide → 4).")]
        [SerializeField] private float trackHalfWidth = 4f;
        [Tooltip("1 = dragging across the full screen width moves across the full track width.")]
        [SerializeField] private float dragSensitivity = 1.25f;
        [Tooltip("How snappily the squad follows the finger. Higher = tighter.")]
        [SerializeField] private float horizontalSharpness = 18f;
        [SerializeField] private float edgePadding = 0.25f;

        [Header("Formation (sunflower spiral)")]
        [Tooltip("Spiral density. Neighbour distance ≈ 1.7 × this value.")]
        [SerializeField] private float spiralSpacing = 0.33f;
        [Tooltip("Squash the formation along Z (<1 = wider than deep).")]
        [SerializeField, Range(0.4f, 1.5f)] private float depthScale = 0.85f;
        [SerializeField] private float formationSharpness = 10f;

        [Header("Weapon (temporary — replaced by WeaponDataSO in Phase 2)")]
        [Tooltip("Shots per second, per unit.")]
        [SerializeField] private float fireRate = 3f;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float bulletSpeed = 30f;
        [SerializeField] private float range = 24f;
        [Tooltip("Layers bullets can hit: Enemy, Gate, Barrel.")]
        [SerializeField] private LayerMask hitMask;

        [Header("Debug")]
        [Tooltip("Reaching this Z completes the level (0 = disabled). Replaced by the level finish in Phase 3.")]
        [SerializeField] private float debugFinishZ = 250f;
        [SerializeField] private bool drawGizmos = true;

        /// <summary>Raised with the new logical soldier count.</summary>
        public event Action<int> SoldierCountChanged;

        public int SoldierCount { get; private set; }
        public IReadOnlyList<SoldierUnit> Units => _units;
        public float FormationRadius { get; private set; }
        public bool IsRunning => _running;

        private const float GoldenAngle = 2.39996323f; // radians (137.5°)

        private readonly List<SoldierUnit> _units = new List<SoldierUnit>(64);
        private Transform _t;
        private Vector3 _startPosition;
        private float _targetX;
        private float _lastPointerX;
        private bool _dragging;
        private bool _running;

        // ───────────────────────── Unity lifecycle ─────────────────────────

        private void Awake()
        {
            _t = transform;
            if (formationRoot == null) formationRoot = _t;
            _startPosition = _t.position;
        }

        private void OnEnable() => GameManager.StateChanged += HandleStateChanged;
        private void OnDisable() => GameManager.StateChanged -= HandleStateChanged;

        private void Start()
        {
            // Scene without a GameManager: run immediately (handy for isolated testing).
            if (GameManager.Instance == null)
            {
                ResetSquad();
                _running = true;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_running)
            {
                ReadDragInput();
                MoveSquad(dt);
            }

            TickUnits(dt, _running);

            if (_running && debugFinishZ > 0f && _t.position.z >= debugFinishZ && GameManager.Instance != null)
                GameManager.Instance.CompleteLevel();
        }

        // ───────────────────────── State ─────────────────────────

        private void HandleStateChanged(GameState previous, GameState next)
        {
            switch (next)
            {
                case GameState.Home:
                    ResetSquad();
                    _running = false;
                    break;
                case GameState.Playing:
                    _running = true;
                    break;
                default: // Paused, Victory, Defeat
                    _running = false;
                    _dragging = false;
                    break;
            }
        }

        public void ResetSquad()
        {
            for (int i = _units.Count - 1; i >= 0; i--) DespawnUnit(_units[i]);
            _units.Clear();

            _t.position = _startPosition;
            _targetX = _startPosition.x;
            _dragging = false;

            SetSoldierCount(startingSoldiers);
        }

        // ───────────────────────── Input & movement ─────────────────────────

        private void ReadDragInput()
        {
            if (!PointerInput.IsPressed)
            {
                _dragging = false;
                return;
            }

            float pointerX = PointerInput.Position.x;
            if (!_dragging)
            {
                _dragging = true;
                _lastPointerX = pointerX;
                return;
            }

            // Incremental delta: when clamped at the edge, reversing the finger responds instantly.
            float deltaNormalized = (pointerX - _lastPointerX) / Mathf.Max(1, Screen.width);
            _targetX += deltaNormalized * (trackHalfWidth * 2f) * dragSensitivity;
            _lastPointerX = pointerX;
        }

        private void MoveSquad(float dt)
        {
            float limit = Mathf.Max(0f, trackHalfWidth - FormationRadius - edgePadding);
            _targetX = Mathf.Clamp(_targetX, -limit, limit);

            Vector3 p = _t.position;
            p.x = Mathf.Lerp(p.x, _targetX, 1f - Mathf.Exp(-horizontalSharpness * dt));
            p.z += forwardSpeed * dt;
            _t.position = p;
        }

        // ───────────────────────── Units, formation & firing ─────────────────────────

        private void TickUnits(float dt, bool allowFire)
        {
            float lerp = 1f - Mathf.Exp(-formationSharpness * dt);
            bool canFire = allowFire && bulletPrefab != null && ObjectPooler.Instance != null;
            float interval = 1f / Mathf.Max(0.01f, fireRate);

            for (int i = 0; i < _units.Count; i++)
            {
                SoldierUnit unit = _units[i];
                unit.TickMovement(lerp);
                if (canFire && unit.TickFire(dt, interval)) Fire(unit.MuzzlePosition);
            }
        }

        private void Fire(Vector3 muzzlePosition)
        {
            Bullet bullet = ObjectPooler.Instance.Spawn(bulletPrefab, muzzlePosition, Quaternion.identity);
            if (bullet != null) bullet.Launch(Vector3.forward, bulletSpeed, damage, range, hitMask);
        }

        private Vector3 GetSlot(int index)
        {
            if (index == 0) return Vector3.zero;
            float r = spiralSpacing * Mathf.Sqrt(index);
            float a = index * GoldenAngle;
            return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * depthScale);
        }

        private void RecalculateFormation()
        {
            for (int i = 0; i < _units.Count; i++) _units[i].SetSlot(GetSlot(i));

            FormationRadius = _units.Count > 1
                ? spiralSpacing * Mathf.Sqrt(_units.Count - 1) + spiralSpacing * 0.5f
                : spiralSpacing * 0.5f;
        }

        // ───────────────────────── Public squad API (used by gates/enemies later) ─────────────────────────

        public void AddSoldiers(int amount) => SetSoldierCount(SoldierCount + amount);
        public void RemoveSoldiers(int amount) => SetSoldierCount(SoldierCount - amount);

        /// <summary>Sets the logical count and spawns/despawns visible units to match.</summary>
        public void SetSoldierCount(int count)
        {
            count = Mathf.Clamp(count, 0, maxSoldiers);
            if (soldierPrefab == null || ObjectPooler.Instance == null)
            {
                Debug.LogError("[SquadController] Missing soldier prefab or ObjectPooler in scene.", this);
                return;
            }

            float interval = 1f / Mathf.Max(0.01f, fireRate);
            while (_units.Count < count)
            {
                SoldierUnit unit = ObjectPooler.Instance.Spawn(soldierPrefab, formationRoot.position, formationRoot.rotation);
                if (unit == null) break;
                unit.JoinSquad(formationRoot, Vector3.zero, UnityEngine.Random.Range(0f, interval));
                _units.Add(unit);
            }

            while (_units.Count > count)
            {
                int last = _units.Count - 1;
                DespawnUnit(_units[last]);
                _units.RemoveAt(last);
            }

            CommitCountChange();
        }

        /// <summary>Removes a specific unit (e.g. killed by an enemy in Phase 3).</summary>
        public void RemoveUnit(SoldierUnit unit)
        {
            int index = _units.IndexOf(unit);
            if (index < 0) return;

            // Swap-back removal: only the last unit relocates, so the formation barely shifts.
            int last = _units.Count - 1;
            _units[index] = _units[last];
            _units.RemoveAt(last);
            DespawnUnit(unit);

            CommitCountChange();
        }

        private void CommitCountChange()
        {
            RecalculateFormation();

            int newCount = 0;
            for (int i = 0; i < _units.Count; i++) newCount += _units[i].UnitValue;

            if (newCount != SoldierCount)
            {
                SoldierCount = newCount;
                SoldierCountChanged?.Invoke(SoldierCount);
            }

            if (SoldierCount == 0 && _running && GameManager.Instance != null)
                GameManager.Instance.FailLevel();
        }

        private static void DespawnUnit(SoldierUnit unit)
        {
            if (unit == null) return;
            if (ObjectPooler.Instance != null) ObjectPooler.Instance.Despawn(unit.gameObject);
            else unit.gameObject.SetActive(false);
        }

        // ───────────────────────── Debug helpers (Inspector ⋮ menu in Play Mode) ─────────────────────────

        [ContextMenu("Debug/+1 Soldier")] private void DebugAdd1() => AddSoldiers(1);
        [ContextMenu("Debug/+10 Soldiers")] private void DebugAdd10() => AddSoldiers(10);
        [ContextMenu("Debug/-5 Soldiers")] private void DebugRemove5() => RemoveSoldiers(5);
        [ContextMenu("Debug/Set 35 Soldiers")] private void DebugSet35() => SetSoldierCount(35);

        private void OnDrawGizmos()
        {
            if (!drawGizmos) return;
            Vector3 p = transform.position;

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(-trackHalfWidth, p.y, p.z - 5f), new Vector3(-trackHalfWidth, p.y, p.z + 30f));
            Gizmos.DrawLine(new Vector3(trackHalfWidth, p.y, p.z - 5f), new Vector3(trackHalfWidth, p.y, p.z + 30f));

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(p, Mathf.Max(FormationRadius, 0.2f));

            Gizmos.color = Color.red;
            Gizmos.DrawLine(p, p + Vector3.forward * range);
        }
    }
}
