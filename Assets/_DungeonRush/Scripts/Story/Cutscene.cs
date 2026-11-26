using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.Story
{
    /// <summary>
    /// In-engine cutscenes: cinematic letterbox bars, the camera gliding to a subject and zooming,
    /// a title card, then the dialogue. Gameplay input and the HUD are hidden while one plays.
    /// Used when Kael faces a boss and when he meets (or says goodbye to) a shard: Memory, Will, Hope.
    /// </summary>
    public class Cutscene : MonoBehaviour
    {
        public static bool Active { get; private set; }

        private static Cutscene instance;

        private RectTransform topBar, bottomBar;
        private CanvasGroup titleGroup;
        private Text titleText, subtitleText;
        private Image flash;
        private float bars;        // 0..1
        private float barsTarget;

        private const float BarHeight = 120f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            Active = false;
        }

        private static Cutscene Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[Cutscene]");
                    instance = go.AddComponent<Cutscene>();
                    instance.Build();
                }
                return instance;
            }
        }

        private void OnDestroy()
        {
            if (instance == this) { instance = null; Active = false; }
        }

        // ---------------------------------------------------------------- UI

        private void Build()
        {
            Canvas c = UIFactory.CreateCanvas("CutsceneCanvas", 9, transform);
            var root = (RectTransform)c.transform;

            topBar = UIFactory.Rect(root, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 0f));
            topBar.gameObject.AddComponent<Image>().color = Color.black;
            bottomBar = UIFactory.Rect(root, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 0f));
            bottomBar.gameObject.AddComponent<Image>().color = Color.black;
            foreach (Image i in root.GetComponentsInChildren<Image>()) i.raycastTarget = false;

            flash = UIFactory.Panel(root, "Flash", new Color(1f, 0.85f, 0.6f, 0f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            flash.sprite = null;
            flash.rectTransform.offsetMin = flash.rectTransform.offsetMax = Vector2.zero;
            flash.raycastTarget = false;

            RectTransform title = UIFactory.Rect(root, "TitleCard", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(0f, 220f));
            titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            titleGroup.blocksRaycasts = false;

            Image band = UIFactory.Panel(title, "Band", new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 190f));
            band.sprite = null;
            band.raycastTarget = false;

            titleText = UIFactory.Label(title, "Title", "", 84, UIFactory.Gold, TextAnchor.MiddleCenter);
            UIFactory.Place(titleText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(0f, 110f));
            titleText.fontStyle = FontStyle.Bold;
            var outline = titleText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.35f, 0.12f, 0.02f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            subtitleText = UIFactory.Label(title, "Subtitle", "", 32, UIFactory.Parchment, TextAnchor.MiddleCenter);
            UIFactory.Place(subtitleText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(0f, 44f));
            subtitleText.fontStyle = FontStyle.Italic;

            // Ornament lines either side of the subtitle (Kenney Fantasy UI divider).
            Sprite div = GameAssets.Instance != null ? GameAssets.Instance.uiDivider : null;
            for (int s = -1; s <= 1; s += 2)
            {
                Image line = UIFactory.Panel(title, "Divider", UIFactory.Gold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(s * 420f, -52f), new Vector2(300f, div != null ? 22f : 3f));
                line.sprite = div;
                line.type = Image.Type.Simple;
                line.preserveAspect = false;
                line.raycastTarget = false;
                if (s < 0) line.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        private void Update()
        {
            bars = Mathf.MoveTowards(bars, barsTarget, Time.unscaledDeltaTime * 2.2f);
            float h = Mathf.SmoothStep(0f, BarHeight, bars);
            topBar.sizeDelta = new Vector2(0f, h);
            bottomBar.sizeDelta = new Vector2(0f, h);
            if (flash.color.a > 0f)
            {
                Color c = flash.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.unscaledDeltaTime * 1.5f);
                flash.color = c;
            }
        }

        // ---------------------------------------------------------------- building blocks

        private static void Run(IEnumerator sequence)
        {
            Cutscene cs = Instance;
            cs.StartCoroutine(cs.Wrap(sequence));
        }

        private int queued;
        private bool playing;

        private IEnumerator Wrap(IEnumerator sequence)
        {
            // Cutscenes never overlap: a later one waits for the current one to finish.
            queued++;
            Active = true;
            while (playing) yield return null;
            playing = true;
            barsTarget = 1f;
            yield return sequence;
            queued--;
            playing = false;
            if (queued > 0) yield break;   // the next one keeps the bars and framing
            barsTarget = 0f;
            IsoCameraFollow.ClearFocus(0.7f);
            titleGroup.alpha = 0f;
            yield return new WaitForSeconds(0.3f);
            if (queued == 0) Active = false;
        }

        private static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
        }

        private IEnumerator TitleCard(string title, string subtitle, float hold, Color colour)
        {
            // Let the act's opening banner finish first so the two titles never overlap.
            while (!string.IsNullOrEmpty(HudMessages.BannerText) && Time.unscaledTime - HudMessages.BannerStart < HudMessages.BannerDuration)
                yield return null;
            titleText.text = title;
            titleText.color = colour;
            subtitleText.text = subtitle;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.5f;
                titleGroup.alpha = Mathf.Clamp01(t);
                titleText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, Mathf.SmoothStep(0f, 1f, t));
                titleText.lineSpacing = 1f;
                yield return null;
            }
            yield return Wait(hold);
            t = 1f;
            while (t > 0f)
            {
                t -= Time.unscaledDeltaTime / 0.5f;
                titleGroup.alpha = Mathf.Clamp01(t);
                yield return null;
            }
        }

        private static IEnumerator Talk(Line[] lines)
        {
            if (lines == null || lines.Length == 0) yield break;
            bool done = false;
            DialogueBox.Play(lines, true, () => done = true);
            while (!done) yield return null;
        }

        private void Flash(float alpha)
        {
            Color c = flash.color;
            c.a = alpha;
            flash.color = c;
        }

        // ---------------------------------------------------------------- scenes

        /// <summary>
        /// Kael faces a boss. Full version (first time): bars, the camera glides to the boss, it roars,
        /// its title card, the dialogue, then back to Kael. Short version (retries): title card only.
        /// </summary>
        public static void BossIntro(BossBase boss, string title, string subtitle, Line[] lines, bool full, Action onDone)
        {
            Run(Instance.BossSequence(boss, title, subtitle, lines, full, onDone));
        }

        private IEnumerator BossSequence(BossBase boss, string title, string subtitle, Line[] lines, bool full, Action onDone)
        {
            if (full)
            {
                PlayerController p = PlayerController.Instance;
                if (p != null)
                {
                    // Start between Kael and the boss, then push in on the boss.
                    IsoCameraFollow.FocusOn(Vector3.Lerp(p.transform.position, boss.transform.position, 0.5f), 8.5f, 0.5f);
                    yield return Wait(0.9f);
                }
                AudioManager.PlayMusic(Music.None);
                IsoCameraFollow.FocusOn(boss.transform.position + Vector3.up * 1.8f, 4.6f, 0.9f);
                yield return Wait(1.4f);
                boss.IntroTaunt();
                AudioManager.Play(Sfx.Roar, 1f, 0.02f);
                AudioManager.Play(Sfx.Cinematic, 0.8f, 0f);
                IsoCameraFollow.Shake(0.35f, 0.9f);
                Flash(0.35f);
                Vfx.Ring(boss.transform.position, new Color(1f, 0.6f, 0.3f), 5f, 60, 0.3f);
                yield return TitleCard(title, subtitle, 1.6f, UIFactory.Gold);
                yield return Talk(lines);
                IsoCameraFollow.FocusOn(Vector3.Lerp(boss.transform.position, p != null ? p.transform.position : boss.transform.position, 0.45f), 8f, 0.6f);
                yield return Wait(0.6f);
            }
            else
            {
                AudioManager.Play(Sfx.Cinematic, 0.6f, 0f);
                yield return TitleCard(title, subtitle, 0.9f, UIFactory.Gold);
            }
            onDone?.Invoke();
        }

        /// <summary>Kael meets a shard: the camera finds it, it blazes up, its name, then it speaks.</summary>
        public static void ShardMeeting(ShardGuide shard, string title, string subtitle, Line[] lines, Action onDone)
        {
            Run(Instance.ShardMeetingSequence(shard, title, subtitle, lines, onDone));
        }

        private IEnumerator ShardMeetingSequence(ShardGuide shard, string title, string subtitle, Line[] lines, Action onDone)
        {
            if (shard != null)
            {
                IsoCameraFollow.FocusOn(shard.transform, 4.2f, 0.8f);
                yield return Wait(1.1f);
                shard.Blaze(1.6f);
                AudioManager.Play(Sfx.Shard, 0.8f, 0f);
                Flash(0.25f);
                Color c = shard.glow != null ? shard.glow.color : UIFactory.Gold;
                Vfx.Burst(shard.transform.position, c, 40, 4f, 0.14f, 1f, 0f);
                Vfx.Ring(shard.transform.position + Vector3.down * 1.5f, c, 2.5f, 40, 0.18f);
                yield return TitleCard(title, subtitle, 1.4f, Color.Lerp(c, Color.white, 0.35f));
            }
            yield return Talk(lines);
            onDone?.Invoke();
        }

        /// <summary>A shard gives Kael its light: dialogue, it flies into his chest, a flash, the gift.</summary>
        public static void ShardFarewell(ShardGuide shard, Line[] lines, Action grant, Action onDone)
        {
            Run(Instance.ShardFarewellSequence(shard, lines, grant, onDone));
        }

        private IEnumerator ShardFarewellSequence(ShardGuide shard, Line[] lines, Action grant, Action onDone)
        {
            PlayerController p = PlayerController.Instance;
            if (p != null) IsoCameraFollow.FocusOn(p.transform.position + Vector3.up * 1.2f, 4.4f, 0.8f);
            yield return Wait(0.8f);
            yield return Talk(lines);
            if (shard != null && shard.gameObject.activeInHierarchy)
            {
                shard.Blaze(2f);
                shard.FadeIntoPlayer();
                AudioManager.Play(Sfx.Shard, 0.8f, 0f);
                float t = 0f;
                while (t < 2f && shard != null && shard.gameObject.activeInHierarchy) { t += Time.deltaTime; yield return null; }
            }
            Flash(0.6f);
            IsoCameraFollow.Shake(0.2f, 0.5f);
            grant?.Invoke();
            yield return Wait(1.6f);
            onDone?.Invoke();
        }
    }
}
