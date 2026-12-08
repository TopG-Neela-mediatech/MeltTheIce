"""Derived assets for the new art style (run after the art in Assets/ImportedAssets/Melt the ice changes):
- Generated/bg_extended.png: the Melt the Ice BG with its edges extended (mirrored sides, sky on top, pool colour
  below) so it can live inside the PlayArea and still cover any phone / tablet screen, aligned with the arch.
- 00Sounds/sfx_ice_sizzle.wav, sfx_ice_melt.wav: temporary sizzle / melt sounds for the ball hitting ice.
Run:  python Docs/Tools/make_new_style_extras.py"""
import os, wave, struct, random, math
from PIL import Image, ImageFilter, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "ImportedAssets", "Melt the ice")
GEN = os.path.join(ROOT, "Assets", "ImportedAssets", "0GameAssets", "MeltTheIce", "Generated")
SND = os.path.join(ROOT, "Assets", "ImportedAssets", "00Sounds")
PAD_X, PAD_Y = 400, 600

bg = Image.open(os.path.join(ART, "Melt the Ice BG.png")).convert("RGBA")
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
ext.convert("RGB").save(os.path.join(GEN, "bg_extended.png"))
print("bg_extended", ext.size)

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
