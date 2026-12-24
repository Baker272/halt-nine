#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Core.Voxels
{
    /// <summary>All voxel materials by id. The ids are stored in models and saves, so they never change.</summary>
    public sealed class MaterialTable
    {
        private readonly VoxelMaterial?[] _byId = new VoxelMaterial?[256];

        // Minus 1 for ids that no material has.
        private readonly short[] _densities = new short[256];
        private readonly Dictionary<string, VoxelMaterial> _byKey = new Dictionary<string, VoxelMaterial>();

        public MaterialTable(IEnumerable<VoxelMaterial> materials)
        {
            Array.Fill(_densities, (short)-1);
            _densities[VoxelVolume.Air] = 0;
            foreach (VoxelMaterial material in materials)
            {
                if (_byId[material.Id] != null)
                {
                    throw new ArgumentException("Two materials use id " + material.Id + ".", nameof(materials));
                }

                _byId[material.Id] = material;
                _densities[material.Id] = material.Density;
                _byKey.Add(material.Key, material);
            }
        }

        public VoxelMaterial this[byte id] =>
            _byId[id] ?? throw new KeyNotFoundException("No material has id " + id + ".");

        public VoxelMaterial ByKey(string key) =>
            _byKey.TryGetValue(key, out VoxelMaterial? material) ? material : throw new KeyNotFoundException("No material is called " + key + ".");

        /// <summary>The density of one voxel, where air has none. Quick enough to ask for every voxel of a bag.</summary>
        public int DensityOf(byte voxel)
        {
            int density = _densities[voxel];
            return density >= 0 ? density : this[voxel].Density;
        }

        public bool Has(byte id) => _byId[id] != null;
    }
}
