using UnityEngine;
using UnityEngine.UI;
using DungeonRush.Audio;
using DungeonRush.Systems;

namespace DungeonRush.UI
{
    /// <summary>End screen: which ending you got, your time and deaths, then a credits roll.</summary>
    public class CreditsController : MonoBehaviour
    {
        public float scrollSpeed = 60f;

        private RectTransform roll;
        private float startY;

        private const string CreditsText =
            "DUNGEON RUSH\n\n" +
            "A game by\nAssylzhan  &  Yerdaulet\n\n" +
            "Design, systems, combat, enemies\nAssylzhan\n\n" +
            "Levels, story, dialogue, UI\nYerdaulet\n\n" +
            "Built with\nUnity 6 · Universal Render Pipeline · Input System\n\n" +
            "Art\nKayKit Dungeon Remastered, Adventurers, Skeletons,\nFurniture Bits and Halloween Bits by Kay Lousberg (CC0)\nkaylousberg.com\n\n" +
            "Sound and music\nSynthesised in code for this project\n\n" +
            "Thank you for playing.\n\n\n\n" +
            "Press Esc to return to the menu";

        private void Start()
        {
            UIFactory.LoadSkin();
            Core.TimeControl.SetPaused(false);
            Player.PlayerInputReader.Blocked = false;
            AudioManager.PlayMusic(Music.Ending);
            RectTransform root = (RectTransform)UIFactory.CreateCanvas("CreditsCanvas", 10, transform).transform;
            Image bg = UIFactory.Panel(root, "Bg", Palette.Ink, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

            SaveData d = GameSession.Data;
            string ending = d == null || d.ending == 0 ? "" :
                d.ending == 1 ? "ENDING: THE SPARK GIVEN\nKael and Cinder relit the Core together." :
                                "ENDING: CINDER'S CHOICE\nCinder relit the Core alone. Kael lived to remember her.";
            string stats = d != null && d.ending != 0
                ? $"\n\nTime  {GameSettings.FormatTime(d.playTime)}     Falls  {d.deaths}     Notes  {d.notes.Count}/{Story.Lore.Notes.Length}"
                : "";

            Text text = UIFactory.Label(root, "Roll", (ending.Length > 0 ? ending + stats + "\n\n\n\n" : "") + CreditsText, 34, UIFactory.Parchment, TextAnchor.UpperCenter);
            roll = text.rectTransform;
            UIFactory.Place(roll, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1400f, 3000f));
            text.lineSpacing = 1.2f;
            startY = roll.anchoredPosition.y;
        }

        private void Update()
        {
            roll.anchoredPosition += Vector2.up * scrollSpeed * Time.unscaledDeltaTime;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            bool skip = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                        || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame));
            if (skip || roll.anchoredPosition.y - startY > 2600f) SceneFlow.Load(SceneNames.MainMenu);
        }
    }
}
