# W4, Phase 1: the desk and the Board you can touch

Model and effort: Opus 5.6, Medium. High for the first look pass.

**Goal.** Someone who has never seen the game plays one whole day on the phone without help, and the stamp feels good enough to do twice.

**Start when** W10 and W3 part B have merged and the first pull requests of W1 and W2 are in. You need the Mac and the only open Editor.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, `docs/CORE.md`, Master sections 1, 3, 5, 6, 12, 13, 15 and 16. Load `unity:using-unity`, then follow `craft-game-floors`, `ui` and `unity-cli`.

**You may touch.** `unity/HaltNine/Assets/Game`, `content/strings/en.json`, `docs/ASSET-LICENSES.md`.

**You must not touch.** `/core`, `/assets-src`, `com.haltnine.voxel`. If the Observation lacks something you need, ask W1 or W2.

## How the view works

- One booth scene. The desk and the Board are both in it, and only the camera moves. No loading between phases.
- The view is drawn from the Observation alone. Events only animate the step from the old one to the new one. At any moment you may skip all animation and redraw, and it must look the same.
- Save after every accepted command and when the app loses focus. Opening the app goes back to the exact same spot.
- One place turns input into commands, for touch, mouse and keys.
- Build scenes and prefabs from code, as `ProjectSetup` does, so that changes can be reviewed.

## What to build, in this order

1. **The whole day, plain but playable:** Dawn with the bulletin and three seals, four passengers, the Board, the end screen with what was missed on each case. All four layouts of Master 12.1 from the start, with nothing important on the hinge.
2. **The desk feels real.** Papers have weight and slide. Two taps link two facts, with a thread between them. The bag opens. The plate glows and the slider scrubs. The stamp has wind-up, hit, ink and a tiny shake. After the stamp the screen shows what was right, what was missed and where.
3. **The Board feels alive** (Master 6.6): flaps in a wave, 300 ms hesitation before a big pattern, the count-up following the step list, a tap always skips.
4. **Sound and touch.** Placeholder sounds made by us or CC0 with a licence row, and haptics on the phone.

## Rules that are easy to forget

- Touch targets of 48 dp or more, one-handed on the cover screen. Text scales to 200 percent.
- Suits differ by shape and texture as well as colour. Nothing is told by sound alone.
- Reduced motion and no-flash settings exist from the first pull request.
- Every number can be tapped to show where it comes from.
- Fonts need a free licence that allows shipping them in an app, plus a row in the licence list.
- No tutorial pop-ups. The first passenger should teach by being simple.

**Acceptance**

- A full day on the Mac build and, with the owner's phone connected, on the phone. Say which of the two you really did.
- A recording or a row of frames for each step, in cover, inner, half-open and Mac sizes, scored with the visual scorecard.
- Killing the app in every phase and at every tool resumes in the same spot.
- Main thread and GPU times from an optimised build against Master 15. Phone numbers only if measured there.
