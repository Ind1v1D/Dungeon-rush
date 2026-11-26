using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;

namespace DungeonRush.Player
{
    /// <summary>
    /// The Bow (Act I, Guard Armory). LMB: quick shot with a short reload (no arrow counting).
    /// Hold RMB: draw a charged piercing shot. Hits far switches, Ash Wraiths and the Forgemaster's bellows.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class BowWeapon : MonoBehaviour
    {
        public float quickDamage = 10f;
        public float quickSpeed = 30f;
        public float reloadTime = 0.4f;
        public float chargedDamage = 30f;
        public float chargedSpeed = 44f;
        public float chargeTime = 0.8f;
        public float chargeStaminaCost = 15f;
        public float drawMoveMultiplier = 0.45f;

        public bool IsCharging { get; private set; }
        public float Charge01 => IsCharging ? Mathf.Clamp01((Time.time - chargeStart) / chargeTime) : 0f;

        private PlayerController player;
        private PlayerStamina stamina;
        private PlayerStats stats;
        private WeaponSwitcher switcher;
        private float readyAt;
        private float chargeStart;
        private bool chargeCuePlayed;
        private float creakAt;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            stamina = GetComponent<PlayerStamina>();
            stats = GetComponent<PlayerStats>();
            switcher = GetComponent<WeaponSwitcher>();
        }

        private void Update()
        {
            bool equipped = switcher != null && switcher.Current == WeaponType.Bow;
            if (!equipped || player.IsDead || player.IsRolling || player.IsDashing)
            {
                StopCharging();
                return;
            }

            PlayerInputReader inputs = player.Inputs;
            if (IsCharging)
            {
                player.SnapFace(player.AimDirection);
                if (creakAt > 0f && Time.time >= creakAt)
                {
                    creakAt = 0f;
                    AudioManager.Play(Sfx.BowCreak, 0.55f, 0.04f);   // the string pulled taut
                }
                if (Charge01 >= 1f && !chargeCuePlayed)
                {
                    chargeCuePlayed = true;
                    AudioManager.Play(Sfx.Telegraph, 0.4f);
                }
                if (Charge01 >= 1f && Random.value < 0.5f)
                    Vfx.Puff(transform.position + Vector3.up * 1.1f + transform.forward * 0.6f, new Color(1f, 0.85f, 0.4f), 0.12f, 0.2f);

                if (!inputs.HeavyHeld || inputs.HeavyReleased)
                {
                    bool full = Charge01 >= 1f;
                    float dmg = full ? chargedDamage : Mathf.Lerp(quickDamage, chargedDamage * 0.6f, Charge01);
                    Fire(full ? Projectile.Style.ChargedArrow : Projectile.Style.Arrow, dmg, full ? chargedSpeed : quickSpeed);
                    StopCharging();
                }
                return;
            }

            if (Time.time < readyAt || player.IsBusy) return;

            if (inputs.HeavyPressed)
            {
                if (!stamina.TryUse(chargeStaminaCost)) return;
                IsCharging = true;
                chargeCuePlayed = false;
                chargeStart = Time.time;
                player.SpeedMultiplier = drawMoveMultiplier;
                if (player.anim != null) player.anim.Action("Aim", chargeTime * 4f, 1f);
                AudioManager.Play(Sfx.BowDraw, 0.8f, 0.05f);
                creakAt = Time.time + 0.18f;
            }
            else if (inputs.AttackPressed)
            {
                Fire(Projectile.Style.Arrow, quickDamage, quickSpeed);
            }
        }

        private void Fire(Projectile.Style style, float damage, float speed)
        {
            player.SnapFace(player.AimDirection);
            Vector3 origin = transform.position + Vector3.up * 1.1f + player.AimDirection * 0.7f;
            float mult = stats != null ? stats.DamageMultiplier : 1f;
            Projectile.Spawn(style, origin, player.AimDirection, gameObject, damage * mult, speed);
            readyAt = Time.time + reloadTime;
            player.LockActions(0.12f, 0.5f);
            player.AddImpulse(-player.AimDirection * (style == Projectile.Style.ChargedArrow ? 4f : 1.5f));
            creakAt = 0f;
            AudioManager.Play(Sfx.BowShot, style == Projectile.Style.ChargedArrow ? 1f : 0.75f, style == Projectile.Style.ChargedArrow ? 0.03f : 0.1f);
            if (player.anim != null) player.anim.Action("Shoot", 0.3f, 2f);
            TutorialTracker.Mark(TutorialAction.Bow);
        }

        private void StopCharging()
        {
            creakAt = 0f;
            if (!IsCharging) return;
            IsCharging = false;
            player.SpeedMultiplier = 1f;
        }

        private void OnWeaponSwapped() => StopCharging();
    }
}
