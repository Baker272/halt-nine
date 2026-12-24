#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaltNine.Voxel
{
    /// <summary>
    /// Turns a volume into a Unity mesh. Colour comes from the material table: Dark in tight
    /// corners, Middle in the open. The first UV set carries smoothness, metal and glow.
    /// </summary>
    public static class VoxelMeshBuilder
    {
        private const float FullyOpen = 3f;

        private static readonly Vector3[] Normals =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back,
        };

        /// <param name="pivot">The point of the volume, in voxels, that becomes the mesh origin.</param>
        public static Mesh Build(VoxelVolume volume, MaterialTable materials, float voxelMetres, Vector3 pivot)
        {
            List<VoxelQuad> quads = GreedyMesher.Build(volume);
            var positions = new List<Vector3>(quads.Count * 4);
            var normals = new List<Vector3>(quads.Count * 4);
            var colours = new List<Color32>(quads.Count * 4);
            var surfaces = new List<Vector4>(quads.Count * 4);
            var triangles = new List<int>(quads.Count * 6);

            foreach (VoxelQuad quad in quads)
            {
                VoxelMaterial material = materials[quad.Material];
                var surface = new Vector4(
                    material.Smoothness / 255f, material.Metallic / 255f, material.Glow / 255f, 0f);
                int first = positions.Count;
                Add(quad.A);
                Add(quad.B);
                Add(quad.C);
                Add(quad.D);
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 3);

                void Add(VoxelCorner corner)
                {
                    positions.Add((new Vector3(corner.X, corner.Y, corner.Z) - pivot) * voxelMetres);
                    normals.Add(Normals[(int)quad.Direction]);
                    colours.Add(Color32.Lerp(ToColour(material.Dark), ToColour(material.Middle), corner.Openness / FullyOpen));
                    surface.w = corner.Openness / FullyOpen;
                    surfaces.Add(surface);
                }
            }

            var mesh = new Mesh
            {
                indexFormat = positions.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetUVs(0, surfaces);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Color32 ToColour(Rgb colour) => new Color32(colour.Red, colour.Green, colour.Blue, 255);
    }
}
