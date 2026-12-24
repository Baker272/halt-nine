#nullable enable
using HaltNine.Voxel.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HaltNine.Lab.Editor
{
    /// <summary>Writes the lab scene. To build it, set HALT_SCENE to its path before running a build script.</summary>
    public static class LabSetup
    {
        public const string ScenePath = "Assets/Lab/VoxelLab.unity";

        [MenuItem("Halt Nine/Make Lab Scene")]
        public static void Run()
        {
            LookAssets.Make();

            // The lab shows how long the processor and the graphics card need. Without this they read zero.
            PlayerSettings.enableFrameTimingStats = true;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var holder = new GameObject("Camera") { tag = "MainCamera" };
            var camera = holder.AddComponent<Camera>();
            camera.fieldOfView = 28f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 20f;
            LookAssets.Look.Prepare(camera);
            holder.AddComponent<AudioListener>();

            var lab = new SerializedObject(new GameObject("Lab").AddComponent<VoxelLab>());
            lab.FindProperty("look").objectReferenceValue = LookAssets.Look;
            lab.FindProperty("labCamera").objectReferenceValue = camera;
            lab.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }
    }
}
