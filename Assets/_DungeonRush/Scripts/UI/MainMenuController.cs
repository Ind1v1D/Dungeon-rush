using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DungeonRush.Audio;
using DungeonRush.Systems;

namespace DungeonRush.UI
{
    /// <summary>
    /// Title screen. The backdrop is a small live 3D scene (campfire, frozen figures) with a slow
    /// camera orbit. Continue / New Game / Settings / Credits / Quit, with a confirmation before
    /// a new game erases an existing save.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public Transform orbitCenter;
        public Camera menuCamera;
        public float orbitSpeed = 5f;
        public float orbitRadius = 11f;
        public float orbitHeight = 6.5f;

        private RectTransform root;
        private GameObject mainPanel;
        private GameObject subWindow;
        private Text pressPrompt;
        private float angle = 30f;

        private void Start()
        {
            GameSettings.EnsureLoaded();
            UIFactory.LoadSkin();
            Core.TimeControl.SetPaused(false);
            Player.PlayerInputReader.Blocked = false;
            AudioManager.PlayMusic(Music.Menu);
            root = (RectTransform)UIFactory.CreateCanvas("MenuCanvas", 10, transform).transform;
            BuildMain();
        }

        private void Update()
        {
            if (menuCamera != null && orbitCenter != null)
            {
                angle += orbitSpeed * Time.unscaledDeltaTime;
                float a = angle * Mathf.Deg2Rad;
                Vector3 c = orbitCenter.position;
                menuCamera.transform.position = c + new Vector3(Mathf.Cos(a) * orbitRadius, orbitHeight, Mathf.Sin(a) * orbitRadius);
                menuCamera.transform.LookAt(c + Vector3.up * 1.2f + menuCamera.transform.right * 2.5f);
            }
            if (pressPrompt != null)
            {
                Color col = pressPrompt.color;
                col.a = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI / 1.6f));
                pressPrompt.color = col;
            }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame)
                        || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
            if (subWindow != null && back) CloseSub();
        }

        private void BuildMain()
        {
            mainPanel = UIFactory.Stretch(root, "Main").gameObject;

            Image scrim = UIFactory.Panel(mainPanel.transform, "Scrim", new Color(0.055f, 0.06f, 0.09f, 0.72f),
                new Vector2(0f, 0f), new Vector2(0.42f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            scrim.rectTransform.offsetMin = scrim.rectTransform.offsetMax = Vector2.zero;
            scrim.raycastTarget = false;

            Text title = UIFactory.Title(mainPanel.transform, "Title", "DUNGEON RUSH", 104, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 0.72f), new Vector2(0.6f, 0.72f), new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(0f, 140f));
            Text subtitle = UIFactory.Label(mainPanel.transform, "Subtitle", "Beneath the frozen castle of Aldren, one spark remains.", 30, UIFactory.Parchment, TextAnchor.MiddleLeft);
            UIFactory.Place(subtitle.rectTransform, new Vector2(0f, 0.72f), new Vector2(0.6f, 0.72f), new Vector2(0f, 0.5f), new Vector2(114f, -86f), new Vector2(0f, 44f));

            VerticalLayoutGroup col = UIFactory.Column(mainPanel.transform, "Buttons", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(110f, 30f), new Vector2(460f, 460f), 14f);
            bool hasSave = SaveSystem.Exists;
            if (hasSave) UIFactory.Button(col.transform, "Continue", Continue, new Vector2(460f, 70f));
            UIFactory.Button(col.transform, "New game", () => { if (hasSave) ConfirmNewGame(); else StartNew(); }, new Vector2(460f, 70f));
            UIFactory.Button(col.transform, "Settings", () => OpenSub(SettingsPanel.Build(root, CloseSub)), new Vector2(460f, 70f));
            UIFactory.Button(col.transform, "Credits", () => SceneFlow.Load(SceneNames.Credits), new Vector2(460f, 70f));
            UIFactory.Button(col.transform, "Quit", Quit, new Vector2(460f, 70f));

            float best = GameSettings.BestTime;
            string footer = best > 0f ? $"Best time: {GameSettings.FormatTime(best)}" : "A two-person student project · made in Unity";
            pressPrompt = UIFactory.Label(mainPanel.transform, "Footer", footer.ToUpperInvariant(), 22, UIFactory.Parchment, TextAnchor.LowerLeft);
            UIFactory.Place(pressPrompt.rectTransform, Vector2.zero, new Vector2(0.6f, 0f), Vector2.zero, new Vector2(114f, 40f), new Vector2(0f, 36f));

            Select(col.gameObject);
        }

        private void ConfirmNewGame()
        {
            Image w = UIFactory.Window(root, "Confirm", new Vector2(900f, 420f), "Start a new game?");
            Text body = UIFactory.Label(w.transform, "Body", "This erases your saved progress. Settings and best time are kept.", 28, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(body.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(-80f, 80f));
            Button keep = UIFactory.Button(w.transform, "Keep my save", CloseSub, new Vector2(340f, 66f));
            UIFactory.Place((RectTransform)keep.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-15f, 40f), new Vector2(340f, 66f));
            Button erase = UIFactory.Button(w.transform, "Erase save and start", StartNew, new Vector2(340f, 66f));
            UIFactory.Place((RectTransform)erase.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(15f, 40f), new Vector2(340f, 66f));
            OpenSub(w.gameObject);
        }

        private void OpenSub(GameObject window)
        {
            if (subWindow != null) Destroy(subWindow);
            subWindow = window;
            mainPanel.SetActive(false);
            AudioManager.Play(Sfx.UiOpen, 0.5f);
            Select(window);
        }

        private void CloseSub()
        {
            if (subWindow != null) Destroy(subWindow);
            subWindow = null;
            mainPanel.SetActive(true);
            Select(mainPanel);
        }

        private static void Select(GameObject go)
        {
            Selectable s = go.GetComponentInChildren<Selectable>();
            if (EventSystem.current != null && s != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        private void Continue()
        {
            if (!GameSession.LoadFromDisk()) { StartNew(); return; }
            string scene = GameSession.Data.scene;
            if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene)) scene = SceneNames.Act1;
            SceneFlow.Load(scene);
        }

        private void StartNew()
        {
            GameSession.NewGame();
            SceneFlow.Load(SceneNames.Act1);
        }

        private void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
