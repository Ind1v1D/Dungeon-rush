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
        private Color ambientBase;
        private Coroutine ventRoutine;

        protected override void Awake()
        {
            base.Awake();
            if (arenaLights != null)
            {
                lightBase = new float[arenaLights.Length];
                for (int i = 0; i < arenaLights.Length; i++) if (arenaLights[i] != null) lightBase[i] = arenaLights[i].intensity;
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
                // Sent back into the core: big damage, he reels, the core cracks open.
                coreOpenUntil = Time.time + 3.5f;
                HudMessages.Toast("The storm turns on its master!", 1.5f);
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

        private void SetStorm(float k)
        {
            if (arenaLights != null && lightBase != null)
                for (int i = 0; i < arenaLights.Length; i++)
                    if (arenaLights[i] != null) arenaLights[i].intensity = Mathf.Lerp(lightBase[i], lightBase[i] * 0.25f, k);
            RenderSettings.ambientLight = Color.Lerp(ambientBase, new Color(0.12f, 0.05f, 0.2f), k);
        }

        // ---------------------------------------------------------------- phases

        private IEnumerator TransitionTo(int next)
        {
            transitioning = true;
            if (brain != null) StopCoroutine(brain);
            brain = null;
            Ground();
            move = Vector3.zero;
            health.Invulnerable = true;

            if (next == 2)
            {
                HudMessages.Toast("The King slams the floor — it cracks!", 2f);
                yield return Windup(0.8f, new Color(1f, 0.3f, 0.05f), 0f);
                IsoCameraFollow.Shake(0.6f, 0.8f);
                AudioManager.Play(Sfx.Slam);
                Vfx.Ring(transform.position, new Color(1f, 0.4f, 0.05f), 6f, 70);
                DialogueBox.Say(Lore.Speaker.Orrin, "You think fire frightens me? I AM the forge's heart now.");
            }
            else
            {
                HudMessages.Toast("A storm gathers. The arena goes dark.", 2f);
                AudioManager.Play(Sfx.Roar);
                float t = 0f;
                while (t < 1.5f) { t += Time.deltaTime; SetStorm(t / 1.5f); yield return null; }
                if (GameSession.Data != null && !GameSession.Data.sparkParry)
                {
                    GameSession.Data.sparkParry = true;
                    GameSession.NotifyChanged();
                    AudioManager.Play(Sfx.Unlock);
                }
                DialogueBox.Play(Lore.HopeGivesParry);
                HudMessages.Hint("[R]  Spark Parry — send his storm orbs back into his core!", 5f);
            }

            yield return new WaitForSeconds(next == 2 ? 2.2f : 1.5f);   // ~3 s of safety in total
            Phase = next;
            health.Invulnerable = false;
            transitioning = false;
            if (next == 2 && vents != null) ventRoutine = StartCoroutine(VentPatterns());
            brain = StartCoroutine(Brain());
        }

        public override void Stagger(float seconds)
        {
            if (transitioning) return;
            base.Stagger(seconds);
        }

        protected override void OnStaggered()
        {
            if (Phase == 3) coreOpenUntil = Mathf.Max(coreOpenUntil, Time.time + 2.5f);
        }

        protected override IEnumerator Brain()
        {
            if (Phase == 1 && !firstSummonDone)
            {
                firstSummonDone = true;
                yield return Windup(1f, new Color(0.6f, 0.3f, 1f), 0f);
                HudMessages.Toast("Rise, my honour guard!", 1.5f);
                SummonMinions(2, 4f);
            }

            while (true)
            {
                if (transitioning) yield break;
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
                SummonMinions(2, 4f);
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

        // ---------------------------------------------------------------- moves

        private IEnumerator SwordSweep()
        {
            Vector3 forward = transform.forward;
            TelegraphMarker.Circle(transform.position + forward * 1.8f, 3f, 0.85f);
            yield return Windup(0.85f, new Color(1f, 0.3f, 0.1f), 0.4f);
            forward = transform.forward;
            Act("Attack1", 0.9f, 1.6f);
            AudioManager.Play(Sfx.Swing);
            CombatUtil.HitPlayerInCone(transform.position, forward, 4.4f, 200f, 25f, gameObject, 10f);
            Vfx.Ring(transform.position + forward * 1.5f, new Color(0.9f, 0.8f, 1f), 2f, 20);
            yield return new WaitForSeconds(0.9f);
        }

        private IEnumerator GroundSlam(float radius, float damage)
        {
            TelegraphMarker.Circle(transform.position, radius, 1f, transform);
            yield return Windup(1f, new Color(1f, 0.2f, 0.05f), 0f);
            Act("Heavy", 1.1f, 1.6f);
            CombatUtil.HitPlayerInRadius(transform.position, radius, damage, gameObject, 12f);
            Vfx.Ring(transform.position, new Color(0.8f, 0.6f, 1f), radius, 50);
            IsoCameraFollow.Shake(0.45f, 0.3f);
            AudioManager.Play(Sfx.Slam);
            yield return new WaitForSeconds(1.1f);
        }

        private IEnumerator FireRing(int count, float wind)
        {
            TelegraphMarker.Circle(transform.position, 1.5f, wind, transform);
            yield return Windup(wind, new Color(1f, 0.4f, 0.05f), 0f);
            float offset = Random.value * 360f;
            Act("Cast", 0.8f, 1.5f);
            for (int i = 0; i < count; i++)
            {
                float a = (offset + i * 360f / count) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Projectile.Spawn(Projectile.Style.EnemyFire, transform.position + Vector3.up * 1.2f + dir * 1.2f, dir, gameObject, 18f, 7f);
            }
            AudioManager.Play(Sfx.Fireball);
            yield return new WaitForSeconds(1f);
        }

        private IEnumerator Charge()
        {
            Vector3 dir = ToPlayer.normalized;
            Face(dir, 100f);
            TelegraphMarker.Line(transform.position, dir, 11f, 2.4f, 1f);
            yield return Windup(1f, new Color(1f, 0.35f, 0.05f), 0f);
            float t = 0f;
            bool hit = false;
            AudioManager.Play(Sfx.Dash);
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                move = dir * 17f;
                Vfx.Puff(transform.position + Vector3.up, new Color(1f, 0.4f, 0.1f), 0.4f);
                if (!hit) hit = CombatUtil.HitPlayerInRadius(transform.position + dir, 1.6f, 26f, gameObject, 14f);
                if ((controller.collisionFlags & CollisionFlags.Sides) != 0 && t > 0.1f) break;
                yield return null;
            }
            move = Vector3.zero;
            yield return new WaitForSeconds(1.2f);
        }

        private IEnumerator StormOrbs(int count)
        {
            yield return Windup(0.8f, new Color(0.6f, 0.3f, 1f), 0.5f);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * 25f, 0f) * ToPlayer.normalized;
                Act("Cast", 0.4f, 2f);
                Projectile.Spawn(Projectile.Style.StormOrb, transform.position + Vector3.up * 1.5f + dir * 1.5f, dir, gameObject, 20f, 6.5f);
                AudioManager.Play(Sfx.Fireball, 0.6f);
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(1.2f);
        }

        private IEnumerator StormNova()
        {
            HudMessages.Toast("He draws in the storm...", 1.2f);
            TelegraphMarker.Circle(transform.position, 6.5f, 1.6f, transform);
            yield return Windup(1.6f, new Color(0.7f, 0.4f, 1f), 0f);
            Act("Nova", 1f, 1.4f);
            CombatUtil.HitPlayerInRadius(transform.position, 6.5f, 40f, gameObject, 16f, DamageKind.Explosion);
            Vfx.Ring(transform.position, new Color(0.7f, 0.4f, 1f), 6.5f, 80, 0.35f);
            IsoCameraFollow.Shake(0.6f, 0.4f);
            AudioManager.Play(Sfx.Explosion);
            // The big attack leaves him spent: core open.
            coreOpenUntil = Time.time + 3.5f;
            HudMessages.Toast("His core is open!", 1.5f);
            AudioManager.Play(Sfx.Shard, 0.5f);
            yield return new WaitForSeconds(3f);
        }

        private IEnumerator VentPatterns()
        {
            int pattern = 0;
            while (Engaged && !Defeated)
            {
                if (!transitioning && vents.Length > 0)
                {
                    Vector3 c = arenaCenter != null ? arenaCenter.position : transform.position;
                    for (int i = 0; i < vents.Length; i++)
                    {
                        LavaVent v = vents[i];
                        if (v == null) continue;
                        float d = CombatUtil.Flat(v.transform.position - c).magnitude;
                        switch (pattern % 3)
                        {
                            case 0: v.Erupt(d * 0.12f); break;                       // ripple outward
                            case 1: if (i % 2 == 0) v.Erupt(0f); break;              // checkerboard
                            default: v.Erupt((vents.Length - i) * 0.05f); break;     // sweep across
                        }
                    }
                    pattern++;
                }
                yield return new WaitForSeconds(Phase >= 3 ? 9f : 6f);
            }
        }

        protected override void OnDeathFinished()
        {
            if (vents != null) foreach (LavaVent v in vents) if (v != null) v.StopAll();
            if (crown != null) crown.gameObject.SetActive(false);
            Vfx.Burst(transform.position + Vector3.up * 4f, new Color(1f, 0.85f, 0.4f), 60, 8f, 0.3f, 1.4f);
            // He kneels instead of vanishing: the ending cutscene needs him.
            if (visual != null && anim == null) visual.localRotation = Quaternion.Euler(25f, 0f, 0f);
            SetStorm(0f);
        }
    }
}
