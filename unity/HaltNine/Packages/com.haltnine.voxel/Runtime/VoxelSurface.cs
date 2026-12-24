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
        // Enough for the walls of a new hole.
        private const int SpareVertices = 256;

        private readonly VoxelPalette _palette;
        private readonly float _voxelMetres;
        private readonly Vector3 _pivot;
        private readonly int _grainAxis;
        private readonly ChunkGrid _chunks;
        private readonly NativeList<VoxelVertex>[] _vertices;
        private Mesh? _mesh;

        // Where each chunk starts in the buffers, with the end of the last one behind it.
        private readonly int[] _places;

        // How many vertices of a chunk's place hold something, or may hold rubbish.
        private readonly int[] _filled;
        private readonly List<int> _allChunks;
        private readonly bool _isCuttable;

        /// <param name="pivot">The point of the volume, in voxels, that becomes the mesh origin.</param>
        /// <param name="isCuttable">False packs the mesh as tightly as it goes, for things that never change.</param>
        public VoxelSurface(VoxelVolume volume, VoxelPalette palette, float voxelMetres, Vector3 pivot, bool isCuttable = true)
        {
            _isCuttable = isCuttable;
            _volume = volume;
            _palette = palette;
            _voxelMetres = voxelMetres;
            _pivot = pivot;

            // Boards and posts are cut along the grain, so it runs the long way.
            _grainAxis = volume.SizeX >= volume.SizeY && volume.SizeX >= volume.SizeZ ? 0 : volume.SizeY >= volume.SizeZ ? 1 : 2;
            _chunks = new ChunkGrid(volume);
            _vertices = new NativeList<VoxelVertex>[_chunks.Count];
            _places = new int[_chunks.Count + 1];
            _filled = new int[_chunks.Count];
            _allChunks = new List<int>(_chunks.Count);
            for (int chunk = 0; chunk < _vertices.Length; chunk++)
            {
                _vertices[chunk] = new NativeList<VoxelVertex>(256, Allocator.Persistent);
                _allChunks.Add(chunk);
            }

            var size = new Vector3(volume.SizeX, volume.SizeY, volume.SizeZ);
            _mesh = new Mesh { bounds = new Bounds(((size / 2f) - pivot) * voxelMetres, size * voxelMetres) };
            MeshChunks(_allChunks);
            GivePlaces(_mesh);
            Upload(_mesh, _allChunks);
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
                Upload(Mesh, touched);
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
                    GrainAxis = _grainAxis,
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

        /// <summary>
        /// Writes only the chunks that were meshed again. Every chunk has its own place in the buffers
        /// with some room to spare, because cuts add faces. When one outgrows its place, all of them
        /// get new ones.
        /// </summary>
        private void Upload(Mesh mesh, List<int> chunks)
        {
            foreach (int chunk in chunks)
            {
                if (_vertices[chunk].Length > _places[chunk + 1] - _places[chunk])
                {
                    GivePlaces(mesh);
                    chunks = _allChunks;
                    break;
                }
            }

            foreach (int chunk in chunks)
            {
                NativeList<VoxelVertex> vertices = _vertices[chunk];
                int used = vertices.Length;
                int filled = _filled[chunk];
                if (filled > used)
                {
                    // What is left of the old faces shrinks to nothing, so that it draws no pixel.
                    vertices.Resize(filled, NativeArrayOptions.ClearMemory);
                    for (int i = used; i < filled; i++)
                    {
                        vertices[i] = default;
                    }
                }

                mesh.SetVertexBufferData(vertices.AsArray(), 0, _places[chunk], vertices.Length, 0, Quietly);
                vertices.ResizeUninitialized(used);
                _filled[chunk] = used;
            }

            int end = 0;
            for (int chunk = 0; chunk < _filled.Length; chunk++)
            {
                if (_filled[chunk] > 0)
                {
                    end = _places[chunk] + _filled[chunk];
                }
            }

            mesh.SetSubMesh(0, new SubMeshDescriptor(0, end / 4 * 6) { bounds = mesh.bounds, vertexCount = end }, Quietly);
        }

        /// <summary>
        /// Every four vertices are one rectangle, so the indices never change and are written only here,
        /// when the mesh gets larger buffers.
        /// </summary>
        private void GivePlaces(Mesh mesh)
        {
            for (int chunk = 0; chunk < _vertices.Length; chunk++)
            {
                int length = _vertices[chunk].Length;
                int room = _isCuttable ? (length + (length / 2) + SpareVertices + 3) / 4 * 4 : length;
                _places[chunk + 1] = _places[chunk] + room;
                _filled[chunk] = room;
            }

            int all = Mathf.Max(4, _places[_vertices.Length]);
            mesh.SetVertexBufferParams(all, VoxelVertex.Layout);
            mesh.SetIndexBufferParams(all / 4 * 6, IndexFormat.UInt32);
            var indices = new NativeArray<uint>(all / 4 * 6, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int quad = 0; quad < all / 4; quad++)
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
