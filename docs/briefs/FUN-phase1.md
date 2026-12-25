# Brief: is it fun?

Goal: a new player understands the first day without help, and wants a fourth day for the desk and not only for the Board.
Owner of this file: the Lead. Rules for all threads: `CLAUDE.md`.

## What we know

One fresh Claude thread played three days in the terminal. It loved catching liars, pinning good catches and the voices. By day 3 the desk was "homework": weigh, open and X-ray every honest bag for nothing, and check four things on every passport. That is one player, no person, and it had read some project notes.

A research thread counted 3,000 first days. Almost everybody brings four or more papers at once, and the rulebook starts with about 74 entries.

## The rule

The desk and the Board get fixed. We do not add content to cover them.

## Who does what

| Step | Thread |
|---|---|
| Months and years in the rulebook (decision 91), "Not filed" (90), where things really were in a closed case (92), the first day's cast (89) | W1 |
| The wording of all this, short enough for big text | W9, after W1 |
| Sound and picture when the Duty is crossed, "Score it" (93), a count that speeds up, the truth in the bag (92), lamp and panels, a card in big text that shows whole fields | W4 |
| The conductor's tally, and what a stamp pays (below) | W1 for the rules, W2 for the bots that prove them, W4 for the slate |

## The conductor's tally

**Why the desk felt like homework.** Nothing there was a decision. A full check costs 7 of the 11 Pressure for each passenger, so the player looks at everything. A plate on a bag whose owner had clean papers, a clean story and a normal scale found something in 0 of 7,238 cases. The Fable ticket measured this and proposed the cure.

**What it is.** When the train pulls in, the player is told how many passengers have something wrong in their papers, in their bag and in their story. "Papers 2, bags 1, stories 0." It is always right. Looking for something is detective work, looking just in case is homework.

1. When the train arrives, and after every case has passed `Fairness`, count for Paper, Goods and Word the passengers with at least one tell of that suit. The tells come from the detectors, as the judge gets them, never from the generator's list (decision 24). Only tells that today's tools can find count. In Phase 1 the player owns every tool, so this changes nothing yet, but later a count must never promise a hunt that cannot succeed.
2. Somebody with tells in two suits counts once in each. There is no total of guilty people, and nothing says that two counts belong to one person.
3. All counts can be seen from the arrival on, zeros included.
4. "Left" is the same count over the people whose case is not closed. It changes only when a case closes, by a stamp or because the train leaves. The result card shows every tell of that person at the same moment, so it gives away nothing new. No tool, question or claim ever changes it, and no refusal mentions it.
5. It is worked out, never stored: `DeskView.Tally`, in the fixed order of the suits. No new command, no new state, no change to saves. The arrival event carries it for the animation. If the tells are kept in memory for speed, they belong to one run and one train and are worked out again on every load.
6. The rulebook says under "Today": "The conductor's tally counts the passengers with something wrong in their papers, their bag or their story. It is always right."
7. The generator, the fairness check, the costs and the stamps stay as they are.

**Deducing is allowed, on purpose.** When a count reaches zero, nobody left has that kind of trouble. When one bag is left and one passenger, it is that one. This is what the tally is for. It is not a leak, because every player gets the same true numbers at the same time and the rulebook says so. Two things keep it from replacing the desk:

- It says that there is trouble, never what it is. Which stamp is right still follows from what is found: a bag can call for Refuse or for Detain.
- **A right stamp without a correct claim pays one flap only**, in the suit of the passenger type and at the lowest value of the range. With one or two correct claims it pays as before (decision 25). The card says "Right stamp, nothing shown".

**Digging pays.** A correct claim that proves something hidden, or forbidden goods that lay in a hiding place, always earns a flap of the highest value of the range plus the bonus of the circuit, without a roll. This takes the place of the third flap that decision 64 kept in reserve.

**On screen.** A small slate by the window with one row for each suit: its sign and a chalk stroke for each passenger. When such a passenger leaves, a stroke is wiped together with the result card. A row at zero goes faint. No tool is ever greyed out because of it, the player draws the conclusion. On the closed phone it sits in the top bar beside the Pressure. A screen reader and big text get the words.

**Result (PR 90).** The solver that skips what is at zero makes no wrong stamp and spends 4.2 Pressure for each passenger instead of 5.8. Whoever looks at nothing earns 43 percent of its flaps. Guessing the one likeliest claim reaches 59 percent on the very first day, and only for somebody who knows that day's cast, so it stays. Right stamps without any claim now cost 12 to 24 points on each of the first three Duties. So the first day has to teach claiming, and the result card says what a claim would have paid.

**Proof, by W2.**

- 10,000 cases still settle, and the tally equals the detectors on 2,000 trains, before and after a save.
- A solver that skips papers, bag or story when that count is at zero: no wrong stamp at 11 Pressure, and how much it spends (today 5.9).
- A bot that reads nothing and stamps by elimination: it has to earn less than half the flaps of the solver.
- A bot that only calls people, reads nothing and claims two facts at random within a suit whose count is not zero: it has to earn less than half the flaps of the solver too. It earned 49.4 percent on ordinary days and 52.9 on a first day, so **a wrong claim now cancels a right one** (decision 107). With that rule it is 43.5 and 48.0.
- Coin flaps for honest people count in all of these comparisons, with one line on how many more there are each day. Passing the rest unread once every count is zero is allowed.
- The tally is the same after loading a save and after loading a backup.
- `board-report` before and after: the first three Duties move by less than three points, or W2 says what to change.

## The first day's cast

- "This is the first run" goes in when a run starts and lives in the save. It changes what a run does, so the rules version goes up.
- The honest person with few papers comes first, because the first passenger teaches where everything is. The seed decides the order of the other three.
- The solver plays 1,000 first days as a group of their own, besides its ordinary cases.

## What must stay true

- The Duty sounds play when the count reaches the line, never before.
- A pull that did little is over quickly and sounds small. Nothing cheers for a loss.
- One tap never ends a train with people still waiting. Ask first.
- What decides a case can be read somewhere, and the solver reads the same place.

## Done when

A second fresh player, on other seeds and with the terminal game of that day, plays three days, names no confusion that decides a case, and does not call the desk homework. We say plainly that this is no person and no phone.
