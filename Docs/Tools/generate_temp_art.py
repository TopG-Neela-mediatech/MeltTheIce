"""Temporary art for Melt the Ice (prototype only; replace with the final sprites listed in
Docs/Melt the Ice - Required Assets.md). Run:  python Docs/Tools/generate_temp_art.py
Draws at 4x and downsamples for clean edges. Also copies the reused toys / medal / sounds."""
import math, os, shutil
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
GEN = os.path.join(ROOT, "Assets", "ImportedAssets", "0GameAssets", "MeltTheIce", "Generated")
REUSED = os.path.join(ROOT, "Assets", "ImportedAssets", "0GameAssets", "MeltTheIce", "Reused")
SOUNDS = os.path.join(ROOT, "Assets", "ImportedAssets", "00Sounds")
PROJECTS = os.path.abspath(os.path.join(ROOT, ".."))
SS = 4

for d in (GEN, REUSED, SOUNDS):
    os.makedirs(d, exist_ok=True)


def canvas(w, h):
    im = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def save(im, name, w, h):
    im.resize((w, h), Image.LANCZOS).save(os.path.join(GEN, name))


def S(*v):
    return [x * SS for x in v]


def rr(d, box, r, fill, outline=None, width=0):
    d.rounded_rectangle(S(*box), r * SS, fill=fill, outline=outline, width=width * SS)


def ellipse(d, box, fill, outline=None, width=0):
    d.ellipse(S(*box), fill=fill, outline=outline, width=width * SS)


# ---------------------------------------------------------------- background
def background():
    w, h = 1080, 1920
    im = Image.new("RGBA", (w, h))
    px = im.load()
    top, bot = (186, 224, 250), (140, 200, 244)
    for y in range(h):
        t = y / h
        c = tuple(int(top[i] * (1 - t) + bot[i] * t) for i in range(3)) + (255,)
        for x in range(w):
            px[x, y] = c
    d = ImageDraw.Draw(im)
    sil = (120, 180, 232, 255)
    # shelves with boxes
    for y0, side in ((520, 0), (520, 1), (1180, 0), (1180, 1)):
        x0 = 20 if side == 0 else w - 250
        d.rounded_rectangle([x0, y0, x0 + 230, y0 + 18], 8, fill=sil)
        d.rounded_rectangle([x0 + 20, y0 - 90, x0 + 110, y0], 10, fill=sil)
        d.rounded_rectangle([x0 + 125, y0 - 60, x0 + 210, y0], 10, fill=sil)
    # gears
    for cx, cy, r in ((90, 330, 60), (w - 90, 330, 60), (70, 1600, 45), (w - 70, 1600, 45)):
        for k in range(8):
            a = k * math.pi / 4
            d.rounded_rectangle([cx + math.cos(a) * r - 16, cy + math.sin(a) * r - 16, cx + math.cos(a) * r + 16, cy + math.sin(a) * r + 16], 5, fill=sil)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=sil)
        d.ellipse([cx - r * 0.4, cy - r * 0.4, cx + r * 0.4, cy + r * 0.4], fill=(170, 212, 246, 255))
    im.save(os.path.join(GEN, "bg_workshop.png"))


def alcove():
    w, h = 520, 400
    im, d = canvas(w, h)
    rr(d, (0, 0, w, h + 200), 230, (150, 205, 245, 255))
    rr(d, (34, 34, w - 34, h + 200), 200, (58, 128, 196, 255))
    d.rectangle(S(0, h - 4, w, h), fill=(0, 0, 0, 0))
    save(im, "alcove.png", w, h)


def gate():
    w, h = 480, 48
    im, d = canvas(w, h)
    rr(d, (0, 0, w, h), 14, (120, 136, 160, 255))
    rr(d, (0, 0, w, h - 10), 14, (164, 178, 198, 255))
    for x in range(30, w, 70):
        ellipse(d, (x - 7, 12, x + 7, 26), (110, 124, 148, 255))
    save(im, "gate.png", w, h)


# ---------------------------------------------------------------- ice
ICE = (64, 222, 246, 255)
ICE_DARK = (20, 190, 228, 255)
ICE_EDGE = (180, 245, 255, 255)


def ice_block(name, markers, half=False):
    w, h = 200, 160
    im, d = canvas(w, h)
    top = 46 if half else 4
    rr(d, (4, top, w - 4, h - 4), 26, ICE_DARK)
    rr(d, (4, top, w - 4, h - 16), 26, ICE)
    rr(d, (4, top, w - 4, h - 16), 26, None, ICE_EDGE, 4)
    # gloss streak
    d.polygon(S(30, top + 20, 60, top + 20, 30, top + 50), fill=(255, 255, 255, 200))
    d.line(S(40, top + 70, 90, top + 20), fill=(255, 255, 255, 140), width=10 * SS)
    if half:  # melted, wavy top + drips
        for i in range(5):
            cx = 30 + i * 36
            ellipse(d, (cx - 22, top - 14, cx + 22, top + 18), ICE)
        ellipse(d, (88, h - 20, 108, h + 4), ICE_DARK)
    for i in range(markers):
        cy = h * 0.5 + (i - (markers - 1) / 2) * 34 + (12 if half else 0)
        ellipse(d, (w - 60, cy - 12, w - 36, cy + 12), (255, 255, 255, 230))
    save(im, name, w, h)


def tile_empty():
    w = h = 120
    im, d = canvas(w, h)
    rr(d, (6, 6, w - 6, h - 6), 22, (220, 240, 252, 200), (150, 205, 240, 255), 6)
    save(im, "tile_empty.png", w, h)


def droplet():
    w, h = 48, 64
    im, d = canvas(w, h)
    d.polygon(S(24, 2, 6, 38, 42, 38), fill=(40, 150, 240, 255))
    ellipse(d, (6, 22, 42, 60), (40, 150, 240, 255))
    ellipse(d, (14, 34, 22, 46), (200, 235, 255, 255))
    save(im, "droplet.png", w, h)


# ---------------------------------------------------------------- ball / paddle / bumpers
def ball():
    w = h = 128
    im, d = canvas(w, h)
    ellipse(d, (4, 4, 124, 124), (232, 98, 10, 255))
    ellipse(d, (8, 4, 120, 112), (255, 140, 30, 255))
    ellipse(d, (28, 20, 60, 50), (255, 214, 160, 255))
    save(im, "ball.png", w, h)


def arrow(d, cx, cy, s, direction, fill):
    k = direction
    d.polygon(S(cx + k * s, cy, cx, cy - s * 0.8, cx, cy + s * 0.8), fill=fill)
    d.rectangle(S(min(cx, cx - k * s * 0.9), cy - s * 0.32, max(cx, cx - k * s * 0.9), cy + s * 0.32), fill=fill)


def paddle():
    w, h = 640, 120
    im, d = canvas(w, h)
    rr(d, (0, 10, w, h), 55, (0, 140, 128, 255))
    rr(d, (0, 0, w, h - 16), 52, (0, 184, 166, 255))
    rr(d, (14, 8, w - 14, 40), 18, (60, 214, 196, 255))
    arrow(d, 110, 54, 34, -1, (160, 245, 232, 255))
    arrow(d, w - 110, 54, 34, 1, (160, 245, 232, 255))
    save(im, "paddle.png", w, h)


def bumper():  # 9-slice capsule: border = 75 px left/right
    w, h = 300, 150
    im, d = canvas(w, h)
    rr(d, (0, 10, w, h), 70, (112, 52, 190, 255))
    rr(d, (0, 0, w, h - 18), 66, (150, 88, 226, 255))
    rr(d, (24, 14, w - 24, 46), 16, (186, 140, 240, 255))
    save(im, "bumper.png", w, h)


def wall_block():  # 9-slice grey metal (divider, pocket walls)
    w, h = 120, 120
    im, d = canvas(w, h)
    rr(d, (0, 0, w, h), 22, (120, 136, 160, 255))
    rr(d, (0, 0, w, h - 10), 22, (168, 182, 202, 255))
    rr(d, (10, 8, w - 10, 26), 8, (196, 208, 224, 255))
    save(im, "wall_block.png", w, h)


def rail():  # 9-slice thin rail with end stops
    w, h = 120, 30
    im, d = canvas(w, h)
    rr(d, (0, 6, w, h - 6), 9, (88, 150, 210, 255))
    rr(d, (0, 0, 18, h), 8, (70, 120, 180, 255))
    rr(d, (w - 18, 0, w, h), 8, (70, 120, 180, 255))
    save(im, "rail.png", w, h)


def switch(name, on):
    w = h = 140
    im, d = canvas(w, h)
    ellipse(d, (4, 10, 136, 138), (90, 110, 140, 255))
    ellipse(d, (4, 4, 136, 130), (150, 166, 190, 255))
    c = (60, 200, 70, 255) if on else (240, 70, 70, 255)
    c2 = (150, 240, 150, 255) if on else (255, 160, 150, 255)
    ellipse(d, (26, 22, 114, 108), c)
    ellipse(d, (42, 34, 70, 58), c2)
    save(im, name, w, h)


def latch():
    w, h = 170, 50
    im, d = canvas(w, h)
    rr(d, (0, 8, w - 30, h - 8), 14, (250, 200, 40, 255))
    ellipse(d, (w - 50, 0, w, h), (250, 200, 40, 255))
    ellipse(d, (w - 38, 12, w - 12, h - 12), (255, 236, 150, 255))
    save(im, "latch.png", w, h)


def lock():
    w, h = 90, 110
    im, d = canvas(w, h)
    d.arc(S(18, 4, 72, 62), 180, 360, fill=(70, 120, 180, 255), width=12 * SS)
    d.rectangle(S(18, 30, 30, 50), fill=(70, 120, 180, 255))
    d.rectangle(S(60, 30, 72, 50), fill=(70, 120, 180, 255))
    rr(d, (6, 46, 84, 108), 14, (70, 120, 180, 255))
    ellipse(d, (37, 62, 53, 78), (200, 230, 250, 255))
    save(im, "lock.png", w, h)


# ---------------------------------------------------------------- frame / water / chute
def frame():  # 9-slice outline of the play field
    w = h = 200
    im, d = canvas(w, h)
    rr(d, (0, 0, w, h), 70, (110, 172, 228, 255))
    rr(d, (22, 22, w - 22, h - 22), 52, (168, 214, 246, 255))
    rr(d, (34, 34, w - 34, h - 34), 42, (0, 0, 0, 0))
    save(im, "frame.png", w, h)


def trough():  # 9-slice tray
    w, h = 200, 140
    im, d = canvas(w, h)
    rr(d, (0, 0, w, h), 40, (204, 232, 250, 255))
    rr(d, (18, 0, w - 18, h - 18), 28, (166, 212, 244, 255))
    save(im, "trough.png", w, h)


def water():  # 9-slice water body with a wavy top
    w, h = 200, 120
    im, d = canvas(w, h)
    rr(d, (0, 20, w, h), 24, (30, 140, 236, 255))
    for i in range(6):
        cx = 18 + i * 34
        ellipse(d, (cx - 22, 6, cx + 22, 36), (30, 140, 236, 255))
    d.line(S(20, 40, w - 20, 40), fill=(140, 210, 255, 255), width=5 * SS)
    save(im, "water.png", w, h)


def chute():  # vertical 9-slice pipe
    w, h = 80, 200
    im, d = canvas(w, h)
    rr(d, (0, 0, w, h), 36, (110, 172, 228, 255))
    rr(d, (14, 14, w - 14, h - 14), 24, (160, 208, 244, 255))
    save(im, "chute.png", w, h)


def dot():
    w = h = 32
    im, d = canvas(w, h)
    ellipse(d, (2, 2, 30, 30), (255, 255, 255, 255))
    save(im, "dot.png", w, h)


def glow():
    w = h = 256
    im = Image.new("RGBA", (w, h))
    px = im.load()
    for y in range(h):
        for x in range(w):
            r = math.hypot(x - w / 2, y - h / 2) / (w / 2)
            a = max(0.0, 1 - r) ** 2
            px[x, y] = (255, 255, 255, int(a * 255))
    im.save(os.path.join(GEN, "glow.png"))


# ---------------------------------------------------------------- toys
def penguin(name="toy_penguin.png", happy=False):
    w, h = 400, 440
    im, d = canvas(w, h)
    ellipse(d, (70, 390, 180, 436), (250, 160, 30, 255))  # feet
    ellipse(d, (220, 390, 330, 436), (250, 160, 30, 255))
    ellipse(d, (40, 60, 360, 420), (34, 40, 60, 255))  # body
    ellipse(d, (20, 180, 110, 340), (34, 40, 60, 255))  # flippers
    ellipse(d, (290, 180, 380, 340), (34, 40, 60, 255))
    ellipse(d, (90, 140, 310, 410), (252, 250, 245, 255))  # belly
    ellipse(d, (110, 60, 290, 230), (252, 250, 245, 255))  # face
    for ex in (155, 245):
        if happy:
            d.arc(S(ex - 22, 120, ex + 22, 160), 200, 340, fill=(34, 40, 60, 255), width=8 * SS)
        else:
            ellipse(d, (ex - 18, 118, ex + 18, 160), (34, 40, 60, 255))
            ellipse(d, (ex - 6, 124, ex + 6, 136), (255, 255, 255, 255))
    d.polygon(S(170, 168, 230, 168, 200, 200), fill=(250, 150, 30, 255))  # beak
    ellipse(d, (115, 165, 145, 185), (255, 170, 170, 200))
    ellipse(d, (255, 165, 285, 185), (255, 170, 170, 200))
    # wind-up key
    d.rectangle(S(355, 240, 380, 256), fill=(240, 190, 40, 255))
    ellipse(d, (370, 196, 400, 250), (240, 190, 40, 255))
    ellipse(d, (370, 246, 400, 300), (240, 190, 40, 255))
    ellipse(d, (380, 214, 392, 232), (34, 40, 60, 0))
    save(im, name, w, h)


def rocket():
    w, h = 300, 440
    im, d = canvas(w, h)
    d.polygon(S(70, 300, 10, 400, 100, 380), fill=(255, 200, 40, 255))  # fins
    d.polygon(S(230, 300, 290, 400, 200, 380), fill=(255, 200, 40, 255))
    rr(d, (70, 110, 230, 400), 70, (140, 70, 200, 255))  # body
    d.polygon(S(70, 170, 150, 0, 230, 170), fill=(140, 70, 200, 255))
    d.polygon(S(112, 80, 150, 0, 188, 80), fill=(240, 60, 60, 255))  # nose
    ellipse(d, (100, 170, 200, 270), (255, 200, 40, 255))  # window
    ellipse(d, (118, 188, 182, 252), (60, 150, 240, 255))
    ellipse(d, (130, 198, 150, 218), (200, 235, 255, 255))
    rr(d, (110, 390, 190, 430), 14, (240, 60, 60, 255))
    save(im, "toy_rocket.png", w, h)


def medal_ribbon():
    pass


def copy_reused():
    src = {
        "toy_car.png": "CountWithMe/Assets/ImportedAssets/Images/Objects 1/Car.png",
        "toy_drum.png": "CountWithMe/Assets/ImportedAssets/Images/Objects 1/Drum.png",
        "toy_teddy.png": "CountWithMe/Assets/ImportedAssets/Images/Animals/Bear.png",
        "toy_robot.png": "RobotRescue/Assets/ImportedAssets/0GameAssets/RobotRescue/Reused/StrandedRobot.png",
        "medal.png": "RobotRescue/Assets/ImportedAssets/0GameAssets/RobotRescue/Generated/medal_hero.png",
        "Iyer.png": "RobotRescue/Assets/ImportedAssets/0GameAssets/RobotRescue/Reused/Iyer.png",
    }
    for dst, s in src.items():
        im = Image.open(os.path.join(PROJECTS, s)).convert("RGBA")
        bbox = im.getbbox()
        if bbox:
            im = im.crop(bbox)  # tight crop so the rect aspect matches the art
        im.save(os.path.join(REUSED, dst))
    for f in ("BGM.mp3", "Click.mp3", "Correct.mp3", "Incorrect.mp3", "Siren.mp3"):
        dst = os.path.join(SOUNDS, f)
        if not os.path.exists(dst):
            shutil.copyfile(os.path.join(PROJECTS, "RobotRescue/Assets/ImportedAssets/00Sounds", f), dst)


if __name__ == "__main__":
    background(); alcove(); gate()
    ice_block("ice_block.png", 0); ice_block("ice_thick.png", 2); ice_block("ice_thick_half.png", 1, half=True)
    tile_empty(); droplet(); ball(); paddle(); bumper(); wall_block(); rail()
    switch("switch_off.png", False); switch("switch_on.png", True); latch(); lock()
    frame(); trough(); water(); chute(); dot(); glow()
    penguin(); penguin("toy_penguin_happy.png", True); rocket()
    copy_reused()
    print("done ->", GEN)
