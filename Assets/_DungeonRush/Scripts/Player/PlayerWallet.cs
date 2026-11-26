using System;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Systems;

namespace DungeonRush.Player
{
    /// <summary>Embers: the game's coins and XP. Stored in the session so they survive death and scene loads.</summary>
    public class PlayerWallet : MonoBehaviour
    {
        public int Embers => GameSession.Embers;
        public event Action<int> Changed;

        public void Add(int amount)
        {
            if (amount <= 0) return;
            GameSession.Embers += amount;
            AudioManager.Play(Sfx.Embers, 0.4f);
            Changed?.Invoke(Embers);
        }

        public bool TrySpend(int amount)
        {
            if (amount > Embers) return false;
            GameSession.Embers -= amount;
            Changed?.Invoke(Embers);
            return true;
        }
    }
}
