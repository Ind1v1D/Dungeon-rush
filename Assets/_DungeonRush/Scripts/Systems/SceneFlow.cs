using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DungeonRush.Core;
using DungeonRush.Player;

namespace DungeonRush.Systems
{
    /// <summary>Scene changes with a fade to black. Survives scene loads.</summary>
    public class SceneFlow : MonoBehaviour
    {
        private static SceneFlow instance;
        private Image black;
        private bool busy;
        private bool loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        /// <summary>True while fading out / loading (GameUI keeps gameplay input blocked meanwhile).</summary>
        public static bool IsLoading => instance != null && instance.loading;

        private static SceneFlow Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[SceneFlow]");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<SceneFlow>();
                    var canvas = go.AddComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 1000;
                    var img = new GameObject("Black").AddComponent<Image>();
                    img.transform.SetParent(go.transform, false);
                    img.rectTransform.anchorMin = Vector2.zero;
                    img.rectTransform.anchorMax = Vector2.one;
                    img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
                    img.color = new Color(0f, 0f, 0f, 0f);
                    img.raycastTarget = false;
                    instance.black = img;
                }
                return instance;
            }
        }

        public static void Load(string scene)
        {
            if (Instance.busy) return;
            Instance.StartCoroutine(Instance.LoadRoutine(scene));
        }

        /// <summary>Move on to the next act: remember it in the save, then load.</summary>
        public static void GoToAct(string scene)
        {
            SaveData d = GameSession.Data;
            if (d != null)
            {
                d.scene = scene;
                d.campfireId = "";
                GameSession.Save();
            }
            Load(scene);
        }

        /// <summary>Fade in from black on scene start (called by menus and GameManager).</summary>
        public static void FadeIn() => Instance.StartCoroutine(Instance.Fade(1f, 0f, 0.6f));

        private IEnumerator LoadRoutine(string scene)
        {
            busy = true;
            loading = true;
            PlayerInputReader.Blocked = true;
            yield return Fade(0f, 1f, 0.6f);
            TimeControl.SetPaused(false);
            TimeControl.ClearEffects();
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
            loading = false;
            PlayerInputReader.Blocked = false;
            yield return Fade(1f, 0f, 0.6f);
            busy = false;
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            float t = 0f;
            while (t < time)
            {
                t += Time.unscaledDeltaTime;
                black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            black.color = new Color(0f, 0f, 0f, to);
        }
    }
}
