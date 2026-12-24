#nullable enable
using System.IO;
using HaltNine.Stage;
using HaltNine.Voxel.Editor;
using HaltNine.Voxel.Look;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaltNine.Editor
{
    /// <summary>
    /// Writes the player settings and builds the first scene from code, so both can be made again
    /// from nothing and reviewed as text.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Game/Stage/SuitcaseStage.unity";

        [MenuItem("Halt Nine/Set Up Project")]
        public static void Run()
        {
            SetPlayer();
            ContentPacker.Pack();
            LookAssets.Make();
            BuildScene();
            AssetDatabase.SaveAssets();
        }

        private static void SetPlayer()
        {
            PlayerSettings.companyName = "Halt Nine";
            PlayerSettings.productName = "Halt Nine";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.resizableWindow = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.haltnine.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.haltnine.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, PlayerSettings.Android.bundleVersionCode);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

            // A fixed window would put the phone in compatibility mode, where folding can restart the game.
            PlayerSettings.Android.resizeableActivity = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BoothLook look = LookAssets.Look;
            look.Apply(parent: null);
            Camera camera = AddCamera(look);

            var stage = new GameObject("Suitcase Stage").AddComponent<SuitcaseStage>();
            var fields = new SerializedObject(stage);
            fields.FindProperty("voxelMaterial").objectReferenceValue = look.VoxelMaterial;
            fields.FindProperty("stageCamera").objectReferenceValue = camera;
            fields.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        internal static Camera AddCamera(BoothLook look)
        {
            var holder = new GameObject("Camera") { tag = "MainCamera" };
            holder.transform.rotation = Quaternion.Euler(16f, 0f, 0f);
            var camera = holder.AddComponent<Camera>();
            camera.fieldOfView = 28f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 20f;
            look.Prepare(camera);
            camera.GetUniversalAdditionalCameraData().dithering = true;
            holder.AddComponent<AudioListener>();
            return camera;
        }
    }
}
