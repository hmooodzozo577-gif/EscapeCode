using System;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Versioned local save structure (JSON). Contains only game progress and preferences - no personal data.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;
        public const int LevelCount = 5;

        public int version = CurrentVersion;
        /// <summary>"en", "ar" or empty (= choose from the operating system language).</summary>
        public string language = "";
        public int highestUnlockedLevel = 1;
        public bool[] completedLevels = new bool[LevelCount];
        public bool hasSeenStory;
        public float masterVolume = 0.8f;
        public float musicVolume = 0.6f;
        public float sfxVolume = 0.85f;
        public bool fullscreen = true;
        public int resolutionWidth;
        public int resolutionHeight;

        /// <summary>Clamp every field into a valid range so a damaged or hand-edited file cannot break the game.</summary>
        public void Sanitize()
        {
            if (completedLevels == null || completedLevels.Length != LevelCount)
            {
                var fixedArray = new bool[LevelCount];
                if (completedLevels != null)
                    Array.Copy(completedLevels, fixedArray, Mathf.Min(LevelCount, completedLevels.Length));
                completedLevels = fixedArray;
            }
            highestUnlockedLevel = Mathf.Clamp(highestUnlockedLevel, 1, LevelCount);
            for (int i = 0; i < LevelCount; i++)
                if (completedLevels[i])
                    highestUnlockedLevel = Mathf.Max(highestUnlockedLevel, Mathf.Min(LevelCount, i + 2));
            if (language != "en" && language != "ar") language = "";
            masterVolume = Clamp01OrDefault(masterVolume, 0.8f);
            musicVolume = Clamp01OrDefault(musicVolume, 0.6f);
            sfxVolume = Clamp01OrDefault(sfxVolume, 0.85f);
            if (resolutionWidth < 640 || resolutionHeight < 360 || resolutionWidth > 16384 || resolutionHeight > 16384)
            {
                resolutionWidth = 0;
                resolutionHeight = 0;
            }
            version = CurrentVersion;
        }

        static float Clamp01OrDefault(float v, float fallback) => float.IsNaN(v) || float.IsInfinity(v) ? fallback : Mathf.Clamp01(v);

        public SaveData Clone() => JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(this));
    }
}
