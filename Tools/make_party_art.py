# Pixel art for the end-of-level party on the alien mothership (16 pixels per tile):
#   room.png        240 x 136  the party room: ceiling with a pink neon strip, a big round window
#                              with Earth in it, two portholes full of stars, speaker stacks,
#                              a DJ console, and a dark tiled dance floor (the coloured tiles
#                              that flash to the beat are drawn on top in code)
#   disco_ball.png  16 x 16    the mirror ball (it spins and sparkles in code)
# Run from the repo root:  python Tools/make_party_art.py
import math, random
from PIL import Image

OUT = "Assets/Resources/Party/"
random.seed(11)

W, H = 240, 136
FLOOR = 74                       # first row of the dance floor
im = Image.new("RGBA", (W, H), (0, 0, 0, 255))
px = im.putpixel

def rect(x0, y0, x1, y1, c):
    for y in range(max(0, y0), min(H, y1)):
        for x in range(max(0, x0), min(W, x1)):
            px((x, y), c)

def disc(cx, cy, r, fn):
    for y in range(int(cy - r - 1), int(cy + r + 2)):
        for x in range(int(cx - r - 1), int(cx + r + 2)):
            if 0 <= x < W and 0 <= y < H:
                d = math.hypot(x - cx, y - cy)
                c = fn(x, y, d)
                if c: px((x, y), c)

# ---------------------------------------------------------------- ceiling
CEIL, CEIL2 = (28, 22, 46, 255), (38, 31, 60, 255)
rect(0, 0, W, 11, CEIL)
for x in range(0, W, 20): rect(x, 0, x + 1, 11, CEIL2)
for x in range(6, W, 20): px((x, 4), (90, 84, 120, 255))
rect(0, 11, W, 13, (255, 95, 205, 255))           # pink neon strip
rect(0, 13, W, 14, (150, 50, 130, 255))            # its glow on the wall

# ---------------------------------------------------------------- back wall: metal panels
WALL, PANEL, SEAM, RIVET = (56, 50, 84, 255), (66, 60, 98, 255), (38, 34, 58, 255), (112, 106, 146, 255)
rect(0, 14, W, FLOOR, WALL)
for py in (14, 44):
    for x0 in range(0, W, 30):
        rect(x0 + 1, py + 1, x0 + 29, py + 29, PANEL)
        rect(x0, py, x0 + 30, py + 1, SEAM)
        rect(x0, py, x0 + 1, py + 30, SEAM)
        for (rx, ry) in ((x0 + 3, py + 3), (x0 + 26, py + 3), (x0 + 3, py + 26), (x0 + 26, py + 26)):
            px((rx, ry), RIVET)

def stars(x, y, d, r):
    if d > r: return None
    if random.random() < 0.035: return random.choice([(255, 255, 255, 255), (200, 220, 255, 255), (255, 230, 180, 255)])
    return (8, 8, 24, 255)

def window(cx, cy, r, inside):
    rim = lambda x, y, d: (150, 145, 185, 255) if r < d <= r + 1.5 else ((90, 86, 120, 255) if r + 1.5 < d <= r + 3 else None)
    disc(cx, cy, r + 3, rim)
    disc(cx, cy, r, inside)
    # a little shine on the glass
    for i in range(4): px((int(cx - r * 0.55) + i, int(cy - r * 0.55) - i // 2), (220, 230, 255, 255))

# portholes full of stars
for cx in (52, 188):
    window(cx, 34, 11, lambda x, y, d: stars(x, y, d, 11))
    rect(cx - 1, 46, cx + 2, 50, SEAM)

# the big window: Earth
EX, EY, ER = 120, 34, 18
def earth_view(x, y, d):
    if d > ER: return None
    e = math.hypot(x - (EX + 6), y - (EY + 9))       # Earth sits low and right in the window
    if e <= 13:
        n = math.sin(x * 0.55) + math.cos(y * 0.7) + math.sin((x + y) * 0.3)
        c = (40, 110, 220, 255) if n < 0.6 else (70, 170, 80, 255)
        if math.sin(x * 0.8 + 1.3) * math.cos(y * 1.05) > 0.72: c = (235, 240, 255, 255)   # cloud puffs
        if e > 11.5: c = (120, 190, 255, 255)                                 # atmosphere
        if x - (EX + 6) > 6 and y - (EY + 9) > -2: c = tuple(int(v * 0.6) for v in c[:3]) + (255,)   # night side
        return c
    return stars(x, y, d, ER)
window(EX, EY, ER, earth_view)

# ---------------------------------------------------------------- speaker stacks
def speaker(x0):
    rect(x0, 40, x0 + 24, FLOOR, (24, 20, 32, 255))
    rect(x0 + 1, 41, x0 + 23, FLOOR - 1, (40, 34, 52, 255))
    for (cy, r) in ((48, 5), (63, 7)):
        disc(x0 + 12, cy, r, lambda x, y, d, r=r: (20, 18, 26, 255) if d > r - 1.2 else ((70, 64, 90, 255) if d > r * 0.45 else (110, 100, 140, 255)))
    px((x0 + 20, 43), (255, 95, 205, 255))
speaker(6); speaker(W - 30)

# ---------------------------------------------------------------- DJ console under the big window
rect(92, 58, 148, FLOOR, (30, 26, 44, 255))
rect(93, 59, 147, 62, (80, 74, 110, 255))
for i, x in enumerate(range(96, 146, 5)):
    px((x, 65), [(255, 95, 205, 255), (90, 230, 255, 255), (255, 220, 90, 255), (120, 255, 140, 255)][i % 4])
    px((x + 1, 68), [(90, 230, 255, 255), (255, 220, 90, 255)][i % 2])
for tx in (104, 136):                                                            # turntables
    rect(tx - 4, 59, tx + 5, 63, (15, 15, 20, 255))
    rect(tx - 3, 58, tx + 4, 59, (15, 15, 20, 255))
    px((tx, 60), (200, 200, 210, 255))

# ---------------------------------------------------------------- floor
rect(0, FLOOR - 2, W, FLOOR, (80, 230, 255, 255))     # cyan neon trim
rect(0, FLOOR, W, H, (22, 18, 34, 255))
for x in range(0, W, 12): rect(x, FLOOR, x + 1, H, (34, 28, 50, 255))
for y in range(FLOOR, H, 12): rect(0, y, W, y + 1, (34, 28, 50, 255))
im.save(OUT + "room.png")

# ---------------------------------------------------------------- disco ball
b = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
for y in range(16):
    for x in range(16):
        d = math.hypot(x - 7.5, y - 7.5)
        if d <= 7.2:
            shade = 120 + int(90 * (1 - d / 7.2)) + (25 if (x // 2 + y // 2) % 2 else -15)
            shade = max(60, min(235, shade - int((x + y) * 2.2)))
            b.putpixel((x, y), (shade, shade, min(255, shade + 25), 255))
            if d > 6.4: b.putpixel((x, y), (60, 56, 80, 255))
for (x, y) in ((4, 4), (5, 3), (10, 6), (6, 10)):
    b.putpixel((x, y), (255, 255, 255, 255))
b.save(OUT + "disco_ball.png")
print("party art written")
