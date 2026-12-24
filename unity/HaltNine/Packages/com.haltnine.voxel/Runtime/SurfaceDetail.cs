#nullable enable
using HaltNine.Voxel.Look;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>
    /// Switches the fine patterns on voxel surfaces on and off with the quality level. Phone Battery
    /// goes without them.
    /// </summary>
    public static class SurfaceDetail
    {
        private static readonly int StrengthId = Shader.PropertyToID("_HaltSurfaceDetail");

        /// <summary>0 draws none, 1 is as strong as it gets. It counts until the quality level changes.</summary>
        public static float Strength
        {
            get => Shader.GetGlobalFloat(StrengthId);
            set => Shader.SetGlobalFloat(StrengthId, Mathf.Clamp01(value));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Follow()
        {
            // Play mode can start again without loading the code again, and then this is already in the list.
            QualitySettings.activeQualityLevelChanged -= Apply;
            QualitySettings.activeQualityLevelChanged += Apply;
            Apply(0, 0);
        }

        private static void Apply(int before, int now) =>
            Strength = QualitySettings.names[QualitySettings.GetQualityLevel()] == QualityPresets.Names[(int)QualityPreset.PhoneBattery] ? 0f : 1f;
    }
}
