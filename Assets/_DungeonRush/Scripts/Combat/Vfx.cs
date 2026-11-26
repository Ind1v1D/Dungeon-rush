using UnityEngine;
using DungeonRush.Systems;

namespace DungeonRush.Combat
{
    /// <summary>
    /// One shared particle system for every spark, ember and explosion. Each burst just emits
    /// coloured particles with its own speed and size, so there are no particle prefabs to manage.
    /// </summary>
    public class Vfx : MonoBehaviour
    {
        private static Vfx instance;
        private ParticleSystem ps;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private static Vfx Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[Vfx]");
                    instance = go.AddComponent<Vfx>();
                    instance.Build();
                }
                return instance;
            }
        }

        private void Build()
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 2000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.6f;
            main.startLifetime = 0.6f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GameAssets.Particles;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }

        /// <summary>Sparks flying out of a point.</summary>
        public static void Burst(Vector3 position, Color color, int count = 12, float speed = 5f, float size = 0.15f, float lifetime = 0.5f, float gravity = 1f)
        {
            var v = Instance;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f;
                p.position = position;
                p.velocity = dir * speed * Random.Range(0.4f, 1f) + Vector3.up * gravity;
                p.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.3f));
                p.startSize = size * Random.Range(0.6f, 1.3f);
                p.startLifetime = lifetime * Random.Range(0.6f, 1.2f);
                v.ps.Emit(p, 1);
            }
        }

        /// <summary>Flat ring of particles (slams, novas, explosions).</summary>
        public static void Ring(Vector3 position, Color color, float radius, int count = 40, float size = 0.25f)
        {
            var v = Instance;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                p.position = position + Vector3.up * 0.2f + dir * 0.3f;
                p.velocity = dir * radius * 2.2f + Vector3.up * Random.Range(0.5f, 2f);
                p.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.25f));
                p.startSize = size * Random.Range(0.7f, 1.3f);
                p.startLifetime = 0.45f;
                v.ps.Emit(p, 1);
            }
        }

        /// <summary>A single slow particle (trails, smoke).</summary>
        public static void Puff(Vector3 position, Color color, float size = 0.2f, float lifetime = 0.4f)
        {
            var v = Instance;
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = Random.insideUnitSphere * 0.5f + Vector3.up * 0.8f,
                startColor = color,
                startSize = size,
                startLifetime = lifetime,
            };
            v.ps.Emit(p, 1);
        }
    }
}
