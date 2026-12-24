#nullable enable
using System.IO;
using HaltNine.Booth;
using HaltNine.Voxel.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Editor
{
    /// <summary>Builds the scene of the game from code, with its panel and its signs.</summary>
    public static class DaySetup
    {
        public const string ScenePath = "Assets/Game/Booth/Day.unity";

        private const string PanelPath = "Assets/Game/Booth/Ui/Panel.asset";
        private const string ThemePath = "Assets/Game/Booth/Ui/Booth.tss";
        private const string SignFolder = "Assets/Game/Booth/Resources/Signs";

        [MenuItem("Halt Nine/Make Day Scene")]
        public static void Run()
        {
            ContentPacker.Pack();
            CopySigns();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = ProjectSetup.AddCamera(LookAssets.Look);

            var holder = new GameObject("Day");
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = Panel();
            var fields = new SerializedObject(holder.AddComponent<DayScene>());
            fields.FindProperty("look").objectReferenceValue = LookAssets.Look;
            fields.FindProperty("boothCamera").objectReferenceValue = camera;
            fields.FindProperty("document").objectReferenceValue = document;
            fields.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(ProjectSetup.ScenePath, true),
            };
            AssetDatabase.SaveAssets();
        }

        private static PanelSettings Panel()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        /// <summary>The signs are drawn in assets-src. Here they only get settings that keep their dots sharp.</summary>
        private static void CopySigns()
        {
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "assets-src", "signs", "png"));
            Directory.CreateDirectory(SignFolder);
            foreach (string file in Directory.GetFiles(source, "*.png"))
            {
                File.Copy(file, Path.Combine(SignFolder, Path.GetFileName(file)), overwrite: true);
            }

            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(SignFolder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                importer.textureType = TextureImporterType.GUI;
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }
    }
}
