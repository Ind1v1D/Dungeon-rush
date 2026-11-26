using UnityEngine;
using DungeonRush.Player;
using DungeonRush.Systems;

namespace DungeonRush.World
{
    /// <summary>Stairs/lift to the next act. Saves, then loads the next scene with a fade.</summary>
    public class LevelExit : Interactable
    {
        public string nextScene = SceneNames.Act2;
        public string prompt = "Descend";
        public bool requiresFlag;
        public string flag;

        public override string Prompt => prompt;
        public override bool CanInteract => !requiresFlag || GameSession.HasFlag(flag);

        public override void Interact(PlayerController player)
        {
            SceneFlow.GoToAct(nextScene);
        }
    }
}
