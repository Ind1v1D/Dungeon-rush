using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonRush.Player
{
    public enum TutorialAction { Move, LightAttack, HeavyAttack, Roll, Swap, Bow, Interact, Flask, Rest }

    /// <summary>
    /// Remembers which basics the player has used at least once in Act I.
    /// The tutorial gate before the throne room checks this (plan: "Act I exit check").
    /// </summary>
    public static class TutorialTracker
    {
        private static readonly HashSet<TutorialAction> Used = new HashSet<TutorialAction>();
        public static event Action<TutorialAction> ActionUsed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Used.Clear();
            ActionUsed = null;
        }

        public static void Mark(TutorialAction a)
        {
            if (Used.Add(a)) ActionUsed?.Invoke(a);
        }

        public static bool Has(TutorialAction a) => Used.Contains(a);

        public static string Label(TutorialAction a)
        {
            switch (a)
            {
                case TutorialAction.Move: return "Move [WASD]";
                case TutorialAction.LightAttack: return "Sword combo [LMB]";
                case TutorialAction.HeavyAttack: return "Heavy strike [RMB]";
                case TutorialAction.Roll: return "Dodge roll [Space]";
                case TutorialAction.Swap: return "Swap weapon [Q / 1-3]";
                case TutorialAction.Bow: return "Shoot the bow [LMB with bow]";
                case TutorialAction.Interact: return "Interact [E]";
                case TutorialAction.Flask: return "Drink the Ember Flask [F]";
                default: return "Rest at a campfire [E]";
            }
        }
    }
}
