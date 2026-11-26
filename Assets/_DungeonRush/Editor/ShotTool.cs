using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// Verification screenshots for the builders (batch mode, needs graphics):
    ///   -executeMethod DungeonRush.EditorTools.ShotTool.EnvShots  -shotDir &lt;folder&gt;
    ///   -executeMethod DungeonRush.EditorTools.ShotTool.PlayShots -shotDir &lt;folder&gt;   (no -quit: exits itself)
    /// </summary>
    [InitializeOnLoad]
    public static class ShotTool
    {
        private const string PlayKey = "DR_SHOT_PLAY";
        private const string DirKey = "DR_SHOT_DIR";

        static ShotTool()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        private static string Dir
        {
            get
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shotDir") return args[i + 1];
                string s = SessionState.GetString(DirKey, "");
                return string.IsNullOrEmpty(s) ? Path.Combine(Application.dataPath, "../Screenshots") : s;
            }
        }

        // ---------------------------------------------------------------- edit-mode environment shots

        public static void EnvShots()
        {
            Directory.CreateDirectory(Dir);
            Shoot("Act1_Crownhall", new (string, Vector3, float)[]
            {
                ("a1_throne", new Vector3(0f, 0f, 150f), 8.5f),
                ("a1_stairs", new Vector3(0f, 0f, 170.5f), 5f),
                ("a1_campfire", new Vector3(0f, 0f, 121f), 4.5f),
                ("a1_chapel", new Vector3(0f, 0f, 107f), 6f),
                ("a1_bowrack", new Vector3(-6f, 0f, 76f), 3.5f),
                ("a1_kitchen", new Vector3(4f, 0f, 43f), 5f),
                ("a1_throne_close", new Vector3(0f, 0.8f, 154.5f), 3.2f),
            });
            Shoot("Act2_Forge", new (string, Vector3, float)[]
            {
                ("a2_boss", new Vector3(0f, 0f, 196f), 11f),
                ("a2_entrance", new Vector3(1f, 0f, 0f), 5.5f),
                ("a2_staff", new Vector3(-3f, 0f, 14f), 4f),
                ("a2_shrine", new Vector3(1f, 0f, 85f), 5f),
            });
            Shoot("Act3_Throne", new (string, Vector3, float)[]
            {
                ("a3_throne", new Vector3(0f, 0f, 74f), 9f),
                ("a3_arena", new Vector3(0f, 0f, 67f), 13f),
                ("a3_throne_close", new Vector3(0f, 0.8f, 77f), 3.2f),
            });
            Debug.Log("SHOTS: env done -> " + Dir);
        }

        private static void Shoot(string scene, (string name, Vector3 focus, float size)[] shots)
        {
            EditorSceneManager.OpenScene($"{BuildKit.SceneDir}/{scene}.unity");
            // Reveal objects hidden until a story beat (stairs, lift) so they can be checked.
            foreach (string n in new[] { "StairsDown", "Lift" })
                foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
                    if (t.name == n && t.gameObject.scene.IsValid())
                    {
                        t.gameObject.SetActive(true);
                        var tg = t.GetComponent<ToggleOnEnable>();
                        if (tg != null && tg.hide != null) foreach (GameObject g in tg.hide) if (g != null) g.SetActive(false);
                    }
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name.StartsWith("Echo_") && t.gameObject.scene.IsValid() && t.GetComponent<Collider>() == null) t.gameObject.SetActive(false);
            Camera cam = Camera.main;
            if (cam == null) { Debug.LogError("SHOTS: no camera in " + scene); return; }
            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
                ps.Simulate(2f, true, true);
            foreach (var s in shots) Render(cam, s.focus, s.size, s.name);
        }

        private static void Render(Camera cam, Vector3 focus, float size, string name)
        {
            Quaternion rot = Quaternion.Euler(30f, 45f, 0f);
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * 30f, rot);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            Capture(cam, name);
        }

        private static void Capture(Camera cam, string name)
        {
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
        }

        // ---------------------------------------------------------------- play-mode shots

        public static void PlayShots()
        {
            SessionState.SetBool(PlayKey, true);
            SessionState.SetString(DirKey, Dir);
            Directory.CreateDirectory(Dir);
            EditorSceneManager.OpenScene($"{BuildKit.SceneDir}/Sandbox.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PlayKey, false)) return;
            SessionState.SetBool(PlayKey, false);
            new GameObject("[ShotRunner]").AddComponent<ShotRunner>().dir = Dir;
        }

        /// <summary>Drives a play session: HUD, coins, fireball, upgrade menu, a boss intro cutscene.</summary>
        public class ShotRunner : MonoBehaviour
        {
            public string dir;

            private IEnumerator Start()
            {
                DontDestroyOnLoad(gameObject);
                yield return new WaitForSecondsRealtime(1.5f);
                Shot("p_hud");

                PlayerController p = PlayerController.Instance;
                if (p != null)
                {
                    EmberPickup.SpawnBurst(p.transform.position + p.transform.forward * 2.5f + Vector3.up, 30, 0f);
                    yield return new WaitForSecondsRealtime(0.35f);
                    Shot("p_coins_air");
                    yield return new WaitForSecondsRealtime(0.9f);
                    Shot("p_coins_ground");

                    Vector3 dir3 = new Vector3(-1f, 0f, 1f).normalized;
                    Projectile.Spawn(Projectile.Style.Fireball, p.transform.position + Vector3.up * 1.1f + dir3, dir3, p.gameObject, 10f, 9f);
                    FireFx.MuzzleFlare(p.transform.position + Vector3.up * 1.1f + dir3, dir3);
                    yield return new WaitForSecondsRealtime(0.45f);
                    Shot("p_fireball");
                    FireFx.Explosion(p.transform.position + new Vector3(3f, 0.2f, 3f), 1f, new Color(1f, 0.5f, 0.12f));
                    yield return new WaitForSecondsRealtime(0.15f);
                    Shot("p_explosion");
                }

                yield return new WaitForSecondsRealtime(2.5f);
                Shot("p_hud_after");
                GameUI.OpenUpgradeMenu();
                yield return new WaitForSecondsRealtime(0.8f);
                Shot("p_upgrades");
                if (GameUI.Instance != null) GameUI.Instance.CloseTop();

                // Boss intro cutscene in Act II.
                UnityEngine.SceneManagement.SceneManager.LoadScene("Act2_Forge");
                yield return new WaitForSecondsRealtime(1.2f);
                Shot("p_act2_meet_will_a");
                yield return new WaitForSecondsRealtime(1.6f);
                Shot("p_act2_meet_will_b");
                yield return new WaitForSecondsRealtime(1.5f);
                Shot("p_act2_meet_will_c");
                // Boss intro on its own: reload with the shard meeting already seen.
                GameSession.SetFlag("story_a2_arrive");
                UnityEngine.SceneManagement.SceneManager.LoadScene("Act2_Forge");
                yield return new WaitForSecondsRealtime(4.5f);
                var arena = FindAnyObjectByType<BossArena>();
                p = PlayerController.Instance;
                if (arena != null && p != null)
                {
                    var cc = p.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    p.transform.position = new Vector3(0f, 0.1f, 186f);
                    if (cc != null) cc.enabled = true;
                    var m = typeof(BossArena).GetMethod("OnPlayerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    m?.Invoke(arena, new object[] { p });
                    yield return new WaitForSecondsRealtime(1.0f);
                    Shot("p_boss_a");
                    yield return new WaitForSecondsRealtime(2.0f);
                    Shot("p_boss_b");
                    yield return new WaitForSecondsRealtime(1.2f);
                    Shot("p_boss_c");
                }
                Debug.Log("SHOTS: play done -> " + dir);
                EditorApplication.Exit(0);
            }

            private void Shot(string name)
            {
                // Overlay canvases don't render into a camera texture: show them through the camera.
                Camera cam = Camera.main;
                if (cam == null) return;
                var changed = new List<Canvas>();
                foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                    if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        c.renderMode = RenderMode.ScreenSpaceCamera;
                        c.worldCamera = cam;
                        c.planeDistance = 1f;
                        changed.Add(c);
                    }
                Canvas.ForceUpdateCanvases();
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                foreach (Canvas c in changed) { var sc = c.GetComponent<UnityEngine.UI.CanvasScaler>(); if (sc != null) sc.enabled = true; }
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                Destroy(tex);
                rt.Release();
                foreach (Canvas c in changed) c.renderMode = RenderMode.ScreenSpaceOverlay;
            }
        }
    }
}
