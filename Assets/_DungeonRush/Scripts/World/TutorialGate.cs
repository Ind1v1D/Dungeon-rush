using System.Text;
using UnityEngine;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// Act I exit check: a sealed door that opens only once the player has used every basic at
    /// least once. Interacting lists what is still missing, so nobody is stuck guessing.
    /// </summary>
    public class TutorialGate : Interactable
    {
        public Door door;
        public TutorialAction[] required =
        {
            TutorialAction.Move, TutorialAction.LightAttack, TutorialAction.HeavyAttack, TutorialAction.Roll,
            TutorialAction.Swap, TutorialAction.Bow, TutorialAction.Rest,
        };
        public string persistentId = "act1_tutorial_gate";

        private bool open;

        public override bool CanInteract => !open;
        public override string Prompt => "Touch the frozen seal";

        private void Start()
        {
            if (GameSession.HasFlag(persistentId) || !GameSettings.TutorialHints)
            {
                // Replaying with hints off (or after a reload): no gate.
                OpenGate(true);
            }
        }

        private void Update()
        {
            if (open) return;
            foreach (TutorialAction a in required) if (!TutorialTracker.Has(a)) return;
            OpenGate(false);
        }

        private void OpenGate(bool silent)
        {
            open = true;
            GameSession.SetFlag(persistentId);
            if (door != null) door.Open(silent);
            if (!silent) HudMessages.Toast("The frozen seal melts. Cinder: \"You're ready.\"", 3f);
        }

        public override void Interact(PlayerController player)
        {
            var sb = new StringBuilder("The seal is cold. Still to practise:\n");
            foreach (TutorialAction a in required)
                if (!TutorialTracker.Has(a)) sb.Append("•  ").Append(TutorialTracker.Label(a)).Append('\n');
            HudMessages.Toast(sb.ToString().TrimEnd(), 5f);
        }
    }
}
