using UnityEngine;
using DungeonRush.Systems;

namespace DungeonRush.Combat
{
    /// <summary>
    /// Real fire made of particle systems: licking flames (additive), rising sparks and dark smoke.
    /// Used by campfires, braziers, wall torches, the staff's fireball and its explosion.
    /// Works both at runtime and from the editor builders (materials come from GameAssets).
    /// </summary>
    public static class FireFx
    {
        public static readonly Color FlameCore = new Color(1f, 0.95f, 0.7f);
        public static readonly Color FlameMid = new Color(1f, 0.55f, 0.12f);
        public static readonly Color FlameEdge = new Color(0.85f, 0.15f, 0.03f);

        private static Gradient FlameGradient(float alpha = 1f)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(FlameCore, 0f), new GradientColorKey(FlameMid, 0.3f), new GradientColorKey(FlameEdge, 0.75f), new GradientColorKey(new Color(0.25f, 0.05f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.1f), new GradientAlphaKey(alpha * 0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        private static Gradient SmokeGradient(float alpha)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.25f, 0.2f, 0.18f), 0f), new GradientColorKey(new Color(0.08f, 0.07f, 0.07f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.25f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        private static ParticleSystem NewSystem(Transform parent, string name, Vector3 localPos, bool additive, bool world = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // cone points up
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = additive ? GameAssets.ParticlesAdditive : GameAssets.Particles;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = additive ? -1f : 1f;
            return ps;
        }

        /// <summary>
        /// A burning fire (campfire, brazier, torch). 'size' ~1 is a campfire, 0.35 a torch.
        /// Returns the root; children: Flames, Core, Sparks, Smoke.
        /// </summary>
        public static GameObject CreateFlame(Transform parent, Vector3 localPos, float size, bool smoke = true, string name = "Fire")
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            // Big licking tongues of flame.
            ParticleSystem flames = NewSystem(root.transform, "Flames", Vector3.zero, true);
            var m = flames.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f * size, 1.6f * size);
            m.startSize = new ParticleSystem.MinMaxCurve(0.45f * size, 0.85f * size);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 120;
            m.gravityModifier = -0.15f;
            var em = flames.emission; em.rateOverTime = 38f;
            var sh = flames.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.28f * size;
            var col = flames.colorOverLifetime; col.enabled = true; col.color = FlameGradient();
            var sz = flames.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.1f)));
            var rot = flames.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            var noise = flames.noise; noise.enabled = true; noise.strength = 0.35f * size; noise.frequency = 1.6f; noise.scrollSpeed = 1.2f;

            // Hot white-yellow core at the base.
            ParticleSystem core = NewSystem(root.transform, "Core", Vector3.up * 0.05f * size, true);
            var cm = core.main;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            cm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f * size, 0.6f * size);
            cm.startSize = new ParticleSystem.MinMaxCurve(0.4f * size, 0.6f * size);
            cm.startColor = new Color(1f, 0.85f, 0.55f, 0.8f);
            var ce = core.emission; ce.rateOverTime = 24f;
            var cs = core.shape; cs.shapeType = ParticleSystemShapeType.Sphere; cs.radius = 0.15f * size;
            var cc = core.colorOverLifetime; cc.enabled = true; cc.color = FlameGradient(0.8f);

            // Sparks that dance upward.
            ParticleSystem sparks = NewSystem(root.transform, "Sparks", Vector3.up * 0.2f * size, true);
            var spm = sparks.main;
            spm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            spm.startSpeed = new ParticleSystem.MinMaxCurve(1f * size, 2.6f * size);
            spm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            spm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.35f), new Color(1f, 0.45f, 0.1f));
            spm.gravityModifier = -0.05f;
            var spe = sparks.emission; spe.rateOverTime = 7f * Mathf.Max(0.5f, size);
            var sps = sparks.shape; sps.shapeType = ParticleSystemShapeType.Cone; sps.angle = 25f; sps.radius = 0.25f * size;
            var spn = sparks.noise; spn.enabled = true; spn.strength = 0.8f; spn.frequency = 2f;
            var spc = sparks.colorOverLifetime; spc.enabled = true;
            var sg = new Gradient();
            sg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(FlameMid, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            spc.color = sg;

            if (smoke)
            {
                ParticleSystem sm = NewSystem(root.transform, "Smoke", Vector3.up * 0.9f * size, false);
                var smm = sm.main;
                smm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
                smm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * size, 1f * size);
                smm.startSize = new ParticleSystem.MinMaxCurve(0.5f * size, 0.9f * size);
                smm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var sme = sm.emission; sme.rateOverTime = 5f;
                var sms = sm.shape; sms.shapeType = ParticleSystemShapeType.Cone; sms.angle = 10f; sms.radius = 0.2f * size;
                var smc = sm.colorOverLifetime; smc.enabled = true; smc.color = SmokeGradient(0.45f);
                var smz = sm.sizeOverLifetime; smz.enabled = true; smz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2f));
            }

            foreach (ParticleSystem p in root.GetComponentsInChildren<ParticleSystem>()) p.Play();
            return root;
        }

        /// <summary>Thin smoke curling from cold embers (an unlit campfire).</summary>
        public static GameObject CreateSmolder(Transform parent, Vector3 localPos, float size)
        {
            var root = new GameObject("Smolder");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            ParticleSystem sm = NewSystem(root.transform, "Smoke", Vector3.zero, false);
            var smm = sm.main;
            smm.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
            smm.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            smm.startSize = new ParticleSystem.MinMaxCurve(0.25f * size, 0.45f * size);
            var sme = sm.emission; sme.rateOverTime = 2.5f;
            var sms = sm.shape; sms.shapeType = ParticleSystemShapeType.Cone; sms.angle = 5f; sms.radius = 0.15f * size;
            var smc = sm.colorOverLifetime; smc.enabled = true; smc.color = SmokeGradient(0.3f);
            var smz = sm.sizeOverLifetime; smz.enabled = true; smz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.2f));
            var n = sm.noise; n.enabled = true; n.strength = 0.25f; n.frequency = 0.8f;
            ParticleSystem glow = NewSystem(root.transform, "Embers", Vector3.zero, true);
            var gm = glow.main;
            gm.startLifetime = 1.2f; gm.startSpeed = 0.05f; gm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            gm.startColor = new Color(1f, 0.35f, 0.08f, 0.8f);
            var ge = glow.emission; ge.rateOverTime = 6f;
            var gs = glow.shape; gs.shapeType = ParticleSystemShapeType.Circle; gs.radius = 0.3f * size;
            var gc = glow.colorOverLifetime; gc.enabled = true; gc.color = FlameGradient(0.7f);
            sm.Play(); glow.Play();
            return root;
        }

        /// <summary>The fireball's blazing body: a world-space flame trail, sparks and smoke, plus a flickering light.</summary>
        public static void AttachFireballTrail(GameObject projectile, float size, Color tint)
        {
            Transform t = projectile.transform;

            ParticleSystem trail = NewSystem(t, "BlazeTrail", Vector3.zero, true);
            var m = trail.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.45f * size, 0.8f * size);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 300;
            var em = trail.emission; em.rateOverTime = 70f; em.rateOverDistance = 9f;
            var sh = trail.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.18f * size;
            var col = trail.colorOverLifetime; col.enabled = true; col.color = TintedFlame(tint);
            var sz = trail.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            var rot = trail.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var noise = trail.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 3f; noise.scrollSpeed = 2f;

            ParticleSystem halo = NewSystem(t, "BlazeCore", Vector3.zero, true, false);
            var hm = halo.main;
            hm.startLifetime = 0.15f; hm.startSpeed = 0f;
            hm.startSize = new ParticleSystem.MinMaxCurve(0.7f * size, 1f * size);
            hm.startColor = new Color(1f, 0.9f, 0.6f, 0.9f);
            var he = halo.emission; he.rateOverTime = 40f;
            var hs = halo.shape; hs.enabled = false;

            ParticleSystem sparks = NewSystem(t, "BlazeSparks", Vector3.zero, true);
            var spm = sparks.main;
            spm.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            spm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3.5f);
            spm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            spm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.5f), tint);
            spm.gravityModifier = 0.3f;
            var spe = sparks.emission; spe.rateOverTime = 30f;
            var sps = sparks.shape; sps.shapeType = ParticleSystemShapeType.Sphere; sps.radius = 0.2f * size;

            ParticleSystem smoke = NewSystem(t, "BlazeSmoke", Vector3.zero, false);
            var smm = smoke.main;
            smm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            smm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            smm.startSize = new ParticleSystem.MinMaxCurve(0.35f * size, 0.6f * size);
            smm.gravityModifier = -0.2f;
            var sme = smoke.emission; sme.rateOverDistance = 3f;
            var smc = smoke.colorOverLifetime; smc.enabled = true; smc.color = SmokeGradient(0.35f);
            var smz = smoke.sizeOverLifetime; smz.enabled = true; smz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

            foreach (ParticleSystem p in projectile.GetComponentsInChildren<ParticleSystem>()) p.Play();
        }

        private static Gradient TintedFlame(Color tint)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(FlameCore, 0f), new GradientColorKey(tint, 0.35f), new GradientColorKey(tint * 0.6f, 0.8f), new GradientColorKey(new Color(0.2f, 0.04f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.4f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>Stops a projectile's trails and lets them burn out on their own after the projectile is gone.</summary>
        public static void DetachTrails(GameObject projectile)
        {
            foreach (ParticleSystem p in projectile.GetComponentsInChildren<ParticleSystem>())
            {
                if (p.main.simulationSpace != ParticleSystemSimulationSpace.World) continue;
                p.transform.SetParent(null, true);
                p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Object.Destroy(p.gameObject, 1.5f);
            }
        }

        /// <summary>A fiery explosion: fireball bloom, flying embers, a smoke column and a light flash.</summary>
        public static void Explosion(Vector3 position, float radius, Color tint)
        {
            var root = new GameObject("FireExplosion");
            root.transform.position = position;

            ParticleSystem bloom = NewSystem(root.transform, "Bloom", Vector3.zero, true);
            var bm = bloom.main;
            bm.loop = false; bm.duration = 0.3f;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(radius * 1.2f, radius * 3f);
            bm.startSize = new ParticleSystem.MinMaxCurve(0.6f * radius, 1.2f * radius);
            bm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var be = bloom.emission; be.rateOverTime = 0f; be.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var bs = bloom.shape; bs.shapeType = ParticleSystemShapeType.Hemisphere; bs.radius = 0.2f;
            var bc = bloom.colorOverLifetime; bc.enabled = true; bc.color = TintedFlame(tint);
            var bz = bloom.sizeOverLifetime; bz.enabled = true; bz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.2f)));
            var bl = bloom.limitVelocityOverLifetime; bl.enabled = true; bl.dampen = 0.25f; bl.limit = 0.5f;

            ParticleSystem embers = NewSystem(root.transform, "Embers", Vector3.zero, true);
            var emm = embers.main;
            emm.loop = false; emm.duration = 0.2f;
            emm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            emm.startSpeed = new ParticleSystem.MinMaxCurve(radius * 2.5f, radius * 6f);
            emm.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            emm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.5f), tint);
            emm.gravityModifier = 1.2f;
            var eme = embers.emission; eme.rateOverTime = 0f; eme.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            var ems = embers.shape; ems.shapeType = ParticleSystemShapeType.Hemisphere; ems.radius = 0.2f;

            ParticleSystem smoke = NewSystem(root.transform, "Smoke", Vector3.up * 0.3f, false);
            var smm = smoke.main;
            smm.loop = false; smm.duration = 0.4f;
            smm.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.8f);
            smm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            smm.startSize = new ParticleSystem.MinMaxCurve(0.8f * radius, 1.3f * radius);
            smm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            smm.gravityModifier = -0.15f;
            var sme = smoke.emission; sme.rateOverTime = 0f; sme.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 14) });
            var sms = smoke.shape; sms.shapeType = ParticleSystemShapeType.Hemisphere; sms.radius = 0.4f * radius;
            var smc = smoke.colorOverLifetime; smc.enabled = true; smc.color = SmokeGradient(0.55f);
            var smz = smoke.sizeOverLifetime; smz.enabled = true; smz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));

            foreach (ParticleSystem p in root.GetComponentsInChildren<ParticleSystem>()) p.Play();

            var light = new GameObject("Flash").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = Vector3.up * 0.8f;
            light.type = LightType.Point;
            light.color = tint;
            light.range = radius * 4f;
            light.intensity = 6f;
            light.shadows = LightShadows.None;
            root.AddComponent<LightFade>().duration = 0.45f;
            Object.Destroy(root, 2.5f);
        }

        /// <summary>A short flare at the staff tip when a fireball is cast.</summary>
        public static void MuzzleFlare(Vector3 position, Vector3 forward)
        {
            var root = new GameObject("MuzzleFlare");
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(forward.sqrMagnitude > 0.001f ? forward : Vector3.forward);
            ParticleSystem p = NewSystem(root.transform, "Flare", Vector3.zero, true);
            p.transform.localRotation = Quaternion.identity;
            var m = p.main;
            m.loop = false; m.duration = 0.1f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            var e = p.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 28f; s.radius = 0.05f;
            var c = p.colorOverLifetime; c.enabled = true; c.color = TintedFlame(FlameMid);
            p.Play();
            var light = new GameObject("Flash").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.type = LightType.Point; light.color = FlameMid; light.range = 4f; light.intensity = 4f; light.shadows = LightShadows.None;
            root.AddComponent<LightFade>().duration = 0.2f;
            Object.Destroy(root, 1f);
        }
    }

    /// <summary>Fades a light (and its children's lights) to zero, e.g. an explosion flash.</summary>
    public class LightFade : MonoBehaviour
    {
        public float duration = 0.4f;
        private Light[] lights;
        private float[] start;
        private float t;

        private void Awake()
        {
            lights = GetComponentsInChildren<Light>();
            start = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) start[i] = lights[i].intensity;
        }

        private void Update()
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = start[i] * k * k;
        }
    }
}
