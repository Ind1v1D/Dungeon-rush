using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Story;
using DungeonRush.Systems;
using DungeonRush.UI;
using DungeonRush.World;
using static DungeonRush.EditorTools.BuildKit;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// Menu: Dungeon Rush > Build All Scenes. Generates the whole game (menu, three acts, credits,
    /// sandbox) from the design plan. Levels run north (+Z); rooms are joined by short corridors.
    /// Re-run any time: scenes are regenerated, EnemyData tuning is kept.
    /// Batch: unity run . -- -executeMethod DungeonRush.EditorTools.GameBuilder.BuildAllBatch
    /// </summary>
    public static class GameBuilder
    {
        [MenuItem("Dungeon Rush/Build All Scenes", priority = 0)]
        public static void BuildAllMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
            EditorSceneManager.OpenScene(Path(SceneNames.MainMenu));
            string note = KK.Available && KN.Available ? "" : "\n\nWARNING: the KayKit/Kenney models could not be loaded, so greybox primitives were used. " +
                "Install the glTFast package (com.unity.cloud.gltfast), let Unity reimport, and build again. See the Console.";
            EditorUtility.DisplayDialog("Dungeon Rush", "All scenes built.\nOpen MainMenu and press Play." + note, "Let's go");
        }

        public static void BuildAllBatch()
        {
            BuildAll();
            Debug.Log("DUNGEON RUSH BUILD: all scenes generated OK");
        }

        [MenuItem("Dungeon Rush/Build Windows Player", priority = 20)]
        public static void BuildWindowsMenu() => BuildWindows();

        public static void BuildWindowsBatch()
        {
            BuildAll();
            BuildWindows();
        }

        private static void BuildWindows()
        {
            PlayerSettings.productName = "Dungeon Rush";
            PlayerSettings.companyName = "Assylzhan & Yerdaulet";
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/Windows/DungeonRush.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"DUNGEON RUSH PLAYER BUILD: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB");
        }

        private static string Path(string scene) => $"{SceneDir}/{scene}.unity";

        public static void BuildAll()
        {
            EnsureFolder("Assets", "_DungeonRush");
            EnsureFolder(Root, "Generated");
            foreach (string sub in new[] { GenMaterials, GenAnimators, GenEnemyData, GenPostProcessing, GenTextures, GenMeshes }) EnsureGenFolder(sub);
            EnsureFolder(Root, "Scenes");
            Random.InitState(1234);
            KK.ResetCache();
            KN.ResetCache();
            bool kk = KK.Available, kn = KN.Available;
            if (!kk || !kn) Debug.LogError($"[Dungeon Rush] Building with greybox fallbacks (KayKit models: {(kk ? "OK" : "unavailable")}, Kenney models: {(kn ? "OK" : "unavailable")}). See the previous Console message for the fix.");
            BuildGameAssets();

            BuildMainMenu();
            BuildAct1();
            BuildAct2();
            BuildAct3();
            BuildCredits();
            BuildSandbox();

            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(Path(SceneNames.MainMenu), true),
                new EditorBuildSettingsScene(Path(SceneNames.Act1), true),
                new EditorBuildSettingsScene(Path(SceneNames.Act2), true),
                new EditorBuildSettingsScene(Path(SceneNames.Act3), true),
                new EditorBuildSettingsScene(Path(SceneNames.Credits), true),
                new EditorBuildSettingsScene(Path(SceneNames.Sandbox), false),
            };
            string prototypePath = Path("Prototype_Crownhall");
            if (System.IO.File.Exists(prototypePath)) buildScenes.Add(new EditorBuildSettingsScene(prototypePath, false));
            EditorBuildSettings.scenes = buildScenes.ToArray();
            PlayerSettings.productName = "Dungeon Rush";
            AssetDatabase.SaveAssets();
        }

        private static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        private static void Save(Scene s, string name)
        {
            EditorSceneManager.SaveScene(s, Path(name));
        }

        private static ArenaEncounter Arena(Transform parent, string id, Vector3 center, Vector3 size, Door[] lockDoors, params List<EnemyBase>[] waves)
        {
            var a = Zone<ArenaEncounter>(parent, "Arena_" + id, center, size);
            a.persistentId = "arena_" + id;
            a.lockDoors = lockDoors;
            a.openOnClear = new Door[0];
            a.waves = waves.Select(w => new ArenaEncounter.Wave { enemies = w }).ToList();
            return a;
        }

        private static List<EnemyBase> W(params EnemyBase[] e) => e.ToList();

        private static void BuildAct1()
        {
            Scene scene = NewScene();
            UseAct(1);
            Lighting("Act1", Palette.Moonlight, 0.55f, new Vector3(50f, -35f, 0f),
                Palette.FrostAmbientSky, new Color(0.16f, 0.19f, 0.27f), Palette.FrostAmbientGround,
                new Color(0.9f, 0.95f, 1.05f), -5f, 12f, 0.45f, 0.45f);

            Transform level = Group("Level");
            Transform props = Group("Props");
            Transform enemies = Group("Enemies");
            Transform logic = Group("Logic");
            var wps = new List<Transform>();

            Dress(props, Room(level, "R1_Gatehouse", new Vector3(0f, 0f, 0f), 14f, 12f), 1, null, KK.D("barrel_large"), KK.D("crates_stacked"), null);
            Transform spawn = Group("PlayerSpawn", logic, new Vector3(0f, 0f, -3.5f));
            Brazier(props, new Vector3(-5f, 0f, -4f), true);
            for (int i = 0; i < 6; i++) Prim(PrimitiveType.Sphere, "SnowDrift", new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-5f, 5f)), new Vector3(Random.Range(1f, 2.5f), 0.4f, Random.Range(1f, 2f)), Mat("Snow", new Color(0.82f, 0.88f, 0.95f)), props, false);
            Crate(props, new Vector3(5f, 0f, 3f));
            Crate(props, new Vector3(5.8f, 0f, 1.8f));
            StoryTrigger wake = StoryZone(logic, new Vector3(0f, 0f, -3.5f), new Vector3(6f, 4f, 6f), "a1_wake", true);
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 6f)));

            Corridor(level, 6f, 10f);
            Dress(props, Room(level, "R2_FrozenCorridor", new Vector3(0f, 0f, 18f), 8f, 16f), 1, KK.D("keg"), null, KK.D("barrel_small_stack"), null);
            FrozenPerson(props, new Vector3(-2.6f, 0f, 14f), 90f, "guard_tomas", 1f, null, true, 5f);
            FrozenPerson(props, new Vector3(2.6f, 0f, 17f), -90f, "guard_ilse", 1f, null, true, 25f);
            FrozenPerson(props, new Vector3(-2.4f, 0f, 21f), 70f, "guard_young", 0.9f, null, true, 8f);
            Note(props, new Vector3(2.8f, 0f, 12f), "n_guard_log");
            Brazier b2 = Brazier(props, new Vector3(2.6f, 0f, 23.5f), false, false, "a1_brazier_corridor");
            Door d2 = Door(level, "Door_R2", new Vector3(0f, 0f, 26.5f), 4f, true, "a1_door_corridor");
            var lock2 = Group("BrazierLock_R2", logic).gameObject.AddComponent<BrazierLock>();
            lock2.braziers = new[] { b2 };
            lock2.targets = new MonoBehaviour[] { d2 };
            lock2.message = "Warmth spreads. The gate grinds open.";
            StoryZone(logic, new Vector3(0f, 0f, 12f), new Vector3(8f, 4f, 3f), "a1_corridor");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 24f)));

            Corridor(level, 26f, 30f);
            Dress(props, Room(level, "R3_Kitchen", new Vector3(0f, 0f, 38f), 16f, 16f), 1, null, null, null, null);
            Deco(props, PrimitiveType.Cube, "Table", new Vector3(-4f, 0.45f, 40f), new Vector3(4f, 0.9f, 1.4f), Prop, KK.D("table_long_decorated_A"), 90f);
            Deco(props, PrimitiveType.Cube, "Shelf", new Vector3(-5f, 0f, 45.3f), Vector3.zero, Prop, KK.D("shelves"), 180f);
            GameObject hearth = Prim(PrimitiveType.Cube, "Hearth", new Vector3(6.5f, 1f, 44f), new Vector3(2.5f, 2f, 1.5f), Stone, props);
            if (KN.Available) KN.Skin(hearth, "Graveyard/altar-stone.glb", KN.Mat("Graveyard", new Color(0.72f, 0.76f, 0.86f)));
            FrozenPerson(props, new Vector3(-4f, 0f, 41.6f), 180f, "cook", 1f, null, true, 15f);
            FrozenPerson(props, new Vector3(6f, 0f, 42.2f), 0f, "scullion", 0.75f, null, true, 35f);
            Note(props, new Vector3(-6.5f, 0f, 35f), "n_cook");
            Crate(props, new Vector3(6.5f, 0f, 32f));
            Crate(props, new Vector3(-6.5f, 0f, 44.5f));
            Brazier(props, new Vector3(-7f, 0f, 31f), true);
            Door d3s = Door(level, "Door_R3_S", new Vector3(0f, 0f, 29.5f), 4f, true, null, true);
            Door d3n = Door(level, "Door_R3_N", new Vector3(0f, 0f, 46.5f), 4f, true, null, true);
            Arena(logic, "a1_kitchen", new Vector3(0f, 0f, 38f), new Vector3(14f, 4f, 12f), new[] { d3s, d3n },
                W(Shade(enemies, new Vector3(-3f, 0f, 41f)), Shade(enemies, new Vector3(3f, 0f, 42f))),
                W(Shade(enemies, new Vector3(0f, 0f, 44f))));
            StoryZone(logic, new Vector3(0f, 0f, 31.5f), new Vector3(8f, 4f, 2f), "a1_kitchen");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 46f)));

            Corridor(level, 46f, 50f);
            Dress(props, Room(level, "R4_Gallery", new Vector3(0f, 0f, 59f), 18f, 18f), 1, KK.D("rubble_half"), null, null, KK.D("rubble_half"));
            for (int i = 0; i < 5; i++) Deco(props, PrimitiveType.Cube, "Rubble", new Vector3(Random.Range(-7f, 7f), 0.3f, Random.Range(52f, 66f)), new Vector3(Random.Range(0.6f, 1.4f), 0.6f, Random.Range(0.6f, 1.4f)), Stone, KK.D("rubble_half"), Random.Range(0f, 360f), 0.45f);
            Pillar(level, new Vector3(-5f, 0f, 59f));
            Pillar(level, new Vector3(5f, 0f, 59f));
            Brazier(props, new Vector3(7.5f, 0f, 51.5f), true);
            Door d4s = Door(level, "Door_R4_S", new Vector3(0f, 0f, 49.5f), 4f, true, null, true);
            Door d4n = Door(level, "Door_R4_N", new Vector3(0f, 0f, 68.5f), 4f, true, null, true);
            Arena(logic, "a1_gallery", new Vector3(0f, 0f, 59f), new Vector3(16f, 4f, 14f), new[] { d4s, d4n },
                W(Crawler(enemies, new Vector3(0f, 0f, 65f))),
                W(Crawler(enemies, new Vector3(-5f, 0f, 65f)), Shade(enemies, new Vector3(4f, 0f, 64f)), Shade(enemies, new Vector3(6f, 0f, 62f))));
            StoryZone(logic, new Vector3(0f, 0f, 51.5f), new Vector3(8f, 4f, 2f), "a1_gallery");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 68f)));

            Corridor(level, 68f, 72f);
            RoomInfo r5 = Room(level, "R5_Armory", new Vector3(0f, 0f, 82f), 18f, 20f, 4f, 4f, 0f, 0f, false);
            FloorSlab(level, "FloorSouth", new Vector3(0f, 0f, 78f), 18f, 12f);
            FloorSlab(level, "FloorNorth", new Vector3(0f, 0f, 89.5f), 18f, 5f);
            Prim(PrimitiveType.Cube, "ChasmDark", new Vector3(0f, -4f, 85.5f), new Vector3(18f, 1f, 3f), Dark, level, false);
            GameObject blockL = Prim(PrimitiveType.Cube, "ChasmBlock_L", new Vector3(-5.25f, 1f, 85.5f), new Vector3(7.5f, 2f, 3f), Dark, level);
            GameObject blockR = Prim(PrimitiveType.Cube, "ChasmBlock_R", new Vector3(5.25f, 1f, 85.5f), new Vector3(7.5f, 2f, 3f), Dark, level);
            GameObject blockC = Prim(PrimitiveType.Cube, "ChasmBlock_C", new Vector3(0f, 1f, 85.5f), new Vector3(3f, 2f, 3f), Dark, level);
            foreach (GameObject b in new[] { blockL, blockR, blockC })
            {
                b.GetComponent<Renderer>().enabled = false;
                b.AddComponent<ProjectilePassThrough>();
            }
            Prim(PrimitiveType.Cube, "ChasmEdge_S", new Vector3(0f, 0.05f, 83.9f), new Vector3(18f, 0.1f, 0.2f), Trim, level, false);
            Prim(PrimitiveType.Cube, "ChasmEdge_N", new Vector3(0f, 0.05f, 87.1f), new Vector3(18f, 0.1f, 0.2f), Trim, level, false);
            GameObject bridge = Prim(PrimitiveType.Cube, "Bridge", new Vector3(0f, -0.5f, 85.5f), new Vector3(3f, 1f, 3.4f), Prop, level);
            if (KK.Available) KN.Skin(bridge, KN.KayKit(KK.D("floor_wood_large")), KKBuild.Env);
            bridge.SetActive(false);
            var extend = Group("ExtendBridge", logic).gameObject.AddComponent<ActivateObjects>();
            extend.show = new[] { bridge };
            extend.hide = new[] { blockC };
            Transform sw = Group("FarSwitch", level, new Vector3(6f, 1.8f, 91.3f));
            GameObject swPlate = Prim(PrimitiveType.Cube, "Plate", Vector3.zero, new Vector3(1.2f, 1.2f, 0.3f), Mat("SwitchOff", new Color(0.5f, 0.2f, 0.1f), 1.5f), sw);
            Prim(PrimitiveType.Cube, "Frame", new Vector3(0f, 0f, 0.1f), new Vector3(1.5f, 1.5f, 0.2f), Trim, sw, false);
            var arrowSwitch = sw.gameObject.AddComponent<ArrowSwitch>();
            arrowSwitch.targets = new MonoBehaviour[] { extend };
            arrowSwitch.persistentId = "a1_bridge_switch";
            arrowSwitch.indicator = swPlate.GetComponent<Renderer>();
            Transform rack = Group("BowRack", props, new Vector3(-6f, 0f, 76f));
            GameObject rackPrim = Prim(PrimitiveType.Cube, "Rack", new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 1.6f, 0.4f), Prop, rack);
            Transform bowDisplay = Group("BowDisplay", rack, new Vector3(0f, 1.3f, 0.5f));
            if (KK.Available)
            {
                KN.Skin(rackPrim, KN.KayKit(KK.D("shelf_small")), KKBuild.Env);
                GameObject cb = KK.Place("Weapons/crossbow_1handed.gltf", bowDisplay, Vector3.zero, 0f, Vector3.one * 1.3f, KK.Atlas("Rogue", KK.RogueTex, Color.white));
                if (cb != null) cb.transform.localRotation = Quaternion.Euler(0f, 90f, 15f);
            }
            else
            {
                Prim(PrimitiveType.Cube, "Bow", Vector3.zero, new Vector3(0.1f, 1.1f, 0.1f), Mat("Wood", Palette.Wood), bowDisplay, false, new Vector3(0f, 0f, 15f));
                Prim(PrimitiveType.Cube, "Glint", new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.05f, 0.05f), Gold, bowDisplay, false);
            }
            PointLight(rack, new Vector3(0f, 2.2f, 1f), Palette.Gold, 4f, 1.5f);
            var bowPickup = rack.gameObject.AddComponent<WeaponPickup>();
            bowPickup.weapon = WeaponType.Bow;
            bowPickup.display = bowDisplay.gameObject;
            bowPickup.dialogueId = "a1_bow";
            bowPickup.hint = "[2] or [Q]  Bow equipped — click to shoot, hold RMB to charge. Shoot the switch across the chasm.";
            bowPickup.point = rack;
            bowPickup.range = 2.4f;
            for (int i = 0; i < 3; i++) Deco(props, PrimitiveType.Cube, "WeaponRack", new Vector3(-7.5f, 0.8f, 79f + i * 1.6f), new Vector3(0.4f, 1.6f, 1.2f), Prop, KK.D("sword_shield"), 90f);
            Brazier(props, new Vector3(7.5f, 0f, 73.5f), true);
            Brazier(props, new Vector3(-7.5f, 0f, 90.5f), true);
            StoryZone(logic, new Vector3(0f, 0f, 74f), new Vector3(8f, 4f, 2f), "a1_armory");
            wps.Add(Waypoint(logic, new Vector3(-6f, 0f, 76f)));
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 92f)));

            Corridor(level, 92f, 96f);
            Dress(props, Room(level, "R6_Chapel", new Vector3(0f, 0f, 104f), 16f, 16f, 4f, 4f, 3f, 0f, true, 2f), 1, KK.D("candle_triple"), KK.D("candle_triple"), KK.D("shelf_small_candles"), KK.D("shelf_small_candles"));
            for (int row = 0; row < 3; row++)
                foreach (float x in new[] { -4f, 4f })
                    Deco(props, PrimitiveType.Cube, "Pew", new Vector3(x, 0.4f, 99f + row * 2.5f), new Vector3(4f, 0.8f, 0.8f), Prop, KK.H("bench"), 0f, 1.3f);
            GameObject altar = Prim(PrimitiveType.Cube, "Altar", new Vector3(0f, 0.6f, 110f), new Vector3(3f, 1.2f, 1.2f), Stone, props);
            if (KN.Available) KN.Skin(altar, "Graveyard/altar-stone.glb", KN.Mat("Graveyard", new Color(0.72f, 0.76f, 0.86f)));
            if (KK.Available) KKBuild.Prop(props, KK.D("candle_triple"), new Vector3(0f, 1.2f, 110f), 0f, 0.8f, false);
            Brazier(props, new Vector3(-2.5f, 0f, 110.5f), false, false, "a1_chapel_brazier_l");
            Brazier(props, new Vector3(2.5f, 0f, 110.5f), true);
            GameObject rubble = Prim(PrimitiveType.Cube, "Rubble_N (heavy attack)", new Vector3(0f, 1.2f, 112.6f), new Vector3(4.2f, 2.4f, 1.2f), Mat("Cracked", new Color(0.5f, 0.47f, 0.45f)), level);
            if (KK.Available) KN.Skin(rubble, KN.KayKit(KK.D("rubble_large")), KKBuild.Env);
            rubble.AddComponent<DamageFlash>();
            var bw = rubble.AddComponent<BreakableWall>();
            bw.persistentId = "a1_chapel_rubble";
            bw.hint = "Rubble blocks the way. A heavy blow could clear it. [RMB]";
            GameObject cracked = Prim(PrimitiveType.Cube, "CrackedWall_E (secret)", new Vector3(8.5f, 1.5f, 106f), new Vector3(1f, 3f, 3f), Mat("Cracked", new Color(0.5f, 0.47f, 0.45f)), level);
            if (KK.Available) KN.Skin(cracked, KN.KayKit(KK.D("wall_cracked")), KKBuild.Env, 90f);
            cracked.AddComponent<DamageFlash>();
            cracked.AddComponent<FadeableWall>();
            var cw = cracked.AddComponent<BreakableWall>();
            cw.persistentId = "a1_chapel_secret";
            cw.breakMessage = "A hidden alcove!";
            Room(level, "R6_Secret", new Vector3(12f, 0f, 106f), 6f, 5f, 0f, 0f, 0f, 3f);
            var cache = Group("EmberCache", props, new Vector3(13f, 0.6f, 106.8f));
            var cachePickup = cache.gameObject.AddComponent<EmberPickup>();
            cachePickup.embers = 60;
            cachePickup.heal = 30f;
            cachePickup.persistentId = "a1_cache_chapel";
            Note(props, new Vector3(11f, 0f, 104.5f), "n_cinder_letter");
            if (KK.Available)
            {
                KKBuild.Prop(props, KK.D("trunk_large_A"), new Vector3(13.6f, 0f, 104.6f), -90f);
                KKBuild.Prop(props, KK.D("coin_stack_large"), new Vector3(13.4f, 0f, 107.8f), 0f, 1f, false);
            }
            PointLight(props, new Vector3(12f, 2.2f, 106f), Palette.Gold, 6f, 1.6f);
            StoryZone(logic, new Vector3(0f, 0f, 97.5f), new Vector3(8f, 4f, 2f), "a1_chapel");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 112f)));

            Corridor(level, 112f, 116f);
            Dress(props, Room(level, "R7_Antechamber", new Vector3(0f, 0f, 121f), 10f, 10f), 1, KK.D("keg"), KK.D("bed_floor"), KK.D("candle_triple"), KK.D("candle_triple"));
            Campfire(props, new Vector3(0f, 0f, 121f), "a1_c1");
            Door gate = Door(level, "Door_TutorialGate", new Vector3(0f, 0f, 126.5f), 4f, true);
            Prim(PrimitiveType.Cube, "IceSeal", new Vector3(0f, 1.5f, -0.35f), new Vector3(3.8f, 2.9f, 0.3f), IceMat, gate.transform, false);
            var seal = Group("FrozenSeal", props, new Vector3(0f, 0f, 125.2f));
            var tg = seal.gameObject.AddComponent<TutorialGate>();
            tg.door = gate;
            tg.range = 2.5f;
            StoryZone(logic, new Vector3(0f, 0f, 117.5f), new Vector3(6f, 4f, 2f), "a1_campfire");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 126f)));

            Corridor(level, 126f, 130f);
            Dress(props, Room(level, "R8_ThroneRoom", new Vector3(0f, 0f, 144f), 26f, 28f, 3f, 4f), 1, null, null, null, KK.D("barrel_large_decorated"));
            foreach (float x in new[] { -8f, 8f })
                foreach (float z in new[] { 135f, 141f, 147f, 153f })
                    Pillar(level, new Vector3(x, 0f, z));
            if (KK.Available)
            {
                ThroneDais(props, new Vector3(0f, 0f, 154.5f), 8f, 4f, 1);
                Throne(props, new Vector3(0f, 0.5f, 155.6f), 180f, 1);
                Carpet(props, new Vector3(0f, 0f, 141.5f), 3f, 19f, new Color(0.75f, 0.2f, 0.22f));
                foreach (float x in new[] { -11.5f, 11.5f })
                    foreach (float z in new[] { 140f, 150f })
                        KN.LampPost(props, new Vector3(x, 0f, z), new Color(1f, 0.78f, 0.5f), 3.2f);
                foreach (float x in new[] { -3.6f, 3.6f })
                    KN.Candles(props, new Vector3(x, 0.5f, 155.8f), 0.55f);
            }
            else
            {
                Prim(PrimitiveType.Cube, "Carpet", new Vector3(0f, 0.01f, 145f), new Vector3(3f, 0.02f, 22f), Mat("Carpet", new Color(0.35f, 0.08f, 0.1f)), props, false);
                Prim(PrimitiveType.Cube, "Dais", new Vector3(0f, 0.25f, 154.5f), new Vector3(8f, 0.5f, 4f), Trim, props);
                Prim(PrimitiveType.Cube, "ThroneSeat", new Vector3(0f, 0.95f, 155.5f), new Vector3(2f, 0.9f, 1.6f), Gold, props);
                Prim(PrimitiveType.Cube, "ThroneBack", new Vector3(0f, 2.2f, 156.3f), new Vector3(2f, 2.8f, 0.4f), Gold, props);
            }
            Brazier hearthBrazier = Brazier(props, new Vector3(0f, 0f, 141f), false, false, "a1_hearth", 14f);
            hearthBrazier.requiresFire = true;
            hearthBrazier.name = "DeadHearth";
            hearthBrazier.transform.localScale = new Vector3(2f, 1f, 2f);
            string[] court = { "minstrel", "noble_pair", "nurse", "child", "chancellor", "guard_tomas", "cook", "scullion", "minstrel" };
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f + 0.2f;
                float r = i % 2 == 0 ? 2.8f : 3.6f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, 141f + Mathf.Sin(a) * r);
                float yaw = Mathf.Atan2(-p.x, 141f - p.z) * Mathf.Rad2Deg;
                FrozenPerson(props, p, yaw, court[i], i == 3 ? 0.7f : 1f, null, i < 5, 22f);
            }
            Note(props, new Vector3(-11f, 0f, 155f), "n_queen_diary1");
            Brazier(props, new Vector3(-3.5f, 0f, 152f), true);
            Brazier(props, new Vector3(3.5f, 0f, 152f), true);
            Brazier(props, new Vector3(-11f, 0f, 133f), false, false, "a1_throne_b1");
            Brazier(props, new Vector3(11f, 0f, 133f), false, false, "a1_throne_b2");

            Transform echoRoot = Group("Echo_Throne", props);
            Material ghost = Ghost;
            GameObject ghostOrrin = FrozenPerson(echoRoot, new Vector3(0.8f, 0.5f, 154f), 200f, "echo_orrin", 1.35f, ghost, false, 0f);
            GameObject ghostCinder = FrozenPerson(echoRoot, new Vector3(-0.8f, 0.5f, 151.5f), 20f, "echo_cinder", 0.8f, ghost, false, -5f);
            foreach (Collider c in echoRoot.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var echo = Zone<EchoScene>(logic, "Echo_Throne", new Vector3(0f, 0f, 132.5f), new Vector3(10f, 4f, 3f));
            echo.dialogueId = "a1_throne_echo";
            echo.ghosts = new[] { ghostOrrin, ghostCinder };
            echo.persistentId = "echo_a1_throne";

            Door d8s = Door(level, "Door_R8_S", new Vector3(0f, 0f, 129.5f), 4f, true, null, true);
            Door throneDoor = Door(level, "Door_BehindThrone", new Vector3(0f, 0f, 158.5f), 3f, true, "a1_behind_throne");
            var thaw = Group("ThawedServant", logic).gameObject.AddComponent<DialoguePlayer>();
            thaw.dialogueId = "a1_throne_clear";
            thaw.delay = 1.5f;
            var arena8 = Arena(logic, "a1_throne", new Vector3(0f, 0f, 145f), new Vector3(22f, 4f, 18f), new[] { d8s },
                W(Shade(enemies, new Vector3(-6f, 0f, 148f)), Shade(enemies, new Vector3(6f, 0f, 148f)), Crawler(enemies, new Vector3(0f, 0f, 151f)), Shade(enemies, new Vector3(0f, 0f, 146f))),
                W(Husk(enemies, new Vector3(0f, 0f, 151f)), Shade(enemies, new Vector3(-5f, 0f, 150f))));
            arena8.openOnClear = new[] { throneDoor };
            arena8.onCleared = new MonoBehaviour[] { hearthBrazier, thaw };
            arena8.clearMessage = "The last of the cold falls still. The hearth catches.";
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 158f)));

            Corridor(level, 158f, 162f, 3f);
            Dress(props, Room(level, "R9_Stairs", new Vector3(0f, 0f, 168f), 10f, 12f, 0f, 3f), 1, KK.D("crates_stacked"), null, null, null);
            Transform stairs = Group("StairsDown", props, new Vector3(0f, 0f, 170.6f));
            if (KK.Available) StairsDown(stairs, level.Find("R9_Stairs"), Palette.Ember, false);
            else for (int i = 0; i < 5; i++) Prim(PrimitiveType.Cube, "Step", new Vector3(0f, -0.1f - i * 0.25f, i * 0.5f), new Vector3(3f, 0.2f, 0.5f), Trim, stairs, false);
            PointLight(stairs, new Vector3(0f, 1f, 1f), Palette.Ember, 6f, 2f);
            var exit = stairs.gameObject.AddComponent<LevelExit>();
            exit.nextScene = SceneNames.Act2;
            exit.prompt = "Descend to the Molten Forge";
            exit.range = 2.8f;
            stairs.gameObject.SetActive(false);
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 171f)));

            ShardGuide shard = Shard(new Vector3(0f, 2f, -2f), Palette.Ice, wps.ToArray());
            wake.shard = shard;
            wake.cutsceneTitle = "THE SHARD OF MEMORY";
            wake.cutsceneSubtitle = "a fragment of a lost soul";
            var gift = Zone<ShardGift>(logic, "ShardGift_Memory", new Vector3(0f, 0f, 167f), new Vector3(8f, 4f, 8f));
            gift.gift = ShardGift.Gift.ShadowRoll;
            gift.dialogueId = "a1_end";
            gift.shard = shard;
            gift.persistentId = "gift_memory";
            gift.revealOnDone = new[] { stairs.gameObject };

            PlayerController player = SpawnPlayer(spawn.position);
            IsoCamera(player.transform, new Color(0.03f, 0.04f, 0.07f));
            AmbientParticles(new Color(0.85f, 0.92f, 1f), 0.05f, 40f);
            Manager(1, "ACT I — THE CROWNHALL", spawn, Music.Crownhall);
            Save(scene, SceneNames.Act1);
        }

        private static void BuildAct2()
        {
            Scene scene = NewScene();
            UseAct(2);
            Lighting("Act2", Palette.ForgeKey, 0.7f, new Vector3(55f, 20f, 0f),
                Palette.ForgeAmbientSky, new Color(0.22f, 0.12f, 0.08f), Palette.ForgeAmbientGround,
                new Color(1.05f, 0.95f, 0.9f), 8f, 10f, 0.6f, 0.1f);

            Transform level = Group("Level");
            Transform props = Group("Props");
            Transform enemies = Group("Enemies");
            Transform logic = Group("Logic");
            var wps = new List<Transform>();

            Dress(props, Room(level, "Entrance", new Vector3(0f, 0f, 0f), 12f, 12f), 2, null, KK.D("barrel_large"), KK.D("crates_stacked"), null);
            Transform spawn = Group("PlayerSpawn", logic, new Vector3(0f, 0f, -3.5f));
            Transform shieldProp = Group("MeltedShield", props, new Vector3(3.5f, 0f, 1.5f));
            if (KK.Available)
            {
                Material meltedGold = KK.Atlas("MeltedGold", KK.DungeonTex, new Color(1f, 0.75f, 0.35f), 0.55f, 0.65f, Palette.Gold);
                if (KN.Available) KN.PlaceBox("Survival/rock-flat.glb", shieldProp, new Vector3(0f, -0.02f, 0f), 15f, new Vector3(2.2f, 0.16f, 1.8f), meltedGold);
                KKBuild.Prop(shieldProp, KK.D("rubble_half"), new Vector3(-0.7f, 0f, 0.4f), 40f, 0.6f, false);
                KKBuild.Prop(shieldProp, KK.D("sword_shield_gold"), new Vector3(0f, 0.08f, 0f), 30f, 1f, false, meltedGold);
                Combat.FireFx.CreateFlame(shieldProp, new Vector3(0f, 0.2f, 0f), 0.35f, false, "MeltedEmbers");
                PointLight(shieldProp, new Vector3(0f, 0.9f, 0f), Palette.Gold, 4.5f, 1.4f);
            }
            else
            {
                Prim(PrimitiveType.Cylinder, "Puddle", new Vector3(0f, 0.02f, 0f), new Vector3(2f, 0.02f, 1.6f), Gold, shieldProp, false);
                Prim(PrimitiveType.Cube, "Shield", new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.15f, 1.3f), Gold, shieldProp, false, new Vector3(10f, 30f, 0f));
            }
            Brazier(props, new Vector3(-4.5f, 0f, -4f), true);
            StoryTrigger arrive = StoryZone(logic, new Vector3(0f, 0f, -3.5f), new Vector3(6f, 4f, 6f), "a2_arrive", true);
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 6f)));

            Corridor(level, 6f, 10f);
            Dress(props, Room(level, "A_SlagGate", new Vector3(0f, 0f, 20f), 22f, 20f), 2, null, null, null, null);
            Transform pedestal = Group("StaffPedestal", props, new Vector3(-3f, 0f, 13f));
            GameObject ped = Prim(PrimitiveType.Cylinder, "Pedestal", new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.5f, 0.9f), Trim, pedestal);
            Transform staffDisplay = Group("StaffDisplay", pedestal, new Vector3(0f, 1.6f, 0f));
            if (KK.Available)
            {
                KN.Skin(ped, KN.KayKit(KK.D("pillar")), KKBuild.Env);
                GameObject st = KK.Place("Weapons/staff.gltf", staffDisplay, new Vector3(0f, -0.6f, 0f), 0f, Vector3.one * 1.3f, KK.Atlas("Mage", KK.MageTex, Color.white));
                if (st != null) st.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
                Combat.FireFx.CreateFlame(staffDisplay, new Vector3(-0.25f, 0.75f, 0f), 0.18f, false, "StaffEmber");
            }
            else
            {
                Prim(PrimitiveType.Cylinder, "Shaft", Vector3.zero, new Vector3(0.08f, 0.6f, 0.08f), Mat("Wood", Palette.Wood), staffDisplay, false, new Vector3(0f, 0f, 20f));
                Prim(PrimitiveType.Sphere, "Gem", new Vector3(-0.2f, 0.6f, 0f), Vector3.one * 0.22f, Mat("Fire", new Color(1f, 0.45f, 0.1f), 4f), staffDisplay, false);
            }
            var staffPickup = pedestal.gameObject.AddComponent<WeaponPickup>();
            staffPickup.weapon = WeaponType.Staff;
            staffPickup.display = staffDisplay.gameObject;
            staffPickup.dialogueId = "a2_staff";
            staffPickup.hint = "[3] Staff equipped — click for a fireball, RMB for Ember Nova. Light the caged braziers.";
            staffPickup.range = 2.4f;
            foreach (Vector3 v in new[] { new Vector3(-6f, 0f, 19f), new Vector3(6f, 0f, 19f), new Vector3(0f, 0f, 25f) })
                Vent(props, v, true, Random.Range(0f, 3f));
            Brazier fa = Brazier(props, new Vector3(-8.5f, 0f, 28f), false, true, "a2_fire_l");
            Brazier fb = Brazier(props, new Vector3(8.5f, 0f, 28f), false, true, "a2_fire_r");
            Door dAn = Door(level, "Door_A_N", new Vector3(0f, 0f, 30.5f), 4f, true, "a2_door_a");
            Door dAs = Door(level, "Door_A_S", new Vector3(0f, 0f, 9.5f), 4f, true, null, true);
            var lockA = Group("BrazierLock_A", logic).gameObject.AddComponent<BrazierLock>();
            lockA.braziers = new[] { fa, fb };
            lockA.targets = new MonoBehaviour[] { dAn };
            Arena(logic, "a2_slag", new Vector3(0f, 0f, 22f), new Vector3(20f, 4f, 14f), new[] { dAs },
                W(Imp(enemies, new Vector3(-4f, 0f, 26f)), Imp(enemies, new Vector3(-2f, 0f, 27f)), Imp(enemies, new Vector3(2f, 0f, 27f)), Imp(enemies, new Vector3(4f, 0f, 26f))),
                W(Imp(enemies, new Vector3(-6f, 0f, 24f)), Imp(enemies, new Vector3(-3f, 0f, 28f)), Imp(enemies, new Vector3(0f, 0f, 28f)), Imp(enemies, new Vector3(3f, 0f, 28f)), Imp(enemies, new Vector3(6f, 0f, 24f))));
            Crate(props, new Vector3(9f, 0f, 12f));
            Crate(props, new Vector3(-9f, 0f, 12f));
            wps.Add(Waypoint(logic, new Vector3(-3f, 0f, 13f)));
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 30f)));

            Corridor(level, 30f, 34f);
            Dress(props, Room(level, "Camp1", new Vector3(0f, 0f, 39f), 10f, 10f), 2, KK.D("box_stacked"), null, null, KK.D("barrel_small_stack"));
            Campfire(props, new Vector3(0f, 0f, 39f), "a2_c1");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 44f)));

            Corridor(level, 44f, 48f);
            Dress(props, Room(level, "B_BellowsHall", new Vector3(0f, 0f, 61f), 22f, 26f), 2, KK.D("crates_stacked"), null, null, KK.D("barrel_large"));
            var river = Group("LavaRiver", level, new Vector3(0f, 0f, 61f));
            GameObject lavaSurface = Prim(PrimitiveType.Cube, "Surface", new Vector3(0f, 0.01f, 0f), new Vector3(22f, 0.02f, 6f), LavaHot, river, false);
            var lava = river.gameObject.AddComponent<HazardZone>();
            lava.size = new Vector3(22f, 1f, 6f);
            lava.damagePerTick = 14f;
            lava.tickInterval = 0.35f;
            lava.surface = lavaSurface.GetComponent<Renderer>();
            lava.hotMaterial = LavaHot;
            lava.coolMaterial = LavaCool;
            for (int i = -2; i <= 2; i++) PointLight(river, new Vector3(i * 4.5f, 0.8f, 0f), Palette.Lava, 6f, 2f);
            Transform bellowsRoot = Group("Bellows", props, new Vector3(-8.5f, 0f, 55f));
            Prim(PrimitiveType.Cube, "Frame", new Vector3(0f, 0.6f, 0f), new Vector3(1.8f, 1.2f, 1.2f), Prop, bellowsRoot);
            GameObject bag = Prim(PrimitiveType.Sphere, "Bag", new Vector3(0f, 1.4f, 0f), new Vector3(1.4f, 0.8f, 1f), Mat("Leather", new Color(0.4f, 0.25f, 0.15f)), bellowsRoot, false);
            Prim(PrimitiveType.Cylinder, "Nozzle", new Vector3(0.9f, 0.8f, 0.6f), new Vector3(0.3f, 0.6f, 0.3f), Iron, bellowsRoot, false, new Vector3(0f, 0f, 60f));
            var bellows = bellowsRoot.gameObject.AddComponent<Bellows>();
            bellows.lava = new[] { lava };
            bellows.bag = bag.transform;
            bellows.range = 2.6f;
            Door dBs = Door(level, "Door_B_S", new Vector3(0f, 0f, 47.5f), 4f, true, null, true);
            Door dBn = Door(level, "Door_B_N", new Vector3(0f, 0f, 74.5f), 4f, true, null, true);
            Arena(logic, "a2_bellows", new Vector3(0f, 0f, 68.5f), new Vector3(20f, 4f, 9f), new[] { dBs, dBn },
                W(Wraith(enemies, new Vector3(-5f, 0f, 70f)), Wraith(enemies, new Vector3(5f, 0f, 70f))),
                W(Wraith(enemies, new Vector3(0f, 0f, 72f)), Shade(enemies, new Vector3(-4f, 0f, 70f)), Shade(enemies, new Vector3(4f, 0f, 70f))));
            Brazier(props, new Vector3(9.5f, 0f, 50f), true);
            Brazier(props, new Vector3(-9.5f, 0f, 72.5f), true);
            StoryZone(logic, new Vector3(0f, 0f, 50f), new Vector3(10f, 4f, 2f), "a2_bellows");
            wps.Add(Waypoint(logic, new Vector3(-8.5f, 0f, 55f)));
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 74f)));

            Corridor(level, 74f, 78f);
            Dress(props, Room(level, "Camp2_Shrine", new Vector3(0f, 0f, 84f), 14f, 12f), 2, KK.D("keg"), KK.D("barrel_small_stack"), null, null);
            Campfire(props, new Vector3(-3f, 0f, 84f), "a2_c2");
            Transform shrineRoot = Group("Shrine", props, new Vector3(4f, 0f, 86f));
            GameObject plinth = Prim(PrimitiveType.Cube, "Plinth", new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 1.2f, 1.6f), Trim, shrineRoot);
            if (KN.Available) KN.Skin(plinth, "Graveyard/altar-stone.glb", KN.Mat("Graveyard", new Color(0.85f, 0.7f, 0.6f)));
            Prim(PrimitiveType.Cube, "Crystal", new Vector3(0f, 1.8f, 0f), new Vector3(0.5f, 0.9f, 0.5f), Mat("ShrineGem", Palette.Gold, 3f), shrineRoot, false, new Vector3(0f, 45f, 0f));
            var shrine = shrineRoot.gameObject.AddComponent<Shrine>();
            shrine.shrineLight = PointLight(shrineRoot, new Vector3(0f, 2.5f, 0f), Palette.Gold, 7f, 2f);
            shrine.range = 2.4f;
            Note(props, new Vector3(-5.5f, 0f, 88.5f), "n_queen_diary2");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 90f)));

            Corridor(level, 90f, 94f);
            Dress(props, Room(level, "C_HammerLine", new Vector3(0f, 0f, 108f), 12f, 28f), 2, null, null, null, null);
            float[] hz = { 100f, 108f, 116f };
            for (int i = 0; i < hz.Length; i++) Hammer(props, new Vector3(0f, 0f, hz[i]), i * 0.9f);
            if (KK.Available)
                foreach (Vector3 b in new[] { new Vector3(-4f, 0f, 104f), new Vector3(4.5f, 0f, 112f), new Vector3(-3.5f, 0f, 117f) })
                    KKBuild.Prop(props, KK.H(Random.value < 0.5f ? "ribcage" : "bone_A"), b, Random.Range(0f, 360f), 1f, false);
            Brute(enemies, new Vector3(3f, 0f, 104f));
            Brute(enemies, new Vector3(-3f, 0f, 113f));
            Note(props, new Vector3(-5f, 0f, 96f), "n_forgemaster");
            Crate(props, new Vector3(5f, 0f, 96f));
            Crate(props, new Vector3(5f, 0f, 119f), 5);
            Crate(props, new Vector3(-5f, 0f, 119f), 5);
            Brazier(props, new Vector3(5f, 0f, 110f), true);
            Brazier(props, new Vector3(-5f, 0f, 102f), true);
            StoryZone(logic, new Vector3(0f, 0f, 96f), new Vector3(10f, 4f, 2f), "a2_hammers");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 122f)));

            Corridor(level, 122f, 126f);
            Dress(props, Room(level, "Camp3", new Vector3(0f, 0f, 131f), 10f, 10f), 2, KK.D("keg"), null, null, KK.D("box_stacked"));
            Campfire(props, new Vector3(0f, 0f, 131f), "a2_c3");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 136f)));

            Corridor(level, 136f, 140f);
            Dress(props, Room(level, "D_RoyalSmelter", new Vector3(0f, 0f, 151f), 22f, 22f), 2, KK.D("crates_stacked"), null, KK.D("barrel_large"), KK.D("sword_shield_broken"));
            foreach (Vector3 v in new[] { new Vector3(-7f, 0f, 147f), new Vector3(7f, 0f, 155f) })
            {
                Transform vat = Group("Vat", props, v);
                if (KK.Available)
                {
                    KN.PlaceBox(KN.KayKit(KK.D("floor_foundation_allsides")), vat, Vector3.zero, 0f, new Vector3(3.2f, 1.15f, 3.2f), KN.Iron);
                    Prim(PrimitiveType.Cube, "VatCollider", new Vector3(0f, 0.6f, 0f), new Vector3(3.2f, 1.2f, 3.2f), Iron, vat).GetComponent<Renderer>().enabled = false;
                    Prim(PrimitiveType.Cube, "Molten", new Vector3(0f, 1.18f, 0f), new Vector3(2.4f, 0.04f, 2.4f), LavaHot, vat, false);
                    Combat.FireFx.CreateFlame(vat, new Vector3(0f, 1.25f, 0f), 0.75f, false, "VatFlame");
                }
                else
                {
                    Prim(PrimitiveType.Cylinder, "Rim", new Vector3(0f, 0.6f, 0f), new Vector3(3f, 0.6f, 3f), Iron, vat);
                    Prim(PrimitiveType.Cylinder, "Molten", new Vector3(0f, 1.21f, 0f), new Vector3(2.6f, 0.02f, 2.6f), LavaHot, vat, false);
                }
                PointLight(vat, new Vector3(0f, 2f, 0f), Palette.Lava, 7f, 2.5f);
            }
            Transform cage = Group("CageRibs", props, new Vector3(0f, 0f, 158f));
            if (KN.Available && KK.Available)
            {
                Material forgedGold = Mat("ForgedGold", new Color(0.85f, 0.62f, 0.22f), 0.2f, 0.65f);
                for (int i = 0; i < 5; i++)
                {
                    float x = -4f + i * 2f;
                    GameObject rib = KN.Place("Graveyard/iron-fence-bar.glb", cage, new Vector3(x, 0f, 0f), 0f, 3.1f, true, i % 2 == 0 ? forgedGold : KN.Iron, true);
                    if (rib != null) rib.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 2) * 6f);
                }
                KKBuild.Prop(cage, KK.D("rubble_half"), new Vector3(-4.6f, 0f, 0.5f), 20f, 0.8f, false);
                KKBuild.Prop(cage, KK.D("rubble_half"), new Vector3(4.6f, 0f, -0.4f), 190f, 0.8f, false);
            }
            else
            {
                for (int i = 0; i < 5; i++) Prim(PrimitiveType.Cube, "Rib", new Vector3(-4f + i * 2f, 1.5f, 0f), new Vector3(0.3f, 3f, 0.3f), Gold, cage, true, new Vector3(0f, 0f, (i - 2) * 8f));
            }
            Note(props, new Vector3(9.5f, 0f, 143f), "n_smith_order");
            Transform echoD = Group("Echo_Smelter", props);
            GameObject gOrrin = FrozenPerson(echoD, new Vector3(-1.2f, 0.5f, 152f), 90f, "echo_orrin", 1.35f, Ghost, false, 0f);
            GameObject gSmith = FrozenPerson(echoD, new Vector3(1.2f, 0.5f, 152f), -90f, "echo_smith", 1.1f, Ghost, false, 10f);
            foreach (Collider c in echoD.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var echo = Zone<EchoScene>(logic, "Echo_Smelter", new Vector3(0f, 0f, 141.5f), new Vector3(10f, 4f, 2f));
            echo.dialogueId = "a2_smelter_echo";
            echo.ghosts = new[] { gOrrin, gSmith };
            echo.persistentId = "echo_a2_smelter";
            Door dDs = Door(level, "Door_D_S", new Vector3(0f, 0f, 139.5f), 4f, true, null, true);
            Door dDn = Door(level, "Door_D_N", new Vector3(0f, 0f, 162.5f), 4f, true, null, true);
            Arena(logic, "a2_smelter", new Vector3(0f, 0f, 152f), new Vector3(20f, 4f, 16f), new[] { dDs, dDn },
                W(Sentinel(enemies, new Vector3(0f, 0f, 157f)), Shade(enemies, new Vector3(-4f, 0f, 155f)), Shade(enemies, new Vector3(4f, 0f, 155f))),
                W(Sentinel(enemies, new Vector3(-3f, 0f, 158f)), Imp(enemies, new Vector3(3f, 0f, 157f)), Imp(enemies, new Vector3(5f, 0f, 156f)), Imp(enemies, new Vector3(1f, 0f, 158f)), Wraith(enemies, new Vector3(0f, 0f, 159f))));
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 162f)));

            Corridor(level, 162f, 166f);
            Dress(props, Room(level, "Camp4", new Vector3(0f, 0f, 171f), 10f, 10f), 2, KK.D("barrel_small"), null, null, KK.D("crates_stacked"));
            Campfire(props, new Vector3(0f, 0f, 171f), "a2_c4");
            StoryZone(logic, new Vector3(0f, 0f, 175f), new Vector3(6f, 4f, 2f), "a2_forgemaster");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 176f)));

            Corridor(level, 176f, 180f);
            Dress(props, Room(level, "E_AnvilChamber", new Vector3(0f, 0f, 193.5f), 26f, 27f), 2, null, null, null, null);
            GameObject anvil = Prim(PrimitiveType.Cube, "Anvil", new Vector3(-4.2f, 0.6f, 203.2f), new Vector3(3f, 1.2f, 1.5f), Iron, props);
            if (KN.Available)
            {
                KN.Skin(anvil, "Survival/workbench-anvil.glb", KN.Mat("Survival", new Color(0.6f, 0.55f, 0.55f)));
                foreach (float x in new[] { -12.2f, 12.2f })
                    foreach (float z in new[] { 188f, 199f })
                        KN.LampPost(props, new Vector3(x, 0f, z), new Color(1f, 0.55f, 0.25f), 3.2f);
                foreach (float x in new[] { -6.2f, -2.2f })
                    KN.Candles(props, new Vector3(x, 0f, 204.2f), 0.6f);
            }
            foreach (float x in new[] { -9f, 9f })
                foreach (float z in new[] { 186f, 200f })
                    Pillar(level, new Vector3(x, 0f, z));
            Brazier(props, new Vector3(-11f, 0f, 182f), true);
            Brazier(props, new Vector3(11f, 0f, 182f), true);
            Brazier(props, new Vector3(-11f, 0f, 205f), true);
            Brazier(props, new Vector3(11f, 0f, 205f), true);
            ForgemasterBoss fm = Forgemaster(enemies, new Vector3(0f, 0f, 198f));
            var minions = new List<EnemyBase>();
            for (int i = 0; i < 6; i++) minions.Add(Imp(enemies, new Vector3(-6f + i * 2.4f, 0f, 204f)));
            fm.minions = minions.ToArray();
            foreach (float x in new[] { -13.3f, 13.3f })
            {
                Transform bel = Group("WallBellows", level, new Vector3(x, 2.2f, 193.5f));
                bel.localRotation = Quaternion.Euler(0f, x < 0f ? 90f : -90f, 0f);
                Prim(PrimitiveType.Sphere, "Bag", Vector3.zero, new Vector3(1.6f, 1.2f, 0.8f), Mat("Leather", new Color(0.4f, 0.25f, 0.15f)), bel);
                GameObject target = Prim(PrimitiveType.Cylinder, "Target", new Vector3(0f, 0f, 0.45f), new Vector3(0.7f, 0.05f, 0.7f), Mat("BellowsTarget", Palette.Gold, 1.5f), bel, true, new Vector3(90f, 0f, 0f));
                var s = bel.gameObject.AddComponent<ArrowSwitch>();
                s.reusable = true;
                s.targets = new MonoBehaviour[] { fm };
                s.meleeHint = "The bellows hang high on the wall. Shoot them with the bow.";
                s.indicator = target.GetComponent<Renderer>();
            }
            Door dEs = Door(level, "Door_E_S", new Vector3(0f, 0f, 179.5f), 4f, true, null, true);
            Transform lift = Group("Lift", props, new Vector3(0f, 0f, 203.4f));
            if (KK.Available) StairsDown(lift, level.Find("E_AnvilChamber"), Palette.Storm, true);
            else Prim(PrimitiveType.Cylinder, "Platform", new Vector3(0f, 0.05f, 0f), new Vector3(3f, 0.05f, 3f), Gold, lift, false);
            PointLight(lift, new Vector3(0f, 1.6f, 0.8f), Palette.Gold, 7f, 2.4f);
            var liftExit = lift.gameObject.AddComponent<LevelExit>();
            liftExit.nextScene = SceneNames.Act3;
            liftExit.prompt = "Descend to the Hollow Throne";
            liftExit.range = 2.8f;
            lift.gameObject.SetActive(false);

            ShardGuide shard = Shard(new Vector3(3.5f, 1.2f, 1.5f), Palette.Ember, wps.ToArray());
            arrive.shard = shard;
            arrive.cutsceneTitle = "THE SHARD OF WILL";
            arrive.cutsceneSubtitle = "the part of her that never stopped running";
            var gift = Zone<ShardGift>(logic, "ShardGift_Will", new Vector3(0f, 0f, 194f), new Vector3(24f, 4f, 24f));
            gift.gift = ShardGift.Gift.FlameDash;
            gift.dialogueId = "a2_end";
            gift.shard = shard;
            gift.persistentId = "gift_will";
            gift.waitForTrigger = true;
            gift.once = true;
            gift.revealOnDone = new[] { lift.gameObject };

            var bossArena = Zone<BossArena>(logic, "BossArena_Forgemaster", new Vector3(0f, 0f, 192f), new Vector3(22f, 4f, 20f));
            bossArena.boss = fm;
            bossArena.sealDoors = new[] { dEs };
            bossArena.openOnDefeat = new Door[0];
            bossArena.onDefeated = new MonoBehaviour[] { gift };
            bossArena.musicAfter = Music.Forge;
            bossArena.bannerText = "THE FORGEMASTER";
            bossArena.bossTitle = "THE FORGEMASTER";
            bossArena.bossSubtitle = "keeper of the caged flame";

            PlayerController player = SpawnPlayer(spawn.position);
            IsoCamera(player.transform, new Color(0.06f, 0.03f, 0.02f));
            AmbientParticles(new Color(1f, 0.5f, 0.15f), -0.03f, 30f);
            Manager(2, "ACT II — THE MOLTEN FORGE", spawn, Music.Forge);
            Save(scene, SceneNames.Act2);
        }

        private static LavaVent Vent(Transform parent, Vector3 pos, bool auto, float offset)
        {
            Transform root = Group("LavaVent", parent, pos);
            GameObject grate;
            if (KK.Available)
            {
                grate = Prim(PrimitiveType.Cube, "MagmaCore", new Vector3(0f, 0.03f, 0f), new Vector3(1.5f, 0.02f, 1.5f), Mat("VentIdle", new Color(0.25f, 0.08f, 0.03f), 0.5f), root, false);
                KN.PlaceBox(KN.KayKit(KK.D("floor_tile_grate")), root, new Vector3(0f, 0.02f, 0f), 0f, new Vector3(1.9f, 0.14f, 1.9f), KN.Iron);
            }
            else
            {
                grate = Prim(PrimitiveType.Cylinder, "Grate", new Vector3(0f, 0.03f, 0f), new Vector3(1.6f, 0.03f, 1.6f), Mat("VentIdle", new Color(0.25f, 0.08f, 0.03f), 0.5f), root, false);
                Prim(PrimitiveType.Cylinder, "Ring", new Vector3(0f, 0.06f, 0f), new Vector3(1.9f, 0.02f, 1.9f), Iron, root, false);
            }
            var v = root.gameObject.AddComponent<LavaVent>();
            v.glow = grate.GetComponent<Renderer>();
            v.ventLight = PointLight(root, new Vector3(0f, 1f, 0f), Palette.Lava, 5f, 0f);
            v.autoCycle = auto;
            v.offset = offset;
            return v;
        }

        private static void Hammer(Transform parent, Vector3 pos, float offset)
        {
            Transform root = Group("SwingingHammer", parent, pos);
            Prim(PrimitiveType.Cube, "Beam", new Vector3(0f, 7f, 0f), new Vector3(13f, 0.5f, 0.6f), Iron, root, false);
            Transform pivot = Group("Pivot", root, new Vector3(0f, 7f, 0f));
            Prim(PrimitiveType.Cube, "Arm", new Vector3(0f, -3f, 0f), new Vector3(0.25f, 6f, 0.25f), Iron, pivot, false);
            Transform head = Group("Head", pivot, new Vector3(0f, -6f, 0f));
            Prim(PrimitiveType.Cube, "HeadBlock", Vector3.zero, new Vector3(1.4f, 1.2f, 1.8f), Mat("HammerHead", new Color(0.35f, 0.3f, 0.28f), 0f, 0.5f), head, false);
            Prim(PrimitiveType.Cube, "HotFace", new Vector3(0f, -0.62f, 0f), new Vector3(1.3f, 0.06f, 1.7f), LavaHot, head, false);
            var h = root.gameObject.AddComponent<SwingingHammer>();
            h.pivot = pivot;
            h.head = head;
            h.offset = offset;
            h.swingAngle = 60f;
        }

        private static ForgemasterBoss Forgemaster(Transform parent, Vector3 pos)
        {
            var e = new GameObject("The Forgemaster");
            e.transform.SetParent(parent, false);
            e.transform.position = pos;
            e.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var cc = e.AddComponent<CharacterController>();
            cc.height = 4f; cc.radius = 1.2f; cc.center = new Vector3(0f, 2f, 0f);
            Transform v;
            if (KK.Available)
            {
                v = KKBuild.EnemyModel(e, "Barbarian.glb", KK.Char * 2.1f,
                    KK.Atlas("Forgemaster", KK.BarbarianTex, new Color(1f, 0.62f, 0.48f), 0.3f, 0.3f, Palette.Lava),
                    "Forgemaster", KKBuild.ForgemasterMap, new[] { "2H_Axe" }, out _);
                PointLight(v, new Vector3(0f, 2.5f, 1.5f), Palette.Lava, 6f, 2f);
                return FinishForgemaster(e, v);
            }
            v = Group("Visual", e.transform);
            Material armor = Mat("ForgeArmor", new Color(0.45f, 0.18f, 0.08f), 0.6f, 0.5f);
            Material hot = Mat("ForgeHot", Palette.Lava, 3f);
            Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, 2f, 0f), new Vector3(2f, 2f, 1.6f), armor, v, false);
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 3.9f, 0.2f), new Vector3(1f, 0.9f, 1f), armor, v, false);
            Prim(PrimitiveType.Cube, "Visor", new Vector3(0f, 3.95f, 0.68f), new Vector3(0.7f, 0.12f, 0.08f), hot, v, false);
            Prim(PrimitiveType.Cube, "ChestGlow", new Vector3(0f, 2.4f, 0.8f), new Vector3(0.9f, 0.9f, 0.1f), hot, v, false);
            Prim(PrimitiveType.Capsule, "ArmL", new Vector3(-1.3f, 2.4f, 0.2f), new Vector3(0.7f, 1.1f, 0.7f), armor, v, false, new Vector3(20f, 0f, 15f));
            Prim(PrimitiveType.Capsule, "ArmR", new Vector3(1.3f, 2.4f, 0.2f), new Vector3(0.7f, 1.1f, 0.7f), armor, v, false, new Vector3(20f, 0f, -15f));
            Transform hammer = Group("Hammer", v, new Vector3(1.6f, 2f, 1f));
            Prim(PrimitiveType.Cylinder, "Haft", new Vector3(0f, 0f, 0f), new Vector3(0.18f, 1.4f, 0.18f), Mat("Wood", Palette.Wood), hammer, false, new Vector3(60f, 0f, 0f));
            Prim(PrimitiveType.Cube, "Head", new Vector3(0f, 1.1f, 0.7f), new Vector3(1.2f, 0.8f, 0.8f), Iron, hammer, false, new Vector3(60f, 0f, 0f));
            PointLight(v, new Vector3(0f, 2.5f, 1.5f), Palette.Lava, 6f, 2f);
            return FinishForgemaster(e, v);
        }

        private static ForgemasterBoss FinishForgemaster(GameObject e, Transform v)
        {
            var h = e.AddComponent<Health>();
            h.maxHealth = 650f;
            var boss = e.AddComponent<ForgemasterBoss>();
            boss.bossName = "The Forgemaster";
            boss.defeatedFlag = "boss_forgemaster";
            boss.maxHealth = 650f;
            boss.moveSpeed = 2.4f;
            boss.visual = v;
            boss.emberReward = 150;
            e.AddComponent<DamageFlash>();
            return boss;
        }

        private static void BuildAct3()
        {
            Scene scene = NewScene();
            UseAct(3);
            Lighting("Act3", new Color(0.7f, 0.6f, 1f), 0.45f, new Vector3(60f, -60f, 0f),
                Palette.VoidAmbientSky, new Color(0.14f, 0.1f, 0.2f), Palette.VoidAmbientGround,
                new Color(0.95f, 0.92f, 1.05f), 0f, 14f, 0.7f, 0.15f);

            Transform level = Group("Level");
            Transform props = Group("Props");
            Transform enemies = Group("Enemies");
            Transform logic = Group("Logic");
            var wps = new List<Transform>();

            Dress(props, Room(level, "Approach", new Vector3(0f, 0f, 15f), 8f, 38f), 3, KK.H("skull_candle"), KK.H("candle_triple"), KK.H("lantern_standing"), KK.H("lantern_standing"));
            Transform spawn = Group("PlayerSpawn", logic, new Vector3(0f, 0f, -1f));
            Material statue = Mat("Statue", new Color(0.42f, 0.38f, 0.48f));
            FrozenPerson(props, new Vector3(-2.6f, 0f, 8f), 90f, "statue_elira", 1.15f, statue, false, 0f);
            FrozenPerson(props, new Vector3(2.6f, 0f, 8f), -90f, "statue_orrin", 1.35f, statue, false, 0f);
            FrozenPerson(props, new Vector3(-2.6f, 0f, 16f), 90f, "statue_cinder", 0.8f, statue, false, 0f);
            FrozenPerson(props, new Vector3(2.6f, 0f, 16f), -90f, "statue_family", 1.2f, statue, false, 10f);
            for (int i = 0; i < 4; i++)
            {
                Brazier(props, new Vector3(i % 2 == 0 ? -3f : 3f, 0f, 4f + i * 7f), true);
            }
            Note(props, new Vector3(-2.8f, 0f, 26f), "n_orrin");
            StoryTrigger hope = StoryZone(logic, new Vector3(0f, 0f, 3f), new Vector3(8f, 4f, 3f), "a3_corridor", true);
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 34f)));

            Corridor(level, 34f, 38f);
            Dress(props, Room(level, "LastCampfire", new Vector3(0f, 0f, 43f), 12f, 10f), 3, KK.H("coffin"), KK.H("gravestone"), null, KK.H("candle_triple"));
            Campfire(props, new Vector3(0f, 0f, 43f), "a3_c1");
            StoryZone(logic, new Vector3(0f, 0f, 40f), new Vector3(8f, 4f, 2f), "a3_campfire");
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 48f)));

            Corridor(level, 48f, 52f);
            Dress(props, Room(level, "HollowThrone", new Vector3(0f, 0f, 68f), 30f, 32f), 3, null, null, null, null);
            // Make the two north wall sections flanking the EmberCore light vibrant and colourful (gold, royal violet, banners & crystal glow).
            if (KK.Available)
            {
                Transform ht = level.Find("HollowThrone");
                if (ht != null)
                {
                    Material coreWallLeft = KK.Atlas("CoreWall_Left", KK.DungeonTex, new Color(0.68f, 0.86f, 1f), 0.35f, 0.45f, new Color(0.45f, 0.75f, 1f));
                    Material coreWallRight = KK.Atlas("CoreWall_Right", KK.DungeonTex, new Color(1f, 0.76f, 0.48f), 0.35f, 0.45f, new Color(1f, 0.58f, 0.25f));
                    Transform wA = ht.Find("North_A");
                    Transform wB = ht.Find("North_B");
                    if (wA != null) KK.Reskin(wA.gameObject, coreWallLeft);
                    if (wB != null) KK.Reskin(wB.gameObject, coreWallRight);
                }
                // Vivid royal banners (frost blue, crimson forge, golden crown) and coloured accent lights flanking the Core.
                KKBuild.Prop(props, KK.D("banner_patternA_blue"), new Vector3(-4.2f, 0f, 83.9f), 180f, 1.15f, false, KK.Atlas("BannerVibrant", KK.DungeonTex, Color.white, 0.25f));
                KKBuild.Prop(props, KK.D("banner_patternC_yellow"), new Vector3(-8.5f, 0f, 83.9f), 180f, 1.1f, false, KK.Atlas("BannerVibrant", KK.DungeonTex, Color.white, 0.25f));
                KKBuild.Prop(props, KK.D("banner_patternB_red"), new Vector3(4.2f, 0f, 83.9f), 180f, 1.15f, false, KK.Atlas("BannerVibrant", KK.DungeonTex, Color.white, 0.25f));
                KKBuild.Prop(props, KK.D("banner_patternC_yellow"), new Vector3(8.5f, 0f, 83.9f), 180f, 1.1f, false, KK.Atlas("BannerVibrant", KK.DungeonTex, Color.white, 0.25f));
                PointLight(props, new Vector3(-4.2f, 2.6f, 82.8f), new Color(0.45f, 0.82f, 1f), 9f, 2.2f);
                PointLight(props, new Vector3(4.2f, 2.6f, 82.8f), new Color(1f, 0.58f, 0.22f), 9f, 2.2f);
            }
            Transform core = Group("EmberCore", props, new Vector3(0f, 0f, 81f));
            Material coreMat = Mat("CoreDim", new Color(1f, 0.78f, 0.48f), 2.4f, 0.85f);
            GameObject coreSphere = MeshObj("Core", CrystalMesh(), new Vector3(0f, 3.1f, 0f), new Vector3(3.4f, 2.8f, 3.4f), coreMat, core);
            Material coreAura = TransparentMat("CoreAura", new Color(1f, 0.72f, 0.35f, 0.24f), 2.2f);
            GameObject aura = Prim(PrimitiveType.Sphere, "Aura", Vector3.zero, Vector3.one * 0.78f, coreAura, coreSphere.transform, false);
            aura.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Combat.FireFx.CreateFlame(core, new Vector3(0f, 1.6f, 0f), 0.9f, false, "CoreFlames");
            if (KK.Available && KN.Available)
            {
                Material cageGold = Mat("CoreCageGold", new Color(0.92f, 0.72f, 0.24f), 0.25f, 0.75f);
                KN.PlaceBox(KN.KayKit(KK.D("floor_foundation_allsides")), core, Vector3.zero, 0f, new Vector3(4.6f, 0.55f, 4.6f), KKBuild.Env);
                KN.Place("Graveyard/altar-stone.glb", core, new Vector3(0f, 0.55f, 0f), 0f, 2.4f, false, KN.Mat("Graveyard", new Color(0.55f, 0.45f, 0.72f)), true);
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 2.15f, 0.55f, Mathf.Sin(a) * 2.15f);
                    if (i % 2 == 0)
                        KN.Place(KN.KayKit(KK.D("pillar_decorated")), core, p, -a * Mathf.Rad2Deg, 4.4f, true, cageGold, true);
                    else
                        KN.Place("Graveyard/iron-fence-bar.glb", core, p, -a * Mathf.Rad2Deg + 90f, 4.1f, true, KN.Iron, false);
                }
            }
            else
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2f;
                    Prim(PrimitiveType.Cube, "CageRib", new Vector3(Mathf.Cos(a) * 1.8f, 3f, Mathf.Sin(a) * 1.8f), new Vector3(0.2f, 4.5f, 0.2f), Gold, core, false, new Vector3(0f, -a * Mathf.Rad2Deg, 8f));
                }
            }
            Light coreLight = PointLight(core, new Vector3(0f, 3.2f, -1.5f), Palette.CoreWarm, 18f, 3.2f);
            if (KK.Available)
            {
                ThroneDais(props, new Vector3(0f, 0f, 77.6f), 7f, 3.2f, 3);
                Throne(props, new Vector3(0f, 0.5f, 78f), 180f, 3);
                Carpet(props, new Vector3(0f, 0f, 64f), 3f, 22f, new Color(0.35f, 0.22f, 0.5f));
                foreach (float x in new[] { -13.5f, 13.5f })
                    foreach (float z in new[] { 61.5f, 74.5f })
                        KN.LampPost(props, new Vector3(x, 0f, z), new Color(0.7f, 0.5f, 1f), 3.4f);
                foreach (float x in new[] { -3.2f, 3.2f })
                    KN.Candles(props, new Vector3(x, 0.5f, 78.4f), 0.55f);
            }
            else Prim(PrimitiveType.Cube, "Throne", new Vector3(0f, 1.2f, 77f), new Vector3(3f, 2.4f, 1.5f), Mat("DarkThrone", new Color(0.12f, 0.08f, 0.16f), 0f, 0.6f), props);
            var arenaLights = new List<Light>();
            foreach (Vector3 bp in new[] { new Vector3(-13f, 0f, 55f), new Vector3(13f, 0f, 55f), new Vector3(-13f, 0f, 81f), new Vector3(13f, 0f, 81f), new Vector3(-13f, 0f, 68f), new Vector3(13f, 0f, 68f) })
                arenaLights.Add(Brazier(props, bp, true).flameLight);
            var vents = new List<LavaVent>();
            for (int x = -2; x <= 2; x++)
                for (int z = 0; z < 3; z++)
                    if (!(x == 0 && z == 1)) vents.Add(Vent(props, new Vector3(x * 5f, 0f, 60f + z * 7f), false, 0f));

            if (KK.Available)
            {
                foreach (Vector3 g in new[] { new Vector3(-12f, 0f, 62f), new Vector3(12f, 0f, 62f), new Vector3(-12f, 0f, 75f), new Vector3(12f, 0f, 75f) })
                    KKBuild.Prop(props, KK.H("tree_dead_medium"), g, Random.Range(0f, 360f));
                foreach (Vector3 g in new[] { new Vector3(-5f, 0f, 83f), new Vector3(5f, 0f, 83f) })
                    KKBuild.Prop(props, KK.H("candle_triple"), g, 0f, 1.2f, false);
            }
            HollowKingBoss king = HollowKing(enemies, new Vector3(0f, 0f, 73f));
            king.vents = vents.ToArray();
            king.arenaLights = arenaLights.ToArray();
            king.arenaCenter = Group("ArenaCenter", logic, new Vector3(0f, 0f, 67f));
            king.minions = new EnemyBase[] { Husk(enemies, new Vector3(-4f, 0f, 76f)), Husk(enemies, new Vector3(4f, 0f, 76f)), Husk(enemies, new Vector3(0f, 0f, 78f)) };

            var ending = Group("Ending", logic).gameObject.AddComponent<EndingController>();
            ending.core = coreLight;
            ending.coreLight = coreSphere.transform;
            ending.kaelStandPoint = Group("KaelStandPoint", logic, new Vector3(0f, 0f, 75f));
            ending.kaelStandPoint.rotation = Quaternion.LookRotation(Vector3.forward);

            Door seal = Door(level, "Door_Boss", new Vector3(0f, 0f, 51.5f), 4f, true, null, true);
            var arena = Zone<BossArena>(logic, "BossArena_HollowKing", new Vector3(0f, 0f, 66f), new Vector3(26f, 4f, 24f));
            arena.boss = king;
            arena.sealDoors = new[] { seal };
            arena.openOnDefeat = new Door[0];
            arena.onDefeated = new MonoBehaviour[] { ending };
            arena.introDialogueId = "a3_king";
            arena.musicAfter = Music.Ending;
            arena.bannerText = "ORRIN, THE HOLLOW KING";
            arena.bossTitle = "ORRIN, THE HOLLOW KING";
            arena.bossSubtitle = "lord of the frozen crown";
            king.introAnimation = "Nova";
            wps.Add(Waypoint(logic, new Vector3(0f, 0f, 75f)));

            ShardGuide hopeShard = Shard(new Vector3(0f, 2f, 2f), Palette.CoreWarm, wps.ToArray());
            hope.shard = hopeShard;
            hope.cutsceneTitle = "THE SHARD OF HOPE";
            hope.cutsceneSubtitle = "the last of her light";
            PlayerController player = SpawnPlayer(spawn.position);
            IsoCamera(player.transform, new Color(0.04f, 0.02f, 0.06f));
            AmbientParticles(Palette.Storm, -0.02f, 25f);
            Manager(3, "ACT III — THE HOLLOW THRONE", spawn, Music.Throne);
            Save(scene, SceneNames.Act3);
        }

        private static HollowKingBoss HollowKing(Transform parent, Vector3 pos)
        {
            var e = new GameObject("The Hollow King");
            e.transform.SetParent(parent, false);
            e.transform.position = pos;
            e.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var cc = e.AddComponent<CharacterController>();
            cc.height = 4.6f; cc.radius = 1.1f; cc.center = new Vector3(0f, 2.3f, 0f);
            if (KK.Available) return KingWithModel(e);
            Transform v = Group("Visual", e.transform);
            Material armor = Mat("KingArmor", new Color(0.16f, 0.12f, 0.22f), 0.2f, 0.6f);
            Material cape = Mat("KingCape", new Color(0.3f, 0.06f, 0.12f));
            Material storm = Mat("Storm", Palette.Storm, 3f);
            Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, 2.2f, 0f), new Vector3(1.7f, 2.2f, 1.3f), armor, v, false);
            Prim(PrimitiveType.Cube, "Cape", new Vector3(0f, 2.1f, -0.7f), new Vector3(2f, 3.6f, 0.2f), cape, v, false, new Vector3(-6f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 4.4f, 0.1f), new Vector3(0.9f, 1f, 0.9f), armor, v, false);
            Prim(PrimitiveType.Cube, "Eyes", new Vector3(0f, 4.45f, 0.52f), new Vector3(0.6f, 0.08f, 0.06f), storm, v, false);
            Transform crown = RoyalCrown(v, new Vector3(0f, 4.92f, 0.1f), 1.05f);
            Prim(PrimitiveType.Cube, "HollowChest", new Vector3(0f, 2.8f, 0.62f), new Vector3(0.9f, 1f, 0.1f), Mat("Hollow", new Color(0.02f, 0.01f, 0.03f)), v, false);
            GameObject coreGo = Prim(PrimitiveType.Sphere, "ChestCore", new Vector3(0f, 2.8f, 0.7f), Vector3.one * 0.6f, Mat("KingCore", Palette.CoreWarm, 5f), v, false);
            Transform sword = Group("Greatsword", v, new Vector3(1.4f, 2.2f, 0.8f));
            Prim(PrimitiveType.Cube, "Blade", new Vector3(0f, 0f, 1.2f), new Vector3(0.18f, 0.12f, 2.8f), Mat("KingBlade", new Color(0.55f, 0.5f, 0.7f), 0.8f, 0.7f), sword, false);
            PointLight(v, new Vector3(0f, 4f, 1f), Palette.Storm, 7f, 2f);
            var h = e.AddComponent<Health>();
            h.maxHealth = 1000f;
            var boss = e.AddComponent<HollowKingBoss>();
            boss.bossName = "Orrin, the Hollow King";
            boss.defeatedFlag = "boss_hollow_king";
            boss.maxHealth = 1000f;
            boss.moveSpeed = 2.6f;
            boss.visual = v;
            boss.chestCore = coreGo.transform;
            boss.crown = crown;
            boss.emberReward = 0;
            e.AddComponent<DamageFlash>();
            return boss;
        }

        private static HollowKingBoss KingWithModel(GameObject e)
        {
            Material mat = KK.Atlas("King", KK.KnightTex, new Color(0.5f, 0.44f, 0.7f), 0.2f, 0.45f, Palette.Storm);
            Transform v = KKBuild.EnemyModel(e, "Knight.glb", KK.Char * 2.4f, mat, "King", KKBuild.KingMap, new[] { "2H_Sword" }, out GameObject model);
            Transform helmet = KK.FindDeep(model.transform, "Knight_Helmet");
            if (helmet != null) helmet.gameObject.SetActive(false);
            Transform head = KK.FindDeep(model.transform, "head") ?? v;
            Transform crown = RoyalCrown(head, new Vector3(0f, 0.74f, 0f), 0.88f);
            Transform chest = KK.FindDeep(model.transform, "chest") ?? v;
            GameObject coreGo = Prim(PrimitiveType.Sphere, "ChestCore", new Vector3(0f, 0.02f, 0.36f), Vector3.one * 0.4f, Mat("KingCore", Palette.CoreWarm, 5f), chest, false);
            PointLight(v, new Vector3(0f, 4f, 1f), Palette.Storm, 7f, 2f);
            var h = e.AddComponent<Health>();
            h.maxHealth = 1000f;
            var boss = e.AddComponent<HollowKingBoss>();
            boss.bossName = "Orrin, the Hollow King";
            boss.defeatedFlag = "boss_hollow_king";
            boss.maxHealth = 1000f;
            boss.moveSpeed = 2.6f;
            boss.visual = v;
            boss.chestCore = coreGo.transform;
            boss.crown = crown;
            boss.emberReward = 0;
            e.AddComponent<DamageFlash>();
            return boss;
        }

        /// <summary>Wall torches, act banners, and corner clutter (null = keep a corner clear for gameplay objects).</summary>
        private static RoomInfo Dress(Transform props, RoomInfo r, int act, params string[] corners)
        {
            if (!KK.Available) return r;
            float hx = r.Width * 0.5f - 0.05f;
            int n = Mathf.Max(1, Mathf.RoundToInt(r.Depth / 9f));
            for (int i = 0; i < n; i++)
            {
                float z = r.SouthZ + r.Depth * (i + 0.5f) / n;
                KKBuild.WallTorch(props, new Vector3(r.Center.x - hx, 1.5f, z), 90f);
                KKBuild.WallTorch(props, new Vector3(r.Center.x + hx, 1.5f, z), -90f);
            }
            if (r.Width >= 10f)
            {
                string banner = act == 2 ? "banner_patternB_red" : act == 3 ? "banner_triple_white" : "banner_patternA_blue";
                foreach (float sx in new[] { -1f, 1f })
                    KKBuild.Prop(props, KK.D(banner), new Vector3(r.Center.x + sx * Mathf.Min(r.Width * 0.3f, 6f), 0f, r.NorthZ + 0.05f), 180f, 1f, false);
            }
            Vector3[] spots =
            {
                new Vector3(r.WestX + 1.3f, 0f, r.SouthZ + 1.3f), new Vector3(r.EastX - 1.3f, 0f, r.SouthZ + 1.3f),
                new Vector3(r.WestX + 1.3f, 0f, r.NorthZ - 1.3f), new Vector3(r.EastX - 1.3f, 0f, r.NorthZ - 1.3f),
            };
            for (int i = 0; i < spots.Length && i < corners.Length; i++)
                if (!string.IsNullOrEmpty(corners[i])) KKBuild.Prop(props, corners[i], spots[i], Random.Range(0f, 360f), 1f, !corners[i].Contains("candle"));
            return r;
        }

        /// <summary>
        /// A throne built from asset pieces: a KayKit chair scaled up as the seat, a cushion
        /// (Furniture Bits pillow), a royal banner behind it and a sword-and-shield crest above.
        /// Act 1 is gilded; Act 3 is the black-violet Hollow Throne.
        /// </summary>
        private static void Throne(Transform parent, Vector3 pos, float yaw, int act)
        {
            Transform root = Group("Throne", parent, pos);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            bool hollow = act == 3;
            Material seat = hollow
                ? Mat("ThroneHollow", new Color(0.22f, 0.16f, 0.32f), 0.18f, 0.6f)
                : Mat("ThroneGold", new Color(0.92f, 0.72f, 0.24f), 0.35f, 0.7f);
            Material velvet = hollow
                ? Mat("ThroneVelvetHollow", new Color(0.32f, 0.12f, 0.45f), 0.15f, 0.25f)
                : Mat("ThroneVelvetRed", new Color(0.62f, 0.1f, 0.14f), 0.1f, 0.25f);
            Material stoneMat = hollow ? KK.Atlas("Dungeon_A3", KK.DungeonTex, new Color(0.66f, 0.58f, 0.85f)) : KKBuild.Env;

            // Plush high-backed royal armchair framed by carved gothic pillars and arch canopy.
            KN.Place(KN.KayKit(KK.F("armchair")), root, new Vector3(0f, 0f, 0.12f), 0f, 2.35f, true, seat);
            KN.Place(KN.KayKit(KK.F("pillow_A")), root, new Vector3(0f, 0.95f, 0.18f), 0f, 0.85f, false, velvet);
            KN.PlaceBox(KN.KayKit(KK.D("wall_arched")), root, new Vector3(0f, 0f, -0.82f), 0f, new Vector3(2.9f, 3.8f, 0.65f), stoneMat);
            foreach (float sx in new[] { -1.25f, 1.25f })
                KN.Place(KN.KayKit(KK.D("pillar_decorated")), root, new Vector3(sx, 0f, -0.55f), 0f, 3.6f, true, seat);
            KN.Place(KN.KayKit(KK.D(hollow ? "banner_triple_white" : "banner_patternA_red")), root, new Vector3(0f, 0f, -1.18f), 0f, 3.9f, true, stoneMat);
            KN.Place(KN.KayKit(KK.D("sword_shield_gold")), root, new Vector3(0f, 3.1f, -0.46f), 0f, 1.15f, false, seat);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.4f, -0.2f);
            col.size = new Vector3(2.8f, 2.8f, 1.9f);
        }

        /// <summary>The raised dais: KayKit floor foundation as the platform with wide stairs in front.</summary>
        private static void ThroneDais(Transform parent, Vector3 center, float width, float depth, int act)
        {
            Transform root = Group("Dais", parent, center);
            Material m = act == 3 ? KK.Atlas("Dungeon_A3", KK.DungeonTex, new Color(0.66f, 0.58f, 0.85f)) : KKBuild.Env;
            KN.PlaceBox(KN.KayKit(KK.D("floor_foundation_allsides")), root, new Vector3(0f, 0f, 0.45f), 0f, new Vector3(width, 0.5f, depth - 0.9f), m);
            KN.PlaceBox(KN.KayKit(KK.D("stairs_wide")), root, new Vector3(0f, 0f, -depth * 0.5f + 0.45f), 180f, new Vector3(width, 0.5f, 0.9f), m);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.25f, 0f);
            col.size = new Vector3(width, 0.5f, depth);
        }

        /// <summary>A long royal runner made from Furniture Bits rugs laid end to end.</summary>
        private static void Carpet(Transform parent, Vector3 center, float width, float length, Color tint)
        {
            Transform root = Group("Carpet", parent, center);
            Material m = KK.Atlas("Carpet_" + ColorUtility.ToHtmlStringRGB(tint), KK.FurnitureTex, tint);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 3.5f));
            float seg = length / n;
            for (int i = 0; i < n; i++)
                KN.PlaceBox(KN.KayKit(KK.F("rug_rectangle_stripes_A")), root, new Vector3(0f, 0.01f, -length * 0.5f + seg * (i + 0.5f)), 90f, new Vector3(seg, 0.03f, width), m);
        }

        /// <summary>
        /// Clean KayKit descending stone staircase to the next floor: hides the floor tiles over the
        /// stairwell when revealed, framed by KayKit pillars, open stairwell steps, side walls, and torches.
        /// </summary>
        private static void StairsDown(Transform stairs, Transform room, Color? glowColor = null, bool ironRails = false)
        {
            var covered = new List<GameObject>();
            if (room != null)
            {
                Transform backing = room.Find("Floor_Backing");
                if (backing != null) covered.Add(backing.gameObject);
                Transform tiles = room.Find("FloorTiles");
                if (tiles != null)
                    foreach (Transform t in tiles)
                    {
                        Vector3 wp = t.position;
                        if (Mathf.Abs(wp.x - stairs.position.x) < 2.2f && wp.z > stairs.position.z - 0.8f && wp.z < stairs.position.z + 3.4f) covered.Add(t.gameObject);
                    }
            }
            stairs.gameObject.AddComponent<ToggleOnEnable>().hide = covered.ToArray();

            Material m = KKBuild.Env;
            Color lightTint = glowColor ?? Palette.Ember;

            // Open KayKit entrance pillars (no blocking wall in front!) + descending KayKit walled staircase.
            foreach (float sx in new[] { -1.95f, 1.95f })
                KKBuild.Pillar(stairs, new Vector3(sx, 0f, -0.15f), 3.1f, 0.85f);

            KN.PlaceBox(KN.KayKit(KK.D("stairs_walled")), stairs, new Vector3(0f, -2.25f, 1.55f), 180f, new Vector3(3.4f, 2.25f, 3.2f), m);

            // Low KayKit stone side barriers framing the stairwell opening.
            foreach (float sx in new[] { -1.85f, 1.85f })
                KN.PlaceBox(KN.KayKit(KK.D("barrier_half")), stairs, new Vector3(sx, 0f, 1.55f), 90f, new Vector3(3.1f, 0.85f, 0.35f), ironRails ? KN.Iron : m);

            Prim(PrimitiveType.Cube, "Dark", new Vector3(0f, -2.4f, 1.6f), new Vector3(3.6f, 0.1f, 3.4f), Dark, stairs, false);
            Combat.FireFx.CreateFlame(stairs, new Vector3(0f, -1.6f, 2.2f), 0.7f, false, "StairGlow");
            PointLight(stairs, new Vector3(0f, -0.4f, 1.8f), lightTint, 8f, 3.2f);
            KKBuild.WallTorch(stairs, new Vector3(-1.65f, 0.35f, 1.9f), 90f);
            KKBuild.WallTorch(stairs, new Vector3(1.65f, 0.35f, 1.9f), -90f);
        }

        /// <summary>A purely decorative object: the KayKit model when available, else the greybox primitive.</summary>
        private static void Deco(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, string kk, float yaw, float kkScale = 1f)
        {
            if (KK.Available) KKBuild.Prop(parent, kk, new Vector3(pos.x, 0f, pos.z), yaw, kkScale);
            else if (scale != Vector3.zero) Prim(type, name, pos, scale, mat, parent);
        }

        private static void BuildMainMenu()
        {
            Scene scene = NewScene();
            UseAct(1);
            Lighting("Menu", Palette.Moonlight, 0.4f, new Vector3(40f, -60f, 0f),
                Palette.FrostAmbientSky, new Color(0.14f, 0.16f, 0.24f), Palette.FrostAmbientGround,
                Color.white, 0f, 12f, 0.6f, 0.3f);
            Transform props = Group("Backdrop");
            Prim(PrimitiveType.Cylinder, "Ground", new Vector3(0f, -0.05f, 0f), new Vector3(40f, 0.05f, 40f), Floor, props);
            Campfire(props, Vector3.zero, "menu");
            string[] ids = { "a", "b", "c", "d", "e", "f" };
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.3f;
                var p = new Vector3(Mathf.Cos(a) * 3f, 0f, Mathf.Sin(a) * 3f);
                FrozenPerson(props, p, Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg, ids[i], i == 4 ? 0.7f : 1f, null, false, 22f);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Pillar(props, new Vector3(Mathf.Cos(a) * 11f, 0f, Mathf.Sin(a) * 11f), Random.Range(1.5f, 4.5f));
            }
            if (KK.Available)
            {
                KKBuild.Tiles(props, Vector3.zero, 24f, 24f);
                foreach (Vector3 t in new[] { new Vector3(7f, 0f, -6f), new Vector3(-8f, 0f, 5f), new Vector3(4f, 0f, 9f) })
                    KKBuild.Prop(props, KK.H("tree_dead_large"), t, Random.Range(0f, 360f));
                KKBuild.Prop(props, KK.D("banner_patternA_blue"), new Vector3(-2f, 0f, 6f), 180f);
                KKBuild.Prop(props, KK.D("barrel_large"), new Vector3(4.5f, 0f, -2.5f), 20f);
                KKBuild.Prop(props, KK.D("candle_triple"), new Vector3(-3.5f, 0f, -3f), 0f, 1f, false);
            }
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
            cam.fieldOfView = 40f;
            camGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraDataSafe();
            AmbientParticles(new Color(0.85f, 0.92f, 1f), 0.05f, 60f, false, new Vector3(0f, 8f, 0f));
            var menu = new GameObject("MainMenu").AddComponent<MainMenuController>();
            menu.orbitCenter = props;
            menu.menuCamera = cam;
            Save(scene, SceneNames.MainMenu);
        }

        private static void BuildCredits()
        {
            Scene scene = NewScene();
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Ink;
            camGo.AddComponent<AudioListener>();
            new GameObject("Credits").AddComponent<CreditsController>();
            Save(scene, SceneNames.Credits);
        }

        private static void BuildSandbox()
        {
            Scene scene = NewScene();
            UseAct(2);
            Lighting("Sandbox", Palette.ForgeKey, 1f, new Vector3(50f, 30f, 0f),
                new Color(0.4f, 0.4f, 0.5f), new Color(0.25f, 0.22f, 0.2f), new Color(0.1f, 0.08f, 0.07f),
                Color.white, 5f, 8f, 0.4f, 0f);
            Transform level = Group("Level");
            Transform enemies = Group("Enemies");
            Room(level, "Arena", new Vector3(0f, 0f, 0f), 40f, 40f, 0f, 0f);
            Transform spawn = Group("PlayerSpawn", null, new Vector3(0f, 0f, -14f));
            Campfire(level, new Vector3(-4f, 0f, -14f), "sandbox");
            Shade(enemies, new Vector3(-12f, 0f, 0f));
            Crawler(enemies, new Vector3(-6f, 0f, 6f));
            Husk(enemies, new Vector3(0f, 0f, 10f));
            Imp(enemies, new Vector3(6f, 0f, 6f));
            Imp(enemies, new Vector3(7f, 0f, 5f));
            Wraith(enemies, new Vector3(12f, 0f, 0f));
            Brute(enemies, new Vector3(12f, 0f, 12f));
            Sentinel(enemies, new Vector3(-12f, 0f, 12f));
            Brazier(level, new Vector3(4f, 0f, -14f), false, true);
            Vent(level, new Vector3(0f, 0f, -6f), true, 0f);
            Hammer(level, new Vector3(-14f, 0f, -8f), 0f);
            Crate(level, new Vector3(8f, 0f, -14f));
            PlayerController player = SpawnPlayer(spawn.position);
            IsoCamera(player.transform, new Color(0.08f, 0.07f, 0.08f));
            Manager(99, "SANDBOX — every enemy, every weapon", spawn, Music.Forge);
            Save(scene, SceneNames.Sandbox);
        }
    }

    internal static class CameraHelpers
    {
        public static void GetUniversalAdditionalCameraDataSafe(this Camera cam)
        {
            var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
            data.renderPostProcessing = true;
        }
    }
}
