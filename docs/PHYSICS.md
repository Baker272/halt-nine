# Physics

How physics works across the whole game, sorted by phase.

**Status.** This is a design. Nothing in it is built. Section 5 holds the interfaces Phase 1 needs now. Sections 6 to 9 are design only: the owner has not approved building Phase 2 or later, and every number in them is a start value. Where this file and `docs/DECISIONS.md` disagree, the decision wins.

**What was checked.** The lean formula in 5.1 was run on the real models in `content/models` with a throwaway script (table in 5.2). `SimulationMode.Script` and `Physics.Simulate` were read in the Unity 6000.7 manual. Everything else is unmeasured, and every performance figure is a target.

---

## 1. The idea in one page

The game has two kinds of physics, and they never mix.

| | Ledger physics | Stage physics |
|---|---|---|
| Lives in | `/core`, plain C# | Unity |
| Numbers | Whole numbers only | Floats |
| Decides | Facts, tells, state, saves | How things look, sound and feel on the way |
| Same on every device | Yes, exactly | No, and it does not need to be |
| Example | The bag carries 780 g more on its front edge than the papers explain | The bag thuds onto the scale and the lamp swings |

Ledger physics is what makes physics a clue. It is statics and counting, not a simulation with time steps: mass, balance, what slides when a bag is stood on end, how deep a boot sinks into snow. It reads the same voxel bytes as the X-ray and the scale, so it cannot lie (pillar 4).

Stage physics is what makes the booth feel like a place with weight in it. It is allowed to be wild, because it can never change an outcome.

### Three laws

1. **One way only.** Core tells the view what happened. The view never tells core anything except a command, and a command holds only whole numbers and ids the player chose. No float, position, speed or timing from Unity physics ever reaches a rule, a roll, a score or a save.
2. **If the eye can see it, the Observation holds it.** Any behaviour on screen that depends on something hidden is driven by a value in the Observation, which the solver bot can read too. The view never gets voxels, masses or positions that the player has not paid to see. A closed bag is drawn and simulated from what is known about it.
3. **No test of skill decides anything.** A gesture can be as physical as we like, but the command it sends is the same whether the gesture was clumsy or perfect, and every gesture has a tap or hold twin (Master 12.3). Real time never costs Pressure outside Live Boiler mode (Master 5.1).

These three keep every hard rule intact: same seed and commands give the same run, no floats in core, exact resume, fair cases, voxels as the only truth. Nothing in this file asks for a hard rule or a pillar to change.

### Measured against expected

Every physical tool at the desk works the same way, and this is what keeps it fair.

- **Measured** is a whole-number function of the real voxels.
- **Expected** is the same function, run on what the player can see: the catalogue model of the bag plus the catalogue models of the items in view, at their places.
- A **tell** is a difference between the two that is larger than an allowance printed in the rulebook.

For a clean bag both sides are the same sum over the same bytes, so they are equal to the last digit. A clean case can never trip a physical tell by accident (Contract point 4), and the solver uses the same function as the game (decision 24).

---

## 2. Bodies, saves and resume

Every object on screen is one of three kinds. This settles what a kill may lose (pillar 5).

| Kind | Examples | Where its place comes from | After a kill |
|---|---|---|---|
| **Ledger body** | The bag, packed items, flaps on the Board, a stamp mark, Evidence in its tray, coal in the heap | A pure function of the Observation | Exactly where the rules say |
| **Mess body** | Papers pushed around the desk, items laid out beside the bag, offcuts lying still, the angle of the desk lamp | View data saved beside the save | Where it last lay still |
| **Free body** | Anything in the air, sparks, steam, snow, dust | Nowhere | Gone, or already landed |

Rules for all three:

- A ledger body may tumble, bounce and slide on its way, but it always arrives at the pose the Observation gives. Skipping every animation and redrawing from the Observation gives the same poses as waiting.
- A mess body is saved only while it lies still, as whole millimetres and 1/1024 turns, under an id that is stable in the Observation. A body that is moving when the save is written keeps its last still pose. So a paper in mid-air when the app dies comes back lying where it last lay, not in the air.
- View data is an opaque block beside the save. It is outside the state hash and the replay, and core never reads it. If it is missing, damaged or stamped for another state, the view lays the desk out fresh from the Observation and nothing else is lost.
- Nothing a mess or free body does may be needed to read the game. If an offcut covers a paper, the paper can still be pulled out.

---

## 3. Stage physics in Unity

### 3.1 Engine

Use the built-in 3D physics (PhysX: `Rigidbody`, `BoxCollider`, `Physics`). Do not add the ECS physics package.

- The project is built from GameObjects, and nothing here needs thousands of bodies.
- Its stateless, repeatable stepping is the main reason to pick the ECS package, and we do not need it, because Unity physics decides nothing.
- The 6000.7 manual says a fixed step makes physics more reproducible but that true determinism with PhysX "has other challenges". That is exactly why law 1 exists.

Unity's skill index has no guide for designing physics, only `fix-3d-physics-collisions`. Its facts are used below. Whoever builds this on the Mac should read the 6000.7 manual pages that guide lists before writing code, because API names change between versions.

### 3.2 Stepping

- `Physics.simulationMode = SimulationMode.Script`, set once at start, and one place calls `Physics.Simulate`: the `StepLoop`. There is only ever one, in the scene that holds the desk. A second one reports an error and switches itself off.
- Fixed step of 1/60 s. At most 2 steps in a frame, then drop the rest.
- **No step at all while every body sleeps and no landing is running.** The game is turn-based and sits still most of the time, so physics should cost nothing most of the time. This matters most for the 20 minute heat test.
- Checked on the Mac: `Rigidbody.interpolation` does not smooth motion evenly under script stepping at 120 Hz. So a step is as long as a frame, down to 1/120 s, and the cap stays.

### 3.3 Shapes and mass

- **Boxes only** on anything that moves. A non-convex `MeshCollider` is not supported on a moving `Rigidbody`, and convex hulls of voxel models are poor.
- `VoxelBody` turns a volume into a `Rigidbody` with a few `BoxCollider`s: greedy boxes over the occupancy on a 4-voxel grid, at most 12 for a bag, 4 for an item, 1 for an offcut. An open bag is five wall boxes, so items can really lie inside it.
- Mass, centre of mass and inertia are **set by hand from `MassMoment`** (5.1), never worked out by Unity from the colliders, so a brass lamp base really is heavier than a loaf of the same size.
- The static desk, tray, scale and plate are a handful of boxes.

### 3.4 Three techniques

1. **Landing spring** for ledger bodies. Launch the body with a believable push, let it fly, then pull it to its exact pose with a critically damped spring during the last part of the move, and put it to sleep there. Every landing has a time limit (start value 1.2 s). A tap, the time limit or the reduced motion setting eases it straight to the pose.
2. **Hand-written springs** for anything hinged or hanging: flaps, the lever, lids, the lamp, gauge needles, the shutter, the bell. One angle, one speed, a few lines of maths per object. They cost almost nothing, never explode, and can be told exactly when to hesitate (Master 6.6). Do not build these from joints.
3. **Tremors.** One bus for shocks the whole booth feels: train arriving, train leaving, stamp, lever, Board overload, shutter, bell. Each tremor has a strength, and it nudges every loose body, swings the lamp and feeds the haptics. Ledger bodies settle back to the same poses afterwards.

Cosmetic randomness (which way an offcut spins) comes from a view-side stream seeded from the command count, never from `Rolls`. Layout shots (Master 21) are taken with landings skipped, so they compare cleanly.

### 3.5 Budgets (targets, not measured)

These sit inside Master 15. The main thread has 6 ms for everything.

| | Phone Battery | Phone Pretty | Mac | Mac Showcase |
|---|---|---|---|---|
| Physics on the main thread while something moves | 0.5 ms | 1.0 ms | 1.0 ms | 1.5 ms |
| Physics while nothing moves | 0 | 0 | 0 | 0 |
| Bodies awake at once | 32 | 64 | 128 | 256 |
| Offcut pool | 24 | 80 | 128 | 256 |
| Offcuts collide with each other | No | Yes | Yes | Yes |
| Snow, steam and dust particles | 400 | 1,200 | 4,000 | 12,000 |
| Particles collide with the world | No | No | Planes only | Yes |

- All bodies are pooled. No allocation in a step.
- Layers: Desk, Bag, Item, Paper, Offcut, Hand, Board. Offcuts meet only Desk and Bag on Phone Battery.
- Papers do not use PhysX. Thin boxes stack badly and slip through things. Papers slide on the desk plane with our own friction and a draw order.
- If the heat test slides, lower the offcut pool and particle counts before touching render scale.

### 3.6 Touch, motion and access

- Dragging holds a body on a spring to the finger, so a heavy bag lags and a paper flicks. How heavy it feels uses only what the player knows (law 2): a nominal mass before weighing, the real grams and lean after.
- **Hold instead of drag** turns every gesture into a hold or a tap that sends the same command.
- **Reduced motion** switches landings to a straight ease, turns tremors and lamp swing off and keeps offcuts still where they appear.
- **No flash** removes sparks and the overload surge.
- Haptics scale with real grams: a 15 kg bag lands harder in the hand than a letter.
- Nothing is told by motion or sound alone. A knock is also a mark on the bag, a lean is also a number.

---

## 4. What changes the rules and what is only feel

| Where | Changes the rules (ledger) | Only feel (stage) |
|---|---|---|
| Desk and luggage | Lean on the scale (Phase 1). Weighing single items, Shake, Tip, Tap, empty shell weight (Phase 2) | Thud, slide, tumble, lid swing, offcuts, stamp slam, paper flick |
| The Board and lever | Nothing, ever | Flap wave, hesitation, lever weight, glass breaking, soot fall, overload |
| Trains | Nothing in Phase 1 to 3. Wagon sag on Freight trains is a candidate for Phase 4 | Buffers, rods, steam, snow thrown up, the booth shaking |
| Passengers | Carry band, breath, footprints as facts in the Observation (Phase 2) | Sway, coat and hat follow-through, how hard the bag is set down |
| Town and buildings | Heaps are the counters. Snow load, buried lamps, building integrity (Phase 3) | Crates stacking, smoke, things falling down |
| Weather, snow, fog | Wind, snowfall and the Quiet as whole-number fields, announced a day ahead (Phase 3) | Flakes, drifts, fog flowing round lamplight, flicker |
| Line Walk | Support, sliding, thin ice, weight carried in real grams, noise from what falls (Phase 4) | Handcar, dust, the fog closing |

---

## 5. Phase 1: One Suitcase

Phase 1 gets one new clue and the whole physical feel of the desk and the Board. It adds no command and no tool.

### 5.1 Core types (W3 part A, in `Voxels`)

```csharp
/// Mass and where it sits. Sums of whole numbers, so two of them add exactly.
public readonly struct MassMoment
{
    public long Mass { get; }      // sum of density over solid voxels
    public long MomentX { get; }   // sum of density x (2 x coordinate + 1): half-voxel units
    public long MomentY { get; }
    public long MomentZ { get; }

    public MassMoment Plus(MassMoment other);
    public MassMoment Moved(int x, int y, int z);   // each moment += 2 x distance x Mass
    public long Grams(int voxelMillimetres);        // same rounding as Scale.Grams
}

public static class Balance
{
    public static MassMoment Of(VoxelVolume volume, MaterialTable materials);
    public static MassMoment Of(VoxelVolume volume, MaterialTable materials, VoxelBox box);

    /// How many grams more the right edge of the plate carries than the left (X),
    /// and the back more than the front (Z). Zero for an empty volume.
    public static Lean Lean(MassMoment moment, int sizeX, int sizeZ, int voxelMillimetres);
}

public readonly struct Lean
{
    public long X { get; }
    public long Z { get; }
}
```

```
Lean.X = (MomentX - Mass x sizeX) x voxelMillimetres^3 / (sizeX x 25,000)
Lean.Z = (MomentZ - Mass x sizeZ) x voxelMillimetres^3 / (sizeZ x 25,000)
```

Both round toward zero. 25,000 is the constant `Scale` already uses (25 cubic millimetres per milligram, 1,000 milligrams per gram). The largest sum is about 10^11 times 125, far inside a `long`.

`Scale.Grams` and `MassMoment.Grams` must agree on every volume, and a test should say so. `Plus` and `Moved` let W1 work out the expected side from catalogue models without building a volume.

### 5.2 The lean clue (W1)

The scale has four feet. `Weigh` now reveals two facts: the weight and the lean.

1. `Weigh` reveals grams (as today) and `Lean`. Both ignore cuts: offcuts stay on the plate, so cutting never changes what the scale says.
2. Once `Weigh` and `OpenBag` are both done, a free fact appears, the **expected lean**: `Balance` of the catalogue bag plus the catalogue models of the items in view, at their places. It exists for every passenger, clean or not. For a clean bag to match to the gram, `OpenBag` must show every legal item in the open room, including one that lies behind another.
3. Detector `lean_mismatch`, suit Goods: measured and expected differ by more than `lean_allowance_grams` on X or on Z. Start value 150, in `content/rules/desk.json`, with a line in the rulebook (Contract point 5).
4. It costs 2 Pressure in all (Weigh and Open), so it counts for Contract point 3.
5. For Contract point 2 it is not independent of `weight_mismatch`, since both come from the same hidden mass. The exception is a smuggler who took declared goods out to make the weight fit: then the weight passes and the lean does not, and they are independent.

The sign of the lean points at the end of the bag where the extra mass is, so it tells the player where to spend a cut.

Run on today's models: a plain bag (shirt, boots, book, 15,310 g in all), with one thing added in the false bottom. Lean change in grams against the expected value.

| Hidden item | Weight | X at left end | X in the middle | X at right end | Z |
|---|---|---|---|---|---|
| Service pistol | 1,088 | -533 | +56 | +646 | -780 |
| Copper wire | 1,550 | -862 | -56 | +750 | -1,105 |
| Bottled Hush | 639 | -453 | 0 | +453 | -396 |
| Unstamped medicine | 243 | -139 | +2 | +139 | -174 |

With an allowance of 150 everything here shows on Z, and light medicine only just. W1 tunes the allowance against the real generator.

### 5.3 Other core needs (W1)

- **Secrecy.** Before `OpenBag` the Observation must not hold the packed volume. The view draws the closed bag from the catalogue model plus the cut boxes and what `SurfaceView` shows through them. Otherwise Unity could feel hidden mass for free, which breaks law 2.
- **The cut event carries the removed boxes**, so offcuts are made of the voxels that were really there.
- **View data beside the save** (built by the Lead). It has its own call, because papers move without a command:

```csharp
public void SaveViewData(GameSession session, byte[] viewData);   // SaveSlot
public byte[]? ViewData { get; }                                  // LoadedRun
```

  At most 64 KB, stored under its own name, stamped with the state hash and a checksum. Null on load when missing, damaged or stamped differently. The stamp is the state hash and not the command count, because two different runs can have the same count. Never part of `StateHash`. A test proves that a run saved with and without view data has the same hash and Observation.

### 5.4 Models and materials (W6)

- Mass, balance and colliders come from the voxels. Models need no physics numbers.
- Joints and hinge limits for people and booth props come from the rigs in `content/rigs`, which the Lead defines: parts with a parent, a joint, a pivot and the angles each axis may turn. The hand-written springs of 3.4 read their pivots and limits from there. This file adds no format of its own.
- How a bag lid hinges is still open. The Lead settles it once W1's `OpenBag` is in. Until then W4 lifts the front off.
- No change to the material table in Phase 1. Unity maps each `sound` set (leather, cloth, metal, wood, paper, glass) to friction and bounce. From Phase 2 these become two fields in the table, so one table still drives everything (Master 14.1).

### 5.5 Unity (W3 part B, then W4)

W3 part B, in `com.haltnine.voxel`:

- `VoxelBody` (3.3) and the offcut pool (3.5).
- The step loop of 3.2.
- An Edit Mode test: the mass and centre of a `VoxelBody` equal its `MassMoment`.

W4, in `Assets/Game`:

- Landing spring, hand-written springs and the tremor bus (3.4).
- Mess bodies written to and read from view data (section 2).
- The feel list below, each with its hold or tap twin.

| Moment | What the player sees | Kind |
|---|---|---|
| Passenger sets the bag down | It lands with its weight, the lamp swings, loose papers shift | Ledger body, tremor |
| Weigh | The plate sinks on its springs, the needle overshoots and settles, the lean bubble drifts to one side | Hand-written springs from two facts |
| Open bag | Latches flick, the lid swings on its hinge and bounces once | Hand-written spring |
| X-ray | The plate slides under on rails and clunks home | Ledger body |
| Cut | The patch breaks into offcuts in the right materials, and they scatter and lie still | Free, then mess |
| Papers | Slide, fan out, flick away, stack with a draw order | Mess |
| Linking two facts | A thread hangs between them and sways | Hand-written spring |
| Stamp | Wind-up, hit, ink, a tremor through the desk | Ledger mark, tremor |
| Evidence | Flaps drop into the tray and click into rows | Ledger |
| Lever | It resists, passes a notch, snaps back. The pull is sent at the notch | Hand-written spring |
| Flap wave | Each cell runs through its flaps and slaps home, left to right. A cell that could finish a big pattern hangs for 300 ms | Hand-written springs |
| Count-up | Each scoring flap kicks as it is tapped | Hand-written springs |
| Overload | Sparks, lamp surge, everything loose on the desk jumps | Free, tremor |
| Train leaving | A low tremor, steam past the window | Tremor, free |

The Board needs nothing new from W2. The view works out the hesitation itself by calling the public `Score` function, which is pure.

### 5.6 Tests for Phase 1

- Core: `Balance` against hand-made volumes, `Scale.Grams` equal to `MassMoment.Grams`, `Plus` and `Moved` equal to building the joined volume.
- Core: over the solver's 10,000 cases, no clean case fires `lean_mismatch`, and every case where the generator says the lean shows is found.
- Core: view data never changes `StateHash` or the Observation.
- Unity, Play Mode: for random Observations, skipping all landings gives the same ledger poses as waiting them out.
- Unity, Play Mode: kill at random moments during landings and tremors, then load. Ledger poses are exact and mess poses are within one millimetre of their last still pose.
- Unity: no physics step runs while the desk is still. Count the calls.

---

## 6. Phase 2: One Circuit (design only)

### 6.1 More ways to handle a bag

All of these follow the pattern of section 1. Costs are start values and go through `Queries.Resolve`.

| Tool | Cost | Measured | Expected from | Tell, suit Goods |
|---|---|---|---|---|
| Take out an item | Free after Open | Nothing. The item becomes its own subject on the desk | | |
| Weigh an item | 1 | Its grams | The rulebook's weight for that item | `item_overweight`: a loaf that weighs twice a loaf |
| Weigh the empty bag | 1 | Grams of the shell | The catalogue shell | `shell_overweight`: the classic false bottom |
| Tap | 1 | Wall thickness and the gap behind it at one spot | The catalogue shell | `false_wall` |
| Shake | 1 | Knocks: which third of the bag, how hard, which material | The items in view | `hidden_knock` |
| Tip | 1 | How the lean changes when the bag stands on end | The items in view | `hidden_shift` |

X-ray and Cut also take single items, so a book with a thick cover can go on the plate alone. For this, `Weigh`, `TakeXRay` and `Cut` gain a `subject` number in Phase 2: 0 is the bag as packed, and anything else is an item taken out. Saves may change until Gate 2 (decision 22), so the field is added then and not before.

Cheap tools find that something is wrong. Knowing what it is, and so which stamp is right, still takes the X-ray or a cut. That keeps "found the problem, wrong stamp" (Master 5.4) a real outcome.

### 6.2 Settling: the one new piece of ledger physics

Packed items are rigid voxel bodies in the bag. When the bag is tipped or shaken they fall until something stops them.

```csharp
public static class Settle
{
    /// Moves every body as far as it will go toward one side of the bag.
    public static SettleResult Run(VoxelVolume shell, IReadOnlyList<PackedBody> bodies, FaceDirection down);
}
```

- Bodies move one voxel at a time along `down`, lowest first, ties by index, until a voxel of the body would enter a solid voxel of the shell or of another body. Passes repeat until nothing moves.
- No turning, no toppling, no friction. This is on purpose: it is exact, cheap and easy to predict by eye.
- The result gives each body's new place and how far it travelled. The state stores the new places, as it stores cut boxes, so a later change to the rule never rewrites a bag already handled.
- **Shake** is a settle to one end and back. Each body that travelled gives a knock: its third of the bag, a strength band from travel times grams, and the sound set of its material. Cloth knocks softly.
- **Tip** is one settle with the bag on end, followed by the lean.
- The voxels really move. An X-ray taken after a shake shows things where they ended up.
- Cost is bounded: at most 12 bodies, only the leading face of each is tested, at most 128 steps.

### 6.3 Smugglers get smarter, fairly

Each way of hiding beats some tests and not others. The generator picks one, then the fairness check confirms that two independent tells remain and one costs 4 Pressure or less, as today.

| How it is hidden | Weight | Lean | Shake | Tip | Tap | X-ray |
|---|---|---|---|---|---|---|
| Loose in a false bottom | Shows | Shows | Shows | Shows | Shows | Shows |
| Wedged tight with rags | Shows | Shows | Silent | Still | Shows | Shows |
| Declared goods removed to match the weight | Passes | Shows | Shows | Shows | Shows | Shows |
| Two hidden loads that balance | Shows | Passes | Shows | Shows | Shows | Shows |
| Inside an item | Small | Small | Silent | Still | Passes | Shows, and the item is overweight |
| Lead lined | Heavy | Shows | Silent | Still | Shows | A blank block, which is itself a tell |

This is the answer to the risk in Master 23 that cases get repetitive: combinations before new types.

### 6.4 Passengers

- **Carry band.** A free fact for every passenger: light, medium or heavy, from the real weight of what they carry. It drives how they walk and how hard the bag lands. It is a hint, never a tell: it cannot be cited, and it only says where Pressure is worth spending.
- **Breath.** In cold air people breathe out and Hollows do not (Appendix C). The fact comes from core. The puffs are particles in the wind.
- **Tuning fork.** People damp it and Hollows ring. Core decides this from how empty the body is, which for a Hollow is a shell one voxel thick. The view shows the ring as sand jumping on a plate, which is also the picture for players who play without sound.
- **Step plate.** The passenger's own weight is a tool, since a Hollow weighs far too little.
- Body parts follow through with small springs on the joints of their rig (`content/rigs`): coat, hat, bag in hand. No ragdolls.

### 6.5 Board, lever and money

Feel only. The Board's balance was tested without physics (Master 6.5) and no bounce may ever touch a score.

- Glass flaps shatter into voxel shards when the roll says they break. Lead flaps drop with a heavier slap. Brass rings. A Hollow flap pulls its neighbour in before it is eaten.
- Soot falls off Soot flaps and gathers on the sill until a Sweep.
- The lever feels heavier on Auditor days.
- Scrip are real coins. They land on the counter and stack in fives, so the interest rule of Master 7.1 can be seen at a glance.
- Coal earned from leftover Pressure drops into the scuttle lump by lump.
- The Drawer is a real drawer. Its stack of cards is as thick as its count and slides when the drawer shuts.

### 6.6 Trains

Feel only: buffers that compress down the train when it stops, rods and wheels, steam that leans with the wind, snow thrown from the rails, the Pressure gauge on a spring, the shutter and bell with real weight.

---

## 7. Phase 3: The Halt (design only)

### 7.1 Heaps are the counters

Master 8 allows four resources and no other counter. So show them as what they are. The coal heap holds as many lumps as there is Coal, the pantry shelves hold the Food, the bottles are the Medicine, the bins are the Parts. The view builds each heap from the number and lets it settle. Trains unload crates onto the platform, and the boiler eats the heap day by day. The number is still one tap away (Master 6.6).

### 7.2 Weather as a ledger

```
Weather for a day: wind direction (8), wind force (0 to 3), snowfall (0 to 3)
```

Rolled with its own `RollPurpose`, and always printed in the bulletin the day before (Master 9.2).

- **Snow** is a depth in centimetres on each of the 24 x 24 tiles. Each night it rises with the snowfall, moves downwind by an amount set by the wind force, piles up against walls and fences, and melts inside the boiler's heat. One pass over 576 whole numbers.
- **Buried lamps.** A lamp under deep snow keeps back the Quiet for 2 tiles instead of 4 until someone digs it out. Event seed 15 becomes something the player can see coming.
- **Roof load.** A Glasshouse or Bunkhouse under too much snow loses integrity until it is cleared or repaired with Parts.
- **Noise drifts downwind**, so the bulletin tells the player which side of the fence to watch.
- **The Quiet leans** one tile downwind. Its edge is still a whole-number field: distance from the edge, minus lamplight.

W5 should start with two of these, buried lamps and footprints, and add the others only if the town needs more to do.

### 7.3 Footprints

Everyone who walks at night leaves prints in the snow: which tiles, and how deep, from their real weight. Fresh snow and wind on open ground wipe them.

A Hollow you settled weighs almost nothing. Its prints are faint, and they lead from its bed to the fence. This is how the player finds it (Master 5.7), and it is the same voxel truth that the X-ray showed at the desk (pillars 3 and 4). Prints are facts in the Observation, so a bot can follow them too.

### 7.4 Buildings

- Each building has integrity from 0 to 100. Snow load, things at the fence and some events lower it, and a Tinker with Parts raises it. Building stays placement only (Master 8.3).
- When integrity drops a step, real pieces of the voxel model come off and fall. Which pieces is decided by the support rule of 8.1. How they fall is stage physics.
- Fence sections lean and go over the same way.
- Construction is the reverse: voxels arrive by hand and by sled and click into place over the 1 to 3 days.

### 7.5 Town feel

Smoke and scarves follow the wind. Lamps sway and flicker in gusts. Sleds leave ruts. Settlers move on tiles by rule, and the view adds the lean of a body carrying a crate. No PhysX on settlers.

---

## 8. Phase 4: Full Line (design only)

### 8.1 Line Walk

The walk is turn-based on a 16 x 16 grid (Master 10.2), so all of its physics is ledger physics, and all of it is a choice, never a reflex.

- **Support.** Voxels that are no longer joined to the ground fall straight down, found by a flood fill. Pry the leg off a shelf and what is on it comes down.
- **Noise from mass.** What falls makes Noise by its weight, on top of the pry or smash that caused it.
- **Weight in real grams.** "You carry 12 weight" becomes 12 kg, and loot weighs what `Scale.Grams` says its voxels weigh. A crate of tinned peaches is heavy because tins are steel.
- **Thin ice.** Some tiles hold only so much. Cross with a full bag and the tile breaks. Greed chooses the route.
- **Sliding.** A step onto ice carries on until something stops it. Crates can be pushed.
- **Deep snow** costs two steps. The fog closing in is the field of 7.2, updated each turn.

### 8.2 Freight wagons (a candidate, not a plan)

A loaded wagon sits lower on its springs. Sag is a whole-number function of the cargo's real weight, and a wagon that sits lower than its waybill explains is a tell. It needs wagon models and a new kind of case, so the Lead should weigh it against the rest of Phase 4.

### 8.3 Winters and Endless

Winters may add weather as their one new rule: a gale that doubles drift, or a thaw that makes all ice thin.

---

## 9. Phase 5: Make it shine (design only)

- Tune haptics against real weights on the Fold.
- Impact sounds come from the material's sound set and the strength of the hit.
- Run the heat test with the worst case: an overload during snowfall with a desk full of offcuts.
- Gamepad rumble follows the tremor bus.

---

## 10. Decisions this file proposes

For the Lead to log or reject. **None changes a pillar or a hard rule.** Anything that would is listed in section 11 and needs the owner's yes.

1. Two layers, ledger and stage, and the three laws of section 1.
2. Three kinds of body and view data beside the save (section 2).
3. Built-in PhysX with script stepping, boxes only, mass set by hand (section 3).
4. Physical tools compare measured against expected, and the allowance is a rulebook line.
5. Lean joins the scale in Phase 1 (5.2).
6. A hint, such as the carry band, is a fact that can never be cited.
7. The Board is never touched by ledger physics.

## 11. Thought about and left out

These would break a law or a rule. Each needs the owner's clear yes if it is ever wanted.

- **Outcomes from dexterity:** pulling the lever harder for a better pull, flicking a stamp to hit. Breaks law 3 and Master 5.1.
- **Tilting or shaking the phone as input.** It misfires on a bus, has no Mac twin and shuts out some players. A gentle lamp sway from the gyroscope would be harmless, but it is not worth a setting.
- **Using the hinge angle as a lid or a lever.** Master 12.1 says folding must never change state.
- **Letting Unity physics decide where things fall and then saving that as truth.** Floats differ between the phone and the Mac, so the same seed would stop giving the same run.
- **Liquids, cloth and ragdolls.** Cost on the phone with no clue in return.
