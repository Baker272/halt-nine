#nullable enable
using HaltNine.Voxel.Meshing;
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

        // A face is one number: the material, 2 bits for the openness of each corner, 4 for the worn sides.
        private const int LookBits = 0xFFFF;
        private const int WornShift = 16;

        // The sides that two neighbours along U, or along V, have in common.
        private const int AcrossU = (int)(WornSides.LowV | WornSides.HighV) << WornShift;
        private const int AcrossV = (int)(WornSides.LowU | WornSides.HighU) << WornShift;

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
                    int frontLowU = Solid(front - alongU);
                    int frontHighU = Solid(front + alongU);
                    int frontLowV = Solid(front - alongV);
                    int frontHighV = Solid(front + alongV);

                    // The surface bends away where nothing lies beside the voxel, nor in front of that.
                    int worn = ((frontLowU | Solid(at - alongU)) == 0 ? (int)WornSides.LowU : 0)
                        | ((frontHighU | Solid(at + alongU)) == 0 ? (int)WornSides.HighU : 0)
                        | ((frontLowV | Solid(at - alongV)) == 0 ? (int)WornSides.LowV : 0)
                        | ((frontHighV | Solid(at + alongV)) == 0 ? (int)WornSides.HighV : 0);
                    faces[u + (v * sizeU)] = material
                        | (Openness(frontLowU, frontLowV, front - alongU - alongV) << 8)
                        | (Openness(frontHighU, frontLowV, front + alongU - alongV) << 10)
                        | (Openness(frontHighU, frontHighV, front + alongU + alongV) << 12)
                        | (Openness(frontLowU, frontHighV, front - alongU + alongV) << 14)
                        | (worn << WornShift);
                }
            }

            return any;
        }

        private int Solid(int at) => Voxels[at] != 0 ? 1 : 0;

        private int Openness(int sideU, int sideV, int corner) =>
            sideU + sideV == 2 ? 0 : 3 - sideU - sideV - Solid(corner);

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

                    // Neighbours in a rectangle hide the side between them. Only the outer sides have to be
                    // worn alike along their whole length.
                    int width = 1;
                    while (evenAlongU && u + width < sizeU && Continues(faces[u + width + (v * sizeU)], face, AcrossU))
                    {
                        width++;
                    }

                    int height = 1;
                    while (evenAlongV && v + height < sizeV && RowContinues(faces, u + (v * sizeU), u + ((v + height) * sizeU), width))
                    {
                        height++;
                    }

                    int worn = ((face >> WornShift) & (int)(WornSides.LowU | WornSides.LowV))
                        | ((faces[u + width - 1 + (v * sizeU)] >> WornShift) & (int)WornSides.HighU)
                        | ((faces[u + ((v + height - 1) * sizeU)] >> WornShift) & (int)WornSides.HighV);

                    for (int row = 0; row < height; row++)
                    {
                        for (int i = 0; i < width; i++)
                        {
                            faces[u + i + ((v + row) * sizeU)] = 0;
                        }
                    }

                    AddQuad(face, worn, axis, step, u, v, width, height, depth);
                    u += width;
                }
            }
        }

        /// <summary>Looks the same, and is worn the same on the sides that the two would share.</summary>
        private static bool Continues(int face, int other, int shared) => ((face ^ other) & (LookBits | shared)) == 0;

        private static bool RowContinues(NativeArray<int> faces, int firstRow, int row, int width)
        {
            for (int i = 0; i < width; i++)
            {
                if (!Continues(faces[row + i], faces[firstRow + i], AcrossV) || !Continues(faces[row + i], faces[row], AcrossU))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The openness of a corner: 0 is low U low V, 1 high low, 2 high high, 3 low high.</summary>
        private static int Corner(int face, int corner) => (face >> (8 + (corner * 2))) & 3;

        private void AddQuad(int face, int worn, int axis, int step, int u, int v, int width, int height, int depth)
        {
            int surface = step > 0 ? depth + 1 : depth;
            VoxelVertex lowLow = MakeVertex(face, 0, axis, step, u - Overlap, v - Overlap, surface);
            VoxelVertex highLow = MakeVertex(face, 1, axis, step, u + width + Overlap, v - Overlap, surface);
            VoxelVertex highHigh = MakeVertex(face, 2, axis, step, u + width + Overlap, v + height + Overlap, surface);
            VoxelVertex lowHigh = MakeVertex(face, 3, axis, step, u - Overlap, v + height + Overlap, surface);

            // How far each corner is from the four sides. A side that is not worn counts as far away.
            int lowU = (worn & (int)WornSides.LowU) != 0 ? 0 : VoxelVertex.FarFromWear;
            int highU = (worn & (int)WornSides.HighU) != 0 ? 0 : VoxelVertex.FarFromWear;
            int lowV = (worn & (int)WornSides.LowV) != 0 ? 0 : VoxelVertex.FarFromWear;
            int highV = (worn & (int)WornSides.HighV) != 0 ? 0 : VoxelVertex.FarFromWear;
            lowLow.ToWorn = new Color32((byte)lowU, (byte)(highU + width), (byte)lowV, (byte)(highV + height));
            highLow.ToWorn = new Color32((byte)(lowU + width), (byte)highU, (byte)lowV, (byte)(highV + height));
            highHigh.ToWorn = new Color32((byte)(lowU + width), (byte)highU, (byte)(lowV + height), (byte)highV);
            lowHigh.ToWorn = new Color32((byte)lowU, (byte)(highU + width), (byte)(lowV + height), (byte)highV);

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
                Light = look.Light,
            };
        }
    }
}
