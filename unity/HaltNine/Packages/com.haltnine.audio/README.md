# Halt Nine Audio

Sound files and one list. Both are built from the recipes in `assets-src/sounds`, so never edit them by hand.

`Resources/HaltSounds/sounds.json` has one entry for each sound:

| Field | Meaning |
|---|---|
| `id` | The name to play it by |
| `files` | Paths under `HaltSounds`, without the ending. Load with `Resources.Load<AudioClip>("HaltSounds/" + file)` |
| `order` | `any`: the files are variants, pick one and avoid playing the same one twice in a row. `rising`: the files are steps that go up in pitch |
| `loop` | The file runs on without a seam. Fade it in and out by hand, over 100 ms or more |
| `volume` | Percent. Set `AudioSource.volume` to `volume / 100`. This is the finished mix, so start from it |
| `vary_cents` | Shift the pitch by a random amount up to this many hundredths of a semitone either way: `pitch = 2 ^ (cents / 1200)` |
| `use` | When to play it |

**Music.** `music.strings`, `music.harmonium` and `music.wood` belong together. Start all three at the same `AudioSettings.dspTime`, silent, and fade layers in and out. Never restart one alone.

**Falling things.** `fall.<name>` matches the `sound` field of the material table. Heavier is louder and a little lower: scale the volume by the weight, and shift the pitch down by up to 300 cents.

**Muffled sounds** are stored at 16 or 24 kHz, because they have nothing higher in them.

Variety is only feel, so choose files and pitch from the view's own random stream, never from `Rolls`.

Import settings that suit these files: ADPCM and Decompress On Load for short sounds, Vorbis for everything over two seconds. Vorbis and ADPCM keep loops seamless in Unity, MP3 does not.
