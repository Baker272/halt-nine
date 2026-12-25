# Hero frames

Three still pictures that set the look of the whole game (Master 13, decisions 57 and 60). Nothing here is loaded by the game, and `build.py` does not know this folder.

```
python3 -m pip install bpy==5.3.1 pillow        (Python 3.13)
python3 assets-src/hero out_folder --draft      (all six pictures, small)
python3 assets-src/hero out_folder --frame town --size cover
```

| Frame | What it shows |
|---|---|
| `booth` | The booth at dusk, a passenger waiting, a suitcase open under the lamp |
| `plate` | An X-ray plate with something wrong inside the lining |
| `town` | The town from above in snow, lamps on, the Quiet past the fence |

A fourth one is for comparing and is only drawn when asked for:

```
python3 assets-src/hero out_folder --frame game --draft      (about 25 seconds for each size)
```

`game` shows the booth with the game's models in the light of the approved frame, as it looks through the hole between the panels. It has four sizes: `cover`, `inner`, `half` and `mac`. With `--time dawn` or `--time evening` it shows the empty booth before the first and after the last train, in the light of `light/times.py`. Places and cameras come from `light/layout.py`, which the bake follows too, and `PersonAtWindow.cs` and `Outside.cs` are copied by hand in `game.py`. Put it beside `booth` and beside a picture from the game. What differs from `booth` is a matter of models and places. What differs from the game is a matter of light.

Sizes: `inner` is 2504 x 2256 and `cover` is 1080 x 2520. The finished pictures are in `frames`.

## What is real and what is a stand-in

| Real, from `recipes`, `people` and `signs` | Only for the picture, in `models` |
|---|---|
| Every booth prop, the suitcase and everything in it, the food on the tray | Wall boards, picture rail, blotter, frost on the glass |
| All people, with their joints and hats | Papers, the postcard and strap in the lid, the print on the flaps |
| The suit signs on the Board | The coach and the lamp on the platform |
| The X-ray image: the density sum of `XRayPlate`, over one real packed suitcase | The colours of the X-ray image |
| | Everything in the town except its people |

The town's buildings are guesses for the mood. The real ones come with Phase 3.

## What the game can copy

- **Colour in corners and on edges.** Corners go to `dark` as the mesher does today. Edges that stick out also go halfway to `light`, which the mesher does not do yet. This gives the worn look.
- **Light.** One warm key (the desk lamp), one cold fill from the window side, and no other strong light. The Board stays dimmer than the lamp.
- **Bloom** only starts above full white, so only lamps and the X-ray plate glow.
- **The Quiet** is fog in flat layers, thick low down, held off by lit lamps and by the rails. See `fog.py`.
- **Haze outside the window.** Seven thin cards of fog between the glass and the train. Without them the lit train burns through and pulls the eye away from the desk.
- **Miniature look.** The town goes soft at the top and bottom of the picture. The desk uses real depth of field.

The pictures are path traced. The game will not match their soft shadows and bounced light exactly, above all on a phone.
