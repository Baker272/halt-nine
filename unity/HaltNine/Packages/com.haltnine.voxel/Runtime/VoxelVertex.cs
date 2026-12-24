#nullable enable
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaltNine.Voxel
{
    /// <summary>One corner of a face as the graphics card reads it, 32 bytes.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VoxelVertex
    {
        /// <summary>
        /// Added to the distance from a side that is not worn. Chunks are 32 voxels wide, so the sum
        /// still fits into a byte.
        /// </summary>
        public const int FarFromWear = 128;

        public static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4),
        };

        public Vector3 Position;

        /// <summary>Four signed bytes: X, Y, Z and nothing.</summary>
        public uint Normal;

        public Color32 Colour;

        /// <summary>Smoothness, metal, glow and openness.</summary>
        public Color32 Surface;

        /// <summary>The colour of worn edges.</summary>
        public Color32 Light;

        /// <summary>How many voxels lie between this corner and the low U, high U, low V and high V side.</summary>
        public Color32 ToWorn;
    }
}
