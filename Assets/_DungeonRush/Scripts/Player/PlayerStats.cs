using System;
using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Core;
using DungeonRush.Systems;

namespace DungeonRush.Player
{
    public enum Boon { None, BurningBlade, SwiftShadow, IronLungs }

    public enum UpgradeType { Health, Damage, Stamina, Flask }

    /// <summary>
    /// Turns the saved progression (campfire upgrades, shard abilities) and the current shrine boon
    /// into the numbers the other player scripts use.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerStats : MonoBehaviour
    {
        public const float BaseHealth = 100f;
        public const float BaseStamina = 100f;
        public const int BaseFlasks = 2;

        public Boon ActiveBoon { get; private set; }
        public event Action Changed;

        private Health health;
        private PlayerStamina stamina;
        private PlayerFlask flask;

        public static int MaxLevel(UpgradeType t) => t == UpgradeType.Flask ? 1 : 3;

        public static int Cost(UpgradeType t, int currentLevel)
        {
            if (t == UpgradeType.Flask) return 120;
            return currentLevel == 0 ? 40 : currentLevel == 1 ? 90 : 160;
        }

        public static int Level(UpgradeType t)
        {
            SaveData d = GameSession.Data;
            if (d == null) return 0;
            switch (t)
            {
                case UpgradeType.Health: return d.healthLevel;
                case UpgradeType.Damage: return d.damageLevel;
                case UpgradeType.Stamina: return d.staminaLevel;
                default: return d.flaskLevel;
            }
        }

        public static bool TryBuy(UpgradeType t)
        {
            SaveData d = GameSession.Data;
            if (d == null) return false;
            int lvl = Level(t);
            if (lvl >= MaxLevel(t)) return false;
            int cost = Cost(t, lvl);
            if (d.embers < cost) return false;
            d.embers -= cost;
            switch (t)
            {
                case UpgradeType.Health: d.healthLevel++; break;
                case UpgradeType.Damage: d.damageLevel++; break;
                case UpgradeType.Stamina: d.staminaLevel++; break;
                default: d.flaskLevel++; break;
            }
            GameSession.NotifyChanged();
            GameSession.Save();
            return true;
        }

        public static string Describe(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Health: return "Vitality  (+25 max health)";
                case UpgradeType.Damage: return "Ember Edge  (+15% damage)";
                case UpgradeType.Stamina: return "Endurance  (+20 stamina)";
                default: return "Deeper Flask  (+1 Ember Flask charge)";
            }
        }

        public static readonly Dictionary<Boon, string> BoonNames = new Dictionary<Boon, string>
        {
            { Boon.BurningBlade, "Burning Blade — every hit deals +25% damage" },
            { Boon.SwiftShadow, "Swift Shadow — rolls go 20% further" },
            { Boon.IronLungs, "Iron Lungs — stamina recovers 50% faster" },
        };

        public float DamageMultiplier => (1f + 0.15f * Level(UpgradeType.Damage)) * (ActiveBoon == Boon.BurningBlade ? 1.25f : 1f);

        public float RollDistanceMultiplier =>
            (GameSession.Data != null && GameSession.Data.shadowRoll ? 1.25f : 1f) * (ActiveBoon == Boon.SwiftShadow ? 1.2f : 1f);

        public float StaminaRegenMultiplier => ActiveBoon == Boon.IronLungs ? 1.5f : 1f;

        private void Awake()
        {
            health = GetComponent<Health>();
            stamina = GetComponent<PlayerStamina>();
            flask = GetComponent<PlayerFlask>();
        }

        private void OnEnable() => GameSession.Changed += OnSessionChanged;
        private void OnDisable() => GameSession.Changed -= OnSessionChanged;

        private void Start() => Apply(true);

        private void OnSessionChanged() => Apply(false);

        public void Apply(bool refill)
        {
            SaveData d = GameSession.Data;
            if (d == null) return;
            health.SetMax(BaseHealth + 25f * d.healthLevel, refill);
            stamina.max = BaseStamina + 20f * d.staminaLevel;
            stamina.regenMultiplier = StaminaRegenMultiplier;
            if (refill) stamina.Refill();
            if (flask != null)
            {
                int oldMax = flask.maxCharges;
                flask.maxCharges = BaseFlasks + d.flaskLevel + (d.shadowRoll ? 1 : 0);
                if (refill) flask.Refill();
                else if (flask.maxCharges > oldMax)
                {
                    for (int i = oldMax; i < flask.maxCharges; i++) flask.AddCharge();
                }
                else flask.Clamp();
            }
            Changed?.Invoke();
        }

        public void SetBoon(Boon boon)
        {
            ActiveBoon = boon;
            stamina.regenMultiplier = StaminaRegenMultiplier;
            Changed?.Invoke();
        }
    }
}
