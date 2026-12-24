#nullable enable
namespace Halt.Core.Voxels
{
    /// <summary>
    /// How heavy some voxels are and where that weight sits, as exact sums. Parts can be measured
    /// one by one, moved and added up, and the result is the same as measuring them together.
    /// </summary>
    public readonly struct MassMoment
    {
        /// <summary>
        /// One unit of density is 0.04 mg per cubic millimetre, so steel at 200 comes out near its
        /// real 8 grams per cubic centimetre. That makes 25,000 units to the gram.
        /// </summary>
        public const long DensityPerGram = 25_000;

        public MassMoment(long mass, long momentX, long momentY, long momentZ)
        {
            Mass = mass;
            MomentX = momentX;
            MomentY = momentY;
            MomentZ = momentZ;
        }

        /// <summary>All of a weight in the middle of a box. That is how anyone would guess it without looking inside.</summary>
        public static MassMoment InTheMiddleOf(VoxelBox box, long mass) => checked(new MassMoment(
            mass, mass * (box.LowX + box.HighX), mass * (box.LowY + box.HighY), mass * (box.LowZ + box.HighZ)));

        /// <summary>The density of all voxels added up.</summary>
        public long Mass { get; }

        /// <summary>
        /// Density times the place of the middle of the voxel, added up. Places are in half voxels, so
        /// that middles are whole numbers: the voxel at X = 3 has its middle at 7.
        /// </summary>
        public long MomentX { get; }

        public long MomentY { get; }

        public long MomentZ { get; }

        public MassMoment Plus(MassMoment other) => checked(new MassMoment(
            Mass + other.Mass, MomentX + other.MomentX, MomentY + other.MomentY, MomentZ + other.MomentZ));

        /// <summary>The same voxels, moved by whole voxels.</summary>
        public MassMoment Moved(int byX, int byY, int byZ) => checked(new MassMoment(
            Mass, MomentX + (2L * byX * Mass), MomentY + (2L * byY * Mass), MomentZ + (2L * byZ * Mass)));

        /// <summary>Rounded down to whole grams.</summary>
        public long Grams(int voxelMillimetres) => checked(Mass * CubicMillimetres(voxelMillimetres)) / DensityPerGram;

        internal static long CubicMillimetres(int voxelMillimetres) =>
            checked((long)voxelMillimetres * voxelMillimetres * voxelMillimetres);
    }
}
