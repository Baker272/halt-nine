#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// Where everything in the booth stands, and what each shot shows. This is the one table for it, in
    /// metres from the middle of the desk top: X runs right, Y up and Z away from the player. The baked
    /// light belongs to these places, so whoever moves something big has to bake again.
    /// </summary>
    internal static class Places
    {
        /// <summary>The middle of the bag's foot.</summary>
        public static readonly Vector3 Bag = new Vector3(0.3f, 0f, 0.05f);
        public static readonly Vector3 Blotter = Bag + new Vector3(0f, -0.004f, -0.14f);
        public static readonly Vector3 Lamp = new Vector3(0.62f, 0f, 0.13f);
        public static readonly Vector3 Tray = new Vector3(0.93f, 0f, -0.26f);

        /// <summary>The front left corner of the scale, when no bag is on it.</summary>
        public static readonly Vector3 Scale = new Vector3(-1.02f, 0f, -0.02f);

        /// <summary>The front left corner of the X-ray cabinet.</summary>
        public static readonly Vector3 Cabinet = new Vector3(0.86f, 0f, -0.02f);
        public static readonly Vector3 Lever = new Vector3(1.68f, 0f, 0f);
        public static readonly Vector3 FirstStamp = new Vector3(-1.2f, 0f, -0.26f);
        public const float StampStep = 0.17f;

        // The papers come in over the sill, lie between the first two and can be pushed around in the reach.
        public static readonly Vector2 PaperSill = new Vector2(-0.24f, 0.24f);
        public static readonly Rect PaperReach = Rect.MinMaxRect(-0.46f, -0.36f, 0f, 0.24f);
        public static readonly Rect PaperFan = Rect.MinMaxRect(-0.36f, -0.27f, -0.08f, -0.13f);

        // The wall and what hangs on it.
        public const float WallFront = 0.33f;
        // On a Mac and an open phone the room shows behind the papers too, so the wall goes on far past the desk.
        public const float WallLeft = -4.6f;
        public const float WallRight = 5f;
        public const float WallLow = -2.4f;
        public const float WallHigh = 3f;

        /// <summary>The middle of the window's lower edge.</summary>
        public static readonly Vector3 Window = new Vector3(-0.5f, 0.06f, WallFront + 0.005f);
        public static readonly Vector3 Clock = new Vector3(0.13f, 0.66f, 0.28f);
        public static readonly Vector3 Rail = new Vector3(0.1f, 1.5f, 0.32f);

        /// <summary>The lower left corner of the Board's frame.</summary>
        public static readonly Vector3 Board = new Vector3(0.5f, 0.6f, 0.26f);

        /// <summary>Whoever is being checked, in the open half of the window.</summary>
        public static readonly Vector3 Person = new Vector3(-0.26f, 0f, 0.5f);

        // The desk consists of three parts side by side.
        public const float DeskFront = -0.42f;
        public const float DeskMiddle = 0.45f;
        public const float DeskPart = 1.2f;

        /// <summary>The hole in the wall behind the window, from the middle of its lower edge.</summary>
        public static readonly Rect WindowHole = Rect.MinMaxRect(-0.46f, 0.03f, 0.46f, 0.76f);

        /// <summary>The box that has to fit into the open part of the screen, and how far the camera looks down.</summary>
        public static (Bounds Box, float Pitch) FrameOf(Shot shot, ScreenLayout layout)
        {
            bool isWide = layout == ScreenLayout.Mac || layout == ScreenLayout.HalfOpen;
            return shot switch
            {
                Shot.Lever when !isWide => (Between(0.47f, 0.02f, 0f, 1.86f, 1.44f, 0.3f), 3f),
                Shot.Lever => FrameOf(Shot.Board, layout),
                Shot.Bag => (Between(-0.02f, 0f, -0.33f, 0.62f, 0.36f, 0.1f), 30f),
                Shot.Plate => (Between(0.85f, 0f, -0.16f, 1.57f, 0.54f, 0f), 14f),
                Shot.Board => isWide
                    ? (Between(0.05f, -0.02f, 0f, 1.95f, 1.44f, 0.3f), 3f)
                    : (Between(0.47f, 0.57f, 0.2f, 1.54f, 1.44f, 0.3f), 2f),
                _ => isWide
                    ? (Between(-1.29f, -0.08f, -0.3f, 1.55f, 1f, 0.3f), 20f)
                    : (Between(-0.5f, -0.02f, -0.2f, 0.58f, 0.74f, 0.3f), 25f),
            };
        }

        private static Bounds Between(float left, float low, float near, float right, float high, float far)
        {
            var box = default(Bounds);
            box.SetMinMax(new Vector3(left, low, near), new Vector3(right, high, far));
            return box;
        }
    }
}
