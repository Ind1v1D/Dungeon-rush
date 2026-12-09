using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using DungeonRush.Core;
using DungeonRush.Enemies;
using DungeonRush.Systems;
using DungeonRush.World;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// KayKit versions of the level kit and cast. BuildKit calls these when the KayKit assets are
    /// present. Every role below maps to a model, a tint from the Palette, and our animation state names.
    /// </summary>
    public static class KKBuild
    {
        public static Material Env;
        private static int act = 1;
        private static System.Random rng = new System.Random(7);

        public static void UseAct(int a)
        {
            act = a;
            rng = new System.Random(100 + a);
            Color tint = a == 2 ? new Color(0.9f, 0.66f, 0.55f) : a == 3 ? new Color(0.66f, 0.58f, 0.85f) : new Color(0.74f, 0.84f, 1f);
            Env = KK.Atlas("Dungeon_A" + a, KK.DungeonTex, tint);
        }

        private static void Static(GameObject go)
        {
            if (go == null) return;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        public static void Tiles(Transform parent, Vector3 center, float width, float depth)
        {
            Transform t = BuildKit.Group("FloorTiles", parent);
            int nx = Mathf.Max(1, Mathf.RoundToInt(width / 3f));
            int nz = Mathf.Max(1, Mathf.RoundToInt(depth / 3f));
            float sx = width / nx, sz = depth / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    double r = rng.NextDouble();
                    string tile = r < 0.05 ? "floor_tile_large_rocks" : (act == 2 && r < 0.09 ? "floor_tile_big_grate" : "floor_tile_large");
                    var pos = new Vector3(center.x - width * 0.5f + sx * (i + 0.5f), -0.06f, center.z - depth * 0.5f + sz * (j + 0.5f));
                    int rotStep = rng.Next(4);
                    // Match local X/Z scale to rotation so non-square tiles never leave gaps when turned 90/270 degrees,
                    // and add a tiny 2% overlap to seal KayKit's beveled tile edges.
                    bool swapped = rotStep % 2 == 1;
                    float scaleX = (swapped ? sz : sx) / 4f * 1.02f;
                    float scaleZ = (swapped ? sx : sz) / 4f * 1.02f;
                    Static(KK.Place(KK.D(tile), t, pos, 90f * rotStep, new Vector3(scaleX, KK.Env, scaleZ), Env));
                }
        }

        public static GameObject Wall(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = center;
            root.AddComponent<BoxCollider>().size = size;
            root.AddComponent<FadeableWall>();
            bool alongX = size.x >= size.z;
            float len = alongX ? size.x : size.z;
            float depth = alongX ? size.z : size.x;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
            float piece = len / n;
            for (int i = 0; i < n; i++)
            {
                float o = -len * 0.5f + piece * (i + 0.5f);
                Vector3 p = alongX ? new Vector3(o, -size.y * 0.5f, 0f) : new Vector3(0f, -size.y * 0.5f, o);
                double r = rng.NextDouble();
                string v = r < 0.12 ? "wall_cracked" : (r < 0.17 && act != 1 ? "wall_broken" : (r < 0.2 ? "wall_shelves" : "wall"));
                if (piece < 2f) v = "wall";
                Static(KK.Place(KK.D(v), root.transform, p, alongX ? 0f : 90f, new Vector3(piece / 4f, size.y / 4f, depth), Env));
            }
            return root;
        }

        public static GameObject Pillar(Transform parent, Vector3 pos, float height, float width = 1.4f)
        {
            var root = new GameObject("Pillar");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(width, height, width);
            box.center = Vector3.up * height * 0.5f;
            root.AddComponent<FadeableWall>();
            Static(KK.Place(KK.D(height > 3.3f ? "pillar_decorated" : "pillar"), root.transform, Vector3.zero, 0f, new Vector3(width / 1.5f, height / 4f, width / 1.5f), Env));
            return root;
        }

        /// <summary>A decorative prop (dungeon/halloween/furniture), optionally solid.</summary>
        public static GameObject Prop(Transform parent, string rel, Vector3 pos, float yaw, float scale = 1f, bool solid = true, Material mat = null)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(rel.Replace(".gltf.glb", "")));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (mat == null)
            {
                mat = rel.StartsWith("Dungeon") ? Env
                    : rel.StartsWith("Halloween") ? KK.Atlas("Halloween_A" + act, KK.HalloweenTex, act == 3 ? new Color(0.8f, 0.75f, 0.95f) : Color.white)
                    : KK.Atlas("Furniture", KK.FurnitureTex, Color.white);
            }
            GameObject m = KK.Place(rel, root.transform, Vector3.zero, 0f, Vector3.one * KK.Env * scale, mat);
            if (m == null) return root;
            if (solid) KK.FitCollider(root, m, 0.85f);
            Static(m);
            return root;
        }

        public static void WallTorch(Transform parent, Vector3 pos, float yaw)
        {
            GameObject t = Prop(parent, KK.D("torch_mounted"), pos, yaw, 1f, false);
            Light l = BuildKit.PointLight(t.transform, new Vector3(0f, 0.55f, 0.45f), new Color(1f, 0.6f, 0.28f), 6.5f, 1.8f);
            GameObject flame = Combat.FireFx.CreateFlame(t.transform, new Vector3(0f, 0.42f, 0.42f), 0.3f, true, "TorchFire");
            flame.AddComponent<FlameFlicker>();
            l.gameObject.AddComponent<Combat.LightFlicker>().amount = 0.25f;
        }

        public static readonly (string, string)[] HeroMap =
        {
            ("Idle", "Idle"), ("Walk", "Walking_A"), ("Run", "Running_A"),
            ("Attack1", "1H_Melee_Attack_Slice_Diagonal"), ("Attack2", "1H_Melee_Attack_Slice_Horizontal"), ("Attack3", "1H_Melee_Attack_Stab"),
            ("Heavy", "2H_Melee_Attack_Chop"), ("Roll", "Dodge_Forward"), ("Dash", "Running_B"),
            ("Hit", "Hit_A"), ("Death", "Death_A"), ("DeathPose", "Death_A_Pose"),
            ("Aim", "2H_Ranged_Aiming"), ("Shoot", "2H_Ranged_Shoot"), ("Cast", "Spellcast_Shoot"), ("Nova", "Spellcast_Raise"),
            ("Drink", "Use_Item"), ("Interact", "Interact"),
        };

        [MenuItem("Dungeon Rush/Refresh Kael Bow Animations")]
        public static void RefreshKaelBowAnimations()
        {
            const string controllerPath = BuildKit.GenAnimators + "/AC_Kael.controller";
            const string characterPath = KK.Base + "/Characters/Knight.glb";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                Debug.LogError($"Could not find Kael's animator controller at {controllerPath}.");
                return;
            }

            var clips = AssetDatabase.LoadAllAssetsAtPath(characterPath)
                .OfType<AnimationClip>()
                .GroupBy(clip => clip.name)
                .ToDictionary(group => group.Key, group => group.First());
            string[] stateNames = { "Aim", "Shoot" };
            string[] clipNames = { "2H_Ranged_Aiming", "2H_Ranged_Shoot" };
            AnimatorState[] states = controller.layers
                .SelectMany(layer => layer.stateMachine.states)
                .Select(child => child.state)
                .ToArray();

            for (int i = 0; i < stateNames.Length; i++)
            {
                AnimatorState state = states.FirstOrDefault(candidate => candidate.name == stateNames[i]);
                if (state == null || !clips.TryGetValue(clipNames[i], out AnimationClip clip))
                {
                    Debug.LogError($"Could not map Kael's {stateNames[i]} state to {clipNames[i]}.");
                    return;
                }
                state.motion = clip;
                EditorUtility.SetDirty(state);
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("Kael's bow aim and shoot animations now use the two-handed ranged poses.");
        }

        public static GameObject Kael(Transform visual, out GameObject sword, out GameObject bow, out GameObject staff, out CharacterAnimator driver)
        {
            AnimatorController ac = KK.Controller("Kael", "Characters/Knight.glb", HeroMap);
            Material body = KK.Atlas("Kael", KK.KnightTex, new Color(1f, 0.95f, 0.88f));
            GameObject model = KK.Character("Knight.glb", visual, KK.Char, body, ac, "1H_Sword", "Round_Shield");
            Transform cape = KK.FindDeep(model.transform, "Knight_Cape");
            if (cape != null) cape.GetComponent<Renderer>().sharedMaterial = BuildKit.Mat("KaelCapeGold", Palette.KaelCloak, 0.25f, 0.25f);
            sword = KK.FindDeep(model.transform, "1H_Sword").gameObject;
            bow = KK.Attach(model, "handslot.r", "Weapons/crossbow_1handed.gltf", KK.Atlas("Rogue", KK.RogueTex, Color.white));
            staff = KK.Attach(model, "handslot.r", "Weapons/staff.gltf", KK.Atlas("Mage", KK.MageTex, Color.white));
            driver = visual.parent.gameObject.AddComponent<CharacterAnimator>();
            driver.animator = model.GetComponent<Animator>();
            return model;
        }

        private static readonly (string, string)[] MinionMap =
        {
            ("Idle", "Idle"), ("CombatIdle", "Idle_Combat"), ("Walk", "Walking_D_Skeletons"), ("Run", "Running_C"),
            ("Windup", "Idle_Combat"), ("Attack", "Unarmed_Melee_Attack_Punch_A"), ("Hit", "Hit_A"),
            ("Death", "Death_C_Skeletons"), ("DeathPose", "Death_C_Pose"), ("Spawn", "Spawn_Ground_Skeletons"),
        };

        private static readonly (string, string)[] CrawlerMap =
        {
            ("Idle", "Idle_Combat"), ("CombatIdle", "Idle_Combat"), ("Walk", "Running_B"), ("Run", "Running_C"),
            ("Windup", "Idle_Combat"), ("Attack", "Running_C"), ("Hit", "Hit_A"),
            ("Death", "Death_A"), ("DeathPose", "Death_A_Pose"), ("Spawn", "Spawn_Ground_Skeletons"),
        };

        private static readonly (string, string)[] ImpMap =
        {
            ("Idle", "Idle"), ("CombatIdle", "Idle_Combat"), ("Walk", "Running_C"), ("Run", "Running_C"),
            ("Windup", "Idle_Combat"), ("Attack", "Unarmed_Melee_Attack_Punch_A"), ("Hit", "Hit_A"),
            ("Death", "Death_C_Skeletons"), ("DeathPose", "Death_C_Pose"), ("Spawn", "Spawn_Ground_Skeletons"),
        };

        private static readonly (string, string)[] WarriorMap =
        {
            ("Idle", "Idle"), ("CombatIdle", "Blocking"), ("Walk", "Walking_B"), ("Run", "Running_A"),
            ("Windup", "Block"), ("Attack", "1H_Melee_Attack_Chop"), ("Hit", "Hit_B"),
            ("Death", "Death_A"), ("DeathPose", "Death_A_Pose"), ("Spawn", "Spawn_Ground_Skeletons"),
        };

        private static readonly (string, string)[] MageMap =
        {
            ("Idle", "Idle_B"), ("Walk", "Idle_Combat"), ("Run", "Idle_Combat"),
            ("Windup", "Spellcast_Raise"), ("Attack", "Spellcast_Shoot"), ("Hit", "Hit_B"),
            ("Death", "Death_C_Skeletons"), ("DeathPose", "Death_C_Pose"), ("Spawn", "Spawn_Air"),
        };

        private static readonly (string, string)[] BruteMap =
        {
            ("Idle", "2H_Melee_Idle"), ("Walk", "Walking_A"), ("Run", "Running_A"),
            ("Windup", "Spellcast_Raise"), ("Attack", "2H_Melee_Attack_Chop"), ("Hit", "Hit_B"),
            ("Death", "Death_B"), ("DeathPose", "Death_B_Pose"),
        };

        public static readonly (string, string)[] ForgemasterMap =
        {
            ("Idle", "2H_Melee_Idle"), ("Walk", "Walking_A"), ("Run", "Running_A"),
            ("Windup", "Spellcast_Raise"), ("Heavy", "2H_Melee_Attack_Chop"), ("Spin", "2H_Melee_Attack_Spinning"),
            ("Jump", "Jump_Full_Long"), ("Roar", "Cheer"), ("Stunned", "Sit_Floor_Idle"), ("Hit", "Hit_A"),
            ("Death", "Death_A"), ("DeathPose", "Death_A_Pose"),
        };

        public static readonly (string, string)[] KingMap =
        {
            ("Idle", "2H_Melee_Idle"), ("Walk", "Walking_A"), ("Run", "Running_A"),
            ("Windup", "Block"), ("Attack1", "2H_Melee_Attack_Slice"), ("Heavy", "2H_Melee_Attack_Chop"),
            ("Cast", "Spellcast_Shoot"), ("Nova", "Spellcast_Long"), ("Hit", "Hit_B"),
            ("Death", "Sit_Floor_Down"), ("DeathPose", "Sit_Floor_Idle"),
        };

        /// <summary>Adds the model + animation driver to an enemy root built by BuildKit.</summary>
        public static Transform EnemyModel(GameObject enemyRoot, string glb, float scale, Material mat, string controllerName, (string, string)[] map,
            string[] keep, out GameObject model, float visualY = 0f)
        {
            Transform v = BuildKit.Group("Visual", enemyRoot.transform, new Vector3(0f, visualY, 0f));
            AnimatorController ac = KK.Controller(controllerName, "Characters/" + glb, map);
            model = KK.Character(glb, v, scale, mat, ac, keep);
            var driver = enemyRoot.AddComponent<CharacterAnimator>();
            driver.animator = model.GetComponent<Animator>();
            return v;
        }

        public static Transform Shade(GameObject e)
        {
            Transform v = EnemyModel(e, "Skeleton_Minion.glb", KK.Char, KK.Atlas("Shade", KK.SkeletonTex, new Color(0.44f, 0.38f, 0.58f), 0.05f), "Shade", MinionMap, null, out GameObject m);
            Transform eyes = KK.FindDeep(m.transform, "Skeleton_Minion_Eyes");
            if (eyes != null) eyes.GetComponent<Renderer>().sharedMaterial = KK.Atlas("ShadeEyes", KK.SkeletonTex, Palette.EnemyEyes, 4f, 0.2f, Palette.EnemyEyes);
            return v;
        }

        public static Transform Crawler(GameObject e)
        {
            Material mat = KK.Atlas("Crawler", KK.SkeletonTex, new Color(0.58f, 0.88f, 1f), 0.35f, 0.7f, Palette.Ice);
            Transform v = EnemyModel(e, "Skeleton_Rogue.glb", KK.Char * 0.96f, mat, "Crawler", CrawlerMap, null, out GameObject m);
            Transform eyes = KK.FindDeep(m.transform, "Skeleton_Rogue_Eyes");
            if (eyes != null) eyes.GetComponent<Renderer>().sharedMaterial = KK.Atlas("CrawlerEyes", KK.SkeletonTex, new Color(0.75f, 0.98f, 1f), 5f, 0.2f, Palette.Ice);
            Transform hood = KK.FindDeep(m.transform, "Skeleton_Rogue_Hood");
            if (hood != null) hood.GetComponent<Renderer>().sharedMaterial = BuildKit.IceMat;
            Transform cape = KK.FindDeep(m.transform, "Skeleton_Rogue_Cape");
            if (cape != null) cape.GetComponent<Renderer>().sharedMaterial = BuildKit.IceMat;
            KK.Attach(m, "handslot.r", "Weapons/Skeleton_Blade.gltf", BuildKit.IceMat);
            KK.Attach(m, "handslot.l", "Weapons/Skeleton_Blade.gltf", BuildKit.IceMat);
            GameObject shell = KK.Attach(m, "chest", "Weapons/shield_spikes.gltf", BuildKit.IceMat, new Vector3(15f, 180f, 0f));
            if (shell != null)
            {
                shell.transform.localPosition = new Vector3(0f, 0.12f, -0.35f);
                shell.transform.localScale = Vector3.one * 0.75f;
            }
            BuildKit.PointLight(v, new Vector3(0f, 1.1f, 0.35f), Palette.Ice, 4.5f, 1.1f);
            return v;
        }

        public static Transform Imp(GameObject e)
        {
            Material mat = KK.Atlas("Imp", KK.SkeletonTex, new Color(1f, 0.45f, 0.14f), 0.75f, 0.3f, Palette.Lava);
            Transform v = EnemyModel(e, "Skeleton_Minion.glb", KK.Char * 0.62f, mat, "Imp", ImpMap, null, out GameObject m);
            Transform eyes = KK.FindDeep(m.transform, "Skeleton_Minion_Eyes");
            if (eyes != null) eyes.GetComponent<Renderer>().sharedMaterial = KK.Atlas("ImpEyes", KK.SkeletonTex, Palette.Gold, 5f, 0.2f, Palette.Gold);
            Combat.FireFx.CreateFlame(v, new Vector3(0f, 1.05f, 0f), 0.28f, false, "ImpFlame");
            BuildKit.PointLight(v, new Vector3(0f, 0.9f, 0f), Palette.Ember, 3.5f, 1.1f);
            return v;
        }

        public static Transform Warrior(GameObject e, bool sentinel)
        {
            Material mat = sentinel
                ? KK.Atlas("Sentinel", KK.SkeletonTex, new Color(1f, 0.66f, 0.42f), 0.25f, 0.35f, Palette.Lava)
                : KK.Atlas("Husk", KK.SkeletonTex, new Color(0.92f, 0.78f, 0.52f), 0f, 0.3f);
            Transform v = EnemyModel(e, "Skeleton_Warrior.glb", KK.Char, mat, sentinel ? "Sentinel" : "Husk", WarriorMap, null, out GameObject m);
            KK.Attach(m, "handslot.l", sentinel ? "Weapons/Skeleton_Shield_Large_B.gltf" : "Weapons/Skeleton_Shield_Large_A.gltf", mat);
            KK.Attach(m, "handslot.r", sentinel ? "Weapons/Skeleton_Axe.gltf" : "Weapons/Skeleton_Blade.gltf", mat);
            Transform eyes = KK.FindDeep(m.transform, "Skeleton_Warrior_Eyes");
            if (eyes != null) eyes.GetComponent<Renderer>().sharedMaterial = KK.Atlas("WarriorEyes", KK.SkeletonTex, sentinel ? Palette.Ember : Palette.EnemyEyes, 4f);
            return v;
        }

        public static Transform Wraith(GameObject e)
        {
            Material mat = KK.Atlas("Wraith", KK.SkeletonTex, new Color(0.52f, 0.47f, 0.44f), 0.05f);
            Transform v = EnemyModel(e, "Skeleton_Mage.glb", KK.Char, mat, "Wraith", MageMap, null, out GameObject m, 1.4f);
            KK.Attach(m, "handslot.r", "Weapons/Skeleton_Staff.gltf", mat);
            Transform eyes = KK.FindDeep(m.transform, "Skeleton_Mage_Eyes");
            if (eyes != null) eyes.GetComponent<Renderer>().sharedMaterial = KK.Atlas("WraithEyes", KK.SkeletonTex, Palette.Ember, 4f);
            BuildKit.PointLight(v, new Vector3(0f, 1.2f, 0.4f), Palette.Ember, 4f, 1.2f);
            return v;
        }

        public static Transform Brute(GameObject e)
        {
            Material mat = KK.Atlas("Brute", KK.BarbarianTex, new Color(0.7f, 0.42f, 0.32f), 0.15f, 0.2f, Palette.Lava);
            return EnemyModel(e, "Barbarian.glb", KK.Char * 1.3f, mat, "Brute", BruteMap, new[] { "2H_Axe" }, out _);
        }

        private static readonly string[] CourtModels = { "Rogue_Hooded", "Knight", "Barbarian", "Mage", "Rogue" };
        private static readonly (string clip, float t)[] Poses =
        {
            ("Cheer", 0.35f), ("Interact", 0.45f), ("Block", 0.3f), ("Use_Item", 0.5f), ("Sit_Floor_Idle", 0.2f),
            ("Hit_A", 0.15f), ("Spellcasting", 0.3f), ("Unarmed_Idle", 0.1f), ("PickUp", 0.4f),
        };

        public static GameObject Frozen(Transform root, string id, float scale, Material mat)
        {
            string model;
            (string clip, float t) pose;
            int h = Mathf.Abs(id.GetHashCode());
            switch (id)
            {
                case "echo_orrin": case "statue_orrin": model = "Knight"; pose = ("2H_Melee_Idle", 0.2f); break;
                case "echo_cinder": case "statue_cinder": model = "Rogue_Hooded"; pose = ("Interact", 0.3f); break;
                case "statue_elira": model = "Mage"; pose = ("Unarmed_Idle", 0.1f); break;
                case "echo_smith": model = "Barbarian"; pose = ("Interact", 0.5f); break;
                case "statue_family": model = "Knight"; pose = ("Cheer", 0.6f); break;
                case "child": model = "Rogue_Hooded"; pose = ("Sit_Floor_Idle", 0.2f); break;
                case "cook": model = "Barbarian"; pose = ("Use_Item", 0.4f); break;
                default: model = CourtModels[h % CourtModels.Length]; pose = Poses[(h / 7) % Poses.Length]; break;
            }
            if (mat == null) mat = BuildKit.IceMat;
            GameObject g = KK.Posed(model + ".glb", root, Vector3.zero, 0f, KK.Char * scale, mat, pose.clip, pose.t);
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 1.8f;
            col.center = new Vector3(0f, 0.9f, 0f);
            return g;
        }

        public static GameObject Crate(Transform parent, Vector3 pos)
        {
            bool barrel = rng.NextDouble() < 0.35;
            var root = new GameObject(barrel ? "Barrel" : "Crate");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, rng.Next(0, 90), 0f);
            GameObject m = KK.Place(KK.D(barrel ? "barrel_small" : "box_small"), root.transform, Vector3.zero, 0f, Vector3.one * (barrel ? 0.75f : 0.85f), Env);
            KK.FitCollider(root, m, 0.95f);
            return root;
        }
    }
}
