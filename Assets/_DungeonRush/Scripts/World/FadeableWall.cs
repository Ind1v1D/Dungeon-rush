using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonRush.World
{
    /// <summary>Marks walls/pillars that the WallFader may hide when they block the view.</summary>
    public class FadeableWall : MonoBehaviour
    {
        private Renderer[] renderers;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
        }

        public void SetHidden(bool hide)
        {
            if (renderers == null) Awake();
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }
    }
}
