# W4, Phase 1: the desk and the Board you can touch

Model and effort: Opus 5.6, Medium. High for the first look pass.

**Goal.** Someone who has never seen the game plays one whole day on the phone without help, and the stamp feels good enough to do twice.

**Start when** W10 and W3 part B have merged and the first pull requests of W1 and W2 are in. You need the Mac and the only open Editor.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, `docs/CORE.md`, `docs/PHYSICS.md` sections 1 to 5, decisions 33 to 38, Master sections 1, 3, 5, 6, 12, 13, 15 and 16. Load `unity:using-unity`, then follow `craft-game-floors`, `ui` and `unity-cli`.

**You may touch.** `unity/HaltNine/Assets/Game`, `content/strings/en/interface.json` (labels and buttons only), `docs/ASSET-LICENSES.md`.

**You must not touch.** `/core`, `/assets-src`, `com.haltnine.voxel`. If the Observation lacks something you need, ask W1 or W2.

## How the view works

- One booth scene. The desk and the Board are both in it, and only the camera moves. No loading between phases.
- The view is drawn from the Observation alone. Events only animate the step from the old one to the new one. At any moment you may skip all animation and redraw, and it must look the same.
- Save after every accepted command and when the app loses focus. Opening the app goes back to the exact same spot.
- Every thing on screen is one of three kinds (`docs/PHYSICS.md` 2). The bag, items, flaps and stamps always end where the Observation says. Papers and cut pieces that were pushed around are saved with `SaveSlot.SaveViewData` once they lie still. What is in the air is never saved.
- Physics never tells the rules anything. Only what the player chose goes into a command. How heavy a bag feels in the hand uses what the player knows: a normal bag before weighing, the real weight and lean after.
- Every gesture also works as a tap or a hold that sends the same command.
- Turn a tap into a place on a bag only with `FaceFrame` and `SurfaceView`. The mesher names its axes differently on four of the six sides. Test a cut on every side.
- The bag's front that lies on the desk is still a part of the closed bag. Turn a tap on it back into the bag's own voxels before asking `BagView.CutAt`.
- Before the bag was weighed, its body gets the balance of an ordinary bag of that model, never its own. Otherwise the way it rocks gives the smuggler away for free. A Play Mode test compares a clean and a guilty bag of the same model.
- One place turns input into commands, for touch, mouse and keys.
- A passenger is a rig with the hat and the mark from the Observation put on its head, and the real bag in the hand, at its true size (decision 46). Take the hat and the mark from `rig.face`, where the parts are called like the ids without `hat.` and `scar.`, and hang them on the head with their joint and pivot. The bag's handle goes to (2, 0, 2) of the `luggage` part. The signs for suits, stamps and tools are in `assets-src/signs/png`, white on clear for tinting. The bag's front swings down around its lower edge when it opens (decision 45).
- Read "The desk in one minute" in `docs/CORE.md`. `BoardPractice.Start` begins right at the Board, which saves time while building that scene.
- Building the view of a bag takes a moment after each cut. Measure it on the phone and tell W1 if the hole does not appear in the next frame.
- Take every sentence about passengers, rules, results and tools from `GameText` in `Halt.Content` (W9). Until it has a text, use what it gives you, and never write one into the scene.
- Build scenes and prefabs from code, as `ProjectSetup` does, so that changes can be reviewed.

## What to build, in this order

1. **The whole day, plain but playable:** Dawn with the bulletin and three seals, four passengers, the Board, the end screen with what was missed on each case. All four layouts of Master 12.1 from the start, with nothing important on the hinge.
2. **The desk feels real.** The table in `docs/PHYSICS.md` 5.5 is the list. The bag lands with its weight and the lamp swings. The scale sinks and its needle settles, and a bubble shows the lean. The bag opens. Cut pieces scatter. The plate glows and the slider scrubs. Papers slide and stack. Two taps link two facts, with a thread between them. The stamp has wind-up, hit, ink and a shake that everything loose feels. After the stamp the screen shows what was right, what was missed and where.
   Build it from three parts: a landing spring that always ends at the exact pose within 1.2 seconds, small hand-written springs for everything that swings, and one place that sends shocks to the whole booth. Papers do not use Unity physics. An item packed against a wall may start slightly inside a collider, so lift it clear before it becomes a body, or Unity pushes it out with a jolt.
3. **The Board feels alive** (Master 6.6): a lever that resists, passes a notch and snaps back, flaps in a wave, 300 ms hesitation before a big pattern, the count-up following the step list, a tap always skips.
4. **Sound and touch.** Play the sounds W8 made (`com.haltnine.audio`), and add haptics on the phone.

## Rules that are easy to forget

- Touch targets of 48 dp or more, one-handed on the cover screen. Text scales to 200 percent.
- Suits differ by shape and texture as well as colour. Nothing is told by sound alone.
- The booth is a warm place, and the unease stays at its edges. Never horror (decision 60).
- Colour is rare (decision 57). Follow the approved hero frames for the Board, never large bright tiles. The lamp and the passenger get the eye first. If no frame is approved yet, build with dark flaps and small accents, and keep the colours in one place.
- Reduced motion and no-flash settings exist from the first pull request. Reduced motion replaces landings with a plain ease and switches shocks and swinging off.
- Every number can be tapped to show where it comes from.
- Fonts need a free licence that allows shipping them in an app, plus a row in the licence list.
- No tutorial pop-ups. The first passenger should teach by being simple.

**Acceptance**

- A full day on the Mac build and, with the owner's phone connected, on the phone. Say which of the two you really did.
- A recording or a row of frames for each step, in cover, inner, half-open and Mac sizes, scored with the visual scorecard.
- Killing the app in every phase, at every tool and while things are falling resumes in the same spot. Do this on the phone too, because Gate 0 could not test it yet.
- A Play Mode test shows that skipping every landing ends in the same poses as waiting.
- 20 minutes of play on the phone without a drop below 50 fps, if the owner has it connected.
- The time from a cut to the new picture of the bag on the phone, in an optimised build. The desk review could only measure it on a computer.
- The time that `StepLoop.SettleNow` takes with a full pool on the phone. If a skip stutters there, spread it over a few frames behind the ease.
- Main thread and GPU times from an optimised build against Master 15. Phone numbers only if measured there.
