using System;
using UnityEngine;
using DungeonRush.Combat;

namespace DungeonRush.Core
{
    /// <summary>Shared health component for the player, every enemy and both bosses.</summary>
    public class Health : MonoBehaviour, IDamageable
    {
        public float maxHealth = 100f;
        public Team team = Team.Enemy;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsDead { get; private set; }

        /// <summary>Set by the roll (i-frames), dashes and cutscenes.</summary>
        public bool Invulnerable { get; set; }

        /// <summary>Multiplies incoming damage (armour, overheated bosses, exposed backs).</summary>
        public Func<DamageInfo, float> DamageScale;

        /// <summary>Return true to block the hit completely (shields, parry).</summary>
        public Func<DamageInfo, bool> Blocker;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Blocked;
        public event Action Died;
        public event Action Changed;

        private void Awake()
        {
            Current = maxHealth;
        }

        public void SetMax(float value, bool refill)
        {
            float missing = maxHealth - Current;
            maxHealth = Mathf.Max(1f, value);
            Current = refill ? maxHealth : Mathf.Clamp(maxHealth - missing, 1f, maxHealth);
            Changed?.Invoke();
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || Invulnerable || info.Amount <= 0f) return false;

            if (Blocker != null && Blocker(info))
            {
                Blocked?.Invoke(info);
                return false;
            }

            if (DamageScale != null) info.Amount *= DamageScale(info);
            if (info.Amount <= 0f)
            {
                Blocked?.Invoke(info);
                return false;
            }

            Current = Mathf.Max(0f, Current - info.Amount);
            bool died = Current <= 0f;
            if (died) IsDead = true;

            Damaged?.Invoke(info);
            Changed?.Invoke();
            if (team != Team.Player) UI.DamageNumbers.Spawn(transform.position + Vector3.up * 2f, info.Amount, info.IsHeavy || info.IsReflected);
            if (died) Died?.Invoke();
            return true;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke();
        }

        public void Kill()
        {
            if (IsDead) return;
            Current = 0f;
            IsDead = true;
            Changed?.Invoke();
            Died?.Invoke();
        }

        public void Revive()
        {
            IsDead = false;
            Invulnerable = false;
            Current = maxHealth;
            Changed?.Invoke();
        }
    }
}
