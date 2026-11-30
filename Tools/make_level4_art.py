# Makes the art for Level 4 "Maple Ridge Labs": the secret research lab where the army takes alien
# material. Present-day and high-tech, same pixel style as the rest (16 px per tile, dark outline).
#   Assets/Art/Level4Pieces/ground_*.png    lab floor tiles (white tiles, corridor, metal grate)
#   Assets/Art/Level4Pieces/lab_wall*.png   walls (front face, top cap), doors, dock doors
#   Assets/Art/Level4Pieces/*.png           furniture: benches, fume hoods, server racks, specimen
#                                           tanks, desks, monitors, crates, cafeteria, cameras ...
#   Assets/Art/Level4Pieces/folk_*.png      scientists, lab staff, armoured security, the exosuit chief
# Run from the repo root:  python Tools/make_level4_art.py
import os
from PIL import Image, ImageDraw

OUT = "Assets/Art/Level4Pieces"
os.makedirs(OUT, exist_ok=True)

O = (26, 20, 35)          # outline (same as the town folk)

def new(w, h): return Image.new("RGBA", (w, h), (0, 0, 0, 0))
def save(im, name): im.save(os.path.join(OUT, name + ".png"))
def rect(d, x0, y0, x1, y1, c, outline=None):
    d.rectangle([x0, y0, x1, y1], fill=c + (255,) if c else None, outline=(outline + (255,)) if outline else None)
def px(im, x, y, c): im.putpixel((x, y), c + (255,))

# ---------------------------------------------------------------- floors (16 x 16)
def floor_lab():
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 15, (226, 232, 236))
    for i in range(16):
        px(im, i, 7, (196, 204, 212)); px(im, i, 15, (196, 204, 212))
        px(im, 7, i, (196, 204, 212)); px(im, 15, i, (196, 204, 212))
    px(im, 3, 3, (240, 244, 246)); px(im, 11, 11, (240, 244, 246))
    save(im, "ground_lab")
def floor_hall():
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 15, (150, 164, 180))
    for i in range(16): px(im, i, 15, (132, 146, 162))
    for (x, y) in [(2, 4), (9, 2), (12, 9), (5, 11)]: px(im, x, y, (164, 178, 194))
    save(im, "ground_hall")
def floor_grate():
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 15, (70, 78, 90))
    for y in range(1, 16, 3):
        for x in range(16): px(im, x, y, (48, 54, 64))
    for x in range(0, 16, 8):
        for y in range(16): px(im, x, y, (90, 98, 110))
    save(im, "ground_grate")

# ---------------------------------------------------------------- walls
CAP, CAP_EDGE, WFACE, FACE_LINE, WBASE = (58, 66, 82), (88, 98, 116), (204, 210, 218), (184, 190, 200), (96, 104, 120)
def wall_face():                      # a wall with floor below it: top cap + the front face you see
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 4, CAP); rect(d, 0, 4, 15, 4, CAP_EDGE)
    rect(d, 0, 5, 15, 13, WFACE)
    for x in (0, 8): rect(d, x, 5, x, 13, FACE_LINE)
    rect(d, 0, 9, 15, 9, (214, 220, 228))
    rect(d, 0, 14, 15, 15, WBASE)
    save(im, "lab_wall")
def wall_top():                       # a wall seen from above (another wall below it)
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 15, CAP)
    rect(d, 0, 0, 15, 0, CAP_EDGE); rect(d, 0, 0, 0, 15, CAP_EDGE)
    rect(d, 15, 0, 15, 15, (44, 50, 64))
    save(im, "lab_wall_top")
def dock_door():                      # roll-up loading dock door (closed) in the outer wall
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 4, CAP); rect(d, 0, 4, 15, 4, CAP_EDGE)
    rect(d, 1, 5, 14, 15, (150, 156, 166))
    for y in range(6, 16, 2): rect(d, 1, y, 14, y, (120, 126, 138))
    rect(d, 0, 5, 0, 15, (230, 180, 40)); rect(d, 15, 5, 15, 15, (230, 180, 40))
    save(im, "dock_door")
def door():                           # open sliding door: rails and a hazard strip on the floor
    im = new(16, 16); d = ImageDraw.Draw(im)
    for x in range(16):
        px(im, x, 0, (60, 66, 78))
        px(im, x, 1, (230, 190, 40) if (x // 2) % 2 == 0 else (40, 40, 46))
        px(im, x, 15, (60, 66, 78))
    save(im, "lab_door")

# ---------------------------------------------------------------- furniture
STEEL, STEEL_D, WHITE, WHITE_D = (176, 184, 196), (128, 136, 150), (236, 240, 244), (196, 202, 210)
def bench(name, items):                # 2 x 1 lab bench, things on top
    im = new(32, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 6, 31, 15, WHITE_D, O); rect(d, 1, 6, 30, 9, WHITE)
    for x in (4, 14, 24): rect(d, x, 11, x + 5, 14, STEEL_D)
    for (kind, x) in items:
        if kind == "scope":
            rect(d, x, 2, x + 1, 7, (40, 44, 52)); rect(d, x - 1, 1, x + 3, 2, (40, 44, 52)); rect(d, x - 1, 7, x + 3, 7, (60, 64, 72))
        elif kind == "flask":
            for (dx, c) in ((0, (90, 220, 120)), (4, (240, 110, 170)), (8, (110, 180, 250))):
                rect(d, x + dx + 1, 2, x + dx + 1, 3, (200, 220, 230)); rect(d, x + dx, 4, x + dx + 2, 7, c)
        elif kind == "laptop":
            rect(d, x, 3, x + 6, 7, (50, 56, 70)); rect(d, x + 1, 4, x + 5, 6, (120, 200, 255))
        elif kind == "rack":
            for dx in range(0, 8, 2): rect(d, x + dx, 3, x + dx, 7, [(240, 90, 90), (90, 200, 120), (240, 200, 80), (120, 160, 250)][dx // 2])
    save(im, name)
def fume_hood():                       # 2 x 2 tall glass fume cupboard
    im = new(32, 32); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 31, 31, STEEL, O)
    rect(d, 3, 4, 28, 20, (150, 200, 220)); rect(d, 3, 4, 28, 5, (190, 230, 245))
    rect(d, 6, 14, 9, 19, (90, 220, 120)); rect(d, 13, 15, 16, 19, (250, 200, 80)); rect(d, 20, 13, 23, 19, (240, 110, 170))
    rect(d, 2, 22, 29, 23, STEEL_D); rect(d, 3, 25, 28, 30, (150, 158, 170))
    rect(d, 13, 1, 18, 2, (230, 80, 70))
    save(im, "fume_hood")
def server_rack():                     # 1 x 2 rack of servers with lights
    im = new(16, 32); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 31, (34, 38, 48), O)
    for y in range(3, 29, 4):
        rect(d, 2, y, 13, y + 2, (52, 58, 72))
        px(im, 3, y + 1, (90, 230, 120)); px(im, 5, y + 1, (90, 230, 120) if y % 8 else (240, 190, 60)); px(im, 11, y + 1, (120, 180, 255))
    save(im, "server_rack")
def tank(name, liquid, thing):         # 1 x 2 specimen tank / cryo pod
    im = new(16, 32); d = ImageDraw.Draw(im)
    rect(d, 1, 0, 14, 4, STEEL_D, O); rect(d, 1, 27, 14, 31, STEEL_D, O)
    rect(d, 2, 5, 13, 26, liquid); rect(d, 1, 5, 1, 26, O); rect(d, 14, 5, 14, 26, O)
    rect(d, 3, 6, 4, 25, tuple(min(255, c + 60) for c in liquid))
    if thing == "alien":     # a small green specimen floating inside (one of the alien's kind)
        rect(d, 6, 10, 10, 14, (60, 150, 60)); px(im, 7, 11, (20, 30, 20)); px(im, 9, 11, (20, 30, 20))
        rect(d, 7, 15, 9, 20, (60, 150, 60)); px(im, 6, 21, (60, 150, 60)); px(im, 10, 21, (60, 150, 60))
    elif thing == "frost":
        for (x, y) in [(5, 9), (9, 13), (6, 18), (10, 22), (8, 8)]: px(im, x, y, (240, 250, 255))
    for (x, y) in [(6, 24), (9, 19), (7, 14), (10, 9)]: px(im, x, y, tuple(min(255, c + 90) for c in liquid))
    rect(d, 6, 1, 9, 2, (120, 230, 140) if thing == "alien" else (120, 190, 255))
    save(im, name)
def desk():                            # 2 x 1 office desk with a computer
    im = new(32, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 7, 31, 15, (150, 116, 84), O); rect(d, 1, 7, 30, 9, (176, 140, 104))
    rect(d, 4, 1, 14, 7, (40, 44, 56), O); rect(d, 5, 2, 13, 5, (110, 190, 250)); rect(d, 8, 7, 10, 8, (40, 44, 56))
    rect(d, 18, 6, 26, 7, (60, 64, 72)); rect(d, 27, 4, 29, 7, (230, 230, 230))
    save(im, "office_desk")
def reception():                       # 3 x 1 curved reception desk
    im = new(48, 16); d = ImageDraw.Draw(im)
    rect(d, 0, 5, 47, 15, (70, 90, 120), O); rect(d, 1, 5, 46, 7, (230, 236, 242))
    rect(d, 2, 10, 45, 11, (120, 200, 230))
    rect(d, 20, 1, 27, 5, (40, 44, 56), O); rect(d, 21, 2, 26, 4, (110, 190, 250))
    save(im, "reception_desk")
def monitor_wall():                    # 3 x 2 security monitors
    im = new(48, 32); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 47, 31, (40, 44, 56), O)
    for y in (2, 11):
        for x in (2, 17, 32):
            rect(d, x, y, x + 13, y + 7, (30, 70, 60)); rect(d, x + 1, y + 1, x + 12, y + 6, (60, 150, 120))
            px(im, x + 3 + (x // 5) % 7, y + 3, (230, 250, 230))
    rect(d, 2, 21, 45, 29, (70, 76, 90)); rect(d, 6, 23, 41, 25, (50, 54, 64))
    for x in range(8, 40, 4): px(im, x, 27, (240, 90, 80) if x % 8 else (90, 230, 120))
    save(im, "monitor_wall")
def crate(name, w, h, col):
    im = new(16 * w, 16 * h); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 16 * w - 1, 16 * h - 1, col, O)
    for x0 in range(0, 16 * w, 16):
        for y0 in range(0, 16 * h, 16):
            rect(d, x0 + 2, y0 + 2, x0 + 13, y0 + 13, None, tuple(c - 30 for c in col))
            d.line([x0 + 2, y0 + 2, x0 + 13, y0 + 13], fill=tuple(c - 30 for c in col) + (255,))
    save(im, name)
def forklift():                        # 2 x 1 forklift
    im = new(32, 16); d = ImageDraw.Draw(im)
    rect(d, 8, 3, 27, 12, (240, 190, 40), O); rect(d, 12, 0, 22, 7, (60, 64, 72), O); rect(d, 13, 1, 21, 5, (150, 200, 220))
    rect(d, 0, 9, 7, 10, (60, 64, 72)); rect(d, 0, 12, 7, 13, (60, 64, 72)); rect(d, 6, 2, 7, 13, (60, 64, 72))
    for x in (10, 22): rect(d, x, 11, x + 4, 15, (30, 30, 36))
    save(im, "forklift")
def cafe_table():                      # 2 x 2 round table with four chairs
    im = new(32, 32); d = ImageDraw.Draw(im)
    for (x, y) in [(12, 2), (12, 24), (2, 13), (24, 13)]: rect(d, x, y, x + 7, y + 5, (230, 120, 70), O)
    d.ellipse([6, 7, 25, 24], fill=(240, 240, 236, 255), outline=O + (255,))
    rect(d, 11, 12, 13, 14, (200, 80, 70)); rect(d, 18, 16, 20, 18, (90, 160, 220))
    save(im, "cafe_table")
def vending():                         # 1 x 2 vending machine
    im = new(16, 32); d = ImageDraw.Draw(im)
    rect(d, 0, 0, 15, 31, (200, 60, 60), O)
    rect(d, 2, 3, 10, 22, (60, 70, 90))
    for y in range(5, 22, 4):
        for x in (3, 6, 9): rect(d, x, y, x + 1, y + 2, [(250, 200, 70), (120, 220, 120), (120, 180, 250)][(x + y) % 3])
    rect(d, 12, 6, 13, 12, (230, 230, 230)); rect(d, 2, 25, 10, 28, (40, 40, 46))
    save(im, "vending_machine")
def plant():
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 5, 10, 10, 15, (230, 232, 236), O)
    for (x, y, c) in [(4, 3, (70, 150, 80)), (8, 1, (90, 170, 90)), (10, 5, (60, 140, 70)), (6, 6, (80, 160, 85))]:
        d.ellipse([x - 3, y, x + 3, y + 5], fill=c + (255,), outline=O + (255,))
    save(im, "potted_plant")
def robot_arm():                       # 2 x 2 robotics bay: an industrial arm on a base
    im = new(32, 32); d = ImageDraw.Draw(im)
    rect(d, 4, 22, 27, 31, (70, 76, 90), O)
    rect(d, 13, 14, 18, 22, (240, 140, 40), O)
    d.line([16, 14, 24, 5], fill=(240, 140, 40, 255), width=4); d.line([24, 5, 9, 4], fill=(240, 140, 40, 255), width=3)
    rect(d, 6, 2, 10, 7, (60, 64, 72), O); px(im, 8, 8, (120, 220, 255))
    rect(d, 6, 25, 9, 27, (90, 230, 120))
    save(im, "robot_arm")
def scanner():                         # 1 x 1 security scanner arch (you can walk through it)
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 1, 0, 3, 15, (90, 98, 114), O); rect(d, 12, 0, 14, 15, (90, 98, 114), O); rect(d, 1, 0, 14, 2, (90, 98, 114), O)
    for y in (5, 9, 13): px(im, 2, y, (240, 80, 70)); px(im, 13, y, (240, 80, 70))
    save(im, "scanner_gate")
def camera(name, flip):                # wall-mounted security camera
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 6, 0, 8, 3, (60, 64, 72))
    rect(d, 3, 3, 11, 7, (230, 232, 236), O); rect(d, 10, 4, 13, 6, (40, 44, 52), O)
    px(im, 12, 5, (120, 220, 255)); px(im, 4, 4, (240, 60, 60))
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    save(im, name)
def cam_down():
    im = new(16, 16); d = ImageDraw.Draw(im)
    rect(d, 7, 0, 8, 2, (60, 64, 72))
    rect(d, 4, 2, 11, 7, (230, 232, 236), O); rect(d, 6, 7, 9, 9, (40, 44, 52), O)
    px(im, 7, 8, (120, 220, 255)); px(im, 10, 3, (240, 60, 60))
    save(im, "sec_camera_down")
def hazard_sign():                     # 2 x 1 biohazard floor marking (decoration, flat on the floor)
    im = new(32, 16); d = ImageDraw.Draw(im)
    for x in range(32):
        for y in (1, 14):
            px(im, x, y, (230, 190, 40) if ((x + y) // 3) % 2 == 0 else (40, 40, 46))
    d.ellipse([11, 3, 20, 12], outline=(230, 190, 40, 255))
    px(im, 15, 7, (230, 190, 40)); px(im, 16, 8, (230, 190, 40))
    save(im, "hazard_floor")

# ---------------------------------------------------------------- people (16 x 16, like make_modern_art.py)
BASE = {'.': None, 'o': O, 'e': (58, 53, 71), 'b': (40, 36, 44)}
SKIN = {'light': {'s': (255, 236, 210), 'z': (232, 200, 160)},
        'tan':   {'s': (226, 176, 126), 'z': (196, 146, 98)},
        'dark':  {'s': (150, 98, 66),  'z': (122, 76, 50)}}
def person(name, rows, colours, skin='light'):
    assert len(rows) == 16, (name, len(rows))
    pal = dict(BASE); pal.update(SKIN[skin]); pal.update(colours)
    im = new(16, 16)
    for y, r in enumerate(rows):
        assert len(r) == 16, (name, y, r)
        for x, ch in enumerate(r):
            c = pal[ch]
            if c is not None: im.putpixel((x, y), c + (255,))
    save(im, name)
FACE = ["...osesssesso...", "...osssssssso...", "....ozzzzzzo...."]
GLASSES = ["...oskkskkksso..", "...osssssssso...", "....ozzzzzzo...."]
LEGS = ["...oPPooooPPo...", "...obbo..obbo...", "....oo....oo....", "................"]
COAT = {'W': (240, 242, 246), 'w': (204, 210, 220), 'k': (40, 44, 56), 'P': (70, 80, 110), 'B': (110, 160, 220)}
person("folk_scientist", ["................", ".....oooooo.....", "....oHHHHHHo....", "...oHHHHHHHHo...", "...oHssssssHo..."]
       + GLASSES + ["...oWWWBBWWWo...", "..osWWWBBWWWso..", "...oWwWWWWwWo...", "...oWWWWWWWWo..."] + LEGS,
       dict(COAT, H=(120, 120, 128)))
person("folk_scientist2", ["................", ".....ooooo......", "....oHHHHHo.....", "...oHHHHHHHo....", "..oHHssssssHHo.."]
       + FACE + ["...oWWWRRWWWo...", "..osWWWRRWWWso..", "...oWwWWWWwWo...", "...oWWWWWWWWo..."] + LEGS,
       dict(COAT, H=(40, 30, 26), R=(200, 80, 120)), skin='dark')
person("folk_scientist3", ["................", ".....oooooo.....", "....oHHHHHHo....", "...oHHHHHHHHo...", "...oHssssssHo..."]
       + GLASSES + ["...oWWWGGWWWo...", "..osWWWGGWWWso..", "...oWwWWWWwWo...", "...oWWWWWWWWo..."] + LEGS,
       dict(COAT, H=(200, 150, 70), G=(90, 170, 110)), skin='tan')
person("folk_hazmat", ["................", ".....oooooo.....", "....oYYYYYYo....", "...oYvvvvvvYo...", "...oYvsssssvYo.."[:16],
       "...oYvsesesvYo..", "...oYvvvvvvYo...", "....oYYYYYYo....", "...oYYYTTYYYo...", "..oYYYYTTYYYYo..", "...oYYYYYYYYo...",
       "...oYYYYYYYYo..."] + LEGS, {'Y': (240, 200, 40), 'v': (150, 200, 220), 'T': (60, 60, 66), 'P': (200, 160, 30)})
person("folk_technician", ["................", ".....oooooo.....", "....oHHHHHHo....", "...oHHHHHHHHo...", "...oHssssssHo..."]
       + FACE + ["...oNNNLNNNNo...", "..osNNNLNNNNso..", "...oNNNLNNNNo...", "...oNNNNNNNNo..."] + LEGS,
       {'H': (60, 40, 30), 'N': (60, 70, 100), 'L': (230, 60, 60), 'P': (50, 56, 70)}, skin='tan')
# Lab security: black tactical armour, a helmet with a glowing visor, a stun rifle with a cyan tip
ARMOUR = {'A': (44, 48, 60), 'a': (70, 76, 92), 'V': (90, 230, 250), 'K': (30, 32, 40), 'T': (90, 230, 250), 'P': (40, 44, 56), 'Q': (90, 100, 120)}
person("folk_secguard", ["................", ".....oooooo.....", "....oAAAAAAo....", "...oAaAAAAaAo...", "..oAAAAAAAAAAo..",
       "...oAVVVVVVAo...", "...osssssssso...", "....ozzzzzzo....", "...oAQAaaAQAo...", "..oAAAaaaaAAAo..", "..osKKKKsKKKKKKT",
       "...oAAQAAQAAo..."] + LEGS, ARMOUR)
person("folk_secguard2", ["................", ".....oooooo.....", "....oAAAAAAo....", "...oAAaAAaAAo...", "..oAAAAAAAAAAo..",
       "...oAVVVVVVAo...", "...osssssssso...", "....ozzzzzzo....", "...oAaQAAQaAo...", "..oAAaaAAaaAAo..", "..osKKKKsKKKKKKT",
       "...oAQAAAAQAo..."] + LEGS, ARMOUR, skin='dark')
# The Security Chief: a powered exosuit (drawn at 2x in the level), orange trim, big visor
person("folk_chief", ["................", "....oooooooo....", "...oAAAAAAAAo...", "..oAAVVVVVVAAo..", "..oAAVVVVVVAAo..",
       ".ooAAAAAAAAAAoo.", "oRAAoAAAAAAoAARo", "oAAAoaRaaRaoAAAo", "oAAAoaaaaaaoAAAo", "oQAAoaaQQaaoAAQo", ".oooAAAAAAAAooo.",
       "...oAAooooAAo...", "...oAAo..oAAo...", "..oRRRo..oRRRo..", "..oooo....oooo..", "................"],
       dict(ARMOUR, R=(240, 130, 40)))

for f in (floor_lab, floor_hall, floor_grate, wall_face, wall_top, dock_door, door, fume_hood, server_rack, desk,
          reception, monitor_wall, forklift, cafe_table, vending, plant, robot_arm, scanner, cam_down, hazard_sign):
    f()
bench("lab_bench", [("scope", 5), ("flask", 14), ("laptop", 24)])
bench("lab_bench_chem", [("flask", 3), ("flask", 17), ("rack", 27)])
bench("lab_bench_tech", [("laptop", 3), ("rack", 13), ("laptop", 23)])
tank("specimen_tank", (70, 190, 110), "alien")
tank("cryo_pod", (110, 170, 230), "frost")
crate("crate", 1, 1, (170, 130, 80))
crate("crate_stack", 2, 2, (150, 120, 76))
crate("crate_blue", 1, 1, (90, 120, 170))
camera("sec_camera_right", False)
camera("sec_camera_left", True)
print("Level 4 art written to", OUT)
