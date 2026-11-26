using System.IO;
using UnityEditor;
using UnityEngine;
using DungeonRush.Combat;
using DungeonRush.Systems;
using DungeonRush.World;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// Kenney (CC0, www.kenney.nl) integration for the builders: campfires (Survival Kit), fire
    /// baskets / lanterns / candles (Graveyard Kit), stone stairs (Castle Kit), coins (Mini Dungeon)
    /// and the Fantasy UI Borders. Models are re-skinned with URP Lit materials using each kit's
    /// colour map, and fitted to a target size by their bounds.
    /// </summary>
    public static class KN
    {
        public const string Base = "Assets/ThirdParty/Kenney";

        private static bool? available;

        /// <summary>
        /// True only when the Kenney .glb files exist AND import as models (requires glTFast,
        /// com.unity.cloud.gltfast). Otherwise logs once per build and the builders use greybox props.
        /// </summary>
        public static bool Available
        {
            get
            {
                if (available.HasValue) return available.Value;
                string probe = Base + "/Survival/campfire-pit.glb";
                bool file = File.Exists(probe);
                bool loads = file && AssetDatabase.LoadAssetAtPath<GameObject>(probe) != null;
                if (!file)
                    Debug.LogWarning($"[Dungeon Rush] Kenney models not found under {Base}: building with greybox props instead.");
                else if (!loads)
                    Debug.LogError($"[Dungeon Rush] Kenney models exist under {Base} but cannot be loaded as GameObjects. " +
                                   "The glTFast package (com.unity.cloud.gltfast) is required to import .glb files. " +
                                   "Add it to Packages/manifest.json, let Unity reimport, then rebuild. Falling back to greybox props.");
                available = loads;
                return loads;
            }
        }

        public static void ResetCache() => available = null;

        /// <summary>Loads a model: a path under the Kenney folder, or a full "Assets/..." path (e.g. KayKit).</summary>
        public static GameObject Load(string rel)
        {
            string path = rel.StartsWith("Assets/") ? rel : $"{Base}/{rel}";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogWarning("Model asset missing: " + path);
            return go;
        }

        /// <summary>Full path of a KayKit model, for Place/PlaceBox (e.g. KayKitPath(KK.D("stairs"))).</summary>
        public static string KayKit(string kkRel) => KK.Base + "/" + kkRel;

        /// <summary>
        /// Instance a model scaled non-uniformly to exactly fill a box of 'size' (x, y, z in the
        /// root's yawed space), base at localPos. For floors, carpets, daises, stairs and greybox skins.
        /// </summary>
        public static GameObject PlaceBox(string rel, Transform parent, Vector3 localPos, float yaw, Vector3 size, Material mat)
        {
            GameObject src = Load(rel);
            if (src == null) return null;
            var root = new GameObject(Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(rel)));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject go = Object.Instantiate(src, root.transform);
            go.name = "Model";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            if (mat != null) KK.Reskin(go, mat);
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            Bounds b = LocalBounds(go, root.transform);
            var s = new Vector3(size.x / Mathf.Max(0.001f, b.size.x), size.y / Mathf.Max(0.001f, b.size.y), size.z / Mathf.Max(0.001f, b.size.z));
            go.transform.localScale = s;
            go.transform.localPosition = new Vector3(-b.center.x * s.x, -b.min.y * s.y, -b.center.z * s.z);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return root;
        }

        /// <summary>
        /// Replaces a greybox primitive's look with a real model fitted to its box: the primitive keeps
        /// its collider and gameplay components, its renderer is hidden, the model becomes its child.
        /// </summary>
        public static GameObject Skin(GameObject prim, string rel, Material mat, float extraYaw = 0f)
        {
            // The primitive's true size (a cylinder is 2 units tall, a cube 1).
            MeshFilter mf = prim.GetComponent<MeshFilter>();
            Vector3 meshSize = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.one;
            Vector3 size = Vector3.Scale(meshSize, prim.transform.lossyScale);
            Vector3 bottom = prim.transform.position - Vector3.up * size.y * 0.5f;
            float yaw = prim.transform.eulerAngles.y + extraYaw;
            Vector3 boxSize = Mathf.Abs(Mathf.DeltaAngle(extraYaw, 0f)) > 45f && Mathf.Abs(Mathf.DeltaAngle(extraYaw, 180f)) > 45f
                ? new Vector3(size.z, size.y, size.x) : size;
            GameObject m = PlaceBox(rel, null, bottom, yaw, boxSize, mat);
            if (m == null) return null;
            m.transform.SetParent(prim.transform, true);
            Renderer r = prim.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
            return m;
        }

        /// <summary>URP Lit material using a Kenney kit's colour map (e.g. "Survival").</summary>
        public static Material Mat(string kit, Color tint, float emission = 0f, Color? emissionColor = null)
        {
            string key = $"KN_{kit}_{ColorUtility.ToHtmlStringRGBA(tint)}_{emission:0.##}";
            string path = $"{BuildKit.Gen}/{key}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            string texPath = $"{Base}/{kit}/Textures/colormap.png";
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null && importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.15f);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", (emissionColor ?? tint) * emission);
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

        private static string KitOf(string rel) => rel.Substring(0, rel.IndexOf('/'));

        /// <summary>Wrought iron (untextured) for fire baskets and cages, so they read as dark metal in every act.</summary>
        public static Material Iron => BuildKit.Mat("KN_WroughtIron", new Color(0.2f, 0.18f, 0.18f), 0f, 0.45f);

        /// <summary>
        /// Instance a Kenney model under 'parent' and scale it uniformly so its largest horizontal
        /// size (or its height, if fitHeight) equals 'size' metres. Its base sits at localPos.
        /// </summary>
        public static GameObject Place(string rel, Transform parent, Vector3 localPos, float yaw, float size, bool fitHeight = false, Material mat = null, bool solid = false)
        {
            GameObject src = Load(rel);
            if (src == null) return null;
            var root = new GameObject(Path.GetFileNameWithoutExtension(rel));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject go = Object.Instantiate(src, root.transform);
            go.name = "Model";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            KK.Reskin(go, mat != null ? mat : Mat(KitOf(rel), Color.white));
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            Bounds b = LocalBounds(go, root.transform);
            float measure = fitHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            float s = measure > 0.0001f ? size / measure : 1f;
            go.transform.localScale = Vector3.one * s;
            // Sit the model's base on the root (and centre it).
            go.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
            if (solid) KK.FitCollider(root, go, 0.85f);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return root;
        }

        /// <summary>Bounds of a model's renderers in 'space' coordinates.</summary>
        public static Bounds LocalBounds(GameObject model, Transform space)
        {
            Renderer[] rs = model.GetComponentsInChildren<Renderer>();
            bool any = false;
            Bounds b = new Bounds();
            foreach (Renderer r in rs)
            {
                Bounds wb = r.bounds;
                Vector3 c = wb.center, e = wb.extents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 lp = space.InverseTransformPoint(corner);
                    if (!any) { b = new Bounds(lp, Vector3.zero); any = true; }
                    else b.Encapsulate(lp);
                }
            }
            return b;
        }

        /// <summary>Top of a placed model (world y), for putting a flame on it.</summary>
        public static float TopY(GameObject placed)
        {
            float y = placed.transform.position.y;
            foreach (Renderer r in placed.GetComponentsInChildren<Renderer>()) y = Mathf.Max(y, r.bounds.max.y);
            return y;
        }

        // ================================================================ fire & light props

        /// <summary>An animated fire light: flickers, sways (moving shadows).</summary>
        public static Light FireLight(Transform parent, Vector3 localPos, Color color, float range, float intensity, bool shadows = false)
        {
            Light l = BuildKit.PointLight(parent, localPos, color, range, intensity);
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.gameObject.AddComponent<LightFlicker>().amount = 0.22f;
            return l;
        }

        /// <summary>Standing iron fire basket (Graveyard Kit) with a real particle fire and light.</summary>
        public static GameObject FireBasket(Transform parent, Vector3 pos, float height = 1.4f, float lightRange = 7f, float intensity = 2.2f)
        {
            GameObject basket = Place("Graveyard/fire-basket.glb", parent, pos, Random.Range(0f, 360f), height * 0.75f, false, Iron, true);
            if (basket == null) return null;
            float top = TopY(basket) - basket.transform.position.y;
            GameObject fire = FireFx.CreateFlame(basket.transform, new Vector3(0f, top - 0.12f, 0f), 0.55f);
            fire.AddComponent<FlameFlicker>();
            FireLight(basket.transform, new Vector3(0f, top + 0.5f, 0f), new Color(1f, 0.58f, 0.25f), lightRange, intensity);
            return basket;
        }

        /// <summary>A hanging/standing lantern with a candle glow.</summary>
        public static GameObject Lantern(Transform parent, Vector3 pos, float height = 0.7f, Color? glow = null)
        {
            Color c = glow ?? new Color(1f, 0.72f, 0.4f);
            GameObject l = Place("Graveyard/lantern-candle.glb", parent, pos, Random.Range(0f, 360f), height, true, Mat("Graveyard", Color.white, 0.6f, c));
            if (l == null) return null;
            FireLight(l.transform, new Vector3(0f, height * 0.5f, 0f), c, 5f, 1.6f);
            FireFx.CreateFlame(l.transform, new Vector3(0f, height * 0.45f, 0f), 0.12f, false, "CandleFlame");
            return l;
        }

        /// <summary>A cluster of lit candles on the floor (Graveyard Kit).</summary>
        public static GameObject Candles(Transform parent, Vector3 pos, float size = 0.6f)
        {
            GameObject c = Place("Graveyard/candle-multiple.glb", parent, pos, Random.Range(0f, 360f), size, false, Mat("Graveyard", Color.white));
            if (c == null) return null;
            float top = TopY(c) - c.transform.position.y;
            FireLight(c.transform, new Vector3(0f, top + 0.3f, 0f), new Color(1f, 0.7f, 0.35f), 4.5f, 1.3f);
            FireFx.CreateFlame(c.transform, new Vector3(0f, top - 0.02f, 0f), 0.12f, false, "CandleFlames");
            return c;
        }

        /// <summary>A tall lamp post with a lantern (Graveyard Kit) — standing light for big halls.</summary>
        public static GameObject LampPost(Transform parent, Vector3 pos, Color color, float height = 3f)
        {
            // KayKit Halloween lantern post (matches the dungeon's art style), glowing lantern glass.
            Material m = KK.Atlas("LampPost_" + ColorUtility.ToHtmlStringRGB(color), KK.HalloweenTex, new Color(0.55f, 0.52f, 0.52f), 0f, 0.2f);
            GameObject p = Place(KayKit(KK.H("post_lantern")), parent, pos, Random.Range(0f, 360f), height, true, m, true);
            if (p == null) return null;
            float top = TopY(p) - p.transform.position.y;
            FireLight(p.transform, new Vector3(0f, top - 0.5f, 0.3f), color, 9f, 2.4f, true);
            FireFx.CreateFlame(p.transform, new Vector3(0f, top - 0.55f, 0f), 0.14f, false, "LanternFlame");
            return p;
        }
    }
}
