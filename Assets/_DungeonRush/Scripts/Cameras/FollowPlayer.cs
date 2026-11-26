using UnityEngine;
using DungeonRush.Player;

namespace DungeonRush.Cameras
{
    /// <summary>Keeps an object (ambient snow / embers / storm motes) centred on Kael.</summary>
    public class FollowPlayer : MonoBehaviour
    {
        public Vector3 offset = new Vector3(0f, 6f, 0f);

        private void LateUpdate()
        {
            PlayerController p = PlayerController.Instance;
            if (p != null) transform.position = p.transform.position + offset;
        }
    }
}
