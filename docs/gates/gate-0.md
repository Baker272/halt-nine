# Gate 0: a suitcase on both devices

Status: measured on the Mac and on the Fold, both screens.

## Five things to try

1. Open Halt Nine on the outer screen.
2. Read the plate. `SAME RUN` and `SAVES` should both say `YES`.
3. Watch `FPS` and `LOW` for a minute. The target is 60.
4. Unfold the phone. The time must keep counting and not return to 00:00.
5. Swipe the app away, open it again, and check the plate still says `YES` twice.

## Measured

| What | Mac (M2, windowed 1280 x 800) | Fold, outer screen | Fold, inner screen |
|---|---|---|---|
| FPS / LOW | 59 / 59 at 24 seconds | 60 / 60 at 2 minutes 20 | 60 / 60 at 3 minutes 29 |
| SAME RUN, SAVES | YES, YES | YES, YES | YES, YES |

Fold and unfold: no restart. The owner watched the time keep counting, and the phone's log showed one process start and the same process afterwards. `LOW` read 13 on that run, so folding costs a short stall.

Kill and reopen: the process was killed in the background and started again cleanly with both checks `YES`. This build keeps no game state, so resuming where you left off is **not tested**.

The Mac build is a release Mono player. The phone build is a signed IL2CPP APK, version code 1. Edit Mode and Play Mode tests pass. These runs are minutes long, so the 20 minute heat test is not done.

## Visual score (from Editor frames; `phone-*.png` in `gate-0-frames` are from the Fold)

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

- The APK asks for the `INTERNET` permission. The game makes no network calls, so this should be removed.
- One side of the suitcase renders nearly black on the phone at some angles (`phone-outer-back.png`).
- Folding drops the frame rate for a moment.
- Resume after a kill, the half open posture and the heat test are not tested.
- The framing leaves a lot of empty space on the outer screen.
