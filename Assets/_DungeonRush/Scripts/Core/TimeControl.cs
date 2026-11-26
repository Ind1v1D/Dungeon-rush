using UnityEngine;

namespace DungeonRush.Core
{
    /// <summary>
    /// The only script allowed to change Time.timeScale. Combines pause, hit-stop and slow motion
    /// so they never fight each other (e.g. a hit-stop ending must not un-pause the game).
    /// </summary>
    public class TimeControl : MonoBehaviour
    {
        private static TimeControl instance;

        public static bool Paused { get; private set; }

        /// <summary>True while the singleton exists (avoid creating it from OnDestroy during shutdown).</summary>
        public static bool Exists => instance != null;

        private float hitStopUntil;
        private float slowUntil;
        private float slowFactor = 1f;

        private static TimeControl Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[TimeControl]");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<TimeControl>();
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            Paused = false;
        }

        public static void SetPaused(bool paused)
        {
            Paused = paused;
            Instance.Apply();
        }

        public static void HitStop(float duration)
        {
            if (duration <= 0f) return;
            var t = Instance;
            t.hitStopUntil = Mathf.Max(t.hitStopUntil, Time.unscaledTime + duration);
            t.Apply();
        }

        public static void SlowMotion(float factor, float duration)
        {
            var t = Instance;
            t.slowFactor = Mathf.Clamp(factor, 0.05f, 1f);
            t.slowUntil = Time.unscaledTime + duration;
            t.Apply();
        }

        public static void ClearEffects()
        {
            var t = Instance;
            t.hitStopUntil = 0f;
            t.slowUntil = 0f;
            t.Apply();
        }

        private void Update() => Apply();

        private void Apply()
        {
            float now = Time.unscaledTime;
            float scale = 1f;
            if (Paused || now < hitStopUntil) scale = 0f;
            else if (now < slowUntil) scale = slowFactor;
            if (!Mathf.Approximately(Time.timeScale, scale)) Time.timeScale = scale;
        }
    }
}
