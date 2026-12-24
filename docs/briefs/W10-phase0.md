# W10: first phone and Mac builds

Model and effort: Sonnet 5.6, Low. After two failed attempts at the same problem, raise the effort one step. If that fails twice, tell the Lead.

**Goal.** A lit, turning voxel suitcase runs at 60 fps on the Fold and on the Mac, and folding the phone does not restart it.

**Read first.** `CLAUDE.md`, `docs/ENVIRONMENT.md`, Master sections 12.1, 15, 17.1, 18, 20 (Phase 0) and 22. Load `unity:using-unity` and follow `unity-cli`.

**Start from.** Branch `lead/unity-stage`. All scripts, the shader and the build tools are there. None of it has been compiled by Unity yet, so expect to fix small things.

**Your own `unity/HaltNine`.** Build on it. Make branch `w10/unity-project` from `lead/unity-stage`, then bring over only what the empty template project needs: `ProjectSettings/`, `Packages/manifest.json`, `Packages/packages-lock.json` and the render pipeline assets. Leave out the template's sample scene, readme and tutorial files. Do not overwrite any file that is already on the branch.

**Steps**

1. Add `"com.haltnine.core": "file:../../../core/src"` to the manifest. `com.haltnine.voxel` is already inside `Packages`, so it needs no line. Remove packages the game does not use, above all analytics, ads, purchasing, cloud and multiplayer.
2. Open the project. Fix compile errors until the console shows none. The core packages must compile unchanged. If they do not, stop and tell the Lead, because the cloud build should have caught it.
3. Run `Halt Nine > Set Up Project` (`HaltNine.Editor.ProjectSetup.Run`). It writes player settings and builds the scene from code.
4. Set the Android quality level to a mobile pipeline asset and the Mac to the desktop one. Both use Forward+, HDR on, the SRP Batcher on and Surface Cache Global Illumination off.
5. Enter Play mode. Check that the suitcase turns, brass looks like metal, corners are shaded, and the plate says `SAME RUN YES` and `SAVES YES`.
6. Take a frame at 1080 x 2520, 2504 x 2256 and 2560 x 1600. Score each with the visual scorecard in `craft-game-floors`. Fix the light in `ProjectSetup`, never by hand in the scene.
7. Add an Edit Mode test that asserts `Halt.Core.ReplayCheck.Passes()`.
8. Build the Mac app with `tools/mac/build_mac.sh`, launch it and read the plate.
9. The owner makes the signing key with `tools/mac/make_signing_key.sh` in their own terminal. Never run it for them, never ask for the password and never print it. Then build with `tools/mac/build_android.sh`. Until the key exists, stop at this step and say so.

**You may touch.** `unity/HaltNine/**` except the mesher, `tools/mac/**`, `docs/ENVIRONMENT.md`, `docs/gates/gate-0.md`.

**You must not touch.** `/core`, `/content`, `/assets-src`, and `Packages/com.haltnine.voxel/Runtime/Meshing`. Do not change the bundle id `com.haltnine.game` or the Editor version.

**Memory.** The Mac has 8 GB. Keep one Editor open at a time, and never close an Editor or project that is not yours.

**Commit** the `.meta` files under `unity/`. The ones under `/core` are ignored on purpose. `content.bytes` is made by the Editor and is ignored too.

**Acceptance**

- Zero console errors, and the Edit Mode test passes.
- The Mac app runs and its plate says YES twice. Report the FPS and LOW numbers it shows.
- A signed APK with version code 1 is in `/builds`, or the only thing missing is the owner's key.
- `docs/gates/gate-0.md` has the five things for the owner to try, the measured numbers, and what is broken. The phone's numbers stay "not measured" until the owner reads them off the plate.
- One draft pull request with the frames attached. Leave out any "Requested by" line. The Lead merges.

**What the plate means.** `SAME RUN` compares this device with the cloud. `SAVES` writes and reads a real save. `FPS` is the last second and `LOW` the slowest since start. The last line shows `FOLDED`, `OPEN` or `HALF` and the time since the app started. If folding makes that time jump back to 00:00, the app restarted and the gate fails.
