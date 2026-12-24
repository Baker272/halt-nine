#nullable enable
using Halt.Core.Voxels;

namespace Halt.Core.World
{
    /// <summary>Something that can lie in a bag.</summary>
    public sealed class GoodsDefinition
    {
        /// <summary>A thing in a bag counts as found once this many of its voxels lie open, so nothing may be smaller.</summary>
        public const int VoxelsToRecognise = 8;

        public GoodsDefinition(Term term, ModelDefinition model, ContrabandClass contraband)
        {
            Term = term;
            Model = model;
            Contraband = contraband;
        }

        public Term Term { get; }

        public ModelDefinition Model { get; }

        /// <summary>The strictest class among its materials. Never written down anywhere else.</summary>
        public ContrabandClass Contraband { get; }

        /// <summary>Reads the class from the model's own voxels.</summary>
        public static GoodsDefinition Of(Term term, ModelDefinition model, MaterialTable materials)
        {
            var strictest = ContrabandClass.None;
            VoxelVolume volume = model.Volume;
            for (int z = 0; z < volume.SizeZ; z++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    for (int x = 0; x < volume.SizeX; x++)
                    {
                        byte voxel = volume[x, y, z];
                        ContrabandClass found = voxel == VoxelVolume.Air ? ContrabandClass.None : materials[voxel].Contraband;
                        if (found != ContrabandClass.None && (strictest == ContrabandClass.None || found < strictest))
                        {
                            strictest = found;
                        }
                    }
                }
            }

            return new GoodsDefinition(term, model, strictest);
        }
    }
}
