# Gate 0: a suitcase on both devices

Status: Mac done. The phone build waits for the owner's signing key.

## Five things to try

1. In Terminal, in the repo folder, run `tools/mac/make_signing_key.sh`. Back up the key file and the password.
2. Ask for the Android build, then install the APK on the Fold.
3. Read the plate. `SAME RUN` and `SAVES` should both say `YES`.
4. Watch `FPS` and `LOW` for a minute. The target is 60.
5. Fold and unfold. The time in the last line must keep counting and not return to 00:00.

## Measured

| What | Mac (M2, windowed 1280 x 800) | Fold |
|---|---|---|
| FPS / LOW | 60 / 59, read 22 seconds after start | not measured |
| SAME RUN, SAVES | YES, YES | not measured |

The Mac build is a release Mono player. Edit Mode test (replay check) and Play Mode test (stage runs without console errors) pass.

## Visual score (frames in `gate-0-frames`, rendered in the Editor, not on device)

The same scores apply to all three screen shapes.

| Axis | Score | Why |
|---|---|---|
| Palette | 4 | Content colours, night backdrop, no default assets |
| Style | 4 | Suitcase and plate are both voxels |
| Lighting | 3 | Warm lamp and cool sides, still fairly flat on the front face |
| Silhouette | 4 | Reads as a suitcase at a glance |
| Interface | 3 | Plate is readable and on palette |
| Feedback | not scored | Nothing to interact with yet |

## Broken or not done

- No signed APK yet. An unsigned trial build of this scene compiles for Android and was not run.
- The framing leaves a lot of empty space on the tall cover screen.
- The Mac window was checked at one size only.
