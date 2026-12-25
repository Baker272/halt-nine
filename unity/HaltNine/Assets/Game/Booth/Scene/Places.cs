#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// Where everything in the booth stands, and what each shot shows. This is the one table for it, in
    /// metres from the middle of the desk top: X runs right, Y up and Z away from the player. The numbers
    /// are those of assets-src/light/layout.py, and the baked light belongs to them. Change both and bake
    /// again. docs/briefs/LAYOUT-booth.md says why they are what they are.
    /// </summary>
    internal static class Places
    {
        /// <summary>The middle of the bag's foot.</summary>
        public static readonly Vector3 Bag = new Vector3(0.3f, 0f, 0.1f);
        public static readonly Vector3 Blotter = Bag + new Vector3(0f, -0.004f, -0.19f);

        /// <summary>In the middle of the lamp's pool, where the bag was.</summary>
        public static readonly Vector3 Find = Bag + new Vector3(0f, 0.002f, -0.12f);
        public static readonly Vector3 Lamp = new Vector3(0.6f, 0f, 0.1f);
        public static readonly Vector3 Tray = new Vector3(0.49f, 0f, -0.5f);

        /// <summary>The front left corner of the scale, when no bag is on it.</summary>
        public static readonly Vector3 Scale = new Vector3(-0.84f, 0f, 0f);

        /// <summary>The front left corner of the X-ray cabinet.</summary>
        public static readonly Vector3 Cabinet = new Vector3(0.78f, 0f, -0.02f);
        public static readonly Vector3 Lever = new Vector3(1.57f, 0f, 0f);
        public static readonly Vector3 FirstStamp = new Vector3(-0.6f, 0f, -0.56f);
        public const float StampStep = 0.18f;

        // The papers come in over the sill, lie between the first two and can be pushed around in the reach.
        public static readonly Vector2 PaperSill = new Vector2(-0.24f, 0.24f);
        public static readonly Rect PaperReach = Rect.MinMaxRect(-0.5f, -0.42f, 0f, 0.24f);
        public static readonly Rect PaperFan = Rect.MinMaxRect(-0.37f, -0.17f, -0.11f, -0.03f);

        // The wall and what hangs on it.
        public const float WallFront = 0.33f;
        // On a Mac and an open phone the room shows behind the papers too, so the wall goes on far past the desk.
        public const float WallLeft = -4.6f;
        public const float WallRight = 5f;
        public const float WallLow = -1.7f;
        public const float WallHigh = 3f;

        /// <summary>The middle of the window's lower edge.</summary>
        public static readonly Vector3 Window = new Vector3(-0.5f, 0.06f, WallFront + 0.005f);
        public static readonly Vector3 Clock = new Vector3(0.12f, 0.66f, 0.28f);

        /// <summary>The lower left corner of the slate, on the free wall between the window and the lamp.</summary>
        public static readonly Vector3 Slate = new Vector3(0f, 0.31f, WallFront - 0.02f);
        public static readonly Vector3 Rail = new Vector3(0.1f, 1.5f, 0.32f);

        /// <summary>The lower left corner of the Board's frame.</summary>
        public static readonly Vector3 Board = new Vector3(0.42f, 0.57f, 0.26f);

        /// <summary>Whoever is being checked, in the open half of the window.</summary>
        public static readonly Vector3 Person = new Vector3(-0.26f, 0f, 0.5f);

        // The desk consists of three parts side by side, with a row of counter behind them up to the wall.
        public const float DeskFront = -0.66f;
        public const float DeskMiddle = 0.15f;
        public const float CounterBack = 0.3f;
        public const float DeskPart = 1.2f;

        /// <summary>The hole in the wall behind the window, from the middle of its lower edge.</summary>
        public static readonly Rect WindowHole = Rect.MinMaxRect(-0.46f, 0.03f, 0.46f, 0.76f);

        /// <summary>Where the pieces of a cut bag may come down, from low to high.</summary>
        public static readonly Vector3 PiecesLow = new Vector3(-0.2f, -0.28f, -0.64f);
        public static readonly Vector3 PiecesHigh = new Vector3(0.82f, 0f, 0.1f);

        /// <summary>
        /// The box that has to fit into the hole between the panels, how far the camera looks down, and how
        /// tall its view of the hole is, both in degrees. A box that reaches far behind the wall lifts the
        /// view off the front of the desk.
        /// </summary>
        public static Framing FrameOf(Shot shot, ScreenLayout layout)
        {
            bool isWide = layout == ScreenLayout.HalfOpen;
            switch (shot)
            {
                case Shot.Bag:
                    return new Framing(-0.02f, 0f, -0.28f, 0.62f, 0.36f, 0.15f, 30f, 30f);
                case Shot.Plate:
                    return new Framing(0.76f, 0f, -0.04f, 1.5f, 0.56f, 0f, 6f, 30f);
                case Shot.Board:
                case Shot.Lever:
                    return isWide ? new Framing(0f, -0.02f, 0f, 1.85f, 1.41f, 0.3f, 3f, 30f)
                        : shot == Shot.Lever ? new Framing(0.39f, 0.02f, 0f, 1.76f, 1.41f, 0.3f, 3f, 30f)
                        : new Framing(0.39f, 0.54f, 0.2f, 1.46f, 1.41f, 0.3f, 2f, 30f);
                default:
                    return layout switch
                    {
                        ScreenLayout.Cover => new Framing(-0.6f, 0f, -0.64f, 0.65f, 0.72f, 2f, 28f, 40f),
                        ScreenLayout.Inner => new Framing(-0.61f, 0f, -0.64f, 0.66f, 0.95f, 2f, 33f, 48f),
                        ScreenLayout.HalfOpen => new Framing(-1f, 0f, -0.66f, 1.3f, 0.82f, 0.33f, 25f, 30f),
                        _ => new Framing(-0.61f, 0f, -0.64f, 0.66f, 0.72f, 1.5f, 28f, 40f),
                    };
            }
        }
    }

    /// <summary>What a shot has to show, and through how wide a lens.</summary>
    internal readonly struct Framing
    {
        public Framing(float left, float low, float near, float right, float high, float far, float pitch, float view)
        {
            var box = default(Bounds);
            box.SetMinMax(new Vector3(left, low, near), new Vector3(right, high, far));
            Box = box;
            Pitch = pitch;
            View = view;
        }

        public Bounds Box { get; }

        public float Pitch { get; }

        public float View { get; }
    }
}
