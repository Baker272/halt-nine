# Phase 2: One Circuit

The goal is one complete run of three days that can be won and lost: a Local train, a Freight train and an Auditor, with a shop between them. It looks like hero frames 1 and 2 and continues exactly after the app was killed.

**When it starts.** The owner said go for this phase (decision 85). It starts when the Lead writes that Phase 1 is polished, by the list at the end of `LOOK-phase1.md`. Until then nobody builds from this file, except where the Lead asks for one step by name. Phase 3 needs its own go.

## Who does what

| Brief | Where | Can start | Waits for |
|---|---|---|---|
| [W2 shop, seals, balance](W2-phase2.md) | Cloud | First. Its first pull request is the frame everyone builds on | Nothing |
| [W1 circuit, Auditors, desk](W1-phase2.md) | Cloud | After W2's first pull request | W2, step 1 |
| [W4, W7, W3 scenes and screens](SCENES-phase2.md) | Mac, W7 in the cloud | After the views exist | W2 step 1, W1 step 1 |
| W6 models, W8 sounds, W9 words | Cloud | Lists in [SCENES-phase2.md](SCENES-phase2.md) | Names from W2 and W1 |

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
| New ways of hiding (`docs/PHYSICS.md` 6.3), as far as the Fable ticket on the desk agrees | Shake, Tip and Tap, unless that ticket asks for one |

The Cold One is not in the first four. It takes a quarter of the Pressure, which leaves 8.25 for each passenger, and W2 measured that the solver stamps 2 in 100 wrong at 8. That breaks the Fairness Contract until somebody solves it.

## The day and the run

`Dawn > Train > Board > Dusk > DayOver`. Night comes with the town.

- A run takes `RunOptions`: whether its first day teaches (decision 89) and how many circuits it has. Players get 1, bots get 6. The options are stored with the run.
- On the last evening of a circuit the Auditor's Duty decides. Met: the Auditor is beaten and Debt is cleared. After the last circuit the run is won. Missed: the run is lost, straight after the Board, without a Dusk.
- `Phase.RunOver` holds a `RunOutcome`: `Won`, `Lost` or `None`. The Observation has it, with the few numbers the end screen shows.
- Missing a Local or Freight Duty adds 1 Debt. Each Debt raises the Duties still to come in this circuit by 10 percent, through `QueryKind.Duty`, so that the Maths page shows it as a step.

## Numbers that are stored

Only the owner in the table adds to these lists, and every line also goes to `stored-numbers.txt`.

| List | New | Owner |
|---|---|---|
| `AreaId` | `Auditors = 8` | W1 |
| `StatePart` | `Economy = 401`, `Auditors = 801` | W2, W1 |
| Commands | 401 to 409 | W2 |
| Commands | 208 `ChargeDuty` | W1 |
| `RollPurpose` | `KioskSeals = 401`, `KioskTimetable = 402`, `KioskPress = 403` | W2 |
| `RollPurpose` | `SootCells = 304` | W2 |
| `RollPurpose` | `AuditorOfCircuit = 801`, `AuditorSuit = 802` | W1 |
| `QueryKind` | `CellsPerReflip`, `KioskPrice`, `ScripPaid` | W2 |
| `QueryKind` | `PassengerShare` | W1 |

## Files that two threads need

| File | Rule |
|---|---|
| `RunState`, `Observation`, `AreaList`, `FlowArea`, `Queries` | W2 wires everything in step 1, also W1's empty Auditor area. After that W1 owns `Flow`, and whoever needs a line elsewhere asks |
| `ScoreContext`, `Scoring` | W2. W1 gives the Auditor's rule as data (`BoardLimits`), W2 applies it |
| `Halt.Cli` | One console class for each area, in its own file |
| `docs/DECISIONS.md` | Threads send the Lead the text, the Lead gives the number |
| `content/strings` | The thread that adds a rule writes a plain first text, W9 polishes it |

If two branches raise the rules version, the second one follows "Adding state" in `docs/CORE.md`.

## Saves

From Gate 2 on, every change of the format needs a migration and a test with a real older save (decision 22). So the format has to be calm at the end of this phase. W1 takes a save from every phase of a run for these tests on the day the gate passes.

## Gate 2 passes when

- A complete run of three days works on the Mac and on the phone, won once and lost once, with nobody explaining it.
- Killing the app in every phase, Dusk included, resumes the same state.
- The desk and the Board stand beside hero frames 1 and 2, and the Reviewer scores every row 4 or more.
- It holds the budget of Master 15, measured in an optimised build on the phone and on the Mac.
- W2's report has the shape of Master 6.5: about 5, 50 and 90 percent or more for low, good and perfect play.
- The solver settles every case, also under each of the four Auditors.
- Gate 1 is still owed by the owner (decision 85), and the hand-over says so.

## Rules for every thread

Those of `PHASE-1.md` count here too. In short: read `CLAUDE.md` and `docs/CORE.md`, send the public types first, draft pull requests only, and say what is not tested.
