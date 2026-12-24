#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaltNine.Voxel
{
    /// <summary>
    /// The mesh of one volume, kept up to date while the volume is cut. All chunks share one mesh,
    /// so a bag is a single draw call, and a cut meshes only the chunks it touches again.
    /// </summary>
    public sealed class VoxelSurface : IDisposable
    {
        private const MeshUpdateFlags Quietly = MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        private VoxelVolume _volume;
        private readonly VoxelPalette _palette;
        private readonly float _voxelMetres;
        private readonly Vector3 _pivot;
        private readonly ChunkGrid _chunks;
        private readonly NativeList<VoxelVertex>[] _vertices;
        private Mesh? _mesh;
        private int _room;

        /// <param name="pivot">The point of the volume, in voxels, that becomes the mesh origin.</param>
        public VoxelSurface(VoxelVolume volume, VoxelPalette palette, float voxelMetres, Vector3 pivot)
        {
            _volume = volume;
            _palette = palette;
            _voxelMetres = voxelMetres;
            _pivot = pivot;
            _chunks = new ChunkGrid(volume);
            _vertices = new NativeList<VoxelVertex>[_chunks.Count];
            var all = new List<int>(_chunks.Count);
            for (int chunk = 0; chunk < _vertices.Length; chunk++)
            {
                _vertices[chunk] = new NativeList<VoxelVertex>(256, Allocator.Persistent);
                all.Add(chunk);
            }

            var size = new Vector3(volume.SizeX, volume.SizeY, volume.SizeZ);
            _mesh = new Mesh { bounds = new Bounds(((size / 2f) - pivot) * voxelMetres, size * voxelMetres) };
            MeshChunks(all);
            Upload(_mesh);
        }

        public Mesh Mesh => _mesh != null ? _mesh : throw new ObjectDisposedException(nameof(VoxelSurface));

        /// <summary>Call this after voxels in the box changed. The mesh is right when it returns.</summary>
        public void Rebuild(VoxelBox changed) => Rebuild(_volume, changed);

        /// <summary>Goes on with another volume of the same size that differs from the last one only inside the box.</summary>
        public void Rebuild(VoxelVolume volume, VoxelBox changed)
        {
            if (!volume.Bounds.Equals(_volume.Bounds))
            {
                throw new ArgumentException("The other volume has another size.", nameof(volume));
            }

            _volume = volume;
            List<int> touched = _chunks.Touching(changed);
            if (touched.Count > 0)
            {
                MeshChunks(touched);
                Upload(Mesh);
            }
        }

        public void Dispose()
        {
            foreach (NativeList<VoxelVertex> vertices in _vertices)
            {
                if (vertices.IsCreated)
                {
                    vertices.Dispose();
                }
            }

            if (_mesh != null)
            {
                Remove(_mesh);
                _mesh = null;
            }
        }

        /// <summary>Hands the mesh over to the caller. Disposing this then leaves it alone.</summary>
        internal Mesh TakeMesh()
        {
            Mesh mesh = Mesh;
            _mesh = null;
            return mesh;
        }

        private static void Remove(Mesh mesh)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(mesh);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        private void MeshChunks(List<int> chunks)
        {
            var voxels = new NativeArray<byte>[chunks.Count];
            JobHandle all = default;
            for (int i = 0; i < chunks.Count; i++)
            {
                VoxelBox box = _chunks.BoxOf(chunks[i]);
                voxels[i] = CopyWithMargin(box);
                JobHandle one = new MeshChunkJob
                {
                    Voxels = voxels[i],
                    Looks = _palette.Looks,
                    Low = new Vector3Int(box.LowX, box.LowY, box.LowZ),
                    Size = new Vector3Int(box.HighX - box.LowX, box.HighY - box.LowY, box.HighZ - box.LowZ),
                    VoxelMetres = _voxelMetres,
                    Pivot = _pivot,
                    Vertices = _vertices[chunks[i]],
                }.Schedule();
                all = JobHandle.CombineDependencies(all, one);
            }

            all.Complete();
            foreach (NativeArray<byte> copy in voxels)
            {
                copy.Dispose();
            }
        }

        /// <summary>The voxels of a box and one more on every side, where outside the volume is air.</summary>
        private NativeArray<byte> CopyWithMargin(VoxelBox box)
        {
            int strideY = box.HighX - box.LowX + 2;
            int strideZ = strideY * (box.HighY - box.LowY + 2);
            var copy = new NativeArray<byte>(strideZ * (box.HighZ - box.LowZ + 2), Allocator.TempJob);
            VoxelBox around = new VoxelBox(box.LowX - 1, box.LowY - 1, box.LowZ - 1, box.HighX + 1, box.HighY + 1, box.HighZ + 1)
                .ClippedTo(_volume.Bounds);
            Span<byte> target = copy.AsSpan();
            for (int z = around.LowZ; z < around.HighZ; z++)
            {
                for (int y = around.LowY; y < around.HighY; y++)
                {
                    int at = around.LowX - box.LowX + 1 + ((y - box.LowY + 1) * strideY) + ((z - box.LowZ + 1) * strideZ);
                    _volume.Row(y, z).Slice(around.LowX, around.HighX - around.LowX).CopyTo(target.Slice(at));
                }
            }

            return copy;
        }

        private void Upload(Mesh mesh)
        {
            int count = 0;
            foreach (NativeList<VoxelVertex> vertices in _vertices)
            {
                count += vertices.Length;
            }

            if (count > _room || _room == 0)
            {
                MakeRoom(mesh, count);
            }

            int start = 0;
            foreach (NativeList<VoxelVertex> vertices in _vertices)
            {
                mesh.SetVertexBufferData(vertices.AsArray(), 0, start, vertices.Length, 0, Quietly);
                start += vertices.Length;
            }

            mesh.SetSubMesh(0, new SubMeshDescriptor(0, count / 4 * 6) { bounds = mesh.bounds, vertexCount = count }, Quietly);
        }

        /// <summary>
        /// Every four vertices are one rectangle, so the indices never change and are written only
        /// when the mesh outgrows its buffers. Cuts add faces, which is why there is some to spare.
        /// </summary>
        private void MakeRoom(Mesh mesh, int vertices)
        {
            _room = Mathf.Max(64, (vertices + (_room > 0 ? vertices / 2 : 0) + 3) / 4 * 4);
            mesh.SetVertexBufferParams(_room, VoxelVertex.Layout);
            mesh.SetIndexBufferParams(_room / 4 * 6, IndexFormat.UInt32);
            var indices = new NativeArray<uint>(_room / 4 * 6, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int quad = 0; quad < _room / 4; quad++)
            {
                uint first = (uint)quad * 4;
                int at = quad * 6;
                indices[at] = first;
                indices[at + 1] = first + 1;
                indices[at + 2] = first + 2;
                indices[at + 3] = first;
                indices[at + 4] = first + 2;
                indices[at + 5] = first + 3;
            }

            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Quietly);
            mesh.subMeshCount = 1;
            indices.Dispose();
        }
    }
}
