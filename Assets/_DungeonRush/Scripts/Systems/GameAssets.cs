using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonRush.Systems
{
    /// <summary>
    /// Materials that runtime code needs (projectiles, VFX, telegraph markers). The editor builder
    /// creates this asset in Resources/GameAssets so the materials (and their shader variants) are
    /// included in builds. Falls back to runtime-made materials if the asset is missing.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Rush/Game Assets", fileName = "GameAssets")]
    public class GameAssets : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string name;
            public Material material;
        }

        public List<Entry> materials = new List<Entry>();
        public Material particleMaterial;
        public Material ghostMaterial;
        public Material particleAdditiveMaterial;
        [Tooltip("The currency drop model (Kenney Mini Dungeon coin).")]
        public GameObject coinPrefab;

        [Header("UI (Kenney Fantasy UI Borders, CC0)")]
        public Sprite uiPanel;        // filled panel with a decorative border
        public Sprite uiFrame;        // border only, transparent centre
        public Sprite uiSlot;         // small square slot frame
        public Sprite uiDivider;      // horizontal ornament line

        private static GameAssets instance;
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static GameAssets Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<GameAssets>("GameAssets");
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            Cache.Clear();
        }

        /// <summary>Named material, e.g. "Fire", "Arrow", "Orb", "Telegraph".</summary>
        public static Material Mat(string name, Color fallbackColor, float emission = 0f)
        {
            if (Cache.TryGetValue(name, out Material m) && m != null) return m;

            GameAssets a = Instance;
            if (a != null)
                foreach (Entry e in a.materials)
                    if (e.name == name && e.material != null) { Cache[name] = e.material; return e.material; }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", fallbackColor);
            m.SetColor("_Color", fallbackColor);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", fallbackColor * emission);
            }
            Cache[name] = m;
            return m;
        }

        public static Material ParticlesAdditive
        {
            get
            {
                GameAssets a = Instance;
                if (a != null && a.particleAdditiveMaterial != null) return a.particleAdditiveMaterial;
                if (!Cache.TryGetValue("__particlesAdd", out Material m) || m == null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (s == null) s = Shader.Find("Sprites/Default");
                    m = new Material(Particles);
                    m.shader = s;
                    m.SetFloat("_Blend", 2f);
                    m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    Cache["__particlesAdd"] = m;
                }
                return m;
            }
        }

        public static Material Particles
        {
            get
            {
                GameAssets a = Instance;
                if (a != null && a.particleMaterial != null) return a.particleMaterial;
                Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (s == null) s = Shader.Find("Sprites/Default");
                if (!Cache.TryGetValue("__particles", out Material m) || m == null)
                {
                    m = new Material(s);
                    Cache["__particles"] = m;
                }
                return m;
            }
        }
    }
}
