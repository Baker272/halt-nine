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
            Shine = 1f,
            Window = 1f,
            Key = 1f,
            KeyAngle = 95f,
            KeyCore = 45f,
            Bulb = 0.22f,
            BulbRange = 0.8f,
            Board = 1.5f,
            Face = 2.1f,
            Left = 0.9f,
            BoardFrom = new Vector3(1f, 1.5f, -1f),
        };

        /// <summary>After the hero frames: a dark room, a bright pool under the lamp and a quiet Board.</summary>
        public static readonly BoothMood LampLit = new BoothMood
        {
            Room = 0.52f,
            Shine = 0.35f,
            Window = 0.8f,
            Key = 1.25f,
            KeyAngle = 66f,
            KeyCore = 18f,
            Bulb = 0.42f,
            BulbRange = 0.95f,
            Board = 2.3f,
            Face = 1.9f,
            Left = 0.3f,

            // From the side, so that no metal on the Board throws it straight at the player.
            BoardFrom = new Vector3(-0.7f, 2.4f, -1.5f),
        };

        public static BoothMood Now => LampLit;

        private BoothMood()
        {
        }

        /// <summary>The light that comes from everywhere, compared with the look of the voxel package.</summary>
        public float Room { get; private set; }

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

        public Vector3 BoardFrom { get; private set; }
    }
}
