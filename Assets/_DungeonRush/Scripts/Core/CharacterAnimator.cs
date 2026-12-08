using System.Collections;
using UnityEngine;

namespace DungeonRush.Core
{
    /// <summary>
    /// Drives a KayKit character's Animator with simple named states (Idle, Walk, Run, Attack1,
    /// Heavy, Roll, Hit, Death, Cast, Shoot...). Gameplay code says what is happening; this picks
    /// and cross-fades the clip. The builder creates one AnimatorController per character with
    /// these state names (missing states fall back to Idle), so gameplay never touches clip names.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public Animator animator;
        public float crossFade = 0.1f;
        [Tooltip("m/s above which the character runs instead of walking.")]
        public float runThreshold = 3.2f;

        public bool IsDead { get; private set; }

        private string current;
        private string locomotion = "Idle";
        private float actionUntil = -1f;
        private Coroutine deathRoutine;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }

        private void OnEnable()
        {
            current = null;
            if (!IsDead) Play("Idle", true, 1f);
        }

        /// <summary>Set every frame from movement speed (m/s).</summary>
        public void Locomotion(float speed, bool combatIdle = false)
        {
            locomotion = speed > runThreshold ? "Run" : speed > 0.3f ? "Walk" : (combatIdle && Has("CombatIdle") ? "CombatIdle" : "Idle");
        }

        /// <summary>Play a one-off move (attack, roll, hit...) and hold it for 'hold' seconds.</summary>
        public void Action(string state, float hold, float speed = 1f)
        {
            if (IsDead || animator == null) return;
            actionUntil = Time.time + hold;
            Play(state, true, speed);
        }

        /// <summary>Keep a pose active while its input is held, without restarting the clip.</summary>
        public void MaintainAction(string state, float hold, float speed = 1f)
        {
            if (IsDead || animator == null) return;
            if (current != state) Play(state, true, speed);
            else animator.speed = speed;
            actionUntil = Time.time + hold;
        }

        /// <summary>Release a held pose only if it is still the active action.</summary>
        public void CancelAction(string state)
        {
            if (IsDead || animator == null || current != state) return;
            actionUntil = -1f;
            Play(locomotion, false, 1f);
        }

        public void Death()
        {
            if (animator == null) return;
            IsDead = true;
            Play("Death", true, 1f);
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            deathRoutine = StartCoroutine(HoldDeathPose());
        }

        private IEnumerator HoldDeathPose()
        {
            // KayKit clips loop, so after the fall switch to the static "lying" pose.
            yield return new WaitForSeconds(0.95f);
            if (IsDead && Has("DeathPose")) Play("DeathPose", true, 1f);
        }

        public void Revive()
        {
            IsDead = false;
            actionUntil = -1f;
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            if (animator != null && animator.isActiveAndEnabled) Play("Idle", true, 1f);
        }

        public bool Has(string state) => animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash(state));

        private void Update()
        {
            if (IsDead || animator == null) return;
            if (Time.time < actionUntil) return;
            Play(locomotion, false, 1f);
        }

        private void Play(string state, bool restart, float speed)
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;
            if (!Has(state)) state = state == "Run" && Has("Walk") ? "Walk" : "Idle";
            if (!Has(state)) return;
            animator.speed = speed;
            if (!restart && state == current) return;
            current = state;
            animator.CrossFadeInFixedTime(state, crossFade, 0, 0f);
        }
    }
}
