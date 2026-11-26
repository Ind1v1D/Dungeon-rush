using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// Frost Crawler (Act I): pauses, glows, then charges in a straight line. Teaches the dodge roll.
    /// Slamming into a wall stuns it; after a charge its back is exposed (double damage from behind).
    /// The very first charge of the game slows time so the player sees the roll prompt.
    /// </summary>
    public class ChargerEnemy : EnemyBase
    {
        private static bool tutorialShown;
        private TelegraphMarker marker;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTutorial() => tutorialShown = false;

        protected override float TelegraphTurnFactor => 0.25f;

        protected override void TickChase()
        {
            Face(toPlayer, 1f);
            if (distance <= data.attackRange && Time.time >= cooldownUntil) { Enter(State.Telegraph); return; }
            planar = Steer(toPlayer.normalized) * data.moveSpeed;
        }

        protected override void OnEnterState(State s)
        {
            if (s == State.Telegraph)
            {
                float length = data.specialSpeed * data.activeTime;
                marker = TelegraphMarker.Line(transform.position, transform.forward, length, 1.6f, data.telegraphTime);
                if (!tutorialShown && GameSettings.TutorialHints)
                {
                    tutorialShown = true;
                    TimeControl.SlowMotion(0.25f, 0.9f);
                    HudMessages.Hint("[Space]  Roll out of its path!", 3f);
                }
            }
            else if (s != State.Attack && marker != null)
            {
                marker.Cancel();
                marker = null;
            }

            if (s == State.Attack) AudioManager.Play(Sfx.Dash, 0.6f);
        }

        protected override void TickTelegraph()
        {
            // Keep the floor marker pointing where the charge will go.
            if (marker != null) marker.transform.rotation = Quaternion.LookRotation(transform.forward);
            if (marker != null) marker.transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z) + transform.forward * data.specialSpeed * data.activeTime * 0.5f;
            if (Random.value < 0.3f) Vfx.Puff(transform.position + Vector3.up * 0.5f, new Color(0.7f, 0.9f, 1f), 0.2f);
        }

        protected override void TickAttack()
        {
            planar = attackDirection * data.specialSpeed;
            if (!attackLanded) attackLanded = TryHitPlayer(0.7f, 1.0f, data.damage, data.knockback);
            if (Random.value < 0.6f) Vfx.Puff(transform.position + Vector3.up * 0.3f, new Color(0.7f, 0.9f, 1f), 0.25f);

            if ((controller.collisionFlags & CollisionFlags.Sides) != 0 && stateTimer < data.activeTime - 0.08f && !attackLanded)
            {
                // Hit a wall: dazed.
                IsoCameraFollow.Shake(0.15f, 0.1f);
                AudioManager.Play(Sfx.HeavyHit, 0.5f);
                Vfx.Burst(transform.position + Vector3.up + transform.forward * 0.6f, new Color(0.8f, 0.9f, 1f), 12, 4f);
                Stagger(1.6f);
            }
        }

        protected override float ScaleDamage(DamageInfo info)
        {
            bool exposed = CurrentState == State.Recover || CurrentState == State.Hurt;
            bool fromBehind = Vector3.Dot(info.Direction.normalized, transform.forward) > 0.3f;
            return exposed && fromBehind ? 2f : 1f;
        }
    }
}
