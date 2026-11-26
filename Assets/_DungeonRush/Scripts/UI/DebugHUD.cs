using UnityEngine;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Systems;

namespace DungeonRush.UI
{
    /// <summary>
    /// Developer overlay (F3): FPS, enemy count, player state. F4 grants every unlock and 500 embers
    /// for testing. Only active in the Editor and development builds.
    /// </summary>
    public class DebugHUD : MonoBehaviour
    {
        private bool visible;
        private float fps;
        private GUIStyle style;

        private void Update()
        {
            if (!Debug.isDebugBuild) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.f3Key.wasPressedThisFrame) visible = !visible;
            if (kb.f4Key.wasPressedThisFrame && GameSession.Data != null)
            {
                SaveData d = GameSession.Data;
                d.hasBow = d.hasStaff = d.shadowRoll = d.flameDash = d.sparkParry = true;
                d.embers += 500;
                GameSession.NotifyChanged();
                HudMessages.Toast("Debug: everything unlocked, +500 embers.");
            }
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.1f);
        }

        private void OnGUI()
        {
            if (!visible) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 20, normal = { textColor = Color.white } };
            int alive = 0;
            foreach (EnemyBase e in EnemyBase.All) if (e != null && e.IsAlive) alive++;
            PlayerController p = PlayerController.Instance;
            string state = p == null ? "no player" : $"pos {p.transform.position:F1}  hp {p.Health.Current:F0}";
            GUI.Label(new Rect(20, Screen.height - 110, 900, 100), $"FPS {fps:F0}   enemies alive {alive}\n{state}\nF4: unlock all", style);
        }
    }
}
