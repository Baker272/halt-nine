#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>The player's own settings. They belong to the device and not to the run.</summary>
    internal static class Options
    {
        public static readonly int[] TextSizes = { 100, 130, 160, 200 };
        public static readonly int[] Volumes = { 0, 50, 100 };

        private static readonly Dictionary<string, int> Known = new Dictionary<string, int>();

        private static bool _onlyInMemory;

        /// <summary>Things ease to their place without falling, and nothing swings or shakes. Sounds and knocks stay.</summary>
        public static bool ReducedMotion
        {
            get => Get("reduced_motion", 0) == 1;
            set => Set("reduced_motion", value ? 1 : 0);
        }

        /// <summary>No sparks and no sudden light.</summary>
        public static bool NoFlash
        {
            get => Get("no_flash", 0) == 1;
            set => Set("no_flash", value ? 1 : 0);
        }

        /// <summary>From here on words need more rows, and the panels are arranged for that.</summary>
        public static bool HasBigText => TextSize >= 160;

        /// <summary>In percent.</summary>
        public static int SoundVolume
        {
            get => Get("sound_volume", 100);
            set => Set("sound_volume", value);
        }

        /// <summary>In percent.</summary>
        public static int MusicVolume
        {
            get => Get("music_volume", 100);
            set => Set("music_volume", value);
        }

        /// <summary>Knocks in the hand, on phones.</summary>
        public static bool Haptics
        {
            get => Get("haptics", 1) == 1;
            set => Set("haptics", value ? 1 : 0);
        }

        /// <summary>In percent. One of <see cref="TextSizes"/>.</summary>
        public static int TextSize
        {
            get => Get("text_size", TextSizes[0]);
            set => Set("text_size", value);
        }

        /// <summary>For tests: starts from the usual values, and nothing reaches the settings of a person.</summary>
        internal static void KeepInMemory(bool only = true)
        {
            _onlyInMemory = only;
            Known.Clear();
        }

        // Springs ask in every frame, and the store of the phone is too slow for that.
        private static int Get(string key, int usual)
        {
            if (!Known.TryGetValue(key, out int value))
            {
                value = _onlyInMemory ? usual : PlayerPrefs.GetInt(key, usual);
                Known.Add(key, value);
            }

            return value;
        }

        private static void Set(string key, int value)
        {
            Known[key] = value;
            if (_onlyInMemory)
            {
                return;
            }

            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
}
