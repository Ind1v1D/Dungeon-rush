using UnityEngine;
using DungeonRush.Combat;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// Cinder Imp (Act II): tiny, fast, comes in groups of 4-6 and bursts when it dies.
    /// The burst hurts anyone nearby — including other imps, so a staff nova can chain a whole swarm.
    /// </summary>
    public class ImpEnemy : EnemyBase
    {
        private float phase;

        protected override void Awake()
        {
            base.Awake();
            phase = UnityEngine.Random.Range(0f, 100f);
        }

        public float fuseTime = 0.7f;

        protected override void TickChase()
        {
            Face(toPlayer, 1.5f);
            if (distance <= data.attackRange && Time.time >= cooldownUntil) { Enter(State.Telegraph); return; }
            // Skitter: a little sideways jitter so the swarm doesn't move as one block.
            Vector3 jitter = Vector3.Cross(Vector3.up, toPlayer.normalized) * Mathf.Sin(Time.time * 6f + phase) * 0.5f;
            planar = Steer(toPlayer.normalized + jitter) * data.moveSpeed;
        }

        protected override void OnKilled()
        {
            DelayedExplosion.Create(transform.position, data.specialRange, data.specialDamage, fuseTime);
        }
    }
}
