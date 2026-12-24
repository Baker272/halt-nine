# Phase 1: One Suitcase

The goal is one full day that the owner plays on the phone without being told how, and then wants to play again: Dawn, 4 passengers, the Board, an end screen.

## Who does what

| Brief | Where | Can start | Waits for |
|---|---|---|---|
| [W6 art](W6-phase1.md) | Cloud | Now | Nothing |
| [W1 desk and cases](W1-phase1.md) | Cloud | Now | Item models from W6's first pull request, for the smuggler step only |
| [W2 Board and the case solver](W2-phase1.md) | Cloud | Now | Nothing |
| [W8 sounds](W8-phase1.md) | Cloud | Now | Nothing |
| [W3 voxels](W3-phase1.md), part A | Cloud | Now | Nothing |
| W3, part B | Mac | Now | Nothing |
| [W4 desk and Board scenes](W4-phase1.md) | Mac | After W3 part B | First pull requests of W1 and W2 |

The Mac has 8 GB of memory, so only one thread uses the Unity Editor at a time.

## What is in and what is out

| In | Out until Phase 2 or later |
|---|---|
| Papers, rulebook, Ask, Weigh with lean, Open bag, X-ray, Pry, five stamps | Shake, Tip, Tap and weighing single items, UV lamp, pockets, tuning fork, registry |
| Clean, paper fault, smuggler, liar, in the shares of circuit 1 on every day | Hollows |
| Class A and class B goods | Class C goods and charging duty |
| Citations, Evidence, Soot | The Drawer, seized goods, Suspicion, Scrip, beds |
| Three pulls against the Duty, with the result shown | Debt, collateral, Auditors, shop, losing the run |
| A desk and a Board where everything has weight (`docs/PHYSICS.md` 5) | Physics that changes the town, the weather or the Line Walk |
| 12 seals. At each Dawn the player may take 1 of 3 | Selling seals, presses, timetables |

SETTLE and SEAL exist as stamps. SETTLE is right for clean travellers. SEAL is always wrong, because there are no Hollows yet.

## Rules for every thread

- Read `CLAUDE.md` and `docs/CORE.md` first.
- **Your first pull request is your public types, commands and events, working in the simplest way.** Others wait for it. Send it before you make anything deep or pretty.
- Draft pull requests only. Say in the thread when one is ready. The Lead merges.
- After each merge, update your branch from `main`. If the replay answer changed on both sides, follow "Adding state" in `docs/CORE.md`.
- If your brief and the spec disagree, the brief wins. If either seems wrong, say so instead of working around it.
- **If you are blocked:** say what is missing, stop that part, and carry on with the rest.
