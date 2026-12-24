#nullable enable
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using HaltNine.Stage;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Plays the stage, which fails on any console error. When HALT_FRAMES names a folder,
/// it also writes one frame there for each target screen.
/// </summary>
public sealed class StageTests
{
    [UnityTest]
    public IEnumerator StageRunsAndDrawsEveryScreen()
    {
        yield return SceneManager.LoadSceneAsync("SuitcaseStage");
        var stage = UnityEngine.Object.FindAnyObjectByType<SuitcaseStage>();
        Assert.That(stage, Is.Not.Null);
        for (int i = 0; i < 30; i++)
        {
            yield return null;
        }

        string? folder = Environment.GetEnvironmentVariable("HALT_FRAMES");
        if (string.IsNullOrEmpty(folder))
        {
            yield break;
        }

        stage.enabled = false;
        var view = (Bounds)typeof(SuitcaseStage).GetField("_view", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(stage);
        Camera camera = Camera.main!;
        foreach (var (width, height) in new[] { (1080, 2520), (2504, 2256), (2560, 1600) })
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;

            // The same framing as SuitcaseStage.FrameCamera, for a screen the test machine does not have.
            float halfHeight = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * width / height;
            float distance = Mathf.Max(view.extents.y / halfHeight, view.extents.x / halfWidth) + view.extents.z;
            camera.transform.position = view.center - (camera.transform.forward * (distance * 1.12f));
            yield return null;
            camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, $"frame-{width}x{height}.png"), image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
        }
    }
}
