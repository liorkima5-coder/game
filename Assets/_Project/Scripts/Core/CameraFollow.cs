using UnityEngine;

namespace SquadRush.Core
{
    /// <summary>
    /// Runner camera: locks to the target on Z (no lag, no jitter at constant speed),
    /// follows X only partially and smoothly so the track stays readable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 13f, -9f);
        [SerializeField, Range(0f, 90f)] private float pitch = 52f;
        [Tooltip("0 = camera stays centred on the track, 1 = follows the squad fully on X.")]
        [SerializeField, Range(0f, 1f)] private float xFollow = 0.3f;
        [SerializeField] private float xSharpness = 6f;

        private Transform _t;

        private void Awake()
        {
            _t = transform;
            _t.rotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 tp = target.position;
            Vector3 p = _t.position;

            float desiredX = tp.x * xFollow + offset.x;
            p.x = Mathf.Lerp(p.x, desiredX, 1f - Mathf.Exp(-xSharpness * Time.deltaTime));
            p.y = tp.y + offset.y;
            p.z = tp.z + offset.z;

            _t.position = p;
        }

        private void OnValidate()
        {
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
