# Level 4 "Maple Ridge Labs" layout. Edit the rooms / objects / people below, then run:
#     python Tools/level4_design.py Assets/Scripts/Level4Data.cs
# It checks the layout (no overlaps, everyone can reach an exit, patrol routes are on open floor),
# prints a text map, and writes Level4Data.cs. Then in Unity: Alien Game > Build Level 4.
#
# ---------------------------------------------------------------- the story of the map
# After Fort Maple Command the alien hides in a supply truck and ends up INSIDE the army's secret
# research lab, where they study alien material. The whole level is one big building: rooms off two
# long corridors, doors between them, walls that block sight.
#   Loading dock (SW, start)  - the truck unloads here: crates, a forklift, dock workers.
#   Lobby (S)                 - reception, a security scanner, and the main entrance (Exit C).
#   Cafeteria (S)             - tables and vending machines; scientists on their break.
#   Robotics & chemistry (SE) - robot arms, chemistry benches, fume hoods.
#   Offices (W)               - desks and the people who run the place.
#   Central atrium            - THE SECURITY CHIEF (mini boss) in a powered exosuit paces it.
#   Biology lab (E)           - benches, microscopes, fume hoods.
#   Containment (NW)          - specimen tanks (one of the alien's own kind is floating in one!), cryo pods.
#   Security control (N)      - the monitor wall; the north emergency exit (Exit A) is behind it.
#   Server room (NE)          - aisles of server racks.
#   East emergency exit (Exit B) at the end of the north corridor.
# Security here has state-of-the-art gear: armoured guards (4 hits) with stun rifles that fire fast,
# long-range visors, security cameras on the walls, and any alert puts the whole lab in LOCKDOWN.
import sys
W, H = 72, 50
OUT = sys.argv[1] if len(sys.argv) > 1 else None

EXITS = [(36, 0), (71, 15), (30, 49)]
START = (9, 46)

# ---------------------------------------------------------------- walls and doors
wall = set()
def hwall(y, x0, x1):
    for x in range(x0, x1 + 1): wall.add((x, y))
def vwall(x, y0, y1):
    for y in range(y0, y1 + 1): wall.add((x, y))
hwall(0, 0, W - 1); hwall(H - 1, 0, W - 1); vwall(0, 0, H - 1); vwall(W - 1, 0, H - 1)   # outer walls
for y in (14, 17, 32, 35): hwall(y, 1, W - 2)        # corridor walls
vwall(23, 1, 13); vwall(48, 1, 13)                   # north rooms
vwall(19, 18, 31); vwall(52, 18, 31)                 # middle rooms
vwall(19, 36, 48); vwall(41, 36, 48); vwall(56, 36, 48)   # south rooms
doors = []
def door(*tiles):
    for t in tiles: wall.discard(t); doors.append(t)
door((10, 14), (11, 14), (30, 14), (31, 14), (40, 14), (41, 14), (58, 14), (59, 14))
door((9, 17), (10, 17), (27, 17), (28, 17), (43, 17), (44, 17), (60, 17), (61, 17))
door((9, 32), (10, 32), (35, 32), (36, 32), (60, 32), (61, 32))
door((9, 35), (10, 35), (29, 35), (30, 35), (47, 35), (48, 35), (62, 35), (63, 35))
door((19, 24), (19, 25), (52, 24), (52, 25), (19, 41), (19, 42), (41, 41), (41, 42), (56, 41), (56, 42))
door((23, 6), (23, 7), (48, 6), (48, 7))
for e in EXITS: wall.discard(e)

# ---------------------------------------------------------------- floors
# 'w' white lab tiles, 'g' corridor / hall floor, 'k' metal grate, 'c' concrete
ground = [['w' for x in range(W)] for y in range(H)]
def floor(ch, x0, y0, x1, y1):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): ground[y][x] = ch
floor('g', 1, 15, 70, 16); floor('g', 1, 33, 70, 34)      # corridors
floor('g', 20, 18, 51, 31)                                  # atrium
floor('g', 20, 36, 40, 48)                                  # lobby
floor('k', 1, 1, 22, 13); floor('k', 49, 1, 70, 13)        # containment, server room
floor('c', 1, 36, 18, 48)                                   # loading dock
floor('g', 70, 15, 71, 16); floor('g', 36, 0, 36, 0); floor('g', 30, 49, 30, 49)
for (x, y) in wall: ground[y][x] = 'k'
for (x, y) in doors: ground[y][x] = 'g'                    # doorways get the corridor floor

# ---------------------------------------------------------------- objects
objs = []
def O(s, x, y, w, h, k): objs.append((s, x, y, w, h, k))
def cam(x, y): O("sec_camera_down", x, y, 1, 1, "camera")   # on the wall above this tile, looking into the room

# Walls: a front face where there is floor below, a top cap where another wall (or the outside) is below
for (x, y) in sorted(wall):
    below = (x, y + 1)
    top = y == H - 1 or below in wall
    name = "lab_wall_top" if top else "lab_wall"
    if y == H - 1 and x in (4, 5, 12, 13): name = "dock_door"
    O(name, x, y, 1, 1, "wall")
for (x, y) in doors:
    if (x - 1, y) in wall or (x + 1, y) in wall or (x - 1, y) in doors or (x + 1, y) in doors:
        if y in (14, 17, 32, 35): O("lab_door", x, y, 1, 1, "deco")

# Containment (NW): specimen tanks and cryo pods
for x in (2, 4, 6, 8, 13, 15, 17, 19): O("specimen_tank", x, 2, 1, 2, "vehicle")
for x in (2, 4, 6, 15, 17, 19, 21): O("cryo_pod", x, 9, 1, 2, "vehicle")
O("hazard_floor", 10, 6, 2, 1, "deco")
cam(11, 1)
# Security control (N): monitor walls, desks; the north exit is in the middle
O("monitor_wall", 25, 1, 3, 2, "vehicle"); O("monitor_wall", 40, 1, 3, 2, "vehicle"); O("monitor_wall", 44, 1, 3, 2, "vehicle")
for x in (26, 30, 41, 44): O("office_desk", x, 5, 2, 1, "fence")
cam(33, 1)
# Server room (NE): three rows of racks with an aisle down the middle
for y in (2, 6, 10):
    for x in (51, 53, 55, 57, 61, 63, 65, 67): O("server_rack", x, y, 1, 2, "vehicle")
cam(60, 1)
# Offices (W)
for y in (20, 24, 28):
    for x in (3, 6, 12, 15): O("office_desk", x, y, 2, 1, "fence")
O("potted_plant", 1, 18, 1, 1, "fence"); O("potted_plant", 18, 31, 1, 1, "fence")
cam(8, 18)
# Atrium: plants in the corners, a display of cryo pods in the middle
for (x, y) in [(20, 18), (51, 18), (20, 31), (51, 31)]: O("potted_plant", x, y, 1, 1, "fence")
O("cryo_pod", 35, 23, 1, 2, "vehicle"); O("cryo_pod", 36, 23, 1, 2, "vehicle")
O("hazard_floor", 31, 25, 2, 1, "deco"); O("hazard_floor", 39, 25, 2, 1, "deco")
cam(30, 18); cam(45, 18)
# Cover from the Security Chief's charged shot: steel security barricades and lab tables knocked on
# their side, inside and outside his loop. They block walking, sight and shots.
for (i, (x, y)) in enumerate([(26, 23), (43, 23), (28, 26), (41, 26), (25, 19), (33, 19), (40, 19), (24, 30), (33, 30), (42, 30)]):
    O("lab_barricade" if i % 2 == 0 else "tipped_table", x, y, 2, 1, "vehicle")
# Biology lab (E)
for y in (20, 24, 28):
    for x in (54, 57, 64, 67): O("lab_bench", x, y, 2, 1, "fence")
O("fume_hood", 69, 18, 2, 2, "vehicle")
cam(62, 18)
# Loading dock (SW, start)
O("crate_stack", 2, 37, 2, 2, "vehicle"); O("crate_stack", 5, 37, 2, 2, "vehicle"); O("crate_stack", 15, 46, 2, 2, "vehicle")
for (x, y) in [(8, 38), (13, 37), (16, 40), (3, 42), (2, 47), (4, 47)]: O("crate" if (x + y) % 2 else "crate_blue", x, y, 1, 1, "vehicle")
O("forklift", 11, 43, 2, 1, "vehicle")
# Lobby (S): reception desk, scanner arch at the main entrance
O("reception_desk", 28, 41, 3, 1, "fence")
O("scanner_gate", 30, 46, 1, 1, "deco")
for (x, y) in [(21, 47), (39, 47), (20, 36), (40, 36)]: O("potted_plant", x, y, 1, 1, "fence")
cam(24, 36); cam(36, 36)
# Cafeteria (S)
for (x, y) in [(44, 38), (49, 38), (44, 43), (49, 43)]: O("cafe_table", x, y, 2, 2, "fence")
O("vending_machine", 54, 37, 1, 2, "vehicle"); O("vending_machine", 54, 45, 1, 2, "vehicle")
# Robotics and chemistry (SE)
O("robot_arm", 59, 37, 2, 2, "vehicle"); O("robot_arm", 66, 37, 2, 2, "vehicle")
O("lab_bench_chem", 58, 43, 2, 1, "fence"); O("lab_bench_tech", 66, 43, 2, 1, "fence")
O("lab_bench_chem", 58, 47, 2, 1, "fence"); O("fume_hood", 69, 45, 2, 2, "vehicle")
cam(60, 36)

# ---------------------------------------------------------------- people
civs = []   # (sprite, x, y, lookout, patrol, boss, toughness)
def C(s, x, y, lookout=False, patrol=-1, boss=False, tough=0): civs.append(("folk_" + s, x, y, lookout, patrol, boss, tough))
for (s, x, y) in [("hazmat", 5, 6), ("scientist", 16, 6), ("scientist3", 9, 11),          # containment
                  ("technician", 27, 8), ("clerk", 44, 9),                                  # security control
                  ("technician", 54, 5), ("technician", 64, 9),                             # server room
                  ("clerk", 5, 21), ("clerk2", 14, 25), ("scientist2", 5, 29), ("technician", 16, 30),   # offices
                  ("scientist", 25, 24), ("scientist3", 45, 25), ("hazmat", 30, 30),         # atrium
                  ("scientist", 56, 22), ("scientist2", 66, 26), ("scientist3", 58, 30), ("hazmat", 68, 30),  # biology
                  ("mechanic", 6, 41), ("mechanic", 14, 41), ("clerk2", 16, 38),             # loading dock
                  ("clerk", 29, 40),                                                         # reception
                  ("cook", 43, 37), ("scientist", 47, 42), ("scientist2", 52, 47), ("technician", 46, 47),   # cafeteria
                  ("scientist3", 61, 41), ("technician", 68, 41), ("hazmat", 63, 47)]:       # robotics / chemistry
    C(s, x, y)
# Security officers on guard (3 hits): scan with long-range visors, call a lockdown, fire stun rifles
for (x, y) in [(36, 3), (36, 9), (27, 46), (33, 46), (70, 25), (64, 44), (12, 4)]: C("secguard", x, y, lookout=True, tough=3)
# Patrols: 0 is the Security Chief's beat round the atrium, the rest are armoured guards (4 hits)
patrols = [[(23, 21), (48, 21), (48, 28), (23, 28)],   # the Security Chief
           [(2, 15), (69, 15)],                        # north corridor
           [(69, 16), (2, 16)],
           [(2, 33), (69, 33)],                        # south corridor
           [(69, 34), (2, 34)],
           [(9, 19), (9, 30)],                         # offices
           [(61, 19), (61, 30)],                       # biology lab
           [(26, 11), (46, 11)],                       # security control
           [(59, 4), (59, 12)]]                        # server room aisle
C("chief", 23, 21, patrol=0, boss=True)
for i in range(1, len(patrols)): C("secguard" if i % 2 else "secguard2", patrols[i][0][0], patrols[i][0][1], patrol=i)
FRIENDS_NEEDED = 27

# ---------------------------------------------------------------- checks
problems = []
occ = {}
for (s, x, y, w, h, k) in objs:
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if not (0 <= xx < W and 0 <= yy < H): problems.append("%s@%d,%d off map" % (s, x, y)); continue
            if (xx, yy) in occ: problems.append("%s@%d,%d overlaps %s" % (s, x, y, occ[(xx, yy)]))
            occ[(xx, yy)] = "%s@%d,%d" % (s, x, y)
BLOCK = {"building", "tree", "vehicle", "fence", "lamp", "wall"}
blocked = [[False for y in range(H)] for x in range(W)]
for (s, x, y, w, h, k) in objs:
    if k in BLOCK:
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if 0 <= xx < W and 0 <= yy < H: blocked[xx][yy] = True
for e in EXITS:
    if blocked[e[0]][e[1]]: problems.append("exit %s blocked" % (e,))
def reach(src):
    seen = {src}; st = [src]
    while st:
        x, y = st.pop()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (x + dx, y + dy)
            if 0 <= n[0] < W and 0 <= n[1] < H and n not in seen and not blocked[n[0]][n[1]]:
                seen.add(n); st.append(n)
    return seen
from_exit = [reach(e) for e in EXITS]
seen_civ = {}
for (s, x, y, lk, p, b, t) in civs:
    if blocked[x][y]: problems.append("%s at %d,%d stands on a blocked tile (%s)" % (s, x, y, occ.get((x, y))))
    elif not any((x, y) in r for r in from_exit): problems.append("%s at %d,%d can't reach an exit" % (s, x, y))
    if (x, y) in seen_civ: problems.append("%s and %s share %d,%d" % (s, seen_civ[(x, y)], x, y))
    seen_civ[(x, y)] = s
if blocked[START[0]][START[1]] or not any(START in r for r in from_exit): problems.append("start blocked/unreachable")
for i, p in enumerate(patrols):
    for a, b in zip(p, p[1:]):
        if a[0] != b[0] and a[1] != b[1]: problems.append("patrol %d leg not straight" % i)
        for xx in range(min(a[0], b[0]), max(a[0], b[0]) + 1):
            for yy in range(min(a[1], b[1]), max(a[1], b[1]) + 1):
                if blocked[xx][yy]: problems.append("patrol %d crosses blocked %d,%d (%s)" % (i, xx, yy, occ.get((xx, yy))))
for e in EXITS[1:]:
    if e not in from_exit[0]: problems.append("exits not connected")
# every floor tile should be reachable (no sealed-off pockets)
floor_tiles = [(x, y) for x in range(W) for y in range(H) if not blocked[x][y]]
sealed = [t for t in floor_tiles if t not in from_exit[0]]
if sealed: problems.append("%d floor tiles can't be reached, e.g. %s" % (len(sealed), sealed[:5]))
print("people:", len(civs), "| objects:", len(objs), "| problems:", problems or "none")

# ---------------------------------------------------------------- text map
grid = [row[:] for row in ground]
sym = {"building": "B", "tree": "T", "deco": "*", "vehicle": "V", "fence": "=", "lamp": "i", "wall": "#", "camera": "@"}
for (s, x, y, w, h, k) in objs:
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if 0 <= xx < W and 0 <= yy < H: grid[yy][xx] = sym[k]
for y in range(H):
    for x in range(W):
        if grid[y][x] in "wgkc": grid[y][x] = "."
for (s, x, y, lk, p, b, t) in civs: grid[y][x] = 'X' if b else 'P' if p >= 0 else 'L' if lk else 'c'
for e in EXITS: grid[e[1]][e[0]] = 'E'
grid[START[1]][START[0]] = 'S'
print("    " + "".join(str(x % 10) for x in range(W)))
for y in range(H): print("%2d  " % y + "".join(grid[y]))
if problems or OUT is None: sys.exit(1 if problems else 0)

# ---------------------------------------------------------------- write C#
def cs_str(rows): return ",\n".join('        "%s"' % r for r in rows)
G = ["".join(r) for r in ground]
P = ["." * W for y in range(H)]
L = []
L.append("// Map data for Level 4 \"Maple Ridge Labs\": inside the army's secret research lab, with the Security Chief (mini boss).")
L.append("// Rows go from the TOP of the map to the bottom. Map is %d x %d tiles." % (W, H))
L.append("// Generated by Tools/level4_design.py - change the layout there (the story of the map is at its top), not here.")
L.append("using UnityEngine;\n")
L.append("public static class Level4Data\n{")
L.append("    public const int Width = %d;\n    public const int Height = %d;\n" % (W, H))
L.append("    // Ground: 'w' white lab tiles, 'g' corridor floor, 'k' metal grate, 'c' concrete")
L.append("    public static readonly string[] Ground = {\n" + cs_str(G) + "\n    };\n")
L.append("    // No roads indoors")
L.append("    public static readonly string[] Paths = {\n" + cs_str(P) + "\n    };\n")
L.append("    // Objects: sprite, x, y (top-left tile), w, h (tiles), kind. Walls are kind \"wall\" (block walking and sight).")
L.append("    public static readonly Obj[] Objects = {")
L.append(",\n".join('        new Obj("%s", %d, %d, %d, %d, "%s")' % (s, x, y, w, h, k) for (s, x, y, w, h, k) in objs))
L.append("    };\n")
L.append("    public static readonly Civ[] Civilians = {")
cl = []
for (s, x, y, lk, p, b, t) in civs:
    if b: e = 'Civ.Boss("%s", %d, %d, %d)' % (s, x, y, p)
    elif p >= 0: e = 'Civ.Police("%s", %d, %d, %d)' % (s, x, y, p)
    elif lk: e = 'new Civ("%s", %d, %d, true)' % (s, x, y)
    else: e = 'new Civ("%s", %d, %d)' % (s, x, y)
    if t: e += " { toughness = %d }" % t
    cl.append("        " + e)
L.append(",\n".join(cl))
L.append("    };\n")
L.append("    // Patrol routes: 0 is the Security Chief's beat, the rest are armoured guards")
L.append("    public static readonly Vector2Int[][] Patrols = {")
L.append(",\n".join("        new[] { " + ", ".join("new Vector2Int(%d, %d)" % t for t in p) + " }" for p in patrols))
L.append("    };\n")
L.append("    public static readonly Vector2Int Start = new Vector2Int(%d, %d);" % START)
L.append("    public static readonly Vector2Int[] Exits = { " + ", ".join("new Vector2Int(%d, %d)" % e for e in EXITS) + " };\n")
L.append("    public static readonly LevelMap Map = new LevelMap")
L.append("    {")
L.append('        Name = "Maple Ridge Labs", Width = Width, Height = Height, Ground = Ground, Paths = Paths,')
L.append("        Objects = Objects, Civilians = Civilians, Start = Start, Exits = Exits, Patrols = Patrols, FriendsNeeded = %d," % FRIENDS_NEEDED)
L.append('        AlienCanDie = true, Indoors = true, AlarmName = "LOCKDOWN",')
L.append("    };")
L.append("}")
open(OUT, "w", encoding="utf-8").write("\n".join(L) + "\n")
print("wrote", OUT)
