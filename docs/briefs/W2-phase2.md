# W2, Phase 2: shop, seals, balance

Model and effort: Opus 5.6, Medium.

**Goal.** Money matters: every Dusk has a choice that hurts a little, and the numbers are proven by bots.

**Read first.** `CLAUDE.md`, `PHASE-2.md`, `docs/CORE.md`, Master 4, 6, 7 and Appendix A, decisions 25, 26, 28, 39, 85.

**You may touch.** `core/src/Halt.Core/Board`, a new `core/src/Halt.Core/Economy`, `Modifiers`, `/content/seals`, `content/rules/board.json`, a new `content/rules/economy.json` with schema and loader, `core/Halt.Bots`, your own files in `Halt.Cli` and `Halt.Tests`. In step 1 also the shared files named in `PHASE-2.md`.

**You must not touch.** `Desk`, `Voxels`, `/unity`, `/assets-src`.

## Step 1: the frame (small, send it fast)

Everything wired, working in the simplest way, so that W1, W4 and W7 can start.

- `Phase.Dusk` between Board and DayOver, `RunOptions`, `RunOutcome`, Debt, and the end of the run as in `PHASE-2.md`.
- An empty `AuditorsArea` with its number, the type `BoardLimits`, every new `QueryKind` and the loader hooks, for W1.
- `EconomyState`, `EconomyArea`, and `KioskView` and `PurseView` in the Observation.
- All commands below. The seals on sale at Dusk replace the offer at Dawn (decision 28).

| Number | Command | What it does |
|---|---|---|
| 401 | `BuySeal(offer index)` | Puts it at the right end of the rack. Refused when the rack is full |
| 402 | `SellSeal(rack index)` | Pays half of what the player paid for it, rounded down. A seal that was free sells for 0 |
| 403 | `MoveSeal(from, to)` | Free, also at Dawn and before a pull, because the order counts (decision 26) |
| 404 | `BuyTimetable` | Levels the offered pattern once, by the last column of Master 6.3 |
| 405 | `UsePress(pool indexes, suit)` | Retype: 2 flaps to one suit. Brass and Lead: 1 flap, the suit is ignored |
| 406 | `Sweep` | Removes up to 2 Soot. Refused without Soot |
| 407 | `Reroll` | New seals and a new timetable. 2 Scrip, then 1 more each time that evening |
| 408 | `LeaveKiosk` | Ends Dusk |

All of these work at Dusk only, except `MoveSeal`. Interest is counted when the Board ends, before Dusk opens. Otherwise selling in the morning would raise it, or feed Gold Tooth.

New refusals: `NotEnoughScrip`, `RackIsFull`, `NoSuchFlap`, `NoSootLeft`, `AlreadyBought`.

`PurseView` shows what came in today and why, line by line: the train, over the Duty, interest. No number without its reason.

## Step 2: 24 seals

- Build all 24 of Master Appendix A. Two of them stay off sale while they cannot do anything: Full Bunks needs settlers, Auditor's Tooth needs a second circuit. Content says so with one field (`needs`), not code with a list of names.
- New in the format: a seal that grows (Paper Trail keeps its number in the state), one that copies its right neighbour (Carbon Copy, also a copy of a copy, never a loop), one that changes cells before scoring (Dead Man's Handle), and ones that read the purse (Gold Tooth).
- Everything a seal does appears as a step on the Maths page.
- Rolls for a pull, such as the Soot of Dead Man's Handle, use the day and the number of the pull as their index, never a counter that something else could move.
- The research thread found that players love seals that change a habit more than plain bonuses. If two seals feel the same to a bot and to you, say so and suggest a change. Do not add one.

## Step 3: what an Auditor does to the Board

W1 hands over `BoardLimits`: patterns that do not score, a filed suit that counts as Soot in this pull, and a factor on Evidence by its own suit, not the filed one (decision 101). Pulls and Duty go through `Queries`. Apply it in `Scoring` and show each limit as a step with the Auditor's name.

## Step 4: balance

- Bots that play whole runs of 6 circuits with shop, seals, presses and Auditors, at 55, 70, 80, 90 and 100 percent right stamps. At least 2,000 runs each. Since decision 104 the pay depends on claims too, so every level has a claim rate: the standard is one proven claim in every right case on a guilty passenger, and only that row compares with Master 6.5. One more row never claims. The full report runs by hand, about 15 minutes, and a small version of it is a test.
- A second kind of bot that plans around one seal it owns, because the first simulation called five seals weak partly for want of a plan (Master 6.5).
- `docs/BALANCE.md`: win rates beside Master 6.5, the same for the three days a player gets, which seals the winners held, what each Auditor costs, how much Scrip is left over, and where a bot stops caring. Say what you changed and why.
- The idea of the Fable ticket is in the game on trial: a re-flip costs 8 of the Pressure the train left over (decisions 110, 111 and 113). Report how much of it is spent once there is a shop to win for.
- Pairs of seals come first. Meat Hook with Red Ink and Fat Purse with Red Ink beat everything for two players. The levers are the numbers of a seal, its price and what the shop offers together. Report before you change a second one.
- Find out why the best player met 75 percent of the Duties when the re-flips came in and 83 on the same report later. Seals, day themes and two bags were merged in between. Turn them off one at a time, once each.
- On the first day of a first run, guessing with the likeliest claims earns 59 percent of the solver's Evidence. The limit of 50 is measured on whole runs, where it is 45. One day may stay generous. Say so in the report and do not tune for it.
- Try the suggestion from the research: one of the three seals on sale fits what the player already holds. Keep it only if it makes runs differ more.

**Also check.** Day 1 without a seal has to be winnable for a new player who stamps 3 of 4 right and proves one thing in every right case on a guilty passenger. If it is not, the lever is one free seal at the first Dawn.

**Acceptance.** The golden examples still pass. Random legal commands play 1,000 full runs without getting stuck. A save taken in the middle of a Dusk resumes. No Scrip below 0. Selling and buying in a circle never earns money, also with a free seal and with a discount.
