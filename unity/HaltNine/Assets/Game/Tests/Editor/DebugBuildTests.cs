#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;

/// <summary>Compiles the scripts as a build does and looks for the debug tools in them.</summary>
public sealed class DebugBuildTests
{
    private static readonly string[] Marks =
    {
        "Halt.Core.Debugging", "StartDebugging", "PassengerTruth", "IsDebugRun", "DebugConsole", "CopyForDebugging", "ShowOpenRun", "DebugTools",
    };

    [Test]
    public void TheRealGameHasNoDebugTools() => Assert.That(Found(), Is.Empty);

    [Test]
    public void ATestBuildHasAllOfThem() => Assert.That(Found("HALT_DEBUG"), Is.EquivalentTo(Marks.Append("Halt.Debugging.dll").Append("HaltNine.Debugging.dll")));

    private static string[] Found(params string[] defines)
    {
        string folder = Path.Combine("Temp", "Debug" + defines.Length);
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }

        Directory.CreateDirectory(folder);
        PlayerBuildInterface.CompilePlayerScripts(
            new ScriptCompilationSettings { target = BuildTarget.StandaloneOSX, group = BuildTargetGroup.Standalone, extraScriptingDefines = defines }, folder);
        string[] files = Directory.GetFiles(folder, "Halt*.dll");
        Assert.That(files.Select(Path.GetFileName), Does.Contain("HaltNine.Booth.dll").And.Contain("Halt.Core.dll"));
        byte[][] code = files.Select(File.ReadAllBytes).ToArray();
        return Marks.Where(mark => code.Any(file => file.AsSpan().IndexOf(Encoding.UTF8.GetBytes(mark)) >= 0))
            .Concat(files.Select(file => Path.GetFileName(file)!).Where(name => name.EndsWith("Debugging.dll", StringComparison.Ordinal))).ToArray();
    }
}
