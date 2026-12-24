# Halt Nine

A voxel roguelike about running the last customs stop before the safe zone.
For Android foldables and macOS on Apple silicon, built with Unity 6000.7.1f1.

| Folder | What is in it |
|---|---|
| `core` | All game rules in plain C#. Builds, tests and plays without Unity |
| `content` | Seals, rules, materials and text as JSON |
| `assets-src` | Python recipes that generate every model |
| `unity/HaltNine` | Presentation: rendering, UI, audio, input |
| `tools` | Validators and build scripts |
| `docs` | The master spec, decisions, briefs and gate reports |

Start with `CLAUDE.md` for the working rules and `docs/MASTER.md` for the full spec.

## Quick start

```
dotnet test core/HaltNine.sln
dotnet run --project core/Halt.Cli -- play --seed 9
```

Needs the .NET 10 SDK. Nothing in `core` needs Unity.

No licence has been chosen for this repository yet, so no reuse rights are granted.
