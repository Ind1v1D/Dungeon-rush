using UnityEngine;

namespace DungeonRush.Player
{
    /// <summary>Stamina for rolls and attacks. Regenerates after a short pause.</summary>
    public class PlayerStamina : MonoBehaviour
    {
        public float max = 100f;
        public float regenPerSecond = 40f;
        public float regenDelay = 0.6f;
        [HideInInspector] public float regenMultiplier = 1f;

        public float Current { get; private set; }
        public float Normalized => max > 0f ? Current / max : 0f;

        private float lastUseTime = -10f;

        private void Awake()
        {
            Current = max;
        }

        /// <summary>
        /// Like Souls games: any action is allowed while stamina is above zero,
        /// and it can drain stamina to zero.
        /// </summary>
        public bool TryUse(float amount)
        {
            if (Current <= 0f)
            {
                UI.HudMessages.FlashStamina();
                return false;
            }
            Current = Mathf.Max(0f, Current - amount);
            lastUseTime = Time.time;
            return true;
        }

        public void Refill()
        {
            Current = max;
        }

        private void Update()
        {
            if (Time.time - lastUseTime >= regenDelay && Current < max)
                Current = Mathf.Min(max, Current + regenPerSecond * regenMultiplier * Time.deltaTime);
            if (Current > max) Current = max;
        }
    }
}
