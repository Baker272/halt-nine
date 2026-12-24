#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>
    /// Cuts a square hole straight into one side of a volume. The hole goes through whatever is in
    /// the way first and stops as soon as any part of it breaks into open space, so that a cut
    /// opens a wall and leaves what is behind it whole.
    /// </summary>
    public static class Cutter
    {
        /// <summary>The hole is this many voxels wide and high.</summary>
        public const int PatchSide = 16;

        /// <summary>
        /// The hardness one cut can use up, summed over the voxels it removes. Enough for a full patch
        /// of 3 voxels of wood or 6 of leather, and always enough for one layer of anything.
        /// </summary>
        public const int Strength = 100_000;

        /// <summary>
        /// The box that a cut at this place would remove. It changes nothing. The box is empty when
        /// there is nothing solid in the way. The place is the U and V of <see cref="FaceFrame"/>. It
        /// is the middle of the hole, but near an edge the hole moves over so that it stays on the side.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The place is not on that side.</exception>
        public static VoxelBox Find(VoxelVolume volume, MaterialTable materials, FaceDirection face, int u, int v)
        {
            var frame = new FaceFrame(volume, face);
            if (!frame.Contains(u, v))
            {
                throw new ArgumentOutOfRangeException(nameof(u), "That is outside this side of the volume.");
            }

            int lowU = PatchStart(u, frame.SizeU);
            int lowV = PatchStart(v, frame.SizeV);
            int highU = Math.Min(lowU + PatchSide, frame.SizeU);
            int highV = Math.Min(lowV + PatchSide, frame.SizeV);

            Span<bool> hasHit = stackalloc bool[PatchSide * PatchSide];
            hasHit.Clear();
            int start = 0;
            int end = 0;
            int left = Strength;
            for (int depth = 0; depth < frame.Depth; depth++)
            {
                int cost = 0;
                bool isEmpty = true;
                bool isOpen = false;
                for (int atV = lowV; atV < highV; atV++)
                {
                    for (int atU = lowU; atU < highU; atU++)
                    {
                        byte voxel = frame.VoxelAt(atU, atV, depth);
                        ref bool hit = ref hasHit[atU - lowU + ((atV - lowV) * PatchSide)];
                        if (voxel == VoxelVolume.Air)
                        {
                            isOpen |= hit;
                            continue;
                        }

                        hit = true;
                        isEmpty = false;
                        cost += materials[voxel].Hardness;
                    }
                }

                if (isOpen || cost > left)
                {
                    break;
                }

                if (isEmpty)
                {
                    start = depth + 1;
                }

                end = depth + 1;
                left -= cost;
            }

            return frame.Box(lowU, lowV, start, highU, highV, end);
        }

        /// <summary>
        /// Cuts the hole and returns the box it removed. Store that box: <see cref="VoxelVolume.Fill"/>
        /// with air repeats the cut exactly, even if the rules for cutting change later.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The place is not on that side.</exception>
        public static VoxelBox Cut(VoxelVolume volume, MaterialTable materials, FaceDirection face, int u, int v)
        {
            VoxelBox removed = Find(volume, materials, face, u, v);
            volume.Fill(removed, VoxelVolume.Air);
            return removed;
        }

        private static int PatchStart(int middle, int size) =>
            Math.Max(0, Math.Min(middle - (PatchSide / 2), size - PatchSide));
    }
}
