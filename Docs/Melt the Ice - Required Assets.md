# Melt the Ice - Required Assets

Visual reference: `Melt the Ice - Sprite Sheet Reference.jpg` (crops from the ten design shots in `D:\MeltTheIce`).
Final art lives in `Assets/ImportedAssets/Melt the ice/`. To swap a file, save the new PNG with the **same name** and re-run
**Tools > Melt The Ice > Build Scene** (it sets the import settings: crop to the visible art + 9-slice borders, see
`Crops` / `SliceBorders` in `Assets/Scripts/Editor/MeltTheIceSceneBuilder.cs`; change those if the new art has a
different shape or margin).

- Portrait, design space 1080 x 1920. Sizes are on-screen sizes in that space.
- No pipes and no water collection: the pool painted at the bottom of the background is where melt drops fall. A missed ball carries on along its path off the bottom of the screen (0.55 s), then hides until the next serve.
- Temporary art still in use: `Assets/ImportedAssets/0GameAssets/MeltTheIce/Generated/` and `.../Reused/`.

## In the new art style (done)

| File (`Melt the ice/`) | Used for | Notes |
|---|---|---|
| `Melt the Ice BG v2.png` | Background inside the play area (night sky with stars; replaced `Melt the Ice BG.png`), raised 180 (`ArenaLift`) for a taller ice area | Arch floor = y 380, ledge = ceiling y 360, pool from y -740. Side walls follow the drawn ice walls (`BallController.wallHalfByY`, traced from the art in the builder's `WallProfile`): x +-536 (screen edge) up to y 150, curving in to +-500 under the side walls and +-418 at the ledge corners; the paddle reaches +-536. Re-trace `WallProfile` if the BG changes. `Generated/bg_extended.png` (edges extended for tall phones / tablets, pool area replaced by sky) and `Generated/bg_pool.png` (floor + pool from source row 1385 down, slid down on tall phones so the paddle and pool sit lower) are made from it by `Docs/Tools/make_new_style_extras.py` - re-run that script after changing the BG |
| `Penguin.png`, `Teddy.png`, `Rocket.png`, `Yoyo.png` | The only toys (arch, rescue hop, progress portrait); order penguin, teddy, yoyo, rocket, penguin, teddy, rocket, yoyo, teddy, penguin | ~210 tall, feet at the bottom of the image |
| `Ice cube v1.png` | Ordinary ice + the frozen door in front of the toy | 9-sliced (border 230); from level 3 the blocks are bigger (140-190 wide, 0.8 tall) and stacked in up to three rows |
| `Ice cube v2.png` | Thick ice (2 hits) | 9-sliced |
| `Ice cube v3.png` | Thick ice after the first hit (partly melted) | cropped to its visible part |
| `Lava ball.png` | The ball (60 across) | Upright, gently flickering flame tongues + hot core + rolls + soft ember trail in code; speed = LevelData.ballSpeed x `BallController.ballSpeedMultiplier` (default 1.5) |
| `Paddle.png` | Stone paddle | cropped, 9-slice L/R 96 |
| `Bumper.png` | Stone bumpers, the level-7 divider, the level-8 bulkhead | cropped, 9-slice L/R 84 |
| `Angeled bumper.png` | Level-8 sloping bumpers (mirrored for the right side) | its slope (13.9 deg) is set in `IceField.angledArtSlope` |

## Still temporary (needed in the new style)

| File | On screen | Notes | Temp now |
|---|---|---|---|
| Latch | 120x36 | Bolt either side of the ice door that slides open (levels 2, 8, 9) | Generated |
| Switch off / on | 110x110 | Level-9 switch under ice: off, then green when hit | Generated |
| Rail | 26 tall, 9-slice L/R 18 | Track under moving bumpers / moving ice (levels 5, 6, 10) | Generated |
| Droplet | 26x34 | Falling melt drop | Generated |
| Glow | 140x140 soft white circle | Ball ember trail, steam, heat bloom, aim cue (tinted in code) | Generated |
| Aim dot | 22x22 | Aim-cue dots | Generated |
| Empty ice tile | 70x56 | Melted slot in the progress panel | Generated |
| Medal(s) | 360x480 | Toy Rescue + Workshop Rescue Champion | Reused: Robot Rescue medal |
| Flame | `Generated/flame.png` 128x192 white teardrop | Not used any more (ball flame tongues were removed; the ball now has an orange glow + ember trail) | Generated |
| Snowflake | `Generated/snowflake.png` 64x64 soft dot | Full-screen snowfall + paddle-hit sparks | Generated |
| Ring | `Generated/ring.png` 128x128 soft ring | Paddle-hit flash | Generated |
| Story pictures | `Generated/story_1-3.png` 1520x1800, transparent | Opening story: toys frozen in ice cubes / Iyer + glowing lava ball / paddle bouncing the ball up to the ice. Built from existing art by `Docs/Tools/make_story_slides.py`; an artist can repaint them at the same size | Generated (composite) |
| Confetti | small paper pieces | Level-won confetti (plain rectangles + `Circle.png`, coloured in code) | Generated in code |
| (optional) melt frames / splash | | A few frames of a block melting, a splash in the pool | done with tweens + steam now |

## HUD (Playschool shared, unchanged)

| Item | Source |
|---|---|
| Back button (top-left) | NewUI `BackButton.png` |
| Lives (top-right) | NewUI `lifebutton.png` heart in a `Frame 1171276660.png` pill, count in Poppins #0084F0 (3 per level; a miss costs one, never gained back) |
| Top row | Back, progress and lives in one row (`HUD/TopBar`), Y 0 inside the safe-area HUD (just below the notch) |
| Progress panel | NewUI `Frame 1171276659.png` (9-slice) + `Circle.png` portrait + a bar: `Generated/tile_empty.png` (empty, 9-slice 30) filled with `Ice cube v1.png` as the ice melts |
| Timer pill (hidden, all levels untimed) | NewUI `Frame 1171276660.png` + `timerbutton.png` |
| Medal rays / stars | `EndPanelAssets/Shine.png`, NewUI `Star.png` |

## Haptics

`Haptics.Light()` (Scripts/Gameplay/Haptics.cs) gives a light tap on every paddle hit and every ice hit, throttled to one per 0.08 s. Android: 25 ms one-shot via the system Vibrator (VIBRATE permission is added automatically). iOS: `UIImpactFeedbackGenerator` light, from `Assets/Plugins/iOS/MeltHaptics.mm`. Nothing happens in the Editor. Turn off with `Haptics.Enabled = false` or the `haptics` toggle on PaddleHitFx.
