# Phase 2: One Circuit

The goal is one complete run of three days that can be won and lost: a Local train, a Freight train and an Auditor, with a shop between them. It looks like hero frames 1 and 2 and continues exactly after the app was killed.

**When it starts.** The owner said go for this phase (decision 85). It starts when the Lead writes that Phase 1 is polished, by the list at the end of `LOOK-phase1.md`. Until then nobody builds from this file, except where the Lead asks for one step by name. Phase 3 needs its own go.

## Who does what

| Brief | Where | Can start | Waits for |
|---|---|---|---|
| [W2 shop, seals, balance](W2-phase2.md) | Cloud | First. Its first pull request is the frame everyone builds on | Nothing |
| [W1 circuit, Auditors, desk](W1-phase2.md) | Cloud | Step 3 at once, the rest after W2's first pull request | W2, step 1 |
| [W4, W7, W3 scenes and screens](SCENES-phase2.md) | Mac, W7 in the cloud | After the views exist | W2 step 1, W1 step 1 |
| W6 models, W8 sounds, W9 words | Cloud | Lists in [SCENES-phase2.md](SCENES-phase2.md) | Names from W2 and W1 |

## The first round

These start on the day the Lead writes that Phase 1 is polished. They share no files, so they run side by side.

| Piece | Owner | Model and effort | Where | Brief |
|---|---|---|---|---|
| A. The frame: Dusk, Debt, purse, Kiosk, end of the run | W2 | Opus 5.6, High | Cloud | W2, step 1 |
| B. Two new ways of hiding | W1 | Opus 5.6, High | Cloud | W1, step 3 |
| C. Every voxel in a bag knows which thing it belongs to (decision 59) | W3 | Opus 5.6, High | Cloud | Below |
| D. Models: shutter, Kiosk trolley, felt tray, coin, two timetables, three presses, in this order | W6 | Sonnet 5.6, Medium | Cloud | `SCENES-phase2.md` |
| E. Sounds: coins, press, trolley, seal on felt, shutter | W8 | Sonnet 5.6, Medium | Cloud | `SCENES-phase2.md` |

A is what everybody else waits for. It is one small pull request and goes first in review. A, B and C all raise the rules version, C because a few finds come from cloth inside a box today and will take a closer look. Whoever is merged later takes the next number.

**C in short.** `Cutter` and the voxel volume say for each voxel which packed thing it came from, also after a cut and after a save. It is worked out from the record of the bag and its cuts and never stored, so the save format stays as it is. A thing counts as found when its own voxels show, not when anything in its box does. No new way of hiding comes with it. W1 uses it later for goods inside goods. It stays in `core/src/Halt.Core/Voxels` with its tests. The one place in `Desk/Bags` that asks what is found changes in a second pull request after B is merged. That one says how many solver cases changed, and has a test that every kind of goods can show 8 of its own voxels through one hole. The Reviewer reads both, because this decides what counts as found.

**The second round** starts when A is merged:

| Piece | Owner | Waits for |
|---|---|---|
| 24 seals (step 2), then Auditors on the Board (step 3) | W2 | A, then W1's Auditors |
| Auditors (step 1), then money at the desk (step 2) | W1 | A and B |
| The booth at Dusk: shutter, trolley, coins, the rack | W4, Mac | A, and D as far as the trolley |
| Kiosk keeper, Dusk and end of the run in words | W9 | A. The owner approved the voice (decision 129) |
| Seals as stamps, Auditors as rigs, the poster | W6 | D, and the names from W2 and W1 |

## What is in and what is out

| In | Out until Phase 3 or later |
|---|---|
| Three days, then won or lost | Circuits 2 to 6 for players. Bots play all six for the balance |
| Scrip, the Kiosk at Dusk, selling, moving seals on the rack | The Wire, seized goods, Suspicion, the Storehouse |
| Debt | Collateral, because it is paid by the town |
| 24 tested seals, 22 of them on sale (see W2) | The 16 untested seals |
| Timetables, Sweep, and three presses: Retype, Brass, Lead | Glass, Blank and Hollow presses |
| Four Auditors: the Stickler, the Grey Man, the Stopwatch, the Smiler | The other eight |
| Class C goods, charging duty, paying for damage | Hollows, the tuning fork, the UV lamp, pockets, the registry |
| Two new ways of hiding: two loads that balance, and a lead lining (W1, step 3) | Shake, Tip and Tap, and what only they could find |

The Cold One is not in the first four. It takes a quarter of the Pressure, which leaves 8.25 for each passenger, and W2 measured that the solver stamps 2 in 100 wrong at 8. That breaks the Fairness Contract until somebody solves it.

## The day and the run

`Dawn > Train > Board > Dusk > DayOver`. Night comes with the town.

- `RunOptions` already says whether the first day teaches (decision 89). It also gets how many circuits the run has. Players get 1, bots get 6. The options are stored with the run.
- On the last evening of a circuit the Auditor's Duty decides. Met: the Auditor is beaten and Debt is cleared. After the last circuit the run is won. Missed: the run is lost, straight after the Board, without a Dusk.
- `Phase.RunOver` holds a `RunOutcome`: `Won`, `Lost` or `None`. The Observation has it, with the few numbers the end screen shows.
- Missing a Local or Freight Duty adds 1 Debt. Each Debt adds 10 percent to the Duties still to come in this circuit, so 2 Debt add 20. It goes through `QueryKind.Duty`, so that the Maths page shows it as one step. The Economy adds and clears Debt.
- Phase 3 puts a phase between a missed Auditor and the end. Its number 8, `Collateral`, is reserved now, so that the save format can stay calm.

## Numbers that are stored

Only the owner in the table adds to these lists, and every line also goes to `stored-numbers.txt`.

| List | New | Owner |
|---|---|---|
| `AreaId` | `Auditors = 8` | W1 |
| `StatePart` | `Economy = 401`, `Auditors = 801` | W2, W1 |
| Commands | 401 to 409 | W2 |
| Commands | 211 `ChargeDuty`, because 208 to 210 are taken | W1 |
| `RollPurpose` | `KioskSeals = 401`, `KioskTimetable = 402`, `KioskPress = 403` | W2 |
| `RollPurpose` | `SootCells = 304` | W2 |
| `RollPurpose` | `AuditorOfCircuit = 801`, `AuditorSuit = 802` | W1 |
| `QueryKind` | `CellsPerReflip`, `KioskPrice`, `ScripPaid` | W2 |
| `QueryKind` | `PassengerShare` | W2 adds it, W1 uses it |

## Files that two threads need

| File | Rule |
|---|---|
| `RunState`, `Observation`, `AreaList`, `FlowArea` | W2 wires everything in step 1, also W1's empty Auditor area. After that W1 owns `Flow`, and whoever needs a line elsewhere asks |
| `Query.cs`, `Queries.cs` | W2 adds every new `QueryKind` with its range in step 1, also W1's |
| `ContentLoader.cs` | W2 adds the hooks for `economy.json` and `/content/auditors` in step 1, each in a file of its own |
| `Halt.Bots/Solver` | W1 writes the changes that follow a new desk rule, in pull requests that hold nothing else. W2 reads each of them before the merge, and the Reviewer repeats probe F at the end (decision 102). W2 keeps the bots for the Board and for whole runs |
| `stored-numbers.txt`, `tools/check_schemas.py` | Add at the end. The second branch takes main in first |
| `BoardLimits`, `ScoreContext`, `Scoring` | W2 defines the type in step 1 and applies it. W1 fills it with the Auditor's rule |
| `Halt.Cli` | One console class for each area, in its own file |
| `docs/DECISIONS.md` | Threads put the text into the pull request, the Lead writes the row. Two branches took the same number three times |
| `content/strings` | The thread that adds a rule writes a plain first text, W9 polishes it |

If two branches raise the rules version, the second one follows "Adding state" in `docs/CORE.md`.

## Saves

From Gate 2 on, every change of the format needs a migration and a test with a real older save (decision 22). So the format has to be calm at the end of this phase. W1 takes a save from every phase of a run for these tests on the day the gate passes.

## Gate 2 passes when

- A complete run of three days works on the Mac and on the phone, won once and lost once, with nobody explaining it.
- Killing the app in every phase, Dusk included and also in the middle of the count that decides the run, resumes the same state and still shows what was not seen yet.
- The desk and the Board stand beside hero frames 1 and 2, and the Reviewer scores every row 4 or more.
- It holds the budget of Master 15, measured in an optimised build on the phone and on the Mac.
- W2's report has the shape of Master 6.5: about 5, 50 and 90 percent or more for low, good and perfect play.
- The solver settles every case, also under each of the four Auditors.
- Gate 1 is still owed by the owner (decision 85), and the hand-over says so.

## Rules for every thread

Those of `PHASE-1.md` count here too. In short: read `CLAUDE.md` and `docs/CORE.md`, send the public types first, draft pull requests only, and say what is not tested.
