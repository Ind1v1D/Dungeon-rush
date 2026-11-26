using UnityEngine;
using DungeonRush.UI;
using DungeonRush.World;

namespace DungeonRush.Player
{
    /// <summary>
    /// Finds the closest Interactable in range each frame, shows its "[E] ..." prompt,
    /// and calls it when E is pressed. One place decides, so two prompts never fight.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInteractor : MonoBehaviour
    {
        private PlayerController player;
        private Interactable current;

        private void Awake() => player = GetComponent<PlayerController>();

        private void Update()
        {
            Interactable best = null;
            if (!player.IsDead && !PlayerInputReader.Blocked)
            {
                float bestDist = float.MaxValue;
                Vector3 p = transform.position;
                foreach (Interactable i in Interactable.All)
                {
                    if (i == null || !i.isActiveAndEnabled || !i.CanInteract) continue;
                    Vector3 d = i.InteractPoint - p;
                    d.y = 0f;
                    float dist = d.magnitude;
                    if (dist <= i.range && dist < bestDist)
                    {
                        best = i;
                        bestDist = dist;
                    }
                }
            }

            if (best != current)
            {
                if (current != null) HudMessages.HidePrompt(this);
                current = best;
            }

            if (current == null) return;
            HudMessages.ShowPrompt(this, "[E] " + current.Prompt);
            if (player.Inputs.InteractPressed && !player.IsBusy)
            {
                TutorialTracker.Mark(TutorialAction.Interact);
                if (player.anim != null) player.anim.Action("Interact", 0.5f, 1.5f);
                current.Interact(player);
            }
        }

        private void OnDisable() => HudMessages.HidePrompt(this);
    }
}
