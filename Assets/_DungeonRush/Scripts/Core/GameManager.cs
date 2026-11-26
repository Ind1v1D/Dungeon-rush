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

            AudioManager.PlayMusic(music);
            HudMessages.Banner(actTitle, 3.5f);
            GameSession.Save();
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
            yield return new WaitForSecondsRealtime(respawnDelay);

            TimeControl.ClearEffects();
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                if (player.TryGetComponent(out PlayerStats stats)) stats.SetBoon(Boon.None);   // shrine boons end on death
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
            // Copy first: ResetToSpawn re-activates objects, which must not modify the list mid-loop.
            foreach (EnemyBase enemy in EnemyBase.All.ToArray())
                if (enemy != null && !enemy.managedExternally) enemy.ResetToSpawn();
            foreach (BreakableCrate crate in BreakableCrate.All.ToArray())
                if (crate != null) crate.Restore();
            WorldReset?.Invoke();
        }
    }
}
