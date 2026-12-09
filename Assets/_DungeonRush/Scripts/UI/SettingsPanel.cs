using System;
using UnityEngine;
using UnityEngine.UI;
using DungeonRush.Systems;

namespace DungeonRush.UI
{
    /// <summary>
    /// Settings window shared by the main menu and the pause menu: master/music/SFX volume,
    /// resolution, fullscreen, tutorial hints, damage numbers, screen shake, speedrun timer.
    /// Everything is saved to PlayerPrefs.
    /// </summary>
    public static class SettingsPanel
    {
        public static GameObject Build(Transform parent, Action onBack)
        {
            GameSettings.EnsureLoaded();
            Image w = UIFactory.Window(parent, "Settings", new Vector2(860f, 900f), "Settings");
            VerticalLayoutGroup col = UIFactory.Column(w.transform, "Rows", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(720f, 700f), 8f);

            UIFactory.Slider(col.transform, "Master volume", GameSettings.MasterVolume, v => { GameSettings.MasterVolume = v; GameSettings.Save(); });
            UIFactory.Slider(col.transform, "Music volume", GameSettings.MusicVolume, v => { GameSettings.MusicVolume = v; GameSettings.Save(); });
            UIFactory.Slider(col.transform, "Sound effects", GameSettings.SfxVolume, v => { GameSettings.SfxVolume = v; GameSettings.Save(); });

            RectTransform resRow = UIFactory.Rect(col.transform, "Row_Resolution", Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 52f));
            resRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            Text resLabel = UIFactory.Label(resRow, "Label", "Resolution", 28, UIFactory.Parchment);
            UIFactory.Place(resLabel.rectTransform, Vector2.zero, new Vector2(0.4f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Text resValue = UIFactory.Label(resRow, "Value", ResolutionText(), 28, UIFactory.Gold, TextAnchor.MiddleCenter);
            UIFactory.Place(resValue.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.9f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Button prev = UIFactory.Button(resRow, "<", () => { StepResolution(-1); resValue.text = ResolutionText(); }, new Vector2(48f, 44f));
            UIFactory.Place((RectTransform)prev.transform, new Vector2(0.44f, 0.5f), new Vector2(0.44f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 44f));
            Button next = UIFactory.Button(resRow, ">", () => { StepResolution(1); resValue.text = ResolutionText(); }, new Vector2(48f, 44f));
            UIFactory.Place((RectTransform)next.transform, new Vector2(0.97f, 0.5f), new Vector2(0.97f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 44f));

            UIFactory.Toggle(col.transform, "Fullscreen", GameSettings.Fullscreen, v => { GameSettings.Fullscreen = v; GameSettings.Save(); GameSettings.ApplyDisplay(); });
            UIFactory.Toggle(col.transform, "Tutorial hints", GameSettings.TutorialHints, v => { GameSettings.TutorialHints = v; GameSettings.Save(); });
            UIFactory.Toggle(col.transform, "Damage numbers", GameSettings.DamageNumbers, v => { GameSettings.DamageNumbers = v; GameSettings.Save(); });
            UIFactory.Toggle(col.transform, "Screen shake", GameSettings.ScreenShake, v => { GameSettings.ScreenShake = v; GameSettings.Save(); });
            UIFactory.Toggle(col.transform, "Speedrun timer", GameSettings.ShowTimer, v => { GameSettings.ShowTimer = v; GameSettings.Save(); });

            Button back = UIFactory.Button(w.transform, "Back", onBack, new Vector2(300f, 64f));
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(300f, 64f));
            return w.gameObject;
        }

        private static string ResolutionText()
        {
            if (GameSettings.ResolutionWidth > 0 && GameSettings.ResolutionHeight > 0)
                return $"{GameSettings.ResolutionWidth} x {GameSettings.ResolutionHeight}";
            var all = GameSettings.UniqueResolutions();
            int i = GameSettings.ResolutionIndex;
            if (i < 0 || i >= all.Count) return $"{Screen.width} x {Screen.height}";
            return $"{all[i].x} x {all[i].y}";
        }

        private static void StepResolution(int step)
        {
            var all = GameSettings.UniqueResolutions();
            if (all.Count == 0) return;
            int i = -1;
            if (GameSettings.ResolutionWidth > 0 && GameSettings.ResolutionHeight > 0)
                i = all.FindIndex(r => r.x == GameSettings.ResolutionWidth && r.y == GameSettings.ResolutionHeight);
            if (i < 0)
                i = all.FindIndex(r => r.x == Screen.width && r.y == Screen.height);
            if (i < 0) i = all.Count - 1;
            i = Mathf.Clamp(i + step, 0, all.Count - 1);
            GameSettings.ResolutionIndex = i;
            GameSettings.ResolutionWidth = all[i].x;
            GameSettings.ResolutionHeight = all[i].y;
            GameSettings.Save();
            GameSettings.ApplyDisplay();
        }
    }
}
