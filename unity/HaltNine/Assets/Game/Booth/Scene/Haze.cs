#nullable enable
using HaltNine.Voxel.Look;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The cold air between the window and the train, as a few soft sheets one behind the other. Without
    /// it the lit train takes the eye off the desk. It is the same for every passenger and only follows the time of day.
    /// </summary>
    internal sealed class Haze : MonoBehaviour
    {
        private const float Width = 9f;
        private const float Height = 4.4f;
        private const float Middle = -0.25f;
        private const float Nearest = 1.9f;
        private const float Depth = 2.1f;

        private static readonly int FootId = Shader.PropertyToID("_Foot");
        private static readonly int TopId = Shader.PropertyToID("_Top");

        private Material[] _sheets = null!;

        public static Haze Create(Transform parent)
        {
            var holder = new GameObject("Hazes");
            holder.transform.SetParent(parent, false);
            var haze = holder.AddComponent<Haze>();
            haze.Build();
            return haze;
        }

        /// <summary>Both colours are linear, as the bake uses them.</summary>
        public void SetColours(Vector3 foot, Vector3 top)
        {
            foreach (Material sheet in _sheets)
            {
                sheet.SetVector(FootId, foot);
                sheet.SetVector(TopId, top);
            }
        }

        private void OnDestroy()
        {
            foreach (Material sheet in _sheets)
            {
                Destroy(sheet);
            }
        }

        private void Build()
        {
            // Two thick sheets hide as much as seven thin ones and cost a phone far less.
            bool isPhone = QualityPresets.Current < QualityPreset.Mac;
            int sheets = isPhone ? 2 : 7;
            var cover = isPhone ? new Vector4(0.71f, 0.25f, 0.05f) : new Vector4(0.3f, 0.08f, 0.05f);
            var shader = Resources.Load<Shader>("Haze");
            var mesh = new Mesh
            {
                name = "Haze",
                vertices = new[]
                {
                    new Vector3(-Width / 2f, -Height / 2f), new Vector3(Width / 2f, -Height / 2f), new Vector3(-Width / 2f, Height / 2f), new Vector3(Width / 2f, Height / 2f),
                },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            _sheets = new Material[sheets];
            for (int i = 0; i < sheets; i++)
            {
                var sheet = new GameObject("Haze", typeof(MeshFilter), typeof(MeshRenderer));
                sheet.transform.SetParent(transform, false);
                sheet.transform.localPosition = new Vector3(0f, Middle, Nearest + (Depth * i / (sheets - 1)));
                sheet.GetComponent<MeshFilter>().sharedMesh = mesh;
                var material = new Material(shader) { name = "Haze" };
                _sheets[i] = material;
                material.SetVector("_Cover", cover);
                material.SetFloat("_Wave", i * 1.7f);
                var renderer = sheet.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
