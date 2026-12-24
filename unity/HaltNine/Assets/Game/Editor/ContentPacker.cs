#nullable enable
using System.IO;
using Halt.Content;
using HaltNine.Stage;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HaltNine.Editor
{
    /// <summary>Packs /content into the project when the Editor loads, before Play mode and before every build.</summary>
    public sealed class ContentPacker : IPreprocessBuildWithReport
    {
        private const string Folder = "Assets/Game/Resources";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => Pack();

        [InitializeOnLoadMethod]
        private static void PackAfterLoad()
        {
            EditorApplication.delayCall += Pack;
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode)
                {
                    Pack();
                }
            };
        }

        [MenuItem("Halt Nine/Pack Content")]
        public static void Pack()
        {
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "content"));
            var files = ContentPack.ReadFolder(source);
            ContentLoader.Load(files);

            byte[] pack = ContentPack.Pack(files);
            string target = $"{Folder}/{LoadedContent.ResourceName}.bytes";
            if (File.Exists(target) && System.MemoryExtensions.SequenceEqual<byte>(File.ReadAllBytes(target), pack))
            {
                return;
            }

            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(target, pack);
            AssetDatabase.ImportAsset(target);
        }
    }
}
