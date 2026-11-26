using UnityEngine;
using DungeonRush.Combat;
using DungeonRush.Player;

namespace DungeonRush.Story
{
    /// <summary>
    /// Cinder's shard: a floating crystal with its own light that hovers near Kael and drifts ahead
    /// toward the next waypoint ("Follow my light"). The levels run roughly north (+Z), so the
    /// next waypoint is simply the first one further north than Kael.
    /// </summary>
    public class ShardGuide : MonoBehaviour
    {
        public Transform[] waypoints;
        public Transform crystal;
        public Light glow;
        public float hoverHeight = 2.2f;
        public float leadDistance = 2.6f;
        public float followSpeed = 4f;

        private bool fading;
        private float fade = 1f;
        private float baseIntensity;
        private float blazeStart = -10f, blazeLength = 1f;
        private Vector3 crystalScale = Vector3.one;

        /// <summary>Cutscenes: the shard flares brightly for a moment.</summary>
        public void Blaze(float seconds)
        {
            blazeStart = Time.time;
            blazeLength = Mathf.Max(0.1f, seconds);
        }

        private float BlazeK
        {
            get
            {
                float t = (Time.time - blazeStart) / blazeLength;
                return t < 0f || t > 1f ? 0f : Mathf.Sin(t * Mathf.PI);
            }
        }

        private void Start()
        {
            if (glow != null) baseIntensity = glow.intensity;
            if (crystal != null) crystalScale = crystal.localScale;
            PlayerController p = PlayerController.Instance;
            if (p != null) transform.position = p.transform.position + Vector3.up * hoverHeight + Vector3.forward;
        }

        /// <summary>The shard gives its light to Kael: it flies into his chest and disappears.</summary>
        public void FadeIntoPlayer()
        {
            fading = true;
        }

        private void Update()
        {
            PlayerController p = PlayerController.Instance;
            if (p == null) return;

            Vector3 target;
            if (fading)
            {
                target = p.transform.position + Vector3.up * 1.2f;
                fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime * 0.6f);
                transform.localScale = Vector3.one * fade;
                if (glow != null) glow.intensity = baseIntensity * (1f + (1f - fade) * 2f);
                if (fade <= 0f) gameObject.SetActive(false);
            }
            else
            {
                Vector3 ahead = Vector3.zero;
                Transform next = NextWaypoint(p.transform.position);
                if (next != null)
                {
                    Vector3 d = CombatUtil.Flat(next.position - p.transform.position);
                    if (d.magnitude > 1f) ahead = d.normalized * Mathf.Min(leadDistance, d.magnitude);
                }
                else ahead = -p.AimDirection * 1.2f;
                target = p.transform.position + ahead + Vector3.up * (hoverHeight + Mathf.Sin(Time.time * 2f) * 0.2f);
                if (glow != null) glow.intensity = baseIntensity * (0.9f + Mathf.Sin(Time.time * 3f) * 0.1f + BlazeK * 2.5f);
            }
            if (crystal != null) crystal.localScale = crystalScale * (1f + BlazeK * 0.6f);

            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
            if (crystal != null) crystal.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            if (Random.value < 0.15f) Vfx.Puff(transform.position, glow != null ? glow.color : Color.white, 0.07f, 0.6f);
        }

        private Transform NextWaypoint(Vector3 from)
        {
            if (waypoints == null) return null;
            foreach (Transform w in waypoints)
                if (w != null && w.position.z > from.z + 1.5f) return w;
            return null;
        }
    }
}
