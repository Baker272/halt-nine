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
| `strings` | Interface text by key | `schemas/strings.schema.json` |
| `world` | Regions, places, reasons to travel, names, looks and goods | One schema per file, with the same name |

- Whole numbers only. Multipliers are in thousandths, so x1.25 is `1250`.
- The loader in `Halt.Content` decides what is valid. The schemas help editors and must agree with it.
- A new folder needs a loader, a schema and a row here. Auditors, events and cases get theirs when their rules are built.
