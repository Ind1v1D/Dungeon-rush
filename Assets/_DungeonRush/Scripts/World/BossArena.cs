using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Core;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Story;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// Boss room: entering seals the door and wakes the boss (after an optional line of dialogue).
    /// If Kael dies, the boss resets and the door reopens so the walk back from the campfire is short.
    /// </summary>
    public class BossArena : ZoneTrigger
    {
        public BossBase boss;
        public Door[] sealDoors;
        public Door[] openOnDefeat;
        public MonoBehaviour[] onDefeated;
        public string introDialogueId;
        public Music musicAfter = Music.None;
        public string bannerText = "";
        [Header("Intro cutscene")]
        public string bossTitle = "";
        public string bossSubtitle = "";

        protected override void Start()
        {
            once = false;
            base.Start();
            GameManager.PlayerRespawned += OnRespawned;
            if (boss != null)
            {
                boss.OnDefeated += HandleDefeated;
                if (Systems.GameSession.HasFlag(boss.defeatedFlag))
                {
                    foreach (Door d in openOnDefeat) if (d != null) d.Open(true);
                    foreach (Door d in sealDoors) if (d != null) d.Open(true);
                }
            }
        }

        private void OnDestroy() => GameManager.PlayerRespawned -= OnRespawned;

        protected override void OnPlayerEnter(PlayerController p)
        {
            if (boss == null || boss.Defeated || boss.Engaged) return;
            foreach (Door d in sealDoors) if (d != null) d.Close();

            // First meeting: the full cinematic. Retries after a death: just the title card.
            string seenFlag = "cs_" + boss.defeatedFlag;
            bool full = !Systems.GameSession.HasFlag(seenFlag);
            Systems.GameSession.SetFlag(seenFlag);
            Line[] lines = null;
            if (!string.IsNullOrEmpty(introDialogueId) && !Systems.GameSession.HasFlag("intro_" + introDialogueId))
            {
                Systems.GameSession.SetFlag("intro_" + introDialogueId);
                lines = Lore.Get(introDialogueId);
            }
            string title = !string.IsNullOrEmpty(bossTitle) ? bossTitle : (!string.IsNullOrEmpty(bannerText) ? bannerText : boss.bossName.ToUpper());
            Cutscene.BossIntro(boss, title, bossSubtitle, lines, full, () => boss.Engage());
        }

        private void OnRespawned()
        {
            if (boss == null || boss.Defeated) return;
            boss.ResetBoss();
            foreach (Door d in sealDoors) if (d != null) d.Open(true);
            playerInside = false;
        }

        private void HandleDefeated()
        {
            foreach (Door d in sealDoors) if (d != null) d.Open();
            foreach (Door d in openOnDefeat) if (d != null) d.Open();
            AudioManager.PlayMusic(musicAfter);
            HudMessages.Banner(boss.bossName.ToUpper() + " FALLS");
            Systems.GameSession.Save();
            FireTargets(onDefeated);
        }
    }
}
