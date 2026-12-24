# W3, Phase 1: voxels you can open

Model and effort: Opus 5.6, High.

**Goal.** Cutting into a bag and looking through it with the X-ray feel instant and always show the same voxels the rules use.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, the voxel part of `docs/CORE.md`, decisions 10, 18, 24 and 27, `docs/PHYSICS.md`, Master sections 13, 14, 15 and 17.

**You may touch.** `core/src/Halt.Core/Voxels`, `unity/HaltNine/Packages/com.haltnine.voxel`, your own test files. In part B also the render pipeline settings and quality levels.

**You must not touch.** The rest of `/core`, `/content`, `/assets-src`, the desk and Board scenes.

## Part A: in the cloud

1. **`Cutter`**, first, because W1 waits for it. `Cut(volume, face, u, v)` removes a 16 x 16 patch from one of the six faces, straight in, until it has spent a fixed amount of hardness or reached open space behind the first wall. It returns the removed box or boxes, so the state can store the cut and repeat it exactly. The same call on the same volume always does the same thing.
2. **`SurfaceView`**: for one face, the first solid voxel each straight ray hits, with its depth. W1 uses it to decide what can be seen, W4 to turn a tap into a place on the bag.
3. **Meshing in chunks.** `GreedyMesher` for one box of a volume, with corner shading that is right across chunk edges. A cut remeshes only the chunks it touches. A test proves that all chunks together cover the same faces with the same shading as one whole mesh.
4. **Speed.** Measure building a plate, weighing and meshing for 128 x 64 x 96. Improve what is slow without unsafe code in the core. Report before and after.

Send 1 and 2 as the first pull request, 3 and 4 as the second.

Added on 2026-12-24 for physics: `MassMoment`, `Balance` and `Lean` in the core as in `docs/PHYSICS.md` 5.1, and splitting a volume into a few boxes for colliders in the Meshing assembly.

## Part B: on the Mac

Read sections 1 to 5 of `docs/PHYSICS.md` and decisions 33 to 38 first. Nobody has compiled the project in Unity since the chunked mesher, the Board and the rigs went in, so make that and the existing Unity tests your first step.

5. **Two things the phone showed.** The APK asks for the `INTERNET` permission although the game never goes online. Find out what adds it, take it out, and check the built APK with `aapt2 dump permissions`. And the back of the suitcase is nearly black (`docs/gates/gate-0-frames/phone-outer-back.png`): give the scene enough cold fill that every side can be read.
6. **Light for the desk:** one warm lamp, cold fill, soft fog, bloom only on lamps and the Board. The oxblood suitcase looks orange today. Colours under the lamp should still read as the colours in the material table. Presets for Phone Battery, Phone Pretty, Mac and Mac Showcase.
7. **Fast meshing** on worker threads with Burst and the Mesh API's native data. An Edit Mode test compares its result with the plain mesher.
8. **Bodies with real weight.** `VoxelBody` makes a `Rigidbody` from a volume: at most 12 box colliders for a bag, 4 for an item, 1 for a cut piece. Mass, centre and inertia come from a `MassMoment`, never from the colliders. No `MeshCollider` on anything that moves. Things in a hiding place are not bodies until they are out of the bag, because the boxes cover up to 60 percent of the thin places there.
9. **The step loop.** `SimulationMode.Script`, a fixed step of 1/60 s, at most 2 steps in a frame, and none at all while everything sleeps. Check that `Rigidbody.interpolation` still smooths motion this way at 120 Hz. If it does not, follow 3.2 of the physics file and say so.
10. **Showing a cut:** the hole appears in the frame after the tap. The removed boxes break into pieces in the right materials, which fall, scatter and come to rest on the desk. The pool holds 24, 48, 128 and 256 pieces for the four presets.
11. **Showing the X-ray.** Turn `XRayPlate` into a texture on a glowing glass plate, with a colour ramp from pale to deep teal and hot amber for dense things. The slider picks the slices. The shader may colour, glow and grain, but never adds or hides a shape.
12. **Showing rigs.** Build a rig from `GameContent.Rigs` as a tree of objects that turn around their pivots, with the limits at hand for whoever moves them. One test scene with a passenger and the lever is enough.
13. **Pieces that last** (from the review of pull request 41).
    - A saved piece keeps its own box of voxels next to its pose, not a number that depends on how `PieceSplitter` broke the cut that day. Poses are relative to the desk, because the screens lay it out differently. `PiecePool.Lay` gets a test that saves, loads and compares.
    - Six cuts on one bag make 65 to 75 pieces, and the pool holds 48. Raise it to 80, and measure that. Clear the pool when the passenger leaves.
    - Pieces wake up when the thing they lie on changes or moves: a hole opens, the front swings down, the bag leaves. The time after which a piece is stopped counts from the last time it woke up, and it never stops one in the air.
    - There is only ever one `StepLoop`. Say so in `docs/PHYSICS.md` and complain in the log when a second one appears.

Send 5 to 7 as the first pull request, 8 to 10 as the second, 11 to 13 as the third. Load `unity:using-unity` and follow `unity-cli` first. The guide `fix-3d-physics-collisions` lists the manual pages for physics. Close the Editor when you stop, because another thread needs the memory.

**Acceptance**

- Cutting, seeing, balance and chunk tests run in `dotnet test core/HaltNine.sln`.
- Unity tests: a `VoxelBody` has the mass and centre of its `MassMoment`, and no physics step runs while the desk is still.
- Frames of a closed bag from all sides, the open bag, a cut bag with its pieces at rest, and the plate at three slices, in the phone's inner size and the Mac size. A short recording of pieces falling.
- Measured frame times on the Mac, labelled as such, with and without 48 falling pieces. Anything about the phone says "not measured" until it was.
- No default Unity look anywhere.
