using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Player;

namespace DungeonRush.Enemies
{
    /// <summary>
    /// One state machine for every regular enemy:
    /// Idle -> Chase -> Telegraph -> Attack -> Recover -> Chase, plus Hurt and Dead.
    /// The Hollow Shade uses it as-is; the other six enemies override a few virtual hooks
    /// (how they attack, what they block, what happens when they die).
    /// Movement is direct steering with simple whisker avoidance (rooms are open greybox spaces).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public class EnemyBase : MonoBehaviour, IStaggerable
    {
        public enum State { Idle, Chase, Telegraph, Attack, Recover, Hurt, Dead }

        /// <summary>Every enemy in the scene, alive or dead (dead ones are just deactivated).</summary>
        public static readonly List<EnemyBase> All = new List<EnemyBase>();

        public EnemyData data;
        [Tooltip("Set by ArenaEncounter / bosses: they manage this enemy's reset instead of the GameManager.")]
        public bool managedExternally;
        [Tooltip("Optional child that bobs/leans; defaults to the first child.")]
        public Transform visual;

        public State CurrentState { get; protected set; } = State.Idle;
        public Health Health => health;
        public bool IsAlive => !health.IsDead && gameObject.activeInHierarchy;
        public event Action<EnemyBase> Killed;

        protected CharacterController controller;
        protected Health health;
        protected DamageFlash flash;
        protected CharacterAnimator anim;

        protected Vector3 spawnPosition;
        protected Quaternion spawnRotation;
        protected Vector3 spawnScale;

        protected float stateTimer;
        protected float verticalVelocity;
        protected Vector3 knockback;
        protected float cooldownUntil;
        protected bool attackLanded;
        protected Vector3 attackDirection;
        protected Vector3 planar;
        protected PlayerController player;
        protected Vector3 toPlayer;
        protected float distance;
        protected bool playerValid;

        private Vector3 visualRestPos;
        private float bob;

        private static readonly Collider[] HitBuffer = new Collider[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        protected virtual void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            health.team = Team.Enemy;
            TryGetComponent(out flash);
            anim = GetComponentInChildren<CharacterAnimator>();
            if (anim != null && !anim.Animates) anim = null;
            if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
            if (visual != null) visualRestPos = visual.localPosition;

            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            spawnScale = transform.localScale;

            if (data != null) health.SetMax(data.maxHealth, true);
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            health.Blocker = BlocksHit;
            health.DamageScale = ScaleDamage;
            health.Blocked += OnBlocked;

            if (!All.Contains(this)) All.Add(this);
        }

        protected virtual void OnDestroy()
        {
            All.Remove(this);
        }

        protected virtual void Update()
        {
            if (data == null || CurrentState == State.Dead) return;

            float dt = Time.deltaTime;
            if (dt <= 0f || PlayerInputReader.Blocked) return;
            stateTimer -= dt;
            player = PlayerController.Instance;
            playerValid = player != null && !player.IsDead;
            toPlayer = playerValid ? Flat(player.transform.position - transform.position) : Vector3.zero;
            distance = playerValid ? toPlayer.magnitude : float.MaxValue;
            planar = Vector3.zero;

            switch (CurrentState)
            {
                case State.Idle:
                    if (playerValid && distance <= data.detectRange)
                    {
                        Enter(State.Chase);
                        AlertNearby(7f);
                    }
                    break;

                case State.Chase:
                    if (!playerValid || distance > data.loseRange) { Enter(State.Idle); break; }
                    TickChase();
                    break;

                case State.Telegraph:
                    if (playerValid) Face(toPlayer, TelegraphTurnFactor);
                    if (flash != null) flash.SetTint(data.telegraphColor, 1f - Mathf.Clamp01(stateTimer / Mathf.Max(0.0001f, data.telegraphTime)));
                    TickTelegraph();
                    if (stateTimer <= 0f) Enter(State.Attack);
                    break;

                case State.Attack:
                    TickAttack();
                    if (stateTimer <= 0f) Enter(State.Recover);
                    break;

                case State.Recover:
                    TickRecover();
                    if (stateTimer <= 0f)
                    {
                        cooldownUntil = Time.time + data.attackCooldown;
                        Enter(State.Chase);
                    }
                    break;

                case State.Hurt:
                    if (stateTimer <= 0f) Enter(State.Chase);
                    break;
            }

            verticalVelocity = controller.isGrounded ? -2f : verticalVelocity - 30f * dt;
            knockback = Vector3.Lerp(knockback, Vector3.zero, 8f * dt);
            if (controller.enabled) controller.Move((planar + knockback + Vector3.up * verticalVelocity) * dt);
            if (anim != null) anim.Locomotion(Flat(planar).magnitude, CurrentState != State.Idle);
            AnimateVisual(dt);
        }

        protected virtual float TelegraphTurnFactor => 0.5f;

        /// <summary>Playback speed of the attack clip (KayKit swings last ~1 s).</summary>
        protected virtual float AttackAnimSpeed => 1.6f;

        /// <summary>Default: walk at the player, start the telegraph when close enough.</summary>
        protected virtual void TickChase()
        {
            Face(toPlayer, 1f);
            if (distance <= data.attackRange && Time.time >= cooldownUntil) { Enter(State.Telegraph); return; }
            planar = Steer(toPlayer.normalized) * data.moveSpeed;
        }

        protected virtual void TickTelegraph() { }

        /// <summary>Default: lunge forward and hit what's in front once.</summary>
        protected virtual void TickAttack()
        {
            planar = attackDirection * data.lungeSpeed;
            if (!attackLanded) attackLanded = TryHitPlayer(data.attackReach, data.attackRadius, data.damage, data.knockback);
        }

        protected virtual void TickRecover() { }

        protected virtual void OnEnterState(State s) { }

        protected void Enter(State next)
        {
            CurrentState = next;
            switch (next)
            {
                case State.Telegraph:
                    stateTimer = data.telegraphTime;
                    if (anim != null) anim.Action("Windup", data.telegraphTime, 1f);
                    AudioManager.Play(Sfx.Telegraph, 0.25f, 0.15f);
                    break;
                case State.Attack:
                    stateTimer = data.activeTime;
                    attackLanded = false;
                    attackDirection = transform.forward;
                    ClearTint();
                    if (anim != null) anim.Action("Attack", data.activeTime + data.recoverTime * 0.7f, AttackAnimSpeed);
                    break;
                case State.Recover:
                    stateTimer = data.recoverTime;
                    break;
                case State.Hurt:
                    ClearTint();
                    break;
                default:
                    ClearTint();
                    break;
            }
            OnEnterState(next);
        }

        protected bool TryHitPlayer(float reach, float radius, float damage, float knock)
        {
            Vector3 center = transform.position + Vector3.up + transform.forward * reach;
            int count = Physics.OverlapSphereNonAlloc(center, radius, HitBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                PlayerController p = HitBuffer[i].GetComponentInParent<PlayerController>();
                if (p == null) continue;
                Vector3 dir = Flat(p.transform.position - transform.position).normalized;
                return p.Health.TakeDamage(new DamageInfo(damage, gameObject, dir, knock));
            }
            return false;
        }

        /// <summary>Return true to block a hit completely (shields, out-of-reach flyers).</summary>
        protected virtual bool BlocksHit(DamageInfo info) => false;

        /// <summary>Damage multiplier (e.g. exposed back after a charge).</summary>
        protected virtual float ScaleDamage(DamageInfo info) => 1f;

        protected virtual void OnBlocked(DamageInfo info)
        {
            AudioManager.Play(Sfx.Block, 0.7f);
            Vfx.Burst(transform.position + Vector3.up * 1.2f + transform.forward * 0.6f, new Color(1f, 0.9f, 0.6f), 10, 5f, 0.1f);
        }

        protected virtual void OnDamaged(DamageInfo info)
        {
            if (flash != null) flash.Flash(Color.white, 0.08f);
            knockback += info.Direction.normalized * info.Knockback * (1f - data.knockbackResistance);
            if (health.IsDead) return;

            bool stagger = info.IsHeavy || (data.staggeredByLightHits && CurrentState != State.Attack);
            if (stagger) Stagger(data.hurtStunTime * (info.IsHeavy ? 2f : 1f));
            else if (CurrentState == State.Idle) Enter(State.Chase);
            AlertNearby(8f);
        }

        public virtual void Stagger(float seconds)
        {
            if (health.IsDead || CurrentState == State.Dead) return;
            Enter(State.Hurt);
            stateTimer = seconds;
            if (anim != null) anim.Action("Hit", seconds, 1.4f);
        }

        private void OnDied()
        {
            Enter(State.Dead);
            controller.enabled = false;
            if (anim != null) anim.Death();

            PlayerController p = PlayerController.Instance;
            World.EmberPickup.SpawnBurst(transform.position + Vector3.up * 1f, data.emberReward, 0f);
            AudioManager.Play(Sfx.EnemyDeath, 0.7f);
            Vfx.Burst(transform.position + Vector3.up, new Color(1f, 0.6f, 0.2f), 14 + data.emberReward / 2, 4f, 0.18f, 0.9f);

            OnKilled();
            Killed?.Invoke(this);
            StartCoroutine(DeathRoutine());
        }

        protected virtual void OnKilled() { }

        private IEnumerator DeathRoutine()
        {
            if (anim != null)
            {
                yield return new WaitForSeconds(1.3f);
                Vector3 start = transform.position;
                float s = 0f;
                while (s < 0.8f)
                {
                    s += Time.deltaTime;
                    transform.position = start + Vector3.down * (s / 0.8f) * 1.2f;
                    yield return null;
                }
                gameObject.SetActive(false);
                yield break;
            }

            float t = 0f;
            const float duration = 0.45f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - t / duration;
                transform.localScale = new Vector3(spawnScale.x * (1f + (1f - k) * 0.3f), spawnScale.y * k, spawnScale.z * (1f + (1f - k) * 0.3f));
                yield return null;
            }
            gameObject.SetActive(false);
        }

        /// <summary>Called when the player rests at a campfire or respawns (Souls-style reset).</summary>
        public virtual void ResetToSpawn()
        {
            StopAllCoroutines();
            gameObject.SetActive(true);

            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            transform.localScale = spawnScale;
            controller.enabled = true;

            knockback = Vector3.zero;
            verticalVelocity = 0f;
            cooldownUntil = 0f;
            health.Revive();
            if (data != null) health.SetMax(data.maxHealth, true);
            if (anim != null) anim.Revive();
            Enter(State.Idle);
        }

        /// <summary>Put the enemy somewhere else and wake it up (boss summons, spawners).</summary>
        public void SpawnAt(Vector3 position)
        {
            ResetToSpawn();
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            Enter(State.Chase);
            if (anim != null) anim.Action("Spawn", 0.9f, 1.3f);
            Vfx.Burst(position + Vector3.up, new Color(0.6f, 0.3f, 1f), 16, 4f);
        }

        public void Despawn()
        {
            StopAllCoroutines();
            ClearTint();
            gameObject.SetActive(false);
        }

        /// <summary>Wake up immediately, e.g. when an arena wave starts.</summary>
        public void Alert()
        {
            if (CurrentState == State.Idle) Enter(State.Chase);
        }

        /// <summary>Pack aggro: wake nearby idle allies when spotting or engaging the player.</summary>
        protected void AlertNearby(float radius)
        {
            float r2 = radius * radius;
            foreach (EnemyBase other in All)
            {
                if (other == null || other == this || !other.IsAlive || other.CurrentState != State.Idle) continue;
                if (Flat(other.transform.position - transform.position).sqrMagnitude <= r2) other.Alert();
            }
        }

        protected void Face(Vector3 direction, float speedMultiplier)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, data.turnSpeed * speedMultiplier * Time.deltaTime);
        }

        /// <summary>Direction plus separation from other enemies plus a nudge around obstacles.</summary>
        protected Vector3 Steer(Vector3 desired)
        {
            Vector3 dir = desired + Separation();
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            if (desired.sqrMagnitude > 0.001f &&
                Physics.SphereCast(origin, 0.35f, desired.normalized, out RaycastHit hit, 1.4f, ~0, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<PlayerController>() == null &&
                hit.collider.GetComponentInParent<EnemyBase>() == null)
            {
                Vector3 side = Vector3.Cross(Vector3.up, hit.normal);
                if (Vector3.Dot(side, desired) < 0f) side = -side;
                dir += side * 1.2f;
            }
            dir.y = 0f;
            return Vector3.ClampMagnitude(dir, 1f);
        }

        /// <summary>Keeps enemies from stacking into one blob.</summary>
        protected Vector3 Separation()
        {
            Vector3 push = Vector3.zero;
            foreach (EnemyBase other in All)
            {
                if (other == this || other == null || !other.isActiveAndEnabled || other.CurrentState == State.Dead) continue;
                Vector3 away = Flat(transform.position - other.transform.position);
                float d = away.magnitude;
                if (d > 0.001f && d < 1.4f) push += away / d * (1.4f - d);
            }
            return Vector3.ClampMagnitude(push, 1f);
        }

        protected virtual void AnimateVisual(float dt)
        {
            if (visual == null || anim != null) return;
            float speed = Flat(planar).magnitude;
            bob += dt * (4f + speed * 2f);
            float amp = speed > 0.1f ? 0.08f : 0.03f;
            visual.localPosition = visualRestPos + Vector3.up * Mathf.Abs(Mathf.Sin(bob)) * amp;
            float lean = CurrentState == State.Telegraph ? -12f : CurrentState == State.Attack ? 15f : 0f;
            float sway = Mathf.Sin(bob * 0.5f) * (speed > 0.1f ? 6f : 1.5f);
            visual.localRotation = Quaternion.Euler(lean, 0f, sway);
        }

        protected void ClearTint()
        {
            if (flash != null) flash.SetTint(Color.white, 0f);
        }

        protected static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        protected virtual void OnDrawGizmosSelected()
        {
            if (data == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, data.detectRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up + transform.forward * data.attackReach, data.attackRadius);
        }
    }
}
