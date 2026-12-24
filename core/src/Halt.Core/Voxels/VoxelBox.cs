#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>A box of voxels. The low corner is included, the high corner is not.</summary>
    public readonly struct VoxelBox : IEquatable<VoxelBox>
    {
        public VoxelBox(int lowX, int lowY, int lowZ, int highX, int highY, int highZ)
        {
            if (highX < lowX || highY < lowY || highZ < lowZ)
            {
                throw new ArgumentException("The high corner is below the low corner.");
            }

            LowX = lowX;
            LowY = lowY;
            LowZ = lowZ;
            HighX = highX;
            HighY = highY;
            HighZ = highZ;
        }

        public int LowX { get; }

        public int LowY { get; }

        public int LowZ { get; }

        public int HighX { get; }

        public int HighY { get; }

        public int HighZ { get; }

        public bool IsEmpty => LowX == HighX || LowY == HighY || LowZ == HighZ;

        public bool Contains(VoxelBox other) =>
            other.LowX >= LowX && other.LowY >= LowY && other.LowZ >= LowZ &&
            other.HighX <= HighX && other.HighY <= HighY && other.HighZ <= HighZ;

        /// <summary>The part inside the other box. Empty when they do not touch.</summary>
        public VoxelBox ClippedTo(VoxelBox other)
        {
            int lowX = Math.Max(LowX, other.LowX);
            int lowY = Math.Max(LowY, other.LowY);
            int lowZ = Math.Max(LowZ, other.LowZ);
            return new VoxelBox(
                lowX,
                lowY,
                lowZ,
                Math.Max(lowX, Math.Min(HighX, other.HighX)),
                Math.Max(lowY, Math.Min(HighY, other.HighY)),
                Math.Max(lowZ, Math.Min(HighZ, other.HighZ)));
        }

        public bool Equals(VoxelBox other) =>
            LowX == other.LowX && LowY == other.LowY && LowZ == other.LowZ &&
            HighX == other.HighX && HighY == other.HighY && HighZ == other.HighZ;

        public override bool Equals(object? obj) => obj is VoxelBox other && Equals(other);

        public override int GetHashCode() =>
            unchecked((((((((LowX * 31) + LowY) * 31) + LowZ) * 31) + HighX) * 31 + HighY) * 31 + HighZ);
    }
}
