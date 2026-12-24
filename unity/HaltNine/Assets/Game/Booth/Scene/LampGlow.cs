#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>The cone of lit air under the lamp shade.</summary>
    internal static class LampGlow
    {
        private const int Sides = 28;

        /// <param name="place">The middle of the opening of the shade.</param>
        public static GameObject Create(Transform parent, Vector3 place, float top, float bottom, float height, Color colour)
        {
            var points = new Vector3[(Sides + 1) * 2];
            var normals = new Vector3[points.Length];
            var fade = new Vector2[points.Length];
            var triangles = new int[Sides * 6];
            for (int i = 0; i <= Sides; i++)
            {
                float angle = i * 2f * Mathf.PI / Sides;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                points[i * 2] = way * top;
                points[(i * 2) + 1] = (way * bottom) + (Vector3.down * height);
                normals[i * 2] = normals[(i * 2) + 1] = way;
                fade[(i * 2) + 1] = Vector2.up;
                if (i < Sides)
                {
                    int first = i * 2;
                    new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 }.CopyTo(triangles, i * 6);
                }
            }

            var glow = new GameObject("Lamp Glow", typeof(MeshFilter), typeof(MeshRenderer));
            glow.transform.SetParent(parent, false);
            glow.transform.localPosition = place;
            glow.GetComponent<MeshFilter>().sharedMesh = new Mesh { name = "Lamp Glow", vertices = points, normals = normals, uv = fade, triangles = triangles };
            var material = new Material(Resources.Load<Shader>("LampGlow")) { name = "Lamp Glow", color = colour };
            var renderer = glow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return glow;
        }
    }
}
