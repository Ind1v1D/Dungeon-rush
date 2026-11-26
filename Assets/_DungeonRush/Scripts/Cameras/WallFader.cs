using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Player;
using DungeonRush.World;

namespace DungeonRush.Cameras
{
    /// <summary>
    /// The #1 isometric problem: walls between the camera and the player hide the player.
    /// Every frame this casts along the camera's view toward the player and hides any
    /// FadeableWall in the way (it keeps casting its shadow, so lighting stays the same).
    /// Put it on the camera.
    /// </summary>
    public class WallFader : MonoBehaviour
    {
        public float radius = 0.9f;
        public float castDistance = 60f;

        private readonly HashSet<FadeableWall> hidden = new HashSet<FadeableWall>();
        private readonly HashSet<FadeableWall> current = new HashSet<FadeableWall>();
        private readonly RaycastHit[] hits = new RaycastHit[32];

        private void LateUpdate()
        {
            var player = PlayerController.Instance;
            current.Clear();

            if (player != null)
            {
                // Orthographic camera: all view rays are parallel to camera forward.
                Vector3 forward = transform.forward;
                Vector3 targetPoint = player.transform.position + Vector3.up;
                Vector3 origin = targetPoint - forward * castDistance;

                int count = Physics.SphereCastNonAlloc(origin, radius, forward, hits, castDistance - 0.6f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    FadeableWall wall = hits[i].collider.GetComponentInParent<FadeableWall>();
                    if (wall != null) current.Add(wall);
                }
            }

            foreach (FadeableWall wall in current)
                if (!hidden.Contains(wall)) wall.SetHidden(true);

            foreach (FadeableWall wall in hidden)
                if (wall != null && !current.Contains(wall)) wall.SetHidden(false);

            hidden.Clear();
            hidden.UnionWith(current);
        }
    }
}
