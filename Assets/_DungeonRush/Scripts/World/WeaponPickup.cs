using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Story;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>The Bow on its armory rack (Act I) and the Staff at the Slag Gate (Act II).</summary>
    public class WeaponPickup : Interactable
    {
        public WeaponType weapon = WeaponType.Bow;
        public string hint = "[2] or [Q]  Bow — LMB quick shot, hold RMB for a charged shot";
        public string dialogueId;
        public GameObject display;

        public override string Prompt => weapon == WeaponType.Bow ? "Take the bow" : "Take the staff";
        public override bool CanInteract => !WeaponSwitcher.Owns(weapon);

        private void Start()
        {
            if (WeaponSwitcher.Owns(weapon) && display != null) display.SetActive(false);
        }

        private void Update()
        {
            if (display != null && display.activeSelf)
            {
                display.transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
                if (Random.value < 0.08f) Vfx.Puff(display.transform.position, new Color(1f, 0.85f, 0.4f), 0.1f, 0.8f);
            }
        }

        public override void Interact(PlayerController player)
        {
            SaveData d = GameSession.Data;
            if (d == null) return;
            if (weapon == WeaponType.Bow) d.hasBow = true;
            else d.hasStaff = true;
            GameSession.NotifyChanged();

            if (display != null) display.SetActive(false);
            AudioManager.Play(Sfx.Unlock);
            Vfx.Burst(transform.position + Vector3.up, new Color(1f, 0.85f, 0.4f), 30, 4f);
            HudMessages.Banner(weapon == WeaponType.Bow ? "BOW ACQUIRED" : "STAFF ACQUIRED");
            HudMessages.Hint(hint, 6f);
            if (player.TryGetComponent(out WeaponSwitcher s)) s.Equip(weapon, true);
            if (!string.IsNullOrEmpty(dialogueId)) DialogueBox.Play(Lore.Get(dialogueId));
        }
    }
}
