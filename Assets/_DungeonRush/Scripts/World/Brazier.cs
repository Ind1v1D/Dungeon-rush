using System;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// Light vs. cold: a brazier Kael can relight with his spark (E) or, for the ones behind bars
    /// in the forge, only with a fireball. Groups of braziers open doors (BrazierLock).
    /// </summary>
    public class Brazier : Interactable, IIgnitable, ITriggerable
    {
        public bool requiresFire;
        public bool startsLit;
        public string persistentId;
        public Light flameLight;
        public GameObject flame;
        [NonSerialized] public float externalIntensityScale = 1f;

        public bool Lit { get; private set; }
        public event Action<Brazier> OnLit;

        public override bool CanInteract => !Lit && !requiresFire;
        public override string Prompt => "Relight the brazier";

        private float baseIntensity = 2.5f;
        private float flare;
        private float igniteT = 1f;

        private void Awake()
        {
            if (flameLight != null) baseIntensity = flameLight.intensity;
            Apply(startsLit);
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(persistentId) && GameSession.HasFlag(persistentId)) Light(true);
        }

        private void Apply(bool lit)
        {
            Lit = lit;
            if (flame != null) flame.SetActive(lit);
            if (flameLight != null) flameLight.enabled = lit;
        }

        public override void Interact(PlayerController player) => Light(false);

        /// <summary>Lit by an event (e.g. the throne-room hearth when the arena is cleared).</summary>
        public void Trigger() => Light(false);

        public void Ignite()
        {
            if (!Lit) Light(false);
        }

        public void Light(bool silent)
        {
            if (Lit) return;
            Apply(true);
            if (!string.IsNullOrEmpty(persistentId)) GameSession.SetFlag(persistentId);
            if (!silent)
            {
                igniteT = 0f;
                flare = 1.5f;
                if (flame != null) flame.transform.localScale = Vector3.one * 0.05f;
                AudioManager.Play(Sfx.Brazier);
                Vfx.Burst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.6f, 0.2f), 30, 5f, 0.15f, 0.7f);
            }
            OnLit?.Invoke(this);
        }

        private void Update()
        {
            if (!Lit) return;
            if (igniteT < 1f)
            {
                igniteT = Mathf.Min(1f, igniteT + Time.deltaTime / 0.7f);
                float k = igniteT;
                float grow = k < 0.6f ? Mathf.SmoothStep(0.05f, 1.3f, k / 0.6f) : Mathf.Lerp(1.3f, 1f, (k - 0.6f) / 0.4f);
                if (flame != null) flame.transform.localScale = Vector3.one * grow;
            }
            flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime * 2f);
            if (flameLight != null)
            {
                float slow = Mathf.PerlinNoise(Time.time * 1.5f, transform.position.x);
                float fast = Mathf.PerlinNoise(Time.time * 10f, transform.position.z);
                flameLight.intensity = baseIntensity * externalIntensityScale * (0.75f + slow * 0.25f + fast * 0.2f + flare);
            }
        }

        /// <summary>A light hit with a sword on a fire-only brazier explains what to do.</summary>
        public void ExplainIfNeeded()
        {
            if (requiresFire && !Lit) HudMessages.Toast("It is behind bars. Only a fireball can reach it.");
        }
    }
}
