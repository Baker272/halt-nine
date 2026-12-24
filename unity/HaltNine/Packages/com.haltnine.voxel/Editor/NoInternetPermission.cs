#nullable enable
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace HaltNine.Voxel.Editor
{
    /// <summary>
    /// Takes the internet permission out of the Android app. Unity adds it to every game that
    /// contains a class from UnityEngine.Networking, and both the Input System and URP use one of
    /// those to talk to the Editor. The game itself never goes online. Development builds keep the
    /// permission, because the profiler needs it.
    /// </summary>
    public sealed class NoInternetPermission : IPostGenerateGradleAndroidProject
    {
        private static readonly XName PermissionName = XName.Get("name", "http://schemas.android.com/apk/res/android");

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            if (UnityEditor.EditorUserBuildSettings.development)
            {
                return;
            }

            string path = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            XDocument manifest = XDocument.Load(path);
            XElement root = manifest.Root ?? throw new BuildFailedException("The Android manifest is empty.");
            root.Elements("uses-permission")
                .Where(permission => (string?)permission.Attribute(PermissionName) == "android.permission.INTERNET")
                .Remove();
            manifest.Save(path);
            Debug.Log("The Android app asks for no internet permission.");
        }
    }
}
