#nullable enable
namespace HaltNine.Voxel.Meshing
{
    /// <summary>The six directions a face can point. Axis is value / 2, and odd values point the negative way.</summary>
    public enum FaceDirection : byte
    {
        Right = 0,
        Left = 1,
        Up = 2,
        Down = 3,
        Away = 4,
        Toward = 5,
    }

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
    /// One flat rectangle of a single material. The triangles are A, B, C and A, C, D, wound so that
    /// Unity sees the front from outside.
    /// </summary>
    public readonly struct VoxelQuad
    {
        public VoxelQuad(VoxelCorner a, VoxelCorner b, VoxelCorner c, VoxelCorner d, FaceDirection direction, byte material)
        {
            A = a;
            B = b;
            C = c;
            D = d;
            Direction = direction;
            Material = material;
        }

        public VoxelCorner A { get; }

        public VoxelCorner B { get; }

        public VoxelCorner C { get; }

        public VoxelCorner D { get; }

        public FaceDirection Direction { get; }

        public byte Material { get; }
    }
}
