# The look pass, Phase 1

**Goal.** Put a picture of the running game next to a hero frame, and the first thing you notice is how alike they are.

The target is `assets-src/hero/frames`, booth and plate, approved by the owner (decision 84). The owner asked for something spectacular, with everything Blender can give and as much as fits from the asset packs. Quality comes before speed.

**Read first.** `CLAUDE.md`, `assets-src/hero/README.md`, decisions 45, 46, 57, 60, 61, 73, 81 and 84 to 87, Master 13 and 15.

## Rules for everyone here

- The picture never tells more or less than the rules know. No glow, sound or effect may point at a smuggler, a hidden thing or a false paper.
- Until the bag was weighed, everything it does comes from the catalogue model of an ordinary bag: the dust where it lands, its thump, sag, bounce, shadow and the light on it. Never from what is really packed in it. A heavy bag that throws more dust would give a smuggler away for free.
- Colour stays rare. Warm and handmade first, unease only at the edges, never horror.
- Every effect has a quality level: Phone Battery may drop it, and reduced motion and no-flash are respected.
- Budgets are those of Master 15. Mac numbers are named as Mac numbers. The phone stays unmeasured until the owner opens a build there, so expensive things get a switch.
- Every step comes with a picture of the running game beside the hero frame, same shot, same size.
- One draft pull request per numbered step.

## Who does what

| Part | Thread | Model and effort | Owns |
|---|---|---|---|
| A. Room and light in the scene | W4, Mac | Opus 5.6, High | `unity/HaltNine/Assets/Game`, `Assets/Settings`, and in the voxel package `Look`, `Runtime/Look`, `Editor/LookAssets.cs` and `XRayGlass.shader` |
| B. Baked light and moving air from Blender | Hero frames thread, cloud | Opus 5.6, High | `assets-src/hero`, new `assets-src/light` and `assets-src/film`, new package `com.haltnine.film` |
| C. The room's real models | W6, cloud | Opus 5.6, Medium | `assets-src/recipes`, `assets-src/people`, `content/models`, `content/materials` |
| D. Voxel surface: worn edges, material detail | W3, code in the cloud or on the Mac | Opus 5.6, High | The rest of `com.haltnine.voxel`: meshing, `VoxelLit.shader` and the reader for the baked light |
| E. Packs | W10 lists them, W4 uses them | Sonnet 5.6, Low for the list | `docs/PACKS.md` |

`docs/ASSET-LICENSES.md` gets rows from several threads. Only add at the end, and never sort it.

Only one thread has the Editor open. W4 has it by default. D and E get it when W4 is between two steps, and the coordinator passes it on.

### A. Room and light (W4)

1. **Light.** The room goes dark and one warm pool under the desk lamp carries the picture. A cold fill comes from the window. The Board is dimmer than the lamp. The face at the window and every paper stay easy to read. Bloom starts only above full white. Shadows are soft.
2. **The Board** loses its shine: dark blue, thin dull lines. Digits stay (decision 86).
3. **The room** takes the models of part C as they land, and the light volume and films of part B.
4. **The plate** looks like the second frame: the cabinet fills the picture, the glass glows onto the desk, the colours stay those of density (decision 73).
5. **Camera.** Soft depth of field only where nothing has to be read, a slow drift of a millimetre or two at rest, off with reduced motion.
6. **Panels.** On the Mac and the open phone the panels leave large empty areas. Give them the feel of paper, wood and enamel from the same room, without making a word harder to read.

### B. Baked light and moving air (hero frames thread)

1. **Baked light.** Blender's path tracer knows how light bounces in this room, and the phone does not. Bake it from our own voxel models into data the game can read. Try two ways small before you choose: a coarse 3D grid of light that also works for things that move, and light maps for the walls and the desk. Keep the lamp and the window apart in the data, because the lamp swings and surges. Write the format down first, with a tiny example file, so that W3 can build the shader for it.
2. **Films.** Short loops simulated or rendered in Blender and packed into sheets: steam from the kettle, dust in the lamp light, snow outside the window, breath on the glass, dust where a bag lands and where a stamp hits, splinters and lint for a cut. Pixels are blocky enough to belong to a voxel world.
3. **Compare.** A script that renders the hero shot with the current game models, so that everyone can see which gaps are models and which are light.

Everything is a Python recipe that makes the same file again, with a `--check` like `build.py` has.

### C. The room's models (W6)

Turn the stand-ins of the pictures into real recipes and materials: painted boards, picture rail, blotter, Board frame in dull dark blue, trodden snow, frost for the closed panes, the lit coach and the platform lamp outside. Papers get a bigger, richer drawing with a photograph field and a seal field that the scene can fill from the facts. Passengers get more shape: shoulders, collars, scarves, sleeves and hands, without anything that hints at guilt or at who somebody is in real life. New materials get real density and hardness, because the rules read the same table. Each pull request says how many cases the solver settled.

Frost and snow stay off the open half of the window (decision 79). Hats and marks have to be easy to read.

### D. Voxel surface (W3)

1. Edges that stick out go halfway to the light tone, as in the frames. Corners stay dark. Say what it costs in triangles, and keep a cut as fast as it is now or faster.
2. Very fine surface detail by material: wood grain, cloth weave, brushed metal, paper fibre. It is quiet, sits on the voxel grid and never looks like a hidden object.
3. The shader reads the light data of part B, with today's light as the answer when there is none.

### E. Packs

1. W10 lists every pack that the owner already has: name, what is in it, licence, size, and whether it works with URP on 6000.7. Nothing is bought, claimed or accepted. The list goes to `docs/PACKS.md` without account names or order numbers.
2. W4 names the slots: `effect.dust`, `effect.stamp`, `surface.wood` and so on. A slot asset in `Assets/Packs/Resources` maps them to pack files. When it is missing, the game uses our own answer, and the build prints which slots are empty.
3. The owner said yes to every pack they already have that fits (decision 88). Read each pack's own licence before you import it. If it has none, or forbids this use, leave the pack out and tell the Lead. New packs, purchases and accepting terms stay with the owner.
4. A texture or shader from a pack never makes a bag, a paper, a person or their material look like something else than it is (pillar 4).
5. Each pack in use has a row in `docs/ASSET-LICENSES.md`.

## Phase 1 is polished when

- Booth and plate stand beside their hero frames, scored on the closed phone. The Reviewer scores them with the visual scorecard: no row is below 3, the lighting of both is 4 (decision 124), and the only large gaps left are those of decision 86.
- The fixes in `docs/briefs/FUN-phase1.md` are in, with the three from the last two players. No further round of players is needed for that (decision 122).
- A fresh Claude thread that knows nothing about the game plays in the terminal without help, and its three worst moments of confusion are fixed. That is no person and no phone, and we say so.
- The Fable ticket after Phase 1 (Master 19) is answered: is the loop fun, and what is the one change that matters most. That change is made.
- No review finding of medium or higher is open. Open means neither fixed nor answered by a decision.
- All tests and the self-playing Mac build pass on the final commit.
- What nobody measured is written down, above all the phone. Gate 1 of the spec, the owner playing a day on the phone and wanting a second one, is still owed (decision 85).
