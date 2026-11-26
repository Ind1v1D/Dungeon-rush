using UnityEngine;

namespace DungeonRush.Core
{
    /// <summary>
    /// Flashes a character white/red when hit and tints it while an attack is winding up
    /// (the enemy "telegraph"). Works with URP Lit (_BaseColor) and Built-in Standard (_Color).
    /// </summary>
    public class DamageFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Renderer[] renderers;
        private Color[] baseColors;
        private MaterialPropertyBlock block;

        private Color tintColor = Color.white;
        private float tintAmount;
        private Color flashColor = Color.white;
        private float flashUntil;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            baseColors = new Color[renderers.Length];
            block = new MaterialPropertyBlock();

            for (int i = 0; i < renderers.Length; i++)
            {
                Material m = renderers[i].sharedMaterial;
                if (m == null) baseColors[i] = Color.white;
                else if (m.HasProperty(BaseColorId)) baseColors[i] = m.GetColor(BaseColorId);
                else if (m.HasProperty(ColorId)) baseColors[i] = m.GetColor(ColorId);
                else baseColors[i] = Color.white;
            }
        }

        public void Flash(Color color, float duration = 0.08f)
        {
            flashColor = color;
            flashUntil = Time.time + duration;
        }

        /// <param name="amount">0 = normal colour, 1 = fully tinted.</param>
        public void SetTint(Color color, float amount)
        {
            tintColor = color;
            tintAmount = Mathf.Clamp01(amount);
        }

        private void LateUpdate()
        {
            bool flashing = Time.time < flashUntil;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = flashing ? flashColor : Color.Lerp(baseColors[i], tintColor, tintAmount);
                renderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(ColorId, c);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
