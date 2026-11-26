using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// Currency drop (embers, shown as glowing ember-gold coins). Enemies and crates burst into a
    /// small fountain of coins: each one arcs out, bounces, spins and shines (pulsing glow, light and
    /// sparkle glints), then is drawn to Kael. Coins also give a small heal, so a player out of
    /// flasks can still recover a little. Also used for the hidden ember caches.
    /// </summary>
    public class EmberPickup : MonoBehaviour
    {
        public int embers = 3;
        public float heal = 8f;
        public string persistentId;
        public float magnetRange = 2.5f;

        private const float Gravity = 18f;
        private const float GroundHeight = 0.32f;

        private float spawnTime;
        private Vector3 velocity;
        private bool airborne;
        private int bounces;
        private float spin = 720f;
        private float groundY;
        private Transform model;
        private Light glow;
        private ParticleSystem sparkle;
        private float seed;
        private float nextGlint;
        private bool homing;
        private float homeSpeed;

        /// <summary>A fountain of coins worth 'embers' in total (the heal goes to the first coin).</summary>
        public static void SpawnBurst(Vector3 position, int embers, float heal, float spread = 1f)
        {
            if (embers <= 0) return;
            int count = Mathf.Clamp(Mathf.CeilToInt(embers / 4f), 1, 8);
            int left = embers;
            for (int i = 0; i < count; i++)
            {
                int value = i == count - 1 ? left : Mathf.Max(1, embers / count);
                left -= value;
                EmberPickup p = Spawn(position, value, i == 0 ? heal : 0f);
                float a = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.4f, 0.4f);
                float out_ = Random.Range(1.5f, 3.2f) * spread;
                p.velocity = new Vector3(Mathf.Cos(a) * out_, Random.Range(5.5f, 8f), Mathf.Sin(a) * out_);
            }
            AudioManager.Play(Sfx.CoinDrop, 0.6f, 0.15f);
        }

        public static EmberPickup Spawn(Vector3 position, int embers, float heal)
        {
            var go = new GameObject("Ember");
            go.transform.position = position;
            var p = go.AddComponent<EmberPickup>();
            p.embers = embers;
            p.heal = heal;
            p.velocity = Random.insideUnitSphere * 2f + Vector3.up * 6f;
            p.airborne = true;
            p.BuildVisual();
            return p;
        }

        private void BuildVisual()
        {
            // The coin model (Kenney Mini Dungeon, CC0) with an ember-gold emissive material.
            GameAssets a = GameAssets.Instance;
            GameObject m;
            if (a != null && a.coinPrefab != null)
            {
                m = Instantiate(a.coinPrefab, transform);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // stand the coin on its edge
                m.transform.localScale = Vector3.one * 0.55f;
            }
            else
            {
                m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(transform, false);
                m.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                m.transform.localScale = new Vector3(0.32f, 0.03f, 0.32f);
            }
            Material coin = GameAssets.Mat("Coin", new Color(1f, 0.7f, 0.18f), 0.35f);
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>())
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = coin;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (Collider c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            var pivot = new GameObject("Spin").transform;
            pivot.SetParent(transform, false);
            m.transform.SetParent(pivot, true);
            model = pivot;

            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.65f, 0.25f);
            glow.range = 1.8f;
            glow.intensity = 1.2f;
            glow.shadows = LightShadows.None;

            sparkle = BuildSparkle(transform);
            seed = Random.value * 10f;
            nextGlint = Time.time + Random.Range(0.3f, 1.2f);
        }

        /// <summary>A soft halo plus little star glints that pop around the coin.</summary>
        private static ParticleSystem BuildSparkle(Transform parent)
        {
            var go = new GameObject("Shine");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.7f), new Color(1f, 0.7f, 0.3f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = 5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GameAssets.ParticlesAdditive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Steady halo: one long-lived particle that follows the coin.
            var haloGo = new GameObject("Halo");
            haloGo.transform.SetParent(parent, false);
            var halo = haloGo.AddComponent<ParticleSystem>();
            halo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var hm = halo.main;
            hm.loop = true; hm.startLifetime = 0.3f; hm.startSpeed = 0f; hm.startSize = 0.75f;
            hm.startColor = new Color(1f, 0.6f, 0.2f, 0.35f);
            hm.simulationSpace = ParticleSystemSimulationSpace.Local;
            var he = halo.emission; he.rateOverTime = 20f;
            var hs = halo.shape; hs.enabled = false;
            var hr = haloGo.GetComponent<ParticleSystemRenderer>();
            hr.sharedMaterial = GameAssets.ParticlesAdditive;
            hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            halo.Play();
            ps.Play();
            return ps;
        }

        private void Start()
        {
            spawnTime = Time.time;
            if (!string.IsNullOrEmpty(persistentId) && GameSession.HasFlag(persistentId)) { gameObject.SetActive(false); return; }
            if (model == null)
            {
                // Placed in the level by the builder (hidden caches): hover in place.
                BuildVisual();
                airborne = false;
                groundY = transform.position.y;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float age = Time.time - spawnTime;

            if (airborne) Fly(dt);
            else if (!homing)
            {
                // Hover and bob over the ground.
                Vector3 pos = transform.position;
                pos.y = groundY + 0.12f + Mathf.Sin((Time.time + seed) * 3f) * 0.08f;
                transform.position = pos;
            }

            // Spin: fast when it pops out, settles to a slow showy turn.
            spin = Mathf.MoveTowards(spin, 150f, dt * 500f);
            if (model != null) model.Rotate(0f, spin * dt, 0f, Space.World);

            Shine(age);

            PlayerController p = PlayerController.Instance;
            if (p == null || p.IsDead || age < 0.55f) return;
            Vector3 target = p.transform.position + Vector3.up;
            float d = Vector3.Distance(transform.position, target);
            // Drawn in when close; after a while, every coin finds its way to Kael so none are lost.
            if (!homing && (d < magnetRange || (age > 1.4f && d < 9f) || age > 7f)) { homing = true; airborne = false; homeSpeed = 4f; }
            if (homing)
            {
                homeSpeed += dt * 30f;
                transform.position = Vector3.MoveTowards(transform.position, target, dt * homeSpeed);
                if (d < 0.6f) Collect(p);
            }
        }

        private void Fly(float dt)
        {
            Vector3 pos = transform.position + velocity * dt;
            velocity += Vector3.down * Gravity * dt;
            if (velocity.y < 0f)
            {
                // Find the floor under the coin.
                if (Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                    groundY = hit.point.y + GroundHeight;
                else groundY = Mathf.Min(groundY, 0f) + GroundHeight;
                if (pos.y <= groundY)
                {
                    pos.y = groundY;
                    if (bounces < 2 && -velocity.y > 2f)
                    {
                        bounces++;
                        velocity.y = -velocity.y * 0.42f;
                        velocity.x *= 0.55f;
                        velocity.z *= 0.55f;
                        if (bounces == 1) AudioManager.Play(Sfx.CoinDrop, 0.25f, 0.2f);
                        Vfx.Burst(pos, new Color(1f, 0.75f, 0.35f), 3, 1.5f, 0.06f, 0.3f);
                    }
                    else
                    {
                        velocity = Vector3.zero;
                        airborne = false;
                    }
                }
            }
            transform.position = pos;
        }

        private void Shine(float age)
        {
            // Glow breathes; every second or so a bright glint flashes across the coin.
            float pulse = 0.5f + 0.5f * Mathf.Sin((Time.time + seed) * 4f);
            if (glow != null) glow.intensity = 0.8f + pulse * 0.9f;
            if (Time.time >= nextGlint && sparkle != null)
            {
                nextGlint = Time.time + Random.Range(0.8f, 1.6f);
                var e = new ParticleSystem.EmitParams
                {
                    position = transform.position + Random.insideUnitSphere * 0.12f + Vector3.up * 0.1f,
                    startSize = 0.35f,
                    startLifetime = 0.25f,
                    velocity = Vector3.zero,
                    startColor = new Color(1f, 1f, 0.9f),
                };
                sparkle.Emit(e, 1);
                if (glow != null) glow.intensity += 1.5f;
            }
        }

        private void Collect(PlayerController p)
        {
            if (p.TryGetComponent(out PlayerWallet w)) w.Add(embers);
            if (heal > 0f) p.Health.Heal(heal);
            if (!string.IsNullOrEmpty(persistentId))
            {
                GameSession.SetFlag(persistentId);
                HudMessages.Toast($"An ember cache! +{embers} embers");
                AudioManager.Play(Sfx.Pickup);
            }
            HudMessages.PulseEmbers();
            Vfx.Burst(transform.position, new Color(1f, 0.8f, 0.4f), 10, 2.5f, 0.1f, 0.35f);
            if (sparkle != null)
            {
                // Let the last glints finish after the coin vanishes.
                sparkle.transform.SetParent(null, true);
                sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(sparkle.gameObject, 1f);
            }
            Destroy(gameObject);
        }
    }
}
