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
        private Image titleGlow;
        private CanvasGroup introGroup;
        private RectTransform introSlide;
        private float introT;
        private float angle = 30f;

        private struct MenuEmber
        {
            public RectTransform Rect;
            public Image Img;
            public float Speed;
            public float Drift;
            public float Phase;
            public float BaseAlpha;
        }
        private MenuEmber[] embers;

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
            float dt = Time.unscaledDeltaTime;
            if (menuCamera != null && orbitCenter != null)
            {
                angle += orbitSpeed * dt;
                float a = angle * Mathf.Deg2Rad;
                Vector3 c = orbitCenter.position;
                menuCamera.transform.position = c + new Vector3(Mathf.Cos(a) * orbitRadius, orbitHeight, Mathf.Sin(a) * orbitRadius);
                menuCamera.transform.LookAt(c + Vector3.up * 1.2f + menuCamera.transform.right * 2.5f);
            }
            if (introT < 1f && introGroup != null)
            {
                introT = Mathf.Clamp01(introT + dt / 0.55f);
                float ease = 1f - Mathf.Pow(1f - introT, 3f);
                introGroup.alpha = ease;
                if (introSlide != null) introSlide.anchoredPosition = new Vector2(Mathf.Lerp(-36f, 0f, ease), 0f);
            }
            if (titleGlow != null)
            {
                Color gc = titleGlow.color;
                gc.a = 0.24f + 0.1f * Mathf.Sin(Time.unscaledTime * 2.1f);
                titleGlow.color = gc;
            }
            if (pressPrompt != null)
            {
                Color col = pressPrompt.color;
                col.a = 0.58f + 0.36f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI / 2.2f));
                pressPrompt.color = col;
            }
            if (embers != null)
            {
                for (int i = 0; i < embers.Length; i++)
                {
                    ref MenuEmber e = ref embers[i];
                    if (e.Rect == null) continue;
                    Vector2 p = e.Rect.anchoredPosition;
                    p.y += e.Speed * dt;
                    p.x += Mathf.Sin(Time.unscaledTime * 1.1f + e.Phase) * e.Drift * dt;
                    if (p.y > 1140f) { p.y = -40f; p.x = Random.Range(40f, 1880f); }
                    e.Rect.anchoredPosition = p;
                    Color c = e.Img.color;
                    c.a = e.BaseAlpha * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 2.6f + e.Phase));
                    e.Img.color = c;
                }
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

            // Smooth edge vignette + soft left-to-right gradient scrim (blends seamlessly into the 3D campfire).
            Image vig = UIFactory.Panel(mainPanel.transform, "Vignette", new Color(0.02f, 0.015f, 0.03f, 0.62f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            vig.sprite = Icons.Vignette;
            vig.type = Image.Type.Simple;
            vig.rectTransform.offsetMin = vig.rectTransform.offsetMax = Vector2.zero;
            vig.raycastTarget = false;

            Image scrim = UIFactory.Panel(mainPanel.transform, "Scrim", new Color(0.035f, 0.035f, 0.055f, 0.94f),
                new Vector2(0f, 0f), new Vector2(0.64f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            scrim.sprite = Icons.HorizontalFade;
            scrim.type = Image.Type.Simple;
            scrim.rectTransform.offsetMin = scrim.rectTransform.offsetMax = Vector2.zero;
            scrim.raycastTarget = false;

            // Subtle floating golden ember motes rising across the title screen.
            Transform moteLayer = UIFactory.Stretch(mainPanel.transform, "Embers");
            embers = new MenuEmber[18];
            for (int i = 0; i < embers.Length; i++)
            {
                float sz = Random.Range(6f, 15f);
                Color moteColor = Color.Lerp(new Color(1f, 0.52f, 0.14f), UIFactory.Gold, Random.value);
                float alpha = Random.Range(0.22f, 0.55f);
                moteColor.a = alpha;
                Image img = UIFactory.Icon(moteLayer, "Mote", Icons.Glow, moteColor, Vector2.zero, new Vector2(Random.Range(40f, 1880f), Random.Range(0f, 1080f)), sz);
                embers[i] = new MenuEmber
                {
                    Rect = img.rectTransform,
                    Img = img,
                    Speed = Random.Range(22f, 52f),
                    Drift = Random.Range(10f, 26f),
                    Phase = Random.Range(0f, 6.28f),
                    BaseAlpha = alpha,
                };
            }

            introSlide = UIFactory.Stretch(mainPanel.transform, "Content");
            introGroup = introSlide.gameObject.AddComponent<CanvasGroup>();
            introGroup.alpha = 0f;
            introT = 0f;

            // Hero title crest with warm glow, flame emblem, ornate gold dividers, and italic subtitle.
            titleGlow = UIFactory.Icon(introSlide, "TitleGlow", Icons.Glow, new Color(1f, 0.55f, 0.16f, 0.3f),
                new Vector2(0f, 0.78f), new Vector2(340f, 0f), 540f);
            titleGlow.preserveAspect = false;
            titleGlow.rectTransform.sizeDelta = new Vector2(680f, 240f);

            UIFactory.Icon(introSlide, "CrestFlame", Icons.Flame, new Color(1f, 0.68f, 0.25f, 0.9f),
                new Vector2(0f, 0.88f), new Vector2(126f, 0f), 30f);
            Text eyebrow = UIFactory.Label(introSlide, "Eyebrow", "CHRONICLES OF ALDREN", 20, UIFactory.FrameGold, TextAnchor.MiddleLeft);
            UIFactory.Place(eyebrow.rectTransform, new Vector2(0f, 0.88f), new Vector2(0.5f, 0.88f), new Vector2(0f, 0.5f), new Vector2(150f, 0f), new Vector2(0f, 32f));
            eyebrow.fontStyle = FontStyle.Bold;

            Text title = UIFactory.Title(introSlide, "Title", "DUNGEON RUSH", 108, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 0.77f), new Vector2(0.6f, 0.77f), new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(0f, 140f));
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.35f, 0.14f, 0.02f, 0.85f);
            titleOutline.effectDistance = new Vector2(3f, -3f);

            Image divL = UIFactory.Divider(introSlide, new Vector2(0f, 0.70f), new Vector2(215f, 0f), 205f, UIFactory.FrameGold);
            divL.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            UIFactory.Icon(introSlide, "DivGem", Icons.Diamond, UIFactory.Gold, new Vector2(0f, 0.70f), new Vector2(335f, 0f), 14f);
            UIFactory.Divider(introSlide, new Vector2(0f, 0.70f), new Vector2(455f, 0f), 205f, UIFactory.FrameGold);

            Text subtitle = UIFactory.Label(introSlide, "Subtitle", "Beneath the frozen castle of Aldren, one spark remains.", 28, UIFactory.Parchment, TextAnchor.MiddleLeft);
            UIFactory.Place(subtitle.rectTransform, new Vector2(0f, 0.655f), new Vector2(0.6f, 0.655f), new Vector2(0f, 0.5f), new Vector2(114f, 0f), new Vector2(0f, 44f));
            subtitle.fontStyle = FontStyle.Italic;

            VerticalLayoutGroup col = UIFactory.Column(introSlide, "Buttons", new Vector2(0f, 0.57f), new Vector2(0f, 0.57f), new Vector2(0f, 1f), new Vector2(110f, 0f), new Vector2(470f, 480f), 14f);
            SaveData preview = SaveSystem.Exists ? SaveSystem.Read() : null;
            bool hasSave = preview != null;
            if (hasSave)
            {
                Button cont = UIFactory.Button(col.transform, "Continue", Continue, new Vector2(470f, 82f));
                Text contLabel = cont.GetComponentInChildren<Text>();
                if (contLabel != null) contLabel.rectTransform.anchoredPosition = new Vector2(0f, 12f);
                string actName = preview.scene == SceneNames.Act3 ? "Act III: Hollow Throne"
                    : preview.scene == SceneNames.Act2 ? "Act II: Molten Forge" : "Act I: Crownhall";
                string summary = $"{actName}  ·  {preview.embers} Embers  ·  {GameSettings.FormatTime(preview.playTime)}";
                Text meta = UIFactory.Label(cont.transform, "SaveMeta", summary, 19, new Color(0.88f, 0.78f, 0.58f), TextAnchor.MiddleCenter);
                UIFactory.Place(meta.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), Vector2.zero);
            }
            UIFactory.Button(col.transform, "New Game", () => { if (hasSave) ConfirmNewGame(); else StartNew(); }, new Vector2(470f, 68f));
            UIFactory.Button(col.transform, "Settings", () => OpenSub(SettingsPanel.Build(root, CloseSub)), new Vector2(470f, 68f));
            UIFactory.Button(col.transform, "Credits", () => SceneFlow.Load(SceneNames.Credits), new Vector2(470f, 68f));
            UIFactory.Button(col.transform, "Quit", Quit, new Vector2(470f, 68f));

            float best = GameSettings.BestTime;
            string footer = best > 0f ? $"Best Time: {GameSettings.FormatTime(best)}" : "Use Mouse + WASD or Gamepad";
            pressPrompt = UIFactory.Label(introSlide, "Footer", footer.ToUpperInvariant(), 20, UIFactory.Parchment, TextAnchor.LowerLeft);
            UIFactory.Place(pressPrompt.rectTransform, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(114f, 38f), new Vector2(0f, 34f));

            Text credit = UIFactory.Label(introSlide, "Credit", "ASSYLZHAN & YERDAULET", 18, new Color(0.75f, 0.68f, 0.58f, 0.8f), TextAnchor.LowerRight);
            UIFactory.Place(credit.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-42f, 38f), new Vector2(0f, 30f));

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
