"""Builds the core as the released game has it, and fails when a debug tool is still in it.

The released game must play the same runs, so this also lets it play the fixed run.
Unity has its own check, DebugBuildTests, because only the Editor can compile the scenes.
"""

import pathlib
import subprocess
import sys
import tempfile

ROOT = pathlib.Path(__file__).resolve().parent.parent
PROJECT = ROOT / "core" / "Halt.Cli" / "Halt.Cli.csproj"

# Names of classes stand in a compiled file as plain text.
MARKS = [b"Halt.Core.Debugging", b"StartDebugging", b"PassengerTruth", b"IsDebugRun", b"DebugConsole", b"DebugTerminal"]


def build(folder, *extra):
    subprocess.run(
        ["dotnet", "build", str(PROJECT), "--artifacts-path", folder, "-v", "quiet", "-nologo", *extra],
        check=True,
    )
    program = next(pathlib.Path(folder).glob("bin/Halt.Cli/**/halt.dll"))
    found = set()
    for file in program.parent.glob("*.dll"):
        code = file.read_bytes()
        found.update(mark.decode() for mark in MARKS if mark in code)
        if file.name == "Halt.Debugging.dll":
            found.add(file.name)
    return program, found


def main():
    with tempfile.TemporaryDirectory() as folder:
        _, in_tests = build(folder + "/tests")
        missing = [mark.decode() for mark in MARKS if mark.decode() not in in_tests]
        if missing:
            print("This check looks for names that no longer exist: " + ", ".join(missing))
            return 1

        program, in_release = build(folder + "/release", "-p:HaltDebug=false")
        if in_release:
            print("Debug tools in the released core: " + ", ".join(sorted(in_release)))
            return 1

        if subprocess.run(["dotnet", str(program), "replay-check"]).returncode != 0:
            return 1

    print("The released core has no debug tools and plays the same run.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
