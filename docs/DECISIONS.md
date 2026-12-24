# Decision log

One row per real decision. Newest at the bottom. "Owner" means the owner said so in the project. "Lead" means the Lead decided within the rules and the owner can flip it with one sentence.

| # | Date | Decision | Reason | Approved by |
|---|---|---|---|---|
| 1 | 2026-12-24 | The repository is public. Overrides Master 0 and 25 | Private repositories have usage limits on GitHub | Owner |
| 2 | 2026-12-24 | Phase 0 may start | Go given on the plan | Owner |
| 3 | 2026-12-24 | During Phase 0 only, the Lead merges its own pull requests once tests are green | No other thread is building yet and every merge can be undone | Owner |
| 4 | 2026-12-24 | Pull requests carry no "Requested by" line | Public repository, no real names | Owner |
| 5 | 2026-12-24 | No licence file for now, which means no reuse rights are granted | Choosing a licence is the owner's call and nothing needs it yet | Lead |
| 6 | 2026-12-24 | Unity package sources live in `/core/src`. `Halt.Cli` and `Halt.Tests` sit beside it in `/core` | Unity imports everything inside a package folder. This keeps tests and the terminal program out of the game | Lead |
| 7 | 2026-12-24 | `.meta` files under `/core` are ignored by git | Cloud threads cannot create them, and nothing refers to core files by GUID | Lead |
| 8 | 2026-12-24 | C# 9 on `netstandard2.1` for everything Unity compiles | Unity 6000.7 manual, C# compiler page. The cloud build then rejects what Unity would reject | Lead |
| 9 | 2026-12-24 | Our own small JSON reader in `Halt.Content`, whole numbers only | No dependency, no reflection for the phone build to strip, and a float in content becomes an error with a line number | Lead |
| 10 | 2026-12-24 | Voxel volumes and the material table live in `Halt.Core`. Meshing and drawing live in `com.haltnine.voxel` | Weighing, cutting and X-ray are rules, so they need the bytes without Unity | Lead |
| 11 | 2026-12-24 | Content entries keep their English name and text inline, as in Master 17.4. Other interface text goes in `/content/strings`. A translation table is generated from both | Settles 17.4 against "all strings in tables" in section 25 | Lead |
| 12 | 2026-12-24 | Pull requests merge by fast-forward, never with GitHub's squash button | A squash made by GitHub can stamp the account's email on a public commit | Lead |
| 13 | 2026-12-24 | All case seeds are drawn when the train arrives. Extended by 23 | How many passengers the player gets to must not change who is on a later train | Lead |
| 14 | 2026-12-24 | A save records the rules version and content hash. When both match, the replay must match too. When either changed, commands replay under the new rules for as long as they are allowed. When a replay fails, the run goes on from the last snapshot and the game reports it. Replaced by 21 | An update must never cost the owner a run, and a rules bug must never hide | Lead, after review |
| 15 | 2026-12-24 | The owner asked for the project to be swarmed: no fixed limit of three threads, and the strongest suitable model per task. Overrides Master 19.1 | Owner's message and card answer in the project | Owner |
| 16 | 2026-12-24 | Phase 1 may start as soon as its briefs merge, before Gate 0 has been played | Same card. Later phases still need their own go | Owner |
| 17 | 2026-12-24 | Fable 5.2 may be used for the architecture review and the hardest problems | Same card | Owner |
| 18 | 2026-12-24 | Generated models are committed in `/content/models`, and CI fails when one does not match its recipe | Rules weigh and cut models, so the core needs them as content, and nobody has to run Python first | Lead |
| 19 | 2026-12-24 | The core is split into areas: Flow, Desk, Board, Economy, Town, Night, Meta. Each owns its commands, its part of the saved state and a hundred command numbers. `stored-numbers.txt` pins every stored number | Several threads can then add rules without editing the same files, and no merge can quietly damage saves | Lead, after the architecture review |
| 20 | 2026-12-24 | Every roll gets its own random stream from purpose, day and index. Replaces the five long streams of Master 17.2 | With long streams, a choice in one system changes the luck in another | Lead, after the architecture review |
| 21 | 2026-12-24 | A save holds the complete state after the last command. Loading never replays anything. The commands since the last checkpoint are kept so that tests and development builds can prove the run is deterministic. Replaces 14 | A changed build now resumes exactly what the player saw, instead of replaying old commands under new numbers | Lead, after the architecture review |
| 22 | 2026-12-24 | Saves from development builds may stop loading until Gate 2. From Gate 2 on, every format change needs a migration and a test with a real older save | The state still changes daily, and nobody has a run to lose yet | Lead |
| 23 | 2026-12-24 | A case is a stored record, built once when the train arrives from its seed and the desk's situation that morning. Bag voxels are rebuilt from the record when needed | New generator code must not rewrite people already judged, and fairness depends on the tools owned that day | Lead, after the architecture review |
| 24 | 2026-12-24 | Detectors in the core find tells by looking at what the player can look at. The generator's own list of tells is never used to judge a case. The fairness check runs in the game too, when a train arrives | Two sources of truth would drift apart. This keeps X-ray, papers and verdicts honest | Lead, after the architecture review |
| 25 | 2026-12-24 | The player may cite up to two findings when stamping, for free. A right verdict on a guilty passenger gives one Evidence flap per correct citation in that tell's suit. With only one correct citation both flaps take its suit. With none, both take the suit of the passenger type. A wrong stamp with a correct citation gives one flap | Master 5.4 says "the suit that cracked it" and "found the problem", and the core has to know what the player found | Lead |
| 26 | 2026-12-24 | Multiplying seals apply one by one in rack order, and the score rounds down after each | It matches the count-up on screen and makes rack order a real choice. The golden examples are unaffected | Lead, after the architecture review |
| 27 | 2026-12-24 | The X-ray image and all weights are worked out in the core as whole numbers. Unity only colours the image | An image made by a shader cannot be tested for fairness in the cloud | Lead, after the architecture review |
| 28 | 2026-12-24 | In Phase 1 the player may take one of three seals at each Dawn. The shop replaces this in Phase 2 | Phase 1 has 12 seals and no shop, so there has to be another way to get one | Lead |
| 29 | 2026-12-24 | Phase 1 uses class A and class B goods only, and every day uses circuit 1's mix of passengers | Class C needs money and Hollows need the tuning fork, and both arrive in Phase 2 | Lead |
| 30 | 2026-12-24 | On the Mac, W10 goes first, then W3 part B, then W4 | The Mac has 8 GB of memory, which is enough for one Unity Editor | Lead |
| 31 | 2026-12-24 | Checks that old stored numbers and old replay answers never change start at Gate 2, together with the save freeze of 22 | Until then they may still move, and the Lead sees every such line in review | Lead |
| 32 | 2026-12-24 | A cut is a hole of 16 x 16 voxels that stops as soon as any part of it reaches open space, or when it has used up 100,000 hardness | A cut should open a wall without destroying what leans on it | W3, accepted by the Lead |
