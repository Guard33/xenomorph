# Cover from the bosses' charged shots (32 x 16, two tiles wide, same style as the other pieces):
#   Art/Level3Pieces/rubble_1.png       a heap of broken concrete with bent rebar (Fort Maple Command)
#   Art/Level3Pieces/rubble_2.png       a broken chunk of wall with bricks and a slab
#   Art/Level4Pieces/lab_barricade.png  a steel security barricade with hazard stripes (Maple Ridge Labs)
#   Art/Level4Pieces/tipped_table.png   a lab table knocked on its side, legs sticking out
# Run from the repo root:  python Tools/make_cover_art.py
import random
from PIL import Image

OUT = (26, 20, 35, 255)            # outline, as on the other pieces
random.seed(4)

def new(): return Image.new("RGBA", (32, 16), (0, 0, 0, 0))

def outline(im):
    """Dark 1-pixel outline round everything drawn."""
    src = im.copy()
    for y in range(16):
        for x in range(32):
            if src.getpixel((x, y))[3] == 0 and any(
                    0 <= x + dx < 32 and 0 <= y + dy < 16 and src.getpixel((x + dx, y + dy))[3] > 0
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                im.putpixel((x, y), OUT)
    return im

def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= x < 32 and 0 <= y < 16: im.putpixel((x, y), c)

# ---------------------------------------------------------------- rubble 1: concrete heap with rebar
CON, CON_L, CON_D = (150, 148, 140, 255), (184, 182, 172, 255), (104, 102, 98, 255)
RUST = (150, 82, 48, 255)
im = new()
chunks = [(2, 10, 9, 14), (7, 7, 15, 14), (13, 9, 21, 14), (19, 5, 26, 14), (24, 9, 29, 14), (10, 4, 16, 8)]
for (x0, y0, x1, y1) in chunks:
    rect(im, x0, y0, x1, y1, CON)
    rect(im, x0, y0, x1, y0, CON_L)                  # lit top edge
    rect(im, x1, y0 + 1, x1, y1, CON_D)              # shaded side
for (x, y) in [(5, 12), (11, 11), (17, 12), (22, 8), (27, 12), (13, 6)]: im.putpixel((x, y), CON_D)   # cracks and pits
for (x, y) in [(17, 2), (17, 3), (18, 4), (18, 5), (25, 3), (24, 4), (8, 5), (9, 6)]: im.putpixel((x, y), RUST)   # bent rebar
rect(im, 1, 15, 30, 15, (90, 84, 76, 255))           # dust at the foot
outline(im).save("Assets/Art/Level3Pieces/rubble_1.png")

# ---------------------------------------------------------------- rubble 2: broken wall chunk with bricks
BRICK, BRICK_D, MORTAR = (164, 84, 62, 255), (124, 60, 46, 255), (196, 180, 160, 255)
im = new()
for x in range(3, 22):                               # a wall stump with a jagged broken top
    top = 4 + [0, 1, 3, 2, 0, 1, 4, 5, 3, 2, 1, 0, 2, 4, 6, 5, 3, 4, 6][x - 3]
    for y in range(top, 15):
        row = (y - 4) // 2
        brick_edge = (x + (2 if row % 2 else 0)) % 5 == 0 or (y - 4) % 2 == 1
        im.putpixel((x, y), MORTAR if brick_edge else (BRICK if (x + y) % 7 else BRICK_D))
rect(im, 18, 9, 29, 14, CON); rect(im, 18, 9, 29, 9, CON_L); rect(im, 29, 10, 29, 14, CON_D)   # fallen slab
for (x, y) in [(22, 11), (26, 12)]: im.putpixel((x, y), CON_D)
for (x, y) in [(1, 13), (2, 14), (30, 14)]: im.putpixel((x, y), CON)          # loose bits
rect(im, 1, 15, 30, 15, (90, 84, 76, 255))
outline(im).save("Assets/Art/Level3Pieces/rubble_2.png")

# ---------------------------------------------------------------- lab barricade: steel with hazard stripes
STEEL, STEEL_L, STEEL_D = (132, 140, 154, 255), (178, 186, 198, 255), (86, 92, 104, 255)
YEL, BLK = (240, 196, 48, 255), (34, 32, 38, 255)
im = new()
rect(im, 1, 3, 30, 11, STEEL)
rect(im, 1, 3, 30, 3, STEEL_L)
rect(im, 1, 11, 30, 11, STEEL_D)
for y in range(5, 10):                               # diagonal hazard stripes across the panel
    for x in range(3, 29):
        im.putpixel((x, y), YEL if ((x + y) // 3) % 2 == 0 else BLK)
for x in (2, 29): rect(im, x, 4, x, 10, STEEL_D)     # frame posts
for (x0, x1) in ((3, 7), (24, 28)):                  # feet
    rect(im, x0, 12, x1, 13, STEEL_D); rect(im, x0 - 1, 14, x1 + 1, 14, STEEL)
im.putpixel((15, 4), STEEL_L); im.putpixel((16, 4), STEEL_L)
outline(im).save("Assets/Art/Level4Pieces/lab_barricade.png")

# ---------------------------------------------------------------- tipped lab table
TOP, TOP_D, LEG = (226, 230, 236, 255), (176, 182, 192, 255), (110, 116, 128, 255)
im = new()
rect(im, 2, 5, 29, 13, TOP)                          # the table top, now facing us
rect(im, 2, 13, 29, 13, TOP_D)
rect(im, 2, 5, 2, 13, TOP_D)
for x in (6, 25):                                    # legs sticking up and out
    rect(im, x, 1, x + 1, 4, LEG)
rect(im, 5, 1, 8, 1, LEG); rect(im, 24, 1, 27, 1, LEG)
for (x, y, c) in [(10, 8, (90, 200, 110, 255)), (11, 9, (90, 200, 110, 255)), (19, 10, (240, 110, 170, 255)), (20, 9, (240, 110, 170, 255))]:
    im.putpixel((x, y), c)                           # spilled samples on the surface
rect(im, 13, 7, 17, 7, TOP_D)                        # a scuff
rect(im, 1, 14, 30, 14, (60, 64, 74, 255))           # its shadow
outline(im).save("Assets/Art/Level4Pieces/tipped_table.png")
print("cover art written")
