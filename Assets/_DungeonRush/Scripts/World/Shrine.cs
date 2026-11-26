using UnityEngine;
using DungeonRush.Player;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>Pick 1 of 3 temporary boosts. The boon lasts until Kael dies.</summary>
    public class Shrine : Interactable
    {
        public Light shrineLight;

        public override string Prompt => "Pray at the shrine";

        private void Update()
        {
            if (shrineLight != null) shrineLight.intensity = 2f + Mathf.Sin(Time.time * 2f) * 0.5f;
        }

        public override void Interact(PlayerController player)
        {
            GameUI.OpenShrineMenu();
        }
    }
}
