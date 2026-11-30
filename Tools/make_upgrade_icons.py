# Skill icons for the newer upgrades (16 x 16, same style as the others in Assets/Resources/Upgrades):
#   lure_beacon.png   J: Lure Beacon - a glowing orb with little people drawn to it
#   blink.png         K: Blink - the alien jumping, with a dotted trail
#   emp_burst.png     L: EMP Burst - a lightning bolt in a crackling ring
# Run from the repo root:  python Tools/make_upgrade_icons.py
from PIL import Image

OUT = "Assets/Resources/Upgrades/"
O = (26, 20, 35, 255)

def icon():
    return Image.new("RGBA", (16, 16), (0, 0, 0, 0))

def disc(im, cx, cy, r, c, edge=None):
    for y in range(16):
        for x in range(16):
            d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
            if d <= r: im.putpixel((x, y), edge if (edge and d > r - 1) else c)

# ---------------------------------------------------------------- Lure Beacon (brain path, pink)
im = icon()
disc(im, 7.5, 6.5, 4.6, (255, 150, 200, 255), O)
disc(im, 7.5, 6.5, 2.4, (255, 225, 240, 255))
im.putpixel((6, 5), (255, 255, 255, 255))
for (x, y) in [(7, 12), (8, 12), (7, 13), (8, 13)]: im.putpixel((x, y), (120, 110, 130, 255))   # the stand
for (x0, y0) in [(1, 11), (13, 11)]:                       # two little people walking in
    for (dx, dy, c) in [(0, 0, (255, 220, 190, 255)), (0, 1, (90, 140, 220, 255)), (0, 2, (90, 140, 220, 255)), (0, 3, (40, 36, 44, 255))]:
        im.putpixel((x0 + dx, y0 + dy), c)
for (x, y) in [(3, 10), (4, 9), (12, 10), (11, 9)]: im.putpixel((x, y), (255, 150, 200, 255))   # pull lines
im.save(OUT + "lure_beacon.png")

# ---------------------------------------------------------------- Blink (sneak path, blue)
im = icon()
G, g, E = (110, 210, 110, 255), (60, 150, 70, 255), (20, 24, 20, 255)
for (x, y) in [(1, 12), (3, 11), (5, 10), (2, 14), (4, 13)]: im.putpixel((x, y), (140, 200, 255, 255))   # trail
for y in range(3, 14):
    for x in range(8, 15):
        dx, dy = x - 11, y - 6
        if dx * dx + dy * dy <= 9 or (y >= 8 and 9 <= x <= 13): im.putpixel((x, y), G)
for (x, y) in [(8, 3), (14, 3), (8, 13), (10, 13), (12, 13), (14, 13)]: im.putpixel((x, y), O)
for x in range(9, 14): im.putpixel((x, 12), g)
im.putpixel((10, 6), E); im.putpixel((12, 6), E); im.putpixel((11, 6), (240, 240, 240, 255))
for (x, y) in [(6, 2), (7, 1), (5, 4), (15, 9)]: im.putpixel((x, y), (200, 235, 255, 255))   # sparkle
im.save(OUT + "blink.png")

# ---------------------------------------------------------------- EMP Burst (sneak path, cyan)
im = icon()
for y in range(16):
    for x in range(16):
        d = ((x - 7.5) ** 2 + (y - 7.5) ** 2) ** 0.5
        if 6.4 < d <= 7.5 and (x + y) % 3 != 0: im.putpixel((x, y), (90, 220, 250, 255))
        elif 5.4 < d <= 6.4 and (x * 3 + y) % 4 == 0: im.putpixel((x, y), (40, 120, 160, 255))
bolt = [(9, 2), (8, 3), (8, 4), (7, 5), (7, 6), (6, 7), (7, 7), (8, 7), (9, 7), (9, 8), (8, 9), (8, 10), (7, 11), (7, 12), (6, 13)]
for (x, y) in bolt:
    im.putpixel((x, y), (255, 240, 120, 255))
    for (dx, dy) in ((1, 0), (-1, 0)):
        if 0 <= x + dx < 16 and im.getpixel((x + dx, y))[3] == 0: im.putpixel((x + dx, y), O)
im.save(OUT + "emp_burst.png")
print("icons written")
