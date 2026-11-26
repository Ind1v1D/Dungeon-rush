using UnityEngine;
using DungeonRush.Player;
using DungeonRush.World;

namespace DungeonRush.Story
{
    /// <summary>Plays a dialogue the first time Kael walks into the box.</summary>
    public class StoryTrigger : ZoneTrigger
    {
        public string dialogueId;
        public bool modal;

        [Header("Shard meeting cutscene (optional)")]
        public ShardGuide shard;
        public string cutsceneTitle;
        public string cutsceneSubtitle;

        protected override void Fire()
        {
            if (shard != null)
            {
                Cutscene.ShardMeeting(shard, cutsceneTitle, cutsceneSubtitle, Lore.Get(dialogueId), () => FireTargets(targets));
                return;
            }
            DialogueBox.Play(Lore.Get(dialogueId), modal, () => FireTargets(targets));
        }
    }
}
