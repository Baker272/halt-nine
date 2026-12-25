# The booth's layout

For W4. It brings the resting shot close to the approved booth frame on every screen. The numbers live in `assets-src/light/layout.py`, and the baked light and the compare pictures follow that file. If a number has to change, change it there too and bake again.

Everything is in the axes of `BoothSet.cs`: metres, X right, Y up, Z away, origin on the desk top.

Pictures: [closed Fold](layout/cover.jpg), [open Fold](layout/inner.jpg), [half open](layout/half.jpg), [Mac](layout/mac.jpg), each beside the approved frame. They are path traced in Blender from the game's models and show only the hole between the panels. Nothing here has been opened in Unity.

## Places

| Thing | Today | New |
|---|---|---|
| Bag, `BagPlace` | (0.3, 0, 0.05) | (0.3, 0, 0.1) |
| Blotter, from the bag | (0, -0.004, -0.14) | (0, -0.004, -0.19) |
| Desk front, `DeskFront` | -0.42 | -0.66 |
| Desk middle, `DeskMiddle` | 0.45 | 0.15 |
| Lamp | (0.62, 0, 0.13) | (0.6, 0, 0.1) |
| Scale, `ScaleHome` | (-1.02, 0, -0.02) | (-0.84, 0, 0) |
| Cabinet, `CabinetCorner` | (0.86, 0, -0.02) | (0.78, 0, -0.02) |
| Lever | (1.68, 0, 0) | (1.57, 0, 0) |
| Tray and `EvidenceTray` | (0.93, 0, -0.26) | (0.49, 0, -0.5), the pieces 0.01 higher as today |
| Board | (0.5, 0.6, 0.26) | (0.42, 0.57, 0.26) |
| Clock | (0.13, 0.66, 0.28) | (0.12, 0.66, 0.28) |
| First stamp and pad | (-1.2, 0, -0.26) | (-0.6, 0, -0.56) |
| From stamp to stamp | 0.17 | 0.18 |
| Papers, `Reach` (left, near, right, far) | (-0.46, -0.36, 0, 0.24) | (-0.5, -0.42, 0, 0.24) |
| Papers come to rest between (X, Z) | (-0.36, -0.27) and (-0.08, -0.13) | (-0.37, -0.17) and (-0.11, -0.03) |
| Window, sill, person, frost | stay | stay |

The stamps and the tray now stand in front, the papers and the open bag behind them, the scale under the closed half of the window. The open bag keeps opening towards the player.

- **Desk.** It is 24 cm deeper. Move the three parts forward with `DeskFront`, and put a row of `booth_counter` behind each one, its back at Z 0.3 and its top at 0. The collider becomes 0.96 deep.
- **Boards under the desk.** Their corner moves to (-1.85, -1.62, `DeskFront` + 0.06).
- **Walls.** Half open shows more to the sides. The left wall becomes `AddWall(-2.4, -0.3, 144, 250)`, the right one `AddWall(-0.04, -0.3, 274, 250)`, and the rail gets one more piece at each end. The boards are `painted_pine`, as in the frames, and not `leather_pine`.
- **Papers.** Four millimetres for one voxel of the new paper models. Even so a paper is only about 50 by 32 dp on the closed Fold, so the place that takes the tap has to be padded to 48 dp.
- **Loose pieces.** The box they may land in has to follow the desk: Z from -0.64 to 0.10.

## The resting shot

The box and the pitch go into `FrameOf`, now for each of the four layouts. `View` is the vertical field of view of the hole.

| Screen | Low | High | Pitch | View |
|---|---|---|---|---|
| Closed Fold | (-0.6, 0, -0.64) | (0.65, 0.72, 2) | 28 | 40 |
| Open Fold | (-0.61, 0, -0.64) | (0.66, 0.95, 2) | 33 | 48 |
| Half open | (-1, 0, -0.66) | (1.3, 0.82, 0.33) | 25 | 30 |
| Mac | (-0.61, 0, -0.64) | (0.66, 0.72, 1.5) | 28 | 40 |

Three of the boxes reach far behind the wall. That lifts the view off the front of the desk and keeps everything the same size. `Aim` measures the fog from the middle of the box, so measure it from the bag instead.

**The camera should draw only into the hole.** Set `Camera.rect` to `OpenPart()`, the field of view to `View` and call `Fit` with the full rect and the aspect of the hole. Today the camera draws the whole screen with 28 degrees, so the hole sees only about 13 of them on the closed Fold and the booth looks flat. It also draws what the panels cover, so this should save work on the phone, which nobody has measured. The rays for touch then have to start from the hole. If `Camera.rect` is not possible, the boxes and pitches still work with 28 degrees, only flatter.

The holes were estimated from `Booth.uss` and a frame of the game: width to height 0.96 (closed), 0.75 (open), 2.69 (half open), 1.09 (Mac). `Fit` adapts when the real ones differ a little.

## The shots from close by

| Shot | Low | High | Pitch | View |
|---|---|---|---|---|
| Bag | (-0.02, 0, -0.28) | (0.62, 0.36, 0.15) | 30 | 30 |
| Plate | (0.76, 0, -0.04) | (1.5, 0.56, 0) | 6 | 30 |
| Board, all but half open | (0.39, 0.54, 0.2) | (1.46, 1.41, 0.3) | 2 | 30 |
| Lever, all but half open | (0.39, 0.02, 0) | (1.76, 1.41, 0.3) | 3 | 30 |
| Board and lever, half open only | (0, -0.02, 0) | (1.85, 1.41, 0.3) | 3 | 30 |

## Light

| Light | Place | Points at | Notes |
|---|---|---|---|
| Lamp (key) | (0, 0.95, -0.42) | (0.2, 0.08, 0) | Cone 58, core 8. It has to match, because its bounce is baked |
| Bulb | (0.61, 0.2, 0.125) | | 0.11 of the lamp's strength |
| Baked cold light | | | `#8FB4CC`, start from strength 1.2. The scale stands nearer to the window now and glares at 1.7 |
| Shade of the lamp | | | Without the baked `lamp` layer, which leaks through its thin metal |
| Board, cabinet and plate lights | | | Move them along with their things: Board (-0.08, -0.03, 0), cabinet (-0.08, 0, 0) |

## Haze outside

Seven soft sheets between the glass and the train. Without them the lit train burns through the window and takes the eye off the desk.

| | |
|---|---|
| Middle of sheet i, from 0 to 6 | (0, -0.25, 1.9 + 0.35 i) |
| Size | 9 wide, 4.4 high, facing the player |
| Colour, linear, unlit | (0.077, 0.128, 0.160) at the foot, going to (0.018, 0.037, 0.058) at the top |
| Cover | About 0.30 at the foot, 0.08 at the top, moved up and down by 0.05 in slow waves |

They have to look the same for every passenger. If seven see-through layers are too slow on the phone, two sheets with a cover of 0.71 at the foot and 0.25 at the top hide just as much. That is calculated, not tried.

## Sizes to tap, in dp

`python3 assets-src/light/measure.py` prints this table. `light/build.py --check` fails when something gets smaller than 48 dp, when the scale, the bag or the lamp covers a face, or when a stamp hides more than half of a paper that has just come to rest.

| | Closed Fold | Open Fold | Half open | Mac |
|---|---|---|---|---|
| Pass | 63 x 64 | 69 x 73 | 86 x 82 | 98 x 98 |
| Refuse | 58 x 63 | 64 x 71 | 79 x 80 | 90 x 96 |
| Detain | 54 x 67 | 59 x 75 | 73 x 85 | 82 x 101 |
| Settle | 48 x 64 | 54 x 73 | 66 x 82 | 73 x 98 |
| Seal | 49 x 68 | 54 x 76 | 61 x 86 | 74 x 103 |
| Bag | 117 x 86 | 135 x 98 | 144 x 106 | 175 x 128 |
| Scale | 109 x 144 | 130 x 164 | 146 x 177 | 171 x 213 |
| X-ray cabinet, the part in view | 53 x 137 | 72 x 156 | 253 x 169 | 98 x 203 |
| Face | 88 x 83 | 104 x 93 | 110 x 102 | 131 x 124 |
