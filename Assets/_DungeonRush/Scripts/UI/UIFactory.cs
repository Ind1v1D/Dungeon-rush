using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using DungeonRush.Audio;

namespace DungeonRush.UI
{
    /// <summary>
    /// Builds uGUI widgets from code (canvas, panels, labels, buttons, sliders, toggles) in the
    /// game's style: dark stone panels, warm gold text. Swap in Kenney Fantasy UI Borders sprites
    /// by assigning PanelSprite / ButtonSprite.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color Gold = new Color(1f, 0.82f, 0.45f);
        public static readonly Color Parchment = new Color(0.95f, 0.9f, 0.8f);
        public static readonly Color PanelColor = new Color(0.06f, 0.06f, 0.09f, 0.92f);
        public static readonly Color ButtonColor = new Color(0.16f, 0.13f, 0.12f, 0.95f);
        public static readonly Color ButtonHover = new Color(0.42f, 0.28f, 0.12f, 1f);

        public static Sprite PanelSprite;
        public static Sprite ButtonSprite;
        public static Sprite FrameSprite;
        public static Sprite SlotSprite;
        public static Sprite DividerSprite;

        public static readonly Color FrameGold = new Color(0.86f, 0.66f, 0.34f, 0.95f);
        public static readonly Color FrameDim = new Color(0.55f, 0.47f, 0.38f, 0.8f);

        /// <summary>Sliced pixel-art borders are drawn at 2x so the ornaments read at 1080p.</summary>
        public const float BorderScale = 0.5f;

        /// <summary>Loads the Kenney Fantasy UI Borders sprites (assigned to GameAssets by the builder).</summary>
        public static void LoadSkin()
        {
            Systems.GameAssets a = Systems.GameAssets.Instance;
            if (a == null) return;
            if (PanelSprite == null) PanelSprite = a.uiPanel;
            if (ButtonSprite == null) ButtonSprite = a.uiPanel;
            if (FrameSprite == null) FrameSprite = a.uiFrame;
            if (SlotSprite == null) SlotSprite = a.uiSlot;
            if (DividerSprite == null) DividerSprite = a.uiDivider;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSkin() => PanelSprite = ButtonSprite = FrameSprite = SlotSprite = DividerSprite = null;

        /// <summary>A gold ornamental border laid over a panel (stretches to fill its parent).</summary>
        public static Image AddFrame(Transform panel, Color color, Sprite sprite = null, float inset = 0f)
        {
            Sprite sp = sprite != null ? sprite : FrameSprite;
            if (sp == null)
            {
                Outline o = panel.gameObject.GetComponent<Outline>();
                if (o == null) o = panel.gameObject.AddComponent<Outline>();
                o.effectColor = color;
                o.effectDistance = new Vector2(2f, -2f);
                return null;
            }
            RectTransform rt = Stretch(panel, "Frame", inset);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = BorderScale;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Dark ornate panel with a gold frame.</summary>
        public static Image FramedPanel(Transform parent, string name, Color fill, Color frame, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            Image p = Panel(parent, name, fill, anchorMin, anchorMax, pivot, position, size);
            p.raycastTarget = false;
            AddFrame(p.transform, frame);
            return p;
        }

        /// <summary>A horizontal ornament (Kenney divider) centred on 'position'. Mirror with a negative x scale.</summary>
        public static Image Divider(Transform parent, Vector2 anchor, Vector2 position, float width, Color color)
        {
            Image d = Panel(parent, "Divider", color, anchor, anchor, new Vector2(0.5f, 0.5f), position, new Vector2(width, DividerSprite != null ? 22f : 2f));
            d.sprite = DividerSprite != null ? DividerSprite : WhiteSprite;
            d.type = Image.Type.Simple;
            d.raycastTarget = false;
            return d;
        }

        /// <summary>
        /// HUD bar: dark trough, gradient fill, gold ornamental frame. Returns the fill (use fillAmount);
        /// the trough is fill.transform.parent.
        /// </summary>
        public static Image FramedBar(Transform parent, string name, Color fillColor, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, float pad = 5f)
        {
            Image bg = Panel(parent, name, new Color(0.02f, 0.02f, 0.03f, 0.88f), anchor, anchor, pivot, position, size);
            bg.sprite = WhiteSprite;
            bg.type = Image.Type.Simple;
            bg.raycastTarget = false;
            Image fill = Panel(bg.transform, "Fill", fillColor, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.rectTransform.offsetMin = new Vector2(pad, pad);
            fill.rectTransform.offsetMax = new Vector2(-pad, -pad);
            fill.sprite = Icons.BarGradient;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.raycastTarget = false;
            // Subtle top specular highlight strip for beveled RPG gauge depth.
            Image shine = Panel(bg.transform, "Shine", new Color(1f, 0.96f, 0.88f, 0.16f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            shine.rectTransform.offsetMin = new Vector2(pad, -pad - 3f);
            shine.rectTransform.offsetMax = new Vector2(-pad, -pad);
            shine.sprite = WhiteSprite;
            shine.type = Image.Type.Simple;
            shine.raycastTarget = false;
            AddFrame(bg.transform, FrameGold, FrameSprite, -5f);
            return fill;
        }

        public static Image Icon(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 position, float size)
        {
            RectTransform rt = Rect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), position, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Font titleFont, bodyFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFonts() => titleFont = bodyFont = null;

        /// <summary>Pirata One for titles; falls back to the built-in font if the file is missing.</summary>
        public static Font TitleFont
        {
            get
            {
                if (titleFont == null) titleFont = Resources.Load<Font>("Fonts/PirataOne-Regular");
                if (titleFont == null) titleFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return titleFont;
            }
        }

        /// <summary>Cormorant for all other text; falls back to the built-in font if the file is missing.</summary>
        public static Font BodyFont
        {
            get
            {
                if (bodyFont == null) bodyFont = Resources.Load<Font>("Fonts/Cormorant-SemiBold");
                if (bodyFont == null) bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return bodyFont;
            }
        }

        /// <summary>Alias of <see cref="BodyFont"/> for existing callers.</summary>
        public static Font Font => BodyFont;

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name, float margin = 0f)
        {
            RectTransform rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rt = Rect(parent, name, anchorMin, anchorMax, pivot, position, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (PanelSprite != null) { img.sprite = PanelSprite; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = BorderScale; }
            return img;
        }

        /// <summary>A centred window with a gold title bar line and smooth open transition.</summary>
        public static Image Window(Transform parent, string name, Vector2 size, string title)
        {
            Image w = Panel(parent, name, PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            AddFrame(w.transform, FrameGold);
            w.gameObject.AddComponent<WindowReveal>();
            if (!string.IsNullOrEmpty(title))
            {
                Text t = Title(w.transform, "Title", title, 44, Gold, TextAnchor.UpperCenter);
                Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(0f, 60f));
                var glow = t.gameObject.AddComponent<Outline>();
                glow.effectColor = new Color(0.45f, 0.2f, 0.02f, 0.8f);
                glow.effectDistance = new Vector2(2f, -2f);
                Image left = Divider(w.transform, new Vector2(0.5f, 1f), new Vector2(-size.x * 0.21f, -98f), size.x * 0.38f, FrameGold);
                left.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                Divider(w.transform, new Vector2(0.5f, 1f), new Vector2(size.x * 0.21f, -98f), size.x * 0.38f, FrameGold);
            }
            return w;
        }

        /// <summary>A heading label in Pirata One (no bold: the face has no bold weight).</summary>
        public static Text Title(Transform parent, string name, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Text t = Label(parent, name, text, size, color, anchor);
            t.font = TitleFont;
            t.fontStyle = FontStyle.Normal;
            return t;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = BodyFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        public static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static Button Button(Transform parent, string label, Action onClick, Vector2 size)
        {
            var go = new GameObject("Button_" + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = Color.white;
            if (ButtonSprite != null) { img.sprite = ButtonSprite; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = BorderScale; }
            var juice = go.AddComponent<ButtonJuice>();
            var b = go.AddComponent<Button>();
            ColorBlock cb = b.colors;
            cb.normalColor = ButtonColor;
            cb.highlightedColor = ButtonHover;
            cb.selectedColor = ButtonHover;
            cb.pressedColor = new Color(0.7f, 0.45f, 0.18f);
            cb.disabledColor = new Color(0.1f, 0.1f, 0.1f, 0.7f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.UiClick, 0.7f, 0.02f);
                onClick?.Invoke();
            });
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = size.x;
            le.preferredHeight = size.y;

            juice.frame = AddFrame(go.transform, FrameDim, FrameSprite, -2f);
            if (size.x >= 180f)
            {
                juice.marker = Icon(go.transform, "Marker", Icons.Diamond, new Color(Gold.r, Gold.g, Gold.b, 0f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), 16f);
            }

            Text t = Label(go.transform, "Label", label, 30, Parchment, TextAnchor.MiddleCenter);
            Place(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            juice.label = t;
            return b;
        }

        public static VerticalLayoutGroup Column(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, float spacing = 14f)
        {
            RectTransform rt = Rect(parent, name, anchorMin, anchorMax, pivot, position, size);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true;
            v.childControlHeight = false;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static Slider Slider(Transform parent, string label, float value, Action<float> onChanged)
        {
            RectTransform row = Rect(parent, "Row_" + label, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 52f));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            Text l = Label(row, "Label", label, 28, Parchment);
            Place(l.rectTransform, new Vector2(0f, 0f), new Vector2(0.40f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform sliderRt = Rect(row, "Slider", new Vector2(0.43f, 0.5f), new Vector2(0.88f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 22f));
            Image bg = sliderRt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.07f, 0.08f, 0.92f);
            bg.sprite = WhiteSprite;
            var s = sliderRt.gameObject.AddComponent<Slider>();

            RectTransform fillArea = Stretch(sliderRt, "FillArea", 3f);
            Image fill = Panel(fillArea, "Fill", new Color(0.92f, 0.58f, 0.2f), Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.sprite = Icons.BarGradient;
            fill.type = Image.Type.Simple;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            AddFrame(sliderRt, FrameDim, FrameSprite, -3f);

            RectTransform handleArea = Stretch(sliderRt, "HandleArea");
            Image handle = Panel(handleArea, "Handle", Gold, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 12f));
            handle.sprite = WhiteSprite;
            handle.type = Image.Type.Simple;

            Text pct = Label(row, "Pct", $"{Mathf.RoundToInt(value * 100f)}%", 24, Gold, TextAnchor.MiddleRight);
            Place(pct.rectTransform, new Vector2(0.89f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);

            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = value;
            s.onValueChanged.AddListener(v =>
            {
                pct.text = $"{Mathf.RoundToInt(v * 100f)}%";
                onChanged(v);
            });
            return s;
        }

        public static Toggle Toggle(Transform parent, string label, bool value, Action<bool> onChanged)
        {
            RectTransform row = Rect(parent, "Row_" + label, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 48f));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            Text l = Label(row, "Label", label, 28, Parchment);
            Place(l.rectTransform, new Vector2(0f, 0f), new Vector2(0.75f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

            Image pill = Panel(row, "Pill", value ? new Color(0.45f, 0.28f, 0.1f, 0.95f) : new Color(0.11f, 0.1f, 0.11f, 0.95f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(116f, 38f));
            Image pillFrame = AddFrame(pill.transform, value ? Gold : FrameDim, FrameSprite, -2f);
            Text stateText = Label(pill.transform, "State", value ? "ON" : "OFF", 22, value ? Gold : new Color(0.65f, 0.6f, 0.55f), TextAnchor.MiddleCenter);
            Place(stateText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            stateText.fontStyle = FontStyle.Bold;

            var t = row.gameObject.AddComponent<Toggle>();
            t.targetGraphic = pill;
            t.isOn = value;
            t.onValueChanged.AddListener(v =>
            {
                pill.color = v ? new Color(0.45f, 0.28f, 0.1f, 0.95f) : new Color(0.11f, 0.1f, 0.11f, 0.95f);
                if (pillFrame != null) pillFrame.color = v ? Gold : FrameDim;
                stateText.text = v ? "ON" : "OFF";
                stateText.color = v ? Gold : new Color(0.65f, 0.6f, 0.55f);
                AudioManager.Play(Sfx.UiClick, 0.6f, 0.02f);
                onChanged(v);
            });
            return t;
        }

        /// <summary>A plain horizontal bar: background + fill. Returns the fill image (use fillAmount).</summary>
        public static Image Bar(Transform parent, string name, Color fillColor, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            Image bg = Panel(parent, name, new Color(0f, 0f, 0f, 0.65f), anchor, anchor, pivot, position, size);
            bg.raycastTarget = false;
            bg.sprite = WhiteSprite;
            bg.type = Image.Type.Simple;
            Image fill = Panel(bg.transform, "Fill", fillColor, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.sprite = WhiteSprite;
            fill.raycastTarget = false;
            return fill;
        }

        private static Sprite white;

        /// <summary>Filled images need a sprite; this is a 4x4 white one made at runtime.</summary>
        public static Sprite WhiteSprite
        {
            get
            {
                if (white == null)
                {
                    var tex = new Texture2D(4, 4);
                    var px = new Color[16];
                    for (int i = 0; i < 16; i++) px[i] = Color.white;
                    tex.SetPixels(px);
                    tex.Apply();
                    white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                }
                return white;
            }
        }
    }

    /// <summary>Buttons swell slightly when hovered/selected, brighten their gold frame, and reveal a diamond marker.</summary>
    public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Image frame;
        public Image marker;
        public Text label;

        private bool hover, selected, pressed;

        private void Update()
        {
            bool active = hover || selected;
            float dt = Time.unscaledDeltaTime;
            float target = pressed ? 0.97f : active ? 1.035f : 1f;
            float s = Mathf.MoveTowards(transform.localScale.x, target, dt * 1.4f);
            transform.localScale = new Vector3(s, s, 1f);
            if (frame != null) frame.color = Color.Lerp(frame.color, active ? UIFactory.Gold : UIFactory.FrameDim, dt * 14f);
            if (label != null) label.color = Color.Lerp(label.color, active ? UIFactory.Gold : UIFactory.Parchment, dt * 14f);
            if (marker != null)
            {
                Color c = marker.color;
                c.a = Mathf.MoveTowards(c.a, active ? 1f : 0f, dt * 8f);
                marker.color = c;
                marker.rectTransform.localScale = Vector3.one * (0.7f + c.a * 0.3f);
            }
        }

        public void OnPointerEnter(PointerEventData e) => hover = true;
        public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;
        public void OnPointerDown(PointerEventData e) => pressed = true;
        public void OnPointerUp(PointerEventData e) => pressed = false;
    }

    /// <summary>Smooth fade + subtle scale-in transition when any modal window opens.</summary>
    public class WindowReveal : MonoBehaviour
    {
        private CanvasGroup group;
        private float t;

        private void Awake()
        {
            group = gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            transform.localScale = Vector3.one * 0.94f;
        }

        private void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Clamp01(t + Time.unscaledDeltaTime / 0.16f);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            if (group != null) group.alpha = ease;
            transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, ease);
        }
    }
}
