# W3, Phase 1: voxels you can open

Model and effort: Opus 5.6, High.

**Goal.** Cutting into a bag and looking through it with the X-ray feel instant and always show the same voxels the rules use.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, the voxel part of `docs/CORE.md`, decisions 10, 18, 24 and 27, Master sections 13, 14, 15 and 17.

**You may touch.** `core/src/Halt.Core/Voxels`, `unity/HaltNine/Packages/com.haltnine.voxel`, your own test files. In part B also the render pipeline settings and quality levels.

**You must not touch.** The rest of `/core`, `/content`, `/assets-src`, the desk and Board scenes.

## Part A: in the cloud

1. **`Cutter`**, first, because W1 waits for it. `Cut(volume, face, u, v)` removes a 16 x 16 patch from one of the six faces, straight in, until it has spent a fixed amount of hardness or reached open space behind the first wall. It returns the removed box or boxes, so the state can store the cut and repeat it exactly. The same call on the same volume always does the same thing.
2. **`SurfaceView`**: for one face, the first solid voxel each straight ray hits, with its depth. W1 uses it to decide what can be seen, W4 to turn a tap into a place on the bag.
3. **Meshing in chunks.** `GreedyMesher` for one box of a volume, with corner shading that is right across chunk edges. A cut remeshes only the chunks it touches. A test proves that all chunks together cover the same faces with the same shading as one whole mesh.
4. **Speed.** Measure building a plate, weighing and meshing for 128 x 64 x 96. Improve what is slow without unsafe code in the core. Report before and after.

Send 1 and 2 as the first pull request, 3 and 4 as the second.

## Part B: on the Mac, after W10 has merged

5. **Fast meshing** on worker threads with Burst and the Mesh API's native data. An Edit Mode test compares its result with the plain mesher.
6. **Showing a cut:** the hole appears in the frame after the tap, with a short burst of small debris cubes in the right materials.
7. **Showing the X-ray.** Turn `XRayPlate` into a texture on a glowing glass plate, with a colour ramp from pale to deep teal and hot amber for dense things. The slider picks the slices. The shader may colour, glow and grain, but never adds or hides a shape.
8. **Light for the desk:** one warm lamp, cold fill, soft fog, bloom only on lamps and the Board. Presets for Phone Battery, Phone Pretty, Mac and Mac Showcase.

Load `unity:using-unity` and follow `unity-cli` first. Close the Editor when you stop, because another thread needs the memory.

**Acceptance**

- Cutting, seeing and chunk tests run in `dotnet test core/HaltNine.sln`.
- Part B: frames of the open bag, a cut bag and the plate at three slices, taken in the phone's inner size and the Mac size. Measured frame times on the Mac, labelled as such. Anything about the phone says "not measured" until it was.
- No default Unity look anywhere.
