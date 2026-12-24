#nullable enable
using System;
using Halt.Core.Voxels;

namespace HaltNine.Voxel.Meshing
{
    /// <summary>A corner of a face in whole voxel steps, with how open it is to light.</summary>
    public readonly struct VoxelCorner
    {
        public VoxelCorner(int x, int y, int z, byte openness)
        {
            X = x;
            Y = y;
            Z = z;
            Openness = openness;
        }

        public int X { get; }

        public int Y { get; }

        public int Z { get; }

        /// <summary>0 is a tight corner, 3 is fully open.</summary>
        public byte Openness { get; }
    }

    /// <summary>
    /// The sides of a rectangle where the surface bends away from the viewer and use has worn the
    /// material lighter. U and V are the two axes after the one the face looks along, in the order
    /// X, Y, Z, X, Y.
    /// </summary>
    [Flags]
    public enum WornSides : byte
    {
        None = 0,
        LowU = 1,
        HighU = 2,
        LowV = 4,
        HighV = 8,
    }

    /// <summary>
    /// One flat rectangle of a single material. The triangles are A, B, C and A, C, D, wound so that
    /// Unity sees the front from outside.
    /// </summary>
    public readonly struct VoxelQuad
    {
        public VoxelQuad(VoxelCorner a, VoxelCorner b, VoxelCorner c, VoxelCorner d, FaceDirection direction, byte material, WornSides worn)
        {
            A = a;
            B = b;
            C = c;
            D = d;
            Direction = direction;
            Material = material;
            Worn = worn;
        }

        public VoxelCorner A { get; }

        public VoxelCorner B { get; }

        public VoxelCorner C { get; }

        public VoxelCorner D { get; }

        public FaceDirection Direction { get; }

        public byte Material { get; }

        /// <summary>Along the whole length of these sides. The wear reaches one voxel in.</summary>
        public WornSides Worn { get; }
    }
}
