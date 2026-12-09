using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DungeonRush.Systems
{
    /// <summary>Everything that survives quitting the game. Written as JSON at campfires and act changes.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string scene = SceneNames.Act1;
        public string campfireId = "";

        public int embers;
        public int healthLevel;
        public int damageLevel;
        public int staminaLevel;
        public int flaskLevel;

        public bool hasBow;
        public bool hasStaff;
        public bool shadowRoll;
        public bool flameDash;
        public bool sparkParry;

        public float playTime;
        public int ending;
        public int deaths;

        public List<string> notes = new List<string>();
        public List<string> flags = new List<string>();
    }

    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Act1 = "Act1_Crownhall";
        public const string Act2 = "Act2_Forge";
        public const string Act3 = "Act3_Throne";
        public const string Credits = "Credits";
        public const string Sandbox = "Sandbox";
    }

    public static class SaveSystem
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "dungeonrush_save.json");

        public static bool Exists => File.Exists(FilePath);

        public static void Write(SaveData data)
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Dungeon Rush: could not save: " + e.Message);
            }
        }

        public static SaveData Read()
        {
            try
            {
                if (!Exists) return null;
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data != null)
                {
                    if (data.flags == null) data.flags = new List<string>();
                    if (data.notes == null) data.notes = new List<string>();
                }
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Dungeon Rush: save file unreadable, starting fresh: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (Exists) File.Delete(FilePath);
        }
    }

    /// <summary>
    /// The run in progress. Lives across scene loads. Scenes read unlocks and flags from here,
    /// so you can also press Play in any act directly: missing unlocks are granted for testing.
    /// </summary>
    public static class GameSession
    {
        public static SaveData Data { get; private set; }

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Data = null;
            Changed = null;
        }

        public static void NewGame()
        {
            Data = new SaveData();
            SaveSystem.Delete();
            Changed?.Invoke();
        }

        public static bool LoadFromDisk()
        {
            SaveData d = SaveSystem.Read();
            if (d == null) return false;
            Data = d;
            Changed?.Invoke();
            return true;
        }

        public static void Save()
        {
            if (Data != null) SaveSystem.Write(Data);
        }

        /// <summary>Called by each act's GameManager. Grants what earlier acts would have given.</summary>
        public static void EnsureForAct(int act)
        {
            if (Data == null)
            {
                Data = new SaveData();
                if (act >= 2) { Data.hasBow = true; Data.shadowRoll = true; Data.embers = 120; }
                if (act >= 3) { Data.hasStaff = true; Data.flameDash = true; Data.embers = 300; }
                if (act >= 99) { Data.hasBow = Data.hasStaff = Data.shadowRoll = Data.flameDash = Data.sparkParry = true; Data.embers = 999; }
            }
            Changed?.Invoke();
        }

        public static bool HasFlag(string flag) => Data != null && !string.IsNullOrEmpty(flag) && Data.flags.Contains(flag);

        public static void SetFlag(string flag)
        {
            if (Data == null || string.IsNullOrEmpty(flag) || Data.flags.Contains(flag)) return;
            Data.flags.Add(flag);
        }

        public static void AddNote(string id)
        {
            if (Data == null || Data.notes.Contains(id)) return;
            Data.notes.Add(id);
            Changed?.Invoke();
        }

        public static void NotifyChanged() => Changed?.Invoke();

        public static int Embers
        {
            get => Data != null ? Data.embers : 0;
            set
            {
                if (Data == null) return;
                Data.embers = Mathf.Max(0, value);
                Changed?.Invoke();
            }
        }
    }
}
