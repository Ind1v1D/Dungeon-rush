using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Story;
using DungeonRush.Systems;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// The Hollow King (Act III), three phases exactly as in the design table:
    ///  1 The King    (100-70%): summons Husk Knights, wide sword sweep, ground slam.
    ///  2 The Furnace (70-35%):  lava vents erupt in patterns, rings of fire, charges.
    ///  3 The Storm   (35-0%):   storm orbs; his chest core is sealed and only opens after the Storm
    ///                           Nova or when an orb is sent back into him with Spark Parry.
    /// Phase changes give the player 3 s of safety.
    /// </summary>
    public class HollowKingBoss : BossBase
    {
        [Header("Arena")]
        public LavaVent[] vents;
        public Light[] arenaLights;
        public Transform arenaCenter;

        [Header("Look")]
        public Transform chestCore;
        public Transform crown;

        public int Phase { get; private set; } = 1;
        public bool CoreOpen => Time.time < coreOpenUntil;
        public override string PhaseLabel => Phase == 1 ? "I — The King" : Phase == 2 ? "II — The Furnace" : (CoreOpen ? "III — The Storm  (CORE OPEN!)" : "III — The Storm");

        private bool transitioning;
        private bool secondSummonDone;
        private bool firstSummonDone;
        private float coreOpenUntil;
        private float[] lightBase;
        private Brazier[] arenaBraziers;
        private Color ambientBase;
        private Coroutine ventRoutine;

        private Color PhaseCoreColor => Phase == 1 ? new Color(1f, 0.93f, 0.72f) : Phase == 2 ? FireFx.FlameCore : new Color(0.95f, 0.86f, 1f);
        private Color PhaseEdgeColor => Phase == 1 ? new Color(0.68f, 0.45f, 1f) : Phase == 2 ? new Color(1f, 0.36f, 0.06f) : new Color(0.62f, 0.24f, 1f);

        protected override void Awake()
        {
            base.Awake();
            if (arenaLights != null)
            {
                lightBase = new float[arenaLights.Length];
                arenaBraziers = new Brazier[arenaLights.Length];
                for (int i = 0; i < arenaLights.Length; i++)
                {
                    if (arenaLights[i] == null) continue;
                    lightBase[i] = arenaLights[i].intensity;
                    arenaBraziers[i] = arenaLights[i].GetComponentInParent<Brazier>();
                }
            }
            ambientBase = RenderSettings.ambientLight;
            SetCoreVisual(0f);
        }

        protected override float ScaleDamage(DamageInfo info)
        {
            if (transitioning) return 0f;
            if (Phase < 3) return 1f;
            if (info.IsReflected)
            {
                coreOpenUntil = Time.time + 3.5f;
                HudMessages.Toast("The storm turns on its master!", 1.5f);
                FireFx.Explosion(transform.position + Vector3.up * 1.6f, 1.8f, new Color(1f, 0.85f, 0.35f));
                FireFx.ShockwaveRing(transform.position, 0.4f, 5.5f, 0.45f, new Color(1f, 0.88f, 0.42f), 0.55f);
                FireFx.LightningBolt(transform.position + Vector3.up * 12f, transform.position + Vector3.up * 1.5f, new Color(1f, 0.88f, 0.45f), 0.4f, 0.65f, 0.32f, false);
                IsoCameraFollow.Shake(0.55f, 0.4f);
                Stagger(2f);
                return 1.5f;
            }
            return CoreOpen ? 1.2f : 0f;
        }

        protected override void OnBlocked(DamageInfo info)
        {
            base.OnBlocked(info);
            if (Phase == 3 && !transitioning) HudMessages.Toast("His core is sealed. Parry the storm back at him! [R]", 1.5f);
        }

        protected override void Update()
        {
            base.Update();
            float target = CoreOpen ? 1f : 0f;
            if (chestCore != null)
            {
                float s = Mathf.MoveTowards(chestCore.localScale.x, target * 0.6f, Time.deltaTime * 3f);
                chestCore.localScale = Vector3.one * s;
            }
            if (!Engaged || Defeated || transitioning) return;

            if (Phase == 1 && health.Normalized <= 0.7f) StartCoroutine(TransitionTo(2));
            else if (Phase == 2 && health.Normalized <= 0.35f) StartCoroutine(TransitionTo(3));
        }

        private void SetCoreVisual(float s)
        {
            if (chestCore != null) chestCore.localScale = Vector3.one * s;
        }

        public override void ResetBoss()
        {
            DetachChargeComet();
            base.ResetBoss();
            Phase = 1;
            transitioning = false;
            secondSummonDone = false;
            firstSummonDone = false;
            coreOpenUntil = 0f;
            ventRoutine = null;
            if (vents != null) foreach (LavaVent v in vents) if (v != null) v.StopAll();
            SetStorm(0f);
        }

        private void DetachChargeComet()
        {
            Transform dc = transform.Find("DashComet");
            if (dc != null) FireFx.DetachDashComet(dc.gameObject, 0.8f);
        }

        private void SetStorm(float k)
        {
            float scale = Mathf.Lerp(1f, 0.22f, k);
            if (arenaLights != null && lightBase != null)
                for (int i = 0; i < arenaLights.Length; i++)
                {
                    if (arenaBraziers != null && arenaBraziers[i] != null) arenaBraziers[i].externalIntensityScale = scale;
                    if (arenaLights[i] != null) arenaLights[i].intensity = lightBase[i] * scale;
                }
            RenderSettings.ambientLight = Color.Lerp(ambientBase, new Color(0.1f, 0.04f, 0.18f), k);
        }

        private IEnumerator TransitionTo(int next)
        {
            transitioning = true;
            DetachChargeComet();
            if (brain != null) StopCoroutine(brain);
            brain = null;
            Ground();
            move = Vector3.zero;
            health.Invulnerable = true;

            if (next == 2)
            {
                HudMessages.Toast("The King slams the floor — it cracks!", 2f);
                yield return Windup(0.8f, new Color(1f, 0.3f, 0.05f), 0f);
                Act("Heavy", 1.2f, 1.4f);
                IsoCameraFollow.Shake(0.75f, 0.9f);
                AudioManager.Play(Sfx.Slam);
                AudioManager.Play(Sfx.Explosion, 0.8f);
                FireFx.Explosion(transform.position + Vector3.up * 0.6f, 2.6f, new Color(1f, 0.38f, 0.06f));
                FireFx.EnergyPillar(transform.position, 2f, 8f, FireFx.FlameMid, 0.85f);
                FireFx.ShockwaveRing(transform.position, 0.5f, 7.5f, 0.55f, FireFx.FlameCore, 0.7f);
                FireFx.ShockwaveRing(transform.position, 0.6f, 9.5f, 0.7f, FireFx.FlameEdge, 0.5f);
                Vfx.Ring(transform.position, new Color(1f, 0.45f, 0.08f), 7f, 90, 0.3f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    Vector3 geyser = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 4.8f;
                    FireFx.EnergyPillar(geyser, 0.9f, 5.5f, FireFx.FlameEdge, 0.7f);
                }
                DialogueBox.Say(Lore.Speaker.Orrin, "You think fire frightens me? I AM the forge's heart now.");
            }
            else
            {
                HudMessages.Toast("A storm gathers. The arena goes dark.", 2f);
                AudioManager.Play(Sfx.Roar);
                Color stormCol = new Color(0.68f, 0.32f, 1f);
                float t = 0f;
                float nextBolt = 0.12f;
                while (t < 1.5f)
                {
                    t += Time.deltaTime;
                    SetStorm(t / 1.5f);
                    if (t >= nextBolt)
                    {
                        nextBolt += 0.24f;
                        float ang = Random.Range(0f, Mathf.PI * 2f);
                        float dist = Random.Range(3.5f, 9.5f);
                        Vector3 strike = transform.position + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                        FireFx.LightningBolt(strike + new Vector3(Random.Range(-1.5f, 1.5f), 14f, Random.Range(-1.5f, 1.5f)), strike, stormCol, 0.36f, 0.85f, 0.28f, true);
                        IsoCameraFollow.Shake(0.32f, 0.2f);
                        AudioManager.Play(Sfx.Explosion, 0.35f);
                    }
                    yield return null;
                }
                FireFx.LightningBolt(transform.position + Vector3.up * 15f, transform.position + Vector3.up * 0.2f, new Color(0.88f, 0.65f, 1f), 0.55f, 0.95f, 0.44f, true);
                FireFx.EnergyPillar(transform.position, 2.2f, 9.5f, stormCol, 0.9f);
                FireFx.ShockwaveRing(transform.position, 0.6f, 10f, 0.65f, stormCol, 0.65f);
                FireFx.ShockwaveRing(transform.position, 0.4f, 7.5f, 0.5f, Color.white, 0.4f);
                IsoCameraFollow.Shake(0.65f, 0.55f);
                AudioManager.Play(Sfx.Explosion, 0.85f);
                if (GameSession.Data != null && !GameSession.Data.sparkParry)
                {
                    GameSession.Data.sparkParry = true;
                    GameSession.NotifyChanged();
                    AudioManager.Play(Sfx.Unlock);
                }
                DialogueBox.Play(Lore.HopeGivesParry);
                HudMessages.Hint("[R]  Spark Parry — send his storm orbs back into his core!", 5f);
            }

            yield return new WaitForSeconds(next == 2 ? 2.2f : 1.5f);
            Phase = next;
            health.Invulnerable = false;
            transitioning = false;
            if (next == 2 && vents != null) ventRoutine = StartCoroutine(VentPatterns());
            brain = StartCoroutine(Brain());
        }

        public override void Stagger(float seconds)
        {
            if (transitioning) return;
            DetachChargeComet();
            base.Stagger(seconds);
        }

        protected override void OnStaggered()
        {
            if (Phase == 3) coreOpenUntil = Mathf.Max(coreOpenUntil, Time.time + 2.5f);
        }

        private void SummonWithVfx(int count, float radius)
        {
            Color royal = new Color(0.62f, 0.32f, 1f);
            FireFx.EnergyPillar(transform.position, 1.5f, 6.5f, royal, 0.65f);
            FireFx.ShockwaveRing(transform.position, 0.4f, radius + 1.5f, 0.45f, royal, 0.48f);
            IsoCameraFollow.Shake(0.35f, 0.28f);
            AudioManager.Play(Sfx.Roar, 0.65f);
            SummonMinions(count, radius);
            if (minions != null)
            {
                foreach (EnemyBase m in minions)
                    if (m != null && m.IsAlive)
                        FireFx.EnergyPillar(m.transform.position, 0.9f, 5f, royal, 0.6f);
            }
        }

        protected override IEnumerator Brain()
        {
            if (Phase == 1 && !firstSummonDone)
            {
                firstSummonDone = true;
                yield return Windup(1f, new Color(0.6f, 0.3f, 1f), 0f);
                HudMessages.Toast("Rise, my honour guard!", 1.5f);
                SummonWithVfx(2, 4f);
            }

            while (true)
            {
                if (transitioning) yield break;
                if (ShouldPauseBrain) { move = Vector3.zero; yield return null; continue; }
                switch (Phase)
                {
                    case 1: yield return PhaseOne(); break;
                    case 2: yield return PhaseTwo(); break;
                    default: yield return PhaseThree(); break;
                }
                yield return new WaitForSeconds(Phase == 3 ? 0.6f : 0.8f);
            }
        }

        private IEnumerator PhaseOne()
        {
            if (!secondSummonDone && health.Normalized < 0.85f && AliveMinions() == 0)
            {
                secondSummonDone = true;
                yield return Windup(1f, new Color(0.6f, 0.3f, 1f), 0f);
                SummonWithVfx(2, 4f);
            }
            yield return Approach(3.5f, 3f);
            if (Random.value < 0.55f) yield return SwordSweep();
            else yield return GroundSlam(3.6f, 30f);
        }

        private IEnumerator PhaseTwo()
        {
            float r = Random.value;
            if (ToPlayer.magnitude > 7f && r < 0.5f) yield return Charge();
            else if (r < 0.5f) yield return FireRing(14, 1f);
            else
            {
                yield return Approach(3.5f, 2f, 1.2f);
                yield return SwordSweep();
            }
        }

        private IEnumerator PhaseThree()
        {
            float r = Random.value;
            if (r < 0.55f) yield return StormOrbs(3);
            else if (r < 0.8f) yield return StormNova();
            else
            {
                yield return Approach(3.5f, 1.5f, 1.2f);
                yield return SwordSweep();
            }
        }

        private IEnumerator SwordSweep()
        {
            Color edge = PhaseEdgeColor;
            Color core = PhaseCoreColor;
            Vector3 forward = transform.forward;
            TelegraphMarker.Circle(transform.position + forward * 1.8f, 3f, 0.85f);
            yield return Windup(0.85f, edge, 0.4f);
            forward = transform.forward;
            Act("Attack1", 0.9f, 1.6f);
            AudioManager.Play(Sfx.Swing);
            CombatUtil.HitPlayerInCone(transform.position, forward, 4.4f, 200f, 25f, gameObject, 10f);

            // Huge phase-colored dual crescent cleave + shockwave + phase flair.
            FireFx.SlashArc(transform.position, forward, 4.4f, 200f, 0.36f, core, edge, 0.95f);
            FireFx.SlashArc(transform.position + Vector3.up * 0.25f, forward, 3.3f, 185f, 0.28f, Color.white, core, 0.45f);
            FireFx.ShockwaveRing(transform.position + forward * 1.3f, 0.5f, 4.2f, 0.32f, edge, 0.38f);
            Vfx.Ring(transform.position + forward * 1.5f, core, 3.2f, 36, 0.22f);
            if (Phase == 2) FireFx.MuzzleFlare(transform.position + Vector3.up * 1.2f + forward * 1.2f, forward);
            else if (Phase == 3)
            {
                Vector3 left = transform.position + Quaternion.Euler(0f, -80f, 0f) * forward * 4.2f + Vector3.up * 1.1f;
                Vector3 right = transform.position + Quaternion.Euler(0f, 80f, 0f) * forward * 4.2f + Vector3.up * 1.1f;
                FireFx.LightningBolt(left, right, edge, 0.26f, 0.7f, 0.2f, false);
            }
            IsoCameraFollow.Shake(0.32f, 0.22f);
            yield return new WaitForSeconds(0.9f);
        }

        private IEnumerator GroundSlam(float radius, float damage)
        {
            Color edge = PhaseEdgeColor;
            Color core = PhaseCoreColor;
            TelegraphMarker.Circle(transform.position, radius, 1f, transform);
            yield return Windup(1f, new Color(1f, 0.25f, 0.1f), 0f);
            Act("Heavy", 1.1f, 1.6f);
            CombatUtil.HitPlayerInRadius(transform.position, radius, damage, gameObject, 12f);

            // Heavy slam detonation: energy pillar + explosion + double shockwaves + radial fissure bursts.
            FireFx.Explosion(transform.position + Vector3.up * 0.4f, radius * 0.55f, edge);
            FireFx.EnergyPillar(transform.position, 1.4f, 6.2f, edge, 0.55f);
            FireFx.ShockwaveRing(transform.position, 0.4f, radius * 1.05f, 0.4f, core, 0.65f);
            FireFx.ShockwaveRing(transform.position, 0.5f, radius * 1.35f, 0.52f, edge, 0.45f);
            Vfx.Ring(transform.position, edge, radius, 70, 0.28f);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Vector3 rim = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius * 0.85f);
                Vfx.Burst(rim + Vector3.up * 0.2f, core, 10, 6.5f, 0.2f, 0.55f, 2f);
            }
            IsoCameraFollow.Shake(0.58f, 0.4f);
            AudioManager.Play(Sfx.Slam);
            AudioManager.Play(Sfx.Explosion, 0.45f);
            yield return new WaitForSeconds(1.1f);
        }

        private IEnumerator FireRing(int count, float wind)
        {
            TelegraphMarker.Circle(transform.position, 2.2f, wind, transform);
            yield return Windup(wind, new Color(1f, 0.4f, 0.05f), 0f);
            float offset = Random.value * 360f;
            Act("Cast", 0.8f, 1.5f);

            // Furnace eruption flash as the ring of fireballs bursts outward.
            FireFx.Explosion(transform.position + Vector3.up * 0.9f, 1.85f, FireFx.FlameMid);
            FireFx.EnergyPillar(transform.position, 1.4f, 6.5f, FireFx.FlameEdge, 0.5f);
            FireFx.ShockwaveRing(transform.position, 0.5f, 5.8f, 0.45f, FireFx.FlameCore, 0.6f);
            FireFx.ShockwaveRing(transform.position, 0.6f, 7.2f, 0.55f, FireFx.FlameEdge, 0.38f);
            Vfx.Ring(transform.position + Vector3.up * 0.8f, FireFx.FlameCore, 4f, 56, 0.24f);
            IsoCameraFollow.Shake(0.42f, 0.28f);

            for (int i = 0; i < count; i++)
            {
                float a = (offset + i * 360f / count) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Projectile.Spawn(Projectile.Style.EnemyFire, transform.position + Vector3.up * 1.2f + dir * 1.2f, dir, gameObject, 18f, 7f);
            }
            AudioManager.Play(Sfx.Fireball);
            AudioManager.Play(Sfx.Explosion, 0.4f);
            yield return new WaitForSeconds(1f);
        }

        private IEnumerator Charge()
        {
            Vector3 dir = ToPlayer.sqrMagnitude > 0.001f ? ToPlayer.normalized : transform.forward;
            Face(dir, 100f);
            TelegraphMarker.Line(transform.position, dir, 11f, 2.4f, 1f);
            yield return Windup(1f, new Color(1f, 0.35f, 0.05f), 0f);

            // Blazing furnace charge: comet ribbons, ground fire trace, and impact crash.
            GameObject comet = FireFx.AttachDashComet(transform, 1f, 1.55f);
            FireFx.MuzzleFlare(transform.position + Vector3.up * 1.1f, dir);
            FireFx.ShockwaveRing(transform.position, 0.5f, 3.6f, 0.34f, FireFx.FlameCore, 0.52f);
            FireFx.SpawnDashTrace(transform.position, dir, 1.8f, 1f, 1.45f);
            IsoCameraFollow.Shake(0.32f, 0.22f);

            float t = 0f;
            float nextRing = 0.08f;
            Vector3 lastTrace = transform.position;
            bool hit = false;
            bool crashed = false;
            AudioManager.Play(Sfx.Dash);
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                move = dir * 17f;
                Vfx.Burst(transform.position + Vector3.up * 0.9f - dir * 0.6f, FireFx.FlameMid, 6, 4.5f, 0.24f, 0.45f, 1f);
                if ((transform.position - lastTrace).sqrMagnitude >= 1.25f * 1.25f)
                {
                    lastTrace = transform.position;
                    FireFx.SpawnDashTrace(lastTrace, dir, 1.8f, 1f, 1.4f);
                }
                if (t >= nextRing)
                {
                    nextRing += 0.12f;
                    FireFx.ShockwaveRing(transform.position, 0.5f, 2.5f, 0.26f, FireFx.FlameEdge, 0.35f);
                }
                if (!hit) hit = CombatUtil.HitPlayerInRadius(transform.position + dir, 1.6f, 26f, gameObject, 14f);
                if ((controller.collisionFlags & CollisionFlags.Sides) != 0 && t > 0.1f) { crashed = true; break; }
                yield return null;
            }
            move = Vector3.zero;
            FireFx.SpawnDashTrace(transform.position, dir, 1.8f, 1f, 1.5f);
            FireFx.DetachDashComet(comet, 1f);
            FireFx.Explosion(transform.position + Vector3.up * 0.7f, crashed ? 1.9f : 1.25f, FireFx.FlameMid);
            FireFx.ShockwaveRing(transform.position, 0.5f, crashed ? 4.8f : 3.2f, 0.4f, FireFx.FlameCore, 0.55f);
            IsoCameraFollow.Shake(crashed ? 0.5f : 0.28f, crashed ? 0.32f : 0.18f);
            if (crashed) AudioManager.Play(Sfx.Slam, 0.8f);
            yield return new WaitForSeconds(1.2f);
        }

        private IEnumerator StormOrbs(int count)
        {
            Color stormCol = new Color(0.72f, 0.35f, 1f);
            yield return Windup(0.8f, stormCol, 0.5f);
            for (int i = 0; i < count; i++)
            {
                Vector3 toP = ToPlayer.sqrMagnitude > 0.001f ? ToPlayer.normalized : transform.forward;
                Vector3 dir = Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * 25f, 0f) * toP;
                Act("Cast", 0.4f, 2f);
                Vector3 spawnPos = transform.position + Vector3.up * 1.5f + dir * 1.5f;
                FireFx.LightningBolt(spawnPos + new Vector3(Random.Range(-0.8f, 0.8f), 11f, Random.Range(-0.8f, 0.8f)), spawnPos, stormCol, 0.25f, 0.6f, 0.2f, false);
                FireFx.ShockwaveRing(transform.position, 0.4f, 3.2f, 0.28f, stormCol, 0.35f);
                Vfx.Burst(spawnPos, new Color(0.9f, 0.75f, 1f), 18, 6f, 0.18f, 0.4f);
                IsoCameraFollow.Shake(0.2f, 0.14f);
                Projectile.Spawn(Projectile.Style.StormOrb, spawnPos, dir, gameObject, 20f, 6.5f);
                AudioManager.Play(Sfx.Fireball, 0.6f);
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(1.2f);
        }

        private IEnumerator StormNova()
        {
            Color stormCol = new Color(0.72f, 0.36f, 1f);
            Color coreGold = new Color(1f, 0.9f, 0.52f);
            HudMessages.Toast("He draws in the storm...", 1.2f);
            TelegraphMarker.Circle(transform.position, 6.5f, 1.6f, transform);

            // Dramatic windup with gathering sky lightning strikes around the perimeter.
            move = Vector3.zero;
            Act("Windup", 1.6f, 1f);
            AudioManager.Play(Sfx.Telegraph, 0.65f, 0.1f);
            float wt = 0f;
            float nextPreBolt = 0.25f;
            float nextInRing = 0.3f;
            while (wt < 1.6f)
            {
                wt += Time.deltaTime;
                if (flash != null) flash.SetTint(stormCol, Mathf.Clamp01(wt / 1.6f) * 0.9f);
                if (wt >= nextPreBolt)
                {
                    nextPreBolt += 0.32f;
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 edgePt = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(2.8f, 6.2f);
                    FireFx.LightningBolt(edgePt + new Vector3(Random.Range(-1f, 1f), 13f, Random.Range(-1f, 1f)), edgePt, stormCol, 0.28f, 0.75f, 0.22f, true);
                    IsoCameraFollow.Shake(0.18f, 0.14f);
                }
                if (wt >= nextInRing)
                {
                    nextInRing += 0.35f;
                    FireFx.ShockwaveRing(transform.position, 6.2f, 0.6f, 0.34f, new Color(0.85f, 0.65f, 1f), 0.3f);
                }
                yield return null;
            }
            if (flash != null) flash.SetTint(Color.white, 0f);

            Act("Nova", 1f, 1.4f);
            CombatUtil.HitPlayerInRadius(transform.position, 6.5f, 40f, gameObject, 16f, DamageKind.Explosion);

            // Cataclysmic storm detonation: central + 6 radial lightning bolts, pillar, explosion, triple shockwaves!
            FireFx.LightningBolt(transform.position + Vector3.up * 16f, transform.position + Vector3.up * 0.2f, Color.white, 0.55f, 1f, 0.48f, true);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.25f;
                Vector3 end = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 6.5f;
                FireFx.LightningBolt(transform.position + Vector3.up * 1.8f, end + Vector3.up * 0.2f, stormCol, 0.42f, 0.75f, 0.28f, true);
            }
            FireFx.Explosion(transform.position + Vector3.up * 0.8f, 2.8f, stormCol);
            FireFx.EnergyPillar(transform.position, 2.2f, 10f, stormCol, 0.85f);
            FireFx.ShockwaveRing(transform.position, 0.5f, 6.8f, 0.48f, Color.white, 0.75f);
            FireFx.ShockwaveRing(transform.position, 0.6f, 8.2f, 0.62f, stormCol, 0.55f);
            FireFx.ShockwaveRing(transform.position, 0.3f, 5.2f, 0.42f, coreGold, 0.45f);
            Vfx.Ring(transform.position, stormCol, 6.5f, 96, 0.35f);
            IsoCameraFollow.Shake(0.75f, 0.55f);
            AudioManager.Play(Sfx.Explosion);
            AudioManager.Play(Sfx.Slam, 0.7f);

            // Core cracks open with golden radiance.
            coreOpenUntil = Time.time + 3.5f;
            FireFx.EnergyPillar(transform.position, 1.1f, 5.5f, coreGold, 0.75f);
            HudMessages.Toast("His core is open!", 1.5f);
            AudioManager.Play(Sfx.Shard, 0.5f);
            yield return new WaitForSeconds(3f);
        }

        private IEnumerator VentPatterns()
        {
            int pattern = 0;
            while (Engaged && !Defeated)
            {
                if (!transitioning && !ShouldPauseBrain && vents.Length > 0)
                {
                    Vector3 c = arenaCenter != null ? arenaCenter.position : transform.position;
                    for (int i = 0; i < vents.Length; i++)
                    {
                        LavaVent v = vents[i];
                        if (v == null) continue;
                        float d = CombatUtil.Flat(v.transform.position - c).magnitude;
                        switch (pattern % 3)
                        {
                            case 0: v.Erupt(d * 0.12f); break;
                            case 1: if (i % 2 == 0) v.Erupt(0f); break;
                            default: v.Erupt((vents.Length - i) * 0.05f); break;
                        }
                    }
                    pattern++;
                }
                yield return new WaitForSeconds(Phase >= 3 ? 9f : 6f);
            }
        }

        protected override void OnDeathStarted()
        {
            DetachChargeComet();
            if (vents != null) foreach (LavaVent v in vents) if (v != null) v.StopAll();
        }

        protected override void OnDeathFinished()
        {
            if (vents != null) foreach (LavaVent v in vents) if (v != null) v.StopAll();
            if (crown != null) crown.gameObject.SetActive(false);
            Color gold = new Color(1f, 0.85f, 0.4f);
            FireFx.Explosion(transform.position + Vector3.up * 1.5f, 2.8f, gold);
            FireFx.EnergyPillar(transform.position, 2.2f, 11f, gold, 1f);
            FireFx.ShockwaveRing(transform.position, 0.5f, 9.5f, 0.7f, gold, 0.7f);
            FireFx.ShockwaveRing(transform.position, 0.6f, 11f, 0.85f, new Color(0.72f, 0.4f, 1f), 0.45f);
            Vfx.Burst(transform.position + Vector3.up * 4f, gold, 80, 9f, 0.32f, 1.5f);
            if (visual != null && anim == null) visual.localRotation = Quaternion.Euler(25f, 0f, 0f);
            SetStorm(0f);
        }
    }
}
