using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;

namespace DungeonRush.Player
{
    /// <summary>
    /// The Staff (Act II, Slag Gate). LMB: fireball that explodes and lights braziers.
    /// RMB: Ember Nova, an area blast around Kael on a cooldown (the answer to Cinder Imp swarms).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class StaffWeapon : MonoBehaviour
    {
        public float fireballDamage = 16f;
        public float fireballSpeed = 18f;
        public float fireballCooldown = 0.5f;
        public float fireballStamina = 8f;

        public float novaDamage = 24f;
        public float novaRadius = 4.2f;
        public float novaCooldown = 5f;
        public float novaStamina = 20f;
        public float novaWindup = 0.28f;
        public float novaRecovery = 0.32f;

        public float NovaCooldownNormalized => Mathf.Clamp01((novaReadyAt - Time.time) / novaCooldown);

        private PlayerController player;
        private PlayerStamina stamina;
        private PlayerStats stats;
        private WeaponSwitcher switcher;
        private float fireReadyAt;
        private float novaReadyAt;
        private Coroutine novaRoutine;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            stamina = GetComponent<PlayerStamina>();
            stats = GetComponent<PlayerStats>();
            switcher = GetComponent<WeaponSwitcher>();
            player.RollStarted += CancelNova;
        }

        private void OnDestroy()
        {
            if (player != null) player.RollStarted -= CancelNova;
        }

        private void Update()
        {
            if (switcher == null || switcher.Current != WeaponType.Staff) return;
            if (player.IsDead || player.IsBusy) return;
            PlayerInputReader inputs = player.Inputs;
            float mult = stats != null ? stats.DamageMultiplier : 1f;

            if (inputs.HeavyPressed)
            {
                if (Time.time < novaReadyAt)
                {
                    UI.HudMessages.Toast("Ember Nova is recharging.", 0.8f);
                    return;
                }
                if (!stamina.TryUse(novaStamina)) return;
                novaReadyAt = Time.time + novaCooldown;
                player.SnapFace(player.AimDirection);
                player.LockActions(novaWindup + novaRecovery, 0f);
                if (player.anim != null) player.anim.Action("Nova", novaWindup + novaRecovery, 1.25f);
                Vfx.Ring(transform.position + Vector3.up * 0.08f, new Color(1f, 0.32f, 0.06f), 0.5f, 20, 0.12f);
                if (novaRoutine != null) StopCoroutine(novaRoutine);
                novaRoutine = StartCoroutine(CastNova(mult));
                return;
            }

            if (inputs.AttackPressed && Time.time >= fireReadyAt)
            {
                if (!stamina.TryUse(fireballStamina)) return;
                fireReadyAt = Time.time + fireballCooldown;
                player.SnapFace(player.AimDirection);
                Vector3 origin = transform.position + Vector3.up * 1.1f + player.AimDirection * 0.8f;
                Projectile.Spawn(Projectile.Style.Fireball, origin, player.AimDirection, gameObject, fireballDamage * mult, fireballSpeed);
                player.LockActions(0.15f, 0.5f);
                FireFx.MuzzleFlare(origin, player.AimDirection);
                AudioManager.Play(Sfx.Fireball, 0.9f, 0.1f);
                if (player.anim != null) player.anim.Action("Cast", 0.35f, 2.2f);
            }
        }

        private void OnWeaponSwapped() => CancelNova();

        private void CancelNova()
        {
            if (novaRoutine == null) return;
            StopCoroutine(novaRoutine);
            novaRoutine = null;
        }

        private IEnumerator CastNova(float damageMultiplier)
        {
            yield return new WaitForSeconds(novaWindup);
            novaRoutine = null;
            if (player.IsDead) yield break;

            Vector3 center = transform.position;
            CombatUtil.AreaDamage(center + Vector3.up, novaRadius, novaDamage * damageMultiplier, gameObject, Team.Player, 11f, false, DamageKind.Fire);
            foreach (Collider c in Physics.OverlapSphere(center, novaRadius, ~0, QueryTriggerInteraction.Collide))
                if (c.GetComponentInParent<IIgnitable>() is IIgnitable ignitable) ignitable.Ignite();
            Vfx.Ring(center, new Color(1f, 0.55f, 0.15f), novaRadius, 60, 0.3f);
            Vfx.Burst(center + Vector3.up, new Color(1f, 0.7f, 0.3f), 30, 6f);
            IsoCameraFollow.Shake(0.3f, 0.2f);
            HitStop.Do(0.05f);
            AudioManager.Play(Sfx.Nova);
        }
    }
}
