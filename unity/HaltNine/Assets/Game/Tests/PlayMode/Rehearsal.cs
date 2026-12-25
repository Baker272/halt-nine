#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Halt.Core.Saves;
using Halt.Core.Serialization;
using HaltNine.Booth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>Opens the day scene with a chosen seed and saves in memory, and draws it at any screen size.</summary>
internal sealed class Rehearsal
{
    private static readonly (string Name, ScreenShape Shape)[] Screens =
    {
        ("cover", Shape(1080, 2520, 2.63f, ScreenLayout.Cover)),
        ("inner", Shape(2504, 2256, 2.63f, ScreenLayout.Inner)),
        ("half", Shape(2256, 2504, 2.63f, ScreenLayout.HalfOpen)),
        ("mac", Shape(2560, 1600, 1.86f, ScreenLayout.Mac)),
    };

    public MemoryStorage Storage { get; private set; } = new MemoryStorage();

    public DayScene Day { get; private set; } = null!;

    /// <summary>The folder for frames, or null when nobody asked for them.</summary>
    public static string? FrameFolder => Environment.GetEnvironmentVariable("HALT_FRAMES") is { Length: > 0 } folder ? folder : null;

    /// <param name="isFirstRun">Whether nobody has ever played on this device.</param>
    public IEnumerator Open(ulong seed, bool isFirstRun = false)
    {
        Storage = new MemoryStorage();
        if (!isFirstRun)
        {
            RunKeeper.MarkAsPlayed(Storage);
        }

        DayScene.SeedForTests = seed;
        yield return Reopen();
    }

    /// <summary>Loads the scene again from what was saved, as after a kill.</summary>
    public IEnumerator Reopen()
    {
        DayScene.StorageForTests = Storage;
        yield return SceneManager.LoadSceneAsync("Day");
        yield return null;
        Day = UnityEngine.Object.FindAnyObjectByType<DayScene>();
        Assert.That(Day, Is.Not.Null);
    }

    public static ScreenShape ShapeOf(ScreenLayout layout) => Screens[(int)layout].Shape;

    /// <summary>Lays the panels out for this screen and hands them over. Call <see cref="EndFilm"/> afterwards.</summary>
    public IEnumerator LayOut(ScreenLayout layout)
    {
        ScreenShape shape = ShapeOf(layout);
        if (_filmFlat == null || _filmFlat.width != shape.Width)
        {
            _filmFlat = new RenderTexture(shape.Width, shape.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _filmRoom = new RenderTexture(64, 64, 24);
            Day.GetComponent<UIDocument>().panelSettings.targetTexture = _filmFlat;
            Day.Camera.targetTexture = _filmRoom;
        }

        Day.Pretend(shape);
        yield return null;
        yield return null;
        yield return null;
    }

    /// <summary>One picture for each of the four layouts, or nothing without a folder.</summary>
    public IEnumerator Frames(string name, params ScreenLayout[] only)
    {
        if (FrameFolder is not { } folder)
        {
            yield break;
        }

        foreach ((string screen, ScreenShape shape) in Screens)
        {
            if (only.Length > 0 && Array.IndexOf(only, shape.Layout) < 0)
            {
                continue;
            }

            yield return Draw(shape, Path.Combine(folder, name + "-" + screen + ".png"));
        }
    }

    private RenderTexture? _filmFlat;
    private RenderTexture? _filmRoom;
    private string _filmName = "";
    private int _filmed;

    /// <summary>From now on the scene draws for a closed phone at a third of its size, 15 pictures a second.</summary>
    /// <param name="scale">1 for the usual size. A film for people to look at can be larger.</param>
    /// <param name="isSmooth">Twice as many pictures a second.</param>
    public void StartFilm(string name, float scale = 1f, bool isSmooth = false)
    {
        _filmName = name;
        _filmed = 0;
        ScreenShape shape = Shape(Mathf.RoundToInt(432 * scale), Mathf.RoundToInt(1008 * scale), 1.052f * scale, ScreenLayout.Cover);
        _filmFlat = new RenderTexture(shape.Width, shape.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        _filmRoom = Room(shape);
        PanelSettings panel = Day.GetComponent<UIDocument>().panelSettings;
        panel.targetTexture = _filmFlat;
        panel.clearColor = true;
        panel.colorClearValue = Color.clear;
        Day.Camera.targetTexture = _filmRoom;
        Day.Pretend(shape);
        Time.captureDeltaTime = isSmooth ? 1f / 120f : 1f / 60f;
    }

    public IEnumerator Film(int pictures)
    {
        for (int i = 0; i < pictures; i++)
        {
            for (int frame = 0; frame < 4; frame++)
            {
                yield return null;
            }

            Save(_filmRoom!, _filmFlat!, Path.Combine(FrameFolder!, _filmName + "-" + _filmed.ToString("000") + ".png"));
            _filmed++;
        }
    }

    public void EndFilm()
    {
        Time.captureDeltaTime = 0f;
        Day.GetComponent<UIDocument>().panelSettings.targetTexture = null;
        Day.Camera.targetTexture = null;
        Day.Pretend(null);
        _filmFlat?.Release();
        _filmRoom?.Release();
        _filmFlat = null;
        _filmRoom = null;
    }

    /// <summary>How bright the booth is around some of its places, in linear light and without the panels.</summary>
    public IEnumerator Measure(IDictionary<string, float> found, params (string Name, Vector3 Place)[] places)
    {
        const int Around = 14;
        ScreenShape shape = ShapeOf(ScreenLayout.Inner);
        RenderTexture room = Room(shape);

        // The panels have to be as large as the picture, because the camera follows the hole between them.
        yield return LayOut(ScreenLayout.Inner);
        Day.Camera.targetTexture = room;
        yield return null;
        Day.FinishMotion();
        yield return null;
        Color32[] pixels = Read(room);
        foreach ((string name, Vector3 place) in places)
        {
            Vector3 at = Day.Camera.WorldToScreenPoint(Day.Booth.transform.TransformPoint(place));
            float sum = 0f;
            for (int x = -Around; x < Around; x++)
            {
                for (int y = -Around; y < Around; y++)
                {
                    sum += ((Color)pixels[Mathf.Clamp((int)at.x + x, 0, shape.Width - 1) + (Mathf.Clamp((int)at.y + y, 0, shape.Height - 1) * shape.Width)]).linear.grayscale;
                }
            }

            found[name] = sum / (4 * Around * Around);
        }

        EndFilm();
        room.Release();
    }

    /// <summary>
    /// As bright as the real screen's own buffer. Unity draws with the format of the texture it is given, and
    /// one of 8 bits cuts everything off at white before the glow is worked out. No frame would show a glare.
    /// </summary>
    private static RenderTexture Room(ScreenShape shape)
    {
        var room = new RenderTexture(shape.Width, shape.Height, 24, RenderTextureFormat.RGB111110Float);
        Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsHDRFormat(room.graphicsFormat), "a room of 8 bits hides every glare");
        return room;
    }

    private static ScreenShape Shape(int width, int height, float scale, ScreenLayout layout) =>
        new ScreenShape(width, height, scale, layout, new Rect(0f, 0f, width, height));

    private IEnumerator Draw(ScreenShape shape, string file)
    {
        PanelSettings panel = Day.GetComponent<UIDocument>().panelSettings;
        var flat = new RenderTexture(shape.Width, shape.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture room = Room(shape);
        panel.targetTexture = flat;
        panel.clearColor = true;
        panel.colorClearValue = Color.clear;
        Day.Camera.targetTexture = room;
        Day.Pretend(shape);
        for (int i = 0; i < 4; i++)
        {
            yield return null;
        }

        Day.FinishMotion();
        yield return null;
        Save(room, flat, file);
        panel.targetTexture = null;
        Day.Camera.targetTexture = null;
        Day.Pretend(null);
        flat.Release();
        room.Release();
    }

    private static void Save(RenderTexture room, RenderTexture flat, string file)
    {
        Color32[] under = Read(room);
        Color32[] over = Read(flat);
        for (int i = 0; i < under.Length; i++)
        {
            int through = 255 - over[i].a;
            under[i] = new Color32(
                Mix(over[i].r, under[i].r, through), Mix(over[i].g, under[i].g, through), Mix(over[i].b, under[i].b, through), 255);
        }

        var image = new Texture2D(room.width, room.height, TextureFormat.RGB24, false);
        image.SetPixels32(under);
        File.WriteAllBytes(file, image.EncodeToPNG());
        UnityEngine.Object.Destroy(image);
    }

    private static byte Mix(int over, int under, int through) => (byte)Mathf.Min(255, over + (under * through / 255));

    private static Color32[] Read(RenderTexture source)
    {
        RenderTexture asSeen = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(source, asSeen);
        RenderTexture.active = asSeen;
        var image = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        Color32[] pixels = image.GetPixels32();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(asSeen);
        UnityEngine.Object.Destroy(image);
        return pixels;
    }
}

/// <summary>Saves that live as long as the test.</summary>
internal sealed class MemoryStorage : ISaveStorage
{
    private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();

    public byte[]? Read(string name) => _files.TryGetValue(name, out byte[]? file) ? file : null;

    public void Write(string name, byte[] data) => _files[name] = data;

    /// <summary>Turns a save into one of the next format, with a checksum that fits.</summary>
    public byte[] MakeNewer(string name)
    {
        var old = new StateReader(_files[name]);
        byte[] magic = old.ReadRaw(4);
        int version = old.ReadUShort() + 1;
        old.ReadULong();
        byte[] tail = old.ReadRaw(old.Remaining);
        var signed = new StateWriter();
        signed.WriteUShort((ushort)version);
        signed.WriteRaw(tail);
        var file = new StateWriter();
        file.WriteRaw(magic);
        file.WriteUShort((ushort)version);
        file.WriteULong(Hash64.Of(signed.ToArray()));
        file.WriteRaw(tail);
        _files[name] = file.ToArray();
        return _files[name];
    }
}
