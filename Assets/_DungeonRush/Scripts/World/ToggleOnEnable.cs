using UnityEngine;

namespace DungeonRush.World
{
    /// <summary>
    /// When this object is shown, hides others (e.g. the floor tile covering the stairwell
    /// disappears when the stairs to the basement are revealed).
    /// </summary>
    public class ToggleOnEnable : MonoBehaviour
    {
        public GameObject[] hide;

        private void OnEnable()
        {
            if (hide == null) return;
            foreach (GameObject g in hide) if (g != null) g.SetActive(false);
        }
    }
}
