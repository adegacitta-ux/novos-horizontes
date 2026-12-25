#!/usr/bin/env python3
"""Modelos da vila: casas, objetos, árvores e pessoas. Grava models/*.glb.

Uso: python3 tools/models.py [nomes...]. As pessoas precisam do pacote bpy e reaproveitam tools/art do jogo.
"""
import sys
from pathlib import Path

from kit import *

ROOT = Path(__file__).resolve().parents[1]
STRAW = vec(1.0, 1.0, 1.0)


def thatch(m, length, half, eave, ridge, over=.45, layers=6, thick=.17):
    """Telhado de palha de duas águas, com a cumeeira em x: camadas de feixes com a ponta desigual."""
    rng = m.rng
    run = half + over
    drop = (ridge - eave) * run / half
    slope = math.hypot(run, drop)
    long = length + over * 1.5
    columns = int(long / .13)
    sag = lambda x: -.10 * (1 - (2 * x / long) ** 2) + .03 * math.sin(x * 2.3 + rng.phase)
    rng.phase = rng.uniform(0, 6)
    for side in (-1, 1):
        down, out, along = vec(0, side * run, -drop) / slope, vec(0, side * drop, run) / slope, vec(1, 0, 0)
        place = lambda x, s, lift: vec(x, 0, ridge + sag(x) * (1 - s / slope)) + down * s + out * lift
        for k in range(layers):
            top, bottom = slope * (k / layers) - .12, slope * ((k + 1) / layers)
            points, normals, uvs, tones, faces = [], [], [], [], []
            weather = rng.uniform(.88, 1.06)
            shift = rng.random()
            for i in range(columns + 1):
                x = -long / 2 + long * i / columns
                jag = rng.gauss(0, .045) + .05 * math.sin(x * 3 + k)
                puff = thick * rng.uniform(.8, 1.15)
                tone = weather * rng.uniform(.8, 1.15)
                n = unit(out + along * rng.gauss(0, .22))
                for s, lift, normal, shade in ((max(top, 0), .03, n, .72), ((top + bottom) / 2, puff * .72, n, 1), (bottom + jag, puff, unit(n + down * .35), 1.12), (bottom + jag - .03, -.03, unit(down - out * .3), .5)):
                    points.append(place(x, s, lift))
                    normals.append(normal)
                    uvs.append((x / 1.3 + shift, s / 1.3 + lift + shift))
                    tones.append(STRAW * tone * shade)
            for i in range(columns):
                for j in range(3):
                    a, b, c, d = i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + j + 1, i * 4 + j + 1
                    quad = (a, d, c, b) if side < 0 else (a, b, c, d)
                    faces += [quad[:3], (quad[0], quad[2], quad[3])]
            m.add("thatch", points, faces, uvs, tones, normals)
            # Fios soltos na ponta de cada camada e nas laterais.
            for _ in range(int(long * (16 if k == layers - 1 else 7))):
                x = rng.uniform(-long / 2, long / 2)
                a = place(x, bottom - .06, thick * rng.uniform(.3, 1.05))
                b = a + down * rng.uniform(.1, .26) + along * rng.gauss(0, .06) + out * rng.gauss(0, .04)
                m.add("thatch", [a - along * .012, a + along * .012, b], [(0, 1, 2) if side > 0 else (0, 2, 1)], [(x, 0), (x + .02, 0), (x, .2)], STRAW * rng.uniform(.7, 1.35))
            for end in (-1, 1):
                x = end * long / 2
                a, b = place(x, max(top, 0), .03), place(x, bottom, thick)
                c, d = place(x, bottom, -.05), place(x, max(top, 0), -.05)
                m.poly([a, b, c, d] if (side < 0) == (end > 0) else [d, c, b, a], "thatch", .62, 1.3, down)
                for _ in range(4):
                    p = place(x, rng.uniform(max(top, 0), bottom), rng.uniform(0, thick))
                    q = p + along * end * rng.uniform(.06, .2) + down * rng.uniform(.02, .16)
                    m.add("thatch", [p, p + down * .025, q], [(0, 1, 2)], [(0, 0), (.02, 0), (0, .2)], STRAW * rng.uniform(.7, 1.3))
    # Cumeeira: manta de palha presa por varas cruzadas.
    points, normals, uvs, tones, faces = [], [], [], [], []
    angles = [-1, -.6, -.2, .2, .6, 1]
    for i in range(columns + 1):
        x = -long / 2 - .06 + (long + .12) * i / columns
        for a in angles:
            y = a * .62 + rng.gauss(0, .015) * (abs(a) == 1)
            z = ridge + sag(x) + .27 - drop / run * abs(y) * (1 if abs(a) > .3 else .75)
            points.append(vec(x, y, z))
            normals.append(unit(vec(rng.gauss(0, .2), a * 1.2, .8)))
            uvs.append((x / 1.3, y / 1.3))
            tones.append(STRAW * rng.uniform(.78, 1.1) * (.9 if abs(a) == 1 else 1.05))
    for i in range(columns):
        for j in range(5):
            a, b, c, d = i * 6 + j, (i + 1) * 6 + j, (i + 1) * 6 + j + 1, i * 6 + j + 1
            faces += [(a, b, c), (a, c, d)]
    m.add("thatch", points, faces, uvs, tones, normals)
    height = lambda x, y: ridge + sag(x) + .30 - drop / run * abs(y)
    steps = max(2, round(long / .7))
    for side in (-1, 1):
        for y in (.2, .58):
            m.tube([vec(x, side * y, height(x, y)) for x in np.linspace(-long / 2, long / 2, 7)], .022, sides=5, tone=.9)
        for i in range(steps):
            x0, x1 = -long / 2 + long * i / steps, -long / 2 + long * (i + 1) / steps
            m.tube([vec(x0, side * .2, height(x0, .2)), vec(x1, side * .58, height(x1, .58))], .018, sides=5, tone=.95)
            m.tube([vec(x1, side * .2, height(x1, .2)), vec(x0, side * .58, height(x0, .58))], .018, sides=5, tone=.95)


def shingles(m, length, half, eave, ridge, over=.4, material="shingle"):
    run = half + over
    drop = (ridge - eave) * run / half
    slope = math.hypot(run, drop)
    x = length / 2 + over
    rows = round(slope / .3)
    for side in (-1, 1):
        down, out = vec(0, side * run, -drop) / slope, vec(0, side * drop, run) / slope
        for k in range(rows):
            a, b = slope * k / rows, slope * (k + 1) / rows + .03
            top, low = vec(0, 0, ridge) + down * a + out * .03, vec(0, 0, ridge) + down * b + out * .085
            wide = vec(x + m.rng.uniform(-.03, .03), 0, 0)
            quad = [top - wide, low - wide, low + wide, top + wide]
            edge = [low - wide, low - wide - out * .06, low + wide - out * .06, low + wide]
            tone = m.rng.uniform(.82, 1.15)
            shift = k % 10
            uv = [((-1 if i < 2 else 1) * x / 3 + k * .37, (shift + t) / 10) for i, t in enumerate((.02, .98, .98, .02))]
            for face, uvs, t in ((quad, uv, tone), (edge, [(0, 0), (0, .02), (2, .02), (2, 0)], tone * .5)):
                face = face if side < 0 else face[::-1]
                m.add(material, face, [(0, 1, 2), (0, 2, 3)], uvs if side < 0 else uvs[::-1], t)
        for end in (-1, 1):
            m.beam(vec(end * x, 0, ridge - .02), vec(end * x, side * run, ridge - drop - .02), .07, .2, tone=.8)
    m.beam(vec(-x - .05, 0, ridge + .08), vec(x + .05, 0, ridge + .08), .2, .14, tone=.85)


def walls(m, length, half, low, high, ridge, material="planks", tone=1.0):
    """Paredes de uma casa de duas águas, com as empenas até a cumeeira."""
    x, y = length / 2, half
    up = (0, 0, 1)
    m.poly([(-x, -y, low), (x, -y, low), (x, -y, high), (-x, -y, high)], material, tone, 2, up)
    m.poly([(x, y, low), (-x, y, low), (-x, y, high), (x, y, high)], material, tone, 2, up)
    for s in (1, -1):
        m.poly([(s * x, -y * s, low), (s * x, y * s, low), (s * x, y * s, high), (s * x, 0, ridge), (s * x, -y * s, high)], material, tone * .97, 2, up)


def frame(m, length, half, low, high, ridge, posts=4, tone=.72):
    x, y, d = length / 2, half, .16
    for side in (-1, 1):
        for i in range(posts + 1):
            px = -x + length * i / posts
            m.beam((px, side * y, low), (px, side * y, high), d, tone=tone * m.rng.uniform(.85, 1.15))
        for z in (low + .08, high - .08):
            m.beam((-x - .1, side * (y + .02), z), (x + .1, side * (y + .02), z), d, tone=tone)
        for i in (0, posts - 1):
            a, b = -x + length * i / posts, -x + length * (i + 1) / posts
            m.beam((a if i else b, side * (y + .015), low + .15), (b if i else a, side * (y + .015), high - .15), .11, tone=tone)
    for end in (-1, 1):
        px = end * (x + .02)
        for z in (low + .08, high - .06):
            m.beam((px, -y, z), (px, y, z), d, tone=tone)
        m.beam((px, 0, high), (px, 0, ridge - .1), d, tone=tone)
        m.beam((px, -y * .5, high), (px, -y * .5, (high + ridge) / 2), .11, tone=tone)
        m.beam((px, y * .5, high), (px, y * .5, (high + ridge) / 2), .11, tone=tone)
        for s in (-1, 1):
            m.beam((px, s * y, high), (px, 0, ridge), .15, tone=tone)


def window(m, x, y, z, yaw=0.0, wide=.75, tall=.8, lit=True):
    with m.at(x, y, z, yaw):
        m.box((0, -.01, 0), (wide, .04, tall), "glass_lit" if lit else "glass", tone=1)
        for s in (-1, 1):
            m.beam((s * wide / 2, -.05, -tall / 2 - .05), (s * wide / 2, -.05, tall / 2 + .05), .09, tone=.8)
            m.beam((-wide / 2 - .08, -.05, s * tall / 2), (wide / 2 + .08, -.05, s * tall / 2), .09, tone=.8)
            m.box((s * (wide / 2 + .27), -.05, 0), (.42, .05, tall + .05), "planks", tone=m.shutter, tile=1.2)
        m.beam((0, -.04, -tall / 2), (0, -.04, tall / 2), .045, tone=.7)
        m.beam((-wide / 2, -.04, 0), (wide / 2, -.04, 0), .045, tone=.7)


def door(m, x, y, z, yaw=0.0, tone=.8):
    with m.at(x, y, z, yaw):
        m.box((0, -.03, .98), (.95, .07, 1.95), "planks", tone=tone, tile=1.3)
        for s in (-1, 1):
            m.beam((s * .55, -.04, 0), (s * .55, -.04, 2.1), .15, tone=.65)
            m.box((0, -.075, .98 + s * .6), (.85, .03, .1), "wood", 0, tone=.6)
        m.beam((-.7, -.05, 2.08), (.7, -.05, 2.08), .17, tone=.65)
        m.box((.3, -.09, .95), (.05, .06, .12), "iron", tone=1)
        m.box((0, -.5, -.02), (1.4, .8, .16), "stone", tone=1.1, tile=1.6)


def chimney(m, x, y, top, wide=1.05, deep=.85):
    m.box((x, y, 1.1), (wide, deep, 2.2), "stone", tone=1, tile=1.7, wear=.05)
    m.box((x, y, 2.35), (wide * .85, deep * .85, .4), "stone", tone=.95, tile=1.7, wear=.05)
    m.box((x, y, (2.4 + top) / 2), (wide * .68, deep * .72, top - 2.4), "stone", tone=1, tile=1.7, wear=.05)
    m.box((x, y, top), (wide * .84, deep * .88, .16), "stone", tone=1.15, tile=1.7)
    m.box((x, y, top + .09), (wide * .45, deep * .45, .06), "iron", tone=.25)


def base(m, length, half, height=.4):
    m.box((0, 0, height / 2 - .15), (length + .22, half * 2 + .22, height + .3), "stone", tone=1, tile=1.8, wear=.04)


def barrel(m, x, y, z=0.0, size=1.0, water=False):
    with m.at(x, y, z, m.rng.uniform(0, 6)):
        r = .3 * size
        m.tube([(0, 0, 0), (0, 0, .22 * size), (0, 0, .45 * size), (0, 0, .68 * size), (0, 0, .9 * size)], [r * .84, r * .97, r, r * .97, r * .84], "planks", 14, m.rng.uniform(.95, 1.25), tile=.6)
        for h in (.14, .32, .6, .78):
            m.tube([(0, 0, h * size - .022), (0, 0, h * size + .022)], r * (1.03 if .2 < h < .7 else .95), "iron", 14, .8)
        if water:
            m.tube([(0, 0, .86 * size), (0, 0, .905 * size)], r * .74, "pool", 14, 1)


def crate(m, x, y, z=0.0, size=.6, yaw=0.0, fill=None):
    with m.at(x, y, z, yaw):
        m.box((0, 0, size * .4), (size, size, size * .78), "planks", 0, tile=1.1)
        for a in (-1, 1):
            for b in (-1, 1):
                m.beam((a * size / 2, b * size / 2, 0), (a * size / 2, b * size / 2, size * .82), .06, tone=.8)
        if fill is not None:
            for _ in range(16):
                p = vec(m.rng.uniform(-.38, .38) * size, m.rng.uniform(-.38, .38) * size, size * .82)
                m.tube([p - vec(0, 0, .05), p, p + vec(0, 0, .05)], [.03, .065, .03], "plain", 6, vec(*fill) * m.rng.uniform(.75, 1.2))


def logs(m, x, y, length=1.3, rows=4, yaw=0.0):
    with m.at(x, y, 0, yaw):
        for row in range(rows):
            for k in range(7 - row):
                cx, cz = (k - (6 - row) / 2) * .2, .1 + row * .172
                j = m.rng.uniform(-.05, .05)
                m.tube([(cx, -length / 2 + j, cz), (cx, length / 2 + j, cz)], .098, "bark", 8, cap=False)
                for end in (-1, 1):
                    m.box((cx, end * length / 2 + j, cz), (.135, .01, .135), "wood", 0, tone=1.9, tile=.6, wear=.03)


CLOTH = [(.50, .16, .11), (.62, .50, .30), (.17, .24, .33), (.70, .64, .52), (.32, .34, .16), (.55, .30, .12)]


def cloth(m, a, b, drop, color, sway=.08, parts=8):
    """Pano pendurado entre a e b, com dobras."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    side = unit(np.cross(b - a, (0, 0, 1)))
    points, uvs, normals, faces = [], [], [], []
    phase = m.rng.uniform(0, 6)
    for j in range(4):
        for i in range(parts + 1):
            t = i / parts
            wave = math.sin(t * 9 + phase) * sway * j / 3
            points.append(a + (b - a) * t - vec(0, 0, drop * j / 3 * (1 + .06 * math.sin(t * 5 + phase))) + side * wave)
            normals.append(unit(side - unit(b - a) * math.cos(t * 9 + phase) * .6 * j / 3))
            uvs.append((t, j / 3))
    for j in range(3):
        for i in range(parts):
            a0 = j * (parts + 1) + i
            faces += [(a0, a0 + parts + 1, a0 + parts + 2), (a0, a0 + parts + 2, a0 + 1)]
    m.add("cloth", points, faces, uvs, vec(*color), normals)


# Construções

def house_large(seed=1):
    """Casa de tábuas com corpo atravessado na frente, chaminé e janela no sótão."""
    m = Model(seed)
    m.shutter = vec(.55, .62, .70)
    L, H = 8.6, 2.7
    base(m, L, H)
    walls(m, L, H, .3, 2.75, 5.9)
    frame(m, L, H, .3, 2.75, 5.9)
    thatch(m, L, H, 2.75, 5.9)
    # Corpo da frente.
    with m.at(-1.7, -2.2, 0, math.pi / 2):
        base(m, 3.4, 1.55)
        walls(m, 3.4, 1.55, .3, 2.6, 4.7, "plaster", .95)
        frame(m, 3.4, 1.55, .3, 2.6, 4.7, 2)
        thatch(m, 3.4, 1.55, 2.6, 4.7, .38, 4)
    door(m, -1.7, -3.93, .32)
    window(m, -1.7, -3.93, 3.35, wide=.55, tall=.6)
    window(m, 1.2, -2.78, 1.65)
    window(m, 3.0, -2.78, 1.65)
    window(m, -4.36, 0, 1.65, -math.pi / 2)
    window(m, -4.36, 0, 4.0, -math.pi / 2, .6, .6)
    window(m, 2.2, 2.78, 1.65, math.pi)
    window(m, -1.8, 2.78, 1.65, math.pi)
    chimney(m, L / 2 + .42, .3, 7.1)
    return m


def house_medium(seed=2):
    """Casa de barro e madeira, com puxado lateral."""
    m = Model(seed)
    m.shutter = vec(.8, .5, .38)
    L, H = 6.8, 2.4
    base(m, L, H)
    walls(m, L, H, .3, 2.6, 5.3, "plaster")
    frame(m, L, H, .3, 2.6, 5.3)
    thatch(m, L, H, 2.6, 5.3, layers=5)
    door(m, .5, -2.45, .32, tone=.95)
    window(m, -1.9, -2.48, 1.6)
    window(m, 2.4, -2.48, 1.6, wide=.6)
    window(m, -3.46, 0, 1.6, -math.pi / 2)
    window(m, -3.46, 0, 3.8, -math.pi / 2, .5, .5)
    window(m, 0, 2.48, 1.6, math.pi)
    chimney(m, 1.9, 1.5, 6.2, .95, .8)
    # Puxado para lenha, na lateral direita.
    for y in (-1.6, 1.4):
        m.beam((5.0, y, 0), (5.0, y, 1.8), .14, tone=.8)
    m.beam((5.0, -1.8, 1.82), (5.0, 1.6, 1.82), .13, tone=.8)
    for k in range(9):
        y = -1.95 + k * .43
        m.beam((3.4, y, 2.5), (5.35, y, 1.8), .05, .42, "planks")
    logs(m, 4.25, .5, 1.3, 5)
    return m


def cabin(seed=3):
    """Cabana de troncos deitados."""
    m = Model(seed)
    m.shutter = vec(.9, .85, .75)
    L, H, r = 5.6, 2.1, .13
    base(m, L - .2, H - .1, .25)
    for k in range(10):
        z = .3 + k * r * 1.72
        for side in (-1, 1):
            j = m.rng.uniform(-.06, .06)
            m.tube([(-L / 2 - .25 + j, side * H, z), (L / 2 + .25 + j, side * H, z)], r, "bark", 9, m.rng.uniform(.95, 1.35))
            m.tube([(side * L / 2, -H - .25 + j, z + r * .86), (side * L / 2, H + .25 + j, z + r * .86)], r, "bark", 9, m.rng.uniform(.95, 1.35))
    top = .3 + 10 * r * 1.72
    for s in (1, -1):
        m.poly([(s * L / 2, -H * s, top), (s * L / 2, H * s, top), (s * L / 2, 0, 4.5)], "planks", .95)
    thatch(m, L, H, top, 4.55, layers=5)
    door(m, -.6, -H - .1, .28, tone=1)
    window(m, 1.4, -H - .1, 1.55, wide=.6, tall=.6)
    window(m, -L / 2 - .1, 0, 1.55, -math.pi / 2, .6, .6)
    chimney(m, L / 2 + .45, 0, 5.5, .95, .8)
    return m


def shed(seed=4):
    m = Model(seed)
    m.shutter = vec(.8, .8, .8)
    walls(m, 3, 1.3, .05, 1.75, 3.1, tone=1.05)
    for x in (-1.5, 1.5):
        for y in (-1.3, 1.3):
            m.beam((x, y, 0), (x, y, 1.8), .15, tone=.75)
    thatch(m, 3, 1.3, 1.75, 3.1, .32, 4, .14)
    door(m, 0, -1.33, .05, tone=.7)
    return m


def hall(seed=5):
    """Casa do conselho: dois andares, telhado de madeira, varanda e sino."""
    m = Model(seed)
    m.shutter = vec(.45, .55, .62)
    L, H = 12, 3.8
    base(m, L, H, .7)
    walls(m, L, H, .6, 3.5, 4.0, "planks", .95)
    frame(m, L, H, .6, 3.5, 3.6, 6)
    with m.at(0, 0, 0):
        walls(m, L + .5, H + .25, 3.5, 5.7, 9.6, "plaster")
        frame(m, L + .5, H + .25, 3.5, 5.7, 9.6, 6)
    shingles(m, L + .5, H + .25, 5.7, 9.6, .55)
    for x in (-4.1, -2.05, 2.05, 4.1):
        window(m, x, -3.86, 2.1)
        window(m, x, -4.12, 4.6)
        window(m, x, 3.86, 2.1, math.pi)
        window(m, x, 4.12, 4.6, math.pi)
    for s in (-1, 1):
        for y in (-1.9, 1.9):
            window(m, s * 6.06, y, 2.1, s * math.pi / 2)
            window(m, s * 6.32, y, 4.6, s * math.pi / 2)
        window(m, s * 6.32, 0, 7.2, s * math.pi / 2, .6, .7)
    door(m, 0, -3.86, .62)
    # Varanda da entrada.
    for x in (-1.5, 1.5):
        m.beam((x, -5.7, 0), (x, -5.7, 2.9), .2, tone=.75)
        m.beam((x, -5.7, 2.2), (x * .5, -5.7, 2.85), .11, tone=.75)
    with m.at(0, -4.7, 0, math.pi / 2):
        shingles(m, 2.0, 1.7, 2.9, 4.1, .25)
        m.poly([(-1.05, 1.7, 2.9), (-1.05, -1.7, 2.9), (-1.05, 0, 4.05)], "planks", .9)
    for k in range(4):
        m.box((0, -4.3 - k * .33, .52 - k * .16), (2.6, .4, .16), "stone", 0, tone=1.15, tile=1.6)
    # Torre do sino.
    m.box((-2.5, 0, 9.6), (1.9, 1.9, 1.6), "planks", tone=1.0, tile=2)
    for a in (-1, 1):
        for b in (-1, 1):
            m.beam((-2.5 + a * .82, b * .82, 10.3), (-2.5 + a * .82, b * .82, 11.9), .17, tone=.75)
    m.tube([(-2.5, 0, 11.6), (-2.5, 0, 11.45), (-2.5, 0, 11.1), (-2.5, 0, 10.95)], [.08, .22, .28, .4], "iron", 14, vec(2.2, 1.6, .8))
    tip = vec(-2.5, 0, 14.4)
    ring = [vec(-2.5 + a * 1.3, b * 1.3, 11.8) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i in range(4):
        m.poly([ring[i], ring[(i + 1) % 4], tip], "shingle", m.rng.uniform(.9, 1.1), 2.6)
    m.poly(ring[::-1], "planks", .5)
    chimney(m, 6.75, 1.0, 10.4, 1.2, 1.0)
    return m


# Objetos

def well(seed=6):
    m = Model(seed)
    for k in range(4):
        n = 12
        for i in range(n):
            a = math.tau * (i + k * .5) / n
            c, s = math.cos(a), math.sin(a)
            m.box((c * .85, s * .85, .11 + k * .22), (.3, .44, .21), "stone", turn=np.array([[c, -s, 0], [s, c, 0], [0, 0, 1.]]), tile=.9, wear=.03)
    m.tube([(0, 0, .5), (0, 0, .55)], .75, "pool", 16, 1)
    for s in (-1, 1):
        m.beam((s * .95, 0, 0), (s * .95, 0, 2.3), .15)
    m.tube([(-1.1, 0, 1.65), (1.2, 0, 1.65)], .09)
    m.tube([(0, 0, 1.6), (0, 0, 1.15)], .015, "plain", 4, vec(.7, .6, .42))
    m.tube([(0, 0, .85), (0, 0, 1.15)], [.13, .17], "planks", 10, 1.2, tile=.5)
    shingles(m, 2.0, .85, 2.15, 2.85, .2)
    return m


def fence(seed=7):
    """Trecho de 2 m: estacas e duas varas tortas, a partir da origem em x."""
    m = Model(seed)
    for x in (0, 1.0):
        lean = m.rng.gauss(0, .04)
        m.tube([(x, 0, -.2), (x + lean, m.rng.gauss(0, .03), m.rng.uniform(.95, 1.15))], [.065, .05], "bark", 7, 1.3)
    for z in (.38, .75):
        m.tube([(-.12, .05, z + m.rng.gauss(0, .03)), (1, .07, z + m.rng.gauss(0, .04)), (2.12, .05, z + m.rng.gauss(0, .03))], [.045, .04, .045], "bark", 6, 1.35)
    return m


def garden(seed=8, colors=((.5, .62, .24), (.42, .55, .2))):
    """Canteiro cercado de pedras, com três fileiras de verdura."""
    m = Model(seed)
    m.box((0, 0, .06), (3.6, 2.2, .26), "soil", 0, tone=1, tile=2, wear=.1)
    for i in range(26):
        t = i / 26 * 11.6
        x, y = (t - 1.8, -1.12) if t < 3.6 else (1.84, t - 3.6 - 1.1) if t < 5.8 else (1.8 - (t - 5.8), 1.12) if t < 9.4 else (-1.84, 1.1 - (t - 9.4))
        a = m.rng.uniform(0, 3)
        c, s = math.cos(a), math.sin(a)
        m.box((x, y, .1), (.36, .28, .28), "stone", turn=np.array([[c, -s, 0], [s, c, 0], [0, 0, 1.]]), tile=1, wear=.07)
    centers, rights, ups, normals, tones = [], [], [], [], []
    for row in (-.7, 0, .7):
        for k in range(11):
            p = vec(-1.55 + k * .31 + m.rng.gauss(0, .03), row + m.rng.gauss(0, .04), .3)
            size = m.rng.uniform(.17, .25)
            for j in range(4):
                a = m.rng.uniform(0, 6)
                out = unit(vec(math.cos(a), math.sin(a), 1.1))
                r = unit(np.cross(out, (0, 0, 1)))
                centers.append(p + out * .05)
                rights.append(r * size)
                ups.append(np.cross(out, r) * size)
                normals.append(unit(out + vec(0, 0, 1)))
                tones.append(vec(1, 1, 1) * m.rng.uniform(.8, 1.3) if row else vec(1.15, .9, .8) * m.rng.uniform(.8, 1.2))
    m.cards("crop", centers, rights, ups, normals, tones)
    return m


def clothesline(seed=9):
    m = Model(seed)
    for x in (-1.9, 1.9):
        m.tube([(x, 0, -.2), (x, 0, 1.95)], .05, "bark", 7, 1.3)
        m.beam((x, -.35, 1.85), (x, .35, 1.85), .06)
    m.tube([(-1.9, 0, 1.86), (0, 0, 1.74), (1.9, 0, 1.86)], .012, "plain", 4, vec(.75, .7, .6))
    x = -1.6
    while x < 1.45:
        w = m.rng.uniform(.35, .65)
        cloth(m, (x, 0, 1.78), (x + w, 0, 1.77), m.rng.uniform(.55, 1.05), m.rng.choice(CLOTH))
        x += w + m.rng.uniform(.06, .2)
    return m


def stall(color, seed):
    """Banca com toldo listrado e caixas de comida."""
    m = Model(seed)
    for x in (-1.5, 1.5):
        for y, z in ((-1, 2.05), (1, 2.5)):
            m.beam((x, y, 0), (x, y, z), .1)
    for i in range(10):
        x0, x1 = -1.75 + i * .35, -1.4 + i * .35
        ys = np.linspace(-1.35, 1.15, 6)
        z = lambda y, x: 2.05 + (y + 1) * .225 - .1 * math.sin((y + 1.35) / 2.5 * math.pi) + .02 * math.sin(x * 4)
        points = [p for y in ys for p in ((x0, y, z(y, x0)), (x1, y, z(y, x1)))]
        faces = [f for j in range(5) for f in ((2 * j, 2 * j + 1, 2 * j + 3), (2 * j, 2 * j + 3, 2 * j + 2))]
        tone = vec(*color) if i % 2 else vec(.8, .72, .56)
        m.add("cloth", points, faces, [(p[0], p[1]) for p in points], tone, [(0, -.25, .97)] * len(points))
        m.add("cloth", [(x0, -1.35, z(-1.35, x0)), (x1, -1.35, z(-1.35, x1)), ((x0 + x1) / 2, -1.37, z(-1.35, x0) - .3)], [(0, 2, 1)], [(0, 0), (1, 0), (.5, 1)], tone * .9)
    m.box((0, -.55, .82), (3.0, .8, .07), "planks", 0, tile=1.4)
    m.box((0, -.55, .4), (2.8, .6, .76), "planks", tone=.8, tile=1.4)
    for k, fill in enumerate(((.62, .12, .07), (.75, .45, .1), (.35, .5, .14), (.7, .6, .35))):
        crate(m, -1.05 + k * .7, -.55, .86, .42, m.rng.gauss(0, .1), fill)
    barrel(m, 1.1, .5)
    crate(m, -.8, .55, 0, .6, .2)
    return m


def cart(seed=12):
    m = Model(seed)
    m.box((0, 0, .78), (2.2, 1.1, .08), "planks", 0, tile=1.5)
    for s in (-1, 1):
        m.box((0, s * .55, 1.0), (2.2, .06, .4), "planks", 0, tile=1.2)
        ring = [vec(-.2 + math.cos(a) * .52, s * .72, .55 + math.sin(a) * .52) for a in np.linspace(0, math.tau, 19)]
        m.tube(ring, .05, "wood", 6, 1.1, cap=False)
        for a in np.linspace(0, math.pi, 5)[:-1]:
            d = vec(math.cos(a), 0, math.sin(a)) * .5
            m.beam(vec(-.2, s * .72, .55) - d, vec(-.2, s * .72, .55) + d, .05)
        m.tube([(1.0, s * .45, .75), (2.7, s * .4, .45)], .045)
    m.tube([(-.2, -.8, .55), (-.2, .8, .55)], .06)
    for k in range(260):
        a, r = m.rng.uniform(0, 6.28), math.sqrt(m.rng.random())
        p = vec(math.cos(a) * r * .95, math.sin(a) * r * .48, .85 + (1 - r * r) * .6)
        q = p + unit(vec(m.rng.gauss(0, 1), m.rng.gauss(0, 1), m.rng.gauss(0, .35))) * .32
        side = vec(.018, .012, .012)
        m.add("thatch", [p - side, p + side, q], [(0, 1, 2)], [(0, 0), (.03, 0), (0, .3)], STRAW * m.rng.uniform(.8, 1.4), [(0, 0, 1)] * 3)
    m.tube([(0, 0, .8), (0, 0, 1.15), (0, 0, 1.38)], [.72, .5, .05], "thatch", 12, 1.05)
    return m


def props(seed=13):
    """Canto de trabalho: tonéis, caixas, balde e bancada."""
    m = Model(seed)
    barrel(m, 0, 0)
    barrel(m, .68, .12, size=.92, water=True)
    crate(m, -.85, .1, 0, .62, .3)
    crate(m, -.78, .12, .52, .42, .9, (.5, .42, .2))
    m.tube([(1.3, -.35, 0), (1.3, -.35, .28)], [.15, .2], "planks", 10, 1.2, tile=.5)
    m.tube([(1.3, -.35, .24), (1.3, -.35, .26)], .16, "pool", 10, 1)
    m.tube([(-.2, -.55, .06), (.9, -.75, .06)], .035)
    return m


def woodpile(seed=14):
    m = Model(seed)
    logs(m, 0, 0, 1.3, 5)
    m.tube([(1.3, .2, -.02), (1.3, .2, .42)], [.27, .23], "bark", 12, 1.2)
    m.box((1.3, .2, .43), (.32, .32, .02), "wood", 0, tone=1.9, wear=.1)
    m.tube([(1.3, .2, .55), (1.75, .05, .85)], .02, tone=1.3)
    m.box((1.29, .2, .53), (.16, .04, .2), "iron", tone=1.4)
    for _ in range(9):
        a = m.rng.uniform(0, 3)
        p = vec(m.rng.uniform(.8, 1.9), m.rng.uniform(-.8, -.1), .05)
        m.beam(p, p + vec(math.cos(a), math.sin(a), 0) * .35, .1, .07, tone=1.6)
    return m


def dock(seed=15):
    """Trapiche de 9 m, da margem para dentro d'água (+y), com barco."""
    m = Model(seed)
    for k in range(30):
        m.box((m.rng.gauss(0, .03), k * .31, .55), (2.0, .28, .07), "wood", 0, tone=m.rng.uniform(.9, 1.5))
    for y in (.6, 3.4, 6.2, 8.8):
        for s in (-1, 1):
            m.tube([(s * .95, y, -2.6), (s * .95, y, 1.15)], .1, "bark", 8, 1.2)
    with m.at(2.3, 5.4, .0, .12):
        sections = []
        for t in np.linspace(-1, 1, 11):
            w, lift = .75 * (1 - abs(t) ** 2.6) + .02, .35 * abs(t) ** 2.5
            sections.append([vec(s * w * c, t * 2.2, lift + z) for s, c, z in ((-1, 1, .55), (-1, .75, .1), (0, 0, -.1), (1, .75, .1), (1, 1, .55))])
        for i in range(10):
            for j in range(4):
                q = [sections[i][j], sections[i + 1][j], sections[i + 1][j + 1], sections[i][j + 1]]
                m.poly(q, "planks", 1.1, 1.2, (0, 1, 0))
        for y in (-1, .2, 1.2):
            m.box((0, y, .4), (1.25, .22, .05), "wood", 0, tone=1.4)
    return m


def scaffold(seed=16):
    """Casa em obra: esqueleto de madeira com andaime."""
    m = Model(seed)
    L, H = 6.4, 2.4
    base(m, L, H)
    frame(m, L, H, .3, 2.6, 5.2, tone=1.35)
    m.poly([(-L / 2, -H, .3), (0, -H, .3), (0, -H, 1.7), (-L / 2, -H, 1.9)], "planks", 1.35)
    m.beam((-L / 2, 0, 5.2), (L / 2, 0, 5.2), .16, tone=1.3)
    for k in range(7):
        x = -L / 2 + L * k / 6
        for s in (-1, 1):
            m.beam((x, s * (H + .4), 2.2), (x, 0, 5.2), .11, tone=1.35)
    for x in (-3.4, 0, 3.4):
        m.tube([(x, -3.6, -.1), (x, -3.6, 4.2)], .055, "bark", 7, 1.5)
        m.tube([(x, -3.6, 2.0), (x, -2.4, 2.0)], .045, "bark", 6, 1.5)
    m.box((0, -3.1, 2.08), (7.2, .8, .06), "planks", 0, tone=1.4, tile=1.4)
    m.tube([(1.2, -4.6, 0), (1.2, -3.5, 2.9)], .04, tone=1.5)
    m.tube([(1.7, -4.6, 0), (1.7, -3.5, 2.9)], .04, tone=1.5)
    for k in range(8):
        t = (k + .7) / 8.4
        m.tube([(1.15, -4.6 + 1.1 * t, 2.9 * t), (1.75, -4.6 + 1.1 * t, 2.9 * t)], .025, tone=1.5)
    for k in range(6):
        m.box((-2.6 + .03 * k, -5.2, .06 + k * .09), (3.2, 1.0, .07), "planks", 0, tone=1.4, tile=1.4)
    return m


def rocks(seed=17):
    m = Model(seed)
    for k in range(5):
        r = m.rng.uniform(.25, .8)
        c = vec(m.rng.gauss(0, .8), m.rng.gauss(0, .7), r * .3)
        shape = [m.rng.uniform(.75, 1.2) for _ in range(40)]
        points = [c + r * shape[i * 8 + j] * vec(math.cos(w) * math.sin(p), math.sin(w) * math.sin(p), math.cos(p) * .8)
                  for i, p in enumerate(np.linspace(.12, 2.6, 5)) for j, w in enumerate(np.linspace(0, math.tau, 9)[:-1])]
        faces = [f for i in range(4) for j in range(8) for f in ((i * 8 + j, i * 8 + 8 + j, i * 8 + 8 + (j + 1) % 8), (i * 8 + j, i * 8 + 8 + (j + 1) % 8, i * 8 + (j + 1) % 8))]
        faces += [(0, j, j + 1) for j in range(1, 7)]
        m.add("stone_raw", points, faces, [(p[0] / 1.5 + p[2], p[1] / 1.5 + p[2]) for p in points], m.rng.uniform(.8, 1.1))
    return m


# Plantas

def crown(m, blobs, count, size, material, warm=0.0):
    """Copa: tufos sobre bolhas, escuros por dentro e embaixo, com a luz seguindo a forma da copa."""
    rng = np.random.default_rng(m.rng.randrange(1 << 30))
    centers = np.array([b[:3] for b in blobs], float)
    radii = np.array([b[3] for b in blobs], float)
    middle, low, high = centers.mean(0), (centers[:, 2] - radii).min(), (centers[:, 2] + radii).max()
    pick = rng.choice(len(blobs), count, p=radii ** 2 / (radii ** 2).sum())
    out = rng.standard_normal((count, 3))
    out /= np.linalg.norm(out, axis=1, keepdims=True)
    depth = rng.uniform(.62, 1.0, count)
    p = centers[pick] + out * (radii[pick] * depth)[:, None] * [1, 1, .85]
    whole = p - middle
    whole /= np.linalg.norm(whole, axis=1, keepdims=True)
    normal = out * .55 + whole * .6 + [0, 0, .25]
    normal /= np.linalg.norm(normal, axis=1, keepdims=True)
    face = normal + rng.standard_normal((count, 3)) * .7
    face /= np.linalg.norm(face, axis=1, keepdims=True)
    right = np.cross(face, rng.standard_normal((count, 3)))
    right /= np.linalg.norm(right, axis=1, keepdims=True)
    up = np.cross(face, right)
    s = (size * rng.uniform(.75, 1.25, count))[:, None]
    tone = (.45 + .55 * (depth - .62) / .38) * (.62 + .38 * (p[:, 2] - low) / (high - low)) * rng.uniform(.8, 1.2, count) * 1.15
    tint = np.stack([1 + warm + rng.normal(0, .07, count), np.ones(count), .92 + rng.normal(0, .06, count)], 1)
    m.cards(material, p, right * s, up * s, normal, tone[:, None] * tint)


def broadleaf(seed, height, spread, material, warm=0.0, count=560):
    m = Model(seed)
    rng = m.rng
    fork = height * .36
    m.tube([(0, 0, -.3), (0, 0, .25), (.05, .03, fork * .6), (0, .05, fork)], [.34, .22, .17, .15], "bark", 9, 1)
    blobs = []
    for k in range(8):
        a, ring = k * 2.4 + rng.uniform(-.5, .5), rng.uniform(.8, 1.15) if k < 5 else .4
        z = height * (.55 + .07 * (k % 3) if k < 5 else .74 + .05 * (k - 5))
        c = vec(math.cos(a) * spread * ring * .62, math.sin(a) * spread * ring * .62, z)
        blobs.append((*c, spread * rng.uniform(.36, .6)))
        m.tube([(0, .05, fork * .9), c * vec(.5, .5, 0) + vec(0, 0, (fork + z) / 2), c], [.11, .07, .025], "bark", 5, .9, cap=False)
    crown(m, blobs, count, spread * .27, material, warm)
    return m


def birch(seed=33):
    m = Model(seed)
    m.tube([(0, 0, -.3), (.05, 0, 2.5), (-.03, .05, 7)], [.14, .1, .03], "plain", 8, vec(.42, .39, .33))
    for k in range(9):
        z = 1.2 + k * .55
        m.tube([(.03, 0, z), (.03, 0, z + .06)], .125 - k * .006, "plain", 8, vec(.12, .1, .09), cap=False)
    blobs = [(math.cos(k * 2.1) * .75, math.sin(k * 2.1) * .75, 3.6 + k * .55, .95 - k * .07) for k in range(8)]
    crown(m, blobs, 300, .5, "leaves_b", -.03)
    return m


def conifer(seed, height, reach, tint=(1, 1, 1)):
    m = Model(seed)
    rng = m.rng
    m.tube([(0, 0, -.3), (0, 0, height * .5), (0, 0, height * .97)], [.24, .14, .02], "bark", 8, .9)
    whorls = int(height * 2.5)
    points, normals, uvs, tones, faces = [], [], [], [], []
    for i in range(whorls):
        t = i / (whorls - 1)
        z = height * (.13 + .85 * t)
        long = reach * (1 - t) ** .85 * rng.uniform(.88, 1.1) + .28
        n = 9 if t < .6 else 7 if t < .88 else 5
        for k in range(n):
            a = math.tau * (k + rng.uniform(-.25, .25)) / n + i * 1.1
            out, side = vec(math.cos(a), math.sin(a), 0), vec(-math.sin(a), math.cos(a), 0)
            l = long * rng.uniform(.8, 1.12)
            tone = rng.uniform(.75, 1.15) * (.7 + .3 * t)
            b = len(points)
            wide = l * .36 + .08
            # Três trechos: sobe um pouco, desce e levanta a ponta.
            for u, h in ((0, .10), (.4, .05), (.75, -.14), (1.0, -.24)):
                for s in (-1, 1):
                    points.append(vec(0, 0, z + l * h * (1.35 - t)) + out * l * u + side * wide * s - vec(0, 0, .16 * wide))
                    normals.append(unit(out * (.35 + .6 * u) + vec(0, 0, .75) + side * s * .3))
                    uvs.append(((s + 1) / 2, 1 - u))
                    tones.append(vec(*tint) * tone * (.38 + .85 * u))
            faces += [f for j in range(3) for f in ((b + 2 * j, b + 2 * j + 2, b + 2 * j + 3), (b + 2 * j, b + 2 * j + 3, b + 2 * j + 1))]
    m.add("needles", points, faces, uvs, tones, normals)
    return m


def shrub(seed, material, size, berries=None):
    m = Model(seed)
    blobs = [(math.cos(k * 2.4) * size * .5, math.sin(k * 2.4) * size * .5, size * m.rng.uniform(.3, .6), size * m.rng.uniform(.4, .55)) for k in range(5)]
    crown(m, blobs, 95, size * .3, material)
    if berries:
        for _ in range(26):
            b = m.rng.choice(blobs)
            d = unit(vec(m.rng.gauss(0, 1), m.rng.gauss(0, 1), abs(m.rng.gauss(0, 1))))
            p = vec(*b[:3]) + d * b[3] * 1.05
            m.tube([p - vec(0, 0, .035), p, p + vec(0, 0, .035)], [.02, .045, .02], "plain", 5, vec(*berries))
    return m


def tuft(material, wide, tall, cards=3):
    m = Model(1)
    angles = [math.pi * k / cards for k in range(cards)]
    m.cards(material, [(0, 0, tall / 2)] * cards, [vec(math.cos(a), math.sin(a), 0) * wide / 2 for a in angles], [(0, 0, tall / 2)] * cards,
            [(0, 0, 1)] * cards, [(1, 1, 1)] * cards)
    return m


def bank(low, high, seed):
    """Tufo alto da beira d'água e dos campos: folhas em leque."""
    m = tuft("grass_a", low, high, 4)
    return m


# Gestos de perto: o objeto nasce no ponto exato da mão, com a mão já no lugar certo.
GESTURES = {
    "drink": dict(tool="cup", aim=(-.55, 0, 1), hands=((.13, .03, .90), (.03, -.15, .47)), lean=-.03),
    "eat": dict(tool="bread", aim=(1, 0, .2), hands=((.13, .04, .87), (.17, -.06, .66))),
    "carry": dict(tool="log", aim=(1, 0, .06), hands=((.12, .11, .90), (-.02, -.15, .48)), feet=((.17, .05, .0), (-.18, -.05, .05)), lean=.05),
}


def _cup(hand, aim):
    from blender_kit import material, tube
    clay = material("#8a4f33", .2, 9)
    base = hand + aim.cross((0, 1, 0)).normalized() * -.02
    tube([base - aim * .035, base + aim * .04], [.024, .032], clay, 14)
    tube([base + aim * .036, base + aim * .041], .027, material("#24404a", 0, 1), 14)


def _bread(hand, aim):
    from blender_kit import ball, material
    ball(hand + aim * .015, .042, material("#a8743c", .2, 9), (.9, 1.5, .8), .15, 4)


def _log(hand, aim):
    from mathutils import Vector
    from blender_kit import material, tube
    # O tronco apoia no ombro direito, e a mão o segura por baixo.
    middle = Vector((.02, .125, .885))
    tube([middle - aim * .42, middle + aim * .42], [.052, .048], material("#6b563f", .35, 9), 12)
    for end in (-1, 1):
        tube([middle + aim * .421 * end, middle + aim * .424 * end], .043, material("#c2a274", .2, 9), 12)


HELD = {"cup": _cup, "bread": _bread, "log": _log}


def person(number, pose):
    """Pessoa do jogo, com a mesma forma de tools/art/render_people.py, juntada em uma malha só."""
    sys.path.insert(0, str(ROOT.parents[1] / "tools" / "art"))
    import bpy
    import render_people as people
    from blender_kit import linear, reset
    reset(1)
    held = people.tool
    if isinstance(pose, str):
        people.tool = lambda kind, hand, aim: HELD[kind](hand, aim)
    people.body(people.LOOKS[number], people.pose(**GESTURES[pose]) if isinstance(pose, str) else people.POSES[pose], coat=False)
    people.tool = held
    graph = bpy.context.evaluated_depsgraph_get()
    m = Model(number)
    for thing in [o for o in bpy.context.scene.objects if o.type == "MESH"]:
        if len(thing.data.vertices) > 100:
            thing.modifiers.new("d", "DECIMATE").ratio = .22
        bpy.context.view_layer.update()
        graph.update()
        data = thing.evaluated_get(graph).to_mesh()
        data.calc_loop_triangles()
        matrix = np.array(thing.matrix_world)
        points = np.array([v.co for v in data.vertices]) @ matrix[:3, :3].T + matrix[:3, 3]
        normals = np.array([v.normal for v in data.vertices]) @ matrix[:3, :3].T
        faces = np.array([t.vertices for t in data.loop_triangles])[:, ::-1]
        # O corpo foi feito olhando para +x com o y espelhado; aqui ele olha para -y, como as portas.
        turn = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1.]]) @ np.diag([1, -1, 1.])
        color = np.array(linear(thing.data.materials[0].name[:7])) * 1.25
        points, normals = points @ turn.T * 1.75, normals @ turn.T
        m.add("plain", points, faces, points[:, [0, 2]] * 2, color, normals)
    # O pé mais baixo encosta no chão também no meio do passo.
    low = min(piece[0][:, 2].min() for piece in m.parts["plain"])
    for piece in m.parts["plain"]:
        piece[0][:, 2] -= low + .015
    return m


MODELS = {
    "house_large": house_large, "house_medium": house_medium, "cabin": cabin, "shed": shed, "hall": hall, "scaffold": scaffold, "well": well,
    "fence": fence, "garden": garden, "clothesline": clothesline, "stall_red": lambda: stall((.42, .09, .06), 10), "stall_green": lambda: stall((.16, .27, .17), 11),
    "cart": cart, "props": props, "woodpile": woodpile, "dock": dock, "rocks": rocks,
    "oak_a": lambda: broadleaf(21, 8.2, 3.1, "leaves_a"), "oak_b": lambda: broadleaf(22, 6.6, 2.7, "leaves_a", .12), "oak_c": lambda: broadleaf(23, 7.2, 2.5, "leaves_b"),
    "birch": birch, "pine_a": lambda: conifer(24, 10.5, 2.5), "pine_b": lambda: conifer(25, 8, 2.2, (.85, 1, .95)), "pine_c": lambda: conifer(26, 5.2, 1.6, (1.15, 1.08, .8)),
    "bush_a": lambda: shrub(27, "leaves_bush", 1.0), "bush_b": lambda: shrub(28, "leaves_a", 1.3), "bush_c": lambda: shrub(29, "leaves_b", .9, (.5, .07, .04)),
    "grass_a": lambda: tuft("grass_a", .85, .5), "grass_b": lambda: tuft("grass_b", .95, .65), "flowers": lambda: tuft("flowers", .7, .6), "crop": lambda: tuft("crop", .8, .75),
    **{f"person_{n}_{p}": (lambda n=n, p=p: person(n, p)) for n in range(6) for p in (0, 1, 2)},
    "person_6_7": lambda: person(6, 7), "person_7_7": lambda: person(7, 7), "person_1_drink": lambda: person(1, "drink"), "person_0_eat": lambda: person(0, "eat"), "person_4_carry": lambda: person(4, "carry"),
    "person_8_5": lambda: person(8, 5),
}

if __name__ == "__main__":
    (ROOT / "models").mkdir(exist_ok=True)
    for name in sys.argv[1:] or MODELS:
        model = MODELS[name]()
        write_glb(model, ROOT / "models" / f"{name}.glb")
        print(name, model.triangles())
