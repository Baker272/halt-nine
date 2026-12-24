#nullable enable
using System.IO;
using HaltNine.Stage;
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

        private const string MaterialPath = "Assets/Game/Stage/Voxel.mat";
        private const string ProfilePath = "Assets/Game/Stage/StageVolume.asset";
        private const string VoxelShader = "Halt Nine/Voxel Lit";

        private static readonly Color Night = Hex("#1B2430");
        private static readonly Color Steel = Hex("#3C5468");
        private static readonly Color Fog = Hex("#8FA9B5");
        private static readonly Color Lamp = Hex("#F2B84B");
        private static readonly Color Wood = Hex("#6B4A32");

        [MenuItem("Halt Nine/Set Up Project")]
        public static void Run()
        {
            SetPlayer();
            ContentPacker.Pack();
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

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Steel;
            RenderSettings.ambientEquatorColor = Color.Lerp(Night, Steel, 0.45f);
            RenderSettings.ambientGroundColor = Color.Lerp(Night, Wood, 0.35f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Night;
            RenderSettings.fogStartDistance = 2.5f;
            RenderSettings.fogEndDistance = 9f;

            Camera camera = AddCamera();
            AddLight("Lamp", LightType.Spot, Lamp, 9f, new Vector3(-0.75f, 1.15f, -0.85f), LightShadows.Soft);
            AddLight("Cold rim", LightType.Spot, Fog, 5f, new Vector3(0.9f, 0.8f, 0.9f), LightShadows.None);
            AddVolume();

            var stage = new GameObject("Suitcase Stage").AddComponent<SuitcaseStage>();
            var fields = new SerializedObject(stage);
            fields.FindProperty("voxelMaterial").objectReferenceValue = VoxelMaterialAsset();
            fields.FindProperty("stageCamera").objectReferenceValue = camera;
            fields.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static Camera AddCamera()
        {
            var holder = new GameObject("Camera") { tag = "MainCamera" };
            holder.transform.rotation = Quaternion.Euler(16f, 0f, 0f);
            var camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Night;
            camera.fieldOfView = 28f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 20f;
            camera.allowHDR = true;
            holder.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            holder.AddComponent<AudioListener>();
            return camera;
        }

        private static void AddLight(string name, LightType type, Color colour, float intensity, Vector3 position, LightShadows shadows)
        {
            var holder = new GameObject(name);
            holder.transform.position = position;
            holder.transform.LookAt(new Vector3(0f, 0.12f, 0f));
            var light = holder.AddComponent<Light>();
            light.type = type;
            light.color = colour;
            light.intensity = intensity;
            light.range = 5f;
            light.spotAngle = 62f;
            light.innerSpotAngle = 28f;
            light.shadows = shadows;
        }

        private static void AddVolume()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            var tonemapping = Add<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(profile);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.1f);
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.24f);
            var colours = Add<ColorAdjustments>(profile);
            colours.saturation.Override(8f);
            colours.contrast.Override(5f);

            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static T Add<T>(VolumeProfile profile)
            where T : VolumeComponent
        {
            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static Material VoxelMaterialAsset()
        {
            Shader shader = Shader.Find(VoxelShader);
            if (shader == null)
            {
                throw new BuildFailedException("The voxel shader did not import.");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { enableInstancing = true };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.shader = shader;
            return material;
        }

        private static Color Hex(string text) =>
            ColorUtility.TryParseHtmlString(text, out Color colour) ? colour : throw new BuildFailedException("Bad colour " + text);
    }
}
