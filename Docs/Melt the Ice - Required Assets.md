# Melt the Ice - Required Assets

Visual reference: `Melt the Ice - Sprite Sheet Reference.jpg` (crops from the ten design shots in `D:\MeltTheIce`).
Final art lives in `Assets/ImportedAssets/Melt the ice/`. To swap a file, save the new PNG with the **same name** and re-run
**Tools > Melt The Ice > Build Scene** (it sets the import settings: crop to the visible art + 9-slice borders, see
`Crops` / `SliceBorders` in `Assets/Scripts/Editor/MeltTheIceSceneBuilder.cs`; change those if the new art has a
different shape or margin).

- Portrait, design space 1080 x 1920. Sizes are on-screen sizes in that space.
- No pipes and no water collection: the pool painted at the bottom of the background is where melt drops and missed balls fall.
- Temporary art still in use: `Assets/ImportedAssets/0GameAssets/MeltTheIce/Generated/` and `.../Reused/`.

## In the new art style (done)

| File (`Melt the ice/`) | Used for | Notes |
|---|---|---|
| `Melt the Ice BG.png` | Background inside the play area | Arch floor = y 200, ledge = ceiling y 180, pillars x +-440, pool from y -740. `Generated/bg_extended.png` is made from it (edges extended for tall phones / tablets) by `Docs/Tools/make_new_style_extras.py` - re-run that script after changing the BG |
| `Penguin.png`, `Teddy.png`, `Rocket.png`, `Yoyo.png` | Toys (arch, rescue hop, progress portrait) | ~210 tall, feet at the bottom of the image |
| `Ice cube v1.png` | Ordinary ice + the frozen door in front of the toy | 9-sliced (border 230) so blocks can be 1.25 wide |
| `Ice cube v2.png` | Thick ice (2 hits) | 9-sliced |
| `Ice cube v3.png` | Thick ice after the first hit (partly melted) | cropped to its visible part |
| `Lava ball.png` | The ball (60 across) | glows + rolls + ember trail in code |
| `Paddle.png` | Stone paddle | cropped, 9-slice L/R 96 |
| `Bumper.png` | Stone bumpers, the level-7 divider, the level-8 bulkhead | cropped, 9-slice L/R 84 |
| `Angeled bumper.png` | Level-8 sloping bumpers (mirrored for the right side) | its slope (13.9 deg) is set in `IceField.angledArtSlope` |

## Still temporary (needed in the new style)

| File | On screen | Notes | Temp now |
|---|---|---|---|
| Race car | ~300 wide | Toy race car, side view (levels 2) | Reused: CountWithMe green sedan |
| Drum | ~260 wide | Wind-up toy drum with sticks (level 6) | Reused: CountWithMe drum |
| Robot | ~210 tall | Wind-up robot (level 8) | Reused: Robot Rescue red robot |
| Latch | 120x36 | Bolt either side of the ice door that slides open (levels 2, 8, 9) | Generated |
| Switch off / on | 110x110 | Level-9 switch under ice: off, then green when hit | Generated |
| Rail | 26 tall, 9-slice L/R 18 | Track under moving bumpers / moving ice (levels 5, 6, 10) | Generated |
| Droplet | 26x34 | Falling melt drop | Generated |
| Glow | 140x140 soft white circle | Ball glow, embers, steam, heat bloom, aim cue (tinted in code) | Generated |
| Aim dot | 22x22 | Aim-cue dots | Generated |
| Empty ice tile | 70x56 | Melted slot in the progress panel | Generated |
| Medal(s) | 360x480 | Toy Rescue + Workshop Rescue Champion | Reused: Robot Rescue medal |
| (optional) melt frames / splash | | A few frames of a block melting, a splash in the pool | done with tweens + steam now |

## HUD (Playschool shared, unchanged)

| Item | Source |
|---|---|
| Back button (top-left) | NewUI `BackButton.png` |
| Hint button (top-right) | NewUI `HintButtonIcon.png` |
| Progress panel | NewUI `Frame 1171276659.png` (9-slice) + `Circle.png` portrait |
| Timer pill (hidden, all levels untimed) | NewUI `Frame 1171276660.png` + `timerbutton.png` |
| Medal rays / stars | `EndPanelAssets/Shine.png`, NewUI `Star.png` |
