using System;
using UnityEngine;
using DungeonRush.Audio;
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
        private float scrollAccumulator;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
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
            if (player.IsDead) return;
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
            Current = w;
            BroadcastMessage("OnWeaponSwapped", SendMessageOptions.DontRequireReceiver);
            ApplyVisuals();
            if (!silent)
            {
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
        }
    }
}
