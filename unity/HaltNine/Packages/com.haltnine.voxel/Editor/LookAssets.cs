#nullable enable
using System.IO;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Look;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaltNine.Voxel.Editor
{
    /// <summary>
    /// Writes the look of the game from code: the booth light, the picture settings and the four
    /// quality levels. Change the numbers here and run the menu item, not the assets by hand.
    /// </summary>
    public static class LookAssets
    {
        private const string Folder = "Packages/com.haltnine.voxel/Look/";
        private const string PipelineFolder = "Assets/Settings/";

        // From the palette in Master 13.
        private static readonly Color Night = Hex("#1B2430");
        private static readonly Color Fog = Hex("#8FA9B5");
        private static readonly Color Wood = Hex("#6B4A32");

        // The lamp and the window as light. The palette's lamp yellow has almost no blue in it, so as
        // light it turns oxblood orange and steel green. These keep its warmth and the true colours.
        private static readonly Color LampLight = Hex("#FFEACF");
        private static readonly Color WindowLight = Hex("#C3D6E6");

        private static readonly Preset[] Presets =
        {
            new Preset(QualityPreset.PhoneBattery, "Phone Renderer", renderScale: 0.7f, samples: 2, lampShadow: 512, softness: 0),
            new Preset(QualityPreset.PhonePretty, "Phone Renderer", renderScale: 0.85f, samples: 4, lampShadow: 1024, softness: 1),
            new Preset(QualityPreset.Mac, "Mac Renderer", renderScale: 1f, samples: 4, lampShadow: 2048, softness: 2),
            new Preset(QualityPreset.MacShowcase, "Mac Renderer", renderScale: 1f, samples: 8, lampShadow: 4096, softness: 3),
        };

        public static BoothLook Look => AssetDatabase.LoadAssetAtPath<BoothLook>(Folder + "Booth Look.asset");

        [MenuItem("Halt Nine/Make Look Assets")]
        public static void Make()
        {
            MakeLook();
            MakeRenderers();
            foreach (Preset preset in Presets)
            {
                MakePipeline(preset);
            }

            MakeQualityLevels();
            NameLayers();
            AssetDatabase.SaveAssets();
        }

        private static void MakeLook()
        {
            BoothLook look = Look;
            if (look == null)
            {
                look = ScriptableObject.CreateInstance<BoothLook>();
                AssetDatabase.CreateAsset(look, Folder + "Booth Look.asset");
            }

            var fields = new SerializedObject(look);
            fields.FindProperty("voxelMaterial").objectReferenceValue = MaterialOf("Halt Nine/Voxel Lit", "Voxel.mat");
            fields.FindProperty("xrayMaterial").objectReferenceValue = MaterialOf("Halt Nine/X-ray Glass", "X-ray Glass.mat");
            fields.FindProperty("picture").objectReferenceValue = Picture();
            fields.FindProperty("room").objectReferenceValue = Room();
            fields.FindProperty("lampColour").colorValue = LampLight;
            fields.FindProperty("lampStrength").floatValue = 1.75f;
            fields.FindProperty("windowColour").colorValue = WindowLight;
            fields.FindProperty("windowStrength").floatValue = 0.32f;
            fields.FindProperty("above").colorValue = Grey(Fog, 0.6f) * 0.62f;
            fields.FindProperty("around").colorValue = Grey(Fog, 0.6f) * 0.58f;
            fields.FindProperty("below").colorValue = Grey(Wood, 0.5f) * 0.55f;
            fields.FindProperty("night").colorValue = Night;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material MaterialOf(string shaderName, string file)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new BuildFailedException(shaderName + " did not import.");
            }

            var material = Load(Folder + file, () => new Material(shader));
            material.shader = shader;

            // An old asset keeps its old numbers. The ones in the shader are the ones that count.
            var fresh = new Material(shader);
            material.CopyPropertiesFromMaterial(fresh);
            Object.DestroyImmediate(fresh);
            material.enableInstancing = true;
            return material;
        }

        private static VolumeProfile Picture()
        {
            VolumeProfile profile = Load(Folder + "Picture.asset", ScriptableObject.CreateInstance<VolumeProfile>);

            // ACES turns dark reds orange. Neutral leaves hues alone and only rounds off the brightest light.
            Override<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Override<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.6f);
            bloom.clamp.Override(2.5f);
            Override<Vignette>(profile).intensity.Override(0.2f);
            var colours = Override<ColorAdjustments>(profile);
            colours.postExposure.Override(0f);
            colours.contrast.Override(8f);
            colours.saturation.Override(0f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T Override<T>(VolumeProfile profile)
            where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>();
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(component);
            return component;
        }

        /// <summary>What metal reflects: a lit ceiling, grey walls, a wooden floor and a bright front. It is faint and
        /// nearly without colour, because leather and paint reflect it too and would all turn yellow.</summary>
        private static Cubemap Room()
        {
            const int Size = 32;
            Color wall = Color.Lerp(LampLight.linear, Fog.linear, 0.5f) * 0.8f;
            Cubemap room = Load(Folder + "Room.asset", () => new Cubemap(Size, TextureFormat.RGBAHalf, mipChain: true));
            foreach (CubemapFace face in new[]
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY,
                CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ,
            })
            {
                var pixels = new Color[Size * Size];
                for (int y = 0; y < Size; y++)
                {
                    float height = y / (Size - 1f);
                    Color colour = face switch
                    {
                        CubemapFace.PositiveY => LampLight.linear * 1.1f,
                        CubemapFace.NegativeY => Wood.linear,
                        CubemapFace.NegativeZ => Color.Lerp(LampLight.linear * 1.15f, wall * 0.7f, height),
                        _ => Color.Lerp(wall, wall * 0.45f, height),
                    };
                    for (int x = 0; x < Size; x++)
                    {
                        pixels[(y * Size) + x] = colour;
                    }
                }

                room.SetPixels(pixels, face);
            }

            room.Apply(updateMipmaps: true);
            EditorUtility.SetDirty(room);
            return room;
        }

        private static void MakeRenderers()
        {
            // Contact shadows at the size of things on a desk, not of a landscape.
            foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(PipelineFolder + "Mac Renderer.asset"))
            {
                if (part is ScriptableRendererFeature feature && feature.name == "ScreenSpaceAmbientOcclusion")
                {
                    var fields = new SerializedObject(feature);
                    Set(fields, "m_Settings.Intensity", 1.2f);
                    Set(fields, "m_Settings.Radius", 0.035f);
                    Set(fields, "m_Settings.Falloff", 12f);
                    fields.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void MakePipeline(Preset preset)
        {
            string path = PipelineFolder + preset.Name + ".asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(PipelineFolder + "Mac.asset", path))
            {
                throw new BuildFailedException("Could not make " + path);
            }

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PipelineFolder + preset.Renderer + ".asset");
            var fields = new SerializedObject(asset);
            fields.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            Set(fields, "m_RequireDepthTexture", false);
            Set(fields, "m_RequireOpaqueTexture", false);
            Set(fields, "m_SupportsHDR", true);
            Set(fields, "m_ColorGradingMode", (int)ColorGradingMode.HighDynamicRange);
            Set(fields, "m_MSAA", preset.Samples);
            Set(fields, "m_RenderScale", preset.RenderScale);

            // The lamp is the only light with a shadow. The booth is small, so nothing far away needs one.
            Set(fields, "m_MainLightShadowsSupported", false);
            Set(fields, "m_AdditionalLightShadowsSupported", true);
            Set(fields, "m_AdditionalLightsShadowmapResolution", preset.LampShadow);
            Set(fields, "m_AdditionalLightsShadowResolutionTierHigh", preset.LampShadow);
            Set(fields, "m_AdditionalLightsShadowResolutionTierMedium", preset.LampShadow);
            Set(fields, "m_AdditionalLightsShadowResolutionTierLow", preset.LampShadow);
            Set(fields, "m_ShadowDistance", 8f);
            Set(fields, "m_ShadowDepthBias", 0.6f);
            Set(fields, "m_ShadowNormalBias", 0.4f);
            Set(fields, "m_SoftShadowsSupported", preset.Softness > 0);
            Set(fields, "m_SoftShadowQuality", Mathf.Max(1, preset.Softness));
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MakeQualityLevels()
        {
            Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var fields = new SerializedObject(settings);
            SerializedProperty levels = fields.FindProperty("m_QualitySettings");
            while (levels.arraySize < Presets.Length)
            {
                levels.InsertArrayElementAtIndex(levels.arraySize - 1);
            }

            for (int i = 0; i < Presets.Length; i++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = Presets[i].Name;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelineFolder + Presets[i].Name + ".asset");
                bool isPhone = i <= (int)QualityPreset.PhonePretty;
                level.FindPropertyRelative("vSyncCount").intValue = isPhone ? 0 : 1;
                SerializedProperty excluded = level.FindPropertyRelative("excludedTargetPlatforms");
                excluded.arraySize = 1;
                excluded.GetArrayElementAtIndex(0).stringValue = isPhone ? "Standalone" : "Android";
            }

            SerializedProperty defaults = fields.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++)
            {
                SerializedProperty pair = defaults.GetArrayElementAtIndex(i);
                string platform = pair.FindPropertyRelative("first").stringValue;
                pair.FindPropertyRelative("second").intValue =
                    (int)(platform == "Android" ? QualityPreset.PhonePretty : QualityPreset.Mac);
            }

            fields.FindProperty("m_CurrentQuality").intValue = (int)QualityPreset.Mac;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void NameLayers()
        {
            var fields = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = fields.FindProperty("layers");
            for (int i = 0; i < StageLayers.Names.Length; i++)
            {
                layers.GetArrayElementAtIndex(StageLayers.First + i).stringValue = StageLayers.Names[i];
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Load<T>(string path, System.Func<T> make)
            where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = make();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void Set(SerializedObject target, string name, float value) => Find(target, name).floatValue = value;

        private static void Set(SerializedObject target, string name, int value) => Find(target, name).intValue = value;

        private static void Set(SerializedObject target, string name, bool value) => Find(target, name).boolValue = value;

        private static SerializedProperty Find(SerializedObject target, string name) =>
            target.FindProperty(name) ?? throw new BuildFailedException($"{target.targetObject.name} has no setting {name}.");

        /// <summary>The colour with part of its saturation taken out and its brightness raised to full.</summary>
        private static Color Grey(Color colour, float amount)
        {
            Color.RGBToHSV(colour, out float hue, out float saturation, out _);
            return Color.HSVToRGB(hue, saturation * (1f - amount), 1f);
        }

        private static Color Hex(string text) =>
            ColorUtility.TryParseHtmlString(text, out Color colour) ? colour : throw new BuildFailedException("Bad colour " + text);

        private sealed class Preset
        {
            public Preset(QualityPreset id, string renderer, float renderScale, int samples, int lampShadow, int softness)
            {
                Name = QualityPresets.Names[(int)id];
                Renderer = renderer;
                RenderScale = renderScale;
                Samples = samples;
                LampShadow = lampShadow;
                Softness = softness;
            }

            public string Name { get; }

            public string Renderer { get; }

            public float RenderScale { get; }

            public int Samples { get; }

            public int LampShadow { get; }

            /// <summary>0 is a hard edge, 3 is the softest.</summary>
            public int Softness { get; }
        }
    }
}
