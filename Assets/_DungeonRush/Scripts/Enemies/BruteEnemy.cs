using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.World;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// Slag Brute (Act II): slow, huge telegraphed slam that leaves a lava puddle.
    /// Dodge, then punish during its long recovery — or lure it under a swinging hammer.
    /// </summary>
    public class BruteEnemy : EnemyBase
    {
        public float puddleLifetime = 6f;

        private Vector3 slamCenter;

        protected override float TelegraphTurnFactor => 0.15f;

        protected override void OnEnterState(State s)
        {
            if (s == State.Telegraph)
            {
                slamCenter = transform.position + transform.forward * 1.8f;
                TelegraphMarker.Circle(slamCenter, data.specialRange, data.telegraphTime);
                AudioManager.Play(Sfx.Roar, 0.35f, 0.2f);
            }
        }

        protected override void TickTelegraph()
        {
            // Keep the marker honest: the slam lands where the marker is, even if it turns a bit.
            if (Random.value < 0.4f) Vfx.Puff(transform.position + Vector3.up * 2.2f, new Color(1f, 0.4f, 0.1f), 0.25f);
        }

        protected override void TickAttack()
        {
            if (attackLanded) return;
            attackLanded = true;
            CombatUtil.HitPlayerInRadius(slamCenter, data.specialRange, data.damage, gameObject, data.knockback);
            HazardZone.SpawnPuddle(slamCenter, data.specialRange * 0.55f, puddleLifetime, 8f);
            Vfx.Ring(slamCenter, new Color(1f, 0.45f, 0.1f), data.specialRange, 36);
            IsoCameraFollow.Shake(0.4f, 0.25f);
            AudioManager.Play(Sfx.Slam);
        }
    }
}
