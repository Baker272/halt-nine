#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core.Voxels;
using HaltNine.Voxel.Look;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HaltNine.Voxel.Tests
{
    /// <summary>
    /// The booth counter under the booth light, with a camera that draws into images. The middle of
    /// the desk top is the origin.
    /// </summary>
    internal sealed class TestDesk : IDisposable
    {
        public const float Metres = 0.005f;

        private readonly GameObject _root = new GameObject("Test Desk");
        private readonly RenderPipelineAsset _pipelineBefore = QualitySettings.renderPipeline;
        private readonly List<Mesh> _meshes = new List<Mesh>();

        public TestDesk(QualityPreset preset, bool withCounter = true)
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "content"));
            Content = ContentLoader.Load(ContentPack.ReadFolder(folder));
            Palette = new VoxelPalette(Content.Rules.Materials);
#if UNITY_EDITOR
            Look = UnityEditor.AssetDatabase.LoadAssetAtPath<BoothLook>("Packages/com.haltnine.voxel/Look/Booth Look.asset");
            QualitySettings.renderPipeline = UnityEditor.AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(
                $"Assets/Settings/{QualityPresets.Names[(int)preset]}.asset");
#else
            throw new NotSupportedException("These tests read assets and content from the project, so they run in the Editor.");
#endif
            Look.Apply(_root.transform);

            var holder = new GameObject("Camera");
            holder.transform.SetParent(_root.transform, false);
            Camera = holder.AddComponent<Camera>();
            Camera.nearClipPlane = 0.05f;
            Camera.farClipPlane = 20f;
            Camera.fieldOfView = 28f;
            Camera.enabled = false;
            Look.Prepare(Camera);

            if (withCounter)
            {
                VoxelVolume counter = Model("booth_counter").Volume;
                Show(counter, new Vector3(counter.SizeX / 2f, counter.SizeY, counter.SizeZ / 2f));
            }
        }

        public GameContent Content { get; }

        public VoxelPalette Palette { get; }

        public BoothLook Look { get; } = null!;

        public Camera Camera { get; }

        public Transform Root => _root.transform;

        /// <summary>The folder for frames, or null when nobody asked for them.</summary>
        public static string? FrameFolder =>
            Environment.GetEnvironmentVariable("HALT_FRAMES") is { Length: > 0 } folder ? folder : null;

        /// <summary>Closes the scene an earlier test left open, whose lights and objects would be in the picture.</summary>
        public static IEnumerator ClearScene()
        {
            Scene before = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Time.frameCount));

            // The test runner lives in its own scene. Closing that one would leave it waiting forever.
            if (!before.name.StartsWith("InitTestScene", StringComparison.Ordinal))
            {
                yield return SceneManager.UnloadSceneAsync(before);
            }
        }

        public ModelDefinition Model(string name) => Content.Rules.Models.Single(m => m.Id == "model." + name);

        public GameObject Show(VoxelVolume volume, Vector3 pivot)
        {
            Mesh mesh = VoxelMeshBuilder.Build(volume, Palette, Metres, pivot);
            _meshes.Add(mesh);
            var shown = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            shown.transform.SetParent(_root.transform, false);
            shown.GetComponent<MeshFilter>().sharedMesh = mesh;
            shown.GetComponent<MeshRenderer>().sharedMaterial = Look.VoxelMaterial;
            return shown;
        }

        /// <summary>Stands the model on the desk, turned around its own middle.</summary>
        public GameObject Stand(string name, Vector3 place, float turn = 0f)
        {
            VoxelVolume volume = Model(name).Volume;
            GameObject shown = Show(volume, new Vector3(volume.SizeX / 2f, 0f, volume.SizeZ / 2f));
            shown.transform.localPosition = place;
            shown.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            return shown;
        }

        public void LookFrom(Vector3 place, Vector3 at)
        {
            Camera.transform.position = place;
            Camera.transform.rotation = Quaternion.LookRotation(at - place);
        }

        public Texture2D Photograph(int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Camera.aspect = width / (float)height;
            Camera.targetTexture = target;
            Camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            Camera.targetTexture = null;
            target.Release();
            UnityEngine.Object.Destroy(target);
            return image;
        }

        public void Save(string name, int width, int height)
        {
            if (FrameFolder is { } folder)
            {
                Texture2D image = Photograph(width, height);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                UnityEngine.Object.Destroy(image);
            }
        }

        public void Dispose()
        {
            foreach (Mesh mesh in _meshes)
            {
                UnityEngine.Object.Destroy(mesh);
            }

            Palette.Dispose();
            QualitySettings.renderPipeline = _pipelineBefore;
            UnityEngine.Object.Destroy(_root);
        }
    }
}
