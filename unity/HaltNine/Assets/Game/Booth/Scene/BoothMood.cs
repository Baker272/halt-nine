#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// How the room is lit, as one set of numbers. <see cref="Now"/> is the only line to change to go
    /// back to another set.
    /// </summary>
    internal sealed class BoothMood
    {
        /// <summary>The first light: the whole room is bright.</summary>
        public static readonly BoothMood Even = new BoothMood
        {
            Room = 1f,
            RoomColour = Color.white,
            Shine = 1f,
            Window = 1f,
            Key = 1f,
            KeyColour = Color.white,
            BulbColour = new Color(1f, 0.8f, 0.6f),
            KeyAngle = 95f,
            KeyCore = 45f,
            Bulb = 0.22f,
            BulbRange = 0.8f,
            Board = 1.5f,
            BoardCone = 0f,
            Face = 2.1f,
            Left = 0.9f,
            Glow = 0.2f,
            BoardFrom = new Vector3(1f, 1.5f, -1f),
        };

        /// <summary>After the hero frames: a dark room, a bright pool under the lamp and a quiet Board.</summary>
        public static readonly BoothMood LampLit = new BoothMood
        {
            Room = 0.38f,
            RoomColour = new Color(0.62f, 0.86f, 1f),
            Shine = 0.3f,
            Window = 0.75f,
            Key = 1.75f,
            KeyColour = new Color(1f, 0.8f, 0.56f),
            KeyAngle = 58f,
            KeyCore = 8f,
            Bulb = 0.34f,
            BulbRange = 0.75f,
            BulbColour = new Color(1f, 0.62f, 0.3f),
            Board = 6f,
            BoardCone = 34f,
            Face = 2.1f,
            Left = 0.35f,
            Cabinet = 1.6f,
            Glow = 0.9f,
            Night = 5f,

            // From the side, so that no metal on the Board throws it straight at the player.
            BoardFrom = new Vector3(-0.7f, 2.4f, -1.5f),
        };

        public static BoothMood Now => LampLit;

        private BoothMood()
        {
        }

        /// <summary>The light that comes from everywhere, compared with the look of the voxel package.</summary>
        public float Room { get; private set; }

        public Color RoomColour { get; private set; }

        /// <summary>How much metal shows of the room.</summary>
        public float Shine { get; private set; }

        /// <summary>The cold light from outside, compared with the look.</summary>
        public float Window { get; private set; }

        /// <summary>The one strong warm light over the bag, compared with the look.</summary>
        public float Key { get; private set; }

        /// <summary>How wide the pool under it is, in degrees, and how much of it is fully lit.</summary>
        public float KeyAngle { get; private set; }

        public float KeyCore { get; private set; }

        public float Bulb { get; private set; }

        public float BulbRange { get; private set; }

        public float Board { get; private set; }

        public float Face { get; private set; }

        public float Left { get; private set; }

        public float Cabinet { get; private set; }

        /// <summary>Tints the light of the look. The lamp is the only warm thing in a cold night.</summary>
        public Color KeyColour { get; private set; }

        public Color BulbColour { get; private set; }

        /// <summary>The cold light on the platform, from behind everyone at the window.</summary>
        public float Night { get; private set; }

        /// <summary>The lit air under the lamp.</summary>
        public float Glow { get; private set; }

        /// <summary>How wide the light on the Board is, in degrees. 0 lets it shine everywhere.</summary>
        public float BoardCone { get; private set; }

        public Vector3 BoardFrom { get; private set; }
    }
}
