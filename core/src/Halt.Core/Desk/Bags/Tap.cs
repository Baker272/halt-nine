#nullable enable
using System;
using Halt.Core.Commands;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// Turns a tap on the bag into the cut it means. Cuts always go into the closed bag from outside,
    /// so a tap on something further in means the outer wall behind it.
    /// </summary>
    internal static class Tap
    {
        /// <param name="closed">The closed bag as it looks from outside.</param>
        /// <param name="side">Which side of the voxel was tapped.</param>
        public static Cut ToCut(VoxelVolume closed, int x, int y, int z, FaceDirection side)
        {
            if (side > FaceDirection.Toward)
            {
                throw new ArgumentOutOfRangeException(nameof(side));
            }

            if (!closed.Contains(x, y, z))
            {
                throw new ArgumentException("The tap is beside the bag.");
            }

            // The two sides of an axis have numbers that differ only in the last bit.
            FaceDirection face = IsOpenToward(side) ? side : (FaceDirection)((int)side ^ 1);
            return face switch
            {
                FaceDirection.Right or FaceDirection.Left => new Cut(face, z, y),
                FaceDirection.Up or FaceDirection.Down => new Cut(face, x, z),
                _ => new Cut(face, x, y),
            };

            bool IsOpenToward(FaceDirection way)
            {
                int step = (int)way % 2 == 0 ? 1 : -1;
                int stepX = way <= FaceDirection.Left ? step : 0;
                int stepY = way == FaceDirection.Up || way == FaceDirection.Down ? step : 0;
                int stepZ = way >= FaceDirection.Away ? step : 0;
                int atX = x + stepX;
                int atY = y + stepY;
                int atZ = z + stepZ;
                while (closed.Contains(atX, atY, atZ))
                {
                    if (closed[atX, atY, atZ] != VoxelVolume.Air)
                    {
                        return false;
                    }

                    atX += stepX;
                    atY += stepY;
                    atZ += stepZ;
                }

                return true;
            }
        }
    }
}
