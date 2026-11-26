using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.Story
{
    /// <summary>
    /// Act III, "The Choice": after the Hollow King falls, Orrin recognises his daughter's voice,
    /// then the player chooses at the Core. Two endings, then credits.
    /// </summary>
    public class EndingController : MonoBehaviour, ITriggerable
    {
        public Transform coreLight;
        public Light core;
        public Transform kaelStandPoint;

        private bool started;

        public void Trigger()
        {
            if (started) return;
            started = true;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(2.5f);
            AudioManager.PlayMusic(Music.Ending);
            PlayerController p = PlayerController.Instance;
            if (p != null && kaelStandPoint != null)
            {
                p.Teleport(kaelStandPoint.position, kaelStandPoint.rotation);
            }

            bool done = false;
            DialogueBox.Play(Lore.Get("a3_ending"), true, () => done = true);
            while (!done) yield return null;

            int choice = 0;
            GameUI.ShowChoice("The Choice",
                "The Core waits. What will Kael do?",
                "Give the spark — relight the Core together with Cinder",
                "Let Cinder go alone — she relights it herself, and Kael lives",
                i => choice = i);
            while (choice == 0) yield return null;

            if (GameSession.Data != null) GameSession.Data.ending = choice;

            // Relight the Core.
            float t = 0f;
            AudioManager.Play(Sfx.Shard);
            while (t < 3f)
            {
                t += Time.deltaTime;
                if (core != null) core.intensity = Mathf.Lerp(core.intensity, 12f, Time.deltaTime);
                if (coreLight != null)
                {
                    coreLight.localScale = Vector3.one * (2f + t);
                    Vfx.Burst(coreLight.position, new Color(1f, 0.85f, 0.5f), 4, 6f, 0.3f, 1f);
                }
                RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, new Color(0.5f, 0.42f, 0.3f), Time.deltaTime);
                yield return null;
            }

            done = false;
            DialogueBox.Play(Lore.Get(choice == 1 ? "ending_give" : "ending_alone"), true, () => done = true);
            while (!done) yield return null;

            if (GameSession.Data != null)
            {
                float best = GameSettings.BestTime;
                if (best < 0f || GameSession.Data.playTime < best) GameSettings.BestTime = GameSession.Data.playTime;
                GameSession.Save();
            }
            SceneFlow.Load(SceneNames.Credits);
        }
    }
}
