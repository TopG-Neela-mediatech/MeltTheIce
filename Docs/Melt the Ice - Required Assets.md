# Melt the Ice - Required Assets

Visual reference: `Melt the Ice - Sprite Sheet Reference.jpg` (crops from the ten design shots in `D:\MeltTheIce`).
The prototype runs on **temporary art** today. Drop the final PNG over the temp file with the **same name** (or update the
path in `Assets/Scripts/Editor/MeltTheIceSceneBuilder.cs`) and re-run **Tools > Melt The Ice > Build Scene**.

- Portrait, design space 1080 x 1920. Sizes below are the on-screen size in that space; deliver at 2x where noted.
- Transparent PNG, trimmed (no empty margins), so the rect matches the art and nothing stretches.
- "9-slice" = the builder stretches the middle only; keep the corners/caps inside the given border.
- Temp folders: `Assets/ImportedAssets/0GameAssets/MeltTheIce/Generated/` (drawn by `Docs/Tools/generate_temp_art.py`)
  and `.../MeltTheIce/Reused/` (copied from other projects).

## Toys (alcove, rescue animation, HUD portrait)

| File | On screen | Notes | Temp now |
|---|---|---|---|
| `toy_penguin.png` | ~210 tall | Wind-up penguin with gold key, front view | Generated (simple drawing) |
| `toy_penguin_happy.png` | ~210 tall | Happy / waving pose for the level-5 dance | Generated |
| `toy_car.png` | ~300 wide | Red toy race car, side view | Reused: CountWithMe `Objects 1/Car.png` (green sedan) |
| `toy_teddy.png` | ~210 tall | Teddy with red bow, full body | Reused: CountWithMe `Animals/Bear.png` (face only) |
| `toy_drum.png` | ~260 wide | Wind-up toy drum with sticks + key | Reused: CountWithMe `Objects 1/Drum.png` |
| `toy_robot.png` | ~210 tall | Blue wind-up robot | Reused: Robot Rescue `StrandedRobot.png` (red robot) |
| `toy_rocket.png` | ~210 tall | Purple/yellow rocket on a small trolley | Generated |
| (optional) freed-toy poses | | Car lap, Teddy hug with Sonu, drum with sticks, robot marching, rocket on launch stand | not used yet |

## Ice

| File | Size | Notes | Temp now |
|---|---|---|---|
| `ice_block.png` | 200x160 (aspect 1.25, kept) | Ordinary ice, cyan, glossy | Generated |
| `ice_thick.png` | 200x160 | Thick ice with **two** layer markers | Generated |
| `ice_thick_half.png` | 200x160 canvas | Partly melted: lower/smaller, wavy wet top, **one** marker, drip | Generated |
| `tile_empty.png` | 120x120 | Melted slot in the progress bar | Generated |
| (optional) ice melt frames | | 3-4 frame melt / splash | tween only |

## Ball, paddle, aim

| File | Size | Notes | Temp now |
|---|---|---|---|
| `ball.png` | 52x52 (deliver 128) | Warm saturated orange ball | Generated |
| `paddle.png` | 640x120, **9-slice L/R 160** | Broad teal paddle with left/right arrows in the caps | Generated |
| `dot.png` | 22x22 | Aim-cue dot (white) | Generated |
| `glow.png` | 140x140 | Soft glow on the paddle edge to use | Generated |
| `TutorialHand.png` | 150 | Level-1 "move here" hand | NewUI |

## Bumpers and mechanisms

| File | Size | Notes | Temp now |
|---|---|---|---|
| `bumper.png` | 300x150, **9-slice 75 all sides** | Purple rounded bumper (stretches to any length; also used rotated for level 8) | Generated |
| `rail.png` | 120x30, 9-slice L/R 18 | Rail under moving bumpers / moving ice frame | Generated |
| `wall_block.png` | 120x120, 9-slice 30 | Grey metal: ceiling bar, level-7 divider, level-8 centre bulkhead | Generated |
| `gate.png` | 480x48 | Gate bar under the alcove | Generated |
| `lock.png` | 90x110 | Padlock on the gate | Generated |
| `latch.png` | 170x50 | Yellow latch bolt that slides open (levels 2, 8, 9) | Generated |
| `switch_off.png` / `switch_on.png` | 140x140 | Level-9 door switch, red/yellow then green | Generated |
| (optional) ice-frame tray | | Grey frame holding the moving ice (levels 6, 10) | rail only |

## Environment

| File | Size | Notes | Temp now |
|---|---|---|---|
| `bg_workshop.png` | 1080x1920 (deliver 1440x2560) | Pale-blue workshop: shelves, gears, boxes, tool board | Generated |
| `alcove.png` | 520x400 | Arched alcove where the toy waits | Generated |
| `chute.png` | 80x200, 9-slice 36/40 | Side walls / return chutes (add down-arrows in the final) | Generated |
| `trough.png` | 200x140, 9-slice 40 | Meltwater trough at the bottom | Generated |
| `water.png` | 200x120, 9-slice L/R/B 24, T 40 | Water body with wavy top (rises with progress) | Generated |
| `droplet.png` | 26x34 | Falling meltwater drop | Generated |

## HUD / reward (Playschool shared)

| File | Notes | Source |
|---|---|---|
| Back button | top-left | NewUI `BackButton.png` |
| Hint button | top-right (where the shots put pause) | NewUI `HintButtonIcon.png` |
| Progress panel | white rounded panel, 9-slice | NewUI `Frame 1171276659.png` |
| Portrait circle | behind the toy portrait | NewUI `Circle.png` |
| Timer pill | hidden (all levels untimed) | NewUI `Frame 1171276660.png` + `timerbutton.png` |
| `medal.png` | Toy Rescue medal + Workshop Rescue Champion medal (two designs wanted) | Reused: Robot Rescue `medal_hero.png` |
| Rays | behind the medal | `EndPanelAssets/Shine.png` |
| Stars | rescue star burst | NewUI `Star.png` |
| Story | 4 slides; final art: Tappu winding the penguin, frozen path, Iyer + warming machine, how-to-play | temp sprites above |
