"""Writes AudioXL/Melt the Ice - Audio Script.xlsx (Sheet1, same columns + widths as every Playschool game).
Keys must match AudioMapper in Assets/Scripts/SoundManager.cs. Run:  python Docs/Tools/make_audio_script.py"""
import os
import openpyxl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "AudioXL", "Melt the Ice - Audio Script.xlsx")
A = "melttheice"

ROWS = [
    # Opening story (first launch only)
    ("Tappu winds up his toy penguin. Waddle, waddle! It walks into Iyer's ice palace.", "Cheerful", "slide1"),
    ("Oh no! The cooling machine freezes the toys behind an ice door.", "Informative", "slide2"),
    ("Iyer brings his warming machine. It shoots a glowing lava ball!", "Excited", "slide3"),
    ("Slide the paddle to bounce the lava ball into the ice. Let's melt it and rescue the toys!", "Encouraging", "slide4"),
    # Level intros: toy + objective, never a level number. Toy order: penguin, race car, teddy, yoyo, rocket,
    # drum, penguin, robot, teddy, rocket (never the same toy twice in a row).
    ("The penguin is frozen behind the ice door. Slide the paddle under the lava ball and bounce it up to melt the ice!", "Encouraging", "levelintro1"),
    ("The race car is stuck! Ice holds both latches shut. Catch the ball near the edge of the paddle to send it to the sides!", "Informative", "levelintro2"),
    ("Teddy needs help! This ice is thick. Hit each block two times to melt it.", "Informative", "levelintro3"),
    ("Free the yoyo! A rock is in the way. Bounce the ball past it, or let it bounce off the rock into the ice!", "Encouraging", "levelintro4"),
    ("The rocket is waiting! Watch the moving rock and send the ball up the open side.", "Excited", "levelintro5"),
    ("The drum is behind moving ice. Aim where the ice is going to be!", "Excited", "levelintro6"),
    ("The penguin is back behind two frozen doors. Melt the front ice first, then the thick ice behind it.", "Cheerful", "levelintro7"),
    ("The robot is stuck between sloping rocks. Use them to bounce the ball into each side pocket!", "Informative", "levelintro8"),
    ("Ice covers two switches. Melt the ice, then hit each switch until it turns green, and Teddy is free!", "Informative", "levelintro9"),
    ("The rocket is the last toy! The ice and the rock both move. Watch them, then aim!", "Excited", "levelintro10"),
    # Feedback
    ("Great catch! Now the ball goes back up to the ice.", "Cheerful", "firstcatch"),
    ("The hot lava ball melts the ice!", "Cheerful", "melt1"),
    ("Sizzle, drip! Ice is turning into water.", "Informative", "melt2"),
    ("Hot makes ice melt. Well done!", "Encouraging", "melt3"),
    ("Thick ice! Hit it one more time.", "Encouraging", "thick1"),
    ("It's getting smaller. Once more!", "Encouraging", "thick2"),
    ("Oops! Splash! The ball comes back. Try again!", "Encouraging", "miss1"),
    ("Don't worry, the ball is coming back!", "Encouraging", "miss2"),
    ("Catch the ball on this side of the paddle to send it to the ice.", "Informative", "aimcue1"),
    ("Follow the dots! Hit the ball with the edge of the paddle.", "Informative", "aimcue2"),
    ("Click! A latch is open.", "Cheerful", "latch1"),
    ("One latch done!", "Cheerful", "latch2"),
    ("The first door is open! Now melt the thick ice behind it.", "Excited", "divideropen"),
    ("The switch is free! Now hit it with the ball.", "Excited", "switchexposed"),
    ("Click! The switch is green.", "Cheerful", "switchon1"),
    ("Yes! That switch is on.", "Cheerful", "switchon2"),
    # Rescues (the ice door melts + the toy is freed, in one line)
    ("The ice door melts! The penguin waddles out and does its wind-up dance!", "Excited", "rescue_penguin"),
    ("Vroom! The race car is free and zooms around for a victory lap!", "Excited", "rescue_car"),
    ("Teddy is free! Sonu gives Teddy a big hug.", "Cheerful", "rescue_teddy"),
    ("The drum rolls out. Rat-a-tat-tat! What a happy rhythm!", "Excited", "rescue_drum"),
    ("The door melts and the robot marches out. Beep beep!", "Excited", "rescue_robot"),
    ("The rocket is free! Three, two, one, whoosh!", "Excited", "rescue_rocket"),
    ("The yoyo is free! Up and down, up and down!", "Cheerful", "rescue_yoyo"),
    # Medals
    ("You saved five toys! Here is your Toy Rescue medal!", "Excited", "medal_toyrescue"),
    ("All the toys are free! You are the Workshop Rescue Champion!", "Excited", "medal_champion"),
]

wb = openpyxl.Workbook()
ws = wb.active
ws.title = "Sheet1"
ws.append(["voiceover_text", "emotion", "activity_name", "voiceover_title"])
for text, emotion, key in ROWS:
    ws.append([text, emotion, A, key])
for col, w in zip("ABCD", (90, 16, 18, 20)):
    ws.column_dimensions[col].width = w
os.makedirs(os.path.dirname(OUT), exist_ok=True)
wb.save(OUT)
print(f"{len(ROWS)} rows -> {OUT}")
