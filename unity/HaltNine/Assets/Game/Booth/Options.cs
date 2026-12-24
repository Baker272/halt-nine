#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>The player's own settings. They belong to the device and not to the run.</summary>
    internal static class Options
    {
        public static readonly int[] TextSizes = { 100, 130, 160, 200 };

        /// <summary>Things are where they belong at once, and nothing swings or shakes.</summary>
        public static bool ReducedMotion
        {
            get => PlayerPrefs.GetInt("reduced_motion", 0) == 1;
            set => Set("reduced_motion", value ? 1 : 0);
        }

        /// <summary>No sparks and no sudden light.</summary>
        public static bool NoFlash
        {
            get => PlayerPrefs.GetInt("no_flash", 0) == 1;
            set => Set("no_flash", value ? 1 : 0);
        }

        /// <summary>In percent. One of <see cref="TextSizes"/>.</summary>
        public static int TextSize
        {
            get => PlayerPrefs.GetInt("text_size", TextSizes[0]);
            set => Set("text_size", value);
        }

        private static void Set(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
}
