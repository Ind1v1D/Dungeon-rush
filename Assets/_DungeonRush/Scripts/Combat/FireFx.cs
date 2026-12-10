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
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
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

            ParticleSystem core = NewSystem(root.transform, "Core", Vector3.up * 0.05f * size, true);
            var cm = core.main;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            cm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f * size, 0.6f * size);
            cm.startSize = new ParticleSystem.MinMaxCurve(0.4f * size, 0.6f * size);
            cm.startColor = new Color(1f, 0.85f, 0.55f, 0.8f);
            var ce = core.emission; ce.rateOverTime = 24f;
            var cs = core.shape; cs.shapeType = ParticleSystemShapeType.Sphere; cs.radius = 0.15f * size;
            var cc = core.colorOverLifetime; cc.enabled = true; cc.color = FlameGradient(0.8f);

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
            foreach (TrailRenderer tr in projectile.GetComponentsInChildren<TrailRenderer>())
            {
                tr.transform.SetParent(null, true);
                tr.emitting = false;
                Object.Destroy(tr.gameObject, tr.time + 0.25f);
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

        private static LineRenderer NewLine(Transform parent, string name, float width, bool worldSpace = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = worldSpace;
            lr.sharedMaterial = GameAssets.ParticlesAdditive;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            return lr;
        }

        /// <summary>Expanding luminous energy ring along the ground plane.</summary>
        public static void ShockwaveRing(Vector3 position, float startRadius, float endRadius, float duration, Color color, float startWidth = 0.45f)
        {
            var root = new GameObject("ShockwaveRing");
            root.transform.position = new Vector3(position.x, position.y + 0.08f, position.z);
            LineRenderer lr = NewLine(root.transform, "Ring", startWidth, false);
            lr.loop = true;
            var fx = root.AddComponent<ShockwaveRingFx>();
            fx.Init(lr, startRadius, endRadius, duration, color, startWidth);
        }

        /// <summary>Sweeping dual-layered glowing greatsword/energy slash crescent.</summary>
        public static void SlashArc(Vector3 center, Vector3 forward, float radius, float arcDegrees, float duration, Color coreColor, Color edgeColor, float width = 0.85f)
        {
            Vector3 fwd = forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            var root = new GameObject("SlashArc");
            root.transform.position = new Vector3(center.x, center.y + 1.15f, center.z);
            root.transform.rotation = Quaternion.LookRotation(fwd.normalized);

            LineRenderer outer = NewLine(root.transform, "OuterArc", width, false);
            LineRenderer inner = NewLine(root.transform, "InnerArc", width * 0.4f, false);
            var fx = root.AddComponent<SlashArcFx>();
            fx.Init(outer, inner, radius, arcDegrees, duration, coreColor, edgeColor, width);

            // Spray directional sparks along the sweep arc.
            int sparks = 22;
            for (int i = 0; i < sparks; i++)
            {
                float frac = i / (float)(sparks - 1) - 0.5f;
                Vector3 dir = Quaternion.Euler(0f, frac * arcDegrees, 0f) * fwd.normalized;
                Vector3 pt = root.transform.position + dir * (radius * Random.Range(0.75f, 1.05f));
                Vfx.Burst(pt, Color.Lerp(edgeColor, coreColor, 0.45f), 2, Random.Range(4f, 8f), 0.16f, 0.4f, 0.6f);
            }
        }

        /// <summary>Jagged crackling storm lightning bolt with optional ground impact shockwave and flash.</summary>
        public static void LightningBolt(Vector3 from, Vector3 to, Color color, float duration = 0.32f, float jitter = 0.55f, float width = 0.24f, bool withImpact = true)
        {
            var root = new GameObject("LightningBolt");
            root.transform.position = to;
            LineRenderer glow = NewLine(root.transform, "Glow", width * 2.8f, true);
            LineRenderer core = NewLine(root.transform, "Core", width, true);
            var fx = root.AddComponent<LightningBoltFx>();
            fx.Init(core, glow, from, to, color, duration, jitter, width);

            if (withImpact)
            {
                ShockwaveRing(to, 0.25f, 2.2f, 0.32f, color, 0.32f);
                Vfx.Burst(to + Vector3.up * 0.3f, Color.Lerp(color, Color.white, 0.4f), 18, 6.5f, 0.16f, 0.45f, 1.2f);
                var light = new GameObject("Flash").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = Vector3.up * 1.4f;
                light.type = LightType.Point;
                light.color = Color.Lerp(color, Color.white, 0.35f);
                light.range = 10f;
                light.intensity = 7f;
                light.shadows = LightShadows.None;
                root.AddComponent<LightFade>().duration = Mathf.Min(duration, 0.3f);
            }
        }

        /// <summary>Rising luminous energy column for boss slams, summons, and phase bursts.</summary>
        public static void EnergyPillar(Vector3 position, float radius, float height, Color color, float duration = 0.55f)
        {
            var root = new GameObject("EnergyPillar");
            root.transform.position = position;

            ParticleSystem ps = NewSystem(root.transform, "Column", Vector3.up * 0.1f, true);
            var m = ps.main;
            m.loop = false;
            m.duration = duration * 0.5f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.55f, duration);
            m.startSpeed = new ParticleSystem.MinMaxCurve(height * 1.1f, height * 2.1f);
            m.startSize = new ParticleSystem.MinMaxCurve(radius * 0.35f, radius * 0.7f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = -0.2f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.75f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = TintedFlame(color);
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1.1f), new Keyframe(1f, 0.1f)));
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 2.5f;
            ps.Play();

            LineRenderer beam = NewLine(root.transform, "CoreBeam", radius * 1.1f, false);
            beam.positionCount = 2;
            beam.SetPosition(0, Vector3.zero);
            beam.SetPosition(1, Vector3.up * height);
            var beamFx = root.AddComponent<BeamFadeFx>();
            beamFx.Init(beam, color, radius * 1.1f, duration * 0.7f);

            ShockwaveRing(position, radius * 0.3f, radius * 2.2f, duration * 0.8f, color, 0.35f);

            var light = new GameObject("Flash").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = Vector3.up * 1.2f;
            light.type = LightType.Point;
            light.color = color;
            light.range = Mathf.Max(6f, radius * 4.5f);
            light.intensity = 6f;
            light.shadows = LightShadows.None;
            root.AddComponent<LightFade>().duration = duration * 0.75f;

            Object.Destroy(root, duration + 1f);
        }

        /// <summary>
        /// Blazing comet aura + dual additive flame ribbons attached during Flame Dash or boss Charge.
        /// Detach with DetachDashComet() so the ribbon and flames stay behind for the full trailDuration.
        /// </summary>
        public static GameObject AttachDashComet(Transform parent, float trailDuration = 1f, float scale = 1f)
        {
            var root = new GameObject("DashComet");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 0.85f, 0f);

            CreateFlame(root.transform, new Vector3(0f, 0f, -0.2f), 0.95f * scale, false, "DashFlame");

            var outer = new GameObject("OuterRibbon");
            outer.transform.SetParent(root.transform, false);
            var trOuter = outer.AddComponent<TrailRenderer>();
            trOuter.time = trailDuration;
            trOuter.minVertexDistance = 0.12f;
            trOuter.sharedMaterial = GameAssets.ParticlesAdditive;
            trOuter.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trOuter.receiveShadows = false;
            trOuter.numCapVertices = 4;
            trOuter.widthCurve = new AnimationCurve(new Keyframe(0f, 1.15f * scale), new Keyframe(0.35f, 0.9f * scale), new Keyframe(1f, 0.08f * scale));
            var gOuter = new Gradient();
            gOuter.SetKeys(
                new[] { new GradientColorKey(FlameCore, 0f), new GradientColorKey(FlameMid, 0.3f), new GradientColorKey(FlameEdge, 0.75f), new GradientColorKey(new Color(0.45f, 0.06f, 0.01f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.8f, 0.55f), new GradientAlphaKey(0f, 1f) });
            trOuter.colorGradient = gOuter;

            var inner = new GameObject("CoreRibbon");
            inner.transform.SetParent(root.transform, false);
            var trInner = inner.AddComponent<TrailRenderer>();
            trInner.time = trailDuration * 0.85f;
            trInner.minVertexDistance = 0.12f;
            trInner.sharedMaterial = GameAssets.ParticlesAdditive;
            trInner.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trInner.receiveShadows = false;
            trInner.numCapVertices = 4;
            trInner.widthCurve = new AnimationCurve(new Keyframe(0f, 0.48f * scale), new Keyframe(0.5f, 0.32f * scale), new Keyframe(1f, 0.02f));
            var gInner = new Gradient();
            gInner.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(FlameCore, 0.35f), new GradientColorKey(FlameMid, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.5f), new GradientAlphaKey(0f, 1f) });
            trInner.colorGradient = gInner;

            var light = new GameObject("CometLight").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.6f, 0.18f);
            light.range = 7.5f * scale;
            light.intensity = 5f;
            light.shadows = LightShadows.None;

            return root;
        }

        /// <summary>Detaches a DashComet so its ribbons and world-space flames linger and burn out cleanly.</summary>
        public static void DetachDashComet(GameObject comet, float trailDuration = 1f)
        {
            if (comet == null) return;
            comet.transform.SetParent(null, true);
            foreach (TrailRenderer tr in comet.GetComponentsInChildren<TrailRenderer>()) tr.emitting = false;
            foreach (ParticleSystem p in comet.GetComponentsInChildren<ParticleSystem>())
                p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var fade = comet.AddComponent<LightFade>();
            fade.duration = 0.45f;
            Object.Destroy(comet, trailDuration + 0.9f);
        }

        /// <summary>
        /// Leaves a glowing scorched-ember fire trace on the floor (licking flames + sparks + molten core streak)
        /// that actively burns for 'duration' seconds (default 1.0s) before fading cleanly out.
        /// </summary>
        public static void SpawnDashTrace(Vector3 position, Vector3 direction, float length = 1.45f, float duration = 1f, float scale = 1f)
        {
            Vector3 dir = direction;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;

            var root = new GameObject("DashTrace");
            root.transform.position = new Vector3(position.x, position.y + 0.06f, position.z);
            root.transform.rotation = Quaternion.LookRotation(dir);

            float half = length * 0.5f;
            LineRenderer outer = NewLine(root.transform, "EmberBed", 0.95f * scale, false);
            outer.positionCount = 3;
            outer.SetPosition(0, new Vector3(0f, 0f, -half));
            outer.SetPosition(1, Vector3.zero);
            outer.SetPosition(2, new Vector3(0f, 0f, half));

            LineRenderer core = NewLine(root.transform, "MoltenCore", 0.36f * scale, false);
            core.positionCount = 3;
            core.SetPosition(0, new Vector3(0f, 0.02f, -half * 0.85f));
            core.SetPosition(1, new Vector3(0f, 0.02f, 0f));
            core.SetPosition(2, new Vector3(0f, 0.02f, half * 0.85f));

            var traceFx = root.AddComponent<DashTraceFx>();
            traceFx.Init(outer, core, duration, 0.95f * scale, 0.36f * scale);

            ParticleSystem flames = NewSystem(root.transform, "TraceFlames", Vector3.zero, true);
            var fm = flames.main;
            fm.loop = false;
            fm.duration = duration * 0.72f;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f * scale, 1.8f * scale);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.38f * scale, 0.72f * scale);
            fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fm.gravityModifier = -0.25f;
            var fe = flames.emission;
            fe.rateOverTime = 24f;
            fe.SetBursts(new[] { new ParticleSystem.Burst(0f, 6) });
            var fs = flames.shape;
            fs.shapeType = ParticleSystemShapeType.Box;
            fs.scale = new Vector3(0.55f * scale, length * 0.85f, 0.1f);
            var fc = flames.colorOverLifetime;
            fc.enabled = true;
            fc.color = FlameGradient(0.95f);
            var fz = flames.sizeOverLifetime;
            fz.enabled = true;
            fz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1.05f), new Keyframe(1f, 0.08f)));
            var fn = flames.noise;
            fn.enabled = true;
            fn.strength = 0.35f;
            fn.frequency = 2.2f;
            flames.Play();

            ParticleSystem sparks = NewSystem(root.transform, "TraceSparks", Vector3.up * 0.1f, true);
            var sm = sparks.main;
            sm.loop = false;
            sm.duration = duration * 0.8f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            sm.startColor = new ParticleSystem.MinMaxGradient(FlameCore, FlameMid);
            sm.gravityModifier = -0.1f;
            var se = sparks.emission;
            se.rateOverTime = 14f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });
            var ss = sparks.shape;
            ss.shapeType = ParticleSystemShapeType.Box;
            ss.scale = new Vector3(0.5f * scale, length * 0.8f, 0.1f);
            var sn = sparks.noise;
            sn.enabled = true;
            sn.strength = 0.7f;
            sn.frequency = 2.8f;
            sparks.Play();

            Object.Destroy(root, duration + 0.85f);
        }

        /// <summary>Electric violet-white ribbon + crackling spark aura for Hollow King's Storm Orbs.</summary>
        public static void AttachStormOrbTrail(GameObject projectile, float size = 1f)
        {
            Transform t = projectile.transform;

            var ribbon = new GameObject("StormRibbon");
            ribbon.transform.SetParent(t, false);
            var tr = ribbon.AddComponent<TrailRenderer>();
            tr.time = 0.45f;
            tr.minVertexDistance = 0.1f;
            tr.sharedMaterial = GameAssets.ParticlesAdditive;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.numCapVertices = 4;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.65f * size), new Keyframe(0.5f, 0.35f * size), new Keyframe(1f, 0.04f));
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.95f, 0.88f, 1f), 0f), new GradientColorKey(new Color(0.68f, 0.32f, 1f), 0.4f), new GradientColorKey(new Color(0.28f, 0.08f, 0.65f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.5f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;

            ParticleSystem sparks = NewSystem(t, "StormSparks", Vector3.zero, true);
            var sm = sparks.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.8f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.9f, 1f), new Color(0.65f, 0.3f, 1f));
            var se = sparks.emission;
            se.rateOverTime = 45f;
            var ss = sparks.shape;
            ss.shapeType = ParticleSystemShapeType.Sphere;
            ss.radius = 0.35f * size;
            var sn = sparks.noise;
            sn.enabled = true;
            sn.strength = 1.4f;
            sn.frequency = 5f;
            sparks.Play();

            ParticleSystem halo = NewSystem(t, "StormHalo", Vector3.zero, true, false);
            var hm = halo.main;
            hm.startLifetime = 0.16f;
            hm.startSpeed = 0f;
            hm.startSize = new ParticleSystem.MinMaxCurve(0.85f * size, 1.25f * size);
            hm.startColor = new Color(0.75f, 0.45f, 1f, 0.75f);
            var he = halo.emission;
            he.rateOverTime = 30f;
            var hs = halo.shape;
            hs.enabled = false;
            halo.Play();
        }
    }

    /// <summary>Animates an expanding shockwave LineRenderer ring then destroys itself.</summary>
    public class ShockwaveRingFx : MonoBehaviour
    {
        private const int Segments = 36;
        private LineRenderer lr;
        private float startR, endR, duration, startW, t;
        private Color color;

        public void Init(LineRenderer line, float r0, float r1, float dur, Color col, float width)
        {
            lr = line;
            startR = r0;
            endR = r1;
            duration = Mathf.Max(0.05f, dur);
            color = col;
            startW = width;
            lr.positionCount = Segments;
            Apply(0f);
        }

        private void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            Apply(k);
            if (k >= 1f) Destroy(gameObject);
        }

        private void Apply(float k)
        {
            if (lr == null) return;
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            float r = Mathf.Lerp(startR, endR, ease);
            for (int i = 0; i < Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            float fade = (1f - k) * (1f - k * 0.35f);
            lr.widthMultiplier = Mathf.Lerp(startW, 0.03f, k);
            Color c = color;
            c.a = fade;
            lr.startColor = c;
            lr.endColor = c;
        }
    }

    /// <summary>Animates a sweeping dual-layered energy slash crescent.</summary>
    public class SlashArcFx : MonoBehaviour
    {
        private const int Segments = 24;
        private LineRenderer outer, inner;
        private float radius, arcDeg, duration, width, t;
        private Color coreColor, edgeColor;

        public void Init(LineRenderer outerLr, LineRenderer innerLr, float rad, float degrees, float dur, Color core, Color edge, float w)
        {
            outer = outerLr;
            inner = innerLr;
            radius = rad;
            arcDeg = degrees;
            duration = Mathf.Max(0.08f, dur);
            coreColor = core;
            edgeColor = edge;
            width = w;
            outer.positionCount = Segments;
            inner.positionCount = Segments;
            Apply(0.05f);
        }

        private void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            Apply(k);
            if (k >= 1f) Destroy(gameObject);
        }

        private void Apply(float k)
        {
            float sweep = Mathf.Clamp01(k / 0.32f);
            float ease = 1f - Mathf.Pow(1f - k, 2.5f);
            float rOuter = radius * Mathf.Lerp(0.84f, 1.12f, ease);
            float rInner = rOuter * 0.88f;
            float startDeg = -arcDeg * 0.5f;
            float span = arcDeg * Mathf.Lerp(0.2f, 1f, sweep);

            for (int i = 0; i < Segments; i++)
            {
                float frac = i / (float)(Segments - 1);
                float a = (startDeg + span * frac) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                outer.SetPosition(i, dir * rOuter);
                inner.SetPosition(i, dir * rInner);
            }

            float fade = 1f - Mathf.Pow(k, 1.6f);
            outer.widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.55f, width * fade), new Keyframe(1f, 0.08f));
            inner.widthCurve = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(0.6f, width * 0.42f * fade), new Keyframe(1f, 0.04f));

            Color ec = edgeColor; ec.a = fade;
            Color cc = coreColor; cc.a = fade;
            outer.startColor = new Color(ec.r, ec.g, ec.b, ec.a * 0.25f);
            outer.endColor = ec;
            inner.startColor = new Color(cc.r, cc.g, cc.b, cc.a * 0.35f);
            inner.endColor = cc;
        }
    }

    /// <summary>Animates a crackling jagged lightning bolt.</summary>
    public class LightningBoltFx : MonoBehaviour
    {
        private const int Points = 10;
        private LineRenderer core, glow;
        private Vector3 from, to;
        private Color color;
        private float duration, jitter, width, t, nextJitter;

        public void Init(LineRenderer coreLr, LineRenderer glowLr, Vector3 a, Vector3 b, Color col, float dur, float jit, float w)
        {
            core = coreLr;
            glow = glowLr;
            from = a;
            to = b;
            color = col;
            duration = Mathf.Max(0.08f, dur);
            jitter = jit;
            width = w;
            core.positionCount = Points;
            glow.positionCount = Points;
            RebuildPath();
            ApplyColor(0f);
        }

        private void RebuildPath()
        {
            Vector3 diff = to - from;
            Vector3 perpA = Vector3.Cross(diff.normalized, Vector3.up);
            if (perpA.sqrMagnitude < 0.01f) perpA = Vector3.right;
            perpA.Normalize();
            Vector3 perpB = Vector3.Cross(diff.normalized, perpA).normalized;

            for (int i = 0; i < Points; i++)
            {
                float frac = i / (float)(Points - 1);
                Vector3 p = Vector3.Lerp(from, to, frac);
                if (i > 0 && i < Points - 1)
                {
                    float env = Mathf.Sin(frac * Mathf.PI);
                    p += (perpA * Random.Range(-1f, 1f) + perpB * Random.Range(-1f, 1f)) * jitter * env;
                }
                core.SetPosition(i, p);
                glow.SetPosition(i, p);
            }
        }

        private void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            if (t >= nextJitter)
            {
                nextJitter = t + 0.055f;
                RebuildPath();
            }
            ApplyColor(k);
            if (k >= 1f) Destroy(gameObject);
        }

        private void ApplyColor(float k)
        {
            float fade = 1f - k * k;
            float flicker = 0.8f + Mathf.Sin(t * 70f) * 0.2f;
            core.widthMultiplier = width * Mathf.Lerp(1.1f, 0.15f, k);
            glow.widthMultiplier = width * 2.8f * Mathf.Lerp(1.15f, 0.2f, k);

            Color cc = Color.Lerp(color, Color.white, 0.7f);
            cc.a = fade * flicker;
            Color gc = color;
            gc.a = fade * 0.7f * flicker;
            core.startColor = core.endColor = cc;
            glow.startColor = glow.endColor = gc;
        }
    }

    /// <summary>Fades a vertical beam LineRenderer cleanly over time.</summary>
    public class BeamFadeFx : MonoBehaviour
    {
        private LineRenderer lr;
        private Color color;
        private float width, duration, t;

        public void Init(LineRenderer line, Color col, float w, float dur)
        {
            lr = line;
            color = col;
            width = w;
            duration = Mathf.Max(0.05f, dur);
        }

        private void Update()
        {
            if (lr == null) return;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float fade = (1f - k) * (1f - k);
            lr.widthMultiplier = width * Mathf.Lerp(1.1f, 0.12f, k);
            Color c = Color.Lerp(color, Color.white, 0.35f);
            c.a = fade * 0.85f;
            lr.startColor = c;
            lr.endColor = new Color(c.r, c.g, c.b, 0f);
            if (k >= 1f) lr.enabled = false;
        }
    }

    /// <summary>Flickers and fades the glowing molten ground streak of a Flame Dash trace over 'duration'.</summary>
    public class DashTraceFx : MonoBehaviour
    {
        private LineRenderer outer, core;
        private float duration, outerW, coreW, t, seed;

        public void Init(LineRenderer outerLr, LineRenderer coreLr, float dur, float ow, float cw)
        {
            outer = outerLr;
            core = coreLr;
            duration = Mathf.Max(0.1f, dur);
            outerW = ow;
            coreW = cw;
            seed = Random.value * 20f;
            Apply(0f);
        }

        private void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            Apply(k);
            if (k >= 1f)
            {
                if (outer != null) outer.enabled = false;
                if (core != null) core.enabled = false;
                enabled = false;
            }
        }

        private void Apply(float k)
        {
            float pulse = 0.86f + Mathf.PerlinNoise(Time.time * 12f, seed) * 0.28f;
            // Stay bright through ~65% of the 1s trace, then smoothly fade out to 0 at 1.0s.
            float alpha = k < 0.65f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.65f) / 0.35f);
            float widthScale = Mathf.Lerp(1.05f, 0.35f, k) * pulse;

            if (outer != null)
            {
                outer.widthMultiplier = outerW * widthScale;
                Color oc = Color.Lerp(FireFx.FlameMid, FireFx.FlameEdge, k);
                oc.a = alpha * 0.88f;
                outer.startColor = new Color(oc.r, oc.g, oc.b, oc.a * 0.55f);
                outer.endColor = oc;
            }
            if (core != null)
            {
                core.widthMultiplier = coreW * widthScale;
                Color cc = Color.Lerp(FireFx.FlameCore, FireFx.FlameMid, k);
                cc.a = alpha * 0.95f;
                core.startColor = new Color(cc.r, cc.g, cc.b, cc.a * 0.65f);
                core.endColor = cc;
            }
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
