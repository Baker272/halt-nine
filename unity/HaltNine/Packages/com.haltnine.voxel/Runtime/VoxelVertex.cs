#nullable enable
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaltNine.Voxel
{
    /// <summary>One corner of a face as the graphics card reads it, 24 bytes.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VoxelVertex
    {
        public static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
        };

        public Vector3 Position;

        /// <summary>Four signed bytes: X, Y, Z and nothing.</summary>
        public uint Normal;

        public Color32 Colour;

        /// <summary>Smoothness, metal, glow and openness.</summary>
        public Color32 Surface;
    }
}
