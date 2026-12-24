#nullable enable
using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;

/// <summary>Compiles the scripts as a build does and looks for the mute in them.</summary>
public sealed class QuietBuildTests
{
    private const string Mute = "MuteWhileWorking";

    [Test]
    public void TheRealGameKeepsItsSound() => Assert.That(HasMute(), Is.False);

    [Test]
    public void TheGameThatPlaysItselfIsMuted() => Assert.That(HasMute("HALT_SELF_PLAY"), Is.True);

    private static bool HasMute(params string[] defines)
    {
        string folder = Path.Combine("Temp", "Quiet" + defines.Length);
        Directory.CreateDirectory(folder);
        var settings = new ScriptCompilationSettings
        {
            target = BuildTarget.StandaloneOSX,
            group = BuildTargetGroup.Standalone,
            extraScriptingDefines = defines,
        };
        PlayerBuildInterface.CompilePlayerScripts(settings, folder);

        // The names of methods stand in the file as plain text.
        byte[] booth = File.ReadAllBytes(Path.Combine(folder, "HaltNine.Booth.dll"));
        Assert.That(booth.AsSpan().IndexOf(Encoding.UTF8.GetBytes("BoothSet")), Is.GreaterThan(0), "This is not the booth.");
        return booth.AsSpan().IndexOf(Encoding.UTF8.GetBytes(Mute)) >= 0;
    }
}
