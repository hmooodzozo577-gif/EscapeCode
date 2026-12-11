using System;
using System.IO;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Local JSON save file in Application.persistentDataPath. Writes are atomic (temp file + replace),
    /// corrupted files are backed up and replaced with defaults, and future versions can be migrated.
    /// </summary>
    public static class SaveManager
    {
        public const string DefaultFileName = "escapecode_save.json";

        static string fileName = DefaultFileName;
        static SaveData data;

        public static event Action Changed;

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, fileName);
        public static string LastLoadMessage { get; private set; } = "";

        /// <summary>Use a separate save file (automated tests) so the player's real progress is untouched.</summary>
        public static void UseProfile(string profileFileName, bool resetToDefaults)
        {
            fileName = string.IsNullOrEmpty(profileFileName) ? DefaultFileName : profileFileName;
            if (resetToDefaults)
            {
                data = new SaveData();
                data.Sanitize();
                Save();
            }
            else
            {
                Load();
            }
        }

        public static void Load()
        {
            data = LoadFromPath(FilePath, out string message);
            LastLoadMessage = message;
        }

        /// <summary>Loads and validates a save file; never throws. Exposed for unit tests.</summary>
        public static SaveData LoadFromPath(string path, out string message)
        {
            message = "defaults";
            SaveData loaded = null;
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    loaded = ParseJson(json, out message);
                    if (loaded == null)
                    {
                        string backup = path + ".corrupt";
                        File.Copy(path, backup, true);
                        message = "corrupt save backed up to " + Path.GetFileName(backup);
                    }
                }
            }
            catch (Exception e)
            {
                message = "load failed: " + e.Message;
                loaded = null;
            }
            if (loaded == null) loaded = new SaveData();
            loaded.Sanitize();
            return loaded;
        }

        public static SaveData ParseJson(string json, out string message)
        {
            message = "ok";
            if (string.IsNullOrWhiteSpace(json))
            {
                message = "empty file";
                return null;
            }
            try
            {
                var parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null)
                {
                    message = "unreadable json";
                    return null;
                }
                if (parsed.version <= 0)
                {
                    message = "missing version";
                    return null;
                }
                if (parsed.version > SaveData.CurrentVersion)
                    message = $"newer save version {parsed.version}; reading known fields";
                // Version migrations go here (none needed for version 1).
                return parsed;
            }
            catch (Exception e)
            {
                message = "json error: " + e.Message;
                return null;
            }
        }

        public static void Save()
        {
            if (data == null) return;
            data.Sanitize();
            try
            {
                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EscapeCode] Could not write save file: " + e.Message);
            }
            Changed?.Invoke();
        }

        public static bool IsUnlocked(int level) => level >= 1 && level <= Data.highestUnlockedLevel;

        public static bool IsCompleted(int level) =>
            level >= 1 && level <= SaveData.LevelCount && Data.completedLevels[level - 1];

        public static bool HasAnyProgress
        {
            get
            {
                if (Data.highestUnlockedLevel > 1) return true;
                foreach (bool c in Data.completedLevels) if (c) return true;
                return false;
            }
        }

        public static void MarkCompleted(int level)
        {
            if (level < 1 || level > SaveData.LevelCount) return;
            Data.completedLevels[level - 1] = true;
            Data.highestUnlockedLevel = Mathf.Max(Data.highestUnlockedLevel, Mathf.Min(SaveData.LevelCount, level + 1));
            Save();
        }

        /// <summary>First unlocked level that is not completed yet, or -1 when everything is done.</summary>
        public static int ContinueLevel()
        {
            for (int i = 1; i <= SaveData.LevelCount; i++)
                if (IsUnlocked(i) && !IsCompleted(i)) return i;
            return -1;
        }

        /// <summary>Erases level progress but keeps language, audio and display preferences.</summary>
        public static void ResetProgress()
        {
            Data.highestUnlockedLevel = 1;
            Data.completedLevels = new bool[SaveData.LevelCount];
            Data.hasSeenStory = false;
            Save();
        }
    }
}
