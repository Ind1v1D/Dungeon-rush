using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.World;

namespace DungeonRush.Story
{
    /// <summary>
    /// Echo scenes: ghostly frozen replays of the past. Semi-transparent figures fade in, the
    /// dialogue plays (as a short cutscene), then they fade away and the targets fire
    /// (e.g. start the throne-room fight).
    /// </summary>
    public class EchoScene : ZoneTrigger
    {
        public string dialogueId;
        public GameObject[] ghosts;
        public bool modal = true;

        protected override void Start()
        {
            base.Start();
            SetGhosts(0f, false);
        }

        protected override void Fire()
        {
            StartCoroutine(Play());
        }

        protected override void OnRestoredAsFired()
        {
            // Already seen: just fire what comes after (e.g. the arena can still be fought).
        }

        private IEnumerator Play()
        {
            AudioManager.Play(Sfx.Shard, 0.6f);
            SetGhosts(0f, true);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime;
                SetGhosts(t, true);
                yield return null;
            }

            bool done = false;
            DialogueBox.Play(Lore.Get(dialogueId), modal, () => done = true);
            while (!done)
            {
                foreach (GameObject g in ghosts)
                    if (g != null && Random.value < 0.05f) Vfx.Puff(g.transform.position + Vector3.up * Random.Range(0.3f, 1.8f), new Color(0.6f, 0.8f, 1f), 0.12f, 1f);
                yield return null;
            }

            t = 1f;
            while (t > 0f)
            {
                t -= Time.deltaTime;
                SetGhosts(t, true);
                yield return null;
            }
            SetGhosts(0f, false);
            FireTargets(targets);
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;

        private void SetGhosts(float alpha, bool visible)
        {
            if (ghosts == null) return;
            block ??= new MaterialPropertyBlock();
            foreach (GameObject g in ghosts)
            {
                if (g == null) continue;
                g.SetActive(visible);
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, new Color(0.6f, 0.8f, 1f, 0.45f * Mathf.Clamp01(alpha)));
                    r.SetPropertyBlock(block);
                }
            }
        }
    }
}
