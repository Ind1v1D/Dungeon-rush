using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Core;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// A fight room: walking in locks the doors and sends enemies in waves. Clearing every wave
    /// opens the doors for good (saved). Dying resets the fight; already-cleared arenas stay cleared.
    /// Enemies are placed in the scene (inactive) by the level builder, wave by wave.
    /// </summary>
    public class ArenaEncounter : ZoneTrigger
    {
        [Serializable]
        public class Wave
        {
            public List<EnemyBase> enemies = new List<EnemyBase>();
        }

        public List<Wave> waves = new List<Wave>();
        public Door[] lockDoors;
        public Door[] openOnClear;
        public MonoBehaviour[] onCleared;
        public string clearMessage = "The room falls silent.";
        public float delayBetweenWaves = 1.2f;

        public bool Cleared { get; private set; }
        public bool Running { get; private set; }
        public int CurrentWave { get; private set; }

        private void Awake()
        {
            foreach (Wave w in waves)
                foreach (EnemyBase e in w.enemies)
                    if (e != null) e.managedExternally = true;
        }

        protected override void Start()
        {
            once = true;
            base.Start();
            if (!Cleared) foreach (Wave w in waves) foreach (EnemyBase e in w.enemies) if (e != null) e.Despawn();
            GameManager.PlayerRespawned += OnPlayerRespawned;
        }

        private void OnDestroy() => GameManager.PlayerRespawned -= OnPlayerRespawned;

        protected override void OnRestoredAsFired()
        {
            Cleared = true;
            foreach (Wave w in waves) foreach (EnemyBase e in w.enemies) if (e != null) e.Despawn();
            foreach (Door d in openOnClear) if (d != null) d.Open(true);
            foreach (Door d in lockDoors) if (d != null) d.Open(true);
            FireTargets(onCleared);
        }

        protected override void OnPlayerEnter(PlayerController p)
        {
            if (Cleared || Running) return;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            Running = true;
            foreach (Door d in lockDoors) if (d != null) d.Close();
            HudMessages.Toast("The doors slam shut!", 1.5f);

            for (CurrentWave = 0; CurrentWave < waves.Count; CurrentWave++)
            {
                List<EnemyBase> list = waves[CurrentWave].enemies;
                foreach (EnemyBase e in list)
                {
                    if (e == null) continue;
                    e.ResetToSpawn();
                    e.Alert();
                    Combat.Vfx.Burst(e.transform.position + Vector3.up, new Color(0.5f, 0.3f, 0.9f), 14, 3f);
                }
                AudioManager.Play(Sfx.Roar, 0.3f);
                yield return new WaitUntil(() => AllDead(list));
                if (CurrentWave < waves.Count - 1) yield return new WaitForSeconds(delayBetweenWaves);
            }

            Running = false;
            Cleared = true;
            if (!string.IsNullOrEmpty(persistentId)) GameSession.SetFlag(persistentId);
            foreach (Door d in lockDoors) if (d != null) d.Open();
            foreach (Door d in openOnClear) if (d != null) d.Open();
            FireTargets(onCleared);
            if (!string.IsNullOrEmpty(clearMessage)) HudMessages.Toast(clearMessage, 2f);
            AudioManager.Play(Sfx.Unlock, 0.6f);
        }

        /// <summary>Overridden: an arena only remembers it was cleared, not that it was entered.</summary>
        protected override void Fire() { }

        private static bool AllDead(List<EnemyBase> list)
        {
            foreach (EnemyBase e in list) if (e != null && e.IsAlive) return false;
            return true;
        }

        private void OnPlayerRespawned()
        {
            if (Cleared) return;
            StopAllCoroutines();
            Running = false;
            Fired = false;
            playerInside = false;
            foreach (Wave w in waves) foreach (EnemyBase e in w.enemies) if (e != null) e.Despawn();
            foreach (Door d in lockDoors) if (d != null) d.Open(true);
        }

        public int Remaining
        {
            get
            {
                if (!Running || CurrentWave >= waves.Count) return 0;
                int n = 0;
                foreach (EnemyBase e in waves[CurrentWave].enemies) if (e != null && e.IsAlive) n++;
                return n;
            }
        }
    }
}
