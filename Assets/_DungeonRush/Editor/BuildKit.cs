using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Story;
using DungeonRush.Systems;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// Building blocks for the level builders: palette materials, rooms, doors, props, the player,
    /// every enemy, lighting and post-processing. Everything is greybox primitives coloured from the
    /// Palette (art bible), so swapping in KayKit/Quaternius models later only replaces visuals.
    /// </summary>
    public static class BuildKit
    {
        public const string Root = "Assets/_DungeonRush";
        /// <summary>Root of all builder output. Each kind of asset has its own subfolder below.</summary>
        public const string Gen = Root + "/Generated";
        public const string GenMaterials = Gen + "/Materials";
        public const string GenAnimators = Gen + "/Animators";
        public const string GenEnemyData = Gen + "/EnemyData";
        public const string GenPostProcessing = Gen + "/PostProcessing";
        public const string GenTextures = Gen + "/Textures";
        public const string GenMeshes = Gen + "/Meshes";
        public const string SceneDir = Root + "/Scenes";

        public static Material Floor, Wall, Trim, Prop;
        private static int actIndex;

        public static Material Mat(string name, Color color, float emission = 0f, float smoothness = 0.12f)
        {
            EnsureGenFolder(GenMaterials);
            string path = $"{GenMaterials}/M_{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material TransparentMat(string name, Color color, float emission)
        {
            Material m = Mat(name, color, emission);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void UseAct(int act)
        {
            actIndex = act;
            switch (act)
            {
                case 2:
                    Floor = Mat("A2_Floor", Palette.IronFloor);
                    Wall = Mat("A2_Wall", Palette.IronWall);
                    Trim = Mat("A2_Trim", Palette.IronTrim);
                    Prop = Mat("A2_Prop", Palette.Wood);
                    break;
                case 3:
                    Floor = Mat("A3_Floor", Palette.VoidFloor);
                    Wall = Mat("A3_Wall", Palette.VoidWall);
                    Trim = Mat("A3_Trim", Palette.VoidTrim);
                    Prop = Mat("A3_Prop", Palette.VoidTrim);
                    break;
                default:
                    Floor = Mat("A1_Floor", Palette.FrostFloor);
                    Wall = Mat("A1_Wall", Palette.FrostWall);
                    Trim = Mat("A1_Trim", Palette.FrostTrim);
                    Prop = Mat("A1_Prop", Palette.Wood);
                    break;
            }
            if (KK.Available) KKBuild.UseAct(act);
        }

        public static Material Ember => Mat("Ember", Palette.Ember, 4f);
        public static Material Gold => Mat("Gold", Palette.Gold, 0.4f, 0.5f);
        public static Material Steel => Mat("Steel", Palette.Steel, 0f, 0.6f);
        public static Material Iron => Mat("Iron", new Color(0.18f, 0.17f, 0.17f), 0f, 0.4f);
        public static Material IceMat => Mat("Frozen", Palette.Ice, 0.25f, 0.8f);
        public static Material Stone => Mat("Stone", new Color(0.36f, 0.35f, 0.38f));
        public static Material LavaHot => Mat("Lava", Palette.Lava, 3f);
        public static Material LavaCool => Mat("LavaCool", Palette.LavaCool);
        public static Material Dark => Mat("Pit", new Color(0.01f, 0.01f, 0.02f));

        /// <summary>Resources/GameAssets: the materials runtime code needs, so builds include them.</summary>
        public static void BuildGameAssets()
        {
            EnsureFolder(Root, "Resources");
            string path = Root + "/Resources/GameAssets.asset";
            GameAssets a = AssetDatabase.LoadAssetAtPath<GameAssets>(path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<GameAssets>();
                AssetDatabase.CreateAsset(a, path);
            }
            a.materials = new List<GameAssets.Entry>();
            void Add(string n, Material m) => a.materials.Add(new GameAssets.Entry { name = n, material = m });
            Add("Fire", Mat("Fire", new Color(1f, 0.45f, 0.1f), 4f));
            Add("EnemyFire", Mat("EnemyFire", new Color(1f, 0.25f, 0.05f), 3f));
            Add("Orb", Mat("Orb", Palette.Storm, 4f));
            Add("Arrow", Mat("Arrow", new Color(0.85f, 0.75f, 0.55f), 0.5f));
            Add("ArrowCharged", Mat("ArrowCharged", Palette.Gold, 3f));
            Add("Telegraph", Mat("Telegraph", Palette.Telegraph, 2.5f));
            Add("TelegraphDim", Mat("TelegraphDim", new Color(0.35f, 0.04f, 0.02f), 0.6f));
            Add("Lava", LavaHot);
            Add("VentIdle", Mat("VentIdle", new Color(0.25f, 0.08f, 0.03f), 0.5f));
            Add("VentWarn", Mat("VentWarn", new Color(1f, 0.4f, 0.05f), 2f));
            Add("Ember", Ember);
            Add("Parry", Mat("Parry", Palette.Gold, 2f));
            Add("SwitchOn", Mat("SwitchOn", Palette.Gold, 3f));
            Add("Coin", Mat("Coin", new Color(1f, 0.7f, 0.18f), 0.35f, 0.75f));
            if (KN.Available) a.coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KN.Base + "/MiniDungeon/coin.glb");
            a.uiPanel = UiSprite("Default/Panel/panel-000.png");
            a.uiFrame = UiSprite("Default/Border/panel-border-000.png");
            a.uiSlot = UiSprite("Default/Border/panel-border-019.png");
            a.uiDivider = UiSprite("Default/Divider Fade/divider-fade-000.png", false);

            Texture2D soft = SoftDot();
            Material particles = AssetDatabase.LoadAssetAtPath<Material>(GenMaterials + "/M_Particles.mat");
            if (particles == null)
            {
                particles = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(particles, GenMaterials + "/M_Particles.mat");
            }
            particles.SetTexture("_BaseMap", soft);
            particles.SetFloat("_Surface", 1f);
            particles.SetFloat("_Blend", 0f);
            particles.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            particles.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            particles.SetFloat("_ZWrite", 0f);
            particles.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particles.SetOverrideTag("RenderType", "Transparent");
            particles.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(particles);
            a.particleMaterial = particles;

            Material additive = AssetDatabase.LoadAssetAtPath<Material>(GenMaterials + "/M_ParticlesAdditive.mat");
            if (additive == null)
            {
                additive = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(additive, GenMaterials + "/M_ParticlesAdditive.mat");
            }
            additive.SetTexture("_BaseMap", soft);
            additive.SetFloat("_Surface", 1f);
            additive.SetFloat("_Blend", 2f);
            additive.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            additive.SetFloat("_DstBlend", (float)BlendMode.One);
            additive.SetFloat("_ZWrite", 0f);
            additive.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            additive.SetOverrideTag("RenderType", "Transparent");
            additive.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(additive);
            a.particleAdditiveMaterial = additive;
            a.ghostMaterial = Ghost;
            EditorUtility.SetDirty(a);
        }

        /// <summary>Imports a Kenney Fantasy UI Borders PNG as a 9-sliced, crisp sprite.</summary>
        private static Sprite UiSprite(string rel, bool sliced = true)
        {
            string path = KN.Base + "/UI/" + rel;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            bool dirty = importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.filterMode != FilterMode.Point
                         || (sliced && importer.spriteBorder != new Vector4(16f, 16f, 16f, 16f));
            if (dirty)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                if (sliced) importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Material Ghost => TransparentMat("Ghost", new Color(0.6f, 0.8f, 1f, 0.45f), 1.2f);

        private static Texture2D SoftDot()
        {
            EnsureGenFolder(GenTextures);
            string path = GenTextures + "/T_SoftDot.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f)) / 16f;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        public static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent,
            bool collider = true, Vector3? euler = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            else if (type == PrimitiveType.Cylinder)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.AddComponent<BoxCollider>();
            }
            return go;
        }

        public static Transform Group(string name, Transform parent = null, Vector3? pos = null)
        {
            var t = new GameObject(name).transform;
            if (parent != null) t.SetParent(parent, false);
            t.localPosition = pos ?? Vector3.zero;
            return t;
        }

        public static GameObject WallBlock(Transform parent, string name, Vector3 center, Vector3 size)
        {
            if (KK.Available) return KKBuild.Wall(parent, name, center, size);
            GameObject w = Prim(PrimitiveType.Cube, name, center, size, Wall, parent);
            w.AddComponent<FadeableWall>();
            Vector3 trimSize = new Vector3(size.x + 0.12f, 0.35f, size.z + 0.12f);
            Prim(PrimitiveType.Cube, "Trim", new Vector3(center.x, 0.17f, center.z), trimSize, Trim, parent, false);
            Prim(PrimitiveType.Cube, "Cap", new Vector3(center.x, center.y + size.y * 0.5f + 0.08f, center.z),
                new Vector3(size.x + 0.15f, 0.16f, size.z + 0.15f), Trim, w.transform.parent, false).AddComponent<FadeableWall>();
            return w;
        }

        public struct RoomInfo
        {
            public Vector3 Center;
            public float Width, Depth;
            public float NorthZ => Center.z + Depth * 0.5f;
            public float SouthZ => Center.z - Depth * 0.5f;
            public float EastX => Center.x + Width * 0.5f;
            public float WestX => Center.x - Width * 0.5f;
        }

        /// <summary>
        /// A room: floor + four walls 3 m high. Openings (width, 0 = none) are centred on each side
        /// unless an offset is given.
        /// </summary>
        public static RoomInfo Room(Transform parent, string name, Vector3 center, float width, float depth,
            float north = 4f, float south = 4f, float east = 0f, float west = 0f, bool floor = true, float eastOffset = 0f)
        {
            Transform t = Group(name, parent);
            var info = new RoomInfo { Center = center, Width = width, Depth = depth };
            if (floor) FloorSlab(t, "Floor", center, width, depth);
            const float h = 3f;
            SideX(t, "North", center.z + depth * 0.5f + 0.5f, center.x, width + 2f, north, 0f, h);
            SideX(t, "South", center.z - depth * 0.5f - 0.5f, center.x, width + 2f, south, 0f, h);
            SideZ(t, "East", center.x + width * 0.5f + 0.5f, center.z, depth, east, eastOffset, h);
            SideZ(t, "West", center.x - width * 0.5f - 0.5f, center.z, depth, west, 0f, h);

            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    if (KK.Available) KKBuild.Pillar(t, new Vector3(center.x + sx * (width * 0.5f + 0.5f), 0f, center.z + sz * (depth * 0.5f + 0.5f)), 3.4f, 1.4f);
                    else Prim(PrimitiveType.Cube, "CornerPillar", new Vector3(center.x + sx * (width * 0.5f + 0.5f), 1.7f, center.z + sz * (depth * 0.5f + 0.5f)),
                        new Vector3(1.4f, 3.4f, 1.4f), Trim, t).AddComponent<FadeableWall>();
            return info;
        }

        /// <summary>Walkable floor: an invisible-or-plain slab collider, tiled with KayKit floor tiles when available.</summary>
        public static GameObject FloorSlab(Transform parent, string name, Vector3 center, float width, float depth)
        {
            GameObject slab = Prim(PrimitiveType.Cube, name, center + Vector3.down * 0.5f, new Vector3(width, 1f, depth), Floor, parent);
            if (KK.Available)
            {
                slab.GetComponent<Renderer>().enabled = false;
                // Subtle stone backing just below the tile surface so beveled edges or room joins never reveal black void lines.
                Prim(PrimitiveType.Cube, name + "_Backing", center + new Vector3(0f, -0.14f, 0f), new Vector3(width + 0.2f, 0.1f, depth + 0.2f), Floor, parent, false);
                KKBuild.Tiles(parent, center, width, depth);
            }
            return slab;
        }

        private static void SideX(Transform t, string name, float z, float cx, float length, float gap, float offset, float h)
        {
            if (gap <= 0f)
            {
                WallBlock(t, name, new Vector3(cx, h * 0.5f, z), new Vector3(length, h, 1f));
                return;
            }
            float left = (cx - length * 0.5f);
            float gapL = cx + offset - gap * 0.5f;
            float gapR = cx + offset + gap * 0.5f;
            float right = cx + length * 0.5f;
            if (gapL - left > 0.05f) WallBlock(t, name + "_A", new Vector3((left + gapL) * 0.5f, h * 0.5f, z), new Vector3(gapL - left, h, 1f));
            if (right - gapR > 0.05f) WallBlock(t, name + "_B", new Vector3((gapR + right) * 0.5f, h * 0.5f, z), new Vector3(right - gapR, h, 1f));
        }

        private static void SideZ(Transform t, string name, float x, float cz, float length, float gap, float offset, float h)
        {
            if (gap <= 0f)
            {
                WallBlock(t, name, new Vector3(x, h * 0.5f, cz), new Vector3(1f, h, length));
                return;
            }
            float bottom = cz - length * 0.5f;
            float gapB = cz + offset - gap * 0.5f;
            float gapT = cz + offset + gap * 0.5f;
            float top = cz + length * 0.5f;
            if (gapB - bottom > 0.05f) WallBlock(t, name + "_A", new Vector3(x, h * 0.5f, (bottom + gapB) * 0.5f), new Vector3(1f, h, gapB - bottom));
            if (top - gapT > 0.05f) WallBlock(t, name + "_B", new Vector3(x, h * 0.5f, (gapT + top) * 0.5f), new Vector3(1f, h, top - gapT));
        }

        /// <summary>A corridor along Z between two rooms (x = 0).</summary>
        public static void Corridor(Transform parent, float z1, float z2, float width = 4f, float x = 0f)
        {
            Transform t = Group("Corridor", parent);
            float len = z2 - z1;
            float cz = (z1 + z2) * 0.5f;
            FloorSlab(t, "Floor", new Vector3(x, 0f, cz), width, len + 0.02f);
            WallBlock(t, "Side_W", new Vector3(x - width * 0.5f - 0.5f, 1.5f, cz), new Vector3(1f, 3f, len));
            WallBlock(t, "Side_E", new Vector3(x + width * 0.5f + 0.5f, 1.5f, cz), new Vector3(1f, 3f, len));
        }

        public static Door Door(Transform parent, string name, Vector3 pos, float width, bool alongX = true, string id = null, bool startsOpen = false)
        {
            Transform root = Group(name, parent, pos);
            GameObject slab = Prim(PrimitiveType.Cube, "Gate", new Vector3(0f, 1.5f, 0f), alongX ? new Vector3(width, 3f, 0.4f) : new Vector3(0.4f, 3f, width), Iron, root);
            if (KN.Available)
            {
                slab.GetComponent<Renderer>().enabled = false;
                GameObject gate = KN.PlaceBox("Castle/metal-gate.glb", root, Vector3.zero, alongX ? 0f : 90f, new Vector3(width, 3.05f, 0.36f), KN.Iron);
                if (gate != null)
                {
                    foreach (Transform t in gate.GetComponentsInChildren<Transform>(true))
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    gate.AddComponent<FadeableWall>();
                }
            }
            else
            {
                int bars = Mathf.Max(2, Mathf.RoundToInt(width / 0.7f));
                for (int i = 0; i < bars; i++)
                {
                    float o = -width * 0.5f + (i + 0.5f) * width / bars;
                    Prim(PrimitiveType.Cube, "Bar", alongX ? new Vector3(o, 1.5f, -0.25f) : new Vector3(-0.25f, 1.5f, o),
                        new Vector3(0.12f, 3f, 0.12f), Trim, root, false);
                }
                slab.AddComponent<FadeableWall>();
            }
            var d = root.gameObject.AddComponent<Door>();
            d.persistentId = id;
            d.startsOpen = startsOpen;
            return d;
        }

        public static Brazier Brazier(Transform parent, Vector3 pos, bool lit, bool requiresFire = false, string id = null, float range = 8f)
        {
            Transform root = Group("Brazier", parent, pos);
            if (KN.Available) return KenneyBrazier(root, lit, requiresFire, id, range);
            Prim(PrimitiveType.Cylinder, "Stand", new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.45f, 0.35f), Iron, root);
            Prim(PrimitiveType.Cylinder, "Bowl", new Vector3(0f, 0.95f, 0f), new Vector3(0.9f, 0.12f, 0.9f), Trim, root, false);
            GameObject coals = Prim(PrimitiveType.Sphere, "Coals", new Vector3(0f, 1.0f, 0f), new Vector3(0.6f, 0.15f, 0.6f), Mat("Coals", new Color(0.15f, 0.1f, 0.08f)), root, false);
            coals.name = "Coals";
            GameObject flame = Prim(PrimitiveType.Sphere, "Flame", new Vector3(0f, 1.25f, 0f), new Vector3(0.45f, 0.6f, 0.45f), Ember, root, false);
            Light l = PointLight(root, new Vector3(0f, 1.9f, 0f), Palette.Ember, range, 2.6f);
            if (requiresFire)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    Prim(PrimitiveType.Cube, "CageBar", new Vector3(Mathf.Cos(a) * 0.75f, 1.1f, Mathf.Sin(a) * 0.75f), new Vector3(0.08f, 2.2f, 0.08f), Iron, root);
                }
                Prim(PrimitiveType.Cylinder, "CageTop", new Vector3(0f, 2.2f, 0f), new Vector3(1.6f, 0.05f, 1.6f), Iron, root, false);
            }
            var b = root.gameObject.AddComponent<Brazier>();
            b.flame = flame;
            b.flameLight = l;
            b.startsLit = lit;
            b.requiresFire = requiresFire;
            b.persistentId = id;
            b.range = 2.2f;
            return b;
        }

        /// <summary>Brazier from assets: Kenney Graveyard fire basket (+ iron fence bars for the caged ones), real fire.</summary>
        private static Brazier KenneyBrazier(Transform root, bool lit, bool requiresFire, string id, float range)
        {
            GameObject basket = KN.Place("Graveyard/fire-basket.glb", root, Vector3.zero, 0f, 1.05f, false, KN.Iron, true);
            float top = KN.TopY(basket) - root.position.y;
            GameObject flame = Combat.FireFx.CreateFlame(root, new Vector3(0f, top - 0.1f, 0f), 0.6f);
            flame.AddComponent<FlameFlicker>();
            Light l = PointLight(root, new Vector3(0f, top + 0.6f, 0f), Palette.Ember, range, 2.6f);
            l.shadows = LightShadows.None;
            if (requiresFire)
            {
                Material iron = KN.Iron;
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    KN.Place("Graveyard/iron-fence-bar.glb", root, new Vector3(Mathf.Cos(a) * 0.8f, 0f, Mathf.Sin(a) * 0.8f), -a * Mathf.Rad2Deg + 90f, 2.3f, true, iron, true);
                }
            }
            var b = root.gameObject.AddComponent<Brazier>();
            b.flame = flame;
            b.flameLight = l;
            b.startsLit = lit;
            b.requiresFire = requiresFire;
            b.persistentId = id;
            b.range = 2.2f;
            return b;
        }

        public static Light PointLight(Transform parent, Vector3 localPos, Color color, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = localPos;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        public static Campfire Campfire(Transform parent, Vector3 pos, string id)
        {
            Transform root = Group("Campfire_" + id, parent, pos);
            if (KN.Available) return KenneyCampfire(root, id);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Prim(PrimitiveType.Sphere, "Stone", new Vector3(Mathf.Cos(a) * 0.65f, 0.12f, Mathf.Sin(a) * 0.65f), new Vector3(0.35f, 0.25f, 0.3f), Stone, root, false);
            }
            Prim(PrimitiveType.Cube, "Log", new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 0.15f, 0.18f), Prop, root, false, new Vector3(0f, 30f, 0f));
            Prim(PrimitiveType.Cube, "Log", new Vector3(0f, 0.2f, 0f), new Vector3(0.9f, 0.15f, 0.18f), Prop, root, false, new Vector3(0f, -40f, 0f));
            GameObject flame = Prim(PrimitiveType.Sphere, "Flame", new Vector3(0f, 0.55f, 0f), new Vector3(0.5f, 0.8f, 0.5f), Ember, root, false);
            Prim(PrimitiveType.Cylinder, "Blocker", new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.4f, 1.2f), Stone, root).GetComponent<Renderer>().enabled = false;
            Light l = PointLight(root, new Vector3(0f, 1.5f, 0f), new Color(1f, 0.62f, 0.3f), 11f, 3.2f);
            l.shadows = LightShadows.Soft;
            Transform spawn = Group("RespawnPoint", root, new Vector3(0f, 0f, -1.8f));
            var c = root.gameObject.AddComponent<Campfire>();
            c.id = id;
            c.fireLight = l;
            c.flame = flame;
            c.respawnPoint = spawn;
            c.range = 2.6f;
            return c;
        }

        /// <summary>Campfire from assets: Kenney Survival campfire pit + logs and rocks, particle fire, smoke when out.</summary>
        private static Campfire KenneyCampfire(Transform root, string id)
        {
            KN.Place("Survival/campfire-pit.glb", root, Vector3.zero, Random.Range(0f, 360f), 1.7f);
            KN.Place("Survival/resource-wood.glb", root, new Vector3(1.35f, 0f, 0.6f), 30f, 0.9f);
            KN.Place("Survival/rock-a.glb", root, new Vector3(-1.3f, 0f, 0.7f), 0f, 0.6f);
            KN.Place("Survival/rock-c.glb", root, new Vector3(-0.9f, 0f, -1.2f), 90f, 0.45f);
            GameObject flame = Combat.FireFx.CreateFlame(root, new Vector3(0f, 0.15f, 0f), 1f);
            GameObject smolder = Combat.FireFx.CreateSmolder(root, new Vector3(0f, 0.15f, 0f), 1f);
            smolder.SetActive(false);
            Prim(PrimitiveType.Cylinder, "Blocker", new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.4f, 1.2f), Stone, root).GetComponent<Renderer>().enabled = false;
            Light l = PointLight(root, new Vector3(0f, 1.4f, 0f), new Color(1f, 0.6f, 0.28f), 12f, 3.4f);
            l.shadows = LightShadows.Soft;
            Transform spawn = Group("RespawnPoint", root, new Vector3(0f, 0f, -1.8f));
            var c = root.gameObject.AddComponent<Campfire>();
            c.id = id;
            c.fireLight = l;
            c.flame = flame;
            c.smolder = smolder;
            c.respawnPoint = spawn;
            c.range = 2.6f;
            return c;
        }

        public static Note Note(Transform parent, Vector3 pos, string noteId)
        {
            Transform root = Group("Note_" + noteId, parent, pos);
            if (KK.Available)
            {
                Prim(PrimitiveType.Cube, "Blocker", new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.6f), Prop, root).GetComponent<Renderer>().enabled = false;
                KKBuild.Prop(root, KK.D("table_small"), Vector3.zero, 0f, 0.8f, false);
                KKBuild.Prop(root, KK.F("book_single"), new Vector3(0f, 0.68f, 0f), 15f, 0.9f, false);
                if (KN.Available) KN.Place("Graveyard/candle.glb", root, new Vector3(0.3f, 0.68f, 0.1f), 0f, 0.25f, true);
                PointLight(root, new Vector3(0.2f, 1.3f, 0.2f), new Color(1f, 0.78f, 0.45f), 3f, 1.2f);
                var kn = root.gameObject.AddComponent<Note>();
                kn.noteId = noteId;
                kn.range = 2f;
                return kn;
            }
            Prim(PrimitiveType.Cube, "Lectern", new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.9f, 0.4f), Prop, root);
            Prim(PrimitiveType.Cube, "Page", new Vector3(0f, 0.93f, 0f), new Vector3(0.45f, 0.03f, 0.32f), Mat("Paper", Palette.Parchment, 0.6f), root, false, new Vector3(-15f, 0f, 0f));
            var n = root.gameObject.AddComponent<Note>();
            n.noteId = noteId;
            n.range = 2f;
            return n;
        }

        public static GameObject FrozenPerson(Transform parent, Vector3 pos, float yaw, string frozenId, float scale = 1f, Material mat = null, bool inspectable = true, float lean = 18f)
        {
            Transform root = Group("Frozen_" + frozenId, parent, pos);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (KK.Available)
            {
                KKBuild.Frozen(root, frozenId, scale, mat);
                if (inspectable)
                {
                    var ins = root.gameObject.AddComponent<Inspectable>();
                    ins.frozenId = frozenId;
                    ins.range = 1.9f;
                }
                return root.gameObject;
            }
            root.localScale = Vector3.one * scale;
            Material m = mat != null ? mat : IceMat;
            Transform body = Group("Body", root);
            body.localRotation = Quaternion.Euler(lean, 0f, 0f);
            Prim(PrimitiveType.Capsule, "Torso", new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 0.75f, 0.5f), m, body);
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 1.7f, 0.05f), Vector3.one * 0.38f, m, body, false);
            Prim(PrimitiveType.Capsule, "ArmL", new Vector3(-0.32f, 1.2f, 0.3f), new Vector3(0.16f, 0.38f, 0.16f), m, body, false, new Vector3(70f, 0f, 10f));
            Prim(PrimitiveType.Capsule, "ArmR", new Vector3(0.32f, 1.2f, 0.3f), new Vector3(0.16f, 0.38f, 0.16f), m, body, false, new Vector3(70f, 0f, -10f));
            Prim(PrimitiveType.Cylinder, "IceBase", new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.05f, 1f), m, root, false);
            if (inspectable)
            {
                var i = root.gameObject.AddComponent<Inspectable>();
                i.frozenId = frozenId;
                i.range = 1.9f;
            }
            return root.gameObject;
        }

        public static void Crate(Transform parent, Vector3 pos, int embers = 3)
        {
            if (KK.Available)
            {
                GameObject k = KKBuild.Crate(parent, pos);
                k.AddComponent<BreakableCrate>().embers = embers;
                return;
            }
            GameObject c = Prim(PrimitiveType.Cube, "Crate", pos + Vector3.up * 0.4f, Vector3.one * 0.8f, Prop, parent, true, new Vector3(0f, Random.Range(0f, 40f), 0f));
            Prim(PrimitiveType.Cube, "Band", Vector3.zero, new Vector3(1.04f, 0.15f, 1.04f), Trim, c.transform, false);
            var crate = c.AddComponent<BreakableCrate>();
            crate.embers = embers;
        }

        public static void Pillar(Transform parent, Vector3 pos, float height = 3.2f)
        {
            if (KK.Available) { KKBuild.Pillar(parent, pos, height, 1.1f); return; }
            Prim(PrimitiveType.Cube, "Pillar", pos + Vector3.up * height * 0.5f, new Vector3(1f, height, 1f), Trim, parent).AddComponent<FadeableWall>();
            Prim(PrimitiveType.Cube, "PillarBase", pos + Vector3.up * 0.15f, new Vector3(1.3f, 0.3f, 1.3f), Wall, parent, false);
        }

        public static Transform Waypoint(Transform parent, Vector3 pos) => Group("Waypoint", parent, pos);

        public static T Zone<T>(Transform parent, string name, Vector3 center, Vector3 size) where T : ZoneTrigger
        {
            Transform t = Group(name, parent, center);
            var z = t.gameObject.AddComponent<T>();
            z.size = size;
            return z;
        }

        public static StoryTrigger StoryZone(Transform parent, Vector3 center, Vector3 size, string id, bool modal = false)
        {
            var s = Zone<StoryTrigger>(parent, "Story_" + id, center, size);
            s.dialogueId = id;
            s.modal = modal;
            s.persistentId = "story_" + id;
            return s;
        }

        public static PlayerController SpawnPlayer(Vector3 pos)
        {
            var player = new GameObject("Player") { tag = "Player" };
            player.transform.position = pos;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            if (KK.Available) return KaelWithModel(player);

            Material cloak = Mat("KaelCloak", Palette.KaelCloak, 0.1f);
            Material body = Mat("KaelBody", Palette.KaelBody);

            Transform visual = Group("Visual", player.transform, new Vector3(0f, 0.9f, 0f));
            Prim(PrimitiveType.Capsule, "Body", Vector3.zero, new Vector3(0.75f, 0.85f, 0.7f), body, visual, false);
            Prim(PrimitiveType.Cube, "Cloak", new Vector3(0f, 0.05f, -0.3f), new Vector3(0.85f, 1.4f, 0.12f), cloak, visual, false, new Vector3(-8f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 0.95f, 0f), Vector3.one * 0.45f, Mat("KaelSkin", new Color(0.86f, 0.68f, 0.52f)), visual, false);
            Prim(PrimitiveType.Sphere, "Hood", new Vector3(0f, 1.0f, -0.07f), new Vector3(0.52f, 0.5f, 0.5f), cloak, visual, false);
            Prim(PrimitiveType.Cube, "Pauldron", new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 0.18f, 0.55f), Gold, visual, false);
            Prim(PrimitiveType.Sphere, "EmberCore", new Vector3(0f, 0.3f, 0.33f), Vector3.one * 0.22f, Ember, visual, false);
            PointLight(visual, new Vector3(0f, 0.6f, 0.3f), new Color(1f, 0.7f, 0.4f), 5f, 1.4f);

            Transform pivot = Group("WeaponPivot", visual, new Vector3(0.32f, 0.05f, 0.1f));
            pivot.localRotation = Quaternion.Euler(0f, 35f, 0f);
            Transform sword = Group("Sword", pivot);
            Prim(PrimitiveType.Cube, "Blade", new Vector3(0f, 0f, 0.8f), new Vector3(0.08f, 0.04f, 1.25f), Steel, sword, false);
            Prim(PrimitiveType.Cube, "Guard", new Vector3(0f, 0f, 0.15f), new Vector3(0.36f, 0.08f, 0.08f), Gold, sword, false);

            Transform bow = Group("Bow", visual, new Vector3(-0.35f, 0.15f, 0.35f));
            Material wood = Mat("Wood", Palette.Wood);
            Prim(PrimitiveType.Cube, "Grip", Vector3.zero, new Vector3(0.07f, 0.4f, 0.07f), wood, bow, false);
            Prim(PrimitiveType.Cube, "LimbTop", new Vector3(0f, 0.42f, -0.08f), new Vector3(0.06f, 0.5f, 0.06f), wood, bow, false, new Vector3(-20f, 0f, 0f));
            Prim(PrimitiveType.Cube, "LimbBottom", new Vector3(0f, -0.42f, -0.08f), new Vector3(0.06f, 0.5f, 0.06f), wood, bow, false, new Vector3(20f, 0f, 0f));
            Prim(PrimitiveType.Cube, "String", new Vector3(0f, 0f, -0.2f), new Vector3(0.015f, 1.25f, 0.015f), Mat("String", Palette.Parchment), bow, false);

            Transform staff = Group("Staff", visual, new Vector3(0.4f, 0.1f, 0.25f));
            Prim(PrimitiveType.Cylinder, "Shaft", new Vector3(0f, 0.2f, 0f), new Vector3(0.07f, 0.95f, 0.07f), wood, staff, false);
            Prim(PrimitiveType.Sphere, "Gem", new Vector3(0f, 1.2f, 0f), Vector3.one * 0.22f, Mat("Fire", new Color(1f, 0.45f, 0.1f), 4f), staff, false);

            player.AddComponent<PlayerInputReader>();
            var health = player.AddComponent<Health>();
            health.maxHealth = 100f;
            health.team = Team.Player;
            player.AddComponent<PlayerStamina>();
            player.AddComponent<PlayerController>().visual = visual;
            player.AddComponent<PlayerFlask>();
            player.AddComponent<PlayerStats>();
            var switcher = player.AddComponent<WeaponSwitcher>();
            switcher.swordVisual = sword.gameObject;
            switcher.bowVisual = bow.gameObject;
            switcher.staffVisual = staff.gameObject;
            player.AddComponent<PlayerCombat>().weaponPivot = pivot;
            player.AddComponent<BowWeapon>();
            player.AddComponent<StaffWeapon>();
            player.AddComponent<PlayerAbilities>();
            player.AddComponent<PlayerWallet>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<DamageFlash>();
            return player.GetComponent<PlayerController>();
        }

        private static PlayerController KaelWithModel(GameObject player)
        {
            Transform visual = Group("Visual", player.transform);
            KKBuild.Kael(visual, out GameObject sword, out GameObject bow, out GameObject staff, out CharacterAnimator driver);
            Prim(PrimitiveType.Sphere, "EmberCore", new Vector3(0f, 1.22f, 0.3f), Vector3.one * 0.16f, Ember, visual, false);
            PointLight(visual, new Vector3(0f, 1.3f, 0.5f), new Color(1f, 0.7f, 0.4f), 5f, 1.5f);

            player.AddComponent<PlayerInputReader>();
            var health = player.AddComponent<Health>();
            health.maxHealth = 100f;
            health.team = Team.Player;
            player.AddComponent<PlayerStamina>();
            var pc = player.AddComponent<PlayerController>();
            pc.visual = visual;
            pc.anim = driver;
            player.AddComponent<PlayerFlask>();
            player.AddComponent<PlayerStats>();
            var switcher = player.AddComponent<WeaponSwitcher>();
            switcher.swordVisual = sword;
            switcher.bowVisual = bow;
            switcher.staffVisual = staff;
            player.AddComponent<PlayerCombat>();
            player.AddComponent<BowWeapon>();
            player.AddComponent<StaffWeapon>();
            player.AddComponent<PlayerAbilities>();
            player.AddComponent<PlayerWallet>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<DamageFlash>();
            return pc;
        }

        private static EnemyData Data(string name, System.Action<EnemyData> setup)
        {
            EnsureGenFolder(GenEnemyData);
            string path = $"{GenEnemyData}/ED_{name}.asset";
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data != null) return data;
            data = ScriptableObject.CreateInstance<EnemyData>();
            setup(data);
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        public static EnemyData ShadeData => Data("HollowShade", d =>
        {
            d.displayName = "Hollow Shade"; d.maxHealth = 30f; d.moveSpeed = 2.6f; d.damage = 12f; d.emberReward = 5;
            d.telegraphTime = 0.6f; d.recoverTime = 0.9f;
        });

        public static EnemyData HuskData => Data("HuskKnight", d =>
        {
            d.displayName = "Husk Knight"; d.maxHealth = 90f; d.moveSpeed = 2.1f; d.damage = 22f; d.emberReward = 25;
            d.attackRange = 2.3f; d.attackReach = 1.5f; d.attackRadius = 1.3f; d.knockback = 9f;
            d.telegraphTime = 0.85f; d.activeTime = 0.15f; d.recoverTime = 1.1f; d.lungeSpeed = 7f;
            d.staggeredByLightHits = false; d.knockbackResistance = 0.7f; d.telegraphColor = new Color(1f, 0.15f, 0.05f);
        });

        public static EnemyData CrawlerData => Data("FrostCrawler", d =>
        {
            d.displayName = "Frost Crawler"; d.maxHealth = 45f; d.moveSpeed = 3.4f; d.turnSpeed = 540f; d.detectRange = 14f; d.loseRange = 20f;
            d.attackRange = 8.5f; d.damage = 18f; d.knockback = 10f; d.telegraphTime = 0.75f; d.activeTime = 0.55f;
            d.recoverTime = 1.15f; d.attackCooldown = 0.55f; d.specialSpeed = 15f; d.emberReward = 8;
            d.telegraphColor = new Color(0.75f, 0.95f, 1f);
        });

        public static EnemyData ImpData => Data("CinderImp", d =>
        {
            d.displayName = "Cinder Imp"; d.maxHealth = 14f; d.moveSpeed = 4.8f; d.turnSpeed = 520f; d.detectRange = 15f; d.loseRange = 22f;
            d.attackRange = 1.45f; d.damage = 6f; d.telegraphTime = 0.32f; d.activeTime = 0.1f; d.recoverTime = 0.45f;
            d.lungeSpeed = 6.5f; d.emberReward = 3; d.specialRange = 1.8f; d.specialDamage = 12f; d.knockback = 3f;
        });

        public static EnemyData WraithData => Data("AshWraith", d =>
        {
            d.displayName = "Ash Wraith"; d.maxHealth = 40f; d.moveSpeed = 3.2f; d.detectRange = 14f; d.loseRange = 22f;
            d.attackRange = 12f; d.damage = 14f; d.telegraphTime = 0.7f; d.activeTime = 0.05f; d.recoverTime = 0.8f;
            d.attackCooldown = 1.6f; d.specialSpeed = 7f; d.preferredDistance = 7f; d.emberReward = 12;
        });

        public static EnemyData BruteData => Data("SlagBrute", d =>
        {
            d.displayName = "Slag Brute"; d.maxHealth = 170f; d.moveSpeed = 1.7f; d.detectRange = 10f; d.attackRange = 2.8f;
            d.damage = 30f; d.telegraphTime = 1.1f; d.activeTime = 0.1f; d.recoverTime = 1.6f; d.specialRange = 2.6f;
            d.knockback = 12f; d.staggeredByLightHits = false; d.knockbackResistance = 0.9f; d.emberReward = 25;
        });

        public static EnemyData SentinelData => Data("ForgeSentinel", d =>
        {
            d.displayName = "Forge Sentinel"; d.maxHealth = 110f; d.moveSpeed = 1.9f; d.attackRange = 2.2f; d.attackReach = 1.4f;
            d.attackRadius = 1.2f; d.damage = 20f; d.telegraphTime = 0.8f; d.recoverTime = 1.2f; d.lungeSpeed = 5f;
            d.staggeredByLightHits = false; d.knockbackResistance = 0.8f; d.blockAngle = 160f; d.emberReward = 20;
        });

        private static GameObject EnemyRoot(Transform parent, string name, Vector3 pos, float yaw, float height, float radius, float centerY)
        {
            var e = new GameObject(name);
            e.transform.SetParent(parent, false);
            e.transform.position = pos;
            e.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var cc = e.AddComponent<CharacterController>();
            cc.height = height;
            cc.radius = radius;
            cc.center = new Vector3(0f, centerY, 0f);
            return e;
        }

        private static T Finish<T>(GameObject e, EnemyData data, Transform visual) where T : EnemyBase
        {
            var h = e.AddComponent<Health>();
            h.maxHealth = data.maxHealth;
            h.team = Team.Enemy;
            var enemy = e.AddComponent<T>();
            enemy.data = data;
            enemy.visual = visual;
            e.AddComponent<DamageFlash>();
            return enemy;
        }

        private static Material EyeMat => Mat("EnemyEyes", Palette.EnemyEyes, 4f);

        public static EnemyBase Shade(Transform parent, Vector3 pos, float yaw = 180f)
        {
            GameObject e = EnemyRoot(parent, "Hollow Shade", pos, yaw, 1.8f, 0.45f, 0.9f);
            if (KK.Available) return Finish<EnemyBase>(e, ShadeData, KKBuild.Shade(e));
            Transform v = Group("Visual", e.transform);
            Material m = Mat("Shade", Palette.Shade, 0.05f);
            Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.9f, 0.7f), m, v, false);
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 1.75f, 0.05f), new Vector3(0.5f, 0.55f, 0.5f), m, v, false);
            Prim(PrimitiveType.Cube, "Eyes", new Vector3(0f, 1.78f, 0.24f), new Vector3(0.32f, 0.07f, 0.06f), EyeMat, v, false);
            Prim(PrimitiveType.Capsule, "ClawL", new Vector3(-0.5f, 1.1f, 0.3f), new Vector3(0.18f, 0.5f, 0.18f), m, v, false, new Vector3(60f, 0f, 20f));
            Prim(PrimitiveType.Capsule, "ClawR", new Vector3(0.5f, 1.1f, 0.3f), new Vector3(0.18f, 0.5f, 0.18f), m, v, false, new Vector3(60f, 0f, -20f));
            return Finish<EnemyBase>(e, ShadeData, v);
        }

        public static EnemyBase Crawler(Transform parent, Vector3 pos, float yaw = 180f)
        {
            GameObject e = EnemyRoot(parent, "Frost Crawler", pos, yaw, 1.6f, 0.55f, 0.8f);
            if (KK.Available) return Finish<ChargerEnemy>(e, CrawlerData, KKBuild.Crawler(e));
            Transform v = Group("Visual", e.transform);
            Material m = Mat("Crawler", Palette.Crawler, 0.15f, 0.7f);
            Prim(PrimitiveType.Sphere, "Shell", new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.7f, 1.6f), m, v, false);
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 0.55f, 0.85f), new Vector3(0.6f, 0.45f, 0.5f), m, v, false);
            Prim(PrimitiveType.Cube, "Eyes", new Vector3(0f, 0.65f, 1.08f), new Vector3(0.36f, 0.06f, 0.06f), EyeMat, v, false);
            for (int i = 0; i < 3; i++)
                foreach (float s in new[] { -1f, 1f })
                    Prim(PrimitiveType.Capsule, "Leg", new Vector3(s * 0.7f, 0.3f, -0.4f + i * 0.45f), new Vector3(0.12f, 0.35f, 0.12f), m, v, false, new Vector3(0f, 0f, s * 50f));
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cube, "IceSpike", new Vector3(0f, 1f, -0.5f + i * 0.35f), new Vector3(0.15f, 0.45f, 0.15f), IceMat, v, false, new Vector3(-20f, 45f, 0f));
            return Finish<ChargerEnemy>(e, CrawlerData, v);
        }

        public static ShieldEnemy Husk(Transform parent, Vector3 pos, float yaw = 180f) =>
            ShieldBearer(parent, "Husk Knight", pos, yaw, HuskData, Mat("HuskKnight", Palette.Husk, 0f, 0.45f), 1.2f, true, false);

        public static ShieldEnemy Sentinel(Transform parent, Vector3 pos, float yaw = 180f) =>
            ShieldBearer(parent, "Forge Sentinel", pos, yaw, SentinelData, Mat("Sentinel", Palette.Sentinel, 0.1f, 0.5f), 1.3f, false, true);

        private static ShieldEnemy ShieldBearer(Transform parent, string name, Vector3 pos, float yaw, EnemyData data, Material m, float scale, bool counter, bool blocksProjectiles)
        {
            GameObject e = EnemyRoot(parent, name, pos, yaw, 1.8f, 0.5f, 0.9f);
            e.transform.localScale = Vector3.one * scale;
            if (KK.Available)
            {
                var k = Finish<ShieldEnemy>(e, data, KKBuild.Warrior(e, blocksProjectiles));
                k.counterAfterBlock = counter;
                k.blocksProjectiles = blocksProjectiles;
                return k;
            }
            Transform v = Group("Visual", e.transform);
            Material dark = Mat("Shade", Palette.Shade, 0.05f);
            Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.85f, 0.9f, 0.75f), m, v, false);
            Prim(PrimitiveType.Cube, "Helm", new Vector3(0f, 1.75f, 0f), new Vector3(0.5f, 0.5f, 0.5f), m, v, false);
            Prim(PrimitiveType.Cube, "Visor", new Vector3(0f, 1.78f, 0.26f), new Vector3(0.36f, 0.06f, 0.04f), EyeMat, v, false);
            Prim(PrimitiveType.Cube, "Plume", new Vector3(0f, 2.1f, -0.1f), new Vector3(0.1f, 0.3f, 0.5f), dark, v, false);
            Prim(PrimitiveType.Cube, "Sword", new Vector3(0.55f, 0.9f, 0.4f), new Vector3(0.08f, 0.08f, 1.2f), Steel, v, false, new Vector3(-20f, 0f, 0f));
            Transform shield = Group("Shield", v, new Vector3(-0.35f, 1f, 0.5f));
            Prim(PrimitiveType.Cube, "Plate", Vector3.zero, blocksProjectiles ? new Vector3(1.1f, 1.4f, 0.12f) : new Vector3(0.8f, 1.1f, 0.12f), Mat("ShieldIron", new Color(0.3f, 0.28f, 0.27f), 0f, 0.5f), shield, false);
            Prim(PrimitiveType.Cube, "Boss", new Vector3(0f, 0f, 0.07f), new Vector3(0.25f, 0.25f, 0.06f), Gold, shield, false);
            var enemy = Finish<ShieldEnemy>(e, data, v);
            enemy.shield = shield;
            enemy.counterAfterBlock = counter;
            enemy.blocksProjectiles = blocksProjectiles;
            return enemy;
        }

        public static EnemyBase Imp(Transform parent, Vector3 pos, float yaw = 180f)
        {
            GameObject e = EnemyRoot(parent, "Cinder Imp", pos, yaw, 1.05f, 0.34f, 0.52f);
            if (KK.Available) return Finish<ImpEnemy>(e, ImpData, KKBuild.Imp(e));
            Transform v = Group("Visual", e.transform);
            Material m = Mat("Imp", Palette.Imp, 1.2f);
            Prim(PrimitiveType.Sphere, "Body", new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.55f, 0.6f), m, v, false);
            Prim(PrimitiveType.Cube, "HornL", new Vector3(-0.18f, 0.8f, 0f), new Vector3(0.07f, 0.25f, 0.07f), Mat("Shade", Palette.Shade, 0.05f), v, false, new Vector3(0f, 0f, 25f));
            Prim(PrimitiveType.Cube, "HornR", new Vector3(0.18f, 0.8f, 0f), new Vector3(0.07f, 0.25f, 0.07f), Mat("Shade", Palette.Shade, 0.05f), v, false, new Vector3(0f, 0f, -25f));
            Prim(PrimitiveType.Cube, "Eyes", new Vector3(0f, 0.55f, 0.28f), new Vector3(0.25f, 0.05f, 0.04f), Mat("ImpEyes", Palette.Gold, 4f), v, false);
            return Finish<ImpEnemy>(e, ImpData, v);
        }

        public static EnemyBase Wraith(Transform parent, Vector3 pos, float yaw = 180f)
        {
            GameObject e = EnemyRoot(parent, "Ash Wraith", pos, yaw, 1.8f, 0.45f, 0.9f);
            if (KK.Available) return Finish<WraithEnemy>(e, WraithData, KKBuild.Wraith(e));
            Transform v = Group("Visual", e.transform, new Vector3(0f, 1.4f, 0f));
            Material m = Mat("Wraith", Palette.Wraith, 0.05f);
            Prim(PrimitiveType.Capsule, "Robe", new Vector3(0f, 0.6f, 0f), new Vector3(0.8f, 0.8f, 0.7f), m, v, false);
            Prim(PrimitiveType.Sphere, "Hood", new Vector3(0f, 1.35f, 0f), new Vector3(0.55f, 0.6f, 0.55f), m, v, false);
            Prim(PrimitiveType.Cube, "Eyes", new Vector3(0f, 1.35f, 0.26f), new Vector3(0.3f, 0.06f, 0.04f), Mat("WraithEyes", Palette.Ember, 4f), v, false);
            Prim(PrimitiveType.Sphere, "EmberHeart", new Vector3(0f, 0.7f, 0.3f), Vector3.one * 0.2f, Ember, v, false);
            return Finish<WraithEnemy>(e, WraithData, v);
        }

        public static EnemyBase Brute(Transform parent, Vector3 pos, float yaw = 180f)
        {
            GameObject e = EnemyRoot(parent, "Slag Brute", pos, yaw, 2.6f, 0.8f, 1.3f);
            if (KK.Available) return Finish<BruteEnemy>(e, BruteData, KKBuild.Brute(e));
            Transform v = Group("Visual", e.transform);
            Material m = Mat("Brute", Palette.Brute, 0f);
            Material cracks = Mat("BruteCracks", Palette.Lava, 3f);
            Prim(PrimitiveType.Sphere, "Body", new Vector3(0f, 1.3f, 0f), new Vector3(1.7f, 1.8f, 1.4f), m, v, false);
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 2.2f, 0.45f), new Vector3(0.7f, 0.6f, 0.7f), m, v, false);
            Prim(PrimitiveType.Cube, "Eyes", new Vector3(0f, 2.25f, 0.78f), new Vector3(0.4f, 0.07f, 0.05f), cracks, v, false);
            Prim(PrimitiveType.Capsule, "ArmL", new Vector3(-1f, 1.2f, 0.3f), new Vector3(0.6f, 0.9f, 0.6f), m, v, false, new Vector3(20f, 0f, 15f));
            Prim(PrimitiveType.Capsule, "ArmR", new Vector3(1f, 1.2f, 0.3f), new Vector3(0.6f, 0.9f, 0.6f), m, v, false, new Vector3(20f, 0f, -15f));
            Prim(PrimitiveType.Cube, "Crack", new Vector3(0f, 1.4f, 0.68f), new Vector3(0.12f, 0.9f, 0.05f), cracks, v, false, new Vector3(0f, 0f, 20f));
            return Finish<BruteEnemy>(e, BruteData, v);
        }

        public static Camera IsoCamera(Transform target, Color background)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<IsoCameraFollow>();
            follow.target = target;
            follow.orthographicSize = 8f;
            camGo.AddComponent<WallFader>();
            camGo.transform.SetPositionAndRotation(target.position - Quaternion.Euler(30f, 45f, 0f) * Vector3.forward * 30f, Quaternion.Euler(30f, 45f, 0f));
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            return cam;
        }

        /// <summary>Key light, gradient ambient and a global Volume, per the scene-lighting floor.</summary>
        public static void Lighting(string profileName, Color keyColor, float keyIntensity, Vector3 keyEuler,
            Color sky, Color equator, Color ground, Color filter, float saturation, float contrast, float bloom, float exposure)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            var key = new GameObject("Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = keyColor;
            key.intensity = keyIntensity;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(keyEuler);

            EnsureGenFolder(GenPostProcessing);
            string path = $"{GenPostProcessing}/VP_{profileName}.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var b = profile.Add<Bloom>(true);
            b.intensity.Override(bloom);
            b.threshold.Override(1.0f);
            b.scatter.Override(0.65f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.Override(saturation);
            ca.contrast.Override(contrast);
            ca.colorFilter.Override(filter);
            ca.postExposure.Override(exposure);
            foreach (VolumeComponent c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        /// <summary>Snow in Act I, rising embers in Act II, storm motes in Act III.</summary>
        public static void AmbientParticles(Color color, float gravity, float rate, bool follow = true, Vector3? position = null)
        {
            var go = new GameObject("Ambient Particles");
            if (position.HasValue) go.transform.position = position.Value;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.3f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.4f));
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 1f, 34f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.3f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0.9f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(GenMaterials + "/M_Particles.mat");
            if (follow) go.AddComponent<FollowPlayer>().offset = new Vector3(0f, gravity > 0f ? 7f : 0.2f, 0f);
        }

        /// <summary>Creates a GameObject with a custom saved procedural Mesh asset (faceted low-poly style).</summary>
        public static GameObject MeshObj(string name, Mesh mesh, Vector3 pos, Vector3 scale, Material mat, Transform parent, Vector3? euler = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>Flat-shaded double-ended hexagonal crystal mesh (saved in Generated/Meshes).</summary>
        public static Mesh CrystalMesh()
        {
            EnsureGenFolder(GenMeshes);
            string path = GenMeshes + "/M_ShardCrystal.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created) mesh = new Mesh { name = "ShardCrystal" };
            else mesh.Clear();

            const int sides = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 top = new Vector3(0f, 0.58f, 0f);
            Vector3 bot = new Vector3(0f, -0.58f, 0f);
            Vector3[] upper = new Vector3[sides];
            Vector3[] lower = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                upper[i] = new Vector3(Mathf.Cos(a) * 0.26f, 0.16f, Mathf.Sin(a) * 0.26f);
                lower[i] = new Vector3(Mathf.Cos(a) * 0.21f, -0.14f, Mathf.Sin(a) * 0.21f);
            }

            void TriOut(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 center = (a + b + c) / 3f;
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, center) < 0f) { var tmp = b; b = c; c = tmp; }
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                TriOut(top, upper[next], upper[i]);
                TriOut(upper[i], upper[next], lower[next]);
                TriOut(upper[i], lower[next], lower[i]);
                TriOut(lower[i], lower[next], bot);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (created) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Flat-shaded regal 8-point flared crown mesh (saved in Generated/Meshes).</summary>
        public static Mesh CrownMesh()
        {
            EnsureGenFolder(GenMeshes);
            string path = GenMeshes + "/M_RoyalCrown.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created) mesh = new Mesh { name = "RoyalCrown" };
            else mesh.Clear();

            const int segs = 16; // 8 points (every 2 segments)
            const float rBotOut = 0.52f, rTopOut = 0.58f, rBotIn = 0.42f, rTopIn = 0.48f;
            const float bandH = 0.28f;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            void TriDir(Vector3 a, Vector3 b, Vector3 c, Vector3 desiredNormal)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, desiredNormal) < 0f) { var tmp = b; b = c; c = tmp; }
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }
            void QuadDir(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 desiredNormal)
            {
                TriDir(a, b, c, desiredNormal);
                TriDir(a, c, d, desiredNormal);
            }

            Vector3 Ring(float r, float y, int i)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
            }

            for (int i = 0; i < segs; i++)
            {
                int n = (i + 1) % segs;
                Vector3 bo0 = Ring(rBotOut, 0f, i), bo1 = Ring(rBotOut, 0f, n);
                Vector3 to0 = Ring(rTopOut, bandH, i), to1 = Ring(rTopOut, bandH, n);
                Vector3 bi0 = Ring(rBotIn, 0f, i), bi1 = Ring(rBotIn, 0f, n);
                Vector3 ti0 = Ring(rTopIn, bandH, i), ti1 = Ring(rTopIn, bandH, n);

                Vector3 mid = (bo0 + bo1) * 0.5f;
                Vector3 outDir = new Vector3(mid.x, 0f, mid.z).normalized;

                QuadDir(bo0, to0, to1, bo1, outDir);
                QuadDir(bi0, ti0, ti1, bi1, -outDir);
                QuadDir(bi0, bo0, bo1, bi1, Vector3.down);
                QuadDir(to0, ti0, ti1, to1, Vector3.up);
            }

            // 8 regal tapered spires flaring outward; index 0 (+Z) is the tallest front royal spire.
            for (int p = 0; p < 8; p++)
            {
                int i0 = (p * 2 + segs - 1) % segs;
                int iMid = p * 2;
                int i1 = (p * 2 + 1) % segs;
                float spireH = p == 0 ? 0.92f : (p % 2 == 0 ? 0.72f : 0.56f);
                float flare = p == 0 ? 0.70f : 0.65f;
                Vector3 tipOut = Ring(flare, spireH, iMid);
                Vector3 tipIn = Ring(flare - 0.08f, spireH - 0.03f, iMid);
                Vector3 oL = Ring(rTopOut, bandH, i0), oR = Ring(rTopOut, bandH, i1);
                Vector3 iL = Ring(rTopIn, bandH, i0), iR = Ring(rTopIn, bandH, i1);

                Vector3 radial = new Vector3(tipOut.x, 0f, tipOut.z).normalized;
                Vector3 sideL = Vector3.Cross(Vector3.up, radial);

                TriDir(oL, tipOut, oR, radial);
                TriDir(iL, tipIn, iR, -radial);
                QuadDir(oL, iL, tipIn, tipOut, -sideL);
                QuadDir(oR, iR, tipIn, tipOut, sideL);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (created) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Builds a regal metallic-gold crown with glowing storm-violet gems for the Hollow King.</summary>
        public static Transform RoyalCrown(Transform parent, Vector3 localPos, float scale)
        {
            Transform crown = Group("Crown", parent, localPos);
            crown.localScale = Vector3.one * scale;
            Material goldMat = Mat("RoyalCrownGold", new Color(1f, 0.8f, 0.28f), 0.55f, 0.8f);
            if (goldMat.HasProperty("_Metallic")) goldMat.SetFloat("_Metallic", 0.85f);
            EditorUtility.SetDirty(goldMat);
            MeshObj("CrownBody", CrownMesh(), Vector3.zero, Vector3.one, goldMat, crown);

            Material gemMat = Mat("RoyalCrownGem", new Color(0.8f, 0.5f, 1f), 3.6f, 0.9f);
            Mesh gemMesh = CrystalMesh();
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Vector3 p = new Vector3(Mathf.Sin(a) * 0.57f, 0.16f, Mathf.Cos(a) * 0.57f);
                MeshObj("CrownGem", gemMesh, p, i == 0 ? new Vector3(0.26f, 0.24f, 0.18f) : new Vector3(0.2f, 0.18f, 0.15f), gemMat, crown, new Vector3(0f, i * 90f, 0f));
            }
            return crown;
        }

        public static ShardGuide Shard(Vector3 pos, Color crystal, Transform[] waypoints)
        {
            Transform root = Group("ShardGuide");
            root.position = pos;
            Color bright = Color.Lerp(crystal, Color.white, 0.58f);
            Material coreMat = Mat("Shard_" + ColorUtility.ToHtmlStringRGB(crystal), bright, 3.6f, 0.9f);
            GameObject c = MeshObj("Crystal", CrystalMesh(), Vector3.zero, Vector3.one * 0.62f, coreMat, root);
            c.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Material haloMat = TransparentMat("ShardHalo_" + ColorUtility.ToHtmlStringRGB(crystal), new Color(bright.r, bright.g, bright.b, 0.28f), 2.4f);
            GameObject halo = Prim(PrimitiveType.Sphere, "Halo", Vector3.zero, Vector3.one * 0.72f, haloMat, root, false);
            halo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Light l = PointLight(root, Vector3.zero, Color.Lerp(crystal, Color.white, 0.48f), 9.5f, 2.6f);
            var g = root.gameObject.AddComponent<ShardGuide>();
            g.crystal = c.transform;
            g.halo = halo.transform;
            g.glow = l;
            g.waypoints = waypoints;
            return g;
        }

        public static GameManager Manager(int act, string title, Transform spawn, Audio.Music music)
        {
            var go = new GameObject("GameManager");
            var gm = go.AddComponent<GameManager>();
            gm.act = act;
            gm.actTitle = title;
            gm.defaultSpawn = spawn;
            gm.music = music;
            go.AddComponent<DebugHUD>();
            return gm;
        }

        public static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>Creates a folder such as Generated/Materials (and its parents) if it is missing.</summary>
        public static void EnsureGenFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureGenFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
