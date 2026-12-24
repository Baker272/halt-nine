#nullable enable
using HaltNine.Voxel.Meshing;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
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

        /// <summary>Which way wood grain and brush marks run: 0 is X, 1 is Y, 2 is Z.</summary>
        public int GrainAxis;

        public float VoxelMetres;
        public Vector3 Pivot;

        public NativeList<VoxelVertex> Vertices;

        public void Execute()
        {
            Vertices.Clear();
            var rows = new NativeArray<ulong>(3 * Side.RowsInLayer * Side.RowsInLayer, Allocator.Temp);
            FindSolid(rows);
            var faces = new NativeArray<int>(ChunkGrid.ChunkSide * ChunkGrid.ChunkSide, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            var open = new NativeArray<ulong>(ChunkGrid.ChunkSide, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int direction = 0; direction < 6; direction++)
            {
                Side side = MakeSide(direction / 2, direction % 2 == 0 ? 1 : -1);
                for (int depth = 0; depth < side.SizeDepth; depth++)
                {
                    if (FindFaces(rows, faces, open, side, depth))
                    {
                        MergeFaces(faces, open, side, depth);
                    }
                }
            }

            open.Dispose();
            faces.Dispose();
            rows.Dispose();
        }

        /// <summary>
        /// Notes for every voxel whether it is solid, as one bit in a row along U. There is one set of
        /// rows for each axis a face can look along. Comparing two rows then finds the faces of a whole
        /// row at once, and most of a bag is rows without any.
        /// </summary>
        private void FindSolid(NativeArray<ulong> rows)
        {
            const int Layer = Side.RowsInLayer;
            const int All = Layer * Layer;
            int at = 0;
            for (int z = 0; z < Size.z + 2; z++)
            {
                for (int y = 0; y < Size.y + 2; y++)
                {
                    ulong alongX = 0;
                    for (int x = 0; x < Size.x + 2; x++, at++)
                    {
                        if (Voxels[at] != 0)
                        {
                            alongX |= 1ul << x;
                            rows[z + (x * Layer)] |= 1ul << y;
                            rows[All + x + (y * Layer)] |= 1ul << z;
                        }
                    }

                    rows[(2 * All) + y + (z * Layer)] = alongX;
                }
            }
        }

        /// <summary>Writes the faces of one layer and a bit for each into open. False when the layer has none.</summary>
        private bool FindFaces(NativeArray<ulong> rows, NativeArray<int> faces, NativeArray<ulong> open, in Side side, int depth)
        {
            const int Layer = Side.RowsInLayer;
            int here = (side.Axis * Layer * Layer) + 1 + ((depth + 1) * Layer);
            int inFront = here + (side.Step * Layer);
            ulong inside = ((1ul << side.SizeU) - 1) << 1;
            ulong any = 0;
            for (int v = 0; v < side.SizeV; v++)
            {
                ulong row = rows[here + v];
                ulong front = rows[inFront + v];
                ulong left = row & ~front & inside;
                open[v] = left >> 1;
                any |= left;
                if (left == 0)
                {
                    continue;
                }

                ulong below = rows[here + v - 1];
                ulong above = rows[here + v + 1];
                ulong frontBelow = rows[inFront + v - 1];
                ulong frontAbove = rows[inFront + v + 1];

                // The surface bends away where nothing lies beside the voxel, nor in front of that.
                ulong bendLowU = ~((row | front) << 1);
                ulong bendHighU = ~((row | front) >> 1);
                ulong bendLowV = ~(below | frontBelow);
                ulong bendHighV = ~(above | frontAbove);
                int first = side.FirstVoxel + (v * side.StrideV) + (depth * side.StrideDepth) - side.StrideU;
                for (; left != 0; left &= left - 1)
                {
                    int bit = math.tzcnt(left);
                    int lowU = Bit(front, bit - 1);
                    int highU = Bit(front, bit + 1);
                    int lowV = Bit(frontBelow, bit);
                    int highV = Bit(frontAbove, bit);
                    int worn = Bit(bendLowU, bit)
                        | (Bit(bendHighU, bit) << 1)
                        | (Bit(bendLowV, bit) << 2)
                        | (Bit(bendHighV, bit) << 3);
                    faces[bit - 1 + (v * side.SizeU)] = Voxels[first + (bit * side.StrideU)]
                        | (Openness(lowU, lowV, Bit(frontBelow, bit - 1)) << 8)
                        | (Openness(highU, lowV, Bit(frontBelow, bit + 1)) << 10)
                        | (Openness(highU, highV, Bit(frontAbove, bit + 1)) << 12)
                        | (Openness(lowU, highV, Bit(frontAbove, bit - 1)) << 14)
                        | (worn << WornShift);
                }
            }

            return any != 0;
        }

        private static int Bit(ulong row, int bit) => (int)((row >> bit) & 1);

        private static int Openness(int sideU, int sideV, int corner) =>
            sideU + sideV == 2 ? 0 : 3 - sideU - sideV - corner;

        private void MergeFaces(NativeArray<int> faces, NativeArray<ulong> open, in Side side, int depth)
        {
            int sizeU = side.SizeU;
            for (int v = 0; v < side.SizeV; v++)
            {
                while (open[v] != 0)
                {
                    int u = math.tzcnt(open[v]);
                    int firstRow = u + (v * sizeU);
                    int face = faces[firstRow];

                    // Stretching a face along an axis is only right when the shading does not change along it.
                    bool evenAlongU = Corner(face, 0) == Corner(face, 1) && Corner(face, 3) == Corner(face, 2);
                    bool evenAlongV = Corner(face, 0) == Corner(face, 3) && Corner(face, 1) == Corner(face, 2);

                    // Neighbours in a rectangle hide the side between them. Only the outer sides have to be
                    // worn alike along their whole length.
                    int width = 1;
                    int run = evenAlongU ? math.tzcnt(~(open[v] >> u)) : 1;
                    while (width < run && Continues(faces[firstRow + width], face, AcrossU))
                    {
                        width++;
                    }

                    ulong covered = ((1ul << width) - 1) << u;
                    int height = 1;
                    while (evenAlongV && v + height < side.SizeV && (open[v + height] & covered) == covered
                        && RowContinues(faces, firstRow, firstRow + (height * sizeU), width))
                    {
                        height++;
                    }

                    int worn = ((face >> WornShift) & (int)(WornSides.LowU | WornSides.LowV))
                        | ((faces[firstRow + width - 1] >> WornShift) & (int)WornSides.HighU)
                        | ((faces[firstRow + ((height - 1) * sizeU)] >> WornShift) & (int)WornSides.HighV);
                    for (int row = 0; row < height; row++)
                    {
                        open[v + row] &= ~covered;
                    }

                    AddQuad(face, worn, side, u, v, width, height, depth);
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

        private void AddQuad(int face, int worn, in Side side, int u, int v, int width, int height, int depth)
        {
            int surface = side.Step > 0 ? depth + 1 : depth;
            VoxelVertex lowLow = MakeVertex(face, 0, side, u, v, -Overlap, -Overlap, surface);
            VoxelVertex highLow = MakeVertex(face, 1, side, u + width, v, Overlap, -Overlap, surface);
            VoxelVertex highHigh = MakeVertex(face, 2, side, u + width, v + height, Overlap, Overlap, surface);
            VoxelVertex lowHigh = MakeVertex(face, 3, side, u, v + height, -Overlap, Overlap, surface);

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
            if (side.Step > 0)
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

        private void Add(in VoxelVertex a, in VoxelVertex b, in VoxelVertex c, in VoxelVertex d)
        {
            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
            Vertices.Add(d);
        }

        private VoxelVertex MakeVertex(int face, int corner, in Side side, int u, int v, float overlapU, float overlapV, int depth)
        {
            VoxelLook look = Looks[((face & 0xFF) * VoxelPalette.OpennessSteps) + Corner(face, corner)];
            return new VoxelVertex
            {
                Position = side.Start + (side.AlongU * (u + overlapU)) + (side.AlongV * (v + overlapV)) + (side.AlongDepth * depth),
                Normal = side.Normal,
                Colour = look.Colour,
                Surface = look.Surface,
                Light = look.Light,
                U = (ushort)(side.LowU + u),
                V = (ushort)(side.LowV + v),
                Depth = (ushort)(side.LowDepth + depth),
                Pattern = (ushort)((int)look.Kind + side.Run),
            };
        }

        /// <summary>What all faces that look the same way have in common, worked out once.</summary>
        private struct Side
        {
            /// <summary>A chunk and one voxel more at both ends, which also fits into the bits of a row.</summary>
            public const int RowsInLayer = ChunkGrid.ChunkSide + 2;

            public int Axis;
            public int Step;
            public int SizeU;
            public int SizeV;
            public int SizeDepth;
            public int StrideU;
            public int StrideV;
            public int StrideDepth;
            public int FirstVoxel;
            public int LowU;
            public int LowV;
            public int LowDepth;
            public int Run;
            public uint Normal;
            public Vector3 Start;
            public Vector3 AlongU;
            public Vector3 AlongV;
            public Vector3 AlongDepth;
        }

        private Side MakeSide(int axis, int step)
        {
            int axisU = (axis + 1) % 3;
            int axisV = (axis + 2) % 3;
            var stride = new Vector3Int(1, Size.x + 2, (Size.x + 2) * (Size.y + 2));
            return new Side
            {
                Axis = axis,
                Step = step,
                SizeU = Size[axisU],
                SizeV = Size[axisV],
                SizeDepth = Size[axis],
                StrideU = stride[axisU],
                StrideV = stride[axisV],
                StrideDepth = stride[axis],
                FirstVoxel = stride.x + stride.y + stride.z,
                LowU = Low[axisU],
                LowV = Low[axisV],
                LowDepth = Low[axis],
                Run = GrainAxis == axis ? VoxelVertex.PatternAtEnd : GrainAxis == axisV ? VoxelVertex.PatternAlongV : 0,
                Normal = (step > 0 ? 127u : 129u) << (axis * 8),
                Start = (new Vector3(Low.x, Low.y, Low.z) - Pivot) * VoxelMetres,
                AlongU = Unit(axisU) * VoxelMetres,
                AlongV = Unit(axisV) * VoxelMetres,
                AlongDepth = Unit(axis) * VoxelMetres,
            };
        }

        private static Vector3 Unit(int axis) => new Vector3(axis == 0 ? 1f : 0f, axis == 1 ? 1f : 0f, axis == 2 ? 1f : 0f);
    }
}
