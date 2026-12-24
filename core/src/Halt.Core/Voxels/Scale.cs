#nullable enable
namespace Halt.Core.Voxels
{
    /// <summary>Weighs voxels. The scale at the desk shows this and nothing else.</summary>
    public static class Scale
    {
        /// <summary>Rounded down to whole grams.</summary>
        public static long Grams(VoxelVolume volume, int voxelMillimetres, MaterialTable materials) =>
            Balance.Of(volume, materials).Grams(voxelMillimetres);
    }
}
