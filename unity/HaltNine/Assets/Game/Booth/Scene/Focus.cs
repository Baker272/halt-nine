#nullable enable
using HaltNine.Voxel.Look;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaltNine.Booth
{
    /// <summary>
    /// The soft blur that makes the booth look like a small model. Only what lies behind the wall gets
    /// it, so nothing that has to be read is ever soft. Phones do without until somebody measured it there,
    /// and draw the glow around bright things the cheap way. Nothing glows while a plate is being read,
    /// because the halo of a metal thing would lie over an empty space beside it.
    /// </summary>
    internal sealed class Focus
    {
        private const float BehindTheWall = 0.75f;
        private const float FullBlurAfter = 3.2f;

        private const float SecondsToSettle = 0.3f;

        /// <summary>Lets a Mac draw as a phone does. The Editor has no phone presets on a Mac.</summary>
        internal static bool LooksLikeAPhone { get; set; }

        private readonly DepthOfField? _blur;
        private readonly Volume _exact;
        private bool _readsPlate;

        public Focus(Transform parent)
        {
            _exact = new GameObject("No Halo").AddComponent<Volume>();
            _exact.transform.SetParent(parent, false);
            _exact.isGlobal = true;
            _exact.priority = 2f;
            _exact.weight = 0f;
            _exact.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            _exact.sharedProfile.Add<Bloom>().intensity.Override(0f);

            var holder = new GameObject("Focus");
            holder.transform.SetParent(parent, false);
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            if (QualityPresets.Current < QualityPreset.Mac || LooksLikeAPhone)
            {
                var bloom = volume.sharedProfile.Add<Bloom>();
                bloom.filter.Override(BloomFilterMode.Dual);
                bloom.downscale.Override(BloomDownscaleMode.Quarter);
                return;
            }

            _blur = volume.sharedProfile.Add<DepthOfField>();
            _blur.mode.Override(DepthOfFieldMode.Gaussian);
            _blur.gaussianMaxRadius.Override(1.1f);
            _blur.highQualitySampling.Override(true);
        }

        /// <param name="toWall">How far the wall is from the camera, straight ahead.</param>
        /// <param name="readsPlate">Whether the camera looks at the X-ray glass.</param>
        public void Set(float toWall, bool readsPlate)
        {
            _readsPlate = readsPlate;
            if (_blur != null)
            {
                _blur.gaussianStart.Override(toWall + BehindTheWall);
                _blur.gaussianEnd.Override(toWall + BehindTheWall + FullBlurAfter);
            }
        }

        public void Tick(float seconds) =>
            _exact.weight = Mathf.MoveTowards(_exact.weight, _readsPlate ? 1f : 0f, seconds / SecondsToSettle);
    }
}
