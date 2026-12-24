#nullable enable
namespace Halt.Core.Voxels
{
    /// <summary>Weighs voxels. The scale at the desk shows this and nothing else.</summary>
    public static class Scale
    {
        /// <summary>
        /// One unit of density is 0.04 mg per cubic millimetre, so steel at 200 comes out near its
        /// real 8 grams per cubic centimetre.
        /// </summary>
        private const long CubicMillimetresPerMilligram = 25;

        private const long MilligramsPerGram = 1000;

        /// <summary>Rounded down to whole grams.</summary>
        public static long Grams(VoxelVolume volume, int voxelMillimetres, MaterialTable materials)
        {
            long density = 0;
            for (int z = 0; z < volume.SizeZ; z++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    for (int x = 0; x < volume.SizeX; x++)
                    {
                        byte voxel = volume[x, y, z];
                        density += voxel == VoxelVolume.Air ? 0 : materials[voxel].Density;
                    }
                }
            }

            long voxelSize = (long)voxelMillimetres * voxelMillimetres * voxelMillimetres;
            return checked(density * voxelSize) / (CubicMillimetresPerMilligram * MilligramsPerGram);
        }
    }
}
