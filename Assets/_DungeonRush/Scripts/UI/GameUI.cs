using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DungeonRush.Audio;
using DungeonRush.Core;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Story;
using DungeonRush.Systems;
using DungeonRush.World;

namespace DungeonRush.UI
{
    /// <summary>
    /// Everything on screen during play, built from code with uGUI:
    /// HUD (health, stamina, flasks, embers, weapons, abilities), boss bar, enemy bars, damage
    /// numbers, prompts/toasts/hints/banners, the dialogue box, the death screen, and the modal
    /// menus (pause, settings, codex, controls, campfire upgrades, shrine, notes, the final choice).
    /// Accessibility: text >= 22 px at 1080p, light text on dark panels (> 4.5:1), every menu works
    /// with keyboard/gamepad (first button auto-selected, Esc/Start goes back), and no state is
    /// shown by colour alone (the equipped weapon also gets a frame and a label).
    /// </summary>
    public class GameUI : MonoBehaviour, DialogueBox.IView
    {
        public static GameUI Instance { get; private set; }

        private RectTransform root;
        private RectTransform hud;

        private Image hpFill, hpLag, staminaFill, staminaFrame, bossFill, bossLag, bossHeatFill, chargeFill;
        private Image dangerVignette, dialogueGem;
        private Text hpText, flaskText, emberText, emberGainText, timerText, actLabel, arenaText, boonText;
        private Text bossName, bossPhase;
        private GameObject bossGroup, bossHeatGroup, chargeGroup, arenaGroup, boonBadge;
        private CanvasGroup hudGroup;
        private Image emblemIcon, emblemGlow, emberIcon, emberGlow;
        private RectTransform emberGroup;
        private readonly List<Image> flaskIcons = new List<Image>();
        private readonly Image[] slotFrames = new Image[3];
        private readonly Image[] slotIcons = new Image[3];
        private readonly Image[] slotGlows = new Image[3];
        private readonly Text[] slotLabels = new Text[3];
        private readonly RectTransform[] slotRoots = new RectTransform[3];
        private AbilityWidget dashWidget, parryWidget, novaWidget;
        private AbilityWidget[] abilityWidgets;
        private StaffWeapon staff;
        private int shownEmbers = -1, lastRawEmbers = -1, emberGainAccum;
        private float emberCountF, emberGainAt = -10f;
        private float lastPlayerHp = -1f, hitVignetteAlpha;

        private class AbilityWidget
        {
            public GameObject Root;
            public Image Icon, Cooldown, Frame, Glow;
            public Text Key, State;
            public bool WasReady = true;
            public float ReadyFlashAt = -10f;
        }

        private Text promptText, toastText, hintText, bannerText;
        private Image hintPanel, toastPanel;

        private GameObject dialoguePanel;
        private Text dialogueSpeaker, dialogueBody, dialogueContinue;

        private GameObject deathOverlay;

        private readonly List<Image> enemyBars = new List<Image>();
        private readonly List<DamageNumber> numbers = new List<DamageNumber>();
        private int nextNumber;

        private readonly List<Modal> modals = new List<Modal>();

        private struct Modal
        {
            public GameObject Window;
            public bool Pauses;
            public bool Closable;
            public Action OnClose;
        }

        private class DamageNumber
        {
            public Text Text;
            public Vector3 World;
            public float Start = -10f;
            public bool Big;
        }

        private struct DialogueRequest
        {
            public Line[] Lines;
            public bool Modal;
            public Action OnDone;
        }

        private readonly Queue<DialogueRequest> dialogueQueue = new Queue<DialogueRequest>();
        private DialogueRequest currentDialogue;
        private int lineIndex = -1;
        private float lineStart;
        private bool dialogueModalBlocking;

        private PlayerController player;
        private PlayerStamina stamina;
        private PlayerFlask flask;
        private WeaponSwitcher switcher;
        private BowWeapon bow;
        private PlayerAbilities abilities;
        private Camera cam;
        private float displayedHp = 1f, displayedBoss = 1f;

        public bool IsBusy => lineIndex >= 0 || dialogueQueue.Count > 0;

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("GameUI");
            go.AddComponent<GameUI>();
        }

        public static void OpenUpgradeMenu() { if (Instance != null) Instance.BuildUpgradeMenu(); }
        public static void OpenShrineMenu() { if (Instance != null) Instance.BuildShrineMenu(); }
        public static void ShowNote(NoteEntry note) { if (Instance != null) Instance.BuildNoteReader(note); }

        public static void ShowChoice(string title, string prompt, string a, string b, Action<int> onChoose)
        {
            if (Instance != null) Instance.BuildChoice(title, prompt, a, b, onChoose);
            else onChoose?.Invoke(1);
        }

        private void Awake()
        {
            Instance = this;
            DialogueBox.View = this;
            DamageNumbers.Handler = SpawnNumber;
            UIFactory.LoadSkin();
            Canvas c = UIFactory.CreateCanvas("HUDCanvas", 10, transform);
            root = (RectTransform)c.transform;
            BuildHud();
            BuildMessages();
            BuildDialogue();
            BuildDeath();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (ReferenceEquals(DialogueBox.View, this)) DialogueBox.View = null;
            DamageNumbers.Handler = null;
            PlayerInputReader.Blocked = false;
            if (TimeControl.Exists) TimeControl.SetPaused(false);
        }

        private void Update()
        {
            BindPlayer();
            HandleBackButton();
            UpdateHud();
            UpdateBoss();
            UpdateMessages();
            UpdateDialogue();
            UpdateEnemyBars();
            UpdateNumbers();
            deathOverlay.SetActive(GameManager.Instance != null && GameManager.Instance.IsPlayerDownMessageVisible);
            PlayerInputReader.Blocked = modals.Count > 0 || dialogueModalBlocking || deathOverlay.activeSelf || Cutscene.Active || SceneFlow.IsLoading;
        }

        private void BindPlayer()
        {
            if (cam == null) cam = Camera.main;
            if (player == PlayerController.Instance && player != null) return;
            player = PlayerController.Instance;
            if (player == null) return;
            player.TryGetComponent(out stamina);
            player.TryGetComponent(out flask);
            player.TryGetComponent(out switcher);
            player.TryGetComponent(out bow);
            player.TryGetComponent(out abilities);
            player.TryGetComponent(out staff);
        }

        private static readonly Color HpRed = new Color(0.86f, 0.2f, 0.16f);
        private static readonly Color StaminaGreen = new Color(0.5f, 0.82f, 0.32f);
        private static readonly Color EmberOrange = new Color(1f, 0.55f, 0.18f);
        private static readonly Color Dim = new Color(0.45f, 0.42f, 0.4f, 0.7f);

        private void BuildHud()
        {
            hud = UIFactory.Stretch(root, "HUD");
            hudGroup = hud.gameObject.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = false;
            Vector2 tl = new Vector2(0f, 1f);

            // Fullscreen edge vignette for damage hit-flash and low-health crimson heartbeat.
            dangerVignette = UIFactory.Panel(hud, "DangerVignette", new Color(0.75f, 0.05f, 0.04f, 0f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            dangerVignette.sprite = Icons.Vignette;
            dangerVignette.type = Image.Type.Simple;
            dangerVignette.rectTransform.offsetMin = dangerVignette.rectTransform.offsetMax = Vector2.zero;
            dangerVignette.raycastTarget = false;

            Image shade = UIFactory.Icon(hud, "Shade", Icons.Glow, new Color(0f, 0f, 0f, 0.75f), tl, new Vector2(260f, -90f), 900f);
            shade.preserveAspect = false;
            shade.rectTransform.sizeDelta = new Vector2(980f, 420f);

            Image emblem = UIFactory.Panel(hud, "Emblem", new Color(0.07f, 0.05f, 0.05f, 0.95f), tl, tl, tl, new Vector2(24f, -22f), new Vector2(112f, 112f));
            emblem.raycastTarget = false;
            emblemGlow = UIFactory.Icon(emblem.transform, "Glow", Icons.Glow, new Color(1f, 0.5f, 0.15f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, 120f);
            emblemIcon = UIFactory.Icon(emblem.transform, "Spark", Icons.Flame, EmberOrange, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), 64f);
            UIFactory.AddFrame(emblem.transform, UIFactory.FrameGold, UIFactory.SlotSprite, -6f);

            hpLag = UIFactory.FramedBar(hud, "HealthBar", new Color(1f, 0.92f, 0.75f, 0.85f), tl, tl, new Vector2(156f, -30f), new Vector2(440f, 36f));
            hpFill = AddOverlayFill(hpLag.transform.parent, HpRed, 5f);
            UIFactory.Icon(hpLag.transform.parent, "Heart", Icons.Heart, new Color(1f, 0.85f, 0.8f), new Vector2(0f, 0.5f), new Vector2(-2f, 0f), 30f).transform.SetAsLastSibling();
            hpText = UIFactory.Label(hpLag.transform.parent, "HP", "100 / 100", 22, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(hpText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            hpText.fontStyle = FontStyle.Bold;

            staminaFill = UIFactory.FramedBar(hud, "StaminaBar", StaminaGreen, tl, tl, new Vector2(156f, -76f), new Vector2(340f, 20f), 4f);
            Transform sf = staminaFill.transform.parent.Find("Frame");
            if (sf != null) staminaFrame = sf.GetComponent<Image>();
            UIFactory.Icon(staminaFill.transform.parent, "Bolt", Icons.Bolt, new Color(0.85f, 1f, 0.7f), new Vector2(0f, 0.5f), new Vector2(-2f, 0f), 24f).transform.SetAsLastSibling();

            RectTransform flasks = UIFactory.Rect(hud, "Flasks", tl, tl, tl, new Vector2(156f, -104f), new Vector2(440f, 40f));
            flaskText = UIFactory.Label(flasks, "Key", "[F]", 22, new Color(0.85f, 0.8f, 0.7f), TextAnchor.MiddleLeft);
            UIFactory.Place(flaskText.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(50f, 0f));

            emberGroup = UIFactory.Rect(hud, "Embers", tl, tl, tl, new Vector2(30f, -146f), new Vector2(320f, 48f));
            emberGlow = UIFactory.Icon(emberGroup, "Glow", Icons.Glow, new Color(1f, 0.65f, 0.2f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), 70f);
            emberIcon = UIFactory.Icon(emberGroup, "Coin", Icons.Coin, new Color(1f, 0.76f, 0.3f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), 40f);
            emberText = UIFactory.Label(emberGroup, "Count", "0", 32, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(emberText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(52f, 0f), new Vector2(-52f, 0f));
            emberText.fontStyle = FontStyle.Bold;
            emberGainText = UIFactory.Label(emberGroup, "Gain", "", 24, new Color(1f, 0.88f, 0.45f, 0f), TextAnchor.MiddleLeft);
            UIFactory.Place(emberGainText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(156f, 0f), new Vector2(-156f, 0f));
            emberGainText.fontStyle = FontStyle.Bold;

            // Persistent Shrine Boon pill under the ember counter (only visible when a blessing is active).
            Image boonPlate = UIFactory.FramedPanel(hud, "BoonBadge", new Color(0.1f, 0.07f, 0.04f, 0.88f), UIFactory.FrameGold,
                tl, tl, tl, new Vector2(28f, -202f), new Vector2(270f, 38f));
            boonBadge = boonPlate.gameObject;
            UIFactory.Icon(boonPlate.transform, "Icon", Icons.Diamond, UIFactory.Gold, new Vector2(0f, 0.5f), new Vector2(20f, 0f), 18f);
            boonText = UIFactory.Label(boonPlate.transform, "Text", "", 20, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(boonText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(-42f, 0f));
            boonBadge.SetActive(false);

            // Subtle dark gradient dock backing behind bottom-left weapons and abilities.
            Image dock = UIFactory.Panel(hud, "ActionDock", new Color(0.03f, 0.03f, 0.05f, 0.72f), Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0f, 0f), new Vector2(760f, 178f));
            dock.sprite = Icons.HorizontalFade;
            dock.type = Image.Type.Simple;
            dock.raycastTarget = false;

            string[] names = { "Sword", "Bow", "Staff" };
            Sprite[] icons = { Icons.Sword, Icons.Bow, Icons.Staff };
            for (int i = 0; i < 3; i++)
            {
                Vector2 bl = Vector2.zero;
                RectTransform slot = UIFactory.Rect(hud, "Slot" + i, bl, bl, new Vector2(0.5f, 0f), new Vector2(84f + i * 116f, 58f), new Vector2(100f, 100f));
                slotRoots[i] = slot;
                slotGlows[i] = UIFactory.Icon(slot, "ActiveGlow", Icons.Glow, new Color(1f, 0.68f, 0.22f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, 152f);
                Image fill = UIFactory.Panel(slot, "Fill", new Color(0.06f, 0.05f, 0.06f, 0.92f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                fill.rectTransform.offsetMin = new Vector2(4f, 4f);
                fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
                fill.raycastTarget = false;
                slotIcons[i] = UIFactory.Icon(slot, "Icon", icons[i], UIFactory.Parchment, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 62f);
                slotFrames[i] = UIFactory.AddFrame(slot, UIFactory.FrameDim, UIFactory.SlotSprite, -4f);
                Image keyBadge = UIFactory.Panel(slot, "KeyCap", new Color(0.08f, 0.06f, 0.05f, 0.95f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -6f), new Vector2(26f, 26f));
                keyBadge.sprite = UIFactory.WhiteSprite;
                keyBadge.raycastTarget = false;
                UIFactory.AddFrame(keyBadge.transform, UIFactory.FrameDim, UIFactory.SlotSprite, -1f);
                Text key = UIFactory.Label(keyBadge.transform, "Key", (i + 1).ToString(), 18, UIFactory.Gold, TextAnchor.MiddleCenter);
                UIFactory.Place(key.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                key.fontStyle = FontStyle.Bold;
                Text label = UIFactory.Label(slot, "Name", names[i], 22, UIFactory.Parchment, TextAnchor.UpperCenter);
                UIFactory.Place(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(40f, 30f));
                slotLabels[i] = label;
            }

            dashWidget = BuildAbility("Dash", Icons.Flame, "Shift", new Vector2(420f, 58f));
            parryWidget = BuildAbility("Parry", Icons.Shield, "R", new Vector2(510f, 58f));
            novaWidget = BuildAbility("Nova", Icons.Staff, "RMB", new Vector2(600f, 58f));
            abilityWidgets = new[] { dashWidget, parryWidget, novaWidget };

            Vector2 c = new Vector2(0.5f, 0.5f);
            chargeFill = UIFactory.FramedBar(hud, "BowCharge", UIFactory.Gold, c, c, new Vector2(0f, -96f), new Vector2(160f, 16f), 3f);
            chargeGroup = chargeFill.transform.parent.gameObject;

            actLabel = UIFactory.Label(hud, "ActLabel", "", 20, UIFactory.FrameGold, TextAnchor.UpperRight);
            UIFactory.Place(actLabel.rectTransform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-30f, -22f), new Vector2(420f, 30f));
            actLabel.fontStyle = FontStyle.Bold;

            timerText = UIFactory.Label(hud, "Timer", "", 26, UIFactory.Parchment, TextAnchor.UpperRight);
            UIFactory.Place(timerText.rectTransform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-30f, -52f), new Vector2(300f, 38f));

            Image arenaPlate = UIFactory.FramedPanel(hud, "ArenaPlate", new Color(0.12f, 0.03f, 0.02f, 0.85f), UIFactory.FrameGold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(460f, 56f));
            arenaGroup = arenaPlate.gameObject;
            arenaText = UIFactory.Label(arenaPlate.transform, "Arena", "", 26, new Color(1f, 0.8f, 0.65f), TextAnchor.MiddleCenter);
            UIFactory.Place(arenaText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Vector2 tc = new Vector2(0.5f, 1f);
            bossLag = UIFactory.FramedBar(hud, "BossBar", new Color(1f, 0.92f, 0.75f, 0.85f), tc, tc, new Vector2(0f, -112f), new Vector2(680f, 28f));
            bossFill = AddOverlayFill(bossLag.transform.parent, new Color(0.72f, 0.16f, 0.5f), 5f);
            bossGroup = bossLag.transform.parent.gameObject;
            bossName = UIFactory.Title(bossGroup.transform, "Name", "", 34, UIFactory.Gold, TextAnchor.LowerCenter);
            UIFactory.Place(bossName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(0f, 40f));
            Image dl = UIFactory.Divider(bossGroup.transform, new Vector2(0.5f, 1f), new Vector2(-240f, 26f), 160f, UIFactory.FrameGold);
            dl.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            UIFactory.Divider(bossGroup.transform, new Vector2(0.5f, 1f), new Vector2(240f, 26f), 160f, UIFactory.FrameGold);

            // Dedicated Heat Bar for The Forgemaster, displayed directly below the Boss HP bar.
            bossHeatFill = UIFactory.FramedBar(bossGroup.transform, "HeatBar", new Color(1f, 0.45f, 0.1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(500f, 16f), 3f);
            bossHeatGroup = bossHeatFill.transform.parent.gameObject;
            UIFactory.Icon(bossHeatGroup.transform, "HeatIcon", Icons.Flame, EmberOrange, new Vector2(0f, 0.5f), new Vector2(-18f, 0f), 26f);
            bossHeatGroup.SetActive(false);

            bossPhase = UIFactory.Label(bossGroup.transform, "Phase", "", 22, UIFactory.Parchment, TextAnchor.UpperCenter);
            UIFactory.Place(bossPhase.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(0f, 30f));
            bossGroup.SetActive(false);

            for (int i = 0; i < 16; i++)
            {
                Image bar = UIFactory.Bar(hud, "EnemyBar", new Color(0.95f, 0.55f, 0.15f), c, c, Vector2.zero, new Vector2(90f, 12f));
                bar.sprite = Icons.BarGradient;
                bar.transform.parent.gameObject.SetActive(false);
                enemyBars.Add(bar);
            }

            for (int i = 0; i < 24; i++)
            {
                Text t = UIFactory.Label(hud, "Dmg", "", 28, Color.white, TextAnchor.MiddleCenter);
                UIFactory.Place(t.rectTransform, c, c, c, Vector2.zero, new Vector2(160f, 50f));
                t.fontStyle = FontStyle.Bold;
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.25f, 0.05f, 0f, 0.9f);
                o.effectDistance = new Vector2(2f, -2f);
                t.gameObject.SetActive(false);
                numbers.Add(new DamageNumber { Text = t });
            }
        }

        private AbilityWidget BuildAbility(string name, Sprite icon, string key, Vector2 pos)
        {
            var w = new AbilityWidget();
            RectTransform r = UIFactory.Rect(hud, "Ability_" + name, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), pos, new Vector2(76f, 76f));
            w.Root = r.gameObject;
            w.Glow = UIFactory.Icon(r, "Glow", Icons.Glow, new Color(1f, 0.7f, 0.3f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, 130f);
            Image fill = UIFactory.Panel(r, "Fill", new Color(0.06f, 0.05f, 0.06f, 0.9f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            fill.raycastTarget = false;
            w.Icon = UIFactory.Icon(r, "Icon", icon, EmberOrange, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), 46f);
            w.Cooldown = UIFactory.Icon(r, "Cooldown", UIFactory.WhiteSprite, new Color(0f, 0f, 0f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, 68f);
            w.Cooldown.preserveAspect = false;
            w.Cooldown.type = Image.Type.Filled;
            w.Cooldown.fillMethod = Image.FillMethod.Radial360;
            w.Cooldown.fillOrigin = (int)Image.Origin360.Top;
            w.Cooldown.fillClockwise = false;
            w.Frame = UIFactory.AddFrame(r, UIFactory.FrameGold, UIFactory.SlotSprite, -4f);
            Image keyPill = UIFactory.Panel(r, "KeyCap", new Color(0.08f, 0.06f, 0.05f, 0.94f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(64f, 24f));
            keyPill.sprite = UIFactory.WhiteSprite;
            keyPill.raycastTarget = false;
            UIFactory.AddFrame(keyPill.transform, UIFactory.FrameDim, UIFactory.SlotSprite, -1f);
            w.Key = UIFactory.Label(keyPill.transform, "Key", key, 18, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(w.Key.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            w.Key.fontStyle = FontStyle.Bold;
            w.State = UIFactory.Label(r, "State", "", 22, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(w.State.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            w.State.fontStyle = FontStyle.Bold;
            w.Root.SetActive(false);
            return w;
        }

        private static void UpdateAbility(AbilityWidget w, bool unlocked, float cooldown01, float remainingSeconds)
        {
            w.Root.SetActive(unlocked);
            if (!unlocked) return;
            bool ready = cooldown01 <= 0f;
            w.Cooldown.fillAmount = cooldown01;
            w.Icon.color = ready ? EmberOrange : new Color(0.6f, 0.55f, 0.5f);
            w.State.text = ready ? "" : Mathf.CeilToInt(Mathf.Max(0.1f, remainingSeconds)).ToString();
            if (ready && !w.WasReady) w.ReadyFlashAt = Time.unscaledTime;
            w.WasReady = ready;
            float flash = 1f - Mathf.Clamp01((Time.unscaledTime - w.ReadyFlashAt) / 0.6f);
            w.Glow.color = new Color(1f, 0.7f, 0.3f, ready ? 0.15f + flash * 0.75f : 0f);
            w.Root.transform.localScale = Vector3.one * (1f + flash * 0.15f);
            if (w.Frame != null) w.Frame.color = ready ? UIFactory.FrameGold : UIFactory.FrameDim;
        }

        private static Image AddOverlayFill(Transform bg, Color color, float pad = 3f)
        {
            Image fill = UIFactory.Panel(bg, "FillFront", color, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.rectTransform.offsetMin = new Vector2(pad, pad);
            fill.rectTransform.offsetMax = new Vector2(-pad, -pad);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.sprite = Icons.BarGradient;
            fill.raycastTarget = false;
            Transform frame = bg.Find("Frame");
            if (frame != null) frame.SetAsLastSibling();
            return fill;
        }

        private void SyncFlaskIcons(int max)
        {
            if (flaskIcons.Count == max) return;
            foreach (Image i in flaskIcons) if (i != null) Destroy(i.gameObject);
            flaskIcons.Clear();
            Transform parent = flaskText.transform.parent;
            for (int i = 0; i < max; i++)
            {
                Image icon = UIFactory.Icon(parent, "Flask" + i, Icons.Flask, EmberOrange, new Vector2(0f, 0.5f), new Vector2(64f + i * 36f, 0f), 32f);
                flaskIcons.Add(icon);
            }
        }

        private void UpdateHud()
        {
            bool show = player != null;
            hud.gameObject.SetActive(show);
            if (!show) return;
            hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, Cutscene.Active ? 0f : 1f, Time.unscaledDeltaTime * 3f);

            Health h = player.Health;
            float target = h.Normalized;
            if (lastPlayerHp >= 0f && h.Current < lastPlayerHp - 0.5f) hitVignetteAlpha = 0.55f;
            lastPlayerHp = h.Current;
            hitVignetteAlpha = Mathf.MoveTowards(hitVignetteAlpha, 0f, Time.unscaledDeltaTime * 1.4f);

            displayedHp = Mathf.MoveTowards(displayedHp, target, Time.unscaledDeltaTime * (displayedHp > target ? 0.6f : 3f));
            hpFill.fillAmount = Mathf.MoveTowards(hpFill.fillAmount, target, Time.unscaledDeltaTime * 4f);
            hpLag.fillAmount = Mathf.Max(displayedHp, hpFill.fillAmount);
            hpText.text = $"{Mathf.CeilToInt(h.Current)} / {Mathf.CeilToInt(h.Max)}";

            float rate = Mathf.Lerp(5.5f, 1.4f, target);
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * rate)), 6f);
            emblemIcon.rectTransform.localScale = Vector3.one * (1f + beat * (target < 0.3f ? 0.22f : 0.08f));
            emblemIcon.color = Color.Lerp(EmberOrange, new Color(1f, 0.25f, 0.15f), target < 0.3f ? 0.6f : 0f);
            emblemGlow.color = new Color(1f, 0.5f, 0.15f, 0.35f + beat * 0.45f);

            if (dangerVignette != null)
            {
                float lowHpAlpha = target < 0.3f && !player.IsDead ? (0.18f + beat * 0.28f) * (1f - target / 0.3f) : 0f;
                dangerVignette.color = new Color(0.75f, 0.05f, 0.04f, Mathf.Max(lowHpAlpha, hitVignetteAlpha));
            }

            if (stamina != null)
            {
                staminaFill.fillAmount = Mathf.MoveTowards(staminaFill.fillAmount, stamina.Normalized, Time.unscaledDeltaTime * 4f);
                bool flash = Time.unscaledTime < HudMessages.StaminaFlashUntil;
                staminaFill.color = flash ? new Color(1f, 0.3f, 0.2f) : StaminaGreen;
                if (staminaFrame != null) staminaFrame.color = flash ? new Color(1f, 0.35f, 0.2f) : UIFactory.FrameGold;
            }

            if (flask != null)
            {
                SyncFlaskIcons(flask.maxCharges);
                for (int i = 0; i < flaskIcons.Count; i++)
                {
                    bool full = i < flask.Charges;
                    flaskIcons[i].sprite = full ? Icons.Flask : Icons.DiamondHollow;
                    flaskIcons[i].color = full ? EmberOrange : Dim;
                    flaskIcons[i].rectTransform.sizeDelta = Vector2.one * (full ? 32f : 20f);
                }
            }

            int embers = GameSession.Embers;
            if (lastRawEmbers >= 0 && embers > lastRawEmbers)
            {
                float elapsedGain = Time.unscaledTime - emberGainAt;
                emberGainAccum = elapsedGain < 1.1f ? emberGainAccum + (embers - lastRawEmbers) : (embers - lastRawEmbers);
                emberGainAt = Time.unscaledTime;
            }
            lastRawEmbers = embers;

            if (shownEmbers < 0) emberCountF = embers;
            emberCountF = Mathf.MoveTowards(emberCountF, embers, Time.unscaledDeltaTime * Mathf.Max(20f, Mathf.Abs(embers - emberCountF) * 4f));
            int display = Mathf.RoundToInt(emberCountF);
            if (display != shownEmbers) { shownEmbers = display; emberText.text = display.ToString(); }
            float pop = 1f - Mathf.Clamp01((Time.unscaledTime - HudMessages.EmbersPulseAt) / 0.35f);
            emberIcon.rectTransform.localScale = Vector3.one * (1f + pop * 0.35f);
            emberIcon.rectTransform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 2f) * 25f + pop * 180f, 0f);
            emberGlow.color = new Color(1f, 0.65f, 0.2f, 0.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f) + pop * 0.6f);
            emberText.rectTransform.localScale = Vector3.one * (1f + pop * 0.12f);

            if (emberGainText != null)
            {
                float gt = (Time.unscaledTime - emberGainAt) / 1.1f;
                if (gt >= 0f && gt < 1f && emberGainAccum > 0)
                {
                    emberGainText.text = $"+{emberGainAccum}";
                    emberGainText.color = new Color(1f, 0.88f, 0.45f, 1f - gt * gt);
                    emberGainText.rectTransform.anchoredPosition = new Vector2(156f, gt * 22f);
                }
                else emberGainText.text = "";
            }

            if (boonBadge != null)
            {
                Boon activeBoon = player.Stats != null ? player.Stats.ActiveBoon : Boon.None;
                boonBadge.SetActive(activeBoon != Boon.None);
                if (activeBoon != Boon.None)
                {
                    boonText.text = activeBoon == Boon.BurningBlade ? "Burning Blade"
                        : activeBoon == Boon.SwiftShadow ? "Swift Shadow" : "Iron Lungs";
                }
            }

            for (int i = 0; i < 3; i++)
            {
                var w = (WeaponType)i;
                bool owned = WeaponSwitcher.Owns(w);
                bool current = switcher != null && switcher.Current == w;
                float s = Mathf.MoveTowards(slotRoots[i].localScale.x, current ? 1.12f : 1f, Time.unscaledDeltaTime * 1.8f);
                slotRoots[i].localScale = new Vector3(s, s, 1f);
                Vector2 slotPos = slotRoots[i].anchoredPosition;
                slotPos.y = Mathf.MoveTowards(slotPos.y, current ? 66f : 58f, Time.unscaledDeltaTime * 60f);
                slotRoots[i].anchoredPosition = slotPos;
                if (slotGlows[i] != null) slotGlows[i].color = new Color(1f, 0.68f, 0.22f, current ? 0.42f + 0.12f * Mathf.Sin(Time.unscaledTime * 3f) : 0f);
                if (slotFrames[i] != null) slotFrames[i].color = current ? UIFactory.Gold : UIFactory.FrameDim;
                slotIcons[i].color = !owned ? new Color(0.4f, 0.4f, 0.4f, 0.35f) : current ? new Color(1f, 0.88f, 0.58f) : UIFactory.Parchment;
                slotLabels[i].text = owned ? (w == WeaponType.Sword ? "Sword" : w == WeaponType.Bow ? "Bow" : "Staff") : "—";
                slotLabels[i].color = owned ? (current ? UIFactory.Gold : UIFactory.Parchment) : new Color(0.55f, 0.55f, 0.55f);
            }

            SaveData d = GameSession.Data;
            UpdateAbility(dashWidget, d != null && d.flameDash, player.DashCooldownNormalized, player.DashCooldownNormalized * player.dashCooldown);
            UpdateAbility(parryWidget, d != null && d.sparkParry && abilities != null, abilities != null ? abilities.ParryCooldownNormalized : 0f, abilities != null ? abilities.ParryCooldownNormalized * abilities.parryCooldown : 0f);
            UpdateAbility(novaWidget, staff != null && WeaponSwitcher.Owns(WeaponType.Staff), staff != null ? staff.NovaCooldownNormalized : 0f, staff != null ? staff.NovaCooldownNormalized * staff.novaCooldown : 0f);
            float x = 420f;
            foreach (AbilityWidget aw in abilityWidgets)
                if (aw.Root.activeSelf) { ((RectTransform)aw.Root.transform).anchoredPosition = new Vector2(x, 58f); x += 92f; }

            bool charging = bow != null && bow.IsCharging;
            chargeGroup.SetActive(charging);
            if (charging)
            {
                chargeFill.fillAmount = bow.Charge01;
                chargeFill.color = bow.Charge01 >= 1f ? Color.white : UIFactory.Gold;
            }

            if (actLabel != null)
            {
                GameManager gm = GameManager.Instance;
                actLabel.text = gm != null && !string.IsNullOrEmpty(gm.actTitle) ? gm.actTitle : "";
            }
            timerText.text = GameSettings.ShowTimer && d != null ? GameSettings.FormatTime(d.playTime) : "";

            int remaining = 0;
            foreach (ArenaEncounter a in ArenaRegistry()) if (a != null && a.Running) remaining += a.Remaining;
            arenaGroup.SetActive(remaining > 0);
            arenaText.text = remaining > 0 ? $"Enemies remaining: {remaining}" : "";
        }

        private ArenaEncounter[] arenas;

        private ArenaEncounter[] ArenaRegistry()
        {
            if (arenas == null) arenas = FindObjectsByType<ArenaEncounter>(FindObjectsInactive.Include);
            return arenas;
        }

        private void UpdateBoss()
        {
            BossBase b = BossBase.Active;
            bool show = b != null && b.Engaged && player != null;
            bossGroup.SetActive(show);
            if (!show) return;
            float target = b.Health.Normalized;
            displayedBoss = Mathf.MoveTowards(displayedBoss, target, Time.unscaledDeltaTime * (displayedBoss > target ? 0.4f : 3f));
            bossFill.fillAmount = target;
            bossLag.fillAmount = Mathf.Max(displayedBoss, target);
            bossName.text = b.bossName;
            bossPhase.text = b.PhaseLabel;

            ForgemasterBoss fm = b as ForgemasterBoss;
            bool showHeat = fm != null;
            if (bossHeatGroup != null) bossHeatGroup.SetActive(showHeat);
            if (showHeat && bossHeatFill != null)
            {
                float heat = fm.Vulnerable ? 1f : Mathf.Clamp01(fm.Heat01);
                bossHeatFill.fillAmount = heat;
                if (fm.Vulnerable)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
                    bossHeatFill.color = Color.Lerp(new Color(1f, 0.72f, 0.25f), Color.white, pulse * 0.7f);
                }
                else
                {
                    bossHeatFill.color = Color.Lerp(new Color(1f, 0.62f, 0.15f), new Color(1f, 0.2f, 0.05f), heat);
                }
            }
            bossPhase.rectTransform.anchoredPosition = new Vector2(0f, showHeat ? -28f : -6f);
        }

        private void UpdateEnemyBars()
        {
            int used = 0;
            if (cam != null && player != null)
            {
                foreach (EnemyBase e in EnemyBase.All)
                {
                    if (used >= enemyBars.Count) break;
                    if (e == null || !e.IsAlive || e.Health.Current >= e.Health.Max) continue;
                    Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * 2.6f);
                    if (sp.z < 0f) continue;
                    Image bar = enemyBars[used++];
                    GameObject g = bar.transform.parent.gameObject;
                    g.SetActive(true);
                    ((RectTransform)g.transform).anchoredPosition = ScreenToCanvas(sp);
                    bar.fillAmount = e.Health.Normalized;
                }
            }
            for (int i = used; i < enemyBars.Count; i++) enemyBars[i].transform.parent.gameObject.SetActive(false);
        }

        private Vector2 ScreenToCanvas(Vector3 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            return local;
        }

        private void SpawnNumber(Vector3 world, float amount, bool big)
        {
            DamageNumber n = numbers[nextNumber];
            nextNumber = (nextNumber + 1) % numbers.Count;
            n.World = world + UnityEngine.Random.insideUnitSphere * 0.4f;
            n.Start = Time.unscaledTime;
            n.Big = big;
            n.Text.text = Mathf.RoundToInt(amount).ToString();
            n.Text.fontSize = big ? 40 : 28;
            n.Text.color = big ? UIFactory.Gold : Color.white;
            n.Text.gameObject.SetActive(true);
        }

        private void UpdateNumbers()
        {
            foreach (DamageNumber n in numbers)
            {
                if (!n.Text.gameObject.activeSelf) continue;
                float t = Time.unscaledTime - n.Start;
                if (t > 0.8f || cam == null) { n.Text.gameObject.SetActive(false); continue; }
                Vector3 sp = cam.WorldToScreenPoint(n.World + Vector3.up * t * 1.2f);
                n.Text.rectTransform.anchoredPosition = ScreenToCanvas(sp);
                float pop = t < 0.1f ? 1f + (0.1f - t) * 4f : 1f;
                n.Text.rectTransform.localScale = Vector3.one * pop;
                Color c = n.Text.color;
                c.a = 1f - Mathf.Clamp01((t - 0.4f) / 0.4f);
                n.Text.color = c;
            }
        }

        private void BuildMessages()
        {
            Vector2 bc = new Vector2(0.5f, 0f);
            promptText = UIFactory.Label(root, "Prompt", "", 30, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(promptText.rectTransform, bc, bc, bc, new Vector2(0f, 250f), new Vector2(1000f, 44f));

            toastPanel = UIFactory.Panel(root, "ToastPanel", new Color(0.05f, 0.05f, 0.08f, 0.7f), bc, bc, bc, new Vector2(0f, 300f), new Vector2(1100f, 60f));
            toastPanel.raycastTarget = false;
            UIFactory.AddFrame(toastPanel.transform, UIFactory.FrameDim);
            toastText = UIFactory.Label(toastPanel.transform, "Toast", "", 28, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(toastText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-30f, -10f));
            var fitter = toastPanel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            Vector2 tc = new Vector2(0.5f, 1f);
            hintPanel = UIFactory.Panel(root, "HintPanel", new Color(0.12f, 0.08f, 0.03f, 0.85f), tc, tc, tc, new Vector2(0f, -90f), new Vector2(1100f, 64f));
            hintPanel.raycastTarget = false;
            UIFactory.AddFrame(hintPanel.transform, UIFactory.FrameGold);
            hintText = UIFactory.Label(hintPanel.transform, "Hint", "", 30, UIFactory.Gold, TextAnchor.MiddleCenter);
            UIFactory.Place(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-30f, -8f));

            Vector2 c = new Vector2(0.5f, 0.5f);
            bannerText = UIFactory.Title(root, "Banner", "", 76, UIFactory.Gold, TextAnchor.MiddleCenter);
            UIFactory.Place(bannerText.rectTransform, c, c, c, new Vector2(0f, 180f), new Vector2(1600f, 120f));
        }

        private void UpdateMessages()
        {
            promptText.text = lineIndex >= 0 && currentDialogue.Modal ? "" : (HudMessages.Prompt ?? "");

            bool toast = !string.IsNullOrEmpty(HudMessages.ToastText) && Time.unscaledTime < HudMessages.ToastUntil;
            toastPanel.gameObject.SetActive(toast);
            if (toast)
            {
                toastText.text = HudMessages.ToastText;
                int lines = 1 + HudMessages.ToastText.Split('\n').Length - 1;
                toastPanel.rectTransform.sizeDelta = new Vector2(1100f, 24f + 38f * Mathf.Max(lines, 1));
                toastPanel.rectTransform.anchoredPosition = new Vector2(0f, dialoguePanel.activeSelf ? 255f : 180f);
            }

            bool hint = !string.IsNullOrEmpty(HudMessages.HintText) && Time.unscaledTime < HudMessages.HintUntil;
            hintPanel.gameObject.SetActive(hint);
            if (hint)
            {
                hintText.text = HudMessages.HintText;
                hintPanel.rectTransform.anchoredPosition = new Vector2(0f, bossGroup != null && bossGroup.activeSelf ? -198f : -90f);
            }

            float bt = Time.unscaledTime - HudMessages.BannerStart;
            bool banner = !string.IsNullOrEmpty(HudMessages.BannerText) && bt < HudMessages.BannerDuration;
            bannerText.gameObject.SetActive(banner);
            if (banner)
            {
                bannerText.text = HudMessages.BannerText;
                float inK = Mathf.Clamp01(bt / 0.35f);
                float overshoot = 1f + 2.70158f * Mathf.Pow(inK - 1f, 3f) + 1.70158f * Mathf.Pow(inK - 1f, 2f);
                bannerText.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, overshoot);
                Color col = bannerText.color;
                col.a = Mathf.Clamp01((HudMessages.BannerDuration - bt) / 0.4f);
                bannerText.color = col;
            }
        }

        private void BuildDialogue()
        {
            Vector2 bc = new Vector2(0.5f, 0f);
            Image panel = UIFactory.Panel(root, "Dialogue", new Color(0.04f, 0.04f, 0.07f, 0.9f), bc, bc, bc, new Vector2(0f, 60f), new Vector2(1240f, 170f));
            panel.raycastTarget = false;
            UIFactory.AddFrame(panel.transform, UIFactory.FrameGold);
            dialoguePanel = panel.gameObject;
            Image plate = UIFactory.FramedPanel(panel.transform, "NamePlate", new Color(0.1f, 0.07f, 0.05f, 0.97f), UIFactory.FrameGold,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(390f, 52f));

            dialogueGem = UIFactory.Icon(plate.transform, "Gem", Icons.Diamond, UIFactory.Gold, new Vector2(0f, 0.5f), new Vector2(26f, 0f), 20f);
            dialogueSpeaker = UIFactory.Title(plate.transform, "Speaker", "", 28, UIFactory.Gold, TextAnchor.MiddleCenter);
            UIFactory.Place(dialogueSpeaker.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(12f, 0f), new Vector2(-40f, 0f));

            dialogueBody = UIFactory.Label(panel.transform, "Body", "", 30, UIFactory.Parchment, TextAnchor.UpperLeft);
            UIFactory.Place(dialogueBody.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(-80f, -76f));

            dialogueContinue = UIFactory.Label(panel.transform, "Continue", "[E] Continue", 22, new Color(0.85f, 0.8f, 0.7f), TextAnchor.LowerRight);
            UIFactory.Place(dialogueContinue.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-14f, 10f), new Vector2(-30f, -20f));
            dialoguePanel.SetActive(false);
        }

        public void Play(Line[] lines, bool modal, Action onDone)
        {
            var req = new DialogueRequest { Lines = lines, Modal = modal, OnDone = onDone };
            if (modal && lineIndex >= 0 && !currentDialogue.Modal)
            {
                Action done = currentDialogue.OnDone;
                lineIndex = -1;
                done?.Invoke();
            }
            dialogueQueue.Enqueue(req);
        }

        private void UpdateDialogue()
        {
            // Ambient lines may be queued when a campfire, note, or pause menu opens.
            // Keep their timer frozen and hide the dialogue layer until the modal closes.
            if (modals.Count > 0)
            {
                dialoguePanel.SetActive(false);
                if (lineIndex >= 0)
                {
                    lineStart += Time.unscaledDeltaTime;
                    dialogueModalBlocking = currentDialogue.Modal;
                }
                return;
            }

            if (lineIndex < 0)
            {
                dialogueModalBlocking = false;
                if (dialogueQueue.Count == 0)
                {
                    dialoguePanel.SetActive(false);
                    return;
                }
                currentDialogue = dialogueQueue.Dequeue();
                lineIndex = 0;
                lineStart = Time.unscaledTime;
                AudioManager.Play(Sfx.UiOpen, 0.4f);
            }

            dialogueModalBlocking = currentDialogue.Modal;
            dialoguePanel.SetActive(true);
            Line line = currentDialogue.Lines[lineIndex];
            string speaker = Lore.Name(line.Speaker);
            Color speakerCol = Lore.Colour(line.Speaker);
            dialogueSpeaker.text = speaker;
            dialogueSpeaker.color = speakerCol;
            if (dialogueGem != null) dialogueGem.color = speakerCol;
            dialogueBody.fontStyle = line.Speaker == Lore.Speaker.Narrator ? FontStyle.Italic : FontStyle.Normal;

            float elapsed = Time.unscaledTime - lineStart;
            int shown = Mathf.Min(line.Text.Length, (int)(elapsed * 55f));
            bool complete = shown >= line.Text.Length;
            dialogueBody.text = line.Text.Substring(0, shown);

            float readTime = 1.6f + line.Text.Length * 0.045f;
            bool advance;
            if (currentDialogue.Modal)
            {
                dialogueContinue.text = complete ? "[E] Continue  ▸" : "";
                Color cc = dialogueContinue.color;
                cc.a = complete ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.5f)) : 0f;
                dialogueContinue.color = cc;
                advance = AdvancePressed();
                if (advance && !complete) { lineStart = -100f; return; }
            }
            else
            {
                dialogueContinue.text = "";
                advance = elapsed > readTime
                          || (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                          || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            }

            if (!advance) return;
            lineIndex++;
            lineStart = Time.unscaledTime;
            if (lineIndex >= currentDialogue.Lines.Length)
            {
                lineIndex = -1;
                dialogueModalBlocking = false;
                Action done = currentDialogue.OnDone;
                done?.Invoke();
            }
        }

        private bool AdvancePressed()
        {
            if (modals.Count > 0) return false;
            var k = Keyboard.current;
            var m = Mouse.current;
            var g = Gamepad.current;
            return (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame)
                   || (g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame));
        }

        private void BuildDeath()
        {
            Image overlay = UIFactory.Panel(root, "Death", new Color(0.02f, 0.01f, 0.02f, 0.65f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            overlay.rectTransform.offsetMin = overlay.rectTransform.offsetMax = Vector2.zero;
            overlay.sprite = null;
            Text big = UIFactory.Title(overlay.transform, "Title", "THE LIGHT FLICKERS", 84, new Color(1f, 0.6f, 0.3f), TextAnchor.MiddleCenter);
            UIFactory.Place(big.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(0f, 120f));
            Text small = UIFactory.Label(overlay.transform, "Sub", "Returning to the last campfire. Your embers are safe.", 30, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(small.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(0f, 50f));
            deathOverlay = overlay.gameObject;
            deathOverlay.SetActive(false);
        }

        private void HandleBackButton()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool pauseToggle = (kb != null && kb.escapeKey.wasPressedThisFrame)
                               || (pad != null && pad.startButton.wasPressedThisFrame);
            bool modalBack = pauseToggle || (pad != null && pad.buttonEast.wasPressedThisFrame);

            if (modals.Count > 0)
            {
                if (modalBack && modals[modals.Count - 1].Closable) CloseTop();
                return;
            }
            if (!pauseToggle || player == null || player.IsDead || dialogueModalBlocking || Cutscene.Active) return;
            BuildPauseMenu();
        }

        private GameObject OpenModal(GameObject window, bool pauses, bool closable = true, Action onClose = null)
        {
            if (modals.Count > 0) modals[modals.Count - 1].Window.SetActive(false);
            modals.Add(new Modal { Window = window, Pauses = pauses, Closable = closable, OnClose = onClose });
            ApplyPause();
            AudioManager.Play(Sfx.UiOpen, 0.5f);
            SelectFirst(window);
            return window;
        }

        public void CloseTop()
        {
            if (modals.Count == 0) return;
            Modal top = modals[modals.Count - 1];
            modals.RemoveAt(modals.Count - 1);
            if (top.Window != null) Destroy(top.Window.transform.parent == root ? top.Window : top.Window.transform.parent.gameObject);
            top.OnClose?.Invoke();
            if (modals.Count > 0)
            {
                modals[modals.Count - 1].Window.SetActive(true);
                SelectFirst(modals[modals.Count - 1].Window);
            }
            ApplyPause();
        }

        private void CloseAll()
        {
            while (modals.Count > 0) CloseTop();
        }

        private void ApplyPause()
        {
            bool pause = false;
            foreach (Modal m in modals) if (m.Pauses) pause = true;
            TimeControl.SetPaused(pause);
            if (modals.Count > 0) PlayerInputReader.Blocked = true;
        }

        private static void SelectFirst(GameObject window)
        {
            Selectable s = window.GetComponentInChildren<Selectable>();
            if (EventSystem.current != null && s != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        /// <summary>A dim full-screen scrim with a window on it; the scrim blocks clicks to the game.</summary>
        private Image Scrimmed(string name, Vector2 size, string title)
        {
            Image scrim = UIFactory.Panel(root, name + "Scrim", new Color(0.03f, 0.03f, 0.05f, 0.7f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            scrim.rectTransform.offsetMin = scrim.rectTransform.offsetMax = Vector2.zero;
            scrim.sprite = null;
            return UIFactory.Window(scrim.transform, name, size, title);
        }

        private void BuildPauseMenu()
        {
            Image w = Scrimmed("Pause", new Vector2(680f, 800f), "Paused");

            // Compact Run-Stats strip under the Pause title.
            SaveData d = GameSession.Data;
            string actShort = GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.actTitle) ? GameManager.Instance.actTitle : "Dungeon Rush";
            string statsLine = d != null
                ? $"{actShort}\n{d.embers} Embers   ·   {GameSettings.FormatTime(d.playTime)}   ·   {d.deaths} Falls   ·   Notes {d.notes.Count}/{Lore.Notes.Length}"
                : actShort;
            Image statsCard = UIFactory.FramedPanel(w.transform, "RunStats", new Color(0.08f, 0.06f, 0.06f, 0.92f), UIFactory.FrameDim,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(560f, 76f));
            Text statsText = UIFactory.Label(statsCard.transform, "Stats", statsLine, 21, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(statsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -10f));

            VerticalLayoutGroup col = UIFactory.Column(w.transform, "Buttons", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(440f, 540f), 15f);
            UIFactory.Button(col.transform, "Resume", CloseTop, new Vector2(440f, 66f));
            UIFactory.Button(col.transform, "Settings", () => OpenModal(SettingsPanel.Build(root, CloseTop), true), new Vector2(440f, 66f));
            UIFactory.Button(col.transform, "Codex", BuildCodex, new Vector2(440f, 66f));
            UIFactory.Button(col.transform, "Controls", BuildControls, new Vector2(440f, 66f));
            UIFactory.Button(col.transform, "Save and quit to menu", () =>
            {
                GameSession.Save();
                CloseAll();
                SceneFlow.Load(SceneNames.MainMenu);
            }, new Vector2(440f, 66f));
            UIFactory.Button(col.transform, "Save and quit game", () =>
            {
                GameSession.Save();
                Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }, new Vector2(420f, 66f));
            Text note = UIFactory.Label(w.transform, "Note", "Progress is saved at campfires.", 22, new Color(0.8f, 0.76f, 0.68f), TextAnchor.LowerCenter);
            UIFactory.Place(note.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(0f, 30f));
            OpenModal(w.gameObject, true);
        }

        private void BuildControls()
        {
            Image w = Scrimmed("Controls", new Vector2(1060f, 840f), "Controls");

            // Header row: Action | Keyboard / Mouse | Gamepad
            RectTransform head = UIFactory.Rect(w.transform, "Header", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(960f, 36f));
            Text hAct = UIFactory.Label(head, "H1", "ACTION", 21, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(hAct.rectTransform, new Vector2(0f, 0f), new Vector2(0.32f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), Vector2.zero);
            Text hKbm = UIFactory.Label(head, "H2", "KEYBOARD / MOUSE", 21, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(hKbm.rectTransform, new Vector2(0.32f, 0f), new Vector2(0.72f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Text hPad = UIFactory.Label(head, "H3", "GAMEPAD", 21, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(hPad.rectTransform, new Vector2(0.72f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            hAct.fontStyle = hKbm.fontStyle = hPad.fontStyle = FontStyle.Bold;

            var rows = new (string action, string kbm, string pad)[]
            {
                ("Move", "WASD", "Left Stick"),
                ("Aim", "Mouse", "Right Stick"),
                ("Attack", "Left Mouse (combo / arrow / fireball)", "West (X / Square)"),
                ("Heavy Attack", "Right Mouse (heavy / charge / Nova)", "North (Y / Triangle)"),
                ("Dodge Roll", "Space", "South (A / Cross)"),
                ("Swap Weapon", "Q, Scroll, or 1 / 2 / 3", "Right Shoulder (RB)"),
                ("Ember Flask", "F", "D-Pad Up"),
                ("Interact", "E", "East (B / Circle)"),
                ("Flame Dash", "Left Shift (Act II+)", "Left Trigger (LT)"),
                ("Spark Parry", "R (Act III)", "Right Trigger (RT)"),
                ("Pause / Back", "Esc", "Start / East (B)"),
            };

            VerticalLayoutGroup list = UIFactory.Column(w.transform, "Rows", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(960f, 540f), 4f);
            for (int i = 0; i < rows.Length; i++)
            {
                Color rowBg = i % 2 == 0 ? new Color(0.11f, 0.09f, 0.09f, 0.72f) : new Color(0.07f, 0.06f, 0.07f, 0.45f);
                Image r = UIFactory.Panel(list.transform, "Row_" + i, rowBg, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 44f));
                r.sprite = UIFactory.WhiteSprite;
                r.raycastTarget = false;
                r.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

                Text c1 = UIFactory.Label(r.transform, "Action", rows[i].action, 23, UIFactory.Gold, TextAnchor.MiddleLeft);
                UIFactory.Place(c1.rectTransform, new Vector2(0f, 0f), new Vector2(0.32f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), Vector2.zero);
                Text c2 = UIFactory.Label(r.transform, "Kbm", rows[i].kbm, 23, UIFactory.Parchment, TextAnchor.MiddleLeft);
                UIFactory.Place(c2.rectTransform, new Vector2(0.32f, 0f), new Vector2(0.72f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
                Text c3 = UIFactory.Label(r.transform, "Pad", rows[i].pad, 23, new Color(0.86f, 0.82f, 0.74f), TextAnchor.MiddleLeft);
                UIFactory.Place(c3.rectTransform, new Vector2(0.72f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            }

            Button back = UIFactory.Button(w.transform, "Back", CloseTop, new Vector2(300f, 64f));
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(300f, 64f));
            OpenModal(w.gameObject, true);
        }

        private void BuildCodex()
        {
            Image w = Scrimmed("Codex", new Vector2(1400f, 860f), "Codex");
            VerticalLayoutGroup list = UIFactory.Column(w.transform, "List", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -120f), new Vector2(460f, 640f), 10f);
            Text body = UIFactory.Label(w.transform, "Body", "", 28, UIFactory.Parchment, TextAnchor.UpperLeft);
            UIFactory.Place(body.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(540f, -120f), new Vector2(-580f, -230f));
            body.lineSpacing = 1.15f;

            SaveData d = GameSession.Data;
            int found = 0;
            foreach (NoteEntry n in Lore.Notes)
            {
                bool has = d != null && d.notes.Contains(n.Id);
                if (has) found++;
                NoteEntry captured = n;
                Button b = UIFactory.Button(list.transform, has ? n.Title : "Unfound note", () =>
                {
                    body.text = has ? $"<b>{captured.Title}</b>\n\n{captured.Body}" : "You haven't found this note yet.";
                }, new Vector2(460f, 60f));
                b.GetComponentInChildren<Text>().fontSize = 24;
                if (!has) b.GetComponentInChildren<Text>().color = new Color(0.65f, 0.63f, 0.6f);
            }
            body.supportRichText = true;
            body.text = found == 0
                ? "No notes found yet.\n\nLetters and diary pages are hidden throughout the castle. Press [E] next to one to read it, and it will be kept here."
                : $"{found} of {Lore.Notes.Length} notes found.\n\nSelect a note to read it.";

            Button back = UIFactory.Button(w.transform, "Back", CloseTop, new Vector2(300f, 64f));
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(300f, 64f));
            OpenModal(w.gameObject, true);
        }

        private void BuildNoteReader(NoteEntry note)
        {
            Image w = Scrimmed("Note", new Vector2(1000f, 820f), note.Title);
            w.color = new Color(0.16f, 0.13f, 0.1f, 0.97f);
            Text body = UIFactory.Label(w.transform, "Body", note.Body, 30, UIFactory.Parchment, TextAnchor.UpperLeft);
            UIFactory.Place(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(-120f, -280f));
            body.lineSpacing = 1.2f;
            Button close = UIFactory.Button(w.transform, "Close", CloseTop, new Vector2(300f, 64f));
            UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(300f, 64f));
            OpenModal(w.gameObject, true);
        }

        private static Sprite UpgradeIcon(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Health: return Icons.Heart;
                case UpgradeType.Damage: return Icons.Sword;
                case UpgradeType.Stamina: return Icons.Bolt;
                default: return Icons.Flask;
            }
        }

        private static Color UpgradeColour(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Health: return new Color(1f, 0.42f, 0.38f);
                case UpgradeType.Damage: return new Color(1f, 0.66f, 0.3f);
                case UpgradeType.Stamina: return new Color(0.62f, 0.9f, 0.45f);
                default: return new Color(1f, 0.55f, 0.18f);
            }
        }

        /// <summary>
        /// Campfire upgrades: one card per upgrade with its icon, effect, rank pips (filled/hollow
        /// diamonds plus "Rank x/y" text), the cost with an ember coin, and a Buy button. Cards rise
        /// in one after another; a purchase flashes the card.
        /// </summary>
        private void BuildUpgradeMenu() => BuildUpgradeMenu(0, -1);

        private void BuildUpgradeMenu(int focusIndex, int boughtIndex)
        {
            Image w = Scrimmed("Campfire", new Vector2(1560f, 880f), "Campfire");

            RectTransform total = UIFactory.Rect(w.transform, "Total", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(420f, 52f));
            UIFactory.Icon(total, "Glow", Icons.Glow, new Color(1f, 0.6f, 0.2f, 0.45f), new Vector2(0f, 0.5f), new Vector2(110f, 0f), 80f);
            UIFactory.Icon(total, "Coin", Icons.Coin, new Color(1f, 0.76f, 0.3f), new Vector2(0f, 0.5f), new Vector2(110f, 0f), 44f);
            Text embers = UIFactory.Label(total, "Embers", $"{GameSession.Embers} embers", 36, UIFactory.Gold, TextAnchor.MiddleLeft);
            UIFactory.Place(embers.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(145f, 0f), new Vector2(-145f, 0f));
            embers.fontStyle = FontStyle.Bold;

            Text sub = UIFactory.Label(w.transform, "Sub", "Health and Ember Flask refilled. Spend embers to grow stronger.", 24, new Color(0.85f, 0.8f, 0.72f), TextAnchor.MiddleCenter);
            UIFactory.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(0f, 36f));

            var types = (UpgradeType[])Enum.GetValues(typeof(UpgradeType));
            const float cardW = 330f, cardH = 520f, gap = 26f;
            float startX = -(types.Length - 1) * (cardW + gap) * 0.5f;
            Button focus = null;
            for (int i = 0; i < types.Length; i++)
            {
                UpgradeType t = types[i];
                int lvl = PlayerStats.Level(t);
                int max = PlayerStats.MaxLevel(t);
                bool maxed = lvl >= max;
                int cost = maxed ? 0 : PlayerStats.Cost(t, lvl);
                bool affordable = !maxed && GameSession.Embers >= cost;
                Color tint = UpgradeColour(t);
                string[] parts = PlayerStats.Describe(t).Split(new[] { "  (" }, StringSplitOptions.None);
                string title = parts[0];
                string effect = parts.Length > 1 ? parts[1].TrimEnd(')') : "";

                Image card = UIFactory.Panel(w.transform, "Card_" + t, new Color(0.09f, 0.07f, 0.07f, 0.96f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * (cardW + gap), -46f), new Vector2(cardW, cardH));
                card.raycastTarget = false;
                Image frame = UIFactory.AddFrame(card.transform, maxed ? UIFactory.Gold : affordable ? UIFactory.FrameGold : UIFactory.FrameDim);

                UIFactory.Icon(card.transform, "Glow", Icons.Glow, new Color(tint.r, tint.g, tint.b, affordable || maxed ? 0.55f : 0.25f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), 190f);
                Image slot = UIFactory.Panel(card.transform, "Slot", new Color(0.05f, 0.04f, 0.04f, 0.95f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(116f, 116f));
                slot.raycastTarget = false;
                UIFactory.Icon(slot.transform, "Icon", UpgradeIcon(t), tint, new Vector2(0.5f, 0.5f), Vector2.zero, 70f);
                UIFactory.AddFrame(slot.transform, UIFactory.FrameGold, UIFactory.SlotSprite, -5f);

                Text name = UIFactory.Label(card.transform, "Name", title, 32, UIFactory.Gold, TextAnchor.MiddleCenter);
                UIFactory.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(-20f, 44f));
                name.fontStyle = FontStyle.Bold;
                Text eff = UIFactory.Label(card.transform, "Effect", effect, 24, UIFactory.Parchment, TextAnchor.UpperCenter);
                UIFactory.Place(eff.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(-40f, 60f));

                RectTransform pips = UIFactory.Rect(card.transform, "Pips", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -296f), new Vector2(cardW, 34f));
                float pipStart = -(max - 1) * 18f;
                for (int k = 0; k < max; k++)
                    UIFactory.Icon(pips, "Pip", k < lvl ? Icons.Diamond : Icons.DiamondHollow, k < lvl ? UIFactory.Gold : UIFactory.FrameDim, new Vector2(0.5f, 0.5f), new Vector2(pipStart + k * 36f, 0f), 28f);
                Text rank = UIFactory.Label(card.transform, "Rank", maxed ? $"Rank {lvl}/{max}  —  mastered" : $"Rank {lvl}/{max}", 22, new Color(0.85f, 0.8f, 0.72f), TextAnchor.MiddleCenter);
                UIFactory.Place(rank.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -342f), new Vector2(0f, 30f));

                RectTransform costRow = UIFactory.Rect(card.transform, "Cost", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 112f), new Vector2(cardW, 40f));
                if (!maxed)
                {
                    UIFactory.Icon(costRow, "Coin", Icons.Coin, new Color(1f, 0.76f, 0.3f), new Vector2(0.5f, 0.5f), new Vector2(-48f, 0f), 30f);
                    Text c = UIFactory.Label(costRow, "Amount", cost.ToString(), 30, affordable ? UIFactory.Gold : new Color(0.95f, 0.5f, 0.42f), TextAnchor.MiddleLeft);
                    UIFactory.Place(c.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(-26f, 0f), new Vector2(160f, 0f));
                    c.fontStyle = FontStyle.Bold;
                }

                int index = i;
                UpgradeType captured = t;
                Button buy = UIFactory.Button(card.transform, maxed ? "Mastered" : affordable ? "Buy" : "Not enough", () =>
                {
                    if (PlayerStats.TryBuy(captured))
                    {
                        AudioManager.Play(Sfx.Unlock, 0.7f);
                        CloseTop();
                        BuildUpgradeMenu(index, index);
                    }
                    else HudMessages.Toast($"Not enough embers. You need {cost}.", 1.5f);
                }, new Vector2(cardW - 60f, 64f));
                UIFactory.Place((RectTransform)buy.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(cardW - 60f, 64f));
                buy.interactable = !maxed;
                if (!maxed && !affordable) buy.GetComponentInChildren<Text>().color = new Color(0.75f, 0.7f, 0.65f);
                if (i == focusIndex || focus == null) focus = buy;

                var intro = card.gameObject.AddComponent<CardIntro>();
                intro.delay = boughtIndex >= 0 ? 0f : 0.06f * i;
                intro.flash = i == boughtIndex;
                intro.frame = frame;
            }

            Button leave = UIFactory.Button(w.transform, "Leave the fire", CloseTop, new Vector2(340f, 64f));
            UIFactory.Place((RectTransform)leave.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(340f, 64f));
            OpenModal(w.gameObject, true);
            if (focus != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(focus.gameObject);
        }

        private void BuildShrineMenu()
        {
            Image w = Scrimmed("Shrine", new Vector2(1100f, 620f), "Shrine of Embers");
            Text sub = UIFactory.Label(w.transform, "Sub", "Choose one blessing. It lasts until you fall.", 26, new Color(0.85f, 0.8f, 0.72f), TextAnchor.MiddleCenter);
            UIFactory.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(0f, 40f));
            VerticalLayoutGroup col = UIFactory.Column(w.transform, "Rows", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(940f, 300f), 16f);
            PlayerStats stats = player != null ? player.Stats : null;
            foreach (var kv in PlayerStats.BoonNames)
            {
                Boon boon = kv.Key;
                bool active = stats != null && stats.ActiveBoon == boon;
                Button b = UIFactory.Button(col.transform, (active ? "[Active] " : "") + kv.Value, () =>
                {
                    if (stats != null) stats.SetBoon(boon);
                    AudioManager.Play(Sfx.Shard, 0.6f);
                    HudMessages.Toast("The shrine's warmth settles in your chest.", 2f);
                    CloseTop();
                }, new Vector2(940f, 72f));
                b.GetComponentInChildren<Text>().fontSize = 26;
            }
            Button leave = UIFactory.Button(w.transform, "Leave", CloseTop, new Vector2(300f, 64f));
            UIFactory.Place((RectTransform)leave.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(300f, 64f));
            OpenModal(w.gameObject, true);
        }

        private void BuildChoice(string title, string prompt, string a, string b, Action<int> onChoose)
        {
            Image w = Scrimmed("Choice", new Vector2(1200f, 560f), title);
            Text p = UIFactory.Label(w.transform, "Prompt", prompt, 30, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(p.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(-80f, 60f));
            VerticalLayoutGroup col = UIFactory.Column(w.transform, "Options", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(1060f, 220f), 20f);
            Button ba = UIFactory.Button(col.transform, a, () => { CloseTop(); onChoose?.Invoke(1); }, new Vector2(1060f, 80f));
            Button bb = UIFactory.Button(col.transform, b, () => { CloseTop(); onChoose?.Invoke(2); }, new Vector2(1060f, 80f));
            ba.GetComponentInChildren<Text>().fontSize = 28;
            bb.GetComponentInChildren<Text>().fontSize = 28;
            OpenModal(w.gameObject, false, false);
        }
    }

    /// <summary>Menu cards rise and fade in; a just-bought card flashes gold.</summary>
    public class CardIntro : MonoBehaviour
    {
        public float delay;
        public bool flash;
        public Image frame;
        private CanvasGroup group;
        private float t;
        private Color frameColor;

        private void Awake()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        private void Start()
        {
            if (frame != null) frameColor = frame.color;
        }

        private void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((t - delay) / 0.3f);
            float e = 1f - Mathf.Pow(1f - k, 3f);
            group.alpha = e;
            float s = Mathf.Lerp(0.9f, 1f, e);
            if (flash)
            {
                float f = Mathf.Clamp01(1f - t / 0.6f);
                s += Mathf.Sin(f * Mathf.PI) * 0.06f;
                if (frame != null) frame.color = Color.Lerp(frameColor, Color.white, f);
            }
            transform.localScale = new Vector3(s, s, 1f);
            if (k >= 1f && (!flash || t > 0.6f)) enabled = false;
        }
    }
}
