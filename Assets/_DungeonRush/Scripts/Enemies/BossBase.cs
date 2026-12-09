using System;
using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Player;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// Shared boss plumbing: health bar hookup, engage/reset on death, stagger, movement and the
    /// attack "brain" (a coroutine loop, which reads much like the boss design table).
    /// Boss rules from the plan: every attack winds up for at least 0.5 s with a sound and a glow.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public abstract class BossBase : MonoBehaviour, IStaggerable
    {
        public static BossBase Active { get; private set; }

        public string bossName = "Boss";
        public string defeatedFlag = "boss";
        public float maxHealth = 600f;
        public float moveSpeed = 3f;
        public float turnSpeed = 240f;
        public int emberReward = 150;
        public Transform visual;
        public EnemyBase[] minions;
        [Tooltip("Animator state played when the boss is revealed in its intro cutscene.")]
        public string introAnimation = "Roar";

        public Health Health => health;
        public bool Engaged { get; private set; }
        public bool Defeated { get; private set; }
        public virtual string PhaseLabel => "";
        public event Action OnDefeated;

        protected CharacterController controller;
        protected Health health;
        protected DamageFlash flash;
        protected CharacterAnimator anim;
        protected Vector3 move;
        protected Vector3 knockback;
        protected float verticalVelocity;
        protected Coroutine brain;
        protected Vector3 spawnPosition;
        protected Quaternion spawnRotation;
        protected Vector3 visualRest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active = null;

        protected virtual void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            health.team = Team.Enemy;
            health.SetMax(maxHealth, true);
            health.DamageScale = ScaleDamage;
            health.Damaged += OnDamaged;
            health.Died += HandleDeath;
            health.Blocked += OnBlocked;
            TryGetComponent(out flash);
            anim = GetComponentInChildren<CharacterAnimator>();
            if (anim != null && !anim.Animates) anim = null;
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            if (visual != null) visualRest = visual.localPosition;
            if (minions != null) foreach (EnemyBase m in minions) if (m != null) m.managedExternally = true;
        }

        protected virtual void Start()
        {
            foreach (EnemyBase m in minions ?? Array.Empty<EnemyBase>()) if (m != null) m.Despawn();
            if (Systems.GameSession.HasFlag(defeatedFlag))
            {
                Defeated = true;
                gameObject.SetActive(false);
            }
        }

        protected virtual void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        public void Engage()
        {
            if (Engaged || Defeated) return;
            Engaged = true;
            Active = this;
            AudioManager.PlayMusic(Music.Boss);
            AudioManager.Play(Sfx.Roar);
            IsoCameraFollow.Shake(0.3f, 0.6f);
            brain = StartCoroutine(Brain());
        }

        /// <summary>Intro cutscene: face Kael and play the taunt animation.</summary>
        public void IntroTaunt()
        {
            PlayerController p = PlayerController.Instance;
            if (p != null)
            {
                Vector3 to = p.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            }
            if (anim != null) anim.Action(introAnimation, 1.6f, 1f);
        }

        public virtual void ResetBoss()
        {
            if (Defeated) return;
            StopAllCoroutines();
            brain = null;
            Engaged = false;
            if (Active == this) Active = null;
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            controller.enabled = true;
            move = knockback = Vector3.zero;
            health.Revive();
            health.SetMax(maxHealth, true);
            health.Invulnerable = false;
            if (flash != null) flash.SetTint(Color.white, 0f);
            if (anim != null) anim.Revive();
            foreach (EnemyBase m in minions ?? Array.Empty<EnemyBase>()) if (m != null) m.Despawn();
        }

        protected abstract IEnumerator Brain();

        protected virtual float ScaleDamage(DamageInfo info) => 1f;

        protected virtual void OnDamaged(DamageInfo info)
        {
            if (flash != null) flash.Flash(Color.white, 0.07f);
            knockback += info.Direction.normalized * info.Knockback * 0.1f;
        }

        protected virtual void OnBlocked(DamageInfo info)
        {
            AudioManager.Play(Sfx.Block, 0.6f);
            Vfx.Burst(transform.position + Vector3.up * 2f, new Color(0.8f, 0.8f, 1f), 8, 4f, 0.12f);
        }

        public virtual void Stagger(float seconds)
        {
            if (!Engaged || Defeated || health.IsDead) return;
            if (brain != null) StopCoroutine(brain);
            brain = StartCoroutine(StaggerThenResume(seconds * 0.6f));
        }

        /// <summary>Safety net when an attack (e.g. a leap) is interrupted mid-air.</summary>
        protected void Ground()
        {
            if (controller.enabled) return;
            Vector3 p = transform.position;
            p.y = spawnPosition.y;
            transform.position = p;
            controller.enabled = true;
        }

        private IEnumerator StaggerThenResume(float seconds)
        {
            Ground();
            move = Vector3.zero;
            if (flash != null) flash.SetTint(new Color(1f, 1f, 0.6f), 0.5f);
            Act("Hit", seconds, 1f);
            OnStaggered();
            yield return new WaitForSeconds(seconds);
            if (flash != null) flash.SetTint(Color.white, 0f);
            brain = StartCoroutine(Brain());
        }

        protected virtual void OnStaggered() { }

        private void HandleDeath()
        {
            Defeated = true;
            Engaged = false;
            StopAllCoroutines();
            OnDeathStarted();
            Ground();
            if (flash != null) flash.SetTint(Color.white, 0f);
            if (anim != null) anim.Death();
            foreach (EnemyBase m in minions ?? Array.Empty<EnemyBase>())
                if (m != null && m.IsAlive) m.Health.Kill();
            Systems.GameSession.SetFlag(defeatedFlag);
            PlayerController p = PlayerController.Instance;
            if (p != null) World.EmberPickup.SpawnBurst(transform.position + Vector3.up * 2f, emberReward, 0f, 2f);
            AudioManager.Play(Sfx.Roar);
            IsoCameraFollow.Shake(0.5f, 1.2f);
            TimeControl.SlowMotion(0.25f, 1.5f);
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            for (int i = 0; i < 12; i++)
            {
                Vfx.Burst(transform.position + Vector3.up * UnityEngine.Random.Range(0.5f, 3f) + UnityEngine.Random.insideUnitSphere,
                    new Color(1f, 0.6f, 0.2f), 20, 6f, 0.25f, 1f);
                yield return new WaitForSeconds(0.12f);
            }
            if (Active == this) Active = null;
            OnDefeated?.Invoke();
            OnDeathFinished();
        }

        protected virtual void OnDeathStarted() { }

        protected virtual void OnDeathFinished()
        {
            if (anim != null) return;
            gameObject.SetActive(false);
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            verticalVelocity = controller.isGrounded ? -2f : verticalVelocity - 30f * dt;
            knockback = Vector3.Lerp(knockback, Vector3.zero, 6f * dt);
            if (controller.enabled && !Defeated) controller.Move((move + knockback + Vector3.up * verticalVelocity) * dt);
            if (anim != null && !Defeated) anim.Locomotion(new Vector3(move.x, 0f, move.z).magnitude, Engaged);
            if (visual != null && !Defeated && anim == null)
            {
                float speed = new Vector3(move.x, 0f, move.z).magnitude;
                visual.localPosition = visualRest + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * (2f + speed))) * 0.08f;
            }
        }

        protected PlayerController Player => PlayerController.Instance;
        protected bool ShouldPauseBrain => Player == null || Player.IsDead || PlayerInputReader.Blocked;

        protected Vector3 ToPlayer
        {
            get
            {
                if (Player == null) return transform.forward;
                Vector3 d = Player.transform.position - transform.position;
                d.y = 0f;
                return d;
            }
        }

        protected void Face(Vector3 dir, float multiplier = 1f)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * multiplier * Time.deltaTime);
        }

        /// <summary>Walk at the player until within 'range' or 'maxTime' passes.</summary>
        protected IEnumerator Approach(float range, float maxTime, float speedMultiplier = 1f)
        {
            float t = 0f;
            while (t < maxTime)
            {
                if (ShouldPauseBrain) { move = Vector3.zero; yield return null; continue; }
                Vector3 to = ToPlayer;
                if (to.magnitude <= range) break;
                Face(to);
                move = to.normalized * moveSpeed * speedMultiplier;
                t += Time.deltaTime;
                yield return null;
            }
            move = Vector3.zero;
        }

        /// <summary>The wind-up: glow, sound, optional slow tracking of the player.</summary>
        protected IEnumerator Windup(float seconds, Color glow, float trackFactor = 0.3f)
        {
            move = Vector3.zero;
            Act("Windup", seconds, 1f);
            AudioManager.Play(Sfx.Telegraph, 0.5f, 0.1f);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (trackFactor > 0f) Face(ToPlayer, trackFactor);
                if (flash != null) flash.SetTint(glow, Mathf.Clamp01(t / seconds) * 0.85f);
                yield return null;
            }
            if (flash != null) flash.SetTint(Color.white, 0f);
        }

        /// <summary>Play a named animation state on the boss model, if it has one.</summary>
        protected void Act(string state, float hold, float speed = 1f)
        {
            if (anim != null) anim.Action(state, hold, speed);
        }

        protected void SummonMinions(int count, float radius)
        {
            if (minions == null) return;
            int spawned = 0;
            foreach (EnemyBase m in minions)
            {
                if (spawned >= count) break;
                if (m == null || m.IsAlive) continue;
                float a = (spawned / (float)count) * Mathf.PI * 2f + UnityEngine.Random.value;
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                m.SpawnAt(pos);
                spawned++;
            }
        }

        protected int AliveMinions()
        {
            int n = 0;
            if (minions != null) foreach (EnemyBase m in minions) if (m != null && m.IsAlive) n++;
            return n;
        }
    }
}
