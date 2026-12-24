#nullable enable
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>An object drawn from voxels that can change, such as a bag that is cut.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class VoxelProp : MonoBehaviour
    {
        private VoxelSurface _surface = null!;

        /// <summary>The voxels as they are drawn now.</summary>
        public VoxelVolume Volume { get; private set; } = null!;

        public int VoxelMillimetres { get; private set; }

        /// <summary>The point of the volume, in voxels, that is the object's origin.</summary>
        public Vector3 Pivot { get; private set; }

        /// <summary>The size of the volume in voxels.</summary>
        public Vector3 Size => new Vector3(Volume.SizeX, Volume.SizeY, Volume.SizeZ);

        public static VoxelProp Create(
            string objectName, VoxelVolume volume, int voxelMillimetres, Vector3 pivot, VoxelPalette palette, Material material, Transform? parent)
        {
            var holder = new GameObject(objectName);
            holder.transform.SetParent(parent, false);
            var prop = holder.AddComponent<VoxelProp>();
            prop.Volume = volume;
            prop.VoxelMillimetres = voxelMillimetres;
            prop.Pivot = pivot;
            prop._surface = new VoxelSurface(prop.Volume, palette, voxelMillimetres / 1000f, pivot);
            holder.GetComponent<MeshFilter>().sharedMesh = prop._surface.Mesh;
            holder.GetComponent<MeshRenderer>().sharedMaterial = material;
            return prop;
        }

        /// <summary>
        /// Shows another state of the same object, for example the bag after a cut. The picture is
        /// right in the same frame. Only chunks near the box are meshed again.
        /// </summary>
        /// <param name="changed">Everything outside this box has to be as before.</param>
        public void Change(VoxelVolume next, VoxelBox changed)
        {
            _surface.Rebuild(next, changed);
            Volume = next;
        }

        /// <summary>From a place in voxels to a place in the scene.</summary>
        public Vector3 ToScene(Vector3 voxels) => transform.TransformPoint((voxels - Pivot) * (VoxelMillimetres / 1000f));

        /// <summary>From a place in the scene to a place in voxels.</summary>
        public Vector3 ToVoxels(Vector3 scene) => (transform.InverseTransformPoint(scene) * (1000f / VoxelMillimetres)) + Pivot;

        private void OnDestroy() => _surface?.Dispose();
    }
}
