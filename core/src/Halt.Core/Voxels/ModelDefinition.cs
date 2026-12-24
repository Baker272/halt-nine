#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Voxels
{
    /// <summary>A voxel model and the facts that go with it. The volume is frozen, so clone it to change it.</summary>
    public sealed class ModelDefinition
    {
        public ModelDefinition(string id, int voxelMillimetres, VoxelVolume volume, IReadOnlyList<ModelSpace> spaces)
        {
            Id = id;
            VoxelMillimetres = voxelMillimetres;
            volume.Freeze();
            Volume = volume;
            Spaces = spaces;
        }

        public string Id { get; }

        public int VoxelMillimetres { get; }

        public VoxelVolume Volume { get; }

        /// <summary>Room for belongings and places where a secret compartment fits.</summary>
        public IReadOnlyList<ModelSpace> Spaces { get; }
    }

    public sealed class ModelSpace
    {
        public ModelSpace(string name, bool isHiding, VoxelBox box)
        {
            Name = name;
            IsHiding = isHiding;
            Box = box;
        }

        public string Name { get; }

        /// <summary>True for a place where a secret compartment may be built, false for open room.</summary>
        public bool IsHiding { get; }

        public VoxelBox Box { get; }
    }
}
