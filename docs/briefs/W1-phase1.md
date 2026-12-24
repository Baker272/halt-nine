# W1, Phase 1: the desk and its cases

Model and effort: Opus 5.6, High.

**Goal.** Four strangers step up, each one can be judged fairly from what the player can see, and a bot proves it 10,000 times.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, `docs/CORE.md`, decisions 19 to 27 and 33 to 36, sections 1, 4 and 5 of `docs/PHYSICS.md`, Master sections 3, 5, 17 and 24, and Appendix C. Findings 1, 2 and 3 of the architecture review explain why this brief looks the way it does.

**You may touch.** `core/src/Halt.Core` except `Board`, `Voxels` and `Modifiers`. your own files in `Halt.Content`, `Halt.Cli` and `Halt.Tests`, and new folders in `/content` with their schemas.

**You must not touch.** `core/src/Halt.Core/Board` except adding flaps through `FlapStock`, `core/src/Halt.Core/Voxels`, `/unity`, `/assets-src`.

## The three layers

1. **Truth**, internal. Who the person really is, what they carry and where, and what is wrong. Made first, then papers, bag and answers are derived from it, then the lie goes in.
2. **Facts**, what can be looked at. Every fact has a `FactRef` that stays the same for the life of the case: where it is (a document, the rulebook, the scale, the bag, the X-ray plate, an answer, the face), which one, and which field. The value is typed (a date, a weight, a place id, a name), never a ready-made sentence.
3. **Knowledge**, stored in the state: which facts have been revealed, which cuts were made, which answers were given, and what is cited.

`Observe()` gives the rulebook, the current passenger's revealed facts, the open bag and plate once paid for, and the results of people already stamped. Facts that exist for a guilty passenger exist for a clean one too. A field that only appears when something is wrong gives the answer away.

## Commands

| Number | Command | Pressure | What it does |
|---|---|---|---|
| 201, 202 | Call, send the train | | Exist already. Calling the next person needs a stamp on the current one |
| 203 | `Weigh` | 1 | Reveals the bag's weight from `Scale.Grams` and its lean from `Balance.Lean`. Both ignore cuts, because cut pieces stay on the plate |
| 204 | `OpenBag` | 1 | Shows the bag without its front and every item in the open room, also one behind another. Nothing from hiding places |
| 205 | `TakeXRay` | 3 | Reveals the `XRayPlate`. Moving through the slices is free |
| 206 | `Cut(face, u, v)` | 2 | Removes a patch at that place. See W3's `Cutter` |
| 207 | `Ask(fact, fact)` | 1 | Two facts that clash. The answer is a new fact |
| 208 | `Cite(fact, fact or none)` | 0 | At most two at a time. Never says whether it is right |
| 209 | `Withdraw(index)` | 0 | Takes a citation back |
| 210 | `Stamp(verdict)` | 0 | Judges, pays out flaps and ends the case |

Costs go in `content/rules/desk.json` and through `Queries.Resolve`, since later seals change them. Repeating a tool that has nothing new to show is refused, not charged.

A stamp gives one event with the verdict, whether it was right, the flaps earned, and **every tell in the case with its facts**, found or missed. That is Contract point 6. Papers and rulebook are free to read and need no command.

The cut event carries the removed boxes, so that falling pieces are the real voxels.

**What the player has not seen is not in the Observation.** Before `OpenBag` that means no packed volume and no list of contents. Hidden things show up only through a cut or on the plate. Unity simulates what the Observation holds, so a hidden weight in there could be felt for free.

## Tells

A tell is a detector: a small class that looks at facts and voxels the player can look at and reports a clash with the facts that prove it. It never reads the truth. The generator decides what to plant, then the detectors must find exactly that.

- **Paper:** at least 6 of the 12 paper tells. Skip the UV one.
- **Goods:** weight against the waybill with the allowance from the rulebook, the lean of the bag against the lean that the visible things explain, something in a hiding place on the plate, contraband in plain sight once the bag is open or cut.
- **Word:** at least 3. The clash between papers and speech must be there before Ask, so that Ask confirms it.
- **Lean:** after `Weigh` and `OpenBag`, every passenger has a free fact "expected lean": `Balance` of the empty catalogue bag plus the open items at their places. `lean_mismatch` fires when the measured lean differs by more than `lean_allowance_grams` on X or Z (start with 150). For a clean bag both are equal to the gram. It does not count as independent of the weight tell, unless goods were taken out to make the weight fit. See `docs/PHYSICS.md` 5.2.
- **Clean:** no detector fires. Some clean people carry one odd but legal detail that a rulebook line clears.

A correct citation is one whose facts match a tell. Pay out by decision 25, values by Master 5.4.

## Records

- On arrival, roll the types for the whole train, then build each case from its seed plus a frozen `DeskContext` (day, tools owned, bulletin). Allow for a queue of people that another system wants on the train.
- Store each case as a record under a `PersonId` that is unique in the run. No voxels in the state: store the bag model, what is packed where and turned how, and the cuts. Rebuild the volume when needed and keep it in memory.
- The view needs three more things: the boxes of the bag's front, so that it can swing (decision 45), the voxels a cut took out in the cut event, since `BagView` fills unseen parts with one material, and the passenger's body, hat and mark as model and rig ids (decision 46).
- Bags are packed from your own list of items. Never scan all models, since booth props and people are models too.
- A passenger's looks are a rig id such as `rig.porter`, from a list in your content.
- Run the fairness check on arrival. If a case fails, build it again with the next index. More than a few tries is a bug, so throw.

## Pull requests, in this order

1. **Public types and commands**, with clean passengers only: two documents, a packed bag, every command working. W4 waits for this one.
2. **Paper faults, smugglers and liars** with their detectors, plus `play` in the terminal with readable papers, so a person can really judge a case there.
3. **The solver** in `Halt.Bots/Solver` is written by W2 (decision 47). Answer its questions and fix what it finds. It sees only the Observation and pays like a player. The test runs 10,000 cases over many seeds and days and checks every point of the Fairness Contract, including that a tell costs 4 Pressure or less with the tools owned. Aim for under 60 seconds on 4 cores.
4. **Variety.** Careful smugglers first (decision 52). Then more names, places, trades, reasons to travel, combinations. A report from the terminal: how often each tell appears, the average cost to solve, and how many cases look alike.

Names, places and stories are invented and belong to Master 3. Type, looks, name and origin are rolled independently of each other, and a test proves that guilt does not follow from any of them.

**Acceptance**

- The solver settles 10,000 of 10,000 cases. No clean case has a detector that fires. Every planted tell is detected.
- A test compares the Observation of a guilty and a clean passenger before any tool is used, and shows that no list length, id or order gives the answer away.
- Saving and loading after any command gives the same state hash and the same Observation.
- Send the output of one full day played in the terminal with each pull request from the second on.
