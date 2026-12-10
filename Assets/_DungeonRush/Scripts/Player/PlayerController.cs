using System;
using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Systems;

namespace DungeonRush.Player
{
    /// <summary>
    /// Isometric movement relative to the camera, aiming at the mouse (or right stick),
    /// dodge roll with invincibility frames (Shadow Roll after Act I), Flame Dash (after Act II),
    /// knockback, death and respawn.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(PlayerStamina))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement")]
        public float moveSpeed = 6f;
        public float acceleration = 45f;
        public float turnSpeed = 1080f;
        public float gravity = -30f;

        [Header("Dodge roll")]
        public float rollDistance = 4.5f;
        public float rollDuration = 0.35f;
        public float rollInvulnerableTime = 0.3f;
        public float rollStaminaCost = 25f;

        [Header("Flame Dash (Shard of Will)")]
        public float dashDistance = 7f;
        public float dashDuration = 0.2f;
        public float dashCooldown = 1.2f;
        public float dashTrailDamage = 14f;

        [Header("Knockback")]
        public float knockbackDamping = 10f;

        [Header("Visuals (optional)")]
        [Tooltip("Child that spins during the roll and tips over on death.")]
        public Transform visual;
        [Tooltip("Animated model driver (KayKit). When set, the procedural roll spin/bob is skipped.")]
        public CharacterAnimator anim;

        public Vector3 AimDirection { get; private set; } = Vector3.forward;
        public Vector3 AimPoint { get; private set; }
        public Vector3 MoveDirection { get; private set; }
        public bool IsRolling { get; private set; }
        public bool IsDashing { get; private set; }
        public bool IsDead => health.IsDead;
        public bool IsBusy => IsRolling || IsDashing || IsDead || Time.time < actionLockUntil;
        public float DashCooldownNormalized => Mathf.Clamp01((dashReadyAt - Time.time) / dashCooldown);
        public float SpeedMultiplier { get; set; } = 1f;

        public Health Health => health;
        public PlayerInputReader Inputs => inputs;
        public PlayerStats Stats => stats;

        public event Action RollStarted;

        private CharacterController controller;
        private PlayerInputReader inputs;
        private Health health;
        private PlayerStamina stamina;
        private PlayerStats stats;
        private DamageFlash flash;
        private Camera cam;

        private Vector3 planarVelocity;
        private Vector3 impulse;
        private float verticalVelocity;
        private float actionLockUntil;
        private float lockedMoveMultiplier = 1f;
        private float dashReadyAt;
        private Quaternion visualRestRotation = Quaternion.identity;
        private Vector3 visualRestPosition;
        private float bobPhase;

        private void Awake()
        {
            Instance = this;
            controller = GetComponent<CharacterController>();
            inputs = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
            health.team = Team.Player;
            stamina = GetComponent<PlayerStamina>();
            stats = GetComponent<PlayerStats>();
            TryGetComponent(out flash);
            if (anim == null) anim = GetComponentInChildren<CharacterAnimator>();
            if (anim != null && !anim.Animates) anim = null;

            if (visual != null)
            {
                visualRestRotation = visual.localRotation;
                visualRestPosition = visual.localPosition;
            }

            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void Start()
        {
            cam = Camera.main;
            AimDirection = transform.forward;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Blocks new actions for a while and slows movement (used by attacks, flask).</summary>
        public void LockActions(float duration, float moveMultiplier = 0f)
        {
            actionLockUntil = Mathf.Max(actionLockUntil, Time.time + duration);
            lockedMoveMultiplier = moveMultiplier;
        }

        public void AddImpulse(Vector3 velocity)
        {
            velocity.y = 0f;
            impulse += velocity;
        }

        public void SnapFace(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        public void Teleport(Vector3 position, Quaternion? rotation = null)
        {
            controller.enabled = false;
            transform.position = position;
            if (rotation.HasValue) transform.rotation = rotation.Value;
            controller.enabled = true;
            planarVelocity = Vector3.zero;
            impulse = Vector3.zero;
            verticalVelocity = 0f;
        }

        public void RespawnAt(Vector3 position)
        {
            StopAllCoroutines();
            Transform dc = transform.Find("DashComet");
            if (dc != null) Destroy(dc.gameObject);
            IsRolling = false;
            IsDashing = false;
            Teleport(position);
            actionLockUntil = 0f;
            if (visual != null)
            {
                visual.localRotation = visualRestRotation;
                visual.localPosition = visualRestPosition;
            }

            health.Revive();
            if (anim != null) anim.Revive();
            if (stats != null) stats.Apply(true);
            stamina.Refill();
        }

        private void Update()
        {
            if (cam == null) cam = Camera.main;

            if (!IsDead)
            {
                UpdateAim();
                if (!IsRolling && !IsDashing)
                {
                    if (inputs.RollPressed) TryRoll();
                    else if (inputs.DashPressed) TryDash();
                }
            }

            if (IsRolling || IsDashing) return;

            Vector3 desired = Vector3.zero;
            if (!IsDead)
            {
                desired = CameraRelative(inputs.Move) * moveSpeed * SpeedMultiplier;
                if (Time.time < actionLockUntil) desired *= lockedMoveMultiplier;
                if (inputs.Move.sqrMagnitude > 0.25f) TutorialTracker.Mark(TutorialAction.Move);
            }

            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, acceleration * Time.deltaTime);
            MoveDirection = inputs.Move.sqrMagnitude > 0.01f ? CameraRelative(inputs.Move).normalized : Vector3.zero;

            verticalVelocity = controller.isGrounded ? -2f : verticalVelocity + gravity * Time.deltaTime;
            impulse = Vector3.Lerp(impulse, Vector3.zero, knockbackDamping * Time.deltaTime);

            Vector3 motion = planarVelocity + impulse + Vector3.up * verticalVelocity;
            controller.Move(motion * Time.deltaTime);

            if (!IsDead)
            {
                RotateTowards(AimDirection);
                if (anim != null) anim.Locomotion(new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude);
                else Bob();
            }
        }

        private void Bob()
        {
            if (visual == null) return;
            float speed = new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude;
            bobPhase += speed * Time.deltaTime * 2.2f;
            float amount = Mathf.Clamp01(speed / moveSpeed);
            visual.localPosition = visualRestPosition + Vector3.up * Mathf.Abs(Mathf.Sin(bobPhase)) * 0.12f * amount;
            visual.localRotation = visualRestRotation * Quaternion.Euler(8f * amount, 0f, Mathf.Sin(bobPhase) * 4f * amount);
        }

        private void UpdateAim()
        {
            if (inputs.UsingGamepad)
            {
                if (inputs.AimStick.sqrMagnitude > 0.04f) AimDirection = CameraRelative(inputs.AimStick).normalized;
                else if (MoveDirection != Vector3.zero) AimDirection = MoveDirection;
                AimPoint = transform.position + AimDirection * 6f;
                return;
            }

            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(inputs.PointerPosition);
            var aimPlane = new Plane(Vector3.up, transform.position + Vector3.up);
            if (aimPlane.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                AimPoint = hit;
                Vector3 toCursor = hit - transform.position;
                toCursor.y = 0f;
                if (toCursor.sqrMagnitude > 0.04f) AimDirection = toCursor.normalized;
            }
        }

        /// <summary>Turns stick/WASD input into a world direction that matches the iso camera.</summary>
        private Vector3 CameraRelative(Vector2 input)
        {
            if (cam == null) return new Vector3(input.x, 0f, input.y);
            Vector3 forward = cam.transform.forward; forward.y = 0f; forward.Normalize();
            Vector3 right = cam.transform.right; right.y = 0f; right.Normalize();
            return forward * input.y + right * input.x;
        }

        private void RotateTowards(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        private void TryRoll()
        {
            if (!stamina.TryUse(rollStaminaCost)) return;
            TutorialTracker.Mark(TutorialAction.Roll);
            Vector3 dir = MoveDirection != Vector3.zero ? MoveDirection : AimDirection;
            bool shadow = GameSession.Data != null && GameSession.Data.shadowRoll;
            float distance = rollDistance * (stats != null ? stats.RollDistanceMultiplier : 1f);
            float iframes = rollInvulnerableTime + (shadow ? 0.12f : 0f);
            AudioManager.Play(Sfx.Roll, 0.6f);
            StartCoroutine(RollRoutine(dir, distance, rollDuration, iframes, shadow));
        }

        private IEnumerator RollRoutine(Vector3 direction, float distance, float duration, float iframes, bool shadow)
        {
            IsRolling = true;
            actionLockUntil = 0f;
            RollStarted?.Invoke();
            health.Invulnerable = true;
            SnapFace(direction);
            if (anim != null) anim.Action("Roll", duration, 1.7f);

            float speed = distance / duration;
            float t = 0f;
            while (t < duration)
            {
                float progress = t / duration;
                float ease = 1.33f * (1f - progress * 0.5f);
                controller.Move((direction * speed * ease + Vector3.down * 2f) * Time.deltaTime);

                if (visual != null && anim == null) visual.localRotation = visualRestRotation * Quaternion.Euler(360f * progress, 0f, 0f);
                if (shadow && UnityEngine.Random.value < 0.7f) Vfx.Puff(transform.position + Vector3.up * 0.8f, new Color(0.15f, 0.1f, 0.25f), 0.45f, 0.35f);
                if (t >= iframes) health.Invulnerable = false;

                t += Time.deltaTime;
                yield return null;
            }

            if (visual != null) visual.localRotation = visualRestRotation;
            health.Invulnerable = false;
            planarVelocity = direction * moveSpeed * 0.5f;
            IsRolling = false;
        }

        private void TryDash()
        {
            if (GameSession.Data == null || !GameSession.Data.flameDash) return;
            if (Time.time < dashReadyAt) return;
            dashReadyAt = Time.time + dashCooldown;
            Vector3 dir = MoveDirection != Vector3.zero ? MoveDirection : AimDirection;
            AudioManager.Play(Sfx.Dash);
            StartCoroutine(DashRoutine(dir));
        }

        private IEnumerator DashRoutine(Vector3 direction)
        {
            const float traceDuration = 1f;
            IsDashing = true;
            actionLockUntil = 0f;
            RollStarted?.Invoke();
            health.Invulnerable = true;
            SnapFace(direction);

            float speed = dashDistance / dashDuration;
            if (anim != null) anim.Action("Dash", dashDuration + 0.12f, 2.8f);
            if (flash != null) flash.Flash(new Color(1f, 0.72f, 0.25f), dashDuration + 0.1f);
            IsoCameraFollow.Shake(0.22f, 0.16f);

            // Flashy launch ignition: fiery comet ribbons + energy pillar + twin shockwaves + directional flare.
            GameObject dashComet = FireFx.AttachDashComet(transform, traceDuration, 1.05f);
            Vector3 launchPos = transform.position;
            FireFx.MuzzleFlare(launchPos + Vector3.up * 0.9f, direction);
            FireFx.EnergyPillar(launchPos, 0.75f, 3.2f, FireFx.FlameMid, 0.42f);
            FireFx.ShockwaveRing(launchPos, 0.35f, 2.2f, 0.28f, FireFx.FlameCore, 0.45f);
            FireFx.ShockwaveRing(launchPos, 0.5f, 2.9f, 0.36f, FireFx.FlameEdge, 0.35f);
            FireFx.SpawnDashTrace(launchPos, direction, 1.4f, traceDuration, 1.05f);
            Vfx.Burst(launchPos + Vector3.up * 0.8f, FireFx.FlameCore, 28, 6.5f, 0.18f, 0.48f, 1.2f);

            float t = 0f;
            float nextBurn = 0f;
            float nextRing = 0.045f;
            Vector3 lastTracePos = launchPos;
            var burned = new System.Collections.Generic.HashSet<IDamageable>();
            while (t < dashDuration)
            {
                float dt = Time.deltaTime;
                float k = t / dashDuration;
                float speedEase = Mathf.Lerp(1.25f, 0.85f, k);
                controller.Move((direction * speed * speedEase + Vector3.down * 2f) * dt);

                // Dynamic forward rocket-lunge lean during Flame Dash.
                if (visual != null)
                    visual.localRotation = visualRestRotation * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 26f, 0f, 0f);

                if (dt > 0f)
                {
                    Vfx.Burst(transform.position + Vector3.up * 0.65f - direction * 0.35f, FireFx.FlameMid, 8, 3.8f, 0.18f, 0.5f, 0.8f);
                    // Lay down continuous 1-second blazing ground fire trace along the path.
                    if ((transform.position - lastTracePos).sqrMagnitude >= 0.85f * 0.85f)
                    {
                        lastTracePos = transform.position;
                        FireFx.SpawnDashTrace(lastTracePos, direction, 1.4f, traceDuration, 1f);
                    }
                    if (t >= nextRing)
                    {
                        nextRing += 0.055f;
                        FireFx.ShockwaveRing(transform.position, 0.35f, 1.75f, 0.24f, FireFx.FlameMid, 0.26f);
                    }
                }
                if (t >= nextBurn)
                {
                    nextBurn += 0.04f;
                    foreach (Collider c in Physics.OverlapSphere(transform.position + Vector3.up, 1.35f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (c.transform.IsChildOf(transform)) continue;
                        IDamageable d = CombatUtil.DamageableOf(c);
                        if (d == null || burned.Contains(d) || CombatUtil.TeamOf(c) == Team.Player) continue;
                        burned.Add(d);
                        float dmg = dashTrailDamage * (stats != null ? stats.DamageMultiplier : 1f);
                        d.TakeDamage(new DamageInfo(dmg, gameObject, direction, 3f, false, DamageKind.Fire));
                        Vfx.Burst(c.transform.position + Vector3.up, FireFx.FlameCore, 16, 5.5f, 0.18f, 0.45f);
                    }
                }
                t += dt;
                yield return null;
            }

            if (visual != null) visual.localRotation = visualRestRotation;
            // Final ground trace segment + detach comet so ribbons and flames linger for the full 1s.
            FireFx.SpawnDashTrace(transform.position, direction, 1.45f, traceDuration, 1.1f);
            FireFx.DetachDashComet(dashComet, traceDuration);

            // Flashy fiery arrival detonation.
            IsoCameraFollow.Shake(0.24f, 0.18f);
            FireFx.Explosion(transform.position + Vector3.up * 0.35f, 1.3f, FireFx.FlameMid);
            FireFx.ShockwaveRing(transform.position, 0.4f, 2.8f, 0.34f, FireFx.FlameCore, 0.48f);
            FireFx.ShockwaveRing(transform.position, 0.55f, 3.4f, 0.42f, FireFx.FlameEdge, 0.32f);
            Vfx.Ring(transform.position + Vector3.up * 0.1f, FireFx.FlameCore, 1.6f, 36, 0.18f);
            Vfx.Burst(transform.position + Vector3.up * 0.75f, FireFx.FlameCore, 30, 6f, 0.18f, 0.6f, 1.4f);

            yield return new WaitForSeconds(0.08f);
            health.Invulnerable = false;
            planarVelocity = direction * moveSpeed * 0.6f;
            IsDashing = false;
        }

        private void OnDamaged(DamageInfo info)
        {
            AddImpulse(info.Direction.normalized * info.Knockback);
            if (flash != null) flash.Flash(new Color(1f, 0.25f, 0.2f), 0.12f);
            IsoCameraFollow.Shake(0.25f, 0.18f);
            HitStop.Do(0.06f);
            if (TryGetComponent(out PlayerCombat combat)) combat.CancelAttack();
            LockActions(0.2f, 0.3f);
            if (anim != null && !IsDead) anim.Action("Hit", 0.25f, 1.6f);
            AudioManager.Play(Sfx.Hurt, 0.8f);
            Vfx.Burst(transform.position + Vector3.up, new Color(1f, 0.3f, 0.2f), 10, 4f);
        }

        private void OnDied()
        {
            StopAllCoroutines();
            Transform df = transform.Find("DashComet");
            if (df != null) FireFx.DetachDashComet(df.gameObject, 0.6f);
            if (visual != null) visual.localRotation = visualRestRotation;
            IsRolling = false;
            IsDashing = false;
            if (anim != null) anim.Death();
            else if (visual != null) visual.localRotation = visualRestRotation * Quaternion.Euler(-80f, 0f, 0f);
            AudioManager.Play(Sfx.PlayerDeath);
            if (GameManager.Instance != null) GameManager.Instance.OnPlayerDied();
        }
    }
}
