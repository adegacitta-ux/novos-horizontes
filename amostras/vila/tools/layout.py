#!/usr/bin/env python3
"""Distribui a vila: caminhos, casas, objetos, plantas e relevo. As duas amostras leem os mesmos arquivos de data/.

u vai para a direita e v para longe de quem olha, em metros. Uso: python3 tools/layout.py
"""
import json
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from textures import field

OUT = Path(__file__).resolve().parents[1] / "data"
SIZE, CENTER, PIXELS = 400.0, (0.0, 60.0), 2048
rng = random.Random(12)

PATHS = [
    ([(-95, -58), (-62, -36), (-38, -22), (-14, -8), (6, 2), (30, 14), (52, 34), (82, 52), (130, 66)], 3.4),
    ([(75, -62), (52, -36), (30, -19), (14, -7), (-4, 6), (-20, 20), (-34, 38), (-45, 54)], 3.2),
    ([(6, 2), (10, 22), (22, 44), (30, 70), (26, 100)], 2.8),
    ([(-38, -22), (-48, 4), (-52, 26), (-34, 38)], 2.2),
    ([(30, -19), (46, -4), (52, 14), (52, 34)], 2.2),
]
RIVER = [(-260, 20), (-120, 46), (-60, 68), (-10, 92), (20, 130), (30, 190), (20, 300)]
FIELDS = [((62, 74), (30, 20), .1), ((100, 92), (34, 24), .16), ((72, 104), (28, 18), .1), ((-78, 6), (20, 26), -.12)]
HOUSES = [
    ("house_large", -28, -4), ("house_medium", -22, -25), ("cabin", -48, -14), ("house_large", -3, -17), ("house_medium", 13, -23), ("cabin", 37, -6),
    ("house_medium", 24, 1), ("hall", -15, 6.5), ("house_medium", 0, 21), ("cabin", 20, 25), ("house_large", 38, 34), ("scaffold", 36, 8),
    ("house_large", -36, 24), ("cabin", -12, 30), ("house_medium", 10, 40), ("cabin", 33, 52), ("house_medium", -58, 12), ("cabin", 60, 20),
    ("house_medium", 49, -21), ("cabin", 26, -36), ("house_medium", -44, -38), ("cabin", 14, 58), ("house_medium", 66, 36), ("cabin", -26, 44),
]


def curve(points, step=.6):
    """Curva suave que passa por todos os pontos."""
    p = [np.array(q, float) for q in points]
    p = [2 * p[0] - p[1], *p, 2 * p[-1] - p[-2]]
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for t in np.linspace(0, 1, max(2, int(np.linalg.norm(c - b) / step)), endpoint=False):
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out)


ways = [(curve(p), w) for p, w in PATHS]
river = curve(RIVER, 2)
trail = np.concatenate([w for w, _ in ways])


def nearest(points, u, v):
    d = np.hypot(points[:, 0] - u, points[:, 1] - v)
    i = int(d.argmin())
    return d[i], points[i]


def distance_map(points, shape):
    """Distância aproximada de cada ponto do mapa até a linha, em metros."""
    n = 256
    axis = (np.arange(n) + .5) / n * SIZE - SIZE / 2
    u, v = np.meshgrid(axis + CENTER[0], axis + CENTER[1])
    best = np.full((n, n), 1e9)
    for q in points[::2]:
        best = np.minimum(best, np.hypot(u - q[0], v - q[1]))
    return np.asarray(Image.fromarray(best.astype(np.float32)).resize((shape, shape), Image.BICUBIC))


def main():
    OUT.mkdir(exist_ok=True)
    items, taken, yard = [], [], [-1]

    def put(name, u, v, yaw=0.0, size=1.0, radius=0.0, tone=1.0):
        items.append(dict(home=yard[0], m=name, u=round(u, 2), v=round(v, 2), yaw=round(yaw % math.tau, 3), s=round(size, 3), t=round(tone, 3)))
        if radius:
            taken.append((u, v, radius))

    free = lambda u, v, r: all(math.hypot(u - a, v - b) > r + c for a, b, c in taken)
    to_pixel = lambda u, v: ((u - CENTER[0] + SIZE / 2) / SIZE * PIXELS, (v - CENTER[1] + SIZE / 2) / SIZE * PIXELS)
    scale = PIXELS / SIZE

    path, soil = Image.new("L", (PIXELS, PIXELS)), Image.new("L", (PIXELS, PIXELS))
    ink, dig = ImageDraw.Draw(path), ImageDraw.Draw(soil)
    dot = lambda draw, u, v, r, fill: draw.ellipse([to_pixel(u, v)[0] - r * scale, to_pixel(u, v)[1] - r * scale, to_pixel(u, v)[0] + r * scale, to_pixel(u, v)[1] + r * scale], fill=fill)
    for line, wide in ways:
        for q in line:
            dot(ink, *q, wide / 2, 255)
    dot(ink, 5, 1.5, 7.5, 255)

    front = []
    for name, u, v in HOUSES:
        d, target = nearest(trail, u, v)
        yaw = math.atan2(target[1] - v, target[0] - u) + math.pi / 2
        if name == "hall":
            yaw = math.atan2(1 - v, 5 - u) + math.pi / 2
        yaw += rng.gauss(0, .07)
        radius = {"hall": 8, "house_large": 5.6, "house_medium": 4.8, "cabin": 4.2, "scaffold": 5}[name]
        print(f"{name:13s} {u:4} {v:4} caminho a {d:.1f}  vizinho a {min([math.hypot(u - a, v - b) - c - radius for a, b, c in taken] or [99]):.1f}")
        yard[0] = len(items)
        put(name, u, v, yaw, 1, radius)
        yard[0] = -1
        ahead, side = np.array([math.sin(yaw), -math.cos(yaw)]), np.array([math.cos(yaw), math.sin(yaw)])
        here = np.array([u, v])
        start = here + ahead * 2.6
        for t in np.linspace(0, 1, 30):
            dot(ink, *(start + (target - start) * t), .75, 235)
        front.append((name, here, ahead, side, yaw))

    # A praça vem antes dos quintais.
    put("well", 6.5, 3.5, .4, 1, 2)
    put("stall_red", 1.2, 9.5, 2.6, 1, 2.3)
    put("stall_green", 11.5, 9.0, -2.4, 1, 2.3)
    put("cart", 10.5, -3.2, .8, 1, 2)
    put("dock", -47, 57, .42, 1, 3)

    def around(here, ahead, side, options, name, radius, yaw, turn=0.0):
        """Primeiro lugar livre de uma lista de posições em volta da casa."""
        for a, s in options:
            p = here + ahead * a + side * s
            if free(*p, radius) and nearest(trail, *p)[0] > radius + 1.3:
                put(name, *p, yaw + turn, 1, radius)
                return p
        return None

    for number, (name, here, ahead, side, yaw) in enumerate(front):
        yard[0] = number
        wide = 6.6 if name in ("house_large", "hall") else 5.4
        both = [(a, s * k) for a in (.5, -1.5, -3) for s in (wide + 1, wide + 2.5) for k in ((1, -1) if rng.random() < .5 else (-1, 1))]
        behind = [(-a, s) for a in (6.0, 7.2, 8.5) for s in (0, 2.5, -2.5)]
        around(here, ahead, side, [(4.2, s) for s in (3.2, -3.4, 4.2)] + both, "props", 1.0, yaw)
        spot = around(here, ahead, side, both + behind, "garden", 1.9, yaw, rng.choice((0, math.pi / 2)))
        if spot is not None:
            dot(ink, *spot, 2.4, 120)
        if rng.random() < .75:
            around(here, ahead, side, behind + both, "clothesline", 1.6, yaw, rng.gauss(.2, .3))
        if rng.random() < .75:
            around(here, ahead, side, both + behind, "woodpile", 1.3, yaw, math.pi / 2)
        if rng.random() < .55:
            around(here, ahead, side, [(-6.6, 3), (-6.6, -3), (-7.5, 0)] + both, "shed", 2.3, yaw)
        # Cerca do quintal: um arco de trechos que abre na frente e pula o que já está ocupado.
        reach = wide + 4.2
        for sign in (-1, 1):
            corner = [here + side * sign * reach + ahead * 4.0, here + side * sign * reach - ahead * 7.4, here - ahead * 7.4 + side * sign * 1.0]
            for a, b in zip(corner, corner[1:]):
                long = np.linalg.norm(b - a)
                for k in range(int(long / 2)):
                    p = a + (b - a) / long * k * 2
                    mid = p + (b - a) / long
                    if rng.random() < .82 and nearest(trail, *mid)[0] > 2.6 and free(*mid, .25):
                        put("fence", *p, math.atan2(b[1] - a[1], b[0] - a[0]) + rng.gauss(0, .03))

    yard[0] = -1
    for (u, v), (w, h), turn in FIELDS:
        c, s = math.cos(turn), math.sin(turn)
        corner = [(u + a * w / 2 * c - b * h / 2 * s, v + a * w / 2 * s + b * h / 2 * c) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        dig.polygon([to_pixel(*p) for p in corner], fill=255)
        for a, b in zip(corner, corner[1:] + corner[:1]):
            long = math.dist(a, b)
            for k in range(int(long / 2)):
                t = k * 2 / long
                p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
                if nearest(trail, *p)[0] > 2.5 and rng.random() < .93:
                    put("fence", *p, math.atan2(b[1] - a[1], b[0] - a[0]))

    # Pessoas: conversando na praça, no trabalho e andando nos caminhos.
    for k, (u, v, yaw) in enumerate([(3.6, 1.6, 1.2), (3.0, 3.0, 4.4), (2.4, 6.9, 2.7), (3.4, 6.6, 3.0), (10.0, 6.2, 3.6), (12.6, 6.2, 2.6), (8.2, 1.6, 2.2), (7.8, 5.6, .2)]):
        put(f"person_{k % 6}_0", u, v, yaw)
    for name, u, v, yaw in (("drink", 5.3, 1.2, .3), ("eat", 7.0, .4, -.5), ("carry", 9.0, -.6, -.9)):
        put({"drink": "person_1_drink", "eat": "person_0_eat", "carry": "person_4_carry"}[name], u, v, yaw)
    for k, item in enumerate([i for i in items if i["m"] == "garden"][:8]):
        yard[0] = item["home"]
        put(f"person_{6 + k % 2}_7", item["u"] + 1.4 * math.sin(item["yaw"]), item["v"] - 1.4 * math.cos(item["yaw"]), item["yaw"] + math.pi)
    for item in [i for i in items if i["m"] == "woodpile"][:5]:
        c, s = math.cos(item["yaw"]), math.sin(item["yaw"])
        yard[0] = item["home"]
        put("person_8_5", item["u"] + 2.0 * c + .2 * s, item["v"] + 2.0 * s - .2 * c, item["yaw"] - math.pi / 2)
    yard[0] = -1
    walkers = [dict(path=i % len(ways), start=round(rng.random(), 3), look=k % 6, way=rng.choice((-1, 1)), side=round(rng.uniform(-.9, .9), 2)) for k, i in enumerate((0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 3, 4, 0, 1, 2, 0))]

    # Relevo, rio e mata.
    soften = lambda image, r: np.asarray(image.filter(ImageFilter.GaussianBlur(r)), dtype=np.float32) / 255
    axis = (np.arange(PIXELS) + .5) / PIXELS * SIZE - SIZE / 2
    u, v = np.meshgrid(axis + CENTER[0], axis + CENTER[1])
    broad, medium = field(31, 1, 6, n=PIXELS), field(32, 5, 30, n=PIXELS)
    shore = distance_map(river, PIXELS) - 15 + (medium - .5) * 7
    home = np.hypot(u / 78, (v - 8) / 62)
    far = np.clip((home - .85) / .8, 0, 1)
    height = far * ((broad - .35) * 14 + (medium - .5) * 3) + (medium - .5) * .5 + np.clip((v - 130) / 130, 0, 1) ** 1.5 * 34 + np.clip((np.abs(u) - 120) / 80, 0, 1) ** 1.5 * 16
    ramp = np.clip(shore / 14, 0, 1)
    ramp = ramp * ramp * (3 - 2 * ramp)
    height = height * ramp + np.clip(shore / 6, -1, 1) * .9 - np.clip(-shore / 8, 0, 1) * 2.2
    path_map, soil_map = soften(path, 2.2), soften(soil, 1.5)
    clear = np.minimum(distance_map(trail, PIXELS), 60)
    wild = np.clip((home - .72) / .3, 0, 1) * np.clip((clear - 5) / 6, 0, 1)
    forest = np.clip(wild * (.35 + 1.5 * (field(33, 2, 14, n=PIXELS) - .25)), 0, 1) * (soil_map < .01) * np.clip(shore / 4, 0, 1)
    height.astype(np.float32).reshape(PIXELS // 4, 4, PIXELS // 4, 4).mean((1, 3)).astype("<f4").tofile(OUT / "height.bin")
    near_shore = np.clip(shore / 32 + .5, 0, 1)
    mask = np.stack([path_map, soften(Image.fromarray((forest * 255).astype(np.uint8)), 5), soil_map, near_shore], -1)
    Image.fromarray((mask * 255).astype(np.uint8)).save(OUT / "mask.png")

    look = lambda grid, a, b: grid[min(PIXELS - 1, max(0, int(to_pixel(a, b)[1]))), min(PIXELS - 1, max(0, int(to_pixel(a, b)[0])))]

    # Árvores e arbustos, com distância mínima entre si.
    grid = {}

    def spaced(a, b, r):
        i, j = int(a // 4), int(b // 4)
        if any(math.hypot(a - x, b - y) < r for di in (-1, 0, 1) for dj in (-1, 0, 1) for x, y in grid.get((i + di, j + dj), ())):
            return False
        grid.setdefault((i, j), []).append((a, b))
        return True

    kinds = ["oak_a", "oak_b", "oak_c", "birch", "pine_a", "pine_b", "pine_c"]
    for _ in range(60000):
        a, b = rng.uniform(-195, 195), rng.uniform(-115, 255)
        f = look(forest, a, b)
        lone = .05 if look(shore, a, b) > 3 and nearest(trail, a, b)[0] > 4 and look(soil_map, a, b) < .01 else 0
        if rng.random() < max(f * .8, lone) and free(a, b, 1.6) and spaced(a, b, 3.1 if f > .3 else 4.0):
            conifers = look(broad, a, b) + rng.gauss(0, .12) > .52
            name = rng.choice(kinds[4:]) if conifers else rng.choices(kinds[:4], (4, 3, 1.6, 1.6))[0]
            put(name, a, b, rng.uniform(0, 6.28), rng.uniform(.75, 1.2), 0, rng.uniform(.82, 1.12))
    grid.clear()
    for _ in range(26000):
        a, b = rng.uniform(-150, 150), rng.uniform(-100, 170)
        d = nearest(trail, a, b)[0]
        if look(shore, a, b) < 1 or d < 2.8 or math.hypot(a - 5, b - 1.5) < 10 or look(soil_map, a, b) > .02:
            continue
        chance = .30 + .3 * look(forest, a, b) + (.35 if look(shore, a, b) < 5 else 0)
        if rng.random() < chance * (.4 + look(medium, a, b)) and free(a, b, .8) and spaced(a, b, 2.0):
            put(rng.choices(("bush_a", "bush_b", "bush_c", "rocks"), (4, 3, 2, .6 * (d > 7 and spaced(a + 1.2, b, 1.0))))[0], a, b, rng.uniform(0, 6.28), rng.uniform(.6, 1.15), 0, rng.uniform(.85, 1.1))

    # Capim, flores e lavoura: milhares de tufos, gravados como números para carregar rápido.
    many = np.random.default_rng(5)
    a, b = many.uniform(-110, 110, 420000), many.uniform(-70, 130, 420000)
    i, j = ((b - CENTER[1] + SIZE / 2) / SIZE * PIXELS).astype(int), ((a - CENTER[0] + SIZE / 2) / SIZE * PIXELS).astype(int)
    good = (path_map[i, j] < .12) & (shore[i, j] > .6) & (soil_map[i, j] < .02)
    good &= many.random(len(a)) < np.clip(.25 + 1.1 * (medium[i, j] - .25), .08, 1) * (1 - .7 * forest[i, j])
    for x, y, r in taken:
        if r > 2.4:
            good &= np.hypot(a - x, b - y) > r * .72
    dry = field(12, 5, 40, n=PIXELS)[i, j] + many.normal(0, .3, len(a)) > .72
    kind = np.where(many.random(len(a)) < .05, 2, np.where(dry, 1, 0))
    rows = [np.stack([a, b, many.uniform(0, 6.28, len(a)), many.uniform(.55, 1.25, len(a)), kind], 1)[good]]
    for (x, y), (w, h), turn in FIELDS[1:]:
        p, q = np.meshgrid(np.arange(-w / 2 + .8, w / 2 - .6, .55), np.arange(-h / 2 + .8, h / 2 - .6, .78))
        p, q = p.ravel() + many.normal(0, .06, p.size), q.ravel() + many.normal(0, .05, q.size)
        c, s = math.cos(turn), math.sin(turn)
        rows.append(np.stack([x + p * c - q * s, y + p * s + q * c, many.uniform(0, 6.28, p.size), many.uniform(.8, 1.3, p.size), np.full(p.size, 3)], 1))
    tufts = np.concatenate(rows).astype("<f4")
    # Agrupados em quadras de 25 m por tipo, já no formato que o Godot manda para a placa de vídeo.
    key = (np.floor(tufts[:, 0] / 25) + 100) * 10000 + (np.floor(tufts[:, 1] / 25) + 100) * 10 + tufts[:, 4]
    tufts = tufts[np.argsort(key, kind="stable")]
    key = np.sort(key)
    cut = np.concatenate([[0], np.nonzero(np.diff(key))[0] + 1, [len(key)]])
    blocks = [[int(k // 10000 - 100), int(k // 10 % 1000 - 100), int(k % 10), int(e - b)] for k, b, e in zip(key[cut[:-1]], cut[:-1], cut[1:])]
    x, y, turn, big, _ = tufts.T
    row, col = ((y - CENTER[1] + SIZE / 2) / SIZE * PIXELS).astype(int), ((x - CENTER[0] + SIZE / 2) / SIZE * PIXELS).astype(int)
    tone, c, s, zero = .8 + .4 * many.random(len(x)), np.cos(turn) * big, np.sin(turn) * big, np.zeros(len(x))
    middle = (np.floor(np.stack([x, y]) / 25) + .5) * 25
    np.stack([c, zero, s, x - middle[0], zero, big, zero, height[row, col], -s, zero, c, -(y - middle[1]), tone, tone, tone * .95, zero + 1], 1).astype("<f4").tofile(OUT / "tufts_3d.bin")
    tufts.tofile(OUT / "tufts.bin")
    (OUT / "village.json").write_text(json.dumps(dict(tufts=blocks, size=SIZE, center=CENTER, items=items, walkers=walkers, paths=[[[round(float(c), 2) for c in q] for q in w[::3]] for w, _ in ways])))
    count = {}
    for item in items:
        count[item["m"]] = count.get(item["m"], 0) + 1
    print(count, "tufos:", len(tufts))


main()
