using UnityEngine;
using DungeonRush.Combat;

namespace DungeonRush.Story
{
    /// <summary>Plays a dialogue when triggered by an arena, switch or boss (e.g. the thawed servant).</summary>
    public class DialoguePlayer : MonoBehaviour, ITriggerable
    {
        public string dialogueId;
        public bool modal;
        public float delay = 0.8f;

        public void Trigger()
        {
            if (delay > 0f) Invoke(nameof(Play), delay);
            else Play();
        }

        private void Play() => DialogueBox.Play(Lore.Get(dialogueId), modal);
    }
}
