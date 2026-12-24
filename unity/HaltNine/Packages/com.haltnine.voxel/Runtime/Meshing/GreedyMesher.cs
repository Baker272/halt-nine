#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace HaltNine.Voxel.Meshing
{
    /// <summary>
    /// Covers the visible faces of a volume with as few rectangles as it can, and stores corner
    /// shading in them. This is the plain version that defines the right answer. A Burst version
    /// must produce the same surface.
    /// </summary>
    public static class GreedyMesher
    {
        private const int Directions = 6;

        public static List<VoxelQuad> Build(VoxelVolume volume)
        {
            var quads = new List<VoxelQuad>();
            for (int direction = 0; direction < Directions; direction++)
            {
                BuildDirection(volume, (FaceDirection)direction, quads);
            }

            return quads;
        }

        private static void BuildDirection(VoxelVolume volume, FaceDirection direction, List<VoxelQuad> quads)
        {
            var plane = new Plane(volume, direction);
            var faces = new Face[plane.SizeU * plane.SizeV];
            for (int depth = 0; depth < plane.Depth; depth++)
            {
                for (int v = 0; v < plane.SizeV; v++)
                {
                    for (int u = 0; u < plane.SizeU; u++)
                    {
                        faces[u + (v * plane.SizeU)] = plane.FaceAt(u, v, depth);
                    }
                }

                MergeFaces(plane, faces, depth, quads);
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
                    if (face.Material == VoxelVolume.Air)
                    {
                        u++;
                        continue;
                    }

                    int width = 1;
                    while (face.IsEvenAlongU && u + width < plane.SizeU && faces[u + width + (v * plane.SizeU)].Matches(face))
                    {
                        width++;
                    }

                    int height = 1;
                    while (face.IsEvenAlongV && v + height < plane.SizeV && RowMatches(faces, face, u, width, (v + height) * plane.SizeU))
                    {
                        height++;
                    }

                    for (int row = 0; row < height; row++)
                    {
                        System.Array.Clear(faces, u + ((v + row) * plane.SizeU), width);
                    }

                    quads.Add(plane.MakeQuad(face, u, v, width, height, depth));
                    u += width;
                }
            }
        }

        private static bool RowMatches(Face[] faces, Face face, int u, int width, int rowStart)
        {
            for (int i = 0; i < width; i++)
            {
                if (!faces[rowStart + u + i].Matches(face))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>One voxel face with the openness of its four corners.</summary>
        private readonly struct Face
        {
            public readonly byte Material;
            public readonly byte LowLow;
            public readonly byte HighLow;
            public readonly byte HighHigh;
            public readonly byte LowHigh;

            public Face(byte material, byte lowLow, byte highLow, byte highHigh, byte lowHigh)
            {
                Material = material;
                LowLow = lowLow;
                HighLow = highLow;
                HighHigh = highHigh;
                LowHigh = lowHigh;
            }

            // Stretching a face along an axis is only right when the shading does not change along it.
            public bool IsEvenAlongU => LowLow == HighLow && LowHigh == HighHigh;

            public bool IsEvenAlongV => LowLow == LowHigh && HighLow == HighHigh;

            public bool Matches(Face other) =>
                Material == other.Material && LowLow == other.LowLow && HighLow == other.HighLow &&
                HighHigh == other.HighHigh && LowHigh == other.LowHigh;
        }

        /// <summary>Maps the flat U, V and depth of one direction onto the volume.</summary>
        private readonly struct Plane
        {
            private readonly VoxelVolume _volume;
            private readonly FaceDirection _direction;
            private readonly int _axis;
            private readonly int _step;

            public Plane(VoxelVolume volume, FaceDirection direction)
            {
                _volume = volume;
                _direction = direction;
                _axis = (int)direction / 2;
                _step = (int)direction % 2 == 0 ? 1 : -1;
                Depth = Size(volume, _axis);
                SizeU = Size(volume, (_axis + 1) % 3);
                SizeV = Size(volume, (_axis + 2) % 3);
            }

            public int Depth { get; }

            public int SizeU { get; }

            public int SizeV { get; }

            public Face FaceAt(int u, int v, int depth)
            {
                byte material = VoxelAt(u, v, depth);
                int front = depth + _step;
                if (material == VoxelVolume.Air || VoxelAt(u, v, front) != VoxelVolume.Air)
                {
                    return default;
                }

                return new Face(
                    material,
                    Openness(u, v, front, -1, -1),
                    Openness(u, v, front, 1, -1),
                    Openness(u, v, front, 1, 1),
                    Openness(u, v, front, -1, 1));
            }

            public VoxelQuad MakeQuad(Face face, int u, int v, int width, int height, int depth)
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
                        ? new VoxelQuad(lowLow, highLow, highHigh, lowHigh, _direction, face.Material)
                        : new VoxelQuad(highLow, highHigh, lowHigh, lowLow, _direction, face.Material);
                }

                return splitLowToHigh
                    ? new VoxelQuad(lowLow, lowHigh, highHigh, highLow, _direction, face.Material)
                    : new VoxelQuad(highLow, lowLow, lowHigh, highHigh, _direction, face.Material);
            }

            private byte Openness(int u, int v, int front, int stepU, int stepV)
            {
                int sideU = VoxelAt(u + stepU, v, front) != VoxelVolume.Air ? 1 : 0;
                int sideV = VoxelAt(u, v + stepV, front) != VoxelVolume.Air ? 1 : 0;
                if (sideU + sideV == 2)
                {
                    return 0;
                }

                int corner = VoxelAt(u + stepU, v + stepV, front) != VoxelVolume.Air ? 1 : 0;
                return (byte)(3 - sideU - sideV - corner);
            }

            private byte VoxelAt(int u, int v, int depth)
            {
                switch (_axis)
                {
                    case 0:
                        return _volume[depth, u, v];
                    case 1:
                        return _volume[v, depth, u];
                    default:
                        return _volume[u, v, depth];
                }
            }

            private VoxelCorner Corner(int u, int v, int depth, byte openness)
            {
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

            private static int Size(VoxelVolume volume, int axis) =>
                axis == 0 ? volume.SizeX : axis == 1 ? volume.SizeY : volume.SizeZ;
        }
    }
}
