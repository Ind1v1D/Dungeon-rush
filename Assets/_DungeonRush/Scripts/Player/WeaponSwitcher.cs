using System;
using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Systems;

namespace DungeonRush.Player
{
    public enum WeaponType { Sword = 0, Bow = 1, Staff = 2 }

    /// <summary>
    /// Q / mouse wheel / 1-3 swap between the weapons Kael has found. Swapping is allowed mid-combo
    /// (it cancels the current swing), so mixing weapons feels quick.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class WeaponSwitcher : MonoBehaviour
    {
        public GameObject swordVisual;
        public GameObject bowVisual;
        public GameObject staffVisual;

        public WeaponType Current { get; private set; } = WeaponType.Sword;
        public event Action<WeaponType> Changed;

        private PlayerController player;
        private GameObject shieldVisual;
        private float scrollAccumulator;
        private Coroutine switchAnimation;
        private Transform animatedVisual;
        private Vector3 switchRestScale, switchRestPosition;
        private Quaternion switchRestRotation;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            Animator characterAnimator = player.GetComponentInChildren<Animator>(true);
            if (characterAnimator != null)
            {
                foreach (Transform child in characterAnimator.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name != "Round_Shield") continue;
                    shieldVisual = child.gameObject;
                    break;
                }
            }
        }

        private void Start() => ApplyVisuals();

        public static bool Owns(WeaponType w)
        {
            SaveData d = GameSession.Data;
            if (w == WeaponType.Sword) return true;
            if (d == null) return false;
            return w == WeaponType.Bow ? d.hasBow : d.hasStaff;
        }

        private void Update()
        {
            if (player.IsDead || player.IsRolling || player.IsDashing) return;
            PlayerInputReader inputs = player.Inputs;

            if (inputs.WeaponSlotPressed > 0) Equip((WeaponType)(inputs.WeaponSlotPressed - 1));
            else if (inputs.SwapPressed) Cycle(1);
            else if (Mathf.Abs(inputs.Scroll) > 0.01f)
            {
                scrollAccumulator += inputs.Scroll;
                if (Mathf.Abs(scrollAccumulator) >= 100f || Mathf.Abs(inputs.Scroll) < 50f)
                {
                    Cycle(inputs.Scroll > 0f ? -1 : 1);
                    scrollAccumulator = 0f;
                }
            }
        }

        private void Cycle(int step)
        {
            for (int i = 1; i <= 3; i++)
            {
                var w = (WeaponType)(((int)Current + step * i + 9) % 3);
                if (Owns(w)) { Equip(w); return; }
            }
        }

        public void Equip(WeaponType w, bool silent = false)
        {
            if (!Owns(w) || w == Current) return;
            RestoreSwitchVisual();
            Current = w;
            BroadcastMessage("OnWeaponSwapped", SendMessageOptions.DontRequireReceiver);
            ApplyVisuals();
            if (!silent && !player.IsRolling && !player.IsDashing)
            {
                if (player.anim != null) player.anim.Action("Cast", 0.36f, 1.45f);
                Vfx.Burst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.68f, 0.25f), 10, 2.2f, 0.1f, 0.32f);
                GameObject equippedVisual = VisualFor(Current);
                if (equippedVisual != null)
                {
                    if (switchAnimation != null) StopCoroutine(switchAnimation);
                    switchAnimation = StartCoroutine(SwitchVisual(equippedVisual.transform));
                }
                TutorialTracker.Mark(TutorialAction.Swap);
                AudioManager.Play(Sfx.UiClick, 0.6f);
            }
            Changed?.Invoke(w);
        }

        private void ApplyVisuals()
        {
            if (swordVisual != null) swordVisual.SetActive(Current == WeaponType.Sword);
            if (bowVisual != null) bowVisual.SetActive(Current == WeaponType.Bow);
            if (staffVisual != null) staffVisual.SetActive(Current == WeaponType.Staff);
            if (shieldVisual != null) shieldVisual.SetActive(Current == WeaponType.Sword);
        }

        private GameObject VisualFor(WeaponType weapon)
        {
            switch (weapon)
            {
                case WeaponType.Sword: return swordVisual;
                case WeaponType.Bow: return bowVisual;
                default: return staffVisual;
            }
        }

        private IEnumerator SwitchVisual(Transform visual)
        {
            animatedVisual = visual;
            switchRestScale = visual.localScale;
            switchRestPosition = visual.localPosition;
            switchRestRotation = visual.localRotation;
            Vector3 startPosition = switchRestPosition + Vector3.up * 0.18f;
            Quaternion startRotation = switchRestRotation * Quaternion.Euler(0f, 0f, 65f);
            visual.localScale = switchRestScale * 0.35f;
            visual.localPosition = startPosition;
            visual.localRotation = startRotation;

            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                visual.localScale = Vector3.Lerp(switchRestScale * 0.35f, switchRestScale, eased);
                visual.localPosition = Vector3.Lerp(startPosition, switchRestPosition, eased);
                visual.localRotation = Quaternion.Slerp(startRotation, switchRestRotation, eased);
                yield return null;
            }

            visual.localScale = switchRestScale;
            visual.localPosition = switchRestPosition;
            visual.localRotation = switchRestRotation;
            animatedVisual = null;
            switchAnimation = null;
        }

        private void RestoreSwitchVisual()
        {
            if (switchAnimation != null)
            {
                StopCoroutine(switchAnimation);
                switchAnimation = null;
            }
            if (animatedVisual != null)
            {
                animatedVisual.localScale = switchRestScale;
                animatedVisual.localPosition = switchRestPosition;
                animatedVisual.localRotation = switchRestRotation;
                animatedVisual = null;
            }
        }
    }
}
