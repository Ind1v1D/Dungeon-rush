using System;

namespace DungeonRush.Story
{
    /// <summary>
    /// Story code calls this; the UI (DialogueView) shows it. Keeps story scripts independent of UI.
    /// Non-modal lines play while you keep moving; modal ones (cutscenes) pause input until done.
    /// </summary>
    public static class DialogueBox
    {
        public interface IView
        {
            void Play(Line[] lines, bool modal, Action onDone);
            bool IsBusy { get; }
        }

        public static IView View;

        public static bool IsBusy => View != null && View.IsBusy;

        public static void Play(Line[] lines, bool modal = false, Action onDone = null)
        {
            if (View == null || lines == null || lines.Length == 0)
            {
                onDone?.Invoke();
                return;
            }
            View.Play(lines, modal, onDone);
        }

        public static void Say(Lore.Speaker speaker, string text) => Play(new[] { new Line(speaker, text) });
    }
}
