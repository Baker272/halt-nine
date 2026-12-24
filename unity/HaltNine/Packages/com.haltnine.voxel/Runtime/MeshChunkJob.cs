#nullable enable
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>
    /// Meshes one chunk on a worker thread. It gives the same faces in the same order as
    /// GreedyMesher, which is the plain version that is easier to read. A test compares the two.
    /// </summary>
    [BurstCompile]
    internal struct MeshChunkJob : IJob
    {
        /// <summary>
        /// Every face reaches this many voxels past its edge. Large faces next to small ones share
        /// edges but not corners, and without the overlap light shines through the seams.
        /// </summary>
        internal const float Overlap = 0.01f;

        /// <summary>The chunk with one more voxel on every side.</summary>
        [ReadOnly]
        public NativeArray<byte> Voxels;

        [ReadOnly]
        public NativeArray<VoxelLook> Looks;

        /// <summary>The low corner of the chunk in the volume, and its size without the extra voxels.</summary>
        public Vector3Int Low;
        public Vector3Int Size;

        public float VoxelMetres;
        public Vector3 Pivot;

        public NativeList<VoxelVertex> Vertices;

        public void Execute()
        {
            Vertices.Clear();
            var stride = new Vector3Int(1, Size.x + 2, (Size.x + 2) * (Size.y + 2));
            int longest = Mathf.Max(Size.x, Mathf.Max(Size.y, Size.z));
            var faces = new NativeArray<int>(longest * longest, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int direction = 0; direction < 6; direction++)
            {
                int axis = direction / 2;
                int step = direction % 2 == 0 ? 1 : -1;
                for (int depth = 0; depth < Size[axis]; depth++)
                {
                    if (FindFaces(faces, stride, axis, step, depth))
                    {
                        MergeFaces(faces, axis, step, depth);
                    }
                }
            }

            faces.Dispose();
        }

        private bool FindFaces(NativeArray<int> faces, Vector3Int stride, int axis, int step, int depth)
        {
            int axisU = (axis + 1) % 3;
            int axisV = (axis + 2) % 3;
            int sizeU = Size[axisU];
            int sizeV = Size[axisV];
            int alongU = stride[axisU];
            int alongV = stride[axisV];
            int toFront = stride[axis] * step;
            int layer = stride.x + stride.y + stride.z + (depth * stride[axis]);
            bool any = false;
            for (int v = 0; v < sizeV; v++)
            {
                int at = layer + (v * alongV);
                for (int u = 0; u < sizeU; u++, at += alongU)
                {
                    int material = Voxels[at];
                    int front = at + toFront;
                    if (material == 0 || Voxels[front] != 0)
                    {
                        faces[u + (v * sizeU)] = 0;
                        continue;
                    }

                    any = true;
                    faces[u + (v * sizeU)] = material
                        | (Openness(front, -alongU, -alongV) << 8)
                        | (Openness(front, alongU, -alongV) << 10)
                        | (Openness(front, alongU, alongV) << 12)
                        | (Openness(front, -alongU, alongV) << 14);
                }
            }

            return any;
        }

        private int Openness(int front, int stepU, int stepV)
        {
            int sideU = Voxels[front + stepU] != 0 ? 1 : 0;
            int sideV = Voxels[front + stepV] != 0 ? 1 : 0;
            if (sideU + sideV == 2)
            {
                return 0;
            }

            return 3 - sideU - sideV - (Voxels[front + stepU + stepV] != 0 ? 1 : 0);
        }

        private void MergeFaces(NativeArray<int> faces, int axis, int step, int depth)
        {
            int sizeU = Size[(axis + 1) % 3];
            int sizeV = Size[(axis + 2) % 3];
            for (int v = 0; v < sizeV; v++)
            {
                int u = 0;
                while (u < sizeU)
                {
                    int face = faces[u + (v * sizeU)];
                    if (face == 0)
                    {
                        u++;
                        continue;
                    }

                    // Stretching a face along an axis is only right when the shading does not change along it.
                    bool evenAlongU = Corner(face, 0) == Corner(face, 1) && Corner(face, 3) == Corner(face, 2);
                    bool evenAlongV = Corner(face, 0) == Corner(face, 3) && Corner(face, 1) == Corner(face, 2);

                    int width = 1;
                    while (evenAlongU && u + width < sizeU && faces[u + width + (v * sizeU)] == face)
                    {
                        width++;
                    }

                    int height = 1;
                    while (evenAlongV && v + height < sizeV && RowMatches(faces, face, u + ((v + height) * sizeU), width))
                    {
                        height++;
                    }

                    for (int row = 0; row < height; row++)
                    {
                        for (int i = 0; i < width; i++)
                        {
                            faces[u + i + ((v + row) * sizeU)] = 0;
                        }
                    }

                    AddQuad(face, axis, step, u, v, width, height, depth);
                    u += width;
                }
            }
        }

        private static bool RowMatches(NativeArray<int> faces, int face, int start, int width)
        {
            for (int i = 0; i < width; i++)
            {
                if (faces[start + i] != face)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The openness of a corner: 0 is low U low V, 1 high low, 2 high high, 3 low high.</summary>
        private static int Corner(int face, int corner) => (face >> (8 + (corner * 2))) & 3;

        private void AddQuad(int face, int axis, int step, int u, int v, int width, int height, int depth)
        {
            int surface = step > 0 ? depth + 1 : depth;
            VoxelVertex lowLow = MakeVertex(face, 0, axis, step, u - Overlap, v - Overlap, surface);
            VoxelVertex highLow = MakeVertex(face, 1, axis, step, u + width + Overlap, v - Overlap, surface);
            VoxelVertex highHigh = MakeVertex(face, 2, axis, step, u + width + Overlap, v + height + Overlap, surface);
            VoxelVertex lowHigh = MakeVertex(face, 3, axis, step, u - Overlap, v + height + Overlap, surface);

            // Split along the brighter diagonal, or shading shows a crease on one side only.
            bool splitLowToHigh = Corner(face, 0) + Corner(face, 2) >= Corner(face, 1) + Corner(face, 3);
            if (step > 0)
            {
                if (splitLowToHigh)
                {
                    Add(lowLow, highLow, highHigh, lowHigh);
                }
                else
                {
                    Add(highLow, highHigh, lowHigh, lowLow);
                }
            }
            else if (splitLowToHigh)
            {
                Add(lowLow, lowHigh, highHigh, highLow);
            }
            else
            {
                Add(highLow, lowLow, lowHigh, highHigh);
            }
        }

        private void Add(VoxelVertex a, VoxelVertex b, VoxelVertex c, VoxelVertex d)
        {
            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
            Vertices.Add(d);
        }

        private VoxelVertex MakeVertex(int face, int corner, int axis, int step, float u, float v, float depth)
        {
            Vector3 place = Vector3.zero;
            place[axis] = depth + Low[axis];
            place[(axis + 1) % 3] = u + Low[(axis + 1) % 3];
            place[(axis + 2) % 3] = v + Low[(axis + 2) % 3];
            VoxelLook look = Looks[((face & 0xFF) * VoxelPalette.OpennessSteps) + Corner(face, corner)];
            return new VoxelVertex
            {
                Position = (place - Pivot) * VoxelMetres,
                Normal = (step > 0 ? 127u : 129u) << (axis * 8),
                Colour = look.Colour,
                Surface = look.Surface,
            };
        }
    }
}
