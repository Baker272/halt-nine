#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The signs for suits, stamps and tools. They are drawn by assets-src/signs, white on clear, and
    /// ProjectSetup copies them here. One dot of a sign is two pixels.
    /// </summary>
    internal static class Signs
    {
        private const string Folder = "Signs/";
        private const int PixelsPerDot = 2;

        private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

        public static Texture2D Of(Suit suit) => Get("suit_" + suit.ToString().ToLowerInvariant());

        /// <summary>Whoever got on after the conductor counted.</summary>
        public static Texture2D Late => Get("tally_late");

        /// <summary>The picture of a seal, from what a fact says, such as shape.bell.</summary>
        public static Texture2D OfSeal(string shape) => Get("seal_" + shape.Substring(shape.IndexOf('.') + 1));

        /// <summary>Whether a sign has ink at this dot, counted from its lower left corner.</summary>
        public static bool HasDot(Texture2D sign, int x, int y) => sign.GetPixel(x * PixelsPerDot, y * PixelsPerDot).a > 0.5f;

        public static Texture2D Get(string name)
        {
            if (!Loaded.TryGetValue(name, out Texture2D? sign) || sign == null)
            {
                sign = Resources.Load<Texture2D>(Folder + name);
                if (sign == null)
                {
                    throw new MissingReferenceException("There is no sign called " + name + ".");
                }

                Loaded[name] = sign;
            }

            return sign;
        }

        /// <summary>Lays a sign into the front layer of a volume, one voxel for each dot.</summary>
        public static void Paint(VoxelVolume volume, Texture2D sign, int atX, int atY, byte material)
        {
            Color32[] pixels = sign.GetPixels32();
            for (int y = 0; y < sign.height / PixelsPerDot; y++)
            {
                for (int x = 0; x < sign.width / PixelsPerDot; x++)
                {
                    if (pixels[(x * PixelsPerDot) + (y * PixelsPerDot * sign.width)].a > 127)
                    {
                        volume[atX + x, atY + y, 0] = material;
                    }
                }
            }
        }
    }
}
