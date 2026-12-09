using System;
using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Core;

namespace DungeonRush.Player
{
    /// <summary>
    /// Ember Flask: carried heals (F / D-pad up). Refilled only at campfires,
    /// which is what makes checkpoints matter. Taking a hit while drinking interrupts it.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerFlask : MonoBehaviour
    {
        public int maxCharges = 2;
        public float healAmount = 50f;
        public float drinkTime = 1f;

        public int Charges { get; private set; }
        public bool IsDrinking { get; private set; }
        public event Action Changed;

        private PlayerController player;
        private DamageFlash flash;
        private Coroutine drinking;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            TryGetComponent(out flash);
            Charges = maxCharges;
            GetComponent<Health>().Damaged += OnDamaged;
            player.RollStarted += CancelDrink;
        }

        private void OnDestroy()
        {
            if (player != null) player.RollStarted -= CancelDrink;
        }

        private void Update()
        {
            if (!player.Inputs.FlaskPressed) return;
            if (player.IsBusy || IsDrinking) return;
            if (Charges <= 0)
            {
                UI.HudMessages.Toast("The flask is empty. Rest at a campfire to refill it.");
                return;
            }
            if (player.Health.Current >= player.Health.Max)
            {
                UI.HudMessages.Toast("You are already at full health.", 1.2f);
                return;
            }
            drinking = StartCoroutine(Drink());
        }

        private IEnumerator Drink()
        {
            IsDrinking = true;
            Charges--;
            Changed?.Invoke();
            player.LockActions(drinkTime, 0.35f);
            if (player.anim != null) player.anim.Action("Drink", drinkTime, 1.2f);

            float t = 0f;
            while (t < drinkTime * 0.6f)
            {
                float dt = Time.deltaTime;
                t += dt;
                if (dt > 0f && UnityEngine.Random.value < 0.4f) Vfx.Puff(transform.position + Vector3.up * 1.3f, new Color(1f, 0.6f, 0.2f), 0.15f);
                yield return null;
            }

            if (!player.IsDead)
            {
                player.Health.Heal(healAmount);
                TutorialTracker.Mark(TutorialAction.Flask);
                if (flash != null) flash.Flash(new Color(1f, 0.75f, 0.3f), 0.2f);
                Vfx.Burst(transform.position + Vector3.up, new Color(1f, 0.7f, 0.3f), 16, 3f);
                AudioManager.Play(Sfx.Heal, 0.7f);
            }
            IsDrinking = false;
            drinking = null;
        }

        private void OnDamaged(DamageInfo info)
        {
            if (drinking != null)
            {
                CancelDrink();
                UI.HudMessages.Toast("Interrupted!", 1f);
            }
        }

        private void CancelDrink()
        {
            if (drinking == null) return;
            StopCoroutine(drinking);
            drinking = null;
            IsDrinking = false;
        }

        public void Refill()
        {
            Charges = maxCharges;
            Changed?.Invoke();
        }

        public void Clamp()
        {
            Charges = Mathf.Min(Charges, maxCharges);
            Changed?.Invoke();
        }

        public void AddCharge()
        {
            Charges = Mathf.Min(maxCharges, Charges + 1);
            Changed?.Invoke();
        }
    }
}
