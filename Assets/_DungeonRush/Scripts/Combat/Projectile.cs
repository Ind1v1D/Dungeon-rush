using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Core;
using DungeonRush.Player;
using DungeonRush.Systems;

namespace DungeonRush.Combat
{
    /// <summary>
    /// Arrows, fireballs, Ash Wraith embers and the Hollow King's storm orbs.
    /// Moves with sphere casts (no Rigidbody), so fast arrows never tunnel through walls.
    /// Enemy projectiles can be sent back with Spark Parry.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public enum Style { Arrow, ChargedArrow, Fireball, EnemyFire, StormOrb }

        public Team team = Team.Player;
        public float damage = 10f;
        public float speed = 20f;
        public float radius = 0.2f;
        public float lifetime = 3f;
        public bool pierce;
        public bool ignites;
        public float explodeRadius;
        public bool reflectable;
        public float homing;
        public Color trailColor = Color.white;

        public GameObject Owner { get; private set; }
        public bool Reflected { get; private set; }
        public Style Kind { get; private set; }

        private Vector3 direction;
        private float age;
        private readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private bool done;

        public static Projectile Spawn(Style style, Vector3 position, Vector3 direction, GameObject owner, float damage, float speed)
        {
            var go = new GameObject("Projectile_" + style);
            go.transform.position = position;
            var p = go.AddComponent<Projectile>();
            p.Owner = owner;
            p.Kind = style;
            p.damage = damage;
            p.speed = speed;
            direction.y = 0f;
            p.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            go.transform.rotation = Quaternion.LookRotation(p.direction);

            GameObject body;
            switch (style)
            {
                case Style.Arrow:
                case Style.ChargedArrow:
                    p.team = Team.Player;
                    p.pierce = style == Style.ChargedArrow;
                    p.radius = style == Style.ChargedArrow ? 0.3f : 0.2f;
                    p.trailColor = style == Style.ChargedArrow ? new Color(1f, 0.85f, 0.4f) : new Color(0.9f, 0.85f, 0.7f);
                    body = Visual(go, PrimitiveType.Cube, new Vector3(0.06f, 0.06f, 0.8f),
                        style == Style.ChargedArrow ? GameAssets.Mat("ArrowCharged", new Color(1f, 0.8f, 0.3f), 3f) : GameAssets.Mat("Arrow", new Color(0.85f, 0.75f, 0.55f), 0.5f));
                    break;
                case Style.Fireball:
                    p.team = Team.Player;
                    p.ignites = true;
                    p.explodeRadius = 1.6f;
                    p.radius = 0.3f;
                    p.trailColor = new Color(1f, 0.5f, 0.1f);
                    body = Visual(go, PrimitiveType.Sphere, Vector3.one * 0.3f, GameAssets.Mat("Fire", new Color(1f, 0.45f, 0.1f), 4f));
                    body.AddComponent<FireballPulse>();
                    FireFx.AttachFireballTrail(go, 1f, new Color(1f, 0.5f, 0.1f));
                    AddLight(go, new Color(1f, 0.5f, 0.15f), 5f).gameObject.AddComponent<LightFlicker>();
                    break;
                case Style.EnemyFire:
                    p.team = Team.Enemy;
                    p.reflectable = true;
                    p.radius = 0.35f;
                    p.lifetime = 5f;
                    p.trailColor = new Color(1f, 0.3f, 0.05f);
                    body = Visual(go, PrimitiveType.Sphere, Vector3.one * 0.35f, GameAssets.Mat("EnemyFire", new Color(1f, 0.25f, 0.05f), 3f));
                    body.AddComponent<FireballPulse>();
                    FireFx.AttachFireballTrail(go, 0.9f, new Color(1f, 0.25f, 0.05f));
                    AddLight(go, new Color(1f, 0.35f, 0.1f), 3f).gameObject.AddComponent<LightFlicker>();
                    break;
                default:
                    p.team = Team.Enemy;
                    p.reflectable = true;
                    p.radius = 0.45f;
                    p.lifetime = 7f;
                    p.homing = 40f;
                    p.trailColor = new Color(0.75f, 0.42f, 1f);
                    body = Visual(go, PrimitiveType.Sphere, Vector3.one * 0.72f, GameAssets.Mat("Orb", new Color(0.65f, 0.32f, 1f), 4.5f));
                    body.AddComponent<FireballPulse>();
                    FireFx.AttachStormOrbTrail(go, 1.15f);
                    AddLight(go, new Color(0.72f, 0.38f, 1f), 5.5f).gameObject.AddComponent<LightFlicker>();
                    break;
            }
            return p;
        }

        private static GameObject Visual(GameObject parent, PrimitiveType type, Vector3 scale, Material mat)
        {
            GameObject v = GameObject.CreatePrimitive(type);
            Destroy(v.GetComponent<Collider>());
            v.transform.SetParent(parent.transform, false);
            v.transform.localScale = scale;
            var r = v.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return v;
        }

        private static Light AddLight(GameObject go, Color c, float range)
        {
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = 2f;
            l.shadows = LightShadows.None;
            return l;
        }

        private void Update()
        {
            if (done) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            if (age >= lifetime) { Finish(transform.position, false); return; }

            if (homing > 0f && !Reflected && PlayerController.Instance != null)
            {
                Vector3 to = CombatUtil.Flat(PlayerController.Instance.transform.position - transform.position);
                if (to.sqrMagnitude > 0.01f)
                    direction = Vector3.RotateTowards(direction, to.normalized, homing * Mathf.Deg2Rad * dt, 0f);
            }

            float step = speed * dt;
            Vector3 pos = transform.position;
            int count = Physics.SphereCastNonAlloc(pos, radius, direction, Hits, step, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(Hits, 0, count, HitComparer.Instance);

            for (int i = 0; i < count && !done; i++)
            {
                RaycastHit hit = Hits[i];
                Collider col = hit.collider;
                if (Owner != null && !Reflected && col.transform.IsChildOf(Owner.transform)) continue;
                if (col.GetComponentInParent<ProjectilePassThrough>() != null) continue;
                if (col.GetComponentInParent<Projectile>() != null) continue;

                Vector3 point = hit.distance > 0f ? hit.point : pos;

                IIgnitable ign = col.GetComponentInParent<IIgnitable>();
                if (ign != null && ignites) ign.Ignite();

                IDamageable target = CombatUtil.DamageableOf(col);
                if (target != null)
                {
                    if (target.IsDead || alreadyHit.Contains(target)) continue;
                    Team targetTeam = CombatUtil.TeamOf(col);
                    if (targetTeam == team && targetTeam != Team.Neutral) continue;

                    if (team == Team.Enemy && reflectable && col.GetComponentInParent<PlayerAbilities>() is PlayerAbilities pa && pa.TryParryProjectile(this))
                    {
                        Reflect(false);
                        return;
                    }

                    alreadyHit.Add(target);
                    bool landed = target.TakeDamage(new DamageInfo(damage, Owner != null ? Owner : gameObject, direction,
                        Kind == Style.ChargedArrow ? 8f : 4f, Kind == Style.ChargedArrow,
                        ignites ? DamageKind.Fire : DamageKind.Projectile, Reflected));
                    if (landed)
                    {
                        Vfx.Burst(point, trailColor, 8, 4f);
                        if (team == Team.Player) HitStop.Do(0.03f);
                        AudioManager.Play(Sfx.Hit, 0.6f);
                    }
                    if (!pierce) Finish(point, true);
                    continue;
                }

                Finish(point, true);
            }

            if (done) return;
            transform.position = pos + direction * step;
            transform.rotation = Quaternion.LookRotation(direction);
            bool hasRichTrail = Kind == Style.Fireball || Kind == Style.EnemyFire || Kind == Style.StormOrb;
            if (!hasRichTrail && Random.value < 0.6f) Vfx.Puff(transform.position, trailColor, radius * 0.6f, 0.25f);
        }

        /// <summary>Spark Parry: flips team, doubles damage, flies back at the one who threw it.</summary>
        public void Reflect(bool playFeedback = true)
        {
            Reflected = true;
            team = Team.Player;
            damage *= 2.5f;
            speed *= 1.6f;
            homing = 0f;
            age = 0f;
            alreadyHit.Clear();
            Vector3 back = -direction;
            if (Owner != null)
            {
                Vector3 to = CombatUtil.Flat(Owner.transform.position - transform.position);
                if (to.sqrMagnitude > 0.01f) back = to.normalized;
            }
            direction = back;
            trailColor = new Color(1f, 0.9f, 0.5f);
            if (playFeedback)
            {
                Vfx.Burst(transform.position, trailColor, 24, 7.5f, 0.18f, 0.45f);
                FireFx.ShockwaveRing(transform.position, 0.3f, 2.6f, 0.28f, trailColor, 0.35f);
                AudioManager.Play(Sfx.Parry);
            }
        }

        private void Finish(Vector3 point, bool impact)
        {
            done = true;
            if (explodeRadius > 0f && impact)
            {
                CombatUtil.AreaDamage(point, explodeRadius, damage * 0.5f, Owner, team, 5f, false, DamageKind.Fire);
                Collider[] near = Physics.OverlapSphere(point, explodeRadius, ~0, QueryTriggerInteraction.Collide);
                foreach (Collider c in near)
                    if (ignites && c.GetComponentInParent<IIgnitable>() is IIgnitable ig) ig.Ignite();
                FireFx.Explosion(point, explodeRadius * 0.6f, new Color(1f, 0.5f, 0.12f));
                AudioManager.Play(Sfx.FireballImpact, 0.8f);
                Cameras.IsoCameraFollow.Shake(0.12f, 0.15f);
            }
            else if (impact && Kind == Style.EnemyFire)
            {
                FireFx.Explosion(point, 0.65f, trailColor);
            }
            else if (impact && Kind == Style.StormOrb)
            {
                Color c = Reflected ? new Color(1f, 0.88f, 0.4f) : new Color(0.72f, 0.38f, 1f);
                FireFx.Explosion(point, Reflected ? 1.4f : 0.95f, c);
                FireFx.ShockwaveRing(point, 0.3f, Reflected ? 3.5f : 2.2f, 0.32f, c, 0.35f);
            }
            else if (impact)
            {
                Vfx.Burst(point, trailColor, 6, 3f, 0.1f);
            }
            FireFx.DetachTrails(gameObject);
            Destroy(gameObject);
        }

        private class HitComparer : IComparer<RaycastHit>
        {
            public static readonly HitComparer Instance = new HitComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }

    /// <summary>The fireball's molten core throbs and churns.</summary>
    public class FireballPulse : MonoBehaviour
    {
        private Vector3 baseScale;
        private float seed;

        private void Awake()
        {
            baseScale = transform.localScale;
            seed = Random.value * 10f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * 14f, seed);
            transform.localScale = baseScale * (0.85f + n * 0.35f);
            transform.Rotate(Random.Range(200f, 500f) * Time.deltaTime, Random.Range(200f, 500f) * Time.deltaTime, 0f, Space.Self);
        }
    }
}
