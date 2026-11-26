using UnityEngine;
using DungeonRush.Combat;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>Fires its targets (usually a door) once every brazier in the group is lit.</summary>
    public class BrazierLock : MonoBehaviour
    {
        public Brazier[] braziers;
        public MonoBehaviour[] targets;
        public string message = "The flames answer. Something opens.";

        private bool done;

        private void Start()
        {
            foreach (Brazier b in braziers) if (b != null) b.OnLit += _ => Check();
            Check(true);
        }

        private void Check(bool silent = false)
        {
            if (done) return;
            foreach (Brazier b in braziers) if (b != null && !b.Lit) return;
            done = true;
            ZoneTrigger.FireTargets(targets);
            if (!silent && !string.IsNullOrEmpty(message)) HudMessages.Toast(message);
        }
    }
}
