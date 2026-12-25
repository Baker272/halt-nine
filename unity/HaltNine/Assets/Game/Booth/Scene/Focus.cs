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
    /// and draw the glow around bright things the cheap way.
    /// </summary>
    internal sealed class Focus
    {
        private const float BehindTheWall = 0.75f;
        private const float FullBlurAfter = 3.2f;

        private readonly DepthOfField? _blur;

        public Focus(Transform parent)
        {
            var holder = new GameObject("Focus");
            holder.transform.SetParent(parent, false);
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            if (QualityPresets.Current < QualityPreset.Mac)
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
        public void Set(float toWall)
        {
            if (_blur != null)
            {
                _blur.gaussianStart.Override(toWall + BehindTheWall);
                _blur.gaussianEnd.Override(toWall + BehindTheWall + FullBlurAfter);
            }
        }
    }
}
