#nullable enable
using Halt.Core.Desk;
using Halt.Core.Voxels;

namespace Halt.Bots.Solver
{
    /// <summary>Picks the place to cut into the bag so that a hiding place on the plate comes open.</summary>
    internal static class PryBar
    {
        /// <summary>The middle of the hiding place, from the side of the bag that is nearest to it.</summary>
        public static Cut AimAt(VoxelBox place, VoxelVolume bag)
        {
            Cut? best = null;
            int shortest = int.MaxValue;
            for (var face = FaceDirection.Right; face <= FaceDirection.Toward; face++)
            {
                (int distance, int u, int v) = LookFrom(face, place, bag);
                if (distance < shortest)
                {
                    shortest = distance;
                    best = new Cut(face, u, v);
                }
            }

            return best!;
        }

        /// <summary>How deep the place lies under that side, and where its middle is in the flat coordinates of <see cref="FaceFrame"/>.</summary>
        private static (int Distance, int U, int V) LookFrom(FaceDirection face, VoxelBox place, VoxelVolume bag)
        {
            int x = (place.LowX + place.HighX) / 2;
            int y = (place.LowY + place.HighY) / 2;
            int z = (place.LowZ + place.HighZ) / 2;
            return face switch
            {
                FaceDirection.Right => (bag.SizeX - place.HighX, z, y),
                FaceDirection.Left => (place.LowX, z, y),
                FaceDirection.Up => (bag.SizeY - place.HighY, x, z),
                FaceDirection.Down => (place.LowY, x, z),
                FaceDirection.Away => (bag.SizeZ - place.HighZ, x, y),
                _ => (place.LowZ, x, y),
            };
        }
    }
}
