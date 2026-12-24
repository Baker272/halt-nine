# W2, Phase 1: the Board

Model and effort: Opus 5.6, Medium.

**Goal.** Three pulls against the Duty, playable in the terminal, with maths that match the golden examples exactly and can always be shown step by step.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, `docs/CORE.md`, decisions 19 to 27, Master sections 6, 17 and 24, and Appendix A.

**You may touch.** `core/src/Halt.Core/Board`, `core/src/Halt.Core/Modifiers`, `/content/seals`, a new `content/rules/board.json`, their schemas and loaders in `Halt.Content`, your own files in `Halt.Cli` and `Halt.Tests`, `core/Halt.Bots/Board` once W1 has added the project. Also one line in `FlowArea.PhaseAfter`, so that the Board follows the Train.

**You must not touch.** `core/src/Halt.Core/Desk`, `core/src/Halt.Core/Voxels`, `/unity`, `/assets-src`.

## Commands

| Number | Command | What it does |
|---|---|---|
| 301 | `Pin(evidence index, cell, suit)` | Before a pull. Files Evidence under any suit. The true suit adds 2 to the value |
| 302 | `Unpin(cell)` | Before a pull |
| 303 | `PullLever` | Fills the other cells from the pool |
| 304 | `SetLock(cell, locked)` | Between flips |
| 305 | `Reflip` | Flips every cell that is not locked or pinned. Twice per pull |
| 306 | `ScoreBoard` | Adds the score to today's total and uses up the pinned Evidence |
| 307 | `FileIntoPool(evidence index)` | Once, after the last pull. Then the Board phase ends |
| 308 | `LeaveBoard` | Ends the Board phase without filing |
| 309 | `TakeSeal(index)` | At Dawn, at most one of the three on offer. Opening the platform without taking one is allowed |

- Cells count from 0 at the top left, row by row.
- The scores of a day's pulls add up. The Board closes early when the total reaches the Duty.
- A pull shuffles the pool with a roll of its own. Before a re-flip, the flaps that will flip go back into the pool. Say in the pull request what happens when the pool runs short.
- Soot has no suit and no value and breaks every pattern.
- Pulls, re-flips, pins and the Duty go through `Queries.Resolve`.
- When the Board phase ends, Evidence that was neither pinned nor filed is archived (decision 39).

## Scoring

`Score(board, rack, context)` is a pure function without rolls. It returns the total and an ordered list of steps: each pattern with its cells, each flap value, each seal with what it added, each multiplier with the total after it. The count-up on screen, the "show the maths" panel and the bots all read that list, and the last step always equals the total.

- Passes run in the order of Master 6.4. Multipliers apply in rack order and round down after each (decision 26).
- Totals use a `Score` type around a 64-bit number, checked for overflow, so Endless can change it later in one place.
- **Write the six golden examples as tests before you write the scoring.** Then test every pattern rule in Master 6.3: runs of 4 and 5, flaps shared between shapes, a flap counting once per pattern, both slant directions, and a board without any pattern.

## Seals

Night Clerk, Meat Hook, Loose Tongue, Fat Purse, Red Ink, Plumb Bob, Crooked Frame, Rubber Stamp, Evidence Locker, Iron Rail, Mixed Freight, Last Whistle.

The seal format today fits only simple counts. Extend it so that content names an effect kind with its parameters and code registers the kinds. Show in the pull request how the other 28 seals of Appendix A would fit, in a short table, without building them. A test compares the numbers in each seal's text with its effects.

## Pull requests, in this order

1. **Public types, commands and events**: a `BoardView` inside the Observation, all commands working, patterns and golden tests, no seals. W4 waits for this one.
2. **The 12 seals** and the Dawn offer.
3. **A simple Board bot** and a report: how often it meets the first three Duties with 0, 4 and 8 Evidence flaps, and with each single seal. Say plainly whether Day 1 feels winnable. The full balance rebuild is Phase 2.

4. **The solver for cases** in `Halt.Bots/Solver` (decision 47). It plays the desk like a careful player: it sees only the Observation, reads the rulebook, pays for its tools, cites and stamps. It never calls the detectors or reads the truth. Start with the papers, the weight and the words, and add lean, plate and cuts as W1 merges them. The test runs 10,000 cases over many seeds and days and checks every point of the Fairness Contract (Master 5.5), including that a tell costs 4 Pressure or less with the tools owned. Under 60 seconds on 4 cores. Report how many cases each tell solves, the average cost, and every case where the solver and the game disagree. Do not bend the solver to match. Tell W1 and the Lead.

**Acceptance**

- All golden examples pass exactly.
- A test runs 100,000 random boards and finds no crash and no step list that disagrees with its total.
- Random legal commands never get stuck. The test exists in `FlowTests`. Keep it green.
- Send the output of one Board phase played in the terminal with each pull request.
