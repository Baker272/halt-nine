# Content

Every file here is JSON. `check-content` loads all of it and lists each mistake with its file and line:

```
dotnet run --project core/Halt.Cli -- check-content
```

| Folder | What goes in it | Schema |
|---|---|---|
| `materials` | Look and behaviour of every voxel id. Ids never change | `schemas/voxel-materials.schema.json` |
| `models` | Voxel models made by `assets-src/build.py`. Do not edit by hand | `schemas/model.schema.json` |
| `rules` | Numbers for the rules | `schemas/desk-rules.schema.json`, `schemas/board-rules.schema.json` |
| `seals` | One seal per file. The id matches the file name | `schemas/seal.schema.json` |
| `strings/en` | Every text by key, one file for each topic. `interface.json` holds labels and buttons | `schemas/strings.schema.json` |
| `world` | Regions, places, reasons to travel, names, looks, goods and day themes | One schema per file, with the same name |

- Whole numbers only. Multipliers are in thousandths, so x1.25 is `1250`.
- The loader in `Halt.Content` decides what is valid. The schemas help editors and must agree with it.
- A new folder needs a loader, a schema and a row here. Auditors, events and cases get theirs when their rules are built.

## Texts

`GameText` in `Halt.Content` turns facts and ids into these texts. Screens never put a sentence together themselves.

- `{place}` is a slot that the game fills. `{Place}` does the same and starts with a capital. A text with a slot that nothing fills is an error, and `GameTextTests` looks for it.
- Write whole sentences. For numbers there is a text for each form: `.one`, `.many` and, where it reads better, `.zero`.
- The names of goods, towns, regions, reasons and looks are in `world`. They stand inside sentences, so put them where any of them reads well.
- What passengers say is in `passengers.json` as `say.<manner>.<what>.<version>`. Every manner has 4 versions of each line. To add a manner, write all of its lines and add its name to `Voice`.
- A passenger's line says its fact and nothing else that could be a clue. Small talk never names a town, a date, a number, a thing or a reason to travel.
- What passengers say about a day theme is in `themes.json` as `say.<manner>.theme.<theme>.<version>`, with 2 versions for every manner. The same rules count, and the line is about the train and never about the speaker: somebody who talks about their own plans could seem to contradict their papers. `theme.<theme>.tomorrow` hangs in the evening and `theme.<theme>.today` at Dawn, up to 120 characters each.
- A spoken line fits in 90 characters and a line of the rulebook in 80, with the longest name filled in.
