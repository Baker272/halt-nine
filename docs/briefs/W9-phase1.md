# W9, Phase 1: the words

Model and effort: Opus 5.6, High. The words carry half of the tone.

**Goal.** Every passenger sounds like a person, every rule can be understood in one reading, and the desk scene never has to write a sentence of its own.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, `docs/CORE.md`, decisions 45 to 72, Master sections 1, 3, 5, 6, 12.3 and 24, and Appendix C and G. Then play a few days with `dotnet run --project core/Halt.Cli`.

**You may touch.** `content/strings`, its schema, the string part of `ContentLoader`, new files in `core/src/Halt.Content`, `core/Halt.Cli/DeskConsole.cs` and `BoardConsole.cs`, your own test files, `content/README.md`.

**You must not touch.** Rules, cases, numbers, seals, the names in `content/world`, Unity.

## The one interface

`GameText` in `Halt.Content` turns facts and ids into English. It is plain C# without UnityEngine, and both the terminal and the Unity scenes use it. **Send its public shape as your first pull request**, with plain text behind it, because W4 builds on it.

- A line is a list of parts. A part is plain text or one `Fact`, so that the scene can make the fact tappable inside the sentence.
- It never decides or works out anything. If a sentence needs something the Observation does not have, tell the Lead.
- Which way a person talks and which version of a line they use follows from `PersonId` alone, by simple arithmetic. So it is the same after a reload, and it cannot hint at guilt.
- Texts live in tables: `content/strings/en/<topic>.json`, all of them loaded. `interface.json` belongs to W4 from then on, the other files to you.

## What to write

1. **Passengers.** For each thing they state: destination, landmark, length of stay, purpose, where they boarded. At least 6 manners of speaking (such as tired, chatty, formal, cheerful, clipped, dreamy) with 4 versions each. Also greetings, the three replies to a question, and a short reaction to each stamp. One or two sentences at most.
2. **The rulebook.** Each kind of line as one clear sentence, grouped the way someone at a desk would look it up. The order of the stamps and the empty hiding places too.
3. **What happened.** After a stamp: what was right, what gave it away, what was missed and where, for every `TellKind`, with the rulebook line behind it. Kind, never scolding. Also the Dawn bulletin, the results of the Board and the end of the day.
4. **Long press on anything:** one sentence each for every tool, stamp, suit, pattern, paper, field on a paper and Board value.

## Rules for the words

- Warm and dry first, a little unease at the edges, never horror (decision 60). Deadpan railway bureaucracy. Short lines. Nobody makes speeches.
- **Fairness.** A sentence says exactly the fact it carries and nothing that could be read as another clue. Small talk never names a town, a date, a number, a thing or a reason to travel. Nervous, rude and strange people are as often honest as guilty.
- No dialects, accents or broken English, and nothing that ties a manner to a region, a name, a body or an age.
- Simple words, because translations come later. Never build a sentence by gluing words together. Use whole sentences with slots, and write 1 day and 2 days properly.
- No em dashes. Nothing copied from other games.
- A spoken line fits in 90 characters and a rulebook line in 80, with the longest name or place filled in.

**Acceptance**

- A test goes through every value of every enum a player can meet, and through 2,000 passengers, and finds a text for each, inside the length limits, with no empty slot.
- A test shows that manner and version of a line are spread the same way over clean, paper fault, smuggler and liar.
- `DeskConsole` and `BoardConsole` use `GameText`, so that a day in the terminal reads like the game.
- A sample for the owner as a Claude Doc or a short message in the thread: ten passengers from step up to stamp, and one page of the rulebook. The owner decides whether the voice is right, so send it early, after the first two manners.

**If you are blocked.** Say what is missing, stop that part, and carry on with the rest.
