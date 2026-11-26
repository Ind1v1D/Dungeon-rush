using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;

namespace DungeonRush.Combat
{
    /// <summary>A fuse with a visible floor marker, then a blast that hurts everyone (Imp deaths, boss bombs).</summary>
    public class DelayedExplosion : MonoBehaviour
    {
        private float radius;
        private float damage;
        private float fuse;
        private Team team;

        public static void Create(Vector3 position, float radius, float damage, float fuse, Team team = Team.Neutral)
        {
            var go = new GameObject("DelayedExplosion");
            go.transform.position = position;
            var e = go.AddComponent<DelayedExplosion>();
            e.radius = radius;
            e.damage = damage;
            e.fuse = fuse;
            e.team = team;
            TelegraphMarker.Circle(position, radius, fuse);
        }

        private void Update()
        {
            fuse -= Time.deltaTime;
            if (Random.value < 0.5f) Vfx.Puff(transform.position + Vector3.up * 0.4f, new Color(1f, 0.4f, 0.1f), 0.2f);
            if (fuse > 0f) return;

            CombatUtil.AreaDamage(transform.position + Vector3.up * 0.5f, radius, damage, null, team, 7f, false, DamageKind.Explosion, true);
            Vfx.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.5f, 0.1f), 26, 6f, 0.25f);
            Vfx.Ring(transform.position, new Color(1f, 0.4f, 0.05f), radius, 24);
            IsoCameraFollow.Shake(0.2f, 0.15f);
            AudioManager.Play(Sfx.Explosion, 0.6f);
            Destroy(gameObject);
        }
    }
}
