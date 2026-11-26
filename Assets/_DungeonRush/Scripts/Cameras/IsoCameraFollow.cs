using UnityEngine;
using DungeonRush.Player;

namespace DungeonRush.Cameras
{
    /// <summary>
    /// Project Zomboid-style fixed isometric camera: orthographic, 30 degrees down, 45 degrees around.
    /// Smoothly follows the player, leans a little toward where they aim, and can shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class IsoCameraFollow : MonoBehaviour
    {
        public static IsoCameraFollow Instance { get; private set; }

        public Transform target;
        public float pitch = 30f;
        public float yaw = 45f;
        public float distance = 30f;
        public float orthographicSize = 7.5f;
        public float smoothTime = 0.12f;
        public float lookAhead = 1.2f;

        private Vector3 focus;
        private Vector3 velocity;
        private PlayerController targetPlayer;
        private float shakeAmplitude;
        private float shakeDuration;
        private float shakeUntil;

        // Cutscene framing: a world point (or transform) to look at, and a zoom.
        private Transform overrideTarget;
        private Vector3 overridePoint;
        private bool hasOverride;
        private float overrideSize;
        private float overrideSmooth = 0.6f;
        private Camera cam;
        private float sizeVelocity;

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = distance * 3f;
        }

        private void Start()
        {
            ResolveTarget();
            if (target != null) focus = target.position;
            Apply(0f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Shake(float amplitude, float duration)
        {
            if (Instance == null || !Systems.GameSettings.ScreenShake) return;
            Instance.shakeAmplitude = Mathf.Max(amplitude, Instance.shakeUntil > Time.unscaledTime ? Instance.shakeAmplitude : 0f);
            Instance.shakeDuration = Mathf.Max(0.01f, duration);
            Instance.shakeUntil = Time.unscaledTime + duration;
        }

        /// <summary>Cutscene camera: glide to look at a transform (follows it) with the given zoom.</summary>
        public static void FocusOn(Transform t, float size, float smooth = 0.6f)
        {
            if (Instance == null || t == null) return;
            Instance.overrideTarget = t;
            Instance.hasOverride = true;
            Instance.overrideSize = size > 0f ? size : Instance.orthographicSize;
            Instance.overrideSmooth = smooth;
        }

        /// <summary>Cutscene camera: glide to a fixed point with the given zoom.</summary>
        public static void FocusOn(Vector3 point, float size, float smooth = 0.6f)
        {
            if (Instance == null) return;
            Instance.overrideTarget = null;
            Instance.overridePoint = point;
            Instance.hasOverride = true;
            Instance.overrideSize = size > 0f ? size : Instance.orthographicSize;
            Instance.overrideSmooth = smooth;
        }

        /// <summary>Back to following Kael.</summary>
        public static void ClearFocus(float smooth = 0.5f)
        {
            if (Instance == null) return;
            Instance.hasOverride = false;
            Instance.overrideTarget = null;
            Instance.overrideSmooth = smooth;
        }

        private void ResolveTarget()
        {
            if (target == null && PlayerController.Instance != null) target = PlayerController.Instance.transform;
            if (target != null && targetPlayer == null) target.TryGetComponent(out targetPlayer);
        }

        private void LateUpdate()
        {
            ResolveTarget();
            if (target == null && !hasOverride) return;

            Vector3 desired;
            float desiredSize = orthographicSize;
            float smooth = smoothTime;
            if (hasOverride)
            {
                desired = overrideTarget != null ? overrideTarget.position : overridePoint;
                desiredSize = overrideSize;
                smooth = overrideSmooth;
            }
            else
            {
                desired = target.position;
                if (targetPlayer != null && !targetPlayer.IsDead) desired += targetPlayer.AimDirection * lookAhead;
                // Ease back from a cutscene instead of snapping.
                if (overrideSmooth > smoothTime)
                {
                    smooth = overrideSmooth;
                    overrideSmooth = Mathf.MoveTowards(overrideSmooth, smoothTime, Time.unscaledDeltaTime * 0.6f);
                }
            }

            focus = Vector3.SmoothDamp(focus, desired, ref velocity, smooth, Mathf.Infinity, Time.unscaledDeltaTime);
            if (cam != null && Mathf.Abs(cam.orthographicSize - desiredSize) > 0.001f)
                cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, desiredSize, ref sizeVelocity, Mathf.Max(0.2f, smooth * 1.2f), Mathf.Infinity, Time.unscaledDeltaTime);
            Apply(1f);
        }

        private void Apply(float shakeWeight)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 position = focus - rotation * Vector3.forward * distance;

            if (shakeWeight > 0f && Time.unscaledTime < shakeUntil)
            {
                float k = (shakeUntil - Time.unscaledTime) / shakeDuration;
                Vector2 r = Random.insideUnitCircle * shakeAmplitude * k;
                position += rotation * new Vector3(r.x, r.y, 0f);
            }

            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
