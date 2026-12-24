#nullable enable
using HaltNine.Stage;
using UnityEngine;

namespace HaltNine.Booth
{
    internal enum ScreenLayout
    {
        /// <summary>Tall and narrow: the closed phone.</summary>
        Cover,

        /// <summary>Nearly square: the open phone. Two columns, with the fold between them.</summary>
        Inner,

        /// <summary>The open phone standing on a table: the booth on the upright half, the papers on the flat one.</summary>
        HalfOpen,

        /// <summary>Wide: papers left, booth in the middle, rulebook right.</summary>
        Mac,
    }

    /// <summary>The screen as the layout sees it.</summary>
    internal readonly struct ScreenShape
    {
        private const float DotsPerInch = 160f;
        private const float TallestCover = 0.7f;
        private const float WidestInner = 1.35f;
        private const float LowestMac = 600f;

        public ScreenShape(int width, int height, float scale, ScreenLayout layout, Rect safe)
        {
            Width = width;
            Height = height;
            Scale = scale;
            Layout = layout;
            Safe = safe;
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>Pixels for one unit of the layout. On phones a unit is 1/160 inch, as Android counts.</summary>
        public float Scale { get; }

        public ScreenLayout Layout { get; }

        /// <summary>The part without cameras and round corners, in pixels from the lower left.</summary>
        public Rect Safe { get; }

        public float Aspect => (float)Width / Height;

        public static ScreenShape Now()
        {
            int width = Mathf.Max(1, Screen.width);
            int height = Mathf.Max(1, Screen.height);
            float scale = Application.isMobilePlatform && Screen.dpi > 0f ? Screen.dpi / DotsPerInch : Mathf.Max(0.8f, height / 860f);
            return new ScreenShape(width, height, scale, LayoutFor(width, height, scale, FoldState.IsTableTop), Screen.safeArea);
        }

        public static ScreenLayout LayoutFor(int width, int height, float scale, bool isTableTop)
        {
            if (isTableTop)
            {
                return ScreenLayout.HalfOpen;
            }

            float aspect = (float)width / height;
            return aspect < TallestCover ? ScreenLayout.Cover
                : aspect < WidestInner || height / scale < LowestMac ? ScreenLayout.Inner
                : ScreenLayout.Mac;
        }

        public bool SameAs(ScreenShape other) =>
            Width == other.Width && Height == other.Height && Scale == other.Scale && Layout == other.Layout && Safe == other.Safe;
    }
}
