using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Core;

namespace DungeonRush.Combat
{
    /// <summary>Helpers shared by weapons, enemies, bosses and hazards.</summary>
    public static class CombatUtil
    {
        private static readonly Collider[] Buffer = new Collider[64];
        private static readonly HashSet<IDamageable> Seen = new HashSet<IDamageable>();

        public static Team TeamOf(Component c)
        {
            Health h = c.GetComponentInParent<Health>();
            return h != null ? h.team : Team.Neutral;
        }

        public static IDamageable DamageableOf(Collider col)
        {
            IDamageable d = col.GetComponentInParent<IDamageable>();
            if (d == null || (d is Object o && o == null)) return null;
            return d;
        }

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        /// <summary>
        /// Damages everything in a sphere that is not on 'attackerTeam'. Neutral things (walls,
        /// crates) are hit too. Returns how many targets took damage.
        /// </summary>
        public static int AreaDamage(Vector3 center, float radius, float damage, GameObject source, Team attackerTeam,
            float knockback = 6f, bool heavy = false, DamageKind kind = DamageKind.Explosion, bool hitOwnTeam = false,
            float minHeight = -1f, float maxHeight = 3f)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, Buffer, ~0, QueryTriggerInteraction.Ignore);
            Seen.Clear();
            int landed = 0;
            for (int i = 0; i < count; i++)
            {
                Collider col = Buffer[i];
                if (source != null && col.transform.IsChildOf(source.transform)) continue;
                IDamageable d = DamageableOf(col);
                if (d == null || d.IsDead || Seen.Contains(d)) continue;
                Seen.Add(d);

                Team team = TeamOf(col);
                if (!hitOwnTeam && team == attackerTeam && team != Team.Neutral) continue;

                Vector3 dir = Flat(col.transform.position - center);
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
                if (d.TakeDamage(new DamageInfo(damage, source, dir.normalized, knockback, heavy, kind))) landed++;
            }
            return landed;
        }

        /// <summary>Hits the player only if they are inside the given flat radius (used by enemy AoEs).</summary>
        public static bool HitPlayerInRadius(Vector3 center, float radius, float damage, GameObject source, float knockback, DamageKind kind = DamageKind.Melee)
        {
            Player.PlayerController p = Player.PlayerController.Instance;
            if (p == null || p.IsDead) return false;
            Vector3 d = Flat(p.transform.position - center);
            if (d.magnitude > radius) return false;
            if (d.sqrMagnitude < 0.001f) d = Vector3.forward;
            return p.Health.TakeDamage(new DamageInfo(damage, source, d.normalized, knockback, false, kind));
        }

        /// <summary>Hits the player if inside a cone in front of 'origin'.</summary>
        public static bool HitPlayerInCone(Vector3 origin, Vector3 forward, float radius, float angle, float damage, GameObject source, float knockback)
        {
            Player.PlayerController p = Player.PlayerController.Instance;
            if (p == null || p.IsDead) return false;
            Vector3 d = Flat(p.transform.position - origin);
            if (d.magnitude > radius) return false;
            if (d.magnitude > 0.8f && Vector3.Angle(Flat(forward), d) > angle * 0.5f) return false;
            return p.Health.TakeDamage(new DamageInfo(damage, source, d.normalized, knockback));
        }
    }
}
