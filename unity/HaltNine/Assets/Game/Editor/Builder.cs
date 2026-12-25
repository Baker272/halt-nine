#nullable enable
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HaltNine.Editor
{
    /// <summary>
    /// Makes the builds the owner installs. Signing details come from the environment, which
    /// tools/mac/build_android.sh fills from the Mac's keychain. They are never stored in the project.
    /// </summary>
    public static class Builder
    {
        public static void BuildAndroid()
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Need("HALT_KEYSTORE_PATH");
            PlayerSettings.Android.keystorePass = Need("HALT_KEYSTORE_PASSWORD");
            PlayerSettings.Android.keyaliasName = Need("HALT_KEY_ALIAS");
            PlayerSettings.Android.keyaliasPass = Need("HALT_KEYSTORE_PASSWORD");
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                Build(BuildTarget.Android, $"halt-nine-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}{DebugEnding}.apk");
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keyaliasPass = "";
                AssetDatabase.SaveAssets();
            }
        }

        public static void BuildMac() => Build(
            BuildTarget.StandaloneOSX, AskedFor("HALT_SELF_PLAY").Length > 0 ? "halt-nine-self-play.app" : $"halt-nine-{PlayerSettings.bundleVersion}{DebugEnding}.app");

        /// <summary>A build with the debug menu says so in its name, so that nobody gives it away by mistake.</summary>
        private static string DebugEnding => AskedFor("HALT_DEBUG").Length > 0 ? "-debug" : "";

        private static void Build(BuildTarget target, string fileName)
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "builds"));
            Directory.CreateDirectory(folder);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Environment.GetEnvironmentVariable("HALT_SCENE") is { Length: > 0 } scene ? scene : DaySetup.ScenePath },
                locationPathName = Path.Combine(folder, fileName),
                target = target,
                options = BuildOptions.StrictMode,
                extraScriptingDefines = AskedFor("HALT_PLAY_LOG", "HALT_SELF_PLAY", "HALT_DEBUG"),
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"The {target} build failed with {report.summary.totalErrors} errors.");
            }

            Debug.Log($"Built {fileName}, {report.summary.totalSize / (1024 * 1024)} MB.");
        }

        /// <summary>Extras that a build only has when somebody sets them to 1 for it.</summary>
        private static string[] AskedFor(params string[] extras) =>
            Array.FindAll(extras, extra => Environment.GetEnvironmentVariable(extra) == "1");

        private static string Need(string name) =>
            Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
                ? value
                : throw new BuildFailedException($"{name} is not set. Use tools/mac/build_android.sh.");
    }
}
