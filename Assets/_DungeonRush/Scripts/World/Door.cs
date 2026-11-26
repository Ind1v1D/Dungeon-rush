using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Systems;

namespace DungeonRush.World
{
    /// <summary>
    /// A portcullis that sinks into the floor when opened. Opened by switches, brazier groups,
    /// arenas, the tutorial gate and bosses. Arenas can close it again.
    /// </summary>
    public class Door : MonoBehaviour, ITriggerable
    {
        public bool startsOpen;
        [Tooltip("If set, once opened it stays open after reloading the save.")]
        public string persistentId;
        public float openDepth = 3.2f;
        public float speed = 4f;

        public bool IsOpen { get; private set; }

        private Vector3 closedPos;
        private Coroutine anim;

        private void Awake()
        {
            closedPos = transform.localPosition;
            IsOpen = startsOpen;
            if (startsOpen) Snap(true);
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(persistentId) && GameSession.HasFlag(persistentId))
            {
                IsOpen = true;
                Snap(true);
            }
        }

        public void Trigger() => Open();

        public void Open(bool silent = false)
        {
            if (IsOpen) return;
            IsOpen = true;
            if (!string.IsNullOrEmpty(persistentId)) GameSession.SetFlag(persistentId);
            Animate(true);
            if (!silent)
            {
                AudioManager.Play(Sfx.Door, 0.8f);
                IsoCameraFollow.Shake(0.1f, 0.4f);
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Animate(false);
            AudioManager.Play(Sfx.Door, 0.8f);
        }

        private void Snap(bool open)
        {
            transform.localPosition = open ? closedPos + Vector3.down * openDepth : closedPos;
            SetSolid(!open);
        }

        private void Animate(bool open)
        {
            if (anim != null) StopCoroutine(anim);
            if (!gameObject.activeInHierarchy) { Snap(open); return; }
            anim = StartCoroutine(AnimateRoutine(open));
        }

        private IEnumerator AnimateRoutine(bool open)
        {
            if (!open) SetSolid(true);
            Vector3 target = open ? closedPos + Vector3.down * openDepth : closedPos;
            while ((transform.localPosition - target).sqrMagnitude > 0.0001f)
            {
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, speed * Time.deltaTime);
                if (open && Random.value < 0.3f) Vfx.Puff(transform.position + Vector3.up * 0.2f, new Color(0.5f, 0.5f, 0.5f), 0.3f);
                yield return null;
            }
            if (open) SetSolid(false);
            anim = null;
        }

        private void SetSolid(bool solid)
        {
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = solid;
        }
    }
}
