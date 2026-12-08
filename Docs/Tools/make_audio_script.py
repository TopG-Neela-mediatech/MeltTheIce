"""Writes AudioXL/Melt the Ice - Audio Script.xlsx (Sheet1, same columns + widths as every Playschool game).
Keys must match AudioMapper in Assets/Scripts/SoundManager.cs. Run:  python Docs/Tools/make_audio_script.py"""
import os
import openpyxl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "AudioXL", "Melt the Ice - Audio Script.xlsx")
A = "melttheice"

ROWS = [
    "## Opening story (first launch only; the slide captions in the builder's BuildStory() are the same text)",
    ("Look! Tappu's toy penguin goes waddle, waddle, right into the ice palace!", "Cheerful", "slide1"),
    ("Oh no! Brrr! The cooling machine froze all the toys behind an ice door!", "Informative", "slide2"),
    ("Iyer has a warming machine. It shoots a hot, glowing lava ball!", "Excited", "slide3"),
    ("Slide the paddle and bounce the lava ball into the ice. Let's melt it and save the toys!", "Encouraging", "slide4"),
    "## Level intros (toy + objective in one line, never a level number; toys: penguin, teddy, yoyo, rocket, penguin, teddy, rocket, yoyo, teddy, penguin)",
    ("The penguin is frozen behind the ice door. Slide the paddle to send the lava ball up, and bounce it back to melt the ice!", "Encouraging", "levelintro1"),
    ("Teddy is stuck! Ice holds both latches shut. Catch the ball near the edge of the paddle to send it to the sides!", "Informative", "levelintro2"),
    ("Free the yoyo! This ice is thick. Hit each block two times to melt it.", "Informative", "levelintro3"),
    ("The rocket is waiting! A rock is in the way. Bounce the ball past it, or let it bounce off the rock into the ice!", "Encouraging", "levelintro4"),
    ("The penguin is back! Watch the moving rock and send the ball up the open side.", "Excited", "levelintro5"),
    ("Teddy is behind moving ice. Aim where the ice is going to be!", "Excited", "levelintro6"),
    ("The rocket is behind two frozen doors. Melt the front ice first, then the thick ice behind it.", "Cheerful", "levelintro7"),
    ("The yoyo is stuck between sloping rocks. Use them to bounce the ball into each side pocket!", "Informative", "levelintro8"),
    ("Ice covers two switches. Melt the ice, then hit each switch until it turns green, and Teddy is free!", "Informative", "levelintro9"),
    ("The penguin is the last toy! The ice is moving. Watch it, then aim!", "Excited", "levelintro10"),
    "## First catch",
    ("Great catch! Now the ball goes back up to the ice.", "Cheerful", "firstcatch"),
    "## Ball hits ice (an ice block melts away) - one picked at random, throttled",
    ("Sizzle! The ice is melting!", "Excited", "melt1"),
    ("Drip, drip! The ice turns into water!", "Cheerful", "melt2"),
    ("Hot lava melts cold ice. Well done!", "Encouraging", "melt3"),
    ("Whoosh! Another ice block is gone!", "Excited", "melt4"),
    ("Great shot! Keep melting!", "Encouraging", "melt5"),
    ("Pop! Bye-bye, ice!", "Cheerful", "melt6"),
    "## Ball hits thick ice (it shrinks)",
    ("Thick ice! Hit it one more time!", "Encouraging", "thick1"),
    ("It's getting smaller. Once more!", "Encouraging", "thick2"),
    ("Crack! Just one more hit!", "Excited", "thick3"),
    "## Ball missed the paddle (a heart is lost, the ball comes back)",
    ("Oops! The ball fell down. It's coming back, try again!", "Encouraging", "miss1"),
    ("Don't worry! Keep your eyes on the ball.", "Encouraging", "miss2"),
    ("Oh, so close! Slide the paddle under the ball.", "Encouraging", "miss3"),
    ("Uh-oh! You lost a heart. You can do it!", "Encouraging", "miss4"),
    "## Aim hint (3 catches in a row with no useful hit) - one picked at random",
    ("Catch the ball on this side of the paddle to send it to the ice.", "Informative", "aimcue1"),
    ("Follow the dots! Hit the ball with the edge of the paddle.", "Informative", "aimcue2"),
    "## Latches, doors and switches",
    ("Click! A latch is open.", "Cheerful", "latch1"),
    ("One latch done!", "Cheerful", "latch2"),
    ("The first door is open! Now melt the thick ice behind it.", "Excited", "divideropen"),
    ("The switch is free! Now hit it with the ball.", "Excited", "switchexposed"),
    ("Click! The switch is green.", "Cheerful", "switchon1"),
    ("Yes! That switch is on.", "Cheerful", "switchon2"),
    "## Rescues (the ice door melts + the toy is freed, in one line)",
    ("The ice door melts! The penguin waddles out and does its wind-up dance!", "Excited", "rescue_penguin"),
    ("Teddy is free! Sonu gives Teddy a big hug.", "Cheerful", "rescue_teddy"),
    ("The rocket is free! Three, two, one, whoosh!", "Excited", "rescue_rocket"),
    ("The yoyo is free! Up and down, up and down!", "Cheerful", "rescue_yoyo"),
    "## Level won (as the win pop-up opens, after the rescue) - one picked at random",
    ("Yay! You rescued the toy!", "Excited", "levelwin1"),
    ("Hooray! Another toy is free! You did it!", "Excited", "levelwin2"),
    ("Yay! The toy is safe and happy!", "Cheerful", "levelwin3"),
    ("Woo-hoo! Super rescue!", "Excited", "levelwin4"),
    "## Level lost (last heart gone, retry pop-up) - one picked at random",
    ("Oh no! Let's try rescuing the toy again!", "Encouraging", "levellose1"),
    ("Oh no, no hearts left! Try again, the toy is waiting for you!", "Encouraging", "levellose2"),
    ("Uh-oh! That's okay. Let's try to rescue the toy one more time!", "Encouraging", "levellose3"),
    "## Medals",
    ("You saved five toys! Here is your Toy Rescue medal!", "Excited", "medal_toyrescue"),
    ("All the toys are free! You are the Workshop Rescue Champion!", "Excited", "medal_champion"),
    "## Ending story (after the last rescue; the slide captions in the builder's BuildOutro() are the same text)",
    ("Hooray! The penguin, Teddy, the yoyo and the rocket are all free!", "Excited", "outro1"),
    ("Iyer switches off the cooling machine. No more frozen toys!", "Cheerful", "outro2"),
    ("Thank you for melting the ice, little hero! Come back and play again soon!", "Cheerful", "outro3"),
]


# ---------------------------------------------------------------------------------------------------------------------
# Sheet: same columns, widths and styling as the earlier Playschool sheets (Tug Battle / Three In A Row / Sonu):
# bold header, Arial 10, top-aligned, long lines wrapped.
from openpyxl.styles import Alignment, Font

entries = [r for r in ROWS if isinstance(r, tuple)]
keys = [k for _, _, k in entries]
assert len(keys) == len(set(keys)), "duplicate keys"

wb = openpyxl.Workbook()
ws = wb.active
ws.title = "Sheet1"
ws.append(["voiceover_text", "emotion", "activity_name", "voiceover_title"])
for text, emotion, key in entries:
    assert emotion in ("Excited", "Cheerful", "Encouraging", "Informative"), emotion
    ws.append([text, emotion, A, key])
for col, w in zip("ABCD", (90, 16, 18, 20)):
    ws.column_dimensions[col].width = w
for row in ws.iter_rows():
    for c in row:
        c.font = Font(name="Arial", size=10, bold=c.row == 1)
        c.alignment = Alignment(vertical="top", wrap_text=c.column == 1 and c.row > 1)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
wb.save(OUT)
print(f"{len(entries)} rows -> {OUT}")

# ---------------------------------------------------------------------------------------------------------------------
# The .md gets the same lines as grouped tables (section "Voice-over script"), between the markers below, so the sheet and
# the doc can never drift apart. The rest of the .md (wiring, when each key plays, music + SFX) is written by hand.
MD = os.path.join(ROOT, "AudioXL", "Melt the Ice - Audio Script.md")
BEGIN, END = "<!-- voice-script:begin (generated by Docs/Tools/make_audio_script.py) -->", "<!-- voice-script:end -->"
parts = [BEGIN, "", "## 2. Voice-over script", "",
         "Voice direction: a warm, cheerful big-sister / big-brother narrator for ages 3-6. Smiling, clear and slow, short lines. "
         "Never scolding: misses and lost levels are always encouraging. No line says a level number.", ""]
for r in ROWS:
    if isinstance(r, str):
        parts += ["", "### " + r[3:], "", "| Key | Line | Emotion |", "|---|---|---|"]
    else:
        text, emotion, key = r
        parts.append(f"| `{key}` | \"{text}\" | {emotion} |")
parts += ["", END]
block = "\n".join(parts)
if os.path.exists(MD):
    md = open(MD, encoding="utf-8").read()
    if BEGIN in md:
        md = md[:md.index(BEGIN)] + block + md[md.index(END) + len(END):]
    else:
        anchor = md.index("## 3. When each voice line plays")
        md = md[:anchor] + block + "\n\n---\n\n" + md[anchor:]
    open(MD, "w", encoding="utf-8").write(md)
    print("voice-over script tables ->", MD)
