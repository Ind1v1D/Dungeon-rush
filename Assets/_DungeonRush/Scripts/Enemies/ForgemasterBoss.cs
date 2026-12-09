using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// The Forgemaster (Act II mini-boss). A giant smith in red-hot armour that shrugs off most damage.
    /// Every ~20 s he overheats and stands still, glowing white: that's the window to hit him.
    /// Shooting one of the bellows on the walls with an arrow quenches him early.
    /// Moves: hammer slam (leaves lava), spinning sweep, leap slam at range, calls Cinder Imps.
    /// </summary>
    public class ForgemasterBoss : BossBase, ITriggerable
    {
        public float heatPeriod = 20f;
        public float vulnerableTime = 5f;
        public float bellowsCooldown = 12f;

        public float Heat01 { get; private set; }
        public bool Vulnerable { get; private set; }
        public override string PhaseLabel => Vulnerable ? "OVERHEATED — STRIKE!" : $"Heat {Mathf.RoundToInt(Heat01 * 100f)}%";

        private float lastBellows = -100f;
        private float lastSummon;
        private bool hinted;
        private Coroutine vulnerableRoutine;

        protected override float ScaleDamage(DamageInfo info) => Vulnerable ? 1.5f : 0.3f;

        protected override void Update()
        {
            base.Update();
            if (Time.deltaTime <= 0f || !Engaged || Defeated || ShouldPauseBrain) return;
            if (!Vulnerable)
            {
                Heat01 += Time.deltaTime / heatPeriod;
                if (Heat01 >= 1f) StartVulnerable(vulnerableTime, "He's overheated! Strike now!");
                if (Random.value < Heat01 * 0.3f) Vfx.Puff(transform.position + Vector3.up * 3f, new Color(1f, 0.4f, 0.1f), 0.3f);
            }
        }

        /// <summary>An arrow hit one of the bellows.</summary>
        public void Trigger()
        {
            if (!Engaged || Defeated || Vulnerable) return;
            if (Time.time - lastBellows < bellowsCooldown)
            {
                HudMessages.Toast("The bellows are still refilling.", 1.2f);
                return;
            }
            lastBellows = Time.time;
            AudioManager.Play(Sfx.Steam);
            StartVulnerable(vulnerableTime * 0.7f, "The blast of air quenches him! Strike!");
        }

        private void StartVulnerable(float seconds, string message)
        {
            if (vulnerableRoutine != null) StopCoroutine(vulnerableRoutine);
            vulnerableRoutine = StartCoroutine(VulnerableRoutine(seconds, message));
        }

        private IEnumerator VulnerableRoutine(float seconds, string message)
        {
            if (brain != null) StopCoroutine(brain);
            brain = null;
            Ground();
            Vulnerable = true;
            move = Vector3.zero;
            HudMessages.Toast(message, 2f);
            if (!hinted) { hinted = true; HudMessages.Hint("Overheated: he takes 5x damage for a few seconds.", 3f); }
            AudioManager.Play(Sfx.Steam);
            Act("Stunned", seconds, 0.8f);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (flash != null) flash.SetTint(new Color(1f, 0.95f, 0.8f), 0.6f + Mathf.Sin(t * 12f) * 0.2f);
                if (Random.value < 0.5f) Vfx.Puff(transform.position + Vector3.up * Random.Range(1f, 3.5f) + Random.insideUnitSphere, new Color(0.8f, 0.8f, 0.8f), 0.5f, 0.8f);
                yield return null;
            }
            if (flash != null) flash.SetTint(Color.white, 0f);
            Vulnerable = false;
            Heat01 = 0f;
            vulnerableRoutine = null;
            if (Engaged && !Defeated) brain = StartCoroutine(Brain());
        }

        public override void Stagger(float seconds)
        {
            if (Vulnerable) return;
            base.Stagger(seconds);
        }

        public override void ResetBoss()
        {
            base.ResetBoss();
            Vulnerable = false;
            Heat01 = 0f;
            vulnerableRoutine = null;
        }

        protected override IEnumerator Brain()
        {
            lastSummon = Time.time;
            while (true)
            {
                if (ShouldPauseBrain) { move = Vector3.zero; yield return null; continue; }
                bool enraged = health.Normalized < 0.5f;
                float speedUp = enraged ? 0.8f : 1f;
                float dist = ToPlayer.magnitude;

                if (Time.time - lastSummon > 15f && AliveMinions() < 2)
                {
                    lastSummon = Time.time;
                    yield return Windup(1f, new Color(1f, 0.5f, 0.1f), 0f);
                    AudioManager.Play(Sfx.Roar, 0.8f);
                    Act("Roar", 1f, 1f);
                    HudMessages.Toast("The Forgemaster calls his imps!", 1.5f);
                    SummonMinions(3, 3.5f);
                    yield return new WaitForSeconds(0.8f);
                }
                else if (dist > 8f)
                {
                    yield return LeapSlam(speedUp);
                }
                else
                {
                    yield return Approach(3.2f, 2.5f);
                    if (Random.value < 0.6f) yield return HammerSlam(speedUp);
                    else yield return Sweep(speedUp);
                }
                yield return new WaitForSeconds(enraged ? 0.5f : 0.9f);
            }
        }

        private IEnumerator HammerSlam(float speedUp)
        {
            Vector3 center = transform.position + transform.forward * 2.4f;
            float wind = 0.9f * speedUp;
            TelegraphMarker.Circle(center, 2.6f, wind);
            yield return Windup(wind, new Color(1f, 0.3f, 0.05f), 0f);
            Act("Heavy", 1.1f, 1.6f);
            CombatUtil.HitPlayerInRadius(center, 2.6f, 28f, gameObject, 10f);
            HazardZone.SpawnPuddle(center, 1.5f, 7f, 10f);
            Vfx.Ring(center, new Color(1f, 0.45f, 0.1f), 2.6f, 40);
            IsoCameraFollow.Shake(0.45f, 0.25f);
            AudioManager.Play(Sfx.Slam);
            AudioManager.Play(Sfx.Hammer, 0.7f);
            yield return new WaitForSeconds(1.1f);
        }

        private IEnumerator Sweep(float speedUp)
        {
            float wind = 1.0f * speedUp;
            TelegraphMarker.Circle(transform.position, 3.6f, wind, transform);
            yield return Windup(wind, new Color(1f, 0.6f, 0.1f), 0f);
            float t = 0f;
            bool hit = false;
            AudioManager.Play(Sfx.Swing);
            Act("Spin", 0.9f, 1.5f);
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                transform.Rotate(0f, 900f * Time.deltaTime, 0f);
                if (!hit) hit = CombatUtil.HitPlayerInRadius(transform.position, 3.6f, 22f, gameObject, 12f);
                yield return null;
            }
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator LeapSlam(float speedUp)
        {
            if (Player == null) yield break;
            Vector3 target = Player.transform.position;
            float wind = 1.1f * speedUp;
            TelegraphMarker.Circle(target, 3f, wind + 0.5f);
            yield return Windup(wind, new Color(1f, 0.3f, 0.05f));
            Vector3 start = transform.position;
            float t = 0f;
            Act("Jump", 1.2f, 1.4f);
            controller.enabled = false;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                float k = t / 0.5f;
                Vector3 p = Vector3.Lerp(start, target, k);
                p.y = start.y + Mathf.Sin(k * Mathf.PI) * 4f;
                transform.position = p;
                yield return null;
            }
            transform.position = new Vector3(target.x, start.y, target.z);
            controller.enabled = true;
            CombatUtil.HitPlayerInRadius(target, 3f, 30f, gameObject, 12f);
            Vfx.Ring(target, new Color(1f, 0.45f, 0.1f), 3f, 48);
            IsoCameraFollow.Shake(0.5f, 0.3f);
            AudioManager.Play(Sfx.Slam);
            yield return new WaitForSeconds(1.2f);
        }
    }
}
