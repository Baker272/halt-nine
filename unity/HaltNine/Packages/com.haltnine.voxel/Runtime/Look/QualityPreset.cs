#nullable enable
using System;
using UnityEngine;

namespace HaltNine.Voxel.Look
{
    public enum QualityPreset
    {
        PhoneBattery,
        PhonePretty,
        Mac,
        MacShowcase,
    }

    /// <summary>
    /// The four choices of the Quality menu. Each is a Unity quality level of the same name with
    /// its own pipeline asset, which LookAssets writes.
    /// </summary>
    public static class QualityPresets
    {
        /// <summary>As the menu shows them, in the order of <see cref="QualityPreset"/>.</summary>
        public static readonly string[] Names = { "Phone Battery", "Phone Pretty", "Mac", "Mac Showcase" };

        private static readonly int[] MostPieces = { 24, 80, 128, 256 };

        public static QualityPreset Current
        {
            get
            {
                int preset = Array.IndexOf(Names, QualitySettings.names[QualitySettings.GetQualityLevel()]);
                return preset >= 0 ? (QualityPreset)preset : throw new InvalidOperationException("Unknown quality level.");
            }
        }

        /// <summary>False when this platform's build does not contain that preset.</summary>
        public static bool TryApply(QualityPreset preset)
        {
            int level = Array.IndexOf(QualitySettings.names, Names[(int)preset]);
            if (level < 0)
            {
                return false;
            }

            QualitySettings.SetQualityLevel(level, applyExpensiveChanges: true);
            return true;
        }

        /// <summary>How many cut pieces may lie around at once.</summary>
        public static int PiecesFor(QualityPreset preset) => MostPieces[(int)preset];
    }
}
