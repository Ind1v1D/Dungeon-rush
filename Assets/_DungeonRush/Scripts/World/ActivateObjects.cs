using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;

namespace DungeonRush.World
{
    /// <summary>Generic "make it so" target: shows/hides objects when triggered (bridges, hidden stairs, echoes).</summary>
    public class ActivateObjects : MonoBehaviour, ITriggerable
    {
        public GameObject[] show;
        public GameObject[] hide;
        public bool playSound = true;

        public void Trigger()
        {
            if (show != null) foreach (GameObject g in show) if (g != null) g.SetActive(true);
            if (hide != null) foreach (GameObject g in hide) if (g != null) g.SetActive(false);
            if (playSound) AudioManager.Play(Sfx.Door, 0.6f);
        }
    }
}
