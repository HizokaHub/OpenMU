"""Phase 1 of the new MOBA map (design 01, Arena del Eclipse): walk mask, layout and measurements.

usage: eclipse.py [out folder] [client Data folder]   (default docs/mapa100/eclipse)

Writes a copy only: nothing here is read by the running server or client.
Only the blue half is described; the red half is its mirror (y -> 255 - y).
"""
import json
import math
import sys
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "docs" / "mapa100" / "eclipse"

WALL, JUNGLE, LANE, RIVER, STONE = range(5)
NEXUS, SHOP = (128, 20), (128, 13)
TOP = [(116, 20), (108, 24), (60, 38), (30, 70), (22, 127)]
MID = [(128, 20), (128, 127)]
BOT = [(2 * 128 - x, y) for x, y in TOP]
BASE_TOWERS = {"top": (100, 27), "mid": (128, 46), "bot": (156, 27)}
# Outer turret row per lane: side lanes as on the current map; mid stays outside the central altar.
OUTER_Y = {"top": 117, "mid": 105, "bot": 117}

# (x, y, rank, link): blue left side; the right side is mirrored about x = 128.
CAMPS = [(72, 62, 1, (52, 46)), (92, 80, 1, (125, 70)), (54, 92, 2, (28, 90)), (78, 106, 3, (96, 127))]
BOSSES = [(46, 127), (210, 127)]
ALTAR = (128, 127)
GATES = [(100, 100), (156, 100), (40, 74), (216, 74)]
BUSHES = [(108, 106), (148, 106), (44, 118), (212, 118), (64, 76), (192, 76), (121, 82), (135, 82)]


def draw_half():
    g = Image.new("L", (256, 256), WALL)
    d = ImageDraw.Draw(g)

    def disc(p, r, c):
        d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=c)

    def line(pts, width, c):
        d.line(pts, fill=c, width=width, joint="curve")
        for p in pts:
            disc(p, width / 2, c)

    # jungle first, so lanes, river and altar paint over it
    ring = [(128 + 30 * math.cos(a / 24 * math.pi), 127 + 30 * math.sin(a / 24 * math.pi)) for a in range(49)]
    line(ring, 8, JUNGLE)
    for x, y, rank, link in CAMPS:
        for mx, link_point in ((x, link), (256 - x, (256 - link[0], link[1]))):
            line([(mx, y), link_point], 6, JUNGLE)
            disc((mx, y), 5 + rank, JUNGLE)
    for side in (lambda x: x, lambda x: 256 - x):
        line([(side(x), y) for x, y in ((72, 62), (92, 80), (78, 106), (54, 92), (72, 62))], 6, JUNGLE)
        line([(side(92), 80), (side(107), 106)], 6, JUNGLE)
    line([(22, 127), (60, 116), (96, 127), (160, 127), (196, 116), (234, 127)], 11, RIVER)
    for boss in BOSSES:
        disc(boss, 10, RIVER)
    for path in (TOP, MID, BOT):
        line(path, 13, LANE)
    disc(NEXUS, 24, STONE)
    disc(ALTAR, 16, STONE)
    return np.asarray(g).copy()


def mirror_y(p):
    return (p[0], 255 - p[1])


def full_lane(half):
    pts = half[:-1] + [(half[-1][0], 127)]
    return pts + [mirror_y(p) for p in reversed(pts)]


def length(pts):
    return sum(math.dist(a, b) for a, b in zip(pts, pts[1:]))


def point_at(pts, arc):
    for a, b in zip(pts, pts[1:]):
        seg = math.dist(a, b)
        if arc <= seg:
            t = arc / max(seg, 1e-9)
            return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
        arc -= seg
    return pts[-1]


def arc_of(pts, p):
    best, walked, at = 1e9, 0.0, 0.0
    for a, b in zip(pts, pts[1:]):
        dx, dy = b[0] - a[0], b[1] - a[1]
        seg = math.hypot(dx, dy)
        t = max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / max(seg * seg, 1e-9)))
        dist = math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy)
        if dist < best:
            best, at = dist, walked + t * seg
        walked += seg
    return at


def towers(lanes):
    """Three turrets per lane and team: tier 2 at the base, tier 0 outer, tier 1 halfway between them."""
    result = []
    for name, pts in lanes.items():
        base_arc = arc_of(pts, BASE_TOWERS[name])
        step = 0.0
        while point_at(pts, step)[1] < OUTER_Y[name]:
            step += 0.25
        for tier, arc in ((0, step), (1, (base_arc + step) / 2), (2, base_arc)):
            x, y = (round(v) for v in point_at(pts, arc))
            for team, (tx, ty) in (("blue", (x, y)), ("red", mirror_y((x, y)))):
                result.append({"type": "tower", "team": team, "lane": name, "tier": tier, "x": tx, "y": ty})
    return result


def steps(walk, start):
    """Walking distance in tiles from start to every cell (8 directions)."""
    dist = np.full((256, 256), np.inf)
    dist[start[1], start[0]] = 0
    queue = deque([start])
    while queue:
        x, y = queue.popleft()
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                nx, ny = x + dx, y + dy
                if 0 <= nx < 256 and 0 <= ny < 256 and walk[ny, nx] and dist[ny, nx] == np.inf:
                    dist[ny, nx] = dist[y, x] + 1
                    queue.append((nx, ny))
    return dist


def render(grid, objects, path):
    colors = np.array([(34, 28, 26), (92, 84, 92), (178, 164, 140), (52, 110, 132), (120, 124, 104)], np.uint8)
    img = Image.fromarray(colors[grid]).resize((1024, 1024), Image.NEAREST)
    d = ImageDraw.Draw(img)

    def box(x, y, r, color, shape="ellipse"):
        xy = [x * 4 - r, y * 4 - r, x * 4 + r, y * 4 + r]
        getattr(d, shape)(xy, fill=color, outline=(0, 0, 0), width=2)

    for x, y in BUSHES + [mirror_y(p) for p in BUSHES]:
        box(x, y, 12, (70, 140, 60))
    for x, y in GATES + [mirror_y(p) for p in GATES]:
        box(x, y, 7, (90, 230, 210), "rectangle")
    for o in objects:
        color = (60, 140, 255) if o["team"] == "blue" else (235, 75, 65)
        if o["type"] == "nexus":
            box(o["x"], o["y"], 22, color)
        elif o["type"] == "tower":
            box(o["x"], o["y"], 10, color, "rectangle")
    camp_colors = {1: (255, 225, 80), 2: (255, 150, 40), 3: (220, 60, 210)}
    for x, y, rank, _ in CAMPS:
        for cx in (x, 256 - x):
            for p in ((cx, y), mirror_y((cx, y))):
                box(p[0], p[1], 9, camp_colors[rank])
    for x, y in BOSSES:
        box(x, y, 18, (140, 60, 200))
    box(*ALTAR, 18, (255, 245, 200))
    img.save(path)


def main():
    half = draw_half()
    grid = half.copy()
    grid[128:] = half[:128][::-1]
    walk = grid != WALL
    walk[[0, -1], :] = False
    walk[:, [0, -1]] = False
    grid[~walk] = WALL

    lanes = {"top": full_lane(TOP), "mid": full_lane(MID), "bot": full_lane(BOT)}
    objects = []
    for team, f in (("blue", lambda p: p), ("red", mirror_y)):
        for kind, p in (("nexus", NEXUS), ("shop", SHOP)):
            x, y = f(p)
            objects.append({"type": kind, "team": team, "x": x, "y": y})
    objects += towers(lanes)

    OUT.mkdir(parents=True, exist_ok=True)
    header = (ROOT / "src/Persistence/Initialization/Resources/Terrain201.att").read_bytes()[:3]
    (OUT / "MobaWalkMask.att").write_bytes(header + np.where(walk, 0, 4).astype(np.uint8).tobytes())
    layout = {"version": 2, "lanes": {k: [list(p) for p in v] for k, v in lanes.items()}, "objects": objects}
    (OUT / "MobaLayout.json").write_text(json.dumps(layout), encoding="utf-8")
    render(grid, objects, OUT / "plano.png")
    if len(sys.argv) > 2:  # the client's own folder for the new arena (used with MOBA_MAPA=eclipse)
        client = Path(sys.argv[2]) / "World200" / "Eclipse"
        client.mkdir(parents=True, exist_ok=True)
        (client / "MobaWalkMask.att").write_bytes((OUT / "MobaWalkMask.att").read_bytes())
        roads = np.select([(grid == LANE) | (grid == STONE), grid == JUNGLE], [255, 110], 0)
        (client / "MobaRoads.bin").write_bytes(roads.astype(np.uint8).tobytes())

    # measurements
    report = []
    regions = ndi.label(walk, structure=np.ones((3, 3)))[1]
    report.append(f"Casillas caminables: {int(walk.sum())}; zonas separadas: {regions}")
    old = json.loads((ROOT / "src/GameLogic/PlugIns/Moba/MobaLayout.json").read_text(encoding="utf-8"))["lanes"]
    clearance = ndi.distance_transform_edt(walk)
    for name, pts in lanes.items():
        total = length(pts)
        widths = [2 * clearance[round(y), round(x)] - 1 for x, y in (point_at(pts, a) for a in np.arange(30, total - 30, 1.0))]
        report.append(f"Carril {name}: largo {total:.0f} (hoy {length(old[name]):.0f}); ancho minimo {min(widths):.0f}, normal {np.median(widths):.0f}")
    blue, red = steps(walk, NEXUS), steps(walk, mirror_y(NEXUS))
    worst = 0
    for x, y, rank, _ in CAMPS:
        for cx in (x, 256 - x):
            worst = max(worst, abs(blue[y, cx] - red[255 - y, cx]))
        report.append(f"Campamento nivel {rank} ({x},{y}): {blue[y, x]:.0f} casillas desde el Nexo propio")
    report.append(f"Altar: azul {blue[ALTAR[1], ALTAR[0]]:.0f}, rojo {red[ALTAR[1], ALTAR[0]]:.0f}; jefe de rio: {blue[BOSSES[0][1], BOSSES[0][0]]:.0f}")
    report.append(f"Diferencia maxima azul/rojo en campamentos: {worst:.0f}")
    for o in objects:
        assert walk[o["y"], o["x"]], f"{o} is inside a wall"
    assert all(walk[y, x] for x, y in BOSSES + [ALTAR]), "a boss or the altar is inside a wall"
    for t in (o for o in objects if o["type"] == "tower" and o["team"] == "blue"):
        report.append(f"Torreta {t['lane']} nivel {t['tier']}: ({t['x']},{t['y']})")
    (OUT / "medidas.txt").write_text("\n".join(report) + "\n", encoding="utf-8")
    print("\n".join(report))


main()
