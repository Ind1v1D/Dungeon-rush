using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;

namespace DungeonRush.Player
{
    /// <summary>
    /// The Sword: 3-hit light combo (LMB) and a heavy overhead strike (RMB) that breaks cracked
    /// walls and shield guards. Inputs are buffered so pressing slightly early still chains the combo.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        [System.Serializable]
        public class AttackStep
        {
            public float damage = 10f;
            public float windup = 0.08f;
            public float active = 0.1f;
            public float recovery = 0.22f;
            public float range = 1.6f;
            public float radius = 1.1f;
            public float lunge = 7f;          // forward impulse in m/s
            public float knockback = 4f;
            [Tooltip("Degrees the sword sweeps; negative sweeps the other way.")]
            public float swingAngle = 140f;
        }

        public AttackStep[] combo =
        {
            new AttackStep { damage = 10f },
            new AttackStep { damage = 12f, swingAngle = -140f },
            new AttackStep { damage = 18f, windup = 0.12f, recovery = 0.35f, lunge = 10f, knockback = 7f, radius = 1.4f, swingAngle = 300f },
        };

        public AttackStep heavy = new AttackStep
        {
            damage = 30f, windup = 0.35f, active = 0.12f, recovery = 0.45f,
            range = 1.8f, radius = 1.6f, lunge = 8f, knockback = 10f, swingAngle = 0f,
        };

        [Header("Costs & timing")]
        public float lightStaminaCost = 8f;
        public float heavyStaminaCost = 20f;
        public float comboResetTime = 0.6f;
        public float inputBufferTime = 0.25f;

        [Header("Hit detection")]
        public LayerMask hitMask = ~0;

        [Header("Visuals (optional)")]
        [Tooltip("Pivot the sword is parented to. It gets rotated to show the swing.")]
        public Transform weaponPivot;

        public bool IsAttacking { get; private set; }

        private PlayerController player;
        private PlayerInputReader inputs;
        private PlayerStamina stamina;
        private PlayerStats stats;
        private WeaponSwitcher switcher;

        private int comboIndex;
        private float lastAttackEndTime = -10f;
        private float bufferedLightAt = -10f;
        private float bufferedHeavyAt = -10f;
        private bool canChain;
        private Coroutine currentAttack;
        private Quaternion pivotRest = Quaternion.identity;

        private readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();
        private static readonly Collider[] OverlapBuffer = new Collider[32];

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            inputs = GetComponent<PlayerInputReader>();
            stamina = GetComponent<PlayerStamina>();
            stats = GetComponent<PlayerStats>();
            switcher = GetComponent<WeaponSwitcher>();
            if (weaponPivot != null) pivotRest = weaponPivot.localRotation;
            player.RollStarted += CancelAttack;
        }

        private bool Equipped => switcher == null || switcher.Current == WeaponType.Sword;

        private void Update()
        {
            if (player.IsDead || !Equipped)
            {
                if (IsAttacking) CancelAttack();
                return;
            }

            // Buffer presses with unscaled time so hit-stop doesn't eat inputs.
            if (inputs.AttackPressed) bufferedLightAt = Time.unscaledTime;
            if (inputs.HeavyPressed) bufferedHeavyAt = Time.unscaledTime;

            if (player.IsRolling || player.IsDashing) return;
            if (IsAttacking && !canChain) return;
            if (!IsAttacking && player.IsBusy) return;

            bool lightQueued = Time.unscaledTime - bufferedLightAt <= inputBufferTime;
            bool heavyQueued = Time.unscaledTime - bufferedHeavyAt <= inputBufferTime;

            if (heavyQueued)
            {
                bufferedHeavyAt = -10f;
                if (stamina.TryUse(heavyStaminaCost))
                {
                    comboIndex = 0;
                    TutorialTracker.Mark(TutorialAction.HeavyAttack);
                    if (player.anim != null) player.anim.Action("Heavy", heavy.windup + heavy.active + heavy.recovery, 1.3f);
                    StartAttack(heavy, true);
                }
            }
            else if (lightQueued)
            {
                bufferedLightAt = -10f;
                if (stamina.TryUse(lightStaminaCost))
                {
                    if (!IsAttacking && Time.time - lastAttackEndTime > comboResetTime) comboIndex = 0;
                    TutorialTracker.Mark(TutorialAction.LightAttack);
                    if (player.anim != null) player.anim.Action("Attack" + (comboIndex + 1), combo[comboIndex].windup + combo[comboIndex].active + combo[comboIndex].recovery, 2.2f);
                    StartAttack(combo[comboIndex], false);
                    comboIndex = (comboIndex + 1) % combo.Length;
                }
            }
        }

        private void StartAttack(AttackStep step, bool isHeavy)
        {
            if (currentAttack != null) StopCoroutine(currentAttack);
            currentAttack = StartCoroutine(AttackRoutine(step, isHeavy));
        }

        private IEnumerator AttackRoutine(AttackStep s, bool isHeavy)
        {
            IsAttacking = true;
            canChain = false;
            hitThisSwing.Clear();

            player.SnapFace(player.AimDirection);
            player.LockActions(s.windup + s.active + s.recovery, 0.15f);

            // Wind-up: pull the sword back a little (anticipation).
            float t = 0f;
            while (t < s.windup)
            {
                t += Time.deltaTime;
                SetSwingPose(s, isHeavy, -0.15f * Mathf.Clamp01(t / s.windup));
                yield return null;
            }

            // Active: sweep and check for hits every frame.
            AudioManager.Play(Sfx.Swing, isHeavy ? 0.9f : 0.6f);
            player.AddImpulse(transform.forward * s.lunge);
            t = 0f;
            while (t < s.active)
            {
                t += Time.deltaTime;
                SetSwingPose(s, isHeavy, Mathf.Clamp01(t / s.active));
                DoHitCheck(s, isHeavy);
                yield return null;
            }

            if (isHeavy)
            {
                Vfx.Ring(transform.position + transform.forward * 1.4f, new Color(0.9f, 0.8f, 0.6f), 0.8f, 14, 0.15f);
                IsoCameraFollow.Shake(0.15f, 0.1f);
            }

            // Recovery: light attacks can be chained from here.
            canChain = !isHeavy;
            t = 0f;
            while (t < s.recovery)
            {
                t += Time.deltaTime;
                yield return null;
            }

            EndAttack();
        }

        private void DoHitCheck(AttackStep s, bool isHeavy)
        {
            Vector3 center = transform.position + Vector3.up + transform.forward * (s.range * 0.6f);
            int count = Physics.OverlapSphereNonAlloc(center, s.radius, OverlapBuffer, hitMask, QueryTriggerInteraction.Ignore);
            float mult = stats != null ? stats.DamageMultiplier : 1f;
            bool burning = stats != null && stats.ActiveBoon == Boon.BurningBlade;

            bool landed = false;
            for (int i = 0; i < count; i++)
            {
                Collider col = OverlapBuffer[i];
                if (col.transform.IsChildOf(transform)) continue;

                IDamageable target = CombatUtil.DamageableOf(col);
                if (target == null || target.IsDead || hitThisSwing.Contains(target)) continue;
                hitThisSwing.Add(target);

                Vector3 dir = col.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;

                if (target.TakeDamage(new DamageInfo(s.damage * mult, gameObject, dir.normalized, s.knockback, isHeavy)))
                {
                    landed = true;
                    Vector3 p = col.ClosestPoint(center);
                    Vfx.Burst(p, burning ? new Color(1f, 0.5f, 0.1f) : new Color(1f, 0.9f, 0.7f), isHeavy ? 18 : 9, isHeavy ? 6f : 4f);
                }
            }

            if (landed)
            {
                HitStop.Do(isHeavy ? 0.09f : 0.045f);
                IsoCameraFollow.Shake(isHeavy ? 0.3f : 0.12f, 0.12f);
                AudioManager.Play(isHeavy ? Sfx.HeavyHit : Sfx.Hit);
            }
        }

        private void SetSwingPose(AttackStep s, bool isHeavy, float progress)
        {
            if (weaponPivot == null) return;
            if (isHeavy)
            {
                // Overhead chop: raised behind the head -> down in front.
                weaponPivot.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(-110f, 45f, progress), 0f, 0f);
            }
            else
            {
                float half = s.swingAngle * 0.5f;
                weaponPivot.localRotation = Quaternion.Euler(0f, Mathf.LerpUnclamped(-half, half, progress), 0f);
            }
        }

        private void OnWeaponSwapped() => CancelAttack();

        public void CancelAttack()
        {
            if (currentAttack != null) StopCoroutine(currentAttack);
            EndAttack();
        }

        private void EndAttack()
        {
            currentAttack = null;
            IsAttacking = false;
            canChain = false;
            lastAttackEndTime = Time.time;
            if (weaponPivot != null) weaponPivot.localRotation = pivotRest;
        }

        private void OnDrawGizmosSelected()
        {
            if (combo == null || combo.Length == 0) return;
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up + transform.forward * (combo[0].range * 0.6f), combo[0].radius);
        }
    }
}
