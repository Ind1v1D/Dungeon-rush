using UnityEngine;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;

namespace DungeonRush.World
{
    /// <summary>
    /// A box in the level that reacts when Kael walks in. Uses a simple point-in-box test
    /// (no trigger colliders or physics layers to set up). Fires its targets once by default,
    /// and remembers that in the save through 'persistentId'.
    /// </summary>
    public class ZoneTrigger : MonoBehaviour
    {
        public Vector3 size = new Vector3(6f, 4f, 6f);
        public bool once = true;
        [Tooltip("If set, the trigger stays used after saving and reloading.")]
        public string persistentId;
        public MonoBehaviour[] targets;

        public bool Fired { get; protected set; }
        protected bool playerInside;

        protected virtual void Start()
        {
            if (!string.IsNullOrEmpty(persistentId) && GameSession.HasFlag(persistentId))
            {
                Fired = true;
                OnRestoredAsFired();
            }
        }

        protected virtual void OnRestoredAsFired() { }

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y - half.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        protected virtual void Update()
        {
            PlayerController p = PlayerController.Instance;
            bool inside = p != null && !p.IsDead && Contains(p.transform.position + Vector3.up * 0.5f);
            if (inside && !playerInside) OnPlayerEnter(p);
            else if (!inside && playerInside) OnPlayerExit();
            playerInside = inside;
        }

        protected virtual void OnPlayerEnter(PlayerController p)
        {
            if (once && Fired) return;
            Fired = true;
            if (!string.IsNullOrEmpty(persistentId)) GameSession.SetFlag(persistentId);
            Fire();
        }

        protected virtual void OnPlayerExit() { }

        protected virtual void Fire()
        {
            FireTargets(targets);
        }

        public static void FireTargets(MonoBehaviour[] list)
        {
            if (list == null) return;
            foreach (MonoBehaviour m in list)
                if (m is ITriggerable t) t.Trigger();
        }

        protected virtual void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up * size.y * 0.5f, size);
        }
    }
}
