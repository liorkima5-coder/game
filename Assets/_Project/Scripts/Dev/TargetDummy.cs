using UnityEngine;
using SquadRush.Core;

namespace SquadRush.Dev
{
    /// <summary>
    /// Phase 1 test target: verifies bullets, hit masks and damage. Not pooled, not for production.
    /// Respawns after a delay so you can keep shooting it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TargetDummy : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maxHealth = 30f;
        [SerializeField] private float respawnDelay = 2f;
        [Tooltip("Optional legacy 3D Text (TextMesh) showing remaining HP.")]
        [SerializeField] private TextMesh healthLabel;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private float punchScale = 1.12f;

        public bool IsAlive => _health > 0f;

        private float _health;
        private int _shownHealth = -1;
        private Collider _collider;
        private Vector3 _baseScale;
        private Transform _visual;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
            _visual = bodyRenderer != null ? bodyRenderer.transform : transform;
            _baseScale = _visual.localScale;
            Revive();
        }

        private void Update()
        {
            // Ease back from the hit punch.
            _visual.localScale = Vector3.Lerp(_visual.localScale, _baseScale, 1f - Mathf.Exp(-15f * Time.deltaTime));
        }

        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (!IsAlive) return;

            _health = Mathf.Max(0f, _health - amount);
            _visual.localScale = _baseScale * punchScale;
            RefreshLabel();

            if (_health <= 0f)
            {
                SetVisible(false);
                Invoke(nameof(Revive), respawnDelay);
            }
        }

        private void Revive()
        {
            _health = maxHealth;
            SetVisible(true);
            RefreshLabel();
        }

        private void SetVisible(bool visible)
        {
            if (_collider != null) _collider.enabled = visible;
            if (bodyRenderer != null) bodyRenderer.enabled = visible;
            if (healthLabel != null) healthLabel.gameObject.SetActive(visible);
        }

        private void RefreshLabel()
        {
            if (healthLabel == null) return;
            int hp = Mathf.CeilToInt(_health);
            if (hp == _shownHealth) return; // only allocate a string when the number changes
            _shownHealth = hp;
            healthLabel.text = hp.ToString();
        }
    }
}
