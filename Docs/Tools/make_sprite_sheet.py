"""Builds 'Docs/Melt the Ice - Sprite Sheet Reference.jpg': every graphic the final game needs, cropped from the
ten reference shots in D:\\MeltTheIce (low-res, for the artist). Run:  python Docs/Tools/make_sprite_sheet.py"""
import os
from PIL import Image, ImageDraw, ImageFont

SRC = r"D:\MeltTheIce"
OUT = os.path.join(os.path.dirname(__file__), "..", "Melt the Ice - Sprite Sheet Reference.jpg")
F = {
    1: "Penguin Rescue_ Melt the Ice-3.png", 2: "Melt the Ice, Rescue the Toy-5.png",
    3: "Melt the Ice, Rescue the Penguin-1.png", 4: "Level 4_ Melt the Ice, Rescue Penguin-4.png",
    5: "Level 5 Penguin Ice Rescue-2.png", 6: "Melt the Ice_ Rescue the Race Car-2.png",
    7: "Level 7_ Melt Ice, Rescue Teddy-4.png", 8: "Melt the Ice, Rescue the Drum-3.png",
    9: "Melt the ice, rescue the robot-1.png", 10: "Melt the Ice, Rescue the Rocket-5.png",
}

# (label, level shot, crop box x0, y0, x1, y1 in source pixels)
SECTIONS = [
    ("TOYS (alcove + portrait + freed pose)", [
        ("Penguin (wind-up)", 4, 380, 410, 565, 560),
        ("Penguin (happy)", 1, 385, 285, 625, 465),
        ("Penguin portrait", 4, 200, 120, 340, 240),
        ("Race car", 6, 370, 440, 620, 595),
        ("Teddy bear", 7, 375, 430, 565, 630),
        ("Wind-up drum", 8, 360, 405, 600, 575),
        ("Robot (wind-up)", 9, 370, 415, 585, 630),
        ("Rocket + trolley", 10, 405, 305, 605, 525),
    ]),
    ("ICE", [
        ("Ice block", 4, 525, 545, 690, 710),
        ("Ice melting (drip)", 4, 115, 555, 262, 700),
        ("Thick ice (2 markers)", 5, 150, 430, 330, 635),
        ("Thick ice (1 marker)", 5, 725, 430, 900, 635),
        ("Ice partly melted", 3, 400, 630, 595, 750),
        ("Ice chips", 3, 225, 740, 355, 805),
        ("Ice (glossy, small)", 10, 225, 535, 330, 630),
        ("Ice gem (L8 pocket)", 8, 185, 570, 315, 695),
        ("Thick ice striped", 6, 330, 615, 450, 735),
        ("Ice cover (L9)", 9, 670, 510, 820, 665),
    ]),
    ("BALL / PADDLE / AIM", [
        ("Warm ball", 4, 88, 762, 178, 852),
        ("Ball + label", 8, 440, 765, 590, 955),
        ("Paddle (arrows)", 4, 220, 1325, 720, 1470),
        ("Paddle (labelled)", 6, 85, 1245, 840, 1390),
        ("Swipe hint", 4, 290, 1465, 650, 1535),
        ("Aim dots + arrow", 2, 530, 765, 720, 1265),
        ("Rebound cue (V)", 9, 345, 1040, 770, 1200),
        ("Hit spark", 6, 600, 720, 705, 790),
    ]),
    ("BUMPERS / MECHANISMS", [
        ("Bumper (round)", 4, 255, 910, 685, 1130),
        ("Moving bumper + rail", 5, 100, 765, 950, 875),
        ("Bumper (target dot)", 10, 175, 795, 580, 905),
        ("Angled bumper L", 8, 30, 950, 360, 1165),
        ("Angled bumper R", 8, 565, 750, 890, 965),
        ("Moving ice frame", 6, 115, 580, 885, 770),
        ("Ice frame on rail", 10, 205, 510, 870, 665),
        ("Divider + latch", 7, 60, 735, 345, 910),
        ("Side latch locks", 2, 220, 430, 720, 550),
        ("Gate bar", 2, 85, 555, 855, 620),
        ("Switch (green)", 9, 230, 525, 365, 640),
        ("Switch + latch", 9, 585, 510, 825, 655),
        ("Door lock", 9, 490, 360, 570, 445),
        ("Exit sign", 10, 600, 345, 750, 505),
    ]),
    ("ENVIRONMENT", [
        ("Workshop BG (L1)", 1, 0, 0, 992, 1586),
        ("Alcove arch", 3, 270, 320, 740, 585),
        ("Alcove (snowflake)", 2, 270, 260, 670, 560),
        ("Side chute + arrows", 4, 0, 640, 115, 1560),
        ("Chute into trough", 6, 780, 880, 992, 1500),
        ("Water trough", 4, 20, 1545, 920, 1655),
        ("Trough label", 10, 340, 1380, 725, 1450),
        ("Shelf / tools", 4, 20, 295, 245, 465),
        ("Shelf boxes", 7, 0, 360, 165, 565),
        ("Drawers", 7, 785, 550, 941, 705),
        ("Snowflake panel", 4, 0, 475, 105, 640),
        ("Gear", 5, 895, 140, 1051, 295),
    ]),
    ("HUD (Playschool keeps NewUI back / hint)", [
        ("Target + ice progress", 4, 180, 100, 760, 250),
        ("Target panel (toy)", 7, 105, 125, 835, 345),
        ("Target / ice labels", 6, 115, 120, 885, 315),
        ("Title banner", 9, 195, 70, 855, 145),
        ("Progress tile full", 4, 360, 135, 450, 220),
        ("Progress tile empty", 4, 455, 135, 545, 220),
        ("Home / pause (ref)", 4, 15, 10, 145, 135),
    ]),
    ("FX", [
        ("Droplets", 4, 190, 720, 250, 845),
        ("Drip + ripple", 2, 495, 1555, 605, 1645),
        ("Falling water", 7, 840, 1030, 905, 1580),
    ]),
]

CELL_W, CELL_H, IMG_H, PAD, COLS = 190, 190, 150, 6, 8
try:
    FONT = ImageFont.truetype("arialbd.ttf", 13)
    HEAD = ImageFont.truetype("arialbd.ttf", 20)
    TITLE = ImageFont.truetype("arialbd.ttf", 24)
    SUB = ImageFont.truetype("arial.ttf", 14)
except OSError:
    FONT = HEAD = TITLE = SUB = ImageFont.load_default()

shots = {k: Image.open(os.path.join(SRC, v)).convert("RGB") for k, v in F.items()}
rows = sum((len(items) + COLS - 1) // COLS for _, items in SECTIONS)
W = COLS * (CELL_W + PAD) + PAD
H = 80 + len(SECTIONS) * 40 + rows * (CELL_H + PAD) + 20
sheet = Image.new("RGB", (W, H), (236, 241, 248))
d = ImageDraw.Draw(sheet)
d.text((10, 10), "Melt the Ice - required graphics (from reference shots, low-res)", font=TITLE, fill=(0, 132, 240))
d.text((10, 44), "Crops are for the artist only. Final names + sizes: Docs/Melt the Ice - Required Assets.md. "
       "Back + hint buttons stay from NewUI; no level banner, no pause.", font=SUB, fill=(60, 60, 60))
y = 76
for title, items in SECTIONS:
    d.text((10, y + 8), title, font=HEAD, fill=(30, 30, 40))
    y += 40
    for i, (label, lvl, x0, y0, x1, y1) in enumerate(items):
        col, row = i % COLS, i // COLS
        cx, cy = PAD + col * (CELL_W + PAD), y + row * (CELL_H + PAD)
        d.rectangle([cx, cy, cx + CELL_W, cy + CELL_H], fill=(208, 214, 224), outline=(170, 178, 190))
        crop = shots[lvl].crop((x0, y0, x1, y1))
        crop.thumbnail((CELL_W - 8, IMG_H - 4))
        sheet.paste(crop, (cx + (CELL_W - crop.width) // 2, cy + 4 + (IMG_H - 4 - crop.height) // 2))
        d.text((cx + 5, cy + IMG_H + 8), f"{label}", font=FONT, fill=(20, 20, 30))
        d.text((cx + 5, cy + IMG_H + 24), f"L{lvl}", font=FONT, fill=(110, 110, 120))
    y += ((len(items) + COLS - 1) // COLS) * (CELL_H + PAD)
sheet.save(OUT, quality=90)
print(os.path.abspath(OUT))
