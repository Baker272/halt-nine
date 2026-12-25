# Brief: is it fun?

Goal: a new player understands the first day without help, and wants a fourth day for the desk and not only for the Board.
Owner of this file: the Lead. Rules for all threads: `CLAUDE.md`.

## What we know

One fresh Claude thread played three days in the terminal. It loved catching liars, pinning good catches and the voices. By day 3 the desk was "homework": weigh, open and X-ray every honest bag for nothing, and check four things on every passport. That is one player, no person, and it had read some project notes.

A research thread counted 3,000 first days. Almost everybody brings four or more papers at once, and the rulebook starts with about 74 entries.

## The rule

The desk and the Board get fixed. We do not add content to cover them. What comes after that, in "Next pieces", varies the days and adds no rules to learn.

## Who does what

| Step | Thread |
|---|---|
| Months and years in the rulebook (decision 91), "Not filed" (90), where things really were in a closed case (92), the first day's cast (89) | W1 |
| The wording of all this, short enough for big text | W9, after W1 |
| Sound and picture when the Duty is crossed, "Score it" (93), a count that speeds up, the truth in the bag (92), lamp and panels, a card in big text that shows whole fields | W4 |
| The conductor's tally, and what a stamp pays (below) | W1 for the rules, W2 for the bots that prove them, W4 for the slate |
| Steam and Exhibits (below) | W2 for the rules and the bots, W4 for the screen, W9 for the words |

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

## Steam and Exhibits: why the desk has to matter to the Board

**Why.** The tally took work away and gave no reason to act. On 160 runs of six days every sensible way to play the desk met 73 to 75 percent of the Duties, because the Board only feels how many Evidence flaps come in. Pressure had nowhere to go. A second new player stopped caring by day 4. Measured by the second Fable ticket, and W2 found the same about the suits.

**The rules** (decision 110, on trial until the owner has played).

1. A pull has no free re-flip. A re-flip costs Pressure out of what the desk left over. The price is `reflip_price` in `content/rules/board.json`. It is 8 (decision 111). Pressure that is left when the day ends is gone.
2. Re-flips that a seal or a first run gives are free and are used first.
3. An **Exhibit** is a right stamp with a correct claim on forbidden goods, hidden or open. It gives one pin on top of the three on one pull of that day, two at most on one pull. A claim that a wrong one cancelled earns none.
4. Nothing new is saved. Both follow from the Pressure, the closed cases and the scored pulls.
5. One does not ship without the other. With the price alone, any digging would be a mistake.
6. The tally stays by kind, and a wrong claim still cancels a right one (decision 107). The Fable report would drop that. W2 may measure it, and it only changes on numbers.

**What W2 has to show, on 800 runs of six days, before this is merged.**

- "Every tool on everyone" and "never looks in a bag" both stay at least 5 points below the best way to play the desk.
- Hunting where the tally points is at least 3 points better than searching only when something shows. If not, first try an Exhibit for hidden goods only that is worth two pins.
- **Leaving people on the train does not pay.** A call costs 2, so three people who are never called are worth a re-flip. Somebody who calls only the first half, and somebody who stops calling while a count is above zero, stay at least 5 points below the best. Stopping once every count is at zero is allowed.
- The one-line player stays at least 8 points below the careful one.
- The best player meets about as many Duties as today, 74 percent. Set the price or the later Duties for it.
- A thorough new player on the first day of a first run meets the Duty at least as often as today, 91 percent. Use free re-flips on the first days for that.
- The solver settles every case with no wrong stamp, and guessing without looking stays under half of its flaps.

If one of these can't be met, W2 says which and stops there. No third rule gets added to save the first two.

**Result (PR 109), bots only.** The best way to play the desk meets 75.2 percent of the Duties. Behind it: every tool on everyone by 15.0 points, never looking in a bag by 19.3, calling half the train by 22.0, stopping early by 22.6, the one-line Board by 20.9. A thorough new player meets the first Duty in 99 percent of first runs. All 10,080 cases settle with no wrong stamp. Three things to keep in mind:

- **The limit for hunting over searching is not met.** The report had 3.2 points, but 200 of those runs were the ones the price was tuned on. On 800 fresh seeds the Reviewer measured 2.2 with an error of 0.7, and the limit is 3. It is merged as a trial anyway (decision 113). If players find hunting pointless, the first thing to try is an Exhibit for hidden goods only that is worth two pins.
- Guessing earns 49.3 percent of the solver's flaps on ordinary days. On a very first day it is 59.2, which was accepted with the tally.
- Being thorough costs more from day 3 on: 68 percent of the Duties that day, it was 87. Watch the next two new players there.

**On screen, by W4, after the merge.** The gauge comes along from the desk to the Board and is marked in steps of the price. The re-flip button shows the price, or "free". An Exhibit is a small tag that opens the fourth and fifth pin. A count at zero reads as good news, never as something missing. Every one of them has words for big text and screen readers. W9 polishes the texts.

## Next pieces: a reason to want tomorrow's train

The desk and the Board have their rules now. Both new players stopped caring because day 4 looked like day 2. So these pieces make the days differ. They add no tool, no phase and no new kind of tell. One pull request each.

**The next two players do not wait for them.** They start once the end of the day is drawn, and whatever is merged by then is in.

### 1. Every train has a character (W1, words by W9)

- Each day after the first has a theme, picked from content by the seed, with no repeat within a run. For example market day, a wedding party, a night-shift crew going home, a choir on tour. Six to start with.
- A theme changes the odds of what is there already: purposes, places, belongings, bags and outfits. It never changes the share of guilty people, the costs or the rulebook.
- The evening bulletin names tomorrow's train in one line and Dawn repeats it. Two passengers a day say something about it.
- **Fair.** A theme is public, and it is never a hint about guilt. Smugglers fit in with it as well as honest people do. No theme is about where people come from, what they believe, their body or their age.
- **Done when** every theme settles in the solver with no wrong stamp, and with the names hidden a reader can tell from one day's passengers which theme it was.

### 2. Three seals, three plans (W2, after PR 121)

- The three seals at Dawn ask for different things: no two of them for the same suit or the same row, as long as the rack leaves a choice.
- Each offer says in one short line what it changes about today, such as "Paper belongs in the top row today". The core gives the fact, W9 the words.
- Fat Purse is the weakest of the five new seals. Bring it up to the others with its number alone.
- **Done when** the offers of 1,000 dawns hold to this, and one balance report shows no seal outside the range of the others.

### 3. Two more things to open (W6)

- There are three bags. Add a round hat box and a wooden tool chest, each with at least two hiding places of a kind the others do not have, such as a double lid or a hollow handle.
- Both are heavy enough or light enough to feel different on the scale and to look different on the plate.
- Before you start, ask W1 whether the desk can take a new bag from content alone. If not, the change in `/core` is W1's.
- **Done when** the solver settles its cases with all five bags, and there is a picture of each one closed, open and on the plate.

## The last fixes of Phase 1: what two more players said

Two more Claude players did six days each on commit bc19ba2, on seeds 7730 and 2201. Neither was fully fresh, because project notes had shown them parts of earlier findings. Both wanted a seventh day, one mildly and one with doubts, and more for the Board than for the desk. Both found hunting for contraband clearly worth it. Neither found day 3 too tight.

| What both said | Answer |
|---|---|
| Day 3 was the low point. No bag was wrong, so no tool had a use | Fix 1 |
| Once the tally is used up, the last passengers are free | Fix 2 |
| No seal was offered on day 6, and nothing said why. What filing a flap into the pool does is not clear either | Fix 3 |
| A missed Duty costs nothing. Score over the Duty is worth nothing, so pulls 2 and 3 rarely matter | Phase 2 has both: Debt, and Scrip for every 25 percent over the Duty |
| A full rack ends the choice at Dawn | Phase 2: the Kiosk buys, sells and moves seals |

### Fix 1. Every train has a wrong bag (W1)

- At least one passenger whom the tally counts is a smuggler. If the usual roll gives none, the seed picks one counted seat to become one: somebody with paper faults or a false story if there is one, and an honest person only if not. The shares of everyone else stay as they are.
- The first day of a first run keeps its own cast. Neither this fix nor the next one touches that day. Day 1 of any later run has both.

### Fix 2. One passenger gets on after the count (W1, then W4)

- The conductor counted before the last passenger got on. The tally is right about everybody else and says that one person is missing from it. That person comes to the window last, is rolled from the usual mix, and can be anyone.
- So the tally still allows deductions, the last passenger needs a real look, and the player has to decide how much Pressure to keep for them instead of for re-flips.
- `TallyView` says whether somebody uncounted is still waiting. It stays worked out and not stored. When that case closes, no count changes.
- The rulebook, the platform page and the arrival line say it in words, so that nobody can feel tricked: "One got on after the count." The line that the tally is always right now says whom it is right about. W1 writes plain texts, W9 polishes them.
- W4 puts a fourth mark on the slate and on its small copy.
- The solver treats the last passenger as someone about whom it knows nothing.

### Fix 3. Two lines that were missing (W9)

- At Dawn with a full rack: that five seals are all it holds, in place of the offer.
- Where a flap can be filed into the pool: that it can come up in every later pull.

### Proof, once

- 10,000 cases settle with no wrong stamp at 11 Pressure, and on 2,000 trains the tally equals the detectors for everybody it counts.
- On 1,000 seeds no day from 1 to 6 of a later run has a tally without a wrong bag. W1 reports the share of honest people before and after.
- One balance report by W2 on W1's branch: how the Duties move, and that guessing without looking stays under half of the solver's flaps. If a Duty moves by more than three points, W2 proposes a new number and does not add a rule.

### What this does not answer

- One player filed everything as Goods in the middle column from day 2 on, with Meat Hook and Red Ink, and made 28,728 against 8,400. The other did the same on a diagonal of Coin. Pairs of seals are the first thing W2 looks at in the balance step of Phase 2.
- The lean says little by itself: honest bags were off by up to 136 g and a smuggler by 139 g. That is on purpose, since a lean must never prove guilt. The plate decides.
- Paper faults repeat within a few days. The trains with a character change the mix. If that is not enough, W1 looks at it in Phase 2.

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

The second fresh player still lost interest by day 4. So two more, on different seeds and with pictures from the real game, play six days. They name no confusion that decides a case, do not call the desk homework, still want the next day after day 3, and at least one of them says unasked that they weighed up a tool because of the Board. We say plainly that this is no person and no phone.

**Where that stands.** Both wanted the next day after day 3, one of them barely. One weighed up searching against re-flips unasked. One called the desk a routine. So this is nearly met and not fully, and the three fixes above are the answer. No further round of players comes before Phase 2 (decision 122). The next ones play the whole circuit.
