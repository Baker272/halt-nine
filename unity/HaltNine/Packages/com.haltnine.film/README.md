# Halt Nine Film

What Blender works out for the game ahead of time. Every file here is built from the recipes in `assets-src/light` (and later `assets-src/film`), so never edit them by hand.

| Folder | What it holds |
|---|---|
| `Resources/HaltLight` | The baked light of the booth: `booth` for the day, `dawn` and `evening` |
| `Resources/HaltFilm` | Ten short films, one sheet each, and `films.json`, the list that says how to play them |
| `Tests/Light` | A tiny example of the same format with the right answers in it |


## Baked light

A box of points stands in the booth. For every point the file holds how much light arrives there on a surface that looks right, left, up, down, away and near. Almost everything in the game is made of voxels, so most surfaces look exactly along one of these six ways and get an exact answer.

There are two layers, because they change apart from each other:

| Layer | What it holds |
|---|---|
| `lamp` | Only what bounces. The lamp's direct light and its shadows stay a real light in the scene, so that they swing |
| `still` | All cold light: dusk through the window and the dim room, direct and bounced. It replaces the light from the window and the flat room light |

Moving things (the bag, the scale, stamps, people) are lit by the box but are not in it. They leave no shadow there.

### Numbers

A number is what URP calls light on a white surface, so it goes straight into `bakedGI`:

```
colour on screen = surface colour * (lamp number * lamp colour * lamp strength + still number * cold colour * cold strength)
```

Both layers were baked with white light, and all colours are linear. The game can change colour and strength at any time without a new bake. The lamp's strength here is the `intensity` of the real lamp, so when the lamp surges both go up together.

### Files

`name.json` is the header:

| Field | Meaning |
|---|---|
| `version` | 1 |
| `low`, `high` | The first and the last point in metres, in the booth's own axes (X right, Y up, Z away, origin on the desk top) |
| `counts` | How many points along X, Y and Z, at least 2 each. They are evenly spaced, and the outer ones lie on `low` and `high` |
| `lift` | Look up the light this many metres in front of the surface, along its normal |
| `layers` | Their names in the order of the data |

`name.bytes` is the data, with no header: one little-endian 32 bit number per colour in the format `E5B9G9R9_UFloatPack32`. X runs fastest, then Y, then Z, then the side (right, left, up, down, away, near), then the layer. So each layer is one 3D texture of `X` by `Y` by `Z * 6`, ready for `SetPixelData`.

### Looking it up

Set the texture to bilinear and clamp, without mipmaps. The half texels keep one side from mixing with the next.

```hlsl
// spot and normal in the booth's axes. counts, low, high and lift come from the header.
float3 BakedLight(TEXTURE3D_PARAM(layer, layerSampler), float3 spot, float3 normal)
{
    float3 at = saturate((spot + normal * lift - low) / (high - low)) * (counts - 1) + 0.5;
    float3 sides = float3(0, 2, 4) + (normal < 0);
    float3 share = normal * normal;
    float3 light = 0;
    for (int axis = 0; axis < 3; axis++)
    {
        float3 uvw = float3(at.xy, at.z + sides[axis] * counts.z) / float3(counts.xy, counts.z * 6);
        light += share[axis] * SAMPLE_TEXTURE3D_LOD(layer, layerSampler, uvw, 0).rgb;
    }
    return light;
}
```

A surface that looks straight along an axis needs only one of the three samples. Outside the box the nearest point of the box counts. That suits a person behind the window, but not the far platform, which should keep plain room light.

### Why a box and not light maps

Both were baked small and laid over a path traced picture of the game's booth, with the bag, scale and stamps standing in it. The numbers are the error in the baked part of the picture, compared with the path traced one. Lower is better.

| | `lamp` | `still` |
|---|---|---|
| One flat colour, as today | 0.93 | 0.56 |
| Box, 16 cm between points | 0.41 | 0.19 |
| **Box, 8 cm** | **0.32** | **0.19** |
| Box, 5 cm | 0.38 | 0.19 |
| Box, 8 cm, with light maps of 2 cm for wall and desk | 0.32 | 0.19 |

Light maps add almost nothing, cannot light moving things and would need a second lookup. Finer than 8 cm did not help here, though the 5 cm box was baked with fewer samples. At 8 cm the booth needs about 0.9 MB. Its speed on a phone has not been measured.

### The booth

`Resources/HaltLight/booth` has a point every 8 cm. Its header has two more fields:

| Field | Meaning |
|---|---|
| `lamp` | Where the baked lamp hangs (`place`), where it points (`aim`), how wide it shines (`cone`, `core`, in degrees as in a URP spot light), and the `bulb` under the shade with its share of the lamp's strength |
| `inputs` | A number made from every model, place and lamp that went into the bake |

The game's lamp has to hang where `lamp` says, or the light and its bounce tell two stories. Start from cold colour `#8FB4CC` at strength 1.2. The booth is baked for the places in `docs/briefs/LAYOUT-booth.md`, so the two belong together.

Laid over a path traced picture of the same booth, the baked part is 0.23 off for `lamp` and 0.25 off for `still`, where one flat colour is 0.99 and 0.65 off. Two things are not in these numbers. A bag under the lamp throws its own colour on the desk in front of it, and the bake cannot know which bag that is (0.37 off for `lamp` with the oxblood suitcase). And the lamp's shade is thinner than the space between two points, so light leaks to its outside: draw the shade without the `lamp` layer.

The models and places are in `assets-src/light/room.py`, which follows `BoothSet.cs`. After a change there, or in a model, or in the lamp:

```
python3 -m pip install bpy==5.3.1 numpy        (Python 3.13)
python3 assets-src/light/build.py              (about three minutes, and only when something changed)
```

### The example

`Tests/Light/example` is a made-up box of 2 by 3 by 4 points. Its header has one more field, `answers`: spots and normals with the right number for each layer. A reader is right when it finds all of them to within 0.01.

### Dawn, day and evening

| File | What comes through the window |
|---|---|
| `HaltLight/dawn` | A low sun from the left, in soft beams over the scale, the papers and the stamps, and pale rosy air |
| `HaltLight/booth` | The cold snow light of the approved picture. It is the light of the whole working day |
| `HaltLight/evening` | Deep blue, with a little of the last glow from the right. The desk lamp carries the room |

All three have the same box, the same points and the same two layers, so each one can be loaded and shown just like the day. They also share **one cold colour and one strength**, `#8FB4CC` at 1.2: the bake has already taken that colour out of the pink and the blue. The `lamp` layer is the same in all of them, byte for byte, so one copy on the graphics card is enough.

Compared with a path traced picture, `dawn` is 0.44 off and `evening` 0.29, where one flat colour is 0.72 and 0.66 off. The sun's warm patches lie where they should, but with 8 cm between two points the thin shadows of the window bars become soft and pale.

**To blend** from one time to the next, `BakedLight.ShowStill(first, second, part)` mixes the `still` layers of both: `still = lerp(still of the first, still of the second, part)`, before colour and strength. Halfway between two files is a believable light, because light adds up. The second look costs the shader something only while the light passes. `Daylight` in the game decides when that happens.

A few things outside the bake change with it. These are the numbers of the compare picture, as a start:

| | Dawn | Day | Evening |
|---|---|---|---|
| Desk lamp and its bulb, compared with the day | 0.8 | 1 | 1 |
| Cold light on the platform, compared with the day | 1.2 | 1 | 0.45 |
| Haze at its foot, linear | (0.230, 0.170, 0.160) | (0.077, 0.128, 0.160) | (0.036, 0.052, 0.100) |
| Haze at its top, linear | (0.130, 0.092, 0.098) | (0.018, 0.037, 0.058) | (0.016, 0.018, 0.042) |

The light may follow the clock and the phase of the day and nothing else. It never depends on who stands at the window or on how a case went. Under reduced motion it still changes, but slowly and never while a case is open.

`build.py --check` compares the stored files with their recipes. It needs no Blender, and only says so when the booth's bake is older than its models. `sample()` in `assets-src/light/field.py` is the lookup above in Python.

## Films

Steam, dust, snow, breath and splinters. The steam and the dust are a small wind tunnel in three dimensions, the splinters are real blocks that turn and fall. One texel is a small block of the voxel world, so play them with hard texels.

| Film | What it shows |
|---|---|
| `kettle.steam` | Steam over a spout, on and on |
| `lamp.dust` | Dust drifting through the light under the desk lamp, on and on |
| `snow.near`, `snow.middle`, `snow.far` | Three tiles that move past the window at their own speeds |
| `glass.breath` | Breath that comes and dries on a pane, once |
| `bag.dust`, `stamp.dust` | Dust pressed out from under a bag or a stamp, once |
| `cut.splinters`, `cut.lint` | What flies out of a cut in something hard or in cloth, once |

`films.json` has one entry for each:

| Field | Meaning |
|---|---|
| `id` | The name to play it by |
| `sheet` | Load with `Resources.Load<Texture2D>(sheet)` |
| `width`, `height` | One frame in texels |
| `frames`, `columns` | How many frames, and how many lie side by side. The first is at the upper left, then row by row |
| `fps` | Frames per second |
| `loop` | It runs on without a seam |
| `smooth` | Fade from frame to frame. Without it, jump |
| `texel_mm` | The size of a texel in the scene |
| `anchor` | The texel that lies on the place, counted from the lower left |
| `scroll` | Metres per second to the right and up. The tile repeats |
| `use` | Where it belongs |

**Colour.** A sheet holds light, not colour, so that the films belong to the room they play in: red is how much lamp light reaches the spot, green how much cold light, alpha how much it covers. Blue is empty. The numbers are linear.

```
colour = own colour * (red * lamp light at this place + green * cold light at this place)
```

The cold light at a place comes from the baked light above. The own colour of dust is that of the desk, for splinters and lint it is the `middle` tone of what was cut, and for steam, snow and breath it is white.

**Rules.** A film never says more than the rules know. The landing dust uses the same strength for every bag until it was weighed. Splinters depend only on the material that everybody sees being cut. Breath stays below the chin, so that no face is hidden. Under reduced motion play none of them, except snow at a standstill. Phone Battery may drop all of them.

`python3 assets-src/film/build.py` makes the sheets and `--check` compares them, in about a minute. It needs only numpy.
