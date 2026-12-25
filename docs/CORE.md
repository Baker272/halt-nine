# How the core works

One page for anyone who adds rules. The code is in `/core/src/Halt.Core`.

## The loop

`GameSession.Execute(command)` checks a command, changes the state and returns events. `Observe()` returns what the player may know. `LegalCommands()` returns what they may do.

- **State** (`RunState`) is internal and holds the truth.
- **Observation** is public and never holds anything the player has not found out. Screens, the terminal and bots read only this. A screen must be drawable from the Observation alone.
- **Events** say what just changed, so a screen can animate it. They follow the same secrecy rule. Nothing may depend on having seen an event.
- Text for people stays out of the core. Give ids and numbers. The one exception is content that carries its own English text.

## Areas

Each area is one folder with an `Area` class, its state, its commands, its events and its view.

| Area | Folder | Command numbers | Owner in Phase 1 |
|---|---|---|---|
| Flow | `Flow` | 100 to 199 | W1 |
| Desk | `Desk` | 200 to 299 | W1 |
| Board | `Board` | 300 to 399 | W2 |
| Debug | `Debugging` | 9000 to 9099 | Only in test builds |

- An area changes only its own state. It may read the others.
- `FlapStock` is shared. The Desk adds flaps after a verdict, the Board uses them.
- `DeskState.Pressure` is shared too. Once the train has left, the Board spends what is left of it on re-flips (`BoardView.ReflipPrice`).
- An `Exhibit` is one more pin on a pull for contraband that was found, claimed and stamped right. It is worked out from today's `CaseResult`s and scored pulls and never saved. `Exhibit.IsEarnedBy` is the one place that decides it.
- When a phase is done, its area calls `FlowArea.FinishPhase`. To do something when a phase begins, override `PhaseStarted`.

## The desk in one minute

- A **fact** is one detail with a `FactRef` that says where it is: a paper, the rulebook, the scale, the bag, the plate, an answer or the face. Its value is typed. Names of ids come from `WorldDefinition.NameOf`.
- Papers, face and first words are free. Tools and questions add facts to `Knowledge`. `PassengerView` shows exactly these.
- `DeskView.Tally` counts the passengers with something wrong in their papers, their bag and their story (decision 103). It is worked out from `DeskState.TellsOf` and never saved. The last passenger got on after the count and is in no row (decision 121): `TallyView.HasUncounted`, `IsUncountedLeft` and `PassengerView.WasCounted` say so. `ConductorsCount` also makes one of the counted a smuggler when nobody is (decision 120). Neither touches the first day of a first run.
- `stamps_in_use` in `content/rules/desk.json` says which stamps can be used. The others stand in `DeskView.Stamps` with `IsInUse` false, and `Stamp` refuses them.
- A claim is judged by the fault it names. `ClaimReader` says which one that is, only from where its facts stand. `Tell.IsProvenBy` then wants the fact that is wrong in it. Any line about that kind of fault will do beside it. A wrong weight always needs the scale: the waybill alone proves nothing.
- A claim that proves nothing cancels a right one in the same case (`Judge`), so guessing doesn't pay. `CaseResult.WasProofCancelled` says when that left nothing to pay for.
- `GameText.HintFor(now)` says what a first run explains at this moment. It follows from the `Observation` alone, so nothing about it is stored.
- Every day after the first has a theme, such as market day (`content/world/themes.json`). It follows from the seed and nothing about it is stored. It makes some reasons, towns, belongings, bags and hats more likely for everyone alike, before anyone looks at the type, and lies are made up with the same odds. What a theme does not list weighs 10, so new content takes part by itself. A theme can't weigh regions, boarding stops or bodies, which also hold the skin. `Observation.Theme` and `NextTheme` name it, and `PassengerView.MentionsTheme` marks the two people whose greeting is about it. `theme-report` checks each theme for fairness.
- `Observation.DayEnd` says what mattered today: the best pull with what each pinned flap did for it, what Exhibits brought in, and how much a missed Duty was short. Nothing in it is stored. `PullResult.Earned` remembers which earned flap was pinned where, so a pin leads back to its case. `GameText.WhatMattered(now)` has the words.
- `RunOptions` is what a run is told at its start, and it is saved with it. With `IsFirstRun`, `FirstDay` casts day 1: an honest person first, then a plain fault, a bag that is too heavy and somebody from the usual mix, in the order of the seed. `halt first-days` lets the solver judge those days, and `halt play --first-run` plays one.
- `DeskView.ClosedCases` shows how a case really was, with the real voxels, once it is closed. `DeskState.ClosedCases` is the one place that decides whose case that is.
- `CaseFacts` is the only place that makes references. A new kind of fact needs a `FactField`, a line there, and for tools the reveal in `DeskArea`.
- A reference or a list must never look different because someone is guilty. Every bag has all its compartments and the plate lists all of them. Goods are numbered by where they lie.
- The expected lean is a guess, as a clerk would make it: `BagView.EmptyBag` plus each open thing as if all its weight sat in the middle of its box. It leaves the clothes out. Honest bags are packed until the guess is within the allowance, and they are nearly always off by a little.
- Everyone has folded clothes on the floor of the open rooms, and their things lie on top. Clothes are real voxels: they weigh, they show faintly on the plate and a cut goes through them. They are no thing, so they have no fact and no name and are never forbidden. Only the outside of a `FoldedCloth` can be seen. Its front is two voxels thick, so the grooves between the folds never show the inside. It has an underside only where the floor of the room has gaps. How much is folded inside is rolled for every bag, so nobody can add up what lies open and find that something is missing.
- A careful smuggler starts as an honest person and takes as much out of the folds near the hiding place as the goods weigh. The weight, the waybill, the lean and everything that lies open stay the same. Keep it like that: whatever a careful smuggler changes has to be out of sight.
- `BagView` holds the bag as it looks from outside. Whatever is out of sight is filled with one material, so it cannot be read from the volume. The real voxels of a cut are in `BagView.Pieces`.
- After a cut, mesh only the box in `ChangedInClosed` and `ChangedInOpened` again. `BagWasCut` and `BagView` both have them. A hole into a room shows the whole room, so the box can be far bigger than the cut.
- A tap on the bag becomes a cut with `BagView.CutAt(x, y, z, side)`: the voxel that was hit, and the side of it. Cuts always go into the closed bag from outside. The front keeps its places in the closed bag when it lies on the desk, so turn the hit back into the bag before you ask. A tap on an inner wall, or on something in the bag, means the outer wall behind it at the same place.
- Being found goes by the box around a thing, so one thing may not lie inside the box of another. `BagContents` refuses it. Goods hidden in goods need voxels that know their owner first.
- `CaseBuilder` makes an honest person first and plants trouble last. The honest part never looks at the type, so the same stream gives the same person, guilty or not. Keep it that way.
- A `Detector` gets an `Inspection`, which is facts and the rulebook, and nothing else. A new tell needs a `TellKind`, a detector in the list of `Detectors`, something that plants it, and a rulebook line for every number it uses. `CaseTests` checks that detectors find exactly what was planted.
- `Fairness` checks each case when the train arrives, and an unfair one is built again with the next stream.
- `CaseResult` is the end of a case, with every tell and whether it was cited. It stays until the next Dawn.

## Adding a command

1. Write the class with the next free `StoredNumber`, and `WriteFields` if it has fields.
2. Handle it in the area's `Check`, `Apply`, `AddLegal` and `ReadCommand`. `Check` changes nothing. `Apply` cannot refuse.
3. Add a line to `core/Halt.Tests/stored-numbers.txt`. Lines there are never changed or reused.
4. Show its events in `Halt.Cli`, so the game stays playable in a terminal.

## Adding state

Put it in the area's state class and in its `Write` and `Read`. Refuse impossible values in `Read` with `DataFormatException`. Sort dictionary keys before writing. Raise the class's `LayoutVersion` whenever `Write` changes. A new state class gets its own `StatePart` and is wired up in `RunState`.

When the state holds a content id, override `CheckLoaded` in the area and refuse ids that no longer exist. Otherwise a run saved by an older build fails in the middle of a command.

If the answer of `ReplayCheck` changes, raise `Simulation.RulesVersion`, set the new `ExpectedHash` and replace the number in `ReplayTests` in the same commit. When two branches do this at once, whoever merges second runs `replay-check` again and uses the next version.

## Luck

`state.Rolls.For(purpose, day, index)` gives a fresh stream. Add a `RollPurpose` for every separate use, numbered in the hundreds of your area, and a line for it in `stored-numbers.txt`. The index is which one it is today, such as the passenger or the pull. Never keep a stream in the state. The same three inputs always give the same numbers, so two uses with one purpose would share their luck.

## Numbers that something can change

A number that a seal, job, building, condition, Auditor or deal can change goes through `Queries.Resolve`. Add a `QueryKind` with its allowed range and ask for it where the rule needs it. Say which tool, suit or number you mean in the `Query` itself, not with one kind for each. Answer in the area's `AddModifiers`. The order is always: add, multiply in thousandths, lower limits, upper limits. The result carries every step, so the game can show the maths.

## What the view may keep

Things that only the view knows, such as where papers lie, go into `SaveSlot.SaveViewData`. It comes back as `LoadedRun.ViewData` only with exactly the same state, and `null` is always a possible answer. Nothing in the core reads it.

## Voxels

- X is right, Y is up, Z is away from the viewer. `.vox` files have Z up, and `VoxFile` turns them.
- `Cutter` cuts and `SurfaceView` tells what a side shows. Places on a side are the U and V of `FaceFrame`. Store the box that `Cut` returns and repeat it with `Fill`.
- Lower corners are included and higher corners are not.
- `Scale.Grams` weighs, `Balance` says where the weight sits, `XRayPlate` makes the X-ray image. Nothing else may decide what a bag weighs or shows.
- An item that fills the whole hole and touches the wall is cut together with the wall. Leave one voxel of air between them if it should survive.
- `GameContent.Rigs` joins models into things that move, such as people and the lever. A part's corner sits at its parent's corner + joint - pivot, and it turns around the pivot. Angles have the signs Unity uses: positive X tips the top away from the viewer, positive Y takes the back to the right, positive Z lifts the right side. Only the view uses rigs.
- Models in the rules are shared and frozen. `Clone` a volume to change it.
- Never write whole volumes into the state. Store what to build and which boxes were cut.

## Debug tools

`Debugging` in the core has commands for tests, from number 9001. `Halt.Debugging` turns typed lines into them, and the menu in the game only types such lines. In the terminal:

```
halt debug "run 34" "jump 3 train" "bring something-hidden" "truth" "solve" "win"
```

Without lines it reads what you type, and `help` lists everything. A test makes a `DebugConsole` for a `DebugRuns` and uses the same words.

- They work only in a run with `IsDebugRun`. The console copies the open run first, so the real one stays as it was. `SaveSlot` refuses to save or load one kind of run in a slot for the other.
- `GameSession.Truth()` shows open cases as they are. It is not in the `Observation`, and a test keeps it out.
- `DebugArea` is the one area that changes the state of others. When a state class gets a field that a jump or a skipped passenger should reset, reset it there.
- All of it is inside `#if HALT_DEBUG || UNITY_EDITOR`. `python3 tools/check_release.py` builds the core without it and fails if anything is left.
