"""Builds the 3 opening-story pictures from the game's existing art (no new art needed):
  story_1.png  the toys are frozen inside ice cubes          -> slide1
  story_2.png  Iyer and his hot, glowing lava ball            -> slide2
  story_3.png  paddle bounces the lava ball up into the ice   -> slide3
Output: Assets/ImportedAssets/0GameAssets/MeltTheIce/Generated/story_N.png (1520x1800 = the story's 760x900 picture
area at 2x, transparent so the game BG shows behind).  Run:  python Docs/Tools/make_story_slides.py"""
import math
import os
from PIL import Image, ImageEnhance, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "ImportedAssets", "Melt the ice")
MTI = os.path.join(ROOT, "Assets", "ImportedAssets", "0GameAssets", "MeltTheIce")
GEN = os.path.join(MTI, "Generated")
W, H = 1520, 1800


def load(path):
    im = Image.open(path).convert("RGBA")
    return im.crop(im.split()[3].getbbox())


def fit(im, w=None, h=None):
    if w and h:
        k = min(w / im.width, h / im.height)
    elif w:
        k = w / im.width
    else:
        k = h / im.height
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)


def alpha(im, a):
    im = im.copy()
    im.putalpha(im.split()[3].point(lambda v: int(v * a)))
    return im


def tint(im, rgb, a=1.0):
    """Colour a white/soft sprite (glow, snowflake, dot) keeping its alpha."""
    out = Image.new("RGBA", im.size, rgb + (0,))
    out.putalpha(im.split()[3].point(lambda v: int(v * a)))
    return out


def paste(canvas, im, cx, cy, rot=0):
    if rot:
        im = im.rotate(rot, resample=Image.BICUBIC, expand=True)
    canvas.alpha_composite(im, (round(cx - im.width / 2), round(cy - im.height / 2)))


def shadow(canvas, cx, cy, w):
    sh = Image.new("RGBA", (int(w), int(w * 0.22)), (0, 0, 0, 0))
    from PIL import ImageDraw
    ImageDraw.Draw(sh).ellipse((0, 0, sh.width - 1, sh.height - 1), fill=(20, 60, 110, 70))
    paste(canvas, sh.filter(ImageFilter.GaussianBlur(10)), cx, cy)


cube = load(os.path.join(ART, "Ice cube v1.png"))
ball = load(os.path.join(ART, "Lava ball.png"))
paddle = load(os.path.join(ART, "Paddle.png"))
iyer = load(os.path.join(MTI, "Reused", "Iyer.png"))
toys = [load(os.path.join(ART, n + ".png")) for n in ("Penguin", "Teddy", "Rocket", "Yoyo")]
glow = Image.open(os.path.join(GEN, "lava_glow.png")).convert("RGBA")
soft = Image.open(os.path.join(GEN, "glow.png")).convert("RGBA")
flake = Image.open(os.path.join(GEN, "snowflake.png")).convert("RGBA")
dot = Image.open(os.path.join(GEN, "dot.png")).convert("RGBA")
drop = Image.open(os.path.join(GEN, "droplet.png")).convert("RGBA")


def frozen_toy(toy, size, frost=0.28):
    """A toy stuck inside an ice cube: cube behind, a frosty bluish toy, then the cube again, see-through, on top."""
    c = fit(cube, size, size)
    out = Image.new("RGBA", c.size, (0, 0, 0, 0))
    out.alpha_composite(c)
    t = fit(toy, size * 0.72, size * 0.72)
    t = ImageEnhance.Color(t).enhance(0.9)
    blue = Image.new("RGBA", t.size, (150, 215, 255, 0))
    blue.putalpha(t.split()[3].point(lambda v: int(v * 0.15)))
    t.alpha_composite(blue)
    out.alpha_composite(t, ((c.width - t.width) // 2, (c.height - t.height) // 2))
    out.alpha_composite(alpha(c, frost))
    return out


def save(canvas, n):
    p = os.path.join(GEN, "story_%d.png" % n)
    canvas.save(p)
    print("->", p)


# 1. Brrr! The toys are frozen inside the ice cubes.
c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
cells = [(400, 520, -6), (1120, 500, 5), (420, 1260, 4), (1100, 1280, -5)]
for (x, y, r), toy in zip(cells, toys):
    shadow(c, x, y + 330, 520)
    paste(c, frozen_toy(toy, 620), x, y, r)
for x, y, s, r in [(760, 170, 150, 0), (770, 900, 190, 15), (130, 900, 110, 30), (1400, 880, 120, 10), (760, 1650, 130, 25)]:
    paste(c, tint(fit(flake, s, s), (255, 255, 255), 0.95), x, y, r)
save(c, 1)

# 2. Iyer has a hot lava ball - it melts ice!
c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
shadow(c, 470, 1660, 520)
paste(c, fit(iyer, h=1560), 470, 900)
paste(c, tint(fit(soft, 1100, 1100), (255, 140, 30), 0.85), 1080, 820)
paste(c, tint(fit(glow, 760, 760), (255, 110, 20), 0.95), 1080, 820)
paste(c, fit(ball, 470, 470), 1080, 820)
for i in range(9):  # embers rising off the ball
    a = -math.pi / 2 + (i - 4) * 0.28
    d = 330 + (i % 3) * 70
    s = 70 - (i % 3) * 16
    paste(c, tint(fit(soft, s, s), (255, 200 - (i % 3) * 50, 60), 0.9), 1080 + math.cos(a) * d * 0.8, 820 + math.sin(a) * d)
# a little ice cube melting next to the ball
paste(c, alpha(fit(cube, 260, 260), 0.9), 1180, 1380, -8)
for x, y in [(1120, 1560), (1230, 1590), (1300, 1530)]:
    paste(c, tint(fit(drop, 60, 80), (90, 190, 255), 0.95), x, y)
save(c, 2)

# 3. Slide the paddle, bounce the ball, free the toys!
c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
paste(c, frozen_toy(toys[0], 560), 1060, 400, 4)
p0, p1, p2 = (520, 1380), (300, 700), (900, 470)  # bounce path: paddle -> wall-ish -> ice
for i in range(9, 22):  # dotted aim line, ahead of the ball
    t = i / 21
    x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0]
    y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]
    paste(c, tint(fit(dot, 34, 34), (255, 255, 255), 0.9), x, y)
def curve(t):
    return ((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0],
            (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1])
bx, by = curve(0.42)  # ball partway up the dotted path, its fire trail following the path back down
for i in range(1, 11):
    k = i / 10
    x, y = curve(0.42 - 0.035 * i)
    s = int(170 * (1 - k * 0.7))
    col = (255, int(220 - 150 * k), int(80 - 60 * k))
    paste(c, tint(fit(soft, s, s), col, 0.85 * (1 - k)), x, y)
paste(c, tint(fit(glow, 330, 330), (255, 110, 20), 0.95), bx, by)
paste(c, fit(ball, 210, 210), bx, by)
shadow(c, 760, 1590, 700)
paste(c, fit(paddle, w=720), 760, 1470)
for dx in (-470, 470):  # "slide" arrows: soft chevrons of dots
    for j in range(3):
        paste(c, tint(fit(dot, 30 - j * 6, 30 - j * 6), (255, 255, 255), 0.9 - j * 0.25), 760 + dx + (j * 45 if dx > 0 else -j * 45), 1470)
save(c, 3)
