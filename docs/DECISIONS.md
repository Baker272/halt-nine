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
| 13 | 2026-12-24 | All case seeds are drawn when the train arrives | How many passengers the player gets to must not change who is on a later train | Lead |
| 14 | 2026-12-24 | A save records the rules version and content hash. When both match, the replay must match too. When either changed, commands replay under the new rules for as long as they are allowed. When a replay fails, the run goes on from the last snapshot and the game reports it. Replaced by 21 | An update must never cost the owner a run, and a rules bug must never hide | Lead, after review |
| 15 | 2026-12-24 | The owner asked for the project to be swarmed: no fixed limit of three threads, and the strongest suitable model per task. Overrides Master 19.1 | Owner's message and card answer in the project | Owner |
| 16 | 2026-12-24 | Phase 1 may start as soon as its briefs merge, before Gate 0 has been played | Same card. Later phases still need their own go | Owner |
| 17 | 2026-12-24 | Fable 5.2 may be used for the architecture review and the hardest problems | Same card | Owner |
| 18 | 2026-12-24 | Generated models are committed in `/content/models`, and CI fails when one does not match its recipe | Rules weigh and cut models, so the core needs them as content, and nobody has to run Python first | Lead |
