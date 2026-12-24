#nullable enable
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>An object drawn from voxels that can be cut. It works on its own copy of the voxels.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class VoxelProp : MonoBehaviour
    {
        private VoxelSurface _surface = null!;

        /// <summary>The voxels as they are drawn now. Change them only with <see cref="Remove"/>.</summary>
        public VoxelVolume Volume { get; private set; } = null!;

        public int VoxelMillimetres { get; private set; }

        /// <summary>The point of the volume, in voxels, that is the object's origin.</summary>
        public Vector3 Pivot { get; private set; }

        /// <summary>The same three words of size the volume has, as a vector.</summary>
        public Vector3 Size => new Vector3(Volume.SizeX, Volume.SizeY, Volume.SizeZ);

        public static VoxelProp Create(
            string objectName, VoxelVolume volume, int voxelMillimetres, Vector3 pivot, VoxelPalette palette, Material material, Transform? parent)
        {
            var holder = new GameObject(objectName);
            holder.transform.SetParent(parent, false);
            var prop = holder.AddComponent<VoxelProp>();
            prop.Volume = volume.Clone();
            prop.VoxelMillimetres = voxelMillimetres;
            prop.Pivot = pivot;
            prop._surface = new VoxelSurface(prop.Volume, palette, voxelMillimetres / 1000f, pivot);
            holder.GetComponent<MeshFilter>().sharedMesh = prop._surface.Mesh;
            holder.GetComponent<MeshRenderer>().sharedMaterial = material;
            return prop;
        }

        /// <summary>Takes the box out. The hole is there in the same frame.</summary>
        public void Remove(VoxelBox box)
        {
            Volume.Fill(box, VoxelVolume.Air);
            _surface.Rebuild(box);
        }

        /// <summary>From a place in voxels to a place in the scene.</summary>
        public Vector3 ToScene(Vector3 voxels) => transform.TransformPoint((voxels - Pivot) * (VoxelMillimetres / 1000f));

        /// <summary>From a place in the scene to a place in voxels.</summary>
        public Vector3 ToVoxels(Vector3 scene) => (transform.InverseTransformPoint(scene) * (1000f / VoxelMillimetres)) + Pivot;

        private void OnDestroy() => _surface?.Dispose();
    }
}
