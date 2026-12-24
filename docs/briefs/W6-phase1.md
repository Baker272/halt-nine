# W6, Phase 1: things worth inspecting

Model and effort: Sonnet 5.6, Medium. Low for batches of small items. Step 4, the hero frames, is Opus 5.6, High, in its own thread.

**Goal.** Every object in the first playable day exists as a recipe, reads clearly at phone size, and looks like it belongs to the same handmade world.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, `content/README.md`, Master sections 3, 13, 14 and 24, and the contraband list in Appendix C. Study `assets-src/recipes/suitcase_oxblood.py`. It is the quality bar.

**You may touch.** `/assets-src`, `/content/models`, `/content/materials/voxels.json`, `docs/ASSET-LICENSES.md`.

**You must not touch.** `/core`, `/unity`, the rest of `/content`. Never change or reuse the id of a material that exists. Add new ones at the end.

**Interfaces.**

- Desk objects and luggage use 5 mm voxels. People use 25 mm.
- X is right, Y is up, Z is away from the viewer. An object stands on Y = 0 and faces low Z.
- A bag lists its `SPACES`: one or more `items` boxes and at least two `hiding` boxes. The game packs items into them, so a bag's recipe must be **empty**. Hiding boxes must be empty too.
- An item is a model without spaces, cut tight to its size with no empty border. It may be turned by quarter turns when packed.
- The rules find contraband by its material. Each class A or class B item is made mostly of a material of its own, with `contraband` set to `A` or `B` and a density that makes sense for it. Ordinary items never use those materials.
- The X-ray adds up density from front to back. Two items must not give the same X-ray outline by accident. A tin with something inside should look different from an empty one.

**Steps, one pull request each**

1. **Small first batch, needed by W1.** Empty the suitcase recipe. Add 6 ordinary items: folded shirt, book, tinned peaches, boots, shaving kit, loaf. Add 4 forbidden ones: `bottled_hush` (A), `service_pistol` (A), `unstamped_medicine` (B), `copper_wire` (B). Every forbidden item must fit in a hiding space of the suitcase in at least one turn.
2. **More to find.** Two more bags with their own hiding places (an instrument case and a doctor's bag). 10 more ordinary items. The rest of classes A and B except the station master's whistle and the Hollow mask.
3. **The booth and its people.** Lamp, scale, X-ray cabinet, five stamps and their pads, lever, tray, window frame, counter, clock, and the Board's frame and one flap. Six passengers, each built from 9 rigid parts (head, torso, hips, two arms, two legs, hat, luggage hand) with a pivot for each part in the metadata. Different silhouettes first, colours second. Parts that move are joined as rigs in `content/rigs` (schema `rig.schema.json`, signs of angles in `docs/CORE.md`).
   **Hats and marks.** The case decides which hat and which mark on the face a passenger has, and the passport check compares them (decision 46). So make the seven hats and five marks of `content/world/people.json` as models of their own that fit all six heads: `model.hat_flat_cap` and so on, `model.mark_chin` and so on, in 25 mm voxels, nothing for "none". Give all six heads the same crown and the same face size, so that one hat rig point works for all, and leave heads without a hat looking finished. The luggage part becomes an empty hand, since the real bag hangs there. While you are in there: the bundler's sack reaches below the soles.
   **Signs for the screen.** Six suit signs, five stamp signs and one sign for each desk tool, as 32 x 32 pictures from recipes, clear in one colour and at 24 dp. Suits differ by shape first.
4. **Three hero frames**, in a thread of their own as Blender renders, 2504 x 2256 and 1080 x 2520 each. The subjects are in Master 13. Use real models from the steps above.

**Look.** Clear outline, one strong idea per object, worn edges, two or three materials. No noise speckle pretending to be detail. No brands, no real symbols, and no lettering anyone could mistake for a real language's text. Nothing taken from another game. Do not give any passenger a look that ties suspicion to who they are. See the hard rules.

**Acceptance**

- `python3 assets-src/build.py --check`, `check-content` and `dotnet test core/HaltNine.sln` pass.
- `build.py` gives the same bytes on every run. Never use Python's `hash()`, sets in an order that matters, or `random` without a fixed seed.
- Each pull request has one contact sheet with every new model, plus an X-ray view of each item (density added up along Z), at a size that reads on a phone.
- You looked at each sheet yourself and say what you fixed after looking.
