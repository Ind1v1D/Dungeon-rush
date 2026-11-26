using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// A target that only reacts to projectiles: the far switch in the Guard Armory and the
    /// Forgemaster's bellows. "Not every enemy can be reached with a blade."
    /// </summary>
    public class ArrowSwitch : MonoBehaviour, IDamageable
    {
        public MonoBehaviour[] targets;
        public bool reusable;
        public string persistentId;
        public Renderer indicator;
        public string meleeHint = "Out of reach of a blade. Try the bow.";

        public bool IsDead => false;
        private bool used;
        private DamageFlash flash;

        private void Awake() => TryGetComponent(out flash);

        private void Start()
        {
            if (!string.IsNullOrEmpty(persistentId) && GameSession.HasFlag(persistentId))
            {
                used = true;
                SetIndicator();
                ZoneTrigger.FireTargets(targets);
            }
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (info.Kind == DamageKind.Melee)
            {
                if (!string.IsNullOrEmpty(meleeHint)) HudMessages.Toast(meleeHint);
                return false;
            }
            if (used && !reusable) return false;
            used = true;
            if (!string.IsNullOrEmpty(persistentId)) GameSession.SetFlag(persistentId);
            if (flash != null) flash.Flash(new Color(1f, 0.9f, 0.5f), 0.2f);
            Vfx.Burst(transform.position, new Color(1f, 0.85f, 0.4f), 20, 5f);
            AudioManager.Play(Sfx.Unlock, 0.6f);
            SetIndicator();
            ZoneTrigger.FireTargets(targets);
            return true;
        }

        private void SetIndicator()
        {
            if (indicator == null || reusable) return;
            indicator.sharedMaterial = GameAssets.Mat("SwitchOn", new Color(1f, 0.8f, 0.3f), 3f);
        }
    }
}
