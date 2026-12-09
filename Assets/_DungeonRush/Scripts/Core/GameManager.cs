using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonRush.Audio;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.Core
{
    /// <summary>
    /// One per act scene. Places Kael (at the saved campfire when continuing), plays the act's music,
    /// counts play time, and handles checkpoints and death: "Falling is not failure." The player
    /// respawns at the last campfire, keeps embers and unlocks, and the zone's enemies come back.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>After Kael respawns (arenas and bosses reset themselves).</summary>
        public static event Action PlayerRespawned;
        /// <summary>After resting or respawning (enemies, crates come back).</summary>
        public static event Action WorldReset;

        public int act = 1;
        public string actTitle = "Act I — The Crownhall";
        public Transform defaultSpawn;
        public Music music = Music.Crownhall;
        public float respawnDelay = 2.5f;

        public bool IsPlayerDownMessageVisible { get; private set; }

        private Vector3 respawnPosition;
        private bool respawning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PlayerRespawned = null;
            WorldReset = null;
        }

        private void Awake()
        {
            Instance = this;
            GameSettings.EnsureLoaded();
            GameSession.EnsureForAct(act);
            TimeControl.SetPaused(false);
            TimeControl.ClearEffects();
            PlayerInputReader.Blocked = false;
            GameUI.Ensure();
        }

        private void Start()
        {
            string scene = SceneManager.GetActiveScene().name;
            SaveData d = GameSession.Data;
            Vector3 spawn = defaultSpawn != null ? defaultSpawn.position : Vector3.zero;
            Quaternion rot = defaultSpawn != null ? defaultSpawn.rotation : Quaternion.identity;

            if (d.scene == scene && !string.IsNullOrEmpty(d.campfireId))
            {
                Campfire c = Campfire.Find(d.campfireId);
                if (c != null)
                {
                    spawn = c.SpawnPosition;
                    rot = Quaternion.LookRotation(Vector3.forward);
                }
            }
            else
            {
                d.campfireId = "";
            }
            d.scene = scene;
            respawnPosition = spawn;

            PlayerController p = PlayerController.Instance;
            if (p != null) p.Teleport(spawn, rot);
            if (scene == "Act1_Crownhall" || scene == "Act2_Forge" || scene == "Act3_Throne")
                EnsureStartWall(scene, defaultSpawn != null ? defaultSpawn : transform, rot);
            if (scene == "Act2_Forge") EnsureAct2EndWall();

            AudioManager.PlayMusic(music);
            HudMessages.Banner(actTitle, 3.5f);
            GameSession.Save();
        }

        private static void EnsureStartWall(string scene, Transform spawn, Quaternion spawnRotation)
        {
            string wallName = scene + "StartWall";
            if (GameObject.Find(wallName) != null) return;

            Vector3 wallForward = spawn != null ? spawn.forward : spawnRotation * Vector3.forward;
            wallForward.y = 0f;
            if (wallForward.sqrMagnitude < 0.001f) wallForward = Vector3.forward;
            wallForward.Normalize();
            Vector3 spawnPosition = spawn != null ? spawn.position : Vector3.zero;
            Quaternion wallRotation = Quaternion.LookRotation(wallForward, Vector3.up);

            MeshRenderer sample = FindNearestWall(spawnPosition);
            GameObject wall = new GameObject(wallName);
            wall.name = wallName;
            wall.transform.position = spawnPosition - wallForward * 3.5f + Vector3.up * 1.55f;
            wall.transform.rotation = wallRotation;
            const float wallWidth = 14f;
            const float wallHeight = 3.1f;
            const float wallDepth = 0.7f;

            Color wallColor = scene == "Act1_Crownhall"
                ? new Color(0.13f, 0.17f, 0.24f)
                : scene == "Act2_Forge"
                    ? new Color(0.20f, 0.075f, 0.035f)
                    : new Color(0.17f, 0.13f, 0.23f);
            if (sample != null && sample.GetComponent<MeshFilter>() != null && sample.GetComponent<MeshFilter>().sharedMesh != null)
                BuildTexturedWall(wall.transform, sample, wallWidth, wallHeight);
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.transform.SetParent(wall.transform, false);
                fallback.transform.localScale = new Vector3(wallWidth, wallHeight, wallDepth);
                fallback.GetComponent<Renderer>().sharedMaterial = GameAssets.Mat(wallName, wallColor, 0f);
            }

            wall.AddComponent<FadeableWall>();
        }

        private static void EnsureAct2EndWall()
        {
            const string wallName = "Act2EndWall";
            if (GameObject.Find(wallName) != null) return;

            // The forge route ends near z=205. Keep this backdrop beyond the exit platform so
            // it closes the black void without blocking the lift or the path through the room.
            Vector3 center = new Vector3(0f, 1.55f, 212f);
            MeshRenderer sample = FindNearestWall(center);
            GameObject wall = new GameObject(wallName);
            wall.transform.position = center;
            wall.transform.rotation = Quaternion.identity;
            const float width = 28f;
            const float height = 3.1f;

            if (sample != null && sample.GetComponent<MeshFilter>() != null && sample.GetComponent<MeshFilter>().sharedMesh != null)
                BuildTexturedWall(wall.transform, sample, width, height);
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.transform.SetParent(wall.transform, false);
                fallback.transform.localScale = new Vector3(width, height, 0.7f);
                fallback.GetComponent<Renderer>().sharedMaterial = GameAssets.Mat(wallName, new Color(0.20f, 0.075f, 0.035f), 0f);
            }

            wall.AddComponent<FadeableWall>();
        }

        private static MeshRenderer FindNearestWall(Vector3 position)
        {
            MeshRenderer nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (MeshRenderer candidate in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (candidate == null || candidate.GetComponent<MeshFilter>() == null ||
                    candidate.GetComponent<MeshFilter>().sharedMesh == null) continue;
                string lower = candidate.gameObject.name.ToLowerInvariant();
                if (!lower.Contains("wall") || lower.Contains("broken") || lower.Contains("cracked") || lower.Contains("shelf") || lower.Contains("shelves")) continue;
                float distance = (candidate.bounds.ClosestPoint(position) - position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            return nearest;
        }

        private static void BuildTexturedWall(Transform root, MeshRenderer sample, float width, float height)
        {
            Mesh mesh = sample.GetComponent<MeshFilter>().sharedMesh;
            Vector3 meshSize = mesh.bounds.size;
            Vector3 sourceScale = sample.transform.lossyScale;
            int widthAxis = meshSize.x * sourceScale.x >= meshSize.z * sourceScale.z ? 0 : 2;
            int depthAxis = widthAxis == 0 ? 2 : 0;
            float sourceSegmentWidth = meshSize[widthAxis] * sourceScale[widthAxis];
            if (sourceSegmentWidth <= 0.01f) sourceSegmentWidth = 2f;
            int count = Mathf.CeilToInt(width / sourceSegmentWidth);
            float segmentWidth = width / count;

            float meshWidth = Mathf.Max(0.01f, meshSize[widthAxis]);
            float meshHeight = Mathf.Max(0.01f, meshSize.y);
            float scaleY = height / meshHeight;
            float localY = -height * 0.5f - mesh.bounds.min.y * scaleY;

            for (int i = 0; i < count; i++)
            {
                GameObject segment = new GameObject("BrickSegment");
                segment.transform.SetParent(root, false);
                segment.transform.localPosition = new Vector3(-width * 0.5f + segmentWidth * (i + 0.5f), localY, 0f);
                segment.transform.localRotation = widthAxis == 0 ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
                Vector3 scale = sourceScale;
                scale[widthAxis] = segmentWidth / meshWidth;
                scale.y = scaleY;
                scale[depthAxis] = sourceScale[depthAxis];
                segment.transform.localScale = scale;

                segment.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = segment.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = sample.sharedMaterials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            BoxCollider collider = root.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(width, height, 0.7f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameSession.Data != null && !TimeControl.Paused) GameSession.Data.playTime += Time.unscaledDeltaTime;
        }

        public void SetCheckpoint(Campfire campfire)
        {
            respawnPosition = campfire.SpawnPosition;
            SaveData d = GameSession.Data;
            d.campfireId = campfire.id;
            d.scene = SceneManager.GetActiveScene().name;
            GameSession.Save();
        }

        public void OnPlayerDied()
        {
            if (respawning) return;
            if (GameSession.Data != null) GameSession.Data.deaths++;
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            respawning = true;
            IsPlayerDownMessageVisible = true;
            float elapsed = 0f;
            while (elapsed < respawnDelay)
            {
                if (!TimeControl.Paused) elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            TimeControl.ClearEffects();
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                if (player.TryGetComponent(out PlayerStats stats)) stats.SetBoon(Boon.None);
                player.RespawnAt(respawnPosition);
                if (player.TryGetComponent(out PlayerFlask flask)) flask.Refill();
            }

            ResetWorld();
            PlayerRespawned?.Invoke();

            IsPlayerDownMessageVisible = false;
            respawning = false;
            HudMessages.Toast("The ember still burns. Try again.");
        }

        /// <summary>Enemies (except arena/boss-managed ones) and crates come back.</summary>
        public static void ResetWorld()
        {
            foreach (EnemyBase enemy in EnemyBase.All.ToArray())
                if (enemy != null && !enemy.managedExternally) enemy.ResetToSpawn();
            foreach (BreakableCrate crate in BreakableCrate.All.ToArray())
                if (crate != null) crate.Restore();
            WorldReset?.Invoke();
        }
    }
}
