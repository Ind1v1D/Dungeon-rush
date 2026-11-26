using UnityEngine;

namespace DungeonRush.Core
{
    /// <summary>Freezes time for a few hundredths of a second when a hit lands.</summary>
    public static class HitStop
    {
        public static void Do(float duration) => TimeControl.HitStop(duration);
    }
}
