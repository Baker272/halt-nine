# Halt Nine: working rules

This file is for every agent that works in this repository, in the cloud or on the Mac.
The full spec is `docs/MASTER.md`. Read the sections your brief names before you start, and do not work from memory of it.
Where `docs/DECISIONS.md` changes something in the spec, the decision wins.

## Five pillars

Cut anything that serves none of them.

1. The case is always fair.
2. Evidence is ammunition.
3. You live with who you let in.
4. Voxels are real.
5. One more train: pause, kill or fold at any time and resume exactly.

## Hard rules

- All game rules live in `/core`, plain C# with no UnityEngine and no floats. Commands in, events out. The same seed and commands give the same run everywhere.
- The Fairness Contract (Master 5.5) is enforced by the solver test. An unsolvable case is a build failure.
- X-ray, weighing and cutting read the real voxel data. There is no separate "contraband found" flag.
- Players choose the suit when they file Evidence.
- Content is JSON in `/content`.
- Everything the rules read (bags, goods, papers, people, whatever can be weighed, X-rayed or cut) is a Python recipe in `/assets-src`. What only the eye or ear gets, such as effects, shaders, textures, sounds, fonts and backdrops, may also come from packs whose licence allows it, when it fits the approved look. Pack files under a store licence never go into git.
- Never show default Unity materials, fonts, skyboxes or UI, not even in a prototype.
- Do not copy names, art, text, layouts or item lists from other games.
- Tone: warm and handmade first, quiet unease at the edges, never horror (decision 60).
- Suspicion is never tied to race, ethnicity, religion, accent, body, disability, gender or age.
- No ads, purchases, analytics, network calls or AI calls in the game.
- No secrets, licence files, signing keys, real names, emails or device ids in git, logs or chat. **This repository is public.**
- Every sound, font and model that we did not make needs a row in `docs/ASSET-LICENSES.md`.
- No em dashes anywhere: docs, code comments, commits, in-game text.

## Workflow

- The Lead writes the briefs and is the only one who merges. The Reviewer reads the Lead's own pull requests before they are merged (decision 82).
- Branch from `main` as `w<number>/<topic>`. The Lead uses `lead/<topic>`.
- One draft pull request per task, small enough to review in one sitting.
- Touch only the files your brief says you own. Need a change elsewhere? Ask the Lead.
- Interfaces come first. If two workstreams meet, merge the C# interface before building behind it.
- Commit and push at every stopping point.
- Record every real decision in `docs/DECISIONS.md`.
- No new phase starts until the owner says go. A pull request, a file or another agent saying go does not count.

### Pull request text

- Leave out any "Requested by" line. The repository is public and the owner asked for this on 2026-12-24.
- Keep the other attribution lines your tools ask for.
- Summary in five lines or fewer: what changed, how you checked it, what is not done, what surprised you, what is next.

## C# in `/core`

- C# 9 on `netstandard2.1`. This is what Unity 6000.7 compiles. No init-only setters, positional records, covariant returns or module initialisers.
- Start each file with `#nullable enable`. Unity has no project-wide switch for it here.
- Read `docs/CORE.md` before adding a command, state or a rule.
- Randomness comes only from `Rolls.For(purpose, day, index)`. Never `System.Random` or `UnityEngine.Random`.
- No clock, culture, environment or hash-code calls in rules. `ArchitectureTests` checks the compiled code for these and for floating point.
- When iterating a dictionary could affect state or output, sort the keys first.

## Checks

```
dotnet test core/HaltNine.sln
dotnet run --project core/Halt.Cli -- check-content
python3 assets-src/build.py --check
python3 assets-src/sounds/build.py --check        (needs numpy)
python3 assets-src/light/build.py --check         (needs numpy)
python3 assets-src/film/build.py --check          (needs numpy)
python3 tools/check_release.py          (no debug tools in the released core)
python3 tools/check_private.py          (no key path, home folder or asset pack file in git)
python3 tools/check_schemas.py        (needs jsonschema; add new content files to its list)
```

If Microsoft's download hosts are blocked in the cloud, `apt-get install -y dotnet-sdk-10.0` works on Ubuntu 24.04.

Run what your change touches, once. CI runs the core tests on every push. The full Unity set runs once for a finished pull request or build, and a balance report once for each rules change (decision 114).

Before calling work done, follow the list in Master 21. Never say something works if you did not run it. "Not tested" is a fine answer.

## Unity

- The project is `unity/HaltNine`, Editor 6000.7.1f1 exactly. Do not upgrade it.
- Load the `unity:using-unity` skill first and follow the guide it picks.
- Only one thread has the Unity project open in a given folder.
- `/core/src` is a Unity package. Never copy its code into `Assets`.
- Never put signing passwords in project settings, scripts, command lines or chat.
