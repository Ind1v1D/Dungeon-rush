using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Systems;

namespace DungeonRush.Player
{
    /// <summary>
    /// Spark Parry (R), given by the Shard of Hope: a short window that sends enemy projectiles back
    /// and staggers melee attackers. The only way to break the Hollow King's third phase.
    /// (Flame Dash lives in PlayerController because it moves the character.)
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAbilities : MonoBehaviour
    {
        public float parryWindow = 0.35f;
        public float parryCooldown = 0.9f;
        public float staggerTime = 1.5f;

        public bool IsParrying => Time.time < parryUntil;
        public float ParryCooldownNormalized => Mathf.Clamp01((parryReadyAt - Time.time) / parryCooldown);

        private PlayerController player;
        private float parryUntil;
        private float parryReadyAt;
        private GameObject ring;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            GetComponent<Health>().Blocker = ParryBlock;
        }

        private void Update()
        {
            if (player.IsDead) return;
            if (player.Inputs.ParryPressed) TryParry();
            if (ring != null)
            {
                ring.SetActive(IsParrying);
                if (IsParrying) ring.transform.localScale = Vector3.one * (2.2f + Mathf.Sin(Time.time * 40f) * 0.15f);
            }
        }

        private void TryParry()
        {
            if (GameSession.Data == null || !GameSession.Data.sparkParry) return;
            if (Time.time < parryReadyAt || player.IsRolling) return;
            parryUntil = Time.time + parryWindow;
            parryReadyAt = Time.time + parryCooldown;
            player.LockActions(parryWindow, 0.2f);
            AudioManager.Play(Sfx.Swing, 0.5f);
            EnsureRing();
            Vfx.Ring(transform.position, new Color(1f, 0.85f, 0.4f), 1.2f, 20, 0.15f);
        }

        private void EnsureRing()
        {
            if (ring != null) return;
            ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ring.name = "ParryShell";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = Vector3.up * 1f;
            ring.GetComponent<Renderer>().sharedMaterial = GameAssets.Mat("Parry", new Color(1f, 0.85f, 0.4f), 2f);
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.transform.localScale = Vector3.one * 2.2f;
            // Shell is drawn as a thin flattened disc so it does not hide Kael.
            ring.transform.localScale = new Vector3(2.2f, 0.05f, 2.2f);
        }

        /// <summary>Called by enemy projectiles when they touch the player.</summary>
        public bool TryParryProjectile(Projectile p)
        {
            if (!IsParrying) return false;
            OnParrySuccess();
            return true;
        }

        private bool ParryBlock(DamageInfo info)
        {
            if (!IsParrying) return false;
            if (info.Kind == DamageKind.Hazard || info.Kind == DamageKind.Explosion) return false;
            if (info.Source != null)
            {
                IStaggerable s = info.Source.GetComponentInParent<IStaggerable>();
                if (s != null) s.Stagger(staggerTime);
            }
            OnParrySuccess();
            return true;
        }

        private void OnParrySuccess()
        {
            parryReadyAt = Time.time;   // a successful parry is free to chain
            AudioManager.Play(Sfx.Parry);
            HitStop.Do(0.08f);
            IsoCameraFollow.Shake(0.2f, 0.1f);
            Vfx.Burst(transform.position + Vector3.up, new Color(1f, 0.9f, 0.5f), 24, 7f);
        }
    }
}
