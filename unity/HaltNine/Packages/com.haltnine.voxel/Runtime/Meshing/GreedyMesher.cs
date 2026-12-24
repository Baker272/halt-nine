#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace HaltNine.Voxel.Meshing
{
    /// <summary>
    /// Covers the visible faces of a volume with as few rectangles as it can, and stores corner
    /// shading and worn sides in them. This is the plain version that defines the right answer. A Burst version
    /// must produce the same surface.
    /// </summary>
    public static class GreedyMesher
    {
        private const int Directions = 6;

        // The sides that two neighbours along U, or along V, have in common.
        private const WornSides AcrossU = WornSides.LowV | WornSides.HighV;
        private const WornSides AcrossV = WornSides.LowU | WornSides.HighU;

        public static List<VoxelQuad> Build(VoxelVolume volume) => Build(volume, volume.Bounds);

        /// <summary>
        /// Meshes only the voxels inside the box. What lies around the box still hides faces and
        /// darkens corners, so boxes that share an edge fit together without a seam. The corners
        /// are places in the whole volume.
        /// </summary>
        public static List<VoxelQuad> Build(VoxelVolume volume, VoxelBox box)
        {
            var quads = new List<VoxelQuad>();
            VoxelBox inside = box.ClippedTo(volume.Bounds);
            if (inside.IsEmpty)
            {
                return quads;
            }

            var voxels = new PaddedVoxels(volume, inside);
            for (int direction = 0; direction < Directions; direction++)
            {
                BuildDirection(new Plane(voxels, (FaceDirection)direction), quads);
            }

            return quads;
        }

        private static void BuildDirection(Plane plane, List<VoxelQuad> quads)
        {
            var faces = new Face[plane.SizeU * plane.SizeV];
            for (int depth = 0; depth < plane.Depth; depth++)
            {
                if (plane.FindFaces(depth, faces))
                {
                    MergeFaces(plane, faces, depth, quads);
                }
            }
        }

        private static void MergeFaces(Plane plane, Face[] faces, int depth, List<VoxelQuad> quads)
        {
            for (int v = 0; v < plane.SizeV; v++)
            {
                int u = 0;
                while (u < plane.SizeU)
                {
                    Face face = faces[u + (v * plane.SizeU)];
                    if (face.IsNone)
                    {
                        u++;
                        continue;
                    }

                    // Neighbours in a rectangle hide the side between them, so that side is never worn.
                    // Only the outer sides have to be worn alike along their whole length.
                    int firstRow = v * plane.SizeU;
                    int width = 1;
                    while (face.IsEvenAlongU && u + width < plane.SizeU && faces[u + width + firstRow].Continues(face, AcrossU))
                    {
                        width++;
                    }

                    int height = 1;
                    while (face.IsEvenAlongV && v + height < plane.SizeV && RowContinues(faces, u, width, firstRow + (height * plane.SizeU), firstRow))
                    {
                        height++;
                    }

                    WornSides worn = (face.Worn & (WornSides.LowU | WornSides.LowV))
                        | (faces[u + width - 1 + firstRow].Worn & WornSides.HighU)
                        | (faces[u + firstRow + ((height - 1) * plane.SizeU)].Worn & WornSides.HighV);

                    for (int row = 0; row < height; row++)
                    {
                        Array.Clear(faces, u + ((v + row) * plane.SizeU), width);
                    }

                    quads.Add(plane.MakeQuad(face, worn, u, v, width, height, depth));
                    u += width;
                }
            }
        }

        /// <summary>
        /// Whether every face of a row goes on from the face below it in the first row, and the row is
        /// worn alike along its far side, which may become the side of the rectangle.
        /// </summary>
        private static bool RowContinues(Face[] faces, int u, int width, int row, int firstRow)
        {
            for (int i = 0; i < width; i++)
            {
                if (!faces[row + u + i].Continues(faces[firstRow + u + i], AcrossV) || !faces[row + u + i].Continues(faces[row + u], AcrossU))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// One voxel face, packed into one number: the material in the low 8 bits, then 2 bits for the
        /// openness of each corner, then 4 bits for the worn sides. 0 means no face.
        /// </summary>
        private readonly struct Face
        {
            private const int LookBits = 0xFFFF;
            private const int WornShift = 16;

            private readonly int _packed;

            public Face(byte material, int lowLow, int highLow, int highHigh, int lowHigh, WornSides worn)
            {
                _packed = material | (lowLow << 8) | (highLow << 10) | (highHigh << 12) | (lowHigh << 14) | ((int)worn << WornShift);
            }

            public bool IsNone => _packed == 0;

            public byte Material => (byte)_packed;

            public WornSides Worn => (WornSides)(_packed >> WornShift);

            public byte LowLow => (byte)((_packed >> 8) & 3);

            public byte HighLow => (byte)((_packed >> 10) & 3);

            public byte HighHigh => (byte)((_packed >> 12) & 3);

            public byte LowHigh => (byte)((_packed >> 14) & 3);

            // Stretching a face along an axis is only right when the shading does not change along it.
            public bool IsEvenAlongU => LowLow == HighLow && LowHigh == HighHigh;

            public bool IsEvenAlongV => LowLow == LowHigh && HighLow == HighHigh;

            /// <summary>Looks the same, and is worn the same on the sides that the two would share.</summary>
            public bool Continues(Face other, WornSides shared) =>
                ((_packed ^ other._packed) & (LookBits | ((int)shared << WornShift))) == 0;
        }

        /// <summary>
        /// A copy of the box with one more voxel on every side. Looking at a neighbour is then one
        /// step in an array, with no question whether it is still inside the volume.
        /// </summary>
        private sealed class PaddedVoxels
        {
            public readonly VoxelBox Box;
            public readonly byte[] Voxels;
            private readonly int _strideY;
            private readonly int _strideZ;

            public PaddedVoxels(VoxelVolume volume, VoxelBox box)
            {
                Box = box;
                _strideY = box.HighX - box.LowX + 2;
                _strideZ = _strideY * (box.HighY - box.LowY + 2);
                Voxels = new byte[_strideZ * (box.HighZ - box.LowZ + 2)];

                VoxelBox around = new VoxelBox(box.LowX - 1, box.LowY - 1, box.LowZ - 1, box.HighX + 1, box.HighY + 1, box.HighZ + 1)
                    .ClippedTo(volume.Bounds);
                for (int z = around.LowZ; z < around.HighZ; z++)
                {
                    for (int y = around.LowY; y < around.HighY; y++)
                    {
                        int at = Start + (around.LowX - box.LowX) + ((y - box.LowY) * _strideY) + ((z - box.LowZ) * _strideZ);
                        volume.Row(y, z).Slice(around.LowX, around.HighX - around.LowX).CopyTo(Voxels.AsSpan(at));
                    }
                }
            }

            /// <summary>Where the low corner of the box is.</summary>
            public int Start => 1 + _strideY + _strideZ;

            public int Stride(int axis) => axis == 0 ? 1 : axis == 1 ? _strideY : _strideZ;

            public int Low(int axis) => axis == 0 ? Box.LowX : axis == 1 ? Box.LowY : Box.LowZ;

            public int Size(int axis) =>
                axis == 0 ? Box.HighX - Box.LowX : axis == 1 ? Box.HighY - Box.LowY : Box.HighZ - Box.LowZ;
        }

        /// <summary>Maps the flat U, V and depth of one direction onto the box.</summary>
        private sealed class Plane
        {
            private readonly PaddedVoxels _voxels;
            private readonly FaceDirection _direction;
            private readonly int _axis;
            private readonly int _step;

            public Plane(PaddedVoxels voxels, FaceDirection direction)
            {
                _voxels = voxels;
                _direction = direction;
                _axis = (int)direction / 2;
                _step = (int)direction % 2 == 0 ? 1 : -1;
                Depth = voxels.Size(_axis);
                SizeU = voxels.Size(AxisU);
                SizeV = voxels.Size(AxisV);
            }

            public int Depth { get; }

            public int SizeU { get; }

            public int SizeV { get; }

            private int AxisU => (_axis + 1) % 3;

            private int AxisV => (_axis + 2) % 3;

            /// <summary>Writes every face of one layer. False when the layer has none.</summary>
            public bool FindFaces(int depth, Face[] faces)
            {
                byte[] voxels = _voxels.Voxels;
                int alongU = _voxels.Stride(AxisU);
                int alongV = _voxels.Stride(AxisV);
                int toFront = _voxels.Stride(_axis) * _step;
                int layer = _voxels.Start + (depth * _voxels.Stride(_axis));
                bool any = false;
                for (int v = 0; v < SizeV; v++)
                {
                    int at = layer + (v * alongV);
                    for (int u = 0; u < SizeU; u++, at += alongU)
                    {
                        byte material = voxels[at];
                        int front = at + toFront;
                        if (material == VoxelVolume.Air || voxels[front] != VoxelVolume.Air)
                        {
                            faces[u + (v * SizeU)] = default;
                            continue;
                        }

                        any = true;
                        WornSides worn = WornSides.None;
                        worn |= IsBend(voxels, at, front, -alongU) ? WornSides.LowU : WornSides.None;
                        worn |= IsBend(voxels, at, front, alongU) ? WornSides.HighU : WornSides.None;
                        worn |= IsBend(voxels, at, front, -alongV) ? WornSides.LowV : WornSides.None;
                        worn |= IsBend(voxels, at, front, alongV) ? WornSides.HighV : WornSides.None;
                        faces[u + (v * SizeU)] = new Face(
                            material,
                            Openness(voxels, front, -alongU, -alongV),
                            Openness(voxels, front, alongU, -alongV),
                            Openness(voxels, front, alongU, alongV),
                            Openness(voxels, front, -alongU, alongV),
                            worn);
                    }
                }

                return any;
            }

            public VoxelQuad MakeQuad(Face face, WornSides worn, int u, int v, int width, int height, int depth)
            {
                int surface = _step > 0 ? depth + 1 : depth;
                VoxelCorner lowLow = Corner(u, v, surface, face.LowLow);
                VoxelCorner highLow = Corner(u + width, v, surface, face.HighLow);
                VoxelCorner highHigh = Corner(u + width, v + height, surface, face.HighHigh);
                VoxelCorner lowHigh = Corner(u, v + height, surface, face.LowHigh);

                // Split along the brighter diagonal, or shading shows a crease on one side only.
                bool splitLowToHigh = face.LowLow + face.HighHigh >= face.HighLow + face.LowHigh;
                if (_step > 0)
                {
                    return splitLowToHigh
                        ? new VoxelQuad(lowLow, highLow, highHigh, lowHigh, _direction, face.Material, worn)
                        : new VoxelQuad(highLow, highHigh, lowHigh, lowLow, _direction, face.Material, worn);
                }

                return splitLowToHigh
                    ? new VoxelQuad(lowLow, lowHigh, highHigh, highLow, _direction, face.Material, worn)
                    : new VoxelQuad(highLow, lowLow, lowHigh, highHigh, _direction, face.Material, worn);
            }

            /// <summary>The surface bends away where nothing lies beside the voxel, nor in front of that.</summary>
            private static bool IsBend(byte[] voxels, int at, int front, int step) =>
                voxels[at + step] == VoxelVolume.Air && voxels[front + step] == VoxelVolume.Air;

            private static int Openness(byte[] voxels, int front, int stepU, int stepV)
            {
                int sideU = voxels[front + stepU] != VoxelVolume.Air ? 1 : 0;
                int sideV = voxels[front + stepV] != VoxelVolume.Air ? 1 : 0;
                if (sideU + sideV == 2)
                {
                    return 0;
                }

                int corner = voxels[front + stepU + stepV] != VoxelVolume.Air ? 1 : 0;
                return 3 - sideU - sideV - corner;
            }

            private VoxelCorner Corner(int u, int v, int depth, byte openness)
            {
                u += _voxels.Low(AxisU);
                v += _voxels.Low(AxisV);
                depth += _voxels.Low(_axis);
                switch (_axis)
                {
                    case 0:
                        return new VoxelCorner(depth, u, v, openness);
                    case 1:
                        return new VoxelCorner(v, depth, u, openness);
                    default:
                        return new VoxelCorner(u, v, depth, openness);
                }
            }
        }
    }
}
