#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace Halt.Content
{
    /// <summary>A voxel model and the facts that go with it. Clone the volume before changing it.</summary>
    public sealed class ModelDefinition
    {
        internal ModelDefinition(string id, int voxelMillimetres, VoxelVolume volume, IReadOnlyList<ModelSpace> spaces)
        {
            Id = id;
            VoxelMillimetres = voxelMillimetres;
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
        internal ModelSpace(string name, bool isHiding, VoxelBox box)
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
