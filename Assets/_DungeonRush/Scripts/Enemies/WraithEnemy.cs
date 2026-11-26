using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.UI;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// Ash Wraith (Act II): hovers out of sword reach, keeps its distance and lobs slow fireballs.
    /// The bow is the answer (the staff works too); the fireballs can be sent back with Spark Parry.
    /// </summary>
    public class WraithEnemy : EnemyBase
    {
        private float phase;

        protected override void Awake()
        {
            base.Awake();
            phase = UnityEngine.Random.Range(0f, 100f);
        }

        private float strafeSign = 1f;
        private float strafeSwitchAt;
        private static float lastHintTime = -100f;

        protected override void TickChase()
        {
            Face(toPlayer, 1f);
            if (Time.time > strafeSwitchAt)
            {
                strafeSign = Random.value < 0.5f ? -1f : 1f;
                strafeSwitchAt = Time.time + Random.Range(1.5f, 3f);
            }

            Vector3 dir;
            float pref = data.preferredDistance;
            if (distance < pref - 1.5f) dir = -toPlayer.normalized;
            else if (distance > pref + 1.5f) dir = toPlayer.normalized;
            else dir = Vector3.Cross(Vector3.up, toPlayer.normalized) * strafeSign * 0.7f;
            planar = Steer(dir) * data.moveSpeed;

            if (distance <= data.attackRange && Time.time >= cooldownUntil) Enter(State.Telegraph);
        }

        protected override void TickTelegraph()
        {
            if (Random.value < 0.5f) Vfx.Puff(transform.position + Vector3.up * 2.3f + transform.forward * 0.5f, new Color(1f, 0.4f, 0.1f), 0.2f);
        }

        protected override void TickAttack()
        {
            if (attackLanded) return;
            attackLanded = true;
            Vector3 origin = transform.position + Vector3.up * 1.2f + transform.forward * 0.8f;
            Vector3 dir = playerValid ? toPlayer.normalized : transform.forward;
            Projectile.Spawn(Projectile.Style.EnemyFire, origin, dir, gameObject, data.damage, data.specialSpeed);
            AudioManager.Play(Sfx.Fireball, 0.5f);
        }

        protected override bool BlocksHit(DamageInfo info)
        {
            if (info.Kind != DamageKind.Melee) return false;
            if (Time.unscaledTime - lastHintTime > 15f)
            {
                lastHintTime = Time.unscaledTime;
                HudMessages.Toast("It hovers out of reach. Use the bow [2].");
            }
            return true;
        }

        protected override void OnBlocked(DamageInfo info)
        {
            Vfx.Burst(transform.position + Vector3.up * 1.5f, new Color(0.5f, 0.5f, 0.5f), 6, 2f, 0.2f);
        }

        protected override void AnimateVisual(float dt)
        {
            if (visual == null) return;
            visual.localPosition = new Vector3(0f, 1.4f + Mathf.Sin(Time.time * 2.5f + phase) * 0.25f, 0f);
            if (Random.value < 0.2f) Vfx.Puff(transform.position + Vector3.up * 1.2f, new Color(0.25f, 0.22f, 0.2f), 0.3f, 0.6f);
        }
    }
}
