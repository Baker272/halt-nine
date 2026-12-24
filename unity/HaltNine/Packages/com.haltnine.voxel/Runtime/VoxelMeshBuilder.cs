#nullable enable
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>
    /// Makes the mesh of a volume that will not change. Use <see cref="VoxelSurface"/> for one that
    /// can be cut.
    /// </summary>
    public static class VoxelMeshBuilder
    {
        /// <param name="pivot">The point of the volume, in voxels, that becomes the mesh origin.</param>
        public static Mesh Build(VoxelVolume volume, VoxelPalette palette, float voxelMetres, Vector3 pivot)
        {
            using var surface = new VoxelSurface(volume, palette, voxelMetres, pivot, isCuttable: false);
            Mesh mesh = surface.TakeMesh();
            mesh.UploadMeshData(markNoLongerReadable: true);
            return mesh;
        }
    }
}
