using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Enemies;
using DungeonRush.Player;

namespace DungeonRush.World
{
    /// <summary>
    /// The Hammer Line's giant pendulum hammers. Time your run between swings, or lure a Slag Brute
    /// under one: it smashes enemies far harder than it smashes Kael.
    /// </summary>
    public class SwingingHammer : MonoBehaviour
    {
        public Transform pivot;
        public Transform head;
        public float swingAngle = 75f;
        public float period = 2.6f;
        public float offset;
        public float hitRadius = 1.3f;
        public float playerDamage = 30f;
        public float enemyDamage = 90f;

        private readonly Dictionary<Object, float> lastHit = new Dictionary<Object, float>();
        private float lastAngle;

        private void Update()
        {
            if (pivot == null || head == null) return;
            float angle = Mathf.Sin((Time.time + offset) * Mathf.PI * 2f / period) * swingAngle;
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);

            // Swoosh at the bottom of each swing.
            if (Mathf.Sign(angle) != Mathf.Sign(lastAngle)) AudioManager.Play(Sfx.Swing, 0.25f, 0.2f);
            lastAngle = angle;

            // Only dangerous while moving fast (near the bottom of the arc).
            if (Mathf.Abs(angle) > swingAngle * 0.6f) return;
            Vector3 c = head.position;

            PlayerController p = PlayerController.Instance;
            if (p != null && !p.IsDead && Near(p.transform.position, c) && Ready(p))
            {
                Vector3 dir = pivot.right * Mathf.Sign(Mathf.Cos((Time.time + offset) * Mathf.PI * 2f / period));
                if (p.Health.TakeDamage(new DamageInfo(playerDamage, gameObject, CombatUtil.Flat(dir).normalized, 14f, true, DamageKind.Hazard)))
                {
                    AudioManager.Play(Sfx.Hammer);
                    IsoCameraFollow.Shake(0.4f, 0.2f);
                }
            }

            foreach (EnemyBase e in EnemyBase.All)
            {
                if (e == null || !e.IsAlive || !Near(e.transform.position, c) || !Ready(e)) continue;
                if (e.Health.TakeDamage(new DamageInfo(enemyDamage, gameObject, CombatUtil.Flat(pivot.right).normalized, 12f, true, DamageKind.Hazard)))
                {
                    AudioManager.Play(Sfx.Hammer);
                    Vfx.Burst(e.transform.position + Vector3.up, new Color(1f, 0.6f, 0.2f), 20, 6f);
                    IsoCameraFollow.Shake(0.3f, 0.2f);
                }
            }
        }

        private bool Near(Vector3 pos, Vector3 headPos)
        {
            Vector3 d = pos + Vector3.up - headPos;
            return d.magnitude <= hitRadius + 0.5f;
        }

        private bool Ready(Object o)
        {
            if (lastHit.TryGetValue(o, out float t) && Time.time - t < 0.8f) return false;
            lastHit[o] = Time.time;
            return true;
        }
    }
}
