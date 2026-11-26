using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.Story
{
    /// <summary>A letter or diary page. Reading it adds it to the Codex (pause menu).</summary>
    public class Note : Interactable
    {
        public string noteId = "n_guard_log";

        public override string Prompt => GameSession.Data != null && GameSession.Data.notes.Contains(noteId) ? "Read again" : "Read the note";

        private void Update()
        {
            bool unread = GameSession.Data == null || !GameSession.Data.notes.Contains(noteId);
            if (unread && Random.value < 0.06f) Vfx.Puff(transform.position + Vector3.up * 0.6f, new Color(1f, 0.9f, 0.6f), 0.08f, 0.8f);
        }

        public override void Interact(PlayerController player)
        {
            NoteEntry? n = Lore.FindNote(noteId);
            if (n == null) return;
            bool isNew = GameSession.Data != null && !GameSession.Data.notes.Contains(noteId);
            GameSession.AddNote(noteId);
            AudioManager.Play(Sfx.UiOpen);
            GameUI.ShowNote(n.Value);
            if (isNew) HudMessages.Toast("Added to the Codex.", 1.5f);
        }
    }
}
