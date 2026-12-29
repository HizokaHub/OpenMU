"""Top-down concept sketches of new MOBA maps, painted with the client's own MU tile textures.

usage: bocetos.py <client Data folder> <out folder>

Only the south (blue) half of each design is described; the north (red) half is its mirror (y -> 255 - y).
These are layout proposals on the 256x256 tile grid, not final in-game art.
"""
import io
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as ndi

DATA = Path(sys.argv[1])
OUT = Path(sys.argv[2])
OUT.mkdir(parents=True, exist_ok=True)
S = 4                      # pixels per tile
N = 256 * S
WALL, GRASS, LANE, RIVER, BUSH, DEEP, STONE = range(7)


def texture(world, *names):
    for w in (world, 35, 1):
        for name in names:
            p = DATA / f"World{w}" / f"{name}.OZJ"
            if p.exists():
                raw = p.read_bytes()
                im = Image.open(io.BytesIO(raw[24:])).convert("RGB").resize((128, 128))  # OZJ: 24-byte header, then the JPEG
                return np.tile(np.asarray(im, np.float32), (N // 128, N // 128, 1))
    raise FileNotFoundError(names)


class Map:
    def __init__(self):
        self.g = Image.new("L", (256, 256), WALL)
        self.d = ImageDraw.Draw(self.g)
        self.marks = []

    def line(self, pts, width, cls):
        self.d.line(pts, fill=cls, width=width, joint="curve")
        for x, y in pts:
            self.d.ellipse([x - width / 2, y - width / 2, x + width / 2, y + width / 2], fill=cls)

    def disc(self, x, y, r, cls):
        self.d.ellipse([x - r, y - r, x + r, y + r], fill=cls)

    def ring(self, x, y, r, width, cls):
        pts = [(x + r * math.cos(a / 24 * math.pi), y + r * math.sin(a / 24 * math.pi)) for a in range(49)]
        self.line(pts, width, cls)

    def poly(self, pts, cls):
        self.d.polygon(pts, fill=cls)

    def mark(self, kind, x, y):
        self.marks.append((kind, x, y))


def bases(m, r=24):
    m.disc(128, 20, r, STONE)
    m.mark("nexus", 128, 20)
    for x, y in ((100, 36), (128, 46), (156, 36)):
        m.mark("tower", x, y)


def lanes(m, top, mid, bot, width=13):
    for path in (top, mid, bot):
        if path:
            m.line(path, width, LANE)
            for f in (0.42, 0.72):
                m.mark("tower", *along(path, f))


def along(path, f):
    """Point at fraction f of the half path (from the middle of the map towards the own base when f is small)."""
    seg = [math.dist(a, b) for a, b in zip(path, path[1:])]
    left = sum(seg) * (1 - f)
    for (a, b), length in zip(zip(path, path[1:]), seg):
        if left <= length:
            t = left / max(length, 1e-6)
            return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        left -= length
    return path[-1]


def camps(m, spots, path_width=6):
    for x, y, rank, *link in spots:
        if link:
            m.line([(x, y)] + list(link[0]), path_width, GRASS)
        m.disc(x, y, 5 + rank, GRASS)
        m.mark(f"camp{rank}", x, y)


def bushes(m, spots, r=3.5):
    for x, y in spots:
        m.disc(x, y, r, BUSH)


# Standard three-lane skeleton (half map, from the base to the middle).
TOP = [(108, 24), (60, 38), (30, 70), (22, 127)]
MID = [(128, 24), (128, 127)]
BOT = [(148, 24), (196, 38), (226, 70), (234, 127)]


def d01(m):
    """Eclipse."""
    bases(m)
    lanes(m, TOP, MID, BOT)
    m.line([(22, 127), (60, 116), (96, 127), (160, 127), (196, 116), (234, 127)], 11, RIVER)
    m.ring(128, 127, 30, 8, GRASS)
    m.disc(128, 127, 16, STONE)
    camps(m, [(72, 62, 1, [(52, 46)]), (92, 80, 1, [(125, 70)]), (54, 92, 2, [(28, 90)]), (78, 106, 3, [(96, 127)]),
              (184, 62, 1, [(204, 46)]), (164, 80, 1, [(131, 70)]), (202, 92, 2, [(228, 90)]), (178, 106, 3, [(160, 127)])])
    m.line([(72, 62), (92, 80), (78, 106), (54, 92), (72, 62)], 5, GRASS)
    m.line([(184, 62), (164, 80), (178, 106), (202, 92), (184, 62)], 5, GRASS)
    m.line([(92, 80), (107, 106)], 5, GRASS)
    m.line([(164, 80), (149, 106)], 5, GRASS)
    bushes(m, [(108, 106), (148, 106), (44, 118), (212, 118), (64, 76), (192, 76), (121, 82), (135, 82)])
    m.mark("boss", 46, 127)
    m.mark("boss", 210, 127)
    m.mark("event", 128, 127)
    for x, y in ((100, 100), (156, 100), (40, 74), (216, 74)):
        m.mark("gate", x, y)


def d02(m):
    """Four kingdoms."""
    bases(m)
    lanes(m, TOP, MID, BOT)
    m.line([(22, 127), (234, 127)], 9, RIVER)
    for cx, cy in ((75, 82), (181, 82)):
        m.ring(cx, cy, 27, 7, GRASS)
        m.disc(cx, cy, 11, GRASS)
        m.line([(cx - 27, cy), (cx + 27, cy)], 6, GRASS)
        m.line([(cx, cy - 27), (cx, cy + 45)], 6, GRASS)
        camps(m, [(cx, cy - 27, 1), (cx - 27, cy, 2), (cx + 27, cy, 2), (cx, cy, 3)])
    m.line([(48, 82), (27, 82)], 6, GRASS)
    m.line([(208, 82), (229, 82)], 6, GRASS)
    m.line([(102, 82), (128, 82)], 6, GRASS)
    m.line([(154, 82), (128, 82)], 6, GRASS)
    bushes(m, [(38, 82), (115, 82), (141, 82), (218, 82), (75, 118), (181, 118)])
    m.mark("boss", 128, 127)
    for x in (75, 181):
        m.mark("event", x, 127)


def d03(m):
    """Lost Tower rings."""
    bases(m)
    lanes(m, TOP, MID, BOT, 12)
    m.ring(128, 127, 34, 7, STONE)
    m.ring(128, 127, 66, 7, STONE)
    m.disc(128, 127, 18, STONE)
    m.line([(94, 127), (22, 127)], 7, STONE)
    m.line([(162, 127), (234, 127)], 7, STONE)
    for a in (225, 315):
        r = math.radians(a)
        m.line([(128 + 18 * math.cos(r), 127 + 18 * math.sin(r)), (128 + 92 * math.cos(r), 127 + 92 * math.sin(r))], 6, GRASS)
    camps(m, [(62, 127, 3), (194, 127, 3), (81, 80, 2), (175, 80, 2), (100, 108, 1), (156, 108, 1), (128, 61, 1)])
    bushes(m, [(128, 93), (78, 127), (178, 127), (105, 82), (151, 82)])
    m.mark("boss", 128, 127)
    for x, y in ((104, 103), (152, 103), (40, 127), (216, 127)):
        m.mark("gate", x, y)


def d04(m):
    """Bridges of Atlans."""
    bases(m)
    m.poly([(0, 100), (256, 100), (256, 127), (0, 127)], DEEP)
    lanes(m, TOP, MID, BOT)
    for x in (22, 75, 128, 181, 234):
        m.line([(x, 96), (x, 127)], 11 if x in (22, 128, 234) else 6, STONE)
    camps(m, [(70, 62, 1, [(48, 48)]), (60, 92, 2, [(75, 100)]), (96, 82, 3, [(125, 72)]),
              (186, 62, 1, [(208, 48)]), (196, 92, 2, [(181, 100)]), (160, 82, 3, [(131, 72)])])
    m.line([(70, 62), (60, 92), (96, 82), (70, 62)], 6, GRASS)
    m.line([(186, 62), (196, 92), (160, 82), (186, 62)], 6, GRASS)
    bushes(m, [(75, 98), (181, 98), (36, 84), (220, 84), (112, 96), (144, 96)])
    m.disc(101, 127, 9, STONE)
    m.disc(155, 127, 9, STONE)
    m.line([(75, 127), (101, 127)], 6, STONE)
    m.line([(181, 127), (155, 127)], 6, STONE)
    m.mark("boss", 101, 127)
    m.mark("boss", 155, 127)
    m.mark("event", 128, 127)


def d05(m):
    """Kanturu clock."""
    bases(m)
    ring = [(128, 24), (80, 36), (42, 66), (24, 127)]
    ring_e = [(256 - x, y) for x, y in ring]
    lanes(m, ring, MID, ring_e)
    m.ring(128, 127, 56, 9, GRASS)
    m.disc(128, 127, 24, STONE)
    for a in (210, 330, 180, 0):
        r = math.radians(a)
        m.line([(128, 127), (128 + 102 * math.cos(r), 127 + 102 * math.sin(r))], 7, GRASS)
    camps(m, [(90, 62, 1, [(80, 40)]), (166, 62, 1, [(176, 40)]), (80, 99, 2), (176, 99, 2), (72, 127, 3), (184, 127, 3), (110, 78, 1), (146, 78, 1)])
    bushes(m, [(52, 102), (204, 102), (103, 112), (153, 112), (128, 71)])
    m.mark("event", 128, 127)
    for x, y in ((100, 79), (156, 79)):
        m.mark("gate", x, y)


def d06(m):
    """Two lanes of Devias."""
    bases(m, 28)
    left = [(110, 26), (62, 56), (54, 127)]
    right = [(146, 26), (194, 56), (202, 127)]
    lanes(m, left, None, right, 16)
    m.line([(54, 127), (202, 127)], 12, RIVER)
    m.line([(128, 42), (128, 127)], 6, GRASS)
    camps(m, [(105, 64, 1, [(128, 64)]), (151, 64, 1, [(128, 64)]), (92, 92, 2, [(58, 92)]), (164, 92, 2, [(198, 92)]),
              (112, 108, 3, [(128, 108)]), (144, 108, 3, [(128, 108)]), (26, 96, 3, [(56, 78)]), (230, 96, 3, [(200, 78)])])
    bushes(m, [(76, 100), (180, 100), (128, 88), (42, 86), (214, 86)])
    m.mark("boss", 128, 127)
    m.mark("event", 26, 127)
    m.mark("event", 230, 127)
    m.line([(26, 96), (26, 127), (54, 127)], 7, GRASS)
    m.line([(230, 96), (230, 127), (202, 127)], 7, GRASS)


def d07(m):
    """Icarus islands."""
    bases(m)
    lanes(m, TOP, MID, BOT, 12)
    islands = [(66, 70, 1), (96, 92, 2), (56, 108, 3)]
    for x, y, r in islands + [(256 - a, b, c) for a, b, c in islands]:
        m.disc(x, y, 14, GRASS)
        m.mark(f"camp{r}", x, y)
    for a, b in (((66, 70), (48, 50)), ((66, 70), (96, 92)), ((96, 92), (56, 108)), ((56, 108), (26, 108)), ((96, 92), (128, 100)), ((56, 108), (90, 127))):
        m.line([a, b], 5, STONE)
        m.line([(256 - a[0], a[1]), (256 - b[0], b[1])], 5, STONE)
    m.disc(128, 127, 22, STONE)
    m.disc(90, 127, 10, GRASS)
    m.disc(166, 127, 10, GRASS)
    m.line([(90, 127), (166, 127)], 6, STONE)
    m.mark("boss", 90, 127)
    m.mark("boss", 166, 127)
    m.mark("event", 128, 127)
    bushes(m, [(82, 80), (174, 80), (76, 100), (180, 100)])


def d08(m):
    """Siege."""
    bases(m, 30)
    m.ring(128, 20, 40, 5, STONE)
    lanes(m, TOP, MID, BOT, 15)
    for y in (72, 104):
        m.line([(30, y), (226, y)], 7, GRASS)
    for x in (66, 98, 158, 190):
        m.line([(x, 56), (x, 120)], 6, GRASS)
    camps(m, [(66, 56, 1), (190, 56, 1), (98, 88, 2), (158, 88, 2), (66, 118, 3), (190, 118, 3)])
    m.disc(128, 127, 20, STONE)
    m.line([(66, 127), (190, 127)], 9, STONE)
    bushes(m, [(82, 72), (174, 72), (82, 104), (174, 104), (112, 104), (144, 104)])
    m.mark("event", 128, 127)
    m.mark("boss", 98, 127)
    m.mark("boss", 158, 127)
    for x, y in ((128, 58), (33, 82), (223, 82), (98, 72), (158, 72)):
        m.mark("gate", x, y)


def d09(m):
    """Tarkan canyons."""
    bases(m)
    top = [(106, 26), (66, 36), (64, 66), (28, 82), (40, 108), (22, 127)]
    mid = [(128, 24), (110, 62), (142, 96), (128, 127)]
    bot = [(256 - x, y) for x, y in top]
    lanes(m, top, mid, bot, 12)
    m.line([(22, 127), (70, 112), (128, 127), (186, 112), (234, 127)], 8, RIVER)
    camps(m, [(40, 50, 1, [(64, 50)]), (88, 74, 2, [(64, 66), (110, 62)]), (80, 98, 3, [(70, 112)]),
              (216, 50, 1, [(192, 50)]), (168, 74, 2, [(192, 66), (146, 62)]), (176, 98, 3, [(186, 112)])])
    m.line([(88, 74), (80, 98), (40, 108)], 6, GRASS)
    m.line([(168, 74), (176, 98), (216, 108)], 6, GRASS)
    m.line([(168, 74), (142, 96)], 6, GRASS)
    bushes(m, [(52, 66), (204, 66), (96, 108), (160, 108), (122, 80), (58, 94), (198, 94)])
    m.mark("boss", 70, 112)
    m.mark("boss", 186, 112)
    m.mark("event", 128, 127)


def d10(m):
    """Raklion web."""
    bases(m)
    lanes(m, TOP, MID, BOT, 12)
    for r, w in ((28, 7), (52, 6), (80, 6)):
        pts = [(128 + r * math.cos(math.pi * a / 4), 127 + r * math.sin(math.pi * a / 4)) for a in range(9)]
        m.line(pts, w, GRASS)
    for a in (180, 225, 250, 290, 315, 0):
        r = math.radians(a)
        m.line([(128, 127), (128 + 106 * math.cos(r), 127 + 106 * math.sin(r))], 5, GRASS)
    m.disc(128, 127, 17, STONE)
    camps(m, [(76, 127, 3), (180, 127, 3), (91, 90, 2), (165, 90, 2), (101, 54, 1), (155, 54, 1), (58, 97, 1), (198, 97, 1)])
    bushes(m, [(108, 107), (148, 107), (48, 127), (208, 127), (80, 79), (176, 79)])
    m.mark("boss", 128, 127)
    for x, y in ((74, 72), (182, 72)):
        m.mark("event", x, y)


DESIGNS = [
    ("01", "Arena del Eclipse", d01, 35),
    ("02", "Los Cuatro Reinos", d02, 1),
    ("03", "Anillos de Lost Tower", d03, 5),
    ("04", "Puentes de Atlans", d04, 8),
    ("05", "El Reloj de Kanturu", d05, 38),
    ("06", "Dos Sendas de Devias", d06, 3),
    ("07", "Islas de Icarus", d07, 11),
    ("08", "El Asedio", d08, 31),
    ("09", "Cañones de Tarkan", d09, 9),
    ("10", "La Telaraña de Raklion", d10, 58),
]


def font(size):
    try:
        return ImageFont.truetype("arialbd.ttf", size)
    except OSError:
        return ImageFont.load_default()


def render(number, name, build, world):
    m = Map()
    build(m)
    half = np.asarray(m.g)[:128]
    cells = np.vstack([half, half[::-1]])
    rng = np.random.default_rng(int(number))
    # Organic borders: shift every pixel a little with smooth noise (the stone keeps straight lines).
    big = np.kron(cells, np.ones((S, S), np.uint8))
    yy, xx = np.mgrid[0:N, 0:N]
    wob = [ndi.zoom(ndi.gaussian_filter(rng.standard_normal((128, 128)), 1.2), N / 128, order=3) * 9 for _ in range(2)]
    warped = big[np.clip(yy + wob[0], 0, N - 1).astype(int), np.clip(xx + wob[1], 0, N - 1).astype(int)]
    big = np.where(big == STONE, big, np.where(warped == STONE, big, warped))

    water = texture(8 if world == 8 else world, "TileWater01")
    layers = {
        WALL: texture(world, "TileRock01", "TileRock02") * 0.62,
        GRASS: texture(world, "TileGrass01", "TileGround01") * 0.95,
        LANE: texture(world, "TileGround02", "TileGround01") * 1.30 + 14,
        RIVER: water * 0.55 + np.array([20, 90, 120]) * 0.55,
        BUSH: texture(world, "TileGrass02", "TileGrass01") * 0.45 + np.array([10, 85, 25]) * 0.75,
        DEEP: water * 0.30 + np.array([5, 30, 70]) * 0.7,
        STONE: texture(35 if world == 38 else world, "TileGround03", "TileRock04") * 1.15 + 22,
    }
    img = np.zeros((N, N, 3), np.float32)
    for cls, tex in layers.items():
        img[big == cls] = tex[big == cls]

    # Fake relief: walls rise from their border and are lit from the north-west; they cast a short shadow.
    height = np.minimum(ndi.distance_transform_edt(big == WALL), 22.0)
    height += (big == WALL) * ndi.gaussian_filter(rng.standard_normal((N, N)), 7) * 26
    height = ndi.gaussian_filter(height, 2)
    gy, gx = np.gradient(height)
    img *= np.clip(1.0 + (gx + gy) * 0.55, 0.45, 1.7)[..., None]
    shadow = np.roll(big == WALL, (10, 10), (0, 1)) & (big != WALL)
    img[ndi.gaussian_filter(shadow.astype(np.float32), 3) > 0.5] *= 0.6
    if number == "01":   # sun side and moon side
        t = np.linspace(-1, 1, N)[:, None, None]
        img = img * (1 + np.clip(-t, 0, 1) * np.array([0.02, 0.06, 0.22]) + np.clip(t, 0, 1) * np.array([0.22, 0.08, -0.04]))

    out = Image.fromarray(np.clip(img * 1.08, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(out)

    def dot(x, y, r, fill, shape="o"):
        box = [x * S - r, y * S - r, x * S + r, y * S + r]
        if shape == "o":
            d.ellipse(box, fill=fill, outline=(10, 10, 10), width=3)
        elif shape == "s":
            d.rectangle(box, fill=fill, outline=(10, 10, 10), width=3)
        else:
            d.polygon([(x * S, y * S - r), (x * S + r, y * S), (x * S, y * S + r), (x * S - r, y * S)], fill=fill, outline=(10, 10, 10))

    seen = set()
    for kind, x, y in m.marks:
        for yy_, team in ((y, (60, 150, 255)), (255 - y, (235, 75, 65))):
            if any(k == kind and abs(sx - x) < 3 and abs(sy - yy_) < 3 for k, sx, sy in seen):
                continue
            seen.add((kind, x, yy_))
            if kind == "nexus":
                dot(x, yy_, 26, team, "d")
            elif kind == "tower":
                dot(x, yy_, 11, team, "s")
            elif kind.startswith("camp"):
                rank = int(kind[-1])
                dot(x, yy_, 6 + rank * 3, [(250, 220, 90), (250, 150, 40), (215, 60, 200)][rank - 1])
            elif kind == "boss":
                dot(x, yy_, 20, (150, 40, 220), "d")
            elif kind == "event":
                dot(x, yy_, 17, (255, 245, 200))
                dot(x, yy_, 7, (40, 20, 60))
            elif kind == "gate":
                dot(x, yy_, 9, (90, 235, 220), "d")

    d.rectangle([0, 0, 620, 52], fill=(12, 12, 18))
    d.text((14, 8), f"{number}  {name}", font=font(32), fill=(245, 225, 160))
    out.save(OUT / f"mapa_{number}.jpg", quality=90)
    walk = float(np.mean(cells != WALL))
    print(number, name, f"caminable {walk:.0%}")
    return out


images = [render(*design) for design in DESIGNS]
sheet = Image.new("RGB", (5 * 560 + 6 * 8, 2 * 560 + 3 * 8), (12, 12, 18))
for i, im in enumerate(images):
    sheet.paste(im.resize((560, 560), Image.LANCZOS), (8 + (i % 5) * 568, 8 + (i // 5) * 568))
sheet.save(OUT / "comparacion.jpg", quality=88)
