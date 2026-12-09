using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// KayKit (CC0, Kay Lousberg) integration for the builders: loads the glTF/GLB models imported by
    /// glTFast, re-skins them with URP Lit atlas materials (so lighting, hit-flash and act tints work),
    /// builds AnimatorControllers from their clips, attaches weapons to hand bones and poses statues.
    /// If the KayKit folder is missing, the builders fall back to primitive greybox art.
    /// </summary>
    public static class KK
    {
        public const string Base = "Assets/ThirdParty/KayKit";

        /// <summary>World scale for KayKit environment pieces (4 m walls -> our 3 m walls).</summary>
        public const float Env = 0.75f;
        /// <summary>World scale for KayKit characters (~2.6 units -> ~1.9 m).</summary>
        public const float Char = 0.72f;

        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        private static readonly Dictionary<string, AnimatorController> Controllers = new Dictionary<string, AnimatorController>();

        private static bool? available;

        /// <summary>
        /// True only when the KayKit files exist AND actually import as models. The .glb/.gltf files are
        /// imported by glTFast (com.unity.cloud.gltfast); without it they exist on disk but load as null,
        /// which used to make every builder produce invisible walls/floors (an empty, black scene).
        /// Now that case logs an error once per build and the builders fall back to greybox primitives.
        /// </summary>
        public static bool Available
        {
            get
            {
                if (available.HasValue) return available.Value;
                string knight = Base + "/Characters/Knight.glb", wall = Base + "/Dungeon/wall.gltf.glb";
                bool files = File.Exists(knight) && File.Exists(wall);
                bool loads = files && AssetDatabase.LoadAssetAtPath<GameObject>(knight) != null && AssetDatabase.LoadAssetAtPath<GameObject>(wall) != null;
                if (!files)
                    Debug.LogWarning($"[Dungeon Rush] KayKit models not found under {Base}: building with greybox primitives instead.");
                else if (!loads)
                    Debug.LogError($"[Dungeon Rush] KayKit models exist under {Base} but cannot be loaded as GameObjects. " +
                                   "The glTFast package (com.unity.cloud.gltfast) is required to import .glb/.gltf files. " +
                                   "Add it to Packages/manifest.json, let Unity reimport, then run Dungeon Rush > Build All Scenes again. " +
                                   "Falling back to greybox primitives for this build.");
                available = loads;
                return loads;
            }
        }

        public static void ResetCache()
        {
            Mats.Clear();
            Controllers.Clear();
            available = null;
        }

        public static GameObject Load(string rel)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{Base}/{rel}");
            if (go == null) Debug.LogWarning("KayKit asset missing: " + rel);
            return go;
        }

        public static string D(string name) => $"Dungeon/{name}.gltf.glb";
        public static string H(string name) => $"Halloween/{name}.gltf";
        public static string F(string name) => $"Furniture/{name}.gltf";

        private static Texture2D Tex(string rel)
        {
            string path = $"{Base}/{rel}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>URP Lit material using a KayKit colour atlas, tinted (act colour, ice, slag...).</summary>
        public static Material Atlas(string name, string textureRel, Color tint, float emission = 0f, float smoothness = 0.15f, Color? emissionColor = null)
        {
            if (Mats.TryGetValue(name, out Material cached) && cached != null) return cached;
            BuildKit.EnsureGenFolder(BuildKit.GenMaterials);
            string path = $"{BuildKit.GenMaterials}/KK_{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            Texture2D tex = Tex(textureRel);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smoothness);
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
            Mats[name] = m;
            return m;
        }

        public const string DungeonTex = "Dungeon/dungeon_texture.png";
        public const string HalloweenTex = "Halloween/halloweenbits_texture.png";
        public const string FurnitureTex = "Furniture/furniturebits_texture.png";
        public const string KnightTex = "Weapons/knight_texture.png";
        public const string BarbarianTex = "Weapons/barbarian_texture.png";
        public const string MageTex = "Weapons/mage_texture.png";
        public const string RogueTex = "Weapons/rogue_texture.png";
        public const string SkeletonTex = "Weapons/skeleton_texture.png";

        public static string TexFor(string glb)
        {
            if (glb.Contains("Skeleton")) return SkeletonTex;
            if (glb.Contains("Barbarian")) return BarbarianTex;
            if (glb.Contains("Mage")) return MageTex;
            if (glb.Contains("Rogue")) return RogueTex;
            if (glb.StartsWith("Halloween")) return HalloweenTex;
            if (glb.StartsWith("Furniture")) return FurnitureTex;
            if (glb.StartsWith("Dungeon")) return DungeonTex;
            return KnightTex;
        }

        /// <summary>Instance a model (no colliders) with every renderer re-skinned to 'mat'.</summary>
        public static GameObject Place(string rel, Transform parent, Vector3 localPos, float yaw, Vector3 scale, Material mat)
        {
            GameObject src = Load(rel);
            if (src == null) return null;
            GameObject go = Object.Instantiate(src);
            go.name = Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(rel));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            Reskin(go, mat);
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return go;
        }

        public static void Reskin(GameObject go, Material mat)
        {
            if (mat == null) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                r.sharedMaterials = arr;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        public static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                Transform f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }

        /// <summary>Box collider fitted to a model's renderers (in the model's parent space).</summary>
        public static BoxCollider FitCollider(GameObject host, GameObject model, float shrink = 0.9f)
        {
            Renderer[] rs = model.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return null;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            var box = host.AddComponent<BoxCollider>();
            box.center = host.transform.InverseTransformPoint(b.center);
            Vector3 s = host.transform.lossyScale;
            box.size = new Vector3(b.size.x / Mathf.Max(0.001f, s.x), b.size.y / Mathf.Max(0.001f, s.y), b.size.z / Mathf.Max(0.001f, s.z)) * shrink;
            return box;
        }

        /// <summary>
        /// Builds an AnimatorController whose states use our gameplay names and play the given KayKit
        /// clips, e.g. ("Run", "Running_A"). Built once per Build All and shared by every character of
        /// that type. The asset is refilled in place, never deleted: deleting it destroyed the controller
        /// already assigned to earlier enemies in the open scene, so only the last one of each type animated.
        /// </summary>
        public static AnimatorController Controller(string name, string glbRel, (string state, string clip)[] map)
        {
            if (Controllers.TryGetValue(name, out AnimatorController built) && built != null) return built;
            BuildKit.EnsureGenFolder(BuildKit.GenAnimators);
            string path = $"{BuildKit.GenAnimators}/AC_{name}.controller";
            AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            foreach (ChildAnimatorState old in sm.states) sm.RemoveState(old.state);
            Dictionary<string, AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath($"{Base}/{glbRel}")
                .OfType<AnimationClip>().GroupBy(c => c.name).ToDictionary(g => g.Key, g => g.First());
            foreach (var (state, clipName) in map)
            {
                if (!clips.TryGetValue(clipName, out AnimationClip clip))
                {
                    Debug.LogWarning($"KayKit: clip '{clipName}' not found in {glbRel}");
                    continue;
                }
                AnimatorState st = sm.AddState(state);
                st.motion = clip;
                if (state == "Idle") sm.defaultState = st;
            }
            EditorUtility.SetDirty(ac);
            Controllers[name] = ac;
            return ac;
        }

        /// <summary>
        /// An animated character: the KayKit model under 'parent', re-skinned, with only the listed
        /// hand-slot items visible, its Animator using 'controller'.
        /// </summary>
        public static GameObject Character(string glbRel, Transform parent, float scale, Material mat, AnimatorController controller, params string[] keepItems)
        {
            GameObject go = Place("Characters/" + glbRel, parent, Vector3.zero, 0f, Vector3.one * scale, mat);
            if (go == null) return null;
            HideItems(go, keepItems);
            Animator a = go.GetComponent<Animator>();
            if (a == null) a = go.AddComponent<Animator>();
            a.runtimeAnimatorController = controller;
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return go;
        }

        /// <summary>Hides everything held in hands (and named accessories) except 'keep'.</summary>
        public static void HideItems(GameObject go, IEnumerable<string> keep, params string[] alsoHide)
        {
            var keepSet = new HashSet<string>(keep ?? Enumerable.Empty<string>());
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Transform p = r.transform.parent;
                bool held = p != null && p.name.StartsWith("handslot");
                if ((held && !keepSet.Contains(r.name)) || alsoHide.Contains(r.name)) r.gameObject.SetActive(false);
            }
        }

        /// <summary>Attach a weapon/prop model to a bone (e.g. "handslot.r").</summary>
        public static GameObject Attach(GameObject character, string bone, string rel, Material mat, Vector3? euler = null)
        {
            Transform b = FindDeep(character.transform, bone);
            if (b == null) { Debug.LogWarning("KayKit: bone not found " + bone); return null; }
            GameObject w = Place(rel, b, Vector3.zero, 0f, Vector3.one, mat);
            if (w != null && euler.HasValue) w.transform.localRotation = Quaternion.Euler(euler.Value);
            return w;
        }

        /// <summary>A frozen pose (statues, frozen courtiers, echo ghosts): samples one frame of a clip.</summary>
        public static GameObject Posed(string glbRel, Transform parent, Vector3 localPos, float yaw, float scale, Material mat, string clipName, float time, params string[] keepItems)
        {
            GameObject go = Place("Characters/" + glbRel, parent, localPos, yaw, Vector3.one * scale, mat);
            if (go == null) return null;
            HideItems(go, keepItems);
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath($"{Base}/Characters/{glbRel}").OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName);
            if (clip != null) clip.SampleAnimation(go, Mathf.Min(time, clip.length));
            Animator a = go.GetComponent<Animator>();
            if (a != null) Object.DestroyImmediate(a);
            return go;
        }
    }
}
