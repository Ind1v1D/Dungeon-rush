using UnityEngine;
using DungeonRush.Combat;
using DungeonRush.UI;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// Husk Knight (Acts I, III) and Forge Sentinel (Act II): a shield blocks everything frontal.
    /// Answers: a heavy attack breaks the guard, or roll behind and hit the back.
    /// The Husk Knight punishes a blocked hit with an immediate counter-lunge.
    /// </summary>
    public class ShieldEnemy : EnemyBase
    {
        [Tooltip("Counter-attack right after blocking (Husk Knight).")]
        public bool counterAfterBlock = true;
        [Tooltip("Projectiles are blocked from the front too (Forge Sentinel).")]
        public bool blocksProjectiles = true;
        public Transform shield;

        private static float lastHintTime = -100f;

        protected override bool BlocksHit(DamageInfo info)
        {
            if (CurrentState == State.Recover || CurrentState == State.Hurt || CurrentState == State.Dead) return false;
            if (info.Kind == DamageKind.Hazard || info.Kind == DamageKind.Explosion || info.IsReflected) return false;
            if (!blocksProjectiles && info.Kind != DamageKind.Melee) return false;

            Vector3 fromAttacker = -info.Direction;
            fromAttacker.y = 0f;
            bool frontal = fromAttacker.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward, fromAttacker) < data.blockAngle * 0.5f;
            if (!frontal) return false;

            if (info.IsHeavy)
            {
                // Guard broken: the hit goes through and the knight reels.
                Stagger(1.4f);
                Vfx.Burst(transform.position + Vector3.up * 1.2f + transform.forward * 0.5f, new Color(1f, 0.8f, 0.4f), 22, 6f);
                return false;
            }

            if (Time.unscaledTime - lastHintTime > 20f)
            {
                lastHintTime = Time.unscaledTime;
                HudMessages.Toast("The shield holds. A heavy blow [RMB] breaks it — or strike from behind.");
            }

            if (counterAfterBlock && CurrentState == State.Chase && distance <= data.attackRange + 1.2f)
            {
                cooldownUntil = 0f;
                Enter(State.Telegraph);
                stateTimer = data.telegraphTime * 0.6f;
            }
            return true;
        }

        protected override void AnimateVisual(float dt)
        {
            base.AnimateVisual(dt);
            if (shield == null) return;
            bool lowered = CurrentState == State.Recover || CurrentState == State.Hurt || CurrentState == State.Attack;
            Quaternion target = Quaternion.Euler(lowered ? 50f : 0f, 0f, 0f);
            shield.localRotation = Quaternion.RotateTowards(shield.localRotation, target, 400f * dt);
        }
    }
}
