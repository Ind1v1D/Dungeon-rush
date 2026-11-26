using UnityEngine;

namespace DungeonRush.Combat
{
    public enum Team { Neutral, Player, Enemy }

    public enum DamageKind { Melee, Projectile, Fire, Explosion, Hazard }

    /// <summary>Everything a hit carries: how much, from whom, which way, how hard.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public GameObject Source;
        public Vector3 Direction;   // flat world direction from attacker to target
        public float Knockback;     // impulse in m/s
        public bool IsHeavy;        // heavy hits stagger, break guards and cracked walls
        public DamageKind Kind;
        public bool IsReflected;    // a projectile sent back by Spark Parry

        public DamageInfo(float amount, GameObject source, Vector3 direction, float knockback = 4f,
            bool isHeavy = false, DamageKind kind = DamageKind.Melee, bool isReflected = false)
        {
            Amount = amount;
            Source = source;
            Direction = direction;
            Knockback = knockback;
            IsHeavy = isHeavy;
            Kind = kind;
            IsReflected = isReflected;
        }
    }

    /// <summary>Anything that can be hit: player, enemies, walls, switches, crates.</summary>
    public interface IDamageable
    {
        bool IsDead { get; }

        /// <returns>True if the hit landed (not blocked, not invulnerable).</returns>
        bool TakeDamage(DamageInfo info);
    }

    /// <summary>Things fire can light: braziers, the throne-room hearth.</summary>
    public interface IIgnitable
    {
        void Ignite();
    }

    /// <summary>Doors, bridges, bosses... anything a switch, arena or brazier group can set off.</summary>
    public interface ITriggerable
    {
        void Trigger();
    }
}
