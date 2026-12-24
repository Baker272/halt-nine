# W8, Phase 1: sounds for one day

Model and effort: Opus 5.6, Medium.

**Goal.** Every action of the first playable day has a sound we made ourselves, ready for W4 to play.

**Read first.** `CLAUDE.md`, `docs/briefs/PHASE-1.md`, Master sections 3, 6.6 and 16, `docs/PHYSICS.md` 3.4 and 5.5.

**You may touch.** `assets-src/sounds` (new), `unity/HaltNine/Packages/com.haltnine.audio` (new, sound files and one list), `docs/ASSET-LICENSES.md` if you ever use something that is not ours. Everything can be done in the cloud. Unity is not needed.

**You must not touch.** `/core`, `/content`, `Assets/Game`, the voxel package.

## How

- Sounds are recipes like the models: Python that builds each sound from tones, noise, filters and short echoes. No samples from the internet.
- `python3 assets-src/sounds/build.py` writes 48 kHz, 16 bit, mono WAV files. `--check` fails when a file does not match its recipe. It has to pass on Linux and on a Mac, so say how you deal with tiny rounding differences.
- One `sounds.json` in the package lists each sound: id, files, loudness, how much the pitch may vary, and what it is for.
- All files together stay under 12 MB. Music, the far rail and the wind may be 16 kHz, because they are muffled anyway.
- You cannot hear. So measure and look: loudness, peak, length, silence at the start, clicks at both ends, and a spectrogram of every sound next to a description of what it should show. Compare related sounds with each other.

## What

| Group | Sounds |
|---|---|
| The Board, the lead instrument | 24 flap clicks in rising pitch, a flap landing, a cell that hesitates, count-up ticks that rise, three pattern chords by size, seal stamp, multiplier, overload, Duty met, Duty missed, lever strain, notch and snap back |
| Desk | Stamp wind-up, stamp hit in five characters, ink, paper slide, flick and stack, thread between facts, latch, bag set down light and heavy, bag opening, scale sinking and settling, plate sliding and clunking home, plate hum, pry bar |
| Things falling | Two or three hits for each sound set in `content/materials/voxels.json`, short and light, because dozens may play at once |
| Room | Rail in the distance, wind, stove, lamp buzz, train arriving and leaving, steam, station bell. Those that run on must loop without a seam |
| Music | One quiet loop of about a minute: low strings, harmonium, wood percussion, like a radio two rooms away. In layers, so that it can thicken and stop |

The look of the game in sound: old, warm, mechanical, close. Nothing electronic, nothing cute, no jump scares. Warm first and never horror, and nothing may sting in the ear (decisions 60 and 61).

**Acceptance**

- One pull request with the builder and the Board group first, then one with the rest.
- A short tour for the owner to listen to on the phone: one MP3 of about 90 seconds with every group in order, plus a list of what plays when.
- A table with loudness, peak and length of every sound. No sound clips, and none starts late by more than 5 ms.
- Nothing in the licence list unless something is not ours.
