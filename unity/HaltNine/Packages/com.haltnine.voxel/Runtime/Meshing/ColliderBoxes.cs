#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace HaltNine.Voxel.Meshing
{
    /// <summary>
    /// Covers a volume with a few boxes for the physics engine. Every solid voxel is inside at least
    /// one box, so nothing can sink into an object. Some air is covered too, above all in the thin
    /// hiding places of a bag. This is for the feel of the desk only. No rule may read it.
    /// </summary>
    public static class ColliderBoxes
    {
        public const int MostBoxes = 12;

        /// <summary>Shapes smaller than this many voxels are not told apart at first.</summary>
        public const int CellSide = 4;

        // Joining boxes compares all pairs, so a very ragged shape starts from larger cells instead.
        private const int MostToJoin = 160;

        public static List<VoxelBox> Build(VoxelVolume volume)
        {
            int cellSide = CellSide;
            List<VoxelBox> boxes = CoverCells(volume, cellSide);
            while (boxes.Count > MostToJoin)
            {
                cellSide *= 2;
                boxes = CoverCells(volume, cellSide);
            }

            while (boxes.Count > MostBoxes)
            {
                JoinCheapestPair(boxes);
            }

            return boxes;
        }

        /// <summary>Joins cells that hold anything solid into boxes, then pulls each box in to what it holds.</summary>
        private static List<VoxelBox> CoverCells(VoxelVolume volume, int cellSide)
        {
            var cells = new Cells(volume, cellSide);
            var boxes = new List<VoxelBox>();
            for (int z = 0; z < cells.CountZ; z++)
            {
                for (int y = 0; y < cells.CountY; y++)
                {
                    for (int x = 0; x < cells.CountX; x++)
                    {
                        if (cells.AreFull(x, y, z, x + 1, y + 1, z + 1))
                        {
                            boxes.Add(ShrinkToSolid(volume, cells.TakeBoxFrom(x, y, z)));
                        }
                    }
                }
            }

            return boxes;
        }

        private static VoxelBox ShrinkToSolid(VoxelVolume volume, VoxelBox box)
        {
            int lowX = box.HighX, lowY = box.HighY, lowZ = box.HighZ;
            int highX = box.LowX, highY = box.LowY, highZ = box.LowZ;
            for (int z = box.LowZ; z < box.HighZ; z++)
            {
                for (int y = box.LowY; y < box.HighY; y++)
                {
                    ReadOnlySpan<byte> row = volume.Row(y, z);
                    for (int x = box.LowX; x < box.HighX; x++)
                    {
                        if (row[x] != VoxelVolume.Air)
                        {
                            lowX = Math.Min(lowX, x);
                            lowY = Math.Min(lowY, y);
                            lowZ = Math.Min(lowZ, z);
                            highX = Math.Max(highX, x + 1);
                            highY = Math.Max(highY, y + 1);
                            highZ = Math.Max(highZ, z + 1);
                        }
                    }
                }
            }

            return new VoxelBox(lowX, lowY, lowZ, highX, highY, highZ);
        }

        /// <summary>Replaces the two boxes that waste the least space together with one box around both.</summary>
        private static void JoinCheapestPair(List<VoxelBox> boxes)
        {
            int first = 0;
            int second = 1;
            long least = long.MaxValue;
            for (int i = 0; i < boxes.Count; i++)
            {
                for (int j = i + 1; j < boxes.Count; j++)
                {
                    long waste = Space(Around(boxes[i], boxes[j])) - Space(boxes[i]) - Space(boxes[j]);
                    if (waste < least)
                    {
                        least = waste;
                        first = i;
                        second = j;
                    }
                }
            }

            VoxelBox joined = Around(boxes[first], boxes[second]);
            boxes.RemoveAt(second);
            boxes[first] = joined;
            boxes.RemoveAll(box => !box.Equals(joined) && joined.Contains(box));
        }

        private static VoxelBox Around(VoxelBox a, VoxelBox b) => new VoxelBox(
            Math.Min(a.LowX, b.LowX),
            Math.Min(a.LowY, b.LowY),
            Math.Min(a.LowZ, b.LowZ),
            Math.Max(a.HighX, b.HighX),
            Math.Max(a.HighY, b.HighY),
            Math.Max(a.HighZ, b.HighZ));

        private static long Space(VoxelBox box) =>
            (long)(box.HighX - box.LowX) * (box.HighY - box.LowY) * (box.HighZ - box.LowZ);

        /// <summary>The volume in coarse cells. A cell is full when anything in it is solid.</summary>
        private sealed class Cells
        {
            private readonly VoxelBox _bounds;
            private readonly int _side;
            private readonly bool[] _full;

            public Cells(VoxelVolume volume, int side)
            {
                _bounds = volume.Bounds;
                _side = side;
                CountX = (volume.SizeX + side - 1) / side;
                CountY = (volume.SizeY + side - 1) / side;
                CountZ = (volume.SizeZ + side - 1) / side;
                _full = new bool[CountX * CountY * CountZ];
                for (int z = 0; z < volume.SizeZ; z++)
                {
                    for (int y = 0; y < volume.SizeY; y++)
                    {
                        ReadOnlySpan<byte> row = volume.Row(y, z);
                        for (int x = 0; x < row.Length; x++)
                        {
                            if (row[x] != VoxelVolume.Air)
                            {
                                _full[IndexOf(x / side, y / side, z / side)] = true;
                            }
                        }
                    }
                }
            }

            public int CountX { get; }

            public int CountY { get; }

            public int CountZ { get; }

            public bool AreFull(int lowX, int lowY, int lowZ, int highX, int highY, int highZ)
            {
                if (highX > CountX || highY > CountY || highZ > CountZ)
                {
                    return false;
                }

                for (int z = lowZ; z < highZ; z++)
                {
                    for (int y = lowY; y < highY; y++)
                    {
                        for (int x = lowX; x < highX; x++)
                        {
                            if (!_full[IndexOf(x, y, z)])
                            {
                                return false;
                            }
                        }
                    }
                }

                return true;
            }

            /// <summary>Grows a box from this cell as far as cells are full, empties it and returns its voxels.</summary>
            public VoxelBox TakeBoxFrom(int x, int y, int z)
            {
                int highX = x + 1;
                int highY = y + 1;
                int highZ = z + 1;
                while (AreFull(highX, y, z, highX + 1, highY, highZ))
                {
                    highX++;
                }

                while (AreFull(x, highY, z, highX, highY + 1, highZ))
                {
                    highY++;
                }

                while (AreFull(x, y, highZ, highX, highY, highZ + 1))
                {
                    highZ++;
                }

                for (int atZ = z; atZ < highZ; atZ++)
                {
                    for (int atY = y; atY < highY; atY++)
                    {
                        Array.Clear(_full, IndexOf(x, atY, atZ), highX - x);
                    }
                }

                return new VoxelBox(x * _side, y * _side, z * _side, highX * _side, highY * _side, highZ * _side).ClippedTo(_bounds);
            }

            private int IndexOf(int x, int y, int z) => x + (CountX * (y + (CountY * z)));
        }
    }
}
