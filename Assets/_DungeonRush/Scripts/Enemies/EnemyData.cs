using UnityEngine;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// All numbers for one enemy type. Create via Assets > Create > Dungeon Rush > Enemy Data,
    /// so you can tune enemies in the Inspector without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Rush/Enemy Data", fileName = "ED_NewEnemy")]
    public class EnemyData : ScriptableObject
    {
        public string displayName = "Hollow Shade";

        [Header("Stats")]
        public float maxHealth = 30f;
        public float moveSpeed = 2.6f;
        public float turnSpeed = 420f;
        public int emberReward = 5;

        [Header("Senses")]
        public float detectRange = 9f;
        public float loseRange = 15f;

        [Header("Attack")]
        public float attackRange = 1.8f;      // starts the telegraph inside this distance
        public float damage = 12f;
        public float attackReach = 1.2f;      // how far in front the hit sphere sits
        public float attackRadius = 1.1f;
        public float knockback = 6f;
        public float telegraphTime = 0.6f;    // the "tell": glows before striking
        public float activeTime = 0.12f;
        public float recoverTime = 0.9f;      // the punish window for the player
        public float lungeSpeed = 4f;
        public float attackCooldown = 0.5f;

        [Header("Reactions")]
        public float hurtStunTime = 0.3f;
        [Tooltip("If false, only heavy attacks interrupt this enemy (poise). Good for Husk Knights.")]
        public bool staggeredByLightHits = true;
        [Range(0f, 1f)] public float knockbackResistance = 0f;

        [Header("Special (used by some enemy types)")]
        [Tooltip("Frost Crawler charge speed, Slag Brute slam radius, Imp explosion radius...")]
        public float specialRange = 3f;
        public float specialSpeed = 14f;
        public float specialDamage = 15f;
        [Tooltip("Ash Wraith: distance it tries to keep from the player.")]
        public float preferredDistance = 7f;
        [Tooltip("Shield enemies: frontal angle that blocks hits.")]
        public float blockAngle = 120f;

        [Header("Look")]
        public Color telegraphColor = new Color(1f, 0.35f, 0.1f);
    }
}
