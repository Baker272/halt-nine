# HALT NINE: Master Build Prompt

Working title. A voxel roguelike about running the last customs stop before the safe zone.
Targets: Android (Galaxy Z Fold 8 Ultra first) and macOS (Apple silicon).
Written 2026-12-24 for a multi-agent Claude project. "The owner" is the person who runs the project.

---

## 0. How to use this file

This is the source of truth for the whole build. It lives in the project's Context and, after Phase 0, in the repo at `docs/MASTER.md`.

**Reading order for agents**

- Lead: read everything.
- Everyone else: sections 1, 4, 17, 19 and 24, plus the sections your brief names.

**Three kinds of statement in here**

| Marker | Meaning |
|---|---|
| Rule | Build it this way. Changing it needs a line in the decision log and the lead's approval. |
| Tested | Backed by a simulation or a check that was really run. The result is stated next to it. |
| Start value | A sensible first number. Workstream W2 is expected to tune it. |

If two sections disagree, the lower-numbered section wins and the lead logs the conflict.

**Launch checklist (owner)**

1. Create an empty private GitHub repo named `halt-nine`. Agents cannot create it for you.
2. Create a new project with the Project coordinator on. Add the repo and this file under Context.
3. Paste `halt-nine-project-instructions.md` into Project settings, General, Project instructions.
4. In the same settings, set Threads to Opus 5.6 at High for Phase 0. Drop the default to Medium after Gate 0.
5. Send the kickoff message.

**Kickoff message**

```
Read all of halt-nine-master-build-prompt.md in the project files. You are coordinating the Halt Nine build.

Start one thread only: the Lead, on Opus 5.6 at High effort, for Phase 0. Before it builds anything, have it post a plan that fits on one phone screen: the Phase 0 tasks, the environment check results, the 3 riskiest unknowns, and anything it needs from me.

Then wait for my go.
```

---

## 1. The pitch

You run Halt Nine, the last customs stop on the last working railway. Every day a train pulls in full of people running from something worse than a border. You check their papers, tear open their luggage, and decide who goes through, who goes back, and who gets a bed in your town.

Everything you prove at the desk becomes ammunition. You pin it to a giant split-flap departure board, pull the lever, and the board clatters into patterns that pay the Line what you owe. Miss what you owe on the day the Auditor comes and the trains stop. No trains, no coal. No coal, no lamps. No lamps, and the fog walks in.

### The five pillars

1. **The case is always fair.** Every guilty passenger can be caught with the tools you own. Losing is your call or your gamble, never a hidden dice roll.
2. **Evidence is ammunition.** Good inspecting directly powers the scoring machine. Detective skill and gambling nerve feed each other.
3. **You live with who you let in.** Settlers are real cases you judged. What you missed at the desk shows up later in town.
4. **Voxels are real.** Luggage has a true inside. The X-ray, the pry bar and the hiding places all run on the same voxel data.
5. **One more train.** Any phase can be paused, killed or folded shut and resumed exactly where it was.

If a feature does not serve at least one pillar, cut it.

---

## 2. References: what we take and what we leave

| Reference | Take | Leave |
|---|---|---|
| Papers, Please | Rule changes each day, cross-checking documents, moral weight, a tight desk | Real nations or stand-ins for them, one-mistake family punishment spirals |
| Contraband Police and similar customs sims | Physical searching: cut, pry, weigh, scan | Driving, shooting, first-person walking |
| CloverPit | A machine in a small room, a rising deadline, phone offers with strings attached | Pure luck pulls, demon theming, its symbols and charm names |
| Balatro | Five-slot build, readable maths, boss rules, "numbers go up" payoff | Poker hands, playing cards, jokers, its terms (chips, mult, ante, blind) |
| RimWorld-style colony sims | Traits, needs, relationships, a storyteller that paces trouble | Hundreds of items, deep menus, fiddly priority grids |
| Project Zomboid | Stacked conditions, noise as danger, scarcity, honest obituaries | Zombies, large open map, realistic crafting trees |

**Market check, so we do not build something that already exists.** Airport Contraband (DRAGO entertainment, Windows, October 2026) is already a roguelike customs sim. Quarantine Zone: The Last Check (January 2026) is already "papers plus zombie base", and reviewers called its base management thin. We win on three things they do not have: the Board, luggage with a true voxel inside, and a town made of the exact people you judged. Protect those three above everything else.

**Rule:** never copy another game's art, text, names, UI layout, sounds or item lists. Mechanics are inspiration only.

---

## 3. World and tone

- **The Quiet.** A pale fog that eats sound first and people second. It cannot cross live rail or strong lamplight.
- **Hollows.** Sometimes the Quiet wears a person. It gets the outside right. Scan one and there is nothing inside. In our engine that is literally true: a Hollow is a one-voxel-thick shell.
- **The Line.** The railway company. Polite, relentless, always owed something.
- **Halt Nine.** Your platform, booth, boiler house and a handful of beds. Snow, lamps, brass, bad coffee.
- **The Dispatcher.** A dry voice on the wire who offers you deals.
- **Tone.** Deadpan bureaucratic comedy on top of real dread. Warm lamp against cold fog. Short lines. Nobody makes speeches.

**Content rules**

- Regions, papers, crimes and goods are all invented. The five issuing regions are Vell, Ostrow Flats, Carrick Low, the Salt Parishes and Interior.
- Suspicion is never tied to race, ethnicity, religion, accent, body type, disability, gender or age. A tell is always a fact on paper, an object, a contradiction or a Hollow sign.
- Contraband is fictional. No real drug names, recipes, weapon builds or smuggling instructions.
- No gore. Death is a dark lamp and a name read aloud.
- No children in any harmful event. Children may travel with family and are always cleared with them.

---

## 4. Run structure

```
RUN  = 6 circuits (18 days)
CIRCUIT = 3 days: Local train, Freight train, Auditor train
DAY = Dawn > Train (cases) > The Board > Dusk (shop + town) > Night
```

| Phase | What happens | Length target |
|---|---|---|
| Dawn | Bulletin with today's rule changes, overnight results, needs tick | 20 seconds |
| Train | 4 to 6 passengers, one at a time | 4 to 6 minutes |
| The Board | Up to 3 pulls to meet the Duty | about 1 minute |
| Dusk | Kiosk shop, then the town | 2 minutes |
| Night | One event, or a Line Walk if you choose it | 1 to 3 minutes |

Passengers per train by circuit: 4, 5, 5, 6, 6, 6.

**How a run ends**

- **Lose:** you miss an Auditor's Duty and cannot cover it with collateral, or your officer dies, or the last lamp goes out.
- **Win:** you beat the sixth Auditor. Then choose an ending or continue in Endless.

**Collateral (Rule).** If you miss an Auditor's Duty you may cover the gap from the town: 10 Coal covers 5 percent, 10 Food covers 5 percent, one settler sent to work for the Line covers 15 percent. Settlers sent away do not come back. The game shows their name and one thing you know about them before you confirm.

**Missing a Local or Freight Duty** adds 1 Debt. Each Debt raises the remaining Duties in that circuit by 10 percent. Debt clears when the Auditor is beaten.

---

## 5. The Desk

### 5.1 Pressure, not a stopwatch

The train sits on a head of steam. Each action spends Pressure. When it runs out the train leaves and anyone unchecked goes through unprocessed, which counts as a wrong verdict if they were guilty.

**Rule:** the default mode is turn-based. Real time never costs Pressure. This is what makes it work on a phone, on a bus, with a call coming in. An optional "Live Boiler" mode drains Pressure in real time for players who want the sweat.

Pressure per train = 11 x passengers (start value).

| Action | Pressure | Notes |
|---|---|---|
| Call next passenger | 2 | |
| Read papers, open rulebook, compare two facts | 0 | Reading is always free |
| Ask about a discrepancy | 1 | Tap two facts that clash, then Ask |
| Weigh | 1 | Compare with declared weight |
| UV lamp on one document | 1 | Shows inks, seals, erased lines |
| Open the bag | 1 | Lets you move items around |
| Empty pockets | 2 | |
| Tuning fork | 2 | People damp it. Hollows ring |
| X-ray plate | 3 | Scrub the slice depth for free afterwards |
| Pry or cut | 2 per cut | If the traveller is innocent you owe 3 Scrip for damage |
| Wire the registry | 4 | Confirms one fact with total certainty |

A full check costs more than 11, so you always choose where to look. Every 10 Pressure left at the end becomes 1 Coal.

### 5.2 Passenger types by circuit (start values, percent)

| Circuit | Clean | Paper fault | Smuggler | Liar | Hollow |
|---|---|---|---|---|---|
| 1 | 45 | 25 | 25 | 5 | 0 |
| 2 | 40 | 22 | 23 | 10 | 5 |
| 3 | 40 | 18 | 22 | 12 | 8 |
| 4 | 38 | 16 | 22 | 14 | 10 |
| 5 | 36 | 15 | 22 | 15 | 12 |
| 6 | 35 | 14 | 21 | 16 | 14 |

The first Hollow a new player meets is scripted, on day 4, with the tuning fork handed over that morning.

### 5.3 Verdicts

| Stamp | Right for | Notes |
|---|---|---|
| PASS | Clean travellers. Class C goods once duty is charged | |
| REFUSE | Uncorrected paper faults. Class B goods, after seizing | |
| DETAIN | Class A goods, wanted people, stolen identities | Uses a cell |
| SETTLE | Any clean traveller, if you have a bed | Allowed for anyone, at your own risk |
| SEAL | Hollows only | Drops the shutter and rings the bell. Doing this to a human is the worst mistake in the game |

### 5.4 What a verdict gives you

- **Right verdict on a guilty passenger:** 2 Evidence flaps, value 4 to 7, in the suit that cracked it.
- **Right verdict on a clean passenger:** 1 Coin flap, value 4 to 6.
- **From circuit 3 values rise by 1, from circuit 5 by 2.**
- **Found the problem, wrong stamp:** 1 Evidence flap, nothing else.
- **Wrong verdict:** 1 Soot flap goes into your pool until you clean it out, and a card goes into the Drawer (5.7).
- **Sealing a human:** 2 Soot, minus 2 Nerve for every settler, and a permanent line in your record.

Suits: paper fault gives Paper, smuggler gives Goods, liar gives Word, Hollow gives Body, clean gives Coin.

### 5.5 The Fairness Contract (Rule, enforced by tests)

1. Truth is generated first. Papers, luggage and answers are derived from it. Lies are injected last.
2. Every guilty case carries at least 2 independent tells.
3. At least 1 tell can be found with tools the player owns right now, for 4 Pressure or less.
4. Clean cases contain zero hard tells. They may contain one odd-but-legal detail that the rulebook clears.
5. The rulebook in the player's hand always contains every rule needed that day.
6. After a wrong verdict the game shows exactly what was missed and where.
7. A solver bot plays every generated case. A case the solver cannot settle is a build failure, not a hard case.

### 5.6 Seized goods

For each seized item choose one:

- **Hand it over:** Scrip, by class (A 3, B 2, C 1).
- **Keep it:** it goes to the Storehouse and works in town (medicine heals, tools build, lamps burn). Adds 1 Suspicion.

Suspicion runs 0 to 10. Auditors search the Storehouse with a chance of Suspicion x 8 percent. If caught, lose the goods and 1 Debt starts the next circuit.

### 5.7 The Drawer

Every mistake becomes a dated card the player cannot read, visible as a growing stack in the desk drawer. The storyteller plays each card 1 to 4 days later.

| Mistake | Later |
|---|---|
| Passed someone carrying Class A | An attack down the line, a grieving letter, one supply crate missing |
| Settled a smuggler | Goods go missing, or a black-market offer |
| Settled a Hollow | Every second night one settler loses Nerve or vanishes until you find it |
| Refused someone innocent | A relative arrives with their photograph |
| Detained someone innocent | They stay in the cell, still talking to you |

This is the heart of pillar 3. Do not cut it.

---

## 6. The Board

A wall-sized split-flap departure board, 5 columns by 3 rows. It is the slot machine, the hand of cards and the emotional centre of the game.

### 6.1 Flaps

- Five suits: **Paper, Goods, Body, Word, Coin**. Plus **Soot**, which has no value and breaks patterns.
- Each flap has a suit and a value.
- **Starting pool: 30 flaps**, values 1 to 6 in each suit.

### 6.2 A pull, step by step

1. **Pin.** Place up to 3 Evidence flaps on any cells.
2. **File.** Each pinned flap can be filed under **any suit you like**. Filing under its true suit adds +2 value. You decide what the evidence proves. That is the joke and the strategy.
3. **Pull the lever.** The other cells fill from the shuffled pool.
4. **Re-flip twice.** Before each re-flip, lock any flaps you want to keep. Everything unlocked flips again.
5. **Score.** Pinned Evidence is used up.

You get 3 pulls per train. The train leaves as soon as the Duty is met. Afterwards you may file 1 unused Evidence flap into your pool for good. The rest is archived.

### 6.3 Patterns

| Pattern | Shape (same suit unless noted) | Proof | Weight | Per level |
|---|---|---|---|---|
| Trio | 3 side by side in a row | 10 | 1 | +8 / +1 |
| Quad | 4 side by side | 30 | 3 | +15 / +2 |
| Through Line | full row of 5 | 60 | 6 | +25 / +3 |
| Stack | full column of 3 | 10 | 1 | +8 / +1 |
| Slant | diagonal of 3 | 15 | 2 | +10 / +1 |
| Clean Sheet | a row with all five suits | 30 | 2 | +15 / +1 |
| Crossing | a plus shape of 5 | 40 | 4 | +20 / +2 |

A run of 4 is a Quad only, not also two Trios. A Through Line is only a Through Line. Different shapes can share flaps, and a flap counts once in each pattern it belongs to.

### 6.4 Scoring

```
Proof  = sum of pattern Proof + value of every flap in every pattern
Weight = sum of pattern Weight
Seals resolve in three passes: all +Proof, then all +Weight, then all multipliers
Score  = Proof x Weight x multipliers, rounded down
No pattern at all = the single highest flap value on the board
```

**Golden examples. Put these in the test suite first (Tested).**

| Board | Score |
|---|---|
| Only pattern: Goods Trio of 4, 5, 6 | (10+15) x 1 = **25** |
| Same Trio, pinned, with Evidence Locker | (25 + 2x15) x 1 = **55** |
| Same Trio in the middle row, with Iron Rail | 25 x (1+3) = **100** |
| Only pattern: Paper Through Line of 2, 3, 4, 5, 6 | (60+20) x 6 = **480** |
| Clean Sheet of 2, 3, 4, 5, 6 plus a Paper Slant of 2, 3, 5 | (30+20+15+10) x (2+2) = **300** |
| Previous board with Rubber Stamp and Mixed Freight | 75 x (4+2) x 2 = **900** |

### 6.5 The Duty curve (Tested start values)

| Circuit | Local | Freight (x1.4) | Auditor (x2) |
|---|---|---|---|
| 1 | 800 | 1,120 | 1,600 |
| 2 | 3,600 | 5,040 | 7,200 |
| 3 | 13,000 | 18,200 | 26,000 |
| 4 | 42,000 | 58,800 | 84,000 |
| 5 | 95,000 | 133,000 | 190,000 |
| 6 | 160,000 | 224,000 | 320,000 |

**What was tested.** A bot played 8,000 full runs at each skill level using the rules in this section, the 24 tested seals in Appendix A and the shop in section 7. "Skill" is the share of passengers judged correctly.

| Skill | Bot win rate |
|---|---|
| 55% | 4% |
| 70% | 26% |
| 80% | 53% |
| 90% | 79% |
| 100% | 94% |

**What it taught us**

- An earlier rule forced Evidence to keep its true suit. The bot won more often when it could not pin at all, because off-suit Evidence broke its build. Letting players choose the filing suit fixed that. Do not undo it.
- With pinning switched off, the 80% bot drops from 53% to about 12%. Evidence really is the ammunition.
- Two seals are still too popular in winning racks: One-Track (about 72%) and Evidence Locker (about 70%). Mixed Freight, Gold Tooth, Dead Man's Handle, Cinder Tray and Short Shift are near zero, partly because the bot never plans around them. W2 starts there.

**What it did not cover:** Auditor rules, town penalties, the 16 untested seals, the Wire, presses other than retyping and sweeping, or real people. Expect humans to land somewhere else. Treat this as a starting line.

### 6.6 How it must feel

- Flaps flip in a wave, left to right, with a real clatter that rises in pitch as patterns land.
- When a cell could complete a big pattern it hesitates for 300 ms before settling.
- Scoring counts up pattern by pattern, tapping each flap, then each seal in turn. Speed settings: normal, fast, instant. A tap always skips.
- Beating a Duty by 3 times or more overloads the board: sparks, lamp surge, whistle.
- The maths is always one tap away in plain words. Never hide a number.

---

## 7. Build, shop and trouble

### 7.1 Money

One currency for the run: **Scrip**. Start with 4.

- Local 4, Freight 5, Auditor 7. A missed Duty pays 2.
- Plus 1 for each 25 percent over the Duty, up to 4.
- Plus 1 for every 5 Scrip held, up to 4.

### 7.2 The Kiosk (every dusk)

| Offer | Price | What it does |
|---|---|---|
| 3 Seals | 4 to 9 | Passive rules. Five slots on your rack |
| 1 Timetable | 3 | Levels one pattern up |
| 1 Press | 4 | Changes flaps, for example retype 2 flaps to a suit |
| Sweep | 2 | Removes 2 Soot from the pool |
| Reroll | 2, then +1 each | Refreshes seals and the timetable |

Selling a seal returns half, rounded down.

**Press types:** Retype (2 flaps to one suit), Brass (this flap counts twice in patterns), Glass (adds +4 Weight when it scores, 1 in 4 chance to break), Lead (always stays locked, free), Blank (counts as any suit, value 0), Hollow (counts as any suit, value 8, eats one neighbour when it scores).

### 7.3 The Wire

After each Auditor the phone rings. The Dispatcher offers 3 deals. Pick one or hang up. Every deal has a hook, and the hook is always stated. See Appendix E.

### 7.4 Auditors

Each Auditor announces one rule at the start of the circuit so you have two days to prepare. See Appendix B. Rule: an Auditor may bend scoring or tools, but never break the Fairness Contract.

---

## 8. The Halt (colony layer)

A small voxel town seen from a tilted diorama camera. It must stay readable on the cover screen.

- Buildable area: 24 x 24 tiles, 1 metre each.
- Start with 3 settlers. Hard cap 12.
- Four resources: **Food, Coal, Medicine, Parts**. Nothing else gets a counter.

### 8.1 Settlers

Every settler is a passenger you stamped. Their case file stays with them for the whole run and can be reopened and re-inspected at night.

- **Skill (0 to 5), one main and one minor:** Clerk, Stoker, Cook, Medic, Guard, Tinker, Walker.
- **Traits:** 2 each, from Appendix D.
- **Needs:** Food, Warmth, Rest, Nerve. Each 0 to 10.
- **Ties:** up to 3 relationships (friend, rival, family, sweetheart, owes a debt).
- **Secret:** none, or exactly what you missed at the desk.

At Nerve 3 or lower a settler acts out by trait: hoards, picks a fight, walks the tracks, stops talking. At Nerve 0 they leave on the next train or do something worse.

### 8.2 The town pays the desk back (Rule)

This link is what other games in this space lack. Every job must change the desk or the Board.

| Job | In town | At the desk or Board |
|---|---|---|
| Clerk | Records, Archive | +1 Pressure per level. At level 3 one mismatched field per train is underlined |
| Stoker | Warmth, burns less Coal | +2 Pressure on Auditor trains at level 3 |
| Cook | Stretches Food, lifts Nerve | Flawless train gives everyone +1 Nerve |
| Medic | Heals, treats frostbite | First tuning fork each train is free |
| Guard | Night defence, cells | Detaining dangerous passengers never causes injury |
| Tinker | Builds, repairs | Presses cost 1 less |
| Walker | Leads Line Walks | Sees one item hint per Line Walk stop |

### 8.3 Buildings

| Building | Parts | Effect |
|---|---|---|
| Bunkhouse | 6 | +3 beds |
| Boiler House (start) | upgrade 8 | Heat radius, Pressure +5 per level |
| Kitchen | 5 | Food goes 25 percent further |
| Glasshouse | 8 | +2 Food per day, needs heat |
| Infirmary | 7 | Heals 1 extra wound per night |
| Cells (start, 1) | 4 | +1 cell |
| Workshop | 8 | Unlocks better tools, Brass and Glass presses |
| Storehouse | 5 | +30 storage, cuts an Auditor's search chance by a quarter |
| Lamp Post | 2 | Keeps the Quiet back 4 tiles, burns Coal |
| Fence | 1 per tile | Slows things that walk in |
| Bell Tower | 6 | One free warning per night event |
| Radio Mast | 9 | Preview tomorrow's train mix |
| Canteen | 6 | Nerve recovery, ties form faster |
| Kennel | 5 | The station dog. Sniffs out one bag per train |

**Building is placement only.** Pick a spot, a settler with the skill works on it, done in 1 to 3 days. No wiring, no pipes, no per-wall construction in version 1.

### 8.4 Running costs (start values)

- Each settler eats 1 Food per day. So do you.
- Boiler burns 2 Coal per day in circuit 1, plus 1 more per circuit.
- Every 3 lamps burn 1 Coal per night.
- Trains that meet their Duty deliver Food and Coal. Missed Duties deliver half.

---

## 9. Survival

### 9.1 You are a body too

The officer has Food, Warmth, Rest, Nerve and Wounds. Problems show as small condition badges with a plain sentence on tap.

| Condition | Effect |
|---|---|
| Hungry | -3 Pressure per train |
| Cold hands | Prying costs +1 |
| Exhausted | One fewer re-flip on the first pull |
| Shaken | One random passenger answer is hidden until you ask twice |
| Wounded | -10 percent Pressure until treated |

**Rule:** conditions change resources and options. They never blur text, shake the screen or make the game harder to read.

### 9.2 The world gets worse on a schedule

- Temperature drops every circuit.
- The Quiet's edge moves 1 tile closer every circuit. Lamps push it back.
- Food crates get smaller from circuit 4.
- The bulletin always says so the day before.

### 9.3 Noise

Anything loud in town after dark (building, fights, alarms) adds Noise. High Noise draws Hollows to the fence. Quiet play is safe play.

---

## 10. Night

### 10.1 The storyteller

One system decides what happens and when. It keeps a tension score from recent losses, resources, Nerve and Debt, and aims for a rhythm: press, release, press harder.

Three personalities, chosen at the start:

- **The Timetable:** steady, fair, rising.
- **The Backlog:** long calm stretches, then everything at once.
- **Dead Air:** genuinely unpredictable. For people who ask for it.

Rules: at most one major event per night. Never a major event the night after a settler dies. Drawer cards play before random events. Every event offers at least 2 choices, and one of them must be possible with zero resources.

### 10.2 Line Walk (optional, high risk)

Take a handcar down the rails into the Quiet for supplies. You bring one settler and one tool.

- A route has 3 stops: safe, better, best. After each stop, choose to go on or go home.
- Each stop is a small turn-based voxel scene, 16 x 16 tiles.
- You carry 12 weight.
- **Noise 0 to 100.** Step 1, run 2 tiles 3, open 2, pry 8, smash 15. At 30, 60 and 90 the fog closes in by 1, 2 and 3 tiles per turn.
- Touching the fog costs 2 Nerve. Zero Nerve means that person does not come back.
- You can leave from the handcar at any time and keep what you carry.

A walk should take 2 to 4 minutes. This is the Project Zomboid slice of the game: greed, noise and a bag that is too small.

---

## 11. Modes, meta and endings

- **Full Line:** 6 circuits. The real game.
- **Short Shift:** 3 circuits, faster rewards. The phone session mode.
- **Endless:** after a win, Duties grow by x1.9 per circuit (start value).
- **Daily Train:** one shared seed per date, one try, local results only.
- **Practice Desk:** cases only, no loss.

**Meta progression unlocks variety, never raw power.**

- **The Archive:** new seals, Auditors, events and passenger stories, unlocked by doing specific things.
- **Postings:** 8 starting officers with different racks, pools and problems. Examples: *The Transfer* (starts with a wrong name on file), *The Widow* (one strong settler, no beds), *The Reformed* (starts with 3 kept contraband items and Suspicion 5).
- **Winters 1 to 8:** stacking difficulty, one new rule each.
- **Obituaries:** every lost officer gets a short, honest, specific page built from the run's event log.

**Endings:** Keep the Halt (the town votes on whether you stay). Take the Train (you become a passenger, and the last inspector is a stranger using your rulebook). Open the Line (needs a secret chain across several runs).

---

## 12. Controls, layouts and accessibility

### 12.1 Screens

Design all four from the first playable build. Nothing is "ported later".

| Layout | Size | Arrangement |
|---|---|---|
| Fold, cover screen | 1080 x 2520 | Passenger on top third, desk below, stamps in thumb reach |
| Fold, inner screen | 2504 x 2256, near square | Window left, desk right, rulebook docked |
| Fold, half open on a table | inner screen split at the hinge | **Passenger and Board on the upright half, desk on the flat half.** The signature phone moment |
| Mac | 16:10, 16:9, ultrawide | Full booth in view, everything docked |

- Folding or unfolding mid-drag must never lose state or restart the app. Unity 6.7 has a folding feature API for Android (`AndroidApplication` and `AndroidFoldingFeature`). Check the 6000.7 manual page "Large screen and foldable device support" before writing any native plugin.
- Keep interactive things off the hinge area.

### 12.2 Input

- Touch: drag papers, drag stamps, pinch to zoom, two taps to link clashing facts, long press to explain anything.
- Mac: mouse plus keyboard. 1 to 5 for stamps, Q W E R for tools, Space for lever, Tab for rulebook.
- Gamepad comes for free if input goes through actions. Support it in Phase 5.
- Touch targets at least 48 dp. Everything reachable one-handed on the cover screen.

### 12.3 Accessibility (Rule, not polish)

- Every suit has its own shape and texture as well as colour.
- Text scales to 200 percent without clipping.
- Left-handed desk, reduced motion, no-flash, hold instead of drag, haptics off.
- The tuning fork has a visual waveform and a haptic version. Audio is never the only tell.
- Assist mode: more Pressure, softer Duties, no shame text.

---

## 13. Art direction

**One sentence:** a museum diorama lit by one warm lamp while something pale leans on the glass.

**Palette**

| Role | Hex |
|---|---|
| Night | #1B2430 |
| Steel | #3C5468 |
| Fog | #8FA9B5 |
| Paper | #E9EDE6 |
| Lamp | #F2B84B |
| Signal red | #C4512D |
| Verdigris | #5E7F4B |
| Wood | #6B4A32 |
| Hollow light | #DDF3F0 |

Suit colours, colour-blind friendly: Paper #56B4E9, Goods #E69F00, Body #CC79A7, Word #009E73, Coin #F0E442, Soot #2B2B2B.

**Look rules**

- Voxels stay crisp. No smoothing filters, no noise textures pretending to be detail.
- Quality comes from light: baked-in corner shading, one strong warm key light, cold fill, soft fog, bloom only on lamps and the Board.
- Shallow depth of field so scenes read as miniatures. Off in the town view on low quality.
- The Board, stamps, lever, lamp and tuning fork are hero props. They may use bevelled Blender models with brass and enamel materials, as long as they sit comfortably beside voxels.
- Passengers are built from parts: 9 rigid voxel segments, strong silhouettes, readable hats and luggage. Faces are simple and expressive through posture.
- No default Unity materials, fonts, skyboxes or UI anywhere, ever, including in prototypes shown to the owner.

**Three hero frames.** W6 produces these as still renders in Phase 1. Once the owner approves them they are the look target for everything after:

1. The booth at dusk, a passenger waiting, a suitcase open under the lamp.
2. An X-ray plate glowing with something wrong inside the lining.
3. The town from above in snow, lamps on, the Quiet at the fence.

---

## 14. Voxel technology

Physics across the whole game is planned in `docs/PHYSICS.md` (decisions 33 to 37).

**Decision:** build a focused voxel layer inside Unity. Do not write a standalone engine. We need volumes, meshing, cutting and X-ray, and Unity already gives us rendering, input, audio and both platforms.

### 14.1 One material table drives everything

Each voxel is one byte: a material id. One table gives each id its look **and** its behaviour.

| Field | Used by |
|---|---|
| Colour ramp, smoothness, metallic, glow | Rendering |
| Density 0 to 255 | X-ray, weighing |
| UV response | UV lamp |
| Hardness | Pry and cut cost |
| Sound set | Taps, cuts, footsteps |
| Class | Contraband rules |

This is why the X-ray can never lie: it reads the same bytes the bag is made of.

### 14.2 Scales

| Thing | Voxel size | Typical volume |
|---|---|---|
| Luggage and desk objects | 0.5 cm | up to 128 x 64 x 96 |
| Characters | 2.5 cm | 9 parts, about 32 x 80 x 24 in total |
| Town and Line Walk | 10 cm | chunks of 32 x 32 x 32 |

### 14.3 Required features

1. **Volume type** with palette, compact save format and exact equality tests.
2. **Mesher:** greedy meshing plus baked corner shading, on worker threads with Burst and the Mesh API's native data path. Remesh only touched chunks.
3. **Cutting:** remove a box or a plane of voxels, spawn debris, remesh. Undo is not needed.
4. **X-ray:** march through the volume adding up density, map to false colour, with a slice slider. Hollows show a thin shell and nothing else.
5. **Hiding places are geometry:** false bottoms, hollow heels, thick book covers, double walls. The generator carves them. There is no "contraband found" flag that is separate from the voxels.
6. **Importer** for the recipe format in 14.4, so no agent hand-places voxels in the Editor.

### 14.4 Asset pipeline

```
recipe (Python, text, in git)
  > voxel volume (.vox plus metadata)
  > Unity importer (game asset)
  > Blender headless (turntables, icons, contact sheets, hero prop export)
```

- Assets are code. Every model can be regenerated from its recipe and a seed.
- Every batch produces one contact sheet image so the owner can approve art from a phone.
- Blender also handles bevelled hero props and the three hero frames.

---

## 15. Rendering and performance budgets

- URP on Unity 6000.7. Vulkan on Android, Metal on Mac.
- Forward+ lighting, SRP Batcher, instancing for repeated parts, render scale with URP's built-in upscaling.
- Fog: layered cards plus height fog. No heavy volumetrics on phone.
- **Surface Cache Global Illumination** is new in Unity 6.7 (December 2026). It needs compute support and costs video memory. Use it on Mac High behind a setting. Do not enable it on phone until W3 has measured it on the real device.
- The Quality menu shows plain choices: Phone Battery, Phone Pretty, Mac, Mac Showcase.

| Budget (targets, measure on device) | Fold, inner screen | Mac mini |
|---|---|---|
| Frame rate | 60 steady, 120 optional at the desk | 60 at native, 120 if free |
| Main thread | under 6 ms | under 6 ms |
| GPU | under 11 ms | under 11 ms |
| Triangles on screen | under 600 thousand | under 2 million |
| Batches | under 250 | under 500 |
| Memory | under 1.2 GB | under 2.5 GB |
| Resume from background | under 2 seconds | under 1 second |
| Install size | under 400 MB | under 800 MB |

**Heat test:** 20 minutes of continuous play on the Fold with no drop below 50 fps.

Judge performance on optimised, non-debug builds only.

---

## 16. Audio and haptics

- **The split-flap board is the lead instrument.** At least 24 flap samples, pitched and layered by pattern size.
- Stamps, lever, steam, suitcase latches, paper, wind, distant rail, tuning fork.
- The Quiet is heard as absence: as it nears, high frequencies and room tone drop out.
- Music is sparse: low strings, harmonium, wood percussion, a radio two rooms away. It thickens with tension and stops completely for the last flap of a deciding pull.
- Sounds are synthesised or recorded by us, or come from CC0 sources or from packs whose licence allows it. Every file gets a row in `docs/ASSET-LICENSES.md`. No row, no merge.
- Haptics: a light tick per flap wave, a firm thunk per stamp, a buzz pattern for the tuning fork.

---

## 17. Architecture

### 17.1 The big rule

**The whole game runs without Unity.** Rules, cases, scoring, town, events and saves live in a plain C# library. Unity only shows it and sends it input.

Why this matters for a team of agents: cloud threads can build, test and even play the full game in a terminal with no Editor, no GPU and no licence. Unity work can then focus on feel.

```
/core
  Halt.Core        rules and state, no UnityEngine, no floats in rules
  Halt.Content     loads and validates JSON content
  Halt.Bots        solver bot, build bot, random bot
  Halt.Cli         play and simulate the game in a terminal
  Halt.Tests
/unity/HaltNine
  Packages/com.haltnine.core    points at /core source
  Packages/com.haltnine.voxel   volumes, mesher, cutting, X-ray
  Assets/Game                   presentation, UI, audio, input
/content           JSON: seals, auditors, events, rules, names, strings
/assets-src        Python recipes and Blender scripts
/tools             validators, contact sheets, build scripts
/docs              MASTER.md, briefs, decisions, licences, gate reports
```

### 17.2 Core rules

- **Commands in, events out.** Every player action is a command object. The core checks it, changes state and returns a list of events. The view plays the events. Nothing else changes state.
- **Same seed plus same commands gives the same run.** On every platform, every time.
- **Separate random streams** for cases, board, shop, events and names, so rerolling the shop never changes tomorrow's passengers. Never use `System.Random` or `UnityEngine.Random` in rules.
- **Whole numbers only.** Multipliers are stored in thousandths. Scores are 64-bit, and Endless switches to a big-number type before overflow.
- **Content is data.** Adding a normal seal, event or Auditor should need a JSON entry and maybe one small effect class. It never needs a scene edit.
- Core must compile under both the .NET SDK and Unity's compiler. Confirm in Phase 0 which C# version 6000.7 supports and pin it.

### 17.3 Saves

- Save after every command at phase boundaries and whenever the app loses focus.
- A save is a snapshot plus the commands since, compressed, with a checksum, a version number and 3 rolling backups.
- Killing the app at any moment loses at most one action.
- Saves move between phone and Mac as one exported file. No account and no server.
- Every version bump ships with a migration test using a real older save.

### 17.4 Example data

```json
{
  "id": "seal.crooked_frame",
  "name": "Crooked Frame",
  "text": "+3 Weight for each Slant.",
  "price": 6,
  "rarity": "uncommon",
  "effects": [
    { "pass": "add_weight", "per": "pattern", "pattern": "slant", "amount": 3 }
  ],
  "unlock": null,
  "tested": true
}
```

```json
{
  "id": "case.example",
  "truth": { "type": "smuggler", "item": "goods.bottled_hush", "class": "A" },
  "tells": [
    { "kind": "weight_mismatch", "tool": "scale", "cost": 1, "suit": "goods" },
    { "kind": "void_in_density", "tool": "xray", "cost": 3, "suit": "goods" },
    { "kind": "story_conflict", "tool": "ask", "cost": 1, "suit": "word" }
  ],
  "correct_verdict": "detain",
  "min_cost_to_solve": 2
}
```

---

## 18. Environments: what is real and what must be checked

Checked on 2026-12-24 from a Claude cloud workspace and the owner's Mac. The project's own cloud environment may differ, so Phase 0 repeats this check.

| Fact | Status |
|---|---|
| Mac mini, Apple silicon, Unity **6000.7.1f1** installed through Unity Hub | Seen on the Mac |
| Blender installed on the Mac | Seen on the Mac, version not checked |
| Android Build Support module in the Mac's Unity | **Unknown. Check first** |
| Cloud: 2 CPU cores, about 7 GB memory, about 60 GB free disk, no GPU | Measured |
| Cloud: .NET SDK installs and runs | Tested, SDK 10.0.405 |
| Cloud: Blender as a Python module (`pip install bpy`, 5.3.1, Python 3.13) renders with no screen and exports GLB | Tested |
| Cloud: Unity's download, package and licence hosts, Google's Android SDK host, NuGet, PyPI and npm answer | Tested |
| Linux Editor 6000.7.1f1 exists: about 4.2 GB to download, 9.4 GB installed, Android module about 5.1 GB more | Seen in Unity's release list, not installed |
| Unity Personal licence needs a browser sign-in by the owner | From Unity's CLI guide |

### Where each job runs

| Job | Where |
|---|---|
| Core rules, bots, content checks, terminal play | Cloud |
| Voxel recipes, contact sheets, icons, hero props, still renders | Cloud, with Blender headless |
| Sound synthesis | Cloud |
| Unity scenes, shaders, play-mode checks, APK and Mac builds | **A local thread on the Mac** |
| Real performance and feel | The owner's Fold and Mac |

**Setting up the Mac thread (owner, once).** In the Claude desktop app, set Remote Control to allow new sessions and add the repo folder to its Folders list. Then ask the project to "work locally" for Unity tasks. That thread is a normal Claude Code session on the Mac, so it can run Unity's command line tool. Turn on "Keep computer awake" while it works. The Mac thread does not load project memory, so everything it needs must be in the repo.

**Optional:** Unity in the cloud for compile checks and Edit Mode tests. Only try this after the Mac path works. Memory is tight and the licence step needs the owner.

**One Unity writer at a time.** Two threads must never have the same Unity project open in the same folder. Use worktrees.

---

## 19. The team

### 19.1 Model policy

- Default to the newest version in each family. Older versions are for second opinions and for when limits hit.
- Fallback order: Opus 5.6 then 5.5. Sonnet 5.6 then 5.5. Fable 5.2 then 5.1 then 5.
- **Fable is used by ticket only.** On a Pro plan Fable runs on paid usage credits instead of the plan's normal limits, so the owner approves each ticket. If the owner says Fable costs nothing extra on their plan, promote the Lead to Fable 5.2.
- **Effort starts at the level in the table.** Raise it one step after two failed attempts at the same problem. If High on the assigned model fails twice, move up one model family. Drop back once it is solved.
- **Never more than 3 threads at once** unless the owner says so. One of them may be the Mac thread.

| Effort | Use it for |
|---|---|
| High | Architecture, rules everything depends on, shaders and meshing, hard bugs, gate reviews |
| Medium | Normal features, UI, systems with a clear spec, writing with a voice |
| Low | Bulk content entry, contact sheets, builds, file moves, docs, repeat runs |

### 19.2 Workstreams

| ID | Job | Model | Effort | Owns |
|---|---|---|---|---|
| L | Lead and integrator | Opus 5.6 | High for Phase 0 and gates, Medium for merges | Repo rules, briefs, merges, decision log |
| W1 | Core rules, cases, saves | Opus 5.6 | High in Phases 0 and 1, then Medium | `/core` except the Board |
| W2 | The Board, economy, bots, balance | Opus 5.6 | Medium | Board, shop, `Halt.Bots`, balance reports |
| W3 | Voxel layer, X-ray, rendering, performance | Opus 5.6 | High | `com.haltnine.voxel`, render settings |
| W4 | Desk feel: tools, stamps, camera, juice | Opus 5.6 | Medium | Desk and Board scenes |
| W5 | Town, survival, storyteller, Line Walk | Opus 5.6 | Medium | Town rules and scene |
| W6 | Art pipeline and models | Sonnet 5.6 (Opus 5.6 for the hero frames) | Medium, Low for batches | `/assets-src` |
| W7 | UI, layouts, accessibility | Sonnet 5.6 | Medium | UI Toolkit screens, all four layouts |
| W8 | Audio and haptics | Sonnet 5.6 | Low, Medium for the Board and the Quiet | Audio |
| W9 | Content and writing | Sonnet 5.6 | Medium for voice, Low for data entry | `/content` |
| W10 | Mac build and device QA | Sonnet 5.6 | Low | Builds, smoke tests, perf captures |
| R | Reviewer | Opus 5.5 | High | Reviews pull requests from W1, W2, W3 and W5 |

The reviewer is a different model version from the authors on purpose, so it is less likely to share their blind spots.

### 19.3 Fable tickets (four, each needs the owner's yes)

1. **After Phase 0:** attack the architecture. What will hurt in Phase 4?
2. **After Phase 1:** play the build log and screenshots. Is the core loop fun? What is the one change that matters most?
3. **After Phase 3:** find the broken combos and dead systems across desk, Board and town.
4. **Before release:** full adversarial review.

Each ticket is one thread, Fable 5.2, High effort, read-only, one page of findings ranked by impact.

### 19.4 Every brief contains

Goal in one sentence. Files it may touch. Files it must not touch. Interfaces it relies on. Acceptance tests. What to do if blocked. Model and effort.

---

## 20. Phases and gates

Ship something playable at every gate. The owner plays it and says go, change or stop. **No phase starts until the owner says go.**

### Phase 0: Foundation

Lead alone, then W10 for the first device build.

- Repeat the environment check and write `docs/ENVIRONMENT.md`.
- Repo, folder layout, `CLAUDE.md`, briefs, decision log, content schemas.
- Core skeleton with one command, one event, one save, one replay test.
- Light CI: core tests and content checks only. Do not spend GitHub Actions minutes on Unity builds.
- Signing key created on the Mac by the owner's thread, kept out of git, backed up by the owner. Same key for every build so updates install over the top.

**Gate 0 passes when:** `dotnet test` is green in the cloud, a lit rotating voxel suitcase runs on the Fold and on the Mac at 60 fps, and folding the phone does not restart it.

### Phase 1: One Suitcase

W1, W2, W3 and W4 build. W6 delivers the three hero frames. Never more than 3 threads at once.

- One full day: Dawn, 4 passengers, Board, end screen.
- Paper checks, open bag, scale, X-ray with slice slider, pry, five stamps.
- 12 seals, no shop. All golden scoring tests.
- The solver bot passes 10,000 generated cases.

**Gate 1 passes when:** the owner plays one day on the phone without being told how, and wants to play a second one. If not, fix the loop. Do not add content to hide it.

### Phase 2: One Circuit

- Three trains, Debt, shop, 24 seals, 4 Auditors, win and lose, resume from kill.
- All four layouts, including half-open mode.
- Final look for the desk and Board. Real audio for the Board.
- W2 rebuilds the balance test in `Halt.Bots` and publishes a report. The result should have the same shape as section 6.5: about 5 percent, 50 percent and 90 percent or more for low, good and perfect play.

**Gate 2 passes when:** a complete 3-day run works on both platforms, looks like hero frames 1 and 2, and holds the performance budget.

### Phase 3: The Halt

- Town, 12 settlers, jobs, needs, 8 buildings, running costs, conditions.
- SETTLE is fully live, with case files that follow people.
- Storyteller, the Drawer, 12 events.

**Gate 3 passes when:** the owner can tell a story about one specific settler that starts at the desk and ends in the town.

### Phase 4: Full Line

- 6 circuits, 12 Auditors, 40 seals, all presses, the Wire, 24 events, 14 buildings.
- Line Walk.
- Postings, Archive, Winters, endings, Daily Train, Endless.

**Gate 4 passes when:** bots finish 1,000 full runs with no crash, no stuck state and no unsolvable case, and the owner has finished or lost at least one full run.

### Phase 5: Make it shine

- Onboarding through play. No text walls. The first 3 days teach everything.
- Performance, heat test, install size.
- Accessibility pass, gamepad, final audio mix.
- Bug bash, save migration tests, credits and licences.

**Gate 5 passes when:** every budget in section 15 is measured and met or signed off by the owner, there are no known crashes, and all visual scorecard axes score 4 or better.

### If scope has to shrink, cut in this order

1. Open the Line ending
2. Gamepad
3. Daily Train
4. Line Walk (ship as a menu choice with dice and text first)
5. Winters above 4
6. Three of the six press types

**Never cut:** Fairness Contract, Evidence filing, true voxel X-ray, the Drawer, instant resume.

---

## 21. Testing

| Test | What it proves |
|---|---|
| Golden scoring | The maths matches section 6.4 exactly |
| Replay | Same seed and commands give the same hash on cloud, Mac and Android |
| Solver | Every generated case obeys the Fairness Contract |
| Build bot | Win rates by skill. Pick and win rate of every seal |
| Chaos bot | Random legal commands never crash or get stuck |
| Kill test | App killed at 50 random moments resumes correctly |
| Content check | Every id resolves, every string fits, every effect exists |
| Layout shots | Screenshots of each main screen in all four layouts, compared to the last approved set |
| Visual scorecard | Unity's `craft-game-floors` board, with frames attached |

**Balance alarms.** W2 opens an issue when a seal appears in over 60 percent of winning racks or under 5 percent, when one circuit causes over 35 percent of deaths, or when the gap between 55 and 90 percent skill falls under 50 points.

**A pull request is done when** tests pass, the author ran the thing and says what they saw, new content has checks, visual work has a screenshot, and the summary is five lines or fewer.

---

## 22. Handing builds to the owner

After every gate and every meaningful build:

- An APK that installs over the last one, plus a Mac app built on the Mac.
- A version number that goes up every time.
- A checklist of 5 things to try, in plain words, each under a minute.
- What is known to be broken.
- One question at most.

The owner reports with screenshots, voice or rough words. The Lead turns that into tickets for the right workstream. Do not ask the owner to file issues.

---

## 23. Risks

| Risk | Early sign | Response |
|---|---|---|
| Too many systems, none fun | Gate 1 feels like work | Stop. Fix the desk and Board only |
| Case generator gets repetitive | Owner predicts tells by day 5 | Add combinations and stories before adding types |
| One seal decides every run | Balance alarm | Nerf the number first, the rule second |
| Agents break each other's work | Merge conflicts in shared files | Interfaces first, one owner per folder |
| Phone runs hot | Heat test slides | Lower render scale, then fog, then depth of field |
| Unity 6.7 is two weeks old | Odd Editor bugs | Pin 6000.7.1f1. Update patch versions only at gates |
| Usage limits stall threads | Threads waiting | Fewer threads, lower effort, keep work pushed |
| Work lost when a cloud sandbox resets | Uncommitted changes | Commit and push at every stopping point |

---

## 24. Guardrails

- **Money:** no ads, no purchases, no loot boxes, no real-money anything. The Board is a scoring machine. It never shows real currency or casino language.
- **Privacy:** works offline. No analytics leave the device. Debug telemetry is a local file the owner can choose to share.
- **No AI calls inside the game.** All text is written or assembled from templates.
- **Secrets:** no keys, passwords, licence files or signing keys in git, logs or chat. The owner signs in to Unity personally.
- **Identity:** no real names, emails or device ids in commits, code, credits or test data.
- **Originality:** every name and line is ours. Everything the rules read (bags, goods, papers, people, whatever can be weighed, X-rayed or cut) is a Python recipe in `/assets-src`. What only the eye or ear gets, such as effects, shaders, textures, sounds, fonts and backdrops, may also come from packs whose licence allows it, when it fits the approved look. Pack files under a store licence never go into git. Whatever we did not make has a row in `docs/ASSET-LICENSES.md`.
- **Money and accounts are the owner's.** No agent buys assets, creates accounts or accepts terms without a clear yes.
- **Publishing:** nothing goes to a store or public page without the owner. A quick search found no game called Halt Nine. That is not a trademark check, so do a proper one before going public.

---

## 25. Decisions already made for you

The owner can flip any of these with one sentence. The Lead logs it.

| Decision | Why |
|---|---|
| Unity with a custom voxel layer, not a new engine | Both platforms, real graphics, far less risk |
| Fog and Hollows, not zombies | The zombie checkpoint already exists |
| Trains | Gives us rounds, deadlines, supplies and a departure board in one idea |
| Turn-based Pressure by default | Phones get interrupted |
| Private repo named `halt-nine` | Can go public later |
| Offline single player | Fewer moving parts |
| English first, all strings in tables | Translation stays possible |
| New project, separate from any other game in progress | Clean start, no shared code or art |

---

# Appendix A: Seals

**Tested** (numbers were in the simulation)

| Seal | Price | Effect |
|---|---|---|
| Night Clerk | 4 | +4 Proof per Paper flap in a pattern |
| Meat Hook | 4 | +4 Proof per Goods flap in a pattern |
| Cold Thermometer | 4 | +4 Proof per Body flap in a pattern |
| Loose Tongue | 4 | +4 Proof per Word flap in a pattern |
| Fat Purse | 4 | +4 Proof per Coin flap in a pattern |
| Red Ink | 5 | +4 Weight per Trio |
| Long Goods | 6 | +6 Weight if a Quad or Through Line scores |
| Plumb Bob | 5 | +3 Weight per Stack |
| Crooked Frame | 6 | +3 Weight per Slant |
| Rubber Stamp | 6 | +1 Weight per pattern |
| Last Whistle | 6 | x2 on the third pull |
| Cinder Tray | 5 | +5 Weight per Soot on the board |
| Short Shift | 6 | x3 if two or fewer patterns score |
| One-Track | 7 | x1.25 if every scoring flap is one suit |
| Mixed Freight | 7 | x2 if three or more suits score |
| Double Punch | 6 | The highest flap in each pattern counts again |
| Auditor's Tooth | 6 | +2 Weight per Auditor beaten |
| Paper Trail | 7 | Gains +1 Weight for good each time a pull scores 4 or more patterns |
| Evidence Locker | 7 | Pinned flaps add their value two more times |
| Iron Rail | 5 | +3 Weight per pattern lying fully in the middle row |
| Dead Man's Handle | 8 | x1.75, but 3 random cells turn to Soot every pull |
| Gold Tooth | 5 | +1 Weight per 4 Scrip held, up to 6 |
| Carbon Copy | 9 | Copies the seal to its right |
| Full Bunks | 6 | +1 Weight per settler |

A Clean Sheet counts as all five suits for One-Track and Mixed Freight.

**Untested** (W2 must simulate before Phase 4)

| Seal | Price | Effect |
|---|---|---|
| Reading Glasses | 5 | First X-ray each train is free |
| Soft Voice | 4 | First 2 questions each train are free |
| Ring of Keys | 7 | +1 re-flip per pull |
| Fourth Pin | 9 | Pin 4 Evidence instead of 3 |
| Night Shift | 8 | +1 pull on Auditor trains |
| Coal Scuttle | 4 | Leftover Pressure gives double Coal |
| Lost Property | 6 | Keep one seized item per train with no Suspicion |
| Straight Face | 5 | True-suit filing gives +4 instead of +2 |
| Cooked Books | 6 | Falsely filed Evidence also counts as its true suit for suit seals |
| Chimney Sweep | 5 | Removes 1 Soot after each train |
| Platform Whistle | 6 | Once per train, marks a bag that holds contraband |
| Insurance Stub | 6 | First missed Duty each circuit adds no Debt |
| Soup Ticket | 5 | Meet the Duty in one pull and nobody needs Food today |
| Family Photo | 4 | A flawless train gives every settler +1 Nerve |
| Skeleton Crew | 7 | x1.5 with 4 or fewer settlers |
| Final Notice | 5 | Miss a Duty by under 10 percent and it counts. Then this burns up |

# Appendix B: Auditors

| Auditor | Rule | The way out |
|---|---|---|
| The Stickler | Trios do not score | Stacks, Slants, longer rows |
| The Grey Man | One suit, named each pull, counts as Soot | File Evidence elsewhere |
| The Hoarder | Re-flip at most 5 cells at a time | Pin early, lock hard |
| The Stopwatch | Only 2 pulls, Duty down 20 percent | Save your best Evidence |
| The Twin | Pinned Evidence must use two different suits | Clean Sheets, mixed builds |
| The Cold One | Pressure down 25 percent | Clerk, Boiler, cheap tools |
| The Smiler | Liars are twice as common. Word Evidence is worth double | Ask everything |
| The Surveyor | Rows do not score | Stacks and Slants |
| The Locksmith | Each lock after the third costs 1 Scrip | Fewer, better locks |
| The Choir | Every passenger rings the tuning fork | X-ray and breath tests still work |
| The Landlord | Duty up 3 percent per empty bed | Settle people |
| The Stationmaster | Final. Uses two earlier rules, and is also a passenger you must stamp | Everything you learned |

# Appendix C: Papers, tells and hiding places

**Papers:** transit card, region passport, work order, medical slip, freight waybill, letter of invitation, ration book, family certificate.

**Paper tells**

1. Expired date
2. Issue date on a day that office was closed
3. Wrong seal shape for the region
4. Photograph does not match hat, scar or height mark
5. Serial number fails the region's simple check rule
6. Weight on the waybill does not match the scale
7. Destination is not on this line
8. Name spelled two ways
9. Erased line visible under UV
10. Missing document required by today's bulletin
11. Work order for a trade that does not match the tools in the bag
12. Two documents that cannot both be true

**Word tells:** wrong length of stay, wrong name for a town landmark, answers a question you did not ask, story conflicts with a ticket stub, matches a wanted bulletin.

**Hollow tells:** rings the fork, no breath in cold air, X-ray shows a shell, footprints too light, repeats one phrase exactly, coat has no pockets inside, weight far too low, never looks at the lamp.

**Hiding places:** false bottom, hollow heel, book with a thick cover, double lid, inside a loaf, lamp base, instrument case lining, doll, thermos wall, rolled bedding.

**Contraband**

| Class | Items |
|---|---|
| A | Bottled Hush (fog in glass), signal jammer, uncut rail key, service pistol, Hollow mask, stolen ledger |
| B | Unstamped medicine, untaxed lamp oil, forged seal kit, banned songbook, caged moths, station master's whistle, copper wire, blank papers |
| C | Extra tobacco, tinned peaches, wool, playing dice, coffee, brass buttons, perfume, spare boots |

# Appendix D: Settler traits

Early riser, light sleeper, heavy eater, thrifty, light-fingered, brave, jumpy, sings at night, hates bells, tinkerer, gossip, grudge keeper, devoted, homesick, frostbitten once, good with animals, cannot lie, lies well, steady hands, afraid of the dark, storyteller, stubborn, tidy, always cold.

Each trait needs one mechanical effect, one event hook and two lines of voice.

# Appendix E: Offers on the Wire

1. A free rare seal. A stranger will arrive and you must pass them.
2. +10 Scrip. The next Duty rises 15 percent.
3. Remove all Soot. Lose one random settler's trust.
4. A fourth pull for one circuit. One fewer re-flip.
5. 20 Coal now. A crate arrives that you must not open.
6. Level up two patterns. One other pattern drops a level.
7. Learn who in town has a secret. You will not be told what it is.
8. Skip tomorrow's train. Its Duty is added to the Auditor's.
9. A sixth seal slot. Your pool gains 4 Soot.
10. Double the value of 5 flaps. They become Glass.
11. The next Hollow is marked for you. So is one innocent.
12. Hang up. +1 Nerve for you. The Dispatcher remembers.

# Appendix F: Event seeds

1. Someone is knocking on the outside of the fence, politely.
2. The boiler gauge reads higher than it should.
3. Two settlers want the same bed. Both have a point.
4. A train passes without stopping. Every window is lit. No one is inside.
5. The dog will not go near the new arrival.
6. A letter arrives for someone you refused.
7. The Glasshouse froze. Who left the door open?
8. The cook has been making one extra plate.
9. A detained man says he can fix the radio.
10. A Line inspector asks to see your drawer.
11. The bell rang. No one was in the tower.
12. A wedding, and not enough Food.
13. A settler is found at the tracks at 4 in the morning, facing out.
14. The kiosk owner offers something from under the counter.
15. Snow has buried a lamp. It is still on. You can see the glow.
16. Someone has been correcting your paperwork.
17. A child recognises a passenger from a photograph.
18. The night shift swears there were thirteen at dinner.
19. The Quiet has stopped moving. That has never happened before.
20. A parcel addressed to you, from you.
21. Food is missing. The thief left payment.
22. A settler asks to see their own case file.
23. The radio plays yesterday's conversation.
24. Your replacement arrives a week early.

# Appendix G: Words we use

| Word | Meaning |
|---|---|
| Board | The 5 x 3 split-flap scoring machine |
| Flap | One tile on the Board |
| Pool | All the flaps you own |
| Evidence | Flaps earned from correct verdicts, pinned by hand |
| File | Choose the suit a pinned Evidence flap counts as |
| Proof, Weight | The two numbers multiplied into a score |
| Duty | The score a train needs |
| Seal | A passive rule on your five-slot rack |
| Timetable | Levels up a pattern |
| Press | Changes a flap |
| Pressure | The action budget for one train |
| Drawer | The stack of your mistakes, waiting |
| Halt | Your station and town |
| Hollow | The Quiet wearing a person |
