#nullable enable
namespace HaltNine.Voxel
{
    /// <summary>Which fine pattern the shader draws on a material. VoxelDetail.hlsl has the same numbers.</summary>
    internal enum SurfaceKind : byte
    {
        /// <summary>Smooth: glass, wax and wet things.</summary>
        Plain = 0,

        /// <summary>Streaks along the longest side of the thing.</summary>
        Wood = 1,

        /// <summary>Threads over and under each other.</summary>
        Cloth = 2,

        /// <summary>Long thin scratches from brushing.</summary>
        Metal = 3,

        /// <summary>A few short fibres.</summary>
        Paper = 4,

        /// <summary>Small pores.</summary>
        Leather = 5,

        /// <summary>Uneven all over: stone, bread, snow.</summary>
        Rough = 6,
    }
}
