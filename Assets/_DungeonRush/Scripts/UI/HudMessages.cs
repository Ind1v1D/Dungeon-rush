using UnityEngine;

namespace DungeonRush.UI
{
    /// <summary>
    /// Tiny message hub so world objects can show prompts, toasts, tutorial hints and banners
    /// without knowing anything about the HUD that draws them.
    /// </summary>
    public static class HudMessages
    {
        private static object promptOwner;

        public static string Prompt { get; private set; }
        public static string ToastText { get; private set; }
        public static float ToastUntil { get; private set; }
        public static string HintText { get; private set; }
        public static float HintUntil { get; private set; }
        public static string BannerText { get; private set; }
        public static float BannerStart { get; private set; }
        public static float BannerDuration { get; private set; }
        public static float StaminaFlashUntil { get; private set; }

        public static void ShowPrompt(object owner, string text)
        {
            promptOwner = owner;
            Prompt = text;
        }

        public static void HidePrompt(object owner)
        {
            if (promptOwner != owner) return;
            promptOwner = null;
            Prompt = null;
        }

        public static void Toast(string text, float seconds = 2.5f)
        {
            ToastText = text;
            ToastUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Tutorial input hint (hidden when "Tutorial hints" is off in Settings).</summary>
        public static void Hint(string text, float seconds = 4f)
        {
            if (!Systems.GameSettings.TutorialHints) return;
            HintText = text;
            HintUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Big centred title (act names, new abilities, boss defeated).</summary>
        public static void Banner(string text, float seconds = 2.5f)
        {
            BannerText = text;
            BannerStart = Time.unscaledTime;
            BannerDuration = seconds;
        }

        public static void FlashStamina() => StaminaFlashUntil = Time.unscaledTime + 0.3f;

        /// <summary>When the ember counter last gained (the HUD pops the coin icon).</summary>
        public static float EmbersPulseAt { get; private set; } = -10f;
        public static void PulseEmbers() => EmbersPulseAt = Time.unscaledTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            promptOwner = null;
            Prompt = null;
            ToastText = null;
            ToastUntil = 0f;
            HintText = null;
            HintUntil = 0f;
            BannerText = null;
        }
    }

    /// <summary>Floating damage numbers (toggle in Settings). Drawn by GameUI.</summary>
    public static class DamageNumbers
    {
        public static System.Action<Vector3, float, bool> Handler;

        public static void Spawn(Vector3 worldPos, float amount, bool big)
        {
            if (!Systems.GameSettings.DamageNumbers) return;
            Handler?.Invoke(worldPos, amount, big);
        }
    }
}
