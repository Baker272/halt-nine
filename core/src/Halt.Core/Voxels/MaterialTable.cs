#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Core.Voxels
{
    /// <summary>All voxel materials by id. The ids are stored in models and saves, so they never change.</summary>
    public sealed class MaterialTable
    {
        private readonly VoxelMaterial?[] _byId = new VoxelMaterial?[256];
        private readonly Dictionary<string, VoxelMaterial> _byKey = new Dictionary<string, VoxelMaterial>();

        public MaterialTable(IEnumerable<VoxelMaterial> materials)
        {
            foreach (VoxelMaterial material in materials)
            {
                if (_byId[material.Id] != null)
                {
                    throw new ArgumentException("Two materials use id " + material.Id + ".", nameof(materials));
                }

                _byId[material.Id] = material;
                _byKey.Add(material.Key, material);
            }
        }

        public VoxelMaterial this[byte id] =>
            _byId[id] ?? throw new KeyNotFoundException("No material has id " + id + ".");

        public VoxelMaterial ByKey(string key) =>
            _byKey.TryGetValue(key, out VoxelMaterial? material) ? material : throw new KeyNotFoundException("No material is called " + key + ".");

        public bool Has(byte id) => _byId[id] != null;
    }
}
