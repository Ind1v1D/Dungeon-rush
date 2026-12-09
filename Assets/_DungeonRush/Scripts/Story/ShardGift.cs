using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.Story
{
    /// <summary>
    /// End of an act: the shard gives Kael its light. Plays the farewell dialogue as a cutscene,
    /// then unlocks the ability (Shadow Roll + an extra flask charge, or Flame Dash) and reveals the exit.
    /// </summary>
    public class ShardGift : ZoneTrigger, ITriggerable
    {
        public enum Gift { ShadowRoll, FlameDash, SparkParry }

        public Gift gift = Gift.ShadowRoll;
        public string dialogueId = "a1_end";
        public ShardGuide shard;
        public GameObject[] revealOnDone;
        [Tooltip("If true, only fires when triggered (e.g. after the mini-boss), not by walking in.")]
        public bool waitForTrigger;

        private bool armed;

        protected override void Start()
        {
            base.Start();
            armed |= !waitForTrigger;
            if (Fired) Reveal();
        }

        public void Trigger()
        {
            armed = true;
            if (playerInside) OnPlayerEnter(PlayerController.Instance);
        }

        protected override void OnPlayerEnter(PlayerController p)
        {
            if (!armed) return;
            base.OnPlayerEnter(p);
        }

        protected override void Fire()
        {
            Cutscene.ShardFarewell(shard, Lore.Get(dialogueId), Grant, null);
        }

        private void Grant()
        {
            SaveData d = GameSession.Data;
            if (d != null)
            {
                switch (gift)
                {
                    case Gift.ShadowRoll: d.shadowRoll = true; break;
                    case Gift.FlameDash: d.flameDash = true; break;
                    default: d.sparkParry = true; break;
                }
                GameSession.NotifyChanged();
            }

            PlayerController p = PlayerController.Instance;
            if (p != null)
            {
                Vfx.Burst(p.transform.position + Vector3.up, new Color(1f, 0.85f, 0.4f), 50, 6f, 0.25f, 1.2f);
                if (p.TryGetComponent(out PlayerFlask flask)) flask.Refill();
                p.Health.Heal(p.Health.Max);
            }
            AudioManager.Play(Sfx.Unlock);

            switch (gift)
            {
                case Gift.ShadowRoll:
                    HudMessages.Banner("SHADOW ROLL");
                    HudMessages.Hint("Your rolls go further and stay untouchable longer. +1 Ember Flask charge.", 6f);
                    break;
                case Gift.FlameDash:
                    HudMessages.Banner("FLAME DASH");
                    HudMessages.Hint("[Shift]  Flame Dash — a burning dash that crosses lava and singes enemies.", 6f);
                    break;
                default:
                    HudMessages.Banner("SPARK PARRY");
                    HudMessages.Hint("[R]  Spark Parry — reflect projectiles, stagger attackers.", 6f);
                    break;
            }
            Reveal();
            GameSession.Save();
        }

        private void Reveal()
        {
            if (revealOnDone != null) foreach (GameObject g in revealOnDone) if (g != null) g.SetActive(true);
            if (shard != null && Fired) shard.gameObject.SetActive(false);
        }
    }
}
