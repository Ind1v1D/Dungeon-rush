using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// Checkpoint: full heal, refills the Ember Flask, respawn point, autosave, and opens the
    /// ember upgrade menu. Resting also brings regular enemies back (Souls-style).
    /// </summary>
    public class Campfire : Interactable
    {
        public static readonly List<Campfire> AllCampfires = new List<Campfire>();

        public string id = "campfire";
        [Tooltip("Where the player reappears. If empty, a spot just in front of the fire.")]
        public Transform respawnPoint;
        public Light fireLight;
        public GameObject flame;
        [Tooltip("Shown while the fire is out (thin smoke from cold embers).")]
        public GameObject smolder;
        public bool startsLit = true;

        public bool Lit { get; private set; }
        public Vector3 SpawnPosition => respawnPoint != null ? respawnPoint.position : transform.position + transform.forward * 1.5f;

        private float baseIntensity;
        private Vector3 lightRest;
        private float flare;          // extra brightness that decays (ignite / rest)
        private float igniteT = 1f;   // 0..1 ignition animation

        public override string Prompt => Lit ? "Rest at the campfire" : "Kindle the campfire";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCampfires() => AllCampfires.Clear();

        private void Awake()
        {
            if (!AllCampfires.Contains(this)) AllCampfires.Add(this);
            if (fireLight != null) { baseIntensity = fireLight.intensity; lightRest = fireLight.transform.localPosition; }
            SetLit(startsLit || GameSession.HasFlag("fire_" + id));
        }

        private void OnDestroy() => AllCampfires.Remove(this);

        public static Campfire Find(string campfireId)
        {
            foreach (Campfire c in AllCampfires) if (c != null && c.id == campfireId) return c;
            return null;
        }

        private void SetLit(bool lit)
        {
            Lit = lit;
            if (flame != null) flame.SetActive(lit);
            if (smolder != null) smolder.SetActive(!lit);
            if (fireLight != null) fireLight.enabled = lit;
        }

        private void Update()
        {
            if (!Lit) return;

            // Ignition: the fire grows from a spark, overshoots, then settles.
            if (igniteT < 1f)
            {
                igniteT = Mathf.Min(1f, igniteT + Time.deltaTime / 0.9f);
                float k = igniteT;
                float grow = k < 0.6f ? Mathf.SmoothStep(0.05f, 1.25f, k / 0.6f) : Mathf.Lerp(1.25f, 1f, (k - 0.6f) / 0.4f);
                if (flame != null) flame.transform.localScale = Vector3.one * grow;
            }

            flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime * 1.6f);
            if (fireLight != null)
            {
                // Two noise layers: slow breathing + fast crackle. The light also sways, so shadows dance.
                float slow = Mathf.PerlinNoise(Time.time * 1.3f, id.Length);
                float fast = Mathf.PerlinNoise(Time.time * 9f, id.Length + 5f);
                float grow = flame != null ? flame.transform.localScale.x : 1f;
                fireLight.intensity = baseIntensity * (0.75f + slow * 0.25f + fast * 0.2f + flare) * Mathf.Min(1f, grow);
                fireLight.transform.localPosition = lightRest + new Vector3(Mathf.PerlinNoise(Time.time * 2f, 1f) - 0.5f, 0f, Mathf.PerlinNoise(Time.time * 2f, 7f) - 0.5f) * 0.25f;
            }
        }

        /// <summary>Plays the kindling animation (spark, roar of flame, light swelling up).</summary>
        private void Ignite()
        {
            SetLit(true);
            igniteT = 0f;
            flare = 1.4f;
            if (flame != null) flame.transform.localScale = Vector3.one * 0.05f;
            AudioManager.Play(Sfx.Ignite, 0.9f);
            Vfx.Burst(transform.position + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.2f), 40, 5f, 0.16f, 0.8f);
            Vfx.Ring(transform.position, new Color(1f, 0.55f, 0.15f), 1.6f, 30, 0.2f);
            Cameras.IsoCameraFollow.Shake(0.08f, 0.25f);
        }

        public override void Interact(PlayerController player)
        {
            if (!Lit)
            {
                Ignite();
                GameSession.SetFlag("fire_" + id);
            }
            Rest(player);
        }

        public void Rest(PlayerController player)
        {
            player.Health.Heal(player.Health.Max);
            if (player.TryGetComponent(out PlayerFlask flask)) flask.Refill();
            if (player.TryGetComponent(out PlayerStamina stamina)) stamina.Refill();
            TutorialTracker.Mark(TutorialAction.Rest);

            if (GameManager.Instance != null) GameManager.Instance.SetCheckpoint(this);
            GameManager.ResetWorld();

            AudioManager.Play(Sfx.Rest, 0.7f);
            flare = Mathf.Max(flare, 0.8f);
            Vfx.Burst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.7f, 0.3f), 20, 2.5f, 0.1f, 1.2f);
            Vfx.Burst(player.transform.position + Vector3.up, new Color(1f, 0.7f, 0.3f), 24, 3f);
            HudMessages.Toast("You rest. Your progress is saved. The dark stirs again.");
            GameUI.OpenUpgradeMenu();
        }
    }
}
