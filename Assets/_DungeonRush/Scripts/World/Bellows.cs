using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// Bellows Hall: pump the bellows (E) to blast cold air over the lava bridge, hardening it
    /// for a few seconds. Run!
    /// </summary>
    public class Bellows : Interactable
    {
        public HazardZone[] lava;
        public float coolTime = 6f;
        public Transform bag;

        private bool cooling;
        private float coolUntil;

        public override bool CanInteract => !cooling;
        public override string Prompt => "Pump the bellows";

        public float RemainingNormalized => cooling ? Mathf.Clamp01((coolUntil - Time.time) / coolTime) : 0f;

        public override void Interact(PlayerController player)
        {
            StartCoroutine(Cool());
        }

        private IEnumerator Cool()
        {
            cooling = true;
            coolUntil = Time.time + coolTime;
            AudioManager.Play(Sfx.Steam);
            HudMessages.Toast("The lava hardens — cross before it melts!", 2f);
            foreach (HazardZone z in lava) if (z != null) z.SetActive(false);

            float t = 0f;
            while (t < coolTime)
            {
                t += Time.deltaTime;
                if (bag != null) bag.localScale = new Vector3(1f, 0.6f + 0.4f * Mathf.Abs(Mathf.Cos(t * 3f)), 1f);
                foreach (HazardZone z in lava)
                    if (z != null && Random.value < 0.3f)
                        Vfx.Puff(z.transform.position + new Vector3(Random.Range(-2f, 2f), 0.2f, Random.Range(-2f, 2f)), new Color(0.7f, 0.7f, 0.7f), 0.4f, 0.8f);
                // Last two seconds: warning flicker.
                if (coolTime - t < 2f && Mathf.Repeat(t, 0.4f) < Time.deltaTime)
                    AudioManager.Play(Sfx.Telegraph, 0.2f);
                yield return null;
            }

            foreach (HazardZone z in lava) if (z != null) z.SetActive(true);
            AudioManager.Play(Sfx.Fireball, 0.6f);
            if (bag != null) bag.localScale = Vector3.one;
            cooling = false;
        }
    }
}
