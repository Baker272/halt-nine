#nullable enable
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>One cut piece. The pool owns it and uses it again.</summary>
    public sealed class Piece : MonoBehaviour
    {
        private MeshFilter _filter = null!;
        private BoxCollider _shape = null!;

        public Rigidbody Body { get; private set; } = null!;

        /// <summary>Which cut it comes from and which of its pieces it is. Together they are its name in a saved desk.</summary>
        public int Cut { get; private set; }

        public int Number { get; private set; }

        internal float SecondsAwake { get; set; }

        internal static Piece Create(Transform parent, Material material)
        {
            var holder = new GameObject("Piece") { layer = StageLayers.Offcut };
            holder.SetActive(false);
            holder.transform.SetParent(parent, false);
            var piece = holder.AddComponent<Piece>();
            piece._filter = holder.AddComponent<MeshFilter>();
            holder.AddComponent<MeshRenderer>().sharedMaterial = material;
            piece._shape = holder.AddComponent<BoxCollider>();
            piece.Body = holder.AddComponent<Rigidbody>();
            piece.Body.angularDamping = 0.4f;
            piece.Body.maxDepenetrationVelocity = 0.6f;
            return piece;
        }

        internal void Become(VoxelProp prop, VoxelBox box, VoxelPalette palette, int cut, int number)
        {
            FreeMesh();
            Cut = cut;
            Number = number;
            SecondsAwake = 0f;
            VoxelVolume volume = prop.Volume.CopyOf(box);
            var size = new Vector3(volume.SizeX, volume.SizeY, volume.SizeZ);
            float metres = prop.VoxelMillimetres / 1000f;
            _filter.sharedMesh = VoxelMeshBuilder.Build(volume, palette, metres, size / 2f);
            VoxelBody.SetBox(_shape, volume.Bounds, size / 2f, metres, SurfaceFeel.Of(MostlyMadeOf(volume, palette.Materials).SoundSet));
            VoxelBody.SetWeight(Body, Balance.Of(volume, palette.Materials), size, prop.VoxelMillimetres, size / 2f);
            gameObject.SetActive(true);
        }

        private static VoxelMaterial MostlyMadeOf(VoxelVolume volume, MaterialTable materials)
        {
            var counts = new int[256];
            int most = 0;
            for (int z = 0; z < volume.SizeZ; z++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    foreach (byte voxel in volume.Row(y, z))
                    {
                        if (voxel != VoxelVolume.Air && ++counts[voxel] > counts[most])
                        {
                            most = voxel;
                        }
                    }
                }
            }

            return materials[(byte)most];
        }

        private void FreeMesh()
        {
            if (_filter.sharedMesh != null)
            {
                Destroy(_filter.sharedMesh);
            }
        }

        private void OnDestroy() => FreeMesh();
    }
}
