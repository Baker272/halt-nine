# W1, Phase 2: the circuit, the Auditors, the desk

Model and effort: Opus 5.6, Medium. High for step 3.

**Goal.** Three different days, the last one with a face, and a desk that still surprises on day 3.

**Read first.** `CLAUDE.md`, `PHASE-2.md`, `FUN-phase1.md`, `docs/CORE.md`, Master 4, 5, 7.4 and Appendix B and C, `docs/PHYSICS.md` 6.

**You may touch.** `core/src/Halt.Core/Flow` and `Desk`, a new `core/src/Halt.Core/Auditors`, `/content/rules/desk.json`, `/content/world`, a new `/content/auditors` with schema and loader, `core/Halt.Bots/Solver`, your own files in `Halt.Cli` and `Halt.Tests`.

**You must not touch.** `Board`, `Economy`, `/unity`, `/assets-src`.

## Step 1: the Auditor

- One Auditor for each circuit, rolled from the seed, none twice in a run. `AuditorView` names them from the first Dawn of the circuit, with their rule, so that the player has two days to prepare.
- The rule counts on the third day only.
- An Auditor is content: id, name, text and a list of effects by kind. Code registers the kinds, as with seals.

| Auditor | Effect | Through |
|---|---|---|
| The Stickler | Trios do not score | `BoardLimits` |
| The Grey Man | Everything filed under one suit counts as Soot, flaps of that suit from the pool too. It is rolled from the day and the number of the pull, and shown before pinning | `BoardLimits` |
| The Stopwatch | Only 2 pulls, Duty down 20 percent | `PullsPerTrain`, `Duty` |
| The Smiler | Liars are twice as common, and Evidence whose own suit is Word counts double, whatever it is filed under (decision 101) | `PassengerShare`, `BoardLimits` |

The Smiler is the only one at the desk. The solver has to settle every case on such a day, and the rulebook says that more people lie today.

## Step 2: money at the desk

- **Every money effect of a case is settled when the case closes, and worked out only from the Observation and the rulebook (decision 99).** The purse does not move before. No refusal depends on what is hidden.
- Class C goods: legal once duty is paid, and always declared on the waybill (decision 100). `ChargeDuty` is allowed for everybody at the desk, once for each case, and is judged like a stamp. The sum follows from the waybill and the rulebook. PASS without charging is a wrong stamp when something of class C is declared, and so is charging somebody who owes nothing. The rulebook says both. The conductor's tally leaves duty out, because nothing is wrong with somebody who owes it.
- Cutting an innocent person's bag costs 3 Scrip. The warning comes before the first cut of every bag and always says the same. The cost comes when the case closes. The purse never goes below 0.
- `ChargeDuty` and the cost of damage give amounts to the Economy through one method that W2 offers. The Desk never writes the purse itself.

## Step 3: ways of hiding

This step comes first, because it needs nothing from W2. The research says that sameness is the top complaint about games like this, and the table in `docs/PHYSICS.md` 6.3 is the answer.

Today `Smuggling` knows four ways: packed so that weight and lean fit, in plain sight, hidden, and hidden with a waybill that fits. Two more come now:

| New way | Weight | Lean | X-ray | What the player learns |
|---|---|---|---|---|
| Two loads that balance: the same forbidden thing in two hiding places | Shows | Passes | Two shadows | A level bag is no proof of an honest one |
| Lead lining: a thin box of lead around the thing, in the hiding place | Shows, much too heavy | As it falls | One solid block, no shape inside | The plate says where, only the cut says what |

- The lead is real voxels of a new, very dense material (pillar 4). You may add that one material. The plate adds up density, so look whether the shape inside really drowns in it. If it does not, make the box thicker and leave the plate as it is. The lining is voxels of the hiding place and not a packed thing, or `RefuseOverlap` throws. Lead is soft: at the hardness of steel the solver's two cuts are not enough. It uses the metal sounds. Lead never lies in an honest bag, and the rulebook says so in one line.
- Both use the tells that exist. A new `TellKind` or tool is not part of this.
- All five bags have two hiding places or more. When nothing fits or nothing balances, another way is picked, as `Smuggling` does today.
- Not now: rags, because only Shake would notice them, and goods inside goods, because voxels have to know their owner first (decision 59). W3 builds that beside you.

What counts for every way:

- One way of hiding is one entry in content plus one packer, and `CaseBuilder` picks one after the honest person is complete.
- Every way leaves two independent tells, one of them for 4 Pressure or less.
- `VarietyReport` counts how often two guilty passengers of one run show the same combination of tells. Today it is about 30 in 100. Say what it becomes.
- Every new way keeps careful smugglers as hard to tell from honest people as today. The Reviewer runs probe F once at the end, with fresh seeds.

## Step 4: a new morning each day

- At most one new rule a day, and never on a morning when somebody has something to say.
- The bulletin says what changed since yesterday. A rule keeps its number for the whole run, even when it is off for a day.

**Acceptance.** 10,000 cases on normal days and 10,000 under the Smiler, all settled, in under 90 seconds. Apart from what the conductor's tally allows by elimination (decision 103), nothing in the Observation tells one passenger from another before the tool that finds it: the Reviewer repeats probe F with the tally taken as given. A run resumes in the middle of every step.
