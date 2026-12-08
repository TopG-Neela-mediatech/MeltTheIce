"""Derived assets for the new art style (run after the art in Assets/ImportedAssets/Melt the ice changes):
- Generated/bg_extended.png: the Melt the Ice BG v2 with its edges extended (mirrored sides, sky on top, pool colour
  below) so it can live inside the PlayArea and still cover any phone / tablet screen, aligned with the arch.
- Generated/bg_pool.png: the bottom slice of bg_extended (pillars + water pool, from source row POOL_ROW down). The
  game slides it down on tall screens (PlayAreaBottomFit); bg_extended has that slice replaced by plain sky so the
  gap it leaves is seamless.
- 00Sounds/sfx_ice_sizzle.wav, sfx_ice_melt.wav: temporary sizzle / melt sounds for the ball hitting ice.
- 00Sounds/sfx_confetti.wav: temporary level-won confetti pop.
Run:  python Docs/Tools/make_new_style_extras.py"""
import os, wave, struct, random, math
from PIL import Image, ImageFilter, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "ImportedAssets", "Melt the ice")
GEN = os.path.join(ROOT, "Assets", "ImportedAssets", "0GameAssets", "MeltTheIce", "Generated")
SND = os.path.join(ROOT, "Assets", "ImportedAssets", "00Sounds")
PAD_X, PAD_Y = 400, 600
POOL_ROW = 1385   # source row where the pillars start (everything above it at this row is plain sky)

bg = Image.open(os.path.join(ART, "Melt the Ice BG v2.png")).convert("RGBA")
bg.paste(bg.crop((0, 2, bg.width, 3)).resize((bg.width, 2)), (0, 0))   # the source has a 1px white top row
W, H = bg.width + 2 * PAD_X, bg.height + 2 * PAD_Y
mid = Image.new("RGBA", (W, bg.height))
mid.paste(bg, (PAD_X, 0))
mid.paste(ImageOps.mirror(bg.crop((0, 0, PAD_X, bg.height))), (0, 0))                 # mirrored ice walls
mid.paste(ImageOps.mirror(bg.crop((bg.width - PAD_X, 0, bg.width, bg.height))), (PAD_X + bg.width, 0))
ext = Image.new("RGBA", (W, H))
ext.paste(mid.crop((0, 2, W, 3)).resize((W, PAD_Y)), (0, 0))                              # sky above
ext.paste(mid, (0, PAD_Y))
ext.paste(mid.crop((0, bg.height - 1, W, bg.height)).resize((W, PAD_Y)), (0, PAD_Y + bg.height))  # pool rim below
# soften only the added margins so mirrored seams don't draw the eye
soft = ext.filter(ImageFilter.GaussianBlur(6))
mask = Image.new("L", ext.size, 255)
mask.paste(0, (PAD_X, PAD_Y, PAD_X + bg.width, PAD_Y + bg.height))
ext = Image.composite(soft, ext, mask.filter(ImageFilter.GaussianBlur(20)))
cut = PAD_Y + POOL_ROW
pool = ext.crop((0, cut, W, H))
pool.convert("RGB").save(os.path.join(GEN, "bg_pool.png"))
ext.paste(ext.crop((0, cut - 1, W, cut)).resize((W, H - cut)), (0, cut))             # plain sky where the pool was
ext.convert("RGB").save(os.path.join(GEN, "bg_extended.png"))
print("bg_extended", ext.size, "bg_pool", pool.size, "pool centre y", 1560 - (cut + H) / 2)

def write(name, samples, rate=44100):
    path = os.path.join(SND, name)
    with wave.open(path, "w") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
        peak = max(1e-6, max(abs(s) for s in samples))
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s / peak * 0.8)) * 32767)) for s in samples))
    print(name, len(samples) / rate, "s")

def sizzle(dur, rate=44100, seed=1, crackle=0.03):
    rnd = random.Random(seed)
    out, lp, hp_prev, hp = [], 0.0, 0.0, 0.0
    n = int(dur * rate)
    for i in range(n):
        t = i / rate
        x = rnd.uniform(-1, 1)
        hp = 0.97 * (hp + x - hp_prev); hp_prev = x       # high-pass: hiss
        lp += 0.35 * (hp - lp)                            # gentle low-pass: not harsh
        env = min(1, t / 0.012) * math.exp(-t / (dur * 0.35))
        s = lp * env
        if rnd.random() < crackle * env: s += rnd.uniform(-1, 1) * 2.5 * env   # pops
        out.append(s)
    return out

def drip(dur=0.18, rate=44100, f0=1400, f1=520):
    out = []
    for i in range(int(dur * rate)):
        t = i / rate
        f = f0 + (f1 - f0) * (t / dur)
        out.append(math.sin(2 * math.pi * f * t) * math.exp(-t / 0.05))
    return out

write("sfx_ice_sizzle.wav", sizzle(0.42, seed=3))
melt = sizzle(0.8, seed=7, crackle=0.02)
d = drip()
off = int(0.42 * 44100)
for i, s in enumerate(d):
    melt[off + i] += s * 0.9
write("sfx_ice_melt.wav", melt)

def tone(f, dur, rate=44100, decay=0.15, start=0.0):
    out = []
    for i in range(int(dur * rate)):
        t = i / rate
        out.append((math.sin(2 * math.pi * f * t) + 0.3 * math.sin(4 * math.pi * f * t)) * min(1, t / 0.005) * math.exp(-t / decay))
    return out

def mix(total, parts, rate=44100):
    out = [0.0] * int(total * rate)
    for start, samples, gain in parts:
        o = int(start * rate)
        for i, x in enumerate(samples):
            if o + i < len(out): out[o + i] += x * gain
    return out

# Confetti: a soft pop, then a sprinkle of bright sparkles.
rnd = random.Random(11)
pop = [x * 1.6 for x in sizzle(0.12, seed=5, crackle=0.0)]
parts = [(0.0, pop, 1.0), (0.0, tone(180, 0.15, decay=0.04), 0.8)]
for k in range(14):
    parts.append((0.06 + k * 0.045 + rnd.uniform(0, 0.02), tone(rnd.choice([1568, 1760, 2093, 2349, 2637]), 0.3, decay=0.08), 0.35))
write("sfx_confetti.wav", mix(1.0, parts))

# Lava-ball glow: a soft white disc with a much flatter falloff than glow.png, so the tinted halo reads as hot and big.
N = 256
lg = Image.new("RGBA", (N, N))
px = lg.load()
for y in range(N):
    for x in range(N):
        r = math.hypot(x - N / 2 + 0.5, y - N / 2 + 0.5) / (N / 2)
        a = max(0.0, 1 - r * r) ** 1.6 if r < 1 else 0.0
        px[x, y] = (255, 255, 255, int(255 * a))
lg.save(os.path.join(GEN, "lava_glow.png"))
print("lava_glow", lg.size)

# Flame tongue (white, tinted in code): a soft teardrop, round at the bottom, pointed at the top.
W2, H2 = 128, 192
fl = Image.new("RGBA", (W2, H2))
px = fl.load()
for y in range(H2):
    for x in range(W2):
        v = 1 - y / (H2 - 1)                 # 0 bottom .. 1 top
        cx = (x - W2 / 2 + 0.5) / (W2 / 2)
        # half-width: round base (circle of radius 0.5 at v~0.3), tapering to a point at the top
        if v < 0.3:
            half = math.sqrt(max(0.0, 1 - ((0.3 - v) / 0.3) ** 2))
        else:
            half = (1 - (v - 0.3) / 0.7) ** 1.3
        d = abs(cx) / max(half, 1e-4)
        a = max(0.0, 1 - d) ** 0.8 if half > 0 else 0.0
        a *= min(1.0, v / 0.04 + 0.2) if v < 0.05 else 1.0
        px[x, y] = (255, 255, 255, int(255 * min(1.0, a * 1.15)))
fl = fl.filter(ImageFilter.GaussianBlur(2.5))
fl.save(os.path.join(GEN, "flame.png"))

# Snowflake: a soft round flake with a brighter centre.
N3 = 64
sf = Image.new("RGBA", (N3, N3))
px = sf.load()
for y in range(N3):
    for x in range(N3):
        r = math.hypot(x - N3 / 2 + 0.5, y - N3 / 2 + 0.5) / (N3 / 2)
        a = max(0.0, 1 - r) ** 1.4
        px[x, y] = (255, 255, 255, int(255 * min(1.0, a * 1.6)))
sf.save(os.path.join(GEN, "snowflake.png"))
print("flame", fl.size, "snowflake", sf.size)

# Soft ring for the paddle-hit flash (white, tinted in code).
N4 = 128
rg = Image.new("RGBA", (N4, N4))
px = rg.load()
for y in range(N4):
    for x in range(N4):
        r = math.hypot(x - N4 / 2 + 0.5, y - N4 / 2 + 0.5) / (N4 / 2)
        a = max(0.0, 1 - abs(r - 0.78) / 0.16) ** 1.5
        px[x, y] = (255, 255, 255, int(255 * a))
rg.save(os.path.join(GEN, "ring.png"))
print("ring", rg.size)
