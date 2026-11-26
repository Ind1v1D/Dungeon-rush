using System.Collections.Generic;
using UnityEngine;
using DungeonRush.Player;

namespace DungeonRush.World
{
    /// <summary>
    /// Base for everything Kael can use with E: campfires, braziers, notes, frozen people, pickups.
    /// PlayerInteractor picks the closest one in range and shows its prompt.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public float range = 2.2f;
        [Tooltip("Optional point to measure range from (defaults to this transform).")]
        public Transform point;

        public Vector3 InteractPoint => point != null ? point.position : transform.position;
        public virtual bool CanInteract => true;
        public abstract string Prompt { get; }
        public abstract void Interact(PlayerController player);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        protected virtual void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        protected virtual void OnDisable()
        {
            All.Remove(this);
        }
    }
}
