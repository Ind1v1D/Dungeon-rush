using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;

namespace DungeonRush.World
{
    /// <summary>Crates and urns: break them for a few embers and a small heal. They come back on rest.</summary>
    public class BreakableCrate : MonoBehaviour, IDamageable
    {
        public static readonly List<BreakableCrate> All = new List<BreakableCrate>();

        public int embers = 3;
        public float heal = 8f;

        public bool IsDead { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDestroy() => All.Remove(this);

        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead) return false;
            IsDead = true;
            AudioManager.Play(Sfx.Break, 0.5f);
            Vfx.Burst(transform.position + Vector3.up * 0.4f, new Color(0.55f, 0.4f, 0.25f), 14, 4f, 0.18f);
            EmberPickup.SpawnBurst(transform.position + Vector3.up * 0.5f, embers, heal);
            gameObject.SetActive(false);
            return true;
        }

        public void Restore()
        {
            IsDead = false;
            gameObject.SetActive(true);
        }
    }
}
