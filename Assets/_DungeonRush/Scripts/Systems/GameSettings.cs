using System;
using UnityEngine;

namespace DungeonRush.Systems
{
    /// <summary>Player options, stored in PlayerPrefs (separate from the save file on purpose).</summary>
    public static class GameSettings
    {
        public static float MasterVolume = 0.8f;
        public static float MusicVolume = 0.6f;
        public static float SfxVolume = 0.8f;
        public static bool Fullscreen = true;
        public static int ResolutionIndex = -1;
        public static bool TutorialHints = true;
        public static bool DamageNumbers = true;
        public static bool ScreenShake = true;
        public static bool ShowTimer = false;

        public static event Action Changed;

        private static bool loaded;

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            MasterVolume = PlayerPrefs.GetFloat("dr_master", MasterVolume);
            MusicVolume = PlayerPrefs.GetFloat("dr_music", MusicVolume);
            SfxVolume = PlayerPrefs.GetFloat("dr_sfx", SfxVolume);
            Fullscreen = PlayerPrefs.GetInt("dr_fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            ResolutionIndex = PlayerPrefs.GetInt("dr_resolution", -1);
            TutorialHints = PlayerPrefs.GetInt("dr_hints", 1) == 1;
            DamageNumbers = PlayerPrefs.GetInt("dr_dmgnums", 1) == 1;
            ScreenShake = PlayerPrefs.GetInt("dr_shake", 1) == 1;
            ShowTimer = PlayerPrefs.GetInt("dr_timer", 0) == 1;
            ApplyDisplay();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("dr_master", MasterVolume);
            PlayerPrefs.SetFloat("dr_music", MusicVolume);
            PlayerPrefs.SetFloat("dr_sfx", SfxVolume);
            PlayerPrefs.SetInt("dr_fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("dr_resolution", ResolutionIndex);
            PlayerPrefs.SetInt("dr_hints", TutorialHints ? 1 : 0);
            PlayerPrefs.SetInt("dr_dmgnums", DamageNumbers ? 1 : 0);
            PlayerPrefs.SetInt("dr_shake", ScreenShake ? 1 : 0);
            PlayerPrefs.SetInt("dr_timer", ShowTimer ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ApplyDisplay()
        {
            if (Application.isEditor) return;
            Resolution[] all = Screen.resolutions;
            if (ResolutionIndex >= 0 && ResolutionIndex < all.Length)
            {
                Resolution r = all[ResolutionIndex];
                Screen.SetResolution(r.width, r.height, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            }
            else
            {
                Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            }
        }

        public static float BestTime
        {
            get => PlayerPrefs.GetFloat("dr_besttime", -1f);
            set { PlayerPrefs.SetFloat("dr_besttime", value); PlayerPrefs.Save(); }
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--";
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return $"{m:00}:{s:00.0}";
        }
    }
}
