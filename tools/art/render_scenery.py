#!/usr/bin/env python3
"""Desenha a mata, as rochas, as construções e o estoque em 3D e grava os PNGs de assets/sprites.

Uso: python3 tools/art/render_scenery.py [nomes...]. Precisa do pacote bpy (Blender).
"""
import sys
from pathlib import Path

# Blender's embedded Python does not reliably add the script directory to
# sys.path when invoked with --python from the repository root.
sys.path.insert(0, str(Path(__file__).resolve().parent))

from blender_kit import *
from mathutils import Matrix

import landscape


def cards(points, mat, rng, size, tones):
    """Folhas: um losango por ponto, com direção própria."""
    vertices, faces, colors = [], [], []
    for (p, out), tone in zip(points, tones):
        n = (out + Vector([rng.gauss(0, .5) for _ in range(3)])).normalized()
        a = n.orthogonal().normalized()
        a.rotate(__import__("mathutils").Quaternion(n, rng.uniform(0, math.tau)))
        b = n.cross(a)
        s = size * rng.uniform(.7, 1.3)
        k = len(vertices)
        vertices += [p - a * s, p - b * s * .55, p + a * s, p + b * s * .55]
        faces.append((k, k + 1, k + 2, k + 3))
        colors += [tone] * 4
    return mesh(vertices, faces, mat, colors)


def bark(color="#5d4a39"):
    return material(color, .35, 9, bump=.7, stretch=(4, 4, .8))


def pine(seed, color, width=.42, height=1.72):
    rng = random.Random(seed)
    tube([(0, 0, 0), (.01, 0, .5), (0, .01, height * .97)], [.055, .042, .006], bark())
    needles = material(color, .3, 5, bump=0, use_tone=True)
    vertices, faces, tones = [], [], []
    whorls = 30
    for i in range(whorls):
        t = i / (whorls - 1)
        z = .3 + (height - .36) * t
        reach = width * (1 - t) ** .82 * rng.uniform(.82, 1.12) + .03
        for k in range(15 if t < .7 else 9):
            if rng.random() < .1:
                continue
            w = math.tau * (k + rng.uniform(-.3, .3)) / (15 if t < .7 else 9) + i * .7
            long = reach * rng.uniform(.72, 1.12)
            out = Vector((math.cos(w), math.sin(w), 0))
            side = Vector((-out.y, out.x, 0))
            steps = 15
            for j in range(steps):
                u = (j + rng.random()) / steps
                p = out * long * u + Vector((0, 0, z + .05 * u - (.12 * (1 - t) + .04) * u * u))
                for s in (-1, 1):
                    n = rng.uniform(.055, .095) * (1.15 - .6 * u)
                    tip = p + (out * .8 + side * s * .8 + Vector((0, 0, rng.uniform(-.5, .1)))).normalized() * n
                    q = p + out * .034
                    a = len(vertices)
                    vertices += [p, q, tip]
                    faces.append((a, a + 1, a + 2))
                    # As pontas novas são mais claras; perto do tronco fica escuro.
                    v = (.42 + .75 * u) * rng.uniform(.8, 1.2)
                    tones += [(v, v, v)] * 3
    mesh(vertices, faces, needles, tones)


def oak(seed, color, count=9500, blobs=None, trunk=True, size=.032):
    rng = random.Random(seed)
    blobs = blobs or [((-.27, -.1, .98), .27), ((.27, .08, 1.0), .27), ((0, -.02, 1.32), .29), ((-.13, .16, 1.2), .25), ((.14, -.2, 1.16), .26),
                      ((.05, .24, .92), .22), ((-.12, -.28, .93), .22)]
    if trunk:
        wood = bark("#66523f")
        tube([(0, 0, -.01), (.0, .0, .12), (.02, .01, .42), (-.01, 0, .75)], [.105, .068, .055, .04], wood)
        for c, r in blobs:
            c = Vector(c)
            tube([(.01, 0, .42), c * .5 + Vector((0, 0, .32)), c], [.034, .024, .008], wood)
    points, tones = [], []
    middle = sum((Vector(c) for c, _ in blobs), Vector()) / len(blobs)
    for _ in range(count):
        c, r = rng.choice(blobs)
        out = Vector([rng.gauss(0, 1) for _ in range(3)]).normalized()
        d = rng.uniform(.55, 1.08)
        gap = noise.noise(out * 2.2 + Vector(c) * 5)
        if gap < -.22:
            continue
        p = Vector(c) + out * r * d * Vector((1, 1, .82)).length / 1.62
        points.append((p, (out + (p - middle).normalized() + Vector((0, 0, .5))).normalized()))
        v = (.45 + .55 * (d - .5) / .55) * rng.uniform(.75, 1.25)
        warm = rng.uniform(.9, 1.12)
        tones.append((v * warm, v, v * .92))
    cards(points, material(color, .25, 4, bump=0, use_tone=True), rng, size, tones)


def bare_oak():
    rng = random.Random(5)
    wood = bark("#584a3d")

    def branch(start, way, long, thick, level):
        middle = start + way * long * .5 + Vector([rng.uniform(-.03, .03) for _ in range(3)])
        end = start + way * long
        tube([start, middle, end], [thick, thick * .8, thick * .55], wood, 7)
        if level:
            for _ in range(3 if level > 1 else 4):
                turn = (way + Vector([rng.gauss(0, .55) for _ in range(3)]) + Vector((0, 0, .15))).normalized()
                branch(start.lerp(end, rng.uniform(.6, 1)), turn, long * rng.uniform(.6, .8), thick * .5, level - 1)

    tube([(0, 0, -.01), (0, 0, .12), (.02, .01, .45)], [.105, .068, .055], wood)
    for k in range(4):
        a = math.tau * k / 4 + .5
        branch(Vector((.02, .01, .42)), Vector((math.cos(a) * .6, math.sin(a) * .6, .85)).normalized(), .42, .042, 3)


def bush(color="#66783f"):
    oak(4, color, 3600, [((-.17, -.1, .13), .15), ((.17, .1, .13), .15), ((0, 0, .2), .19), ((-.08, .12, .14), .14), ((.1, -.12, .15), .14)], False, .026)


def wind_tree(seed):
    """Árvore baixa da praia, deitada para o lado contrário ao do mar, com a copa penteada pelo vento."""
    rng = random.Random(seed)
    wood = bark("#75675a")
    lean = lambda t: Vector((.30, .30, 0)) * t ** 1.4 + Vector((.03 * math.sin(t * 6), -.03 * math.sin(t * 6), .62 * t ** .8))
    tube([lean(t) for t in (0, .2, .45, .7, 1)], [.05, .036, .03, .024, .014], wood)
    blobs = []
    for along, reach, side, rise, size in ((.6, -.06, .04, .02, .13), (.8, .06, -.12, .06, .16), (.85, .1, .12, .1, .17), (1, .2, 0, .1, .17), (1, .38, -.07, .05, .13), (1, .4, .09, .02, .12), (1, .55, 0, 0, .08)):
        c = lean(along) + Vector((.7071, .7071, 0)) * reach + Vector((.7071, -.7071, 0)) * (side + rng.uniform(-.04, .04)) + Vector((0, 0, rise))
        blobs.append((tuple(c), size))
        tube([lean(along * .8), c], [.014, .005], wood, 6)
    oak(seed, "#6a7444", 4600, blobs, False, .024)


def stump():
    tube([(0, 0, -.01), (0, 0, .05), (.005, 0, .15)], [.12, .085, .078], bark(), 14)
    tube([(.005, 0, .148), (.005, 0, .156)], .07, material("#b79a6e", .3, 14, stretch=(1, 1, 1)), 14)


STONE = dict(vary=.32, scale=7, bump=.6)


def rock(center, radius, squash, seed, color="#7d7972", moss="#5a6238"):
    """Bloco lascado: corta uma esfera por planos aleatórios e depois quebra a superfície."""
    rng = random.Random(seed)
    thing = ball(center, 1, material(color, **STONE, top=moss), detail=5)
    planes = [(Vector([rng.gauss(0, 1) for _ in range(3)]).normalized(), rng.uniform(.55, .86)) for _ in range(15)]
    for v in thing.data.vertices:
        p = v.co.normalized()
        for n, d in planes:
            over = p.dot(n) - d
            if over > 0:
                p -= n * over
        p *= 1 + .07 * noise.noise(p * 4 + Vector((seed, 0, 0))) + .03 * noise.noise(p * 11)
        v.co = Vector([p[i] * squash[i] * radius for i in range(3)])
    thing.data.polygons.foreach_set("use_smooth", [False] * len(thing.data.polygons))
    return thing


def rock_large():
    rock((-.1, .02, .28), .46, (.85, .8, 1.35), 3)
    rock((.25, .02, .2), .36, (.9, 1, 1.1), 8)
    rock((.22, -.32, .08), .25, (1, .9, .75), 5)
    rock((-.33, -.25, .05), .2, (1, 1, .7), 11)


def rock_small():
    rock((-.08, 0, .13), .3, (1, .9, .95), 21)
    rock((.2, .06, .07), .2, (1, 1, .85), 22)
    rock((.05, -.25, .03), .12, (1, 1, .8), 23)


TRIMS = ["#8f733c", "#4c5f6e", "#7a463b", "#5d4f61", "#54644f", "#8a5d42"]


def cloth(grid, mat, thick=.008):
    """Pano a partir de uma grade de pontos."""
    rows, cols = len(grid), len(grid[0])
    thing = mesh([p for row in grid for p in row],
                 [(r * cols + c, r * cols + c + 1, (r + 1) * cols + c + 1, (r + 1) * cols + c) for r in range(rows - 1) for c in range(cols - 1)],
                 mat, smooth=True)
    solid = thing.modifiers.new("s", "SOLIDIFY")
    solid.thickness = thick
    return thing


def bundle(at, mat, rope):
    """Lona dobrada e amarrada."""
    x, y, z = at
    for i in range(4):
        ball((x, y, z + .03 + i * .034), .16 - i * .008, mat, (1.15, .72, .17), .12, i + 3)
    tube([(x - .05, y - .14, z), (x - .05, y - .1, z + .16), (x - .05, y + .1, z + .16), (x - .05, y + .14, z)], .008, rope, 6)


def tent(index, stage=3):
    """
    Lona de vela sobre uma cumeeira de galhos, presa por cordas; a entrada olha para a direita.
    Etapas 0 a 2 são a obra: estacas e material no chão, armação e um dos lados coberto. A etapa -1 é só o chão limpo e as estacas.
    """
    rng = random.Random(index)
    canvas = material("#b0a182", .16, 4, bump=.3)
    wood, rope = material("#5f4933", .3, 10), material("#8d7c5c", .2, 20)
    length, half, top = .43, .4, .86
    sag = lambda u: .055 * math.sin(math.pi * u)
    if stage < 3:
        ball((0, 0, -.01), .5, material("#6d5b42", .3, 9, bump=.5), (1, .95, .05), .3, 7)
    if stage == -1:
        for x in (-.4, .4):
            for side in (-1, 1):
                tube([(x * 1.15, side * .46, -.01), (x * 1.18, side * .48, .13)], .014, wood, 6)
        # Pedras e mato arrancados, amontoados na beira.
        for i, (x, y, r) in enumerate(((-.34, .42, .05), (-.25, .47, .035), (-.4, .34, .03))):
            rock((x, y, .01), r, (1, 1, .7), 90 + i, "#77726a", None)
        return
    if stage == 0:
        for i, (x, y) in enumerate(((.0, .06), (.03, .14), (-.03, .22), (.02, -.02))):
            tube([(x - .4, y, .03), (x + .4, y + .03, .03 + .012 * i)], [.018, .013], wood)
        for x in (-.4, .4):
            for side in (-1, 1):
                tube([(x * 1.15, side * .46, -.01), (x * 1.18, side * .48, .13)], .014, wood, 6)
    if stage < 2:
        bundle((.12, -.3, 0), canvas, rope)
    if stage == 0:
        return
    for side in (-1, 1) if stage == 3 else (1,) if stage == 2 else ():
        grid = []
        for i in range(15):
            u = i / 14
            x = -length + 2 * length * u
            row = []
            for j in range(13):
                v = j / 12
                z = (top - sag(u)) * (1 - v) + .015
                y = side * (half * v + .0)
                # A lona cede entre as estacas e enruga perto do chão.
                dip = .045 * math.sin(math.pi * v) * (.6 + .4 * math.sin(math.pi * u))
                fold = .013 * v * math.sin(u * 19 + index * 2 + side) + .012 * noise.noise(Vector((x * 5, v * 4, index * 3 + side)))
                row.append(Vector((x * (1 + .05 * v), y - side * (dip - fold), z - dip * .4)))
            grid.append(row)
        cloth(grid, canvas)
    # Fundo fechado e abas da entrada, uma delas presa para o lado.
    if stage > 1:
        back = [[Vector((-length + .01, y * v, (top - .01) * (1 - v) + .01)) for y in (-half, 0, half)] for v in (0, .5, 1)]
        cloth(back, canvas)
    for side, open_at in ((-1, .1), (1, .78)) if stage == 3 else ():
        grid = []
        for i in range(9):
            v = i / 8
            edge = half * v * side
            row = []
            for j in range(7):
                w = j / 6
                y = edge + (edge * open_at * -1 + edge * 0) * w if side == 1 else edge * (1 - w * (1 - open_at * 0))
                y = edge * (1 - w * (.94 if side == -1 else .34))
                row.append(Vector((length * 1.0 + .012 * math.sin(w * 9 + index) + .02 * v, y, top * (1 - v) + .015)))
            grid.append(row)
        cloth(grid, canvas)
    if stage == 3:
        mesh([(length - .12, -half * .78, .01), (length - .12, half * .78, .01), (length - .12, 0, top * .78)], [(0, 1, 2)], material("#17120d", 0, 1, bump=0))
    # Cumeeira, forquilhas e estacas.
    tube([(-length - .1, 0, top + .01), (0, 0, top - .035), (length + .12, 0, top + .015)], .017, wood)
    for x in (-length - .015, length + .035):
        tube([(x, -.13, -.01), (x, .035, top + .09)], [.02, .013], wood)
        tube([(x + .01, .13, -.01), (x + .01, -.035, top + .09)], [.02, .013], wood)
    for x in (-.4, .4):
        for side in (-1, 1):
            tube([(x * 1.08, side * .02, top), (x * 1.15, side * .54, .02)], .005, rope, 5)
            tube([(x * 1.15, side * .54, -.01), (x * 1.18, side * .56, .06)], .012, wood, 6)
    if stage < 3:
        return
    # Remendos e um pano com a cor de quem mora ali.
    trim = material(TRIMS[index], .3, 8, bump=.3)
    grid = []
    for i in range(9):
        u = -.36 + .72 * i / 8 * .42
        row = []
        for j in range(8):
            v = j / 7 * .36
            row.append(Vector((u, -(half * v) + .045 * math.sin(math.pi * v) * .9 - .017, (top - sag((u + length) / (2 * length))) * (1 - v) + .024 - .018 * math.sin(math.pi * v) + (.015 * math.sin(i * 1.4) if j == 7 else 0))))
        grid.append(row)
    cloth(grid, trim, .008)


HOME = dict(k=.46, side=.44)
SIDES = ("back", "front")


def home_walls(wall, top, part, k=HOME["k"], side=HOME["side"]):
    """As quatro paredes de uma moradia, com o vão da porta à direita. Na obra, `part` separa o que fica atrás e na frente da barraca."""
    runs = {"back": [((-k, side), (k, side)), ((-k, -side), (-k, side))], "front": [((-k, -side), (k, -side)), ((k, -side), (k, -.13)), ((k, .13), (k, side))]}
    for name in SIDES if part is None else (part,):
        for start, end in runs[name]:
            wall(start, end, top)


def home_frame(wall, ridge, beam, k=HOME["k"], side=HOME["side"]):
    """Cumeeira e caibros, antes das telhas."""
    for y in (-side, side):
        box((0, y, wall), (2 * k + .1, .055, .05), beam)
    box((0, 0, ridge), (2 * k + .14, .05, .05), beam)
    for i in range(5):
        x = -k - .02 + (2 * k + .04) * i / 4
        for s in (-1, 1):
            foot, head = Vector((x, s * (side + .07), wall - .07)), Vector((x, 0, ridge + .025))
            box((foot + head) / 2, ((head - foot).length, .035, .04), beam, tilt=head - foot)


def cabin(index, stage=3, part=None):
    """
    Cabana de toras deitadas, encaixadas nos cantos, com telhado de tábuas e um pano na porta com a cor de quem mora ali.
    Etapas 0 a 2 são a obra, que cresce em volta da barraca: cantos e material, paredes a meia altura, paredes inteiras e caibros.
    """
    rng = random.Random(60 + index)
    logs = [material(c, .35, 7, bump=.6, stretch=(1, 5, 5)) for c in ("#74603f", "#67543a", "#7e6846", "#5e4c36")]
    beam, clay = material("#4d3d2d", .3, 8, bump=.5), material("#6f6250", .3, 14, bump=.5)
    k, side, high, ridge, thick = HOME["k"], HOME["side"], .73, 1.14, .036

    def wall(start, end, top):
        a, b = Vector((*start, 0)), Vector((*end, 0))
        along = (b - a).normalized()
        level = .035 if abs(along.y) < .5 else .035 + thick
        a, b = a - along * (.05 if abs(start[1]) > .2 else 0), b + along * (.05 if abs(end[1]) > .2 else 0)
        while level < top:
            off = along.cross(Vector((0, 0, 1))) * rng.uniform(-.004, .004)
            tube([a + off + Vector((0, 0, level)), b - off + Vector((0, 0, level + rng.uniform(-.004, .004)))], thick * rng.uniform(.94, 1.06), rng.choice(logs), 9)
            level += thick * 1.95
        middle = (Vector((*start, 0)) + Vector((*end, 0))) / 2
        box((middle.x, middle.y, top / 2), ((b - a).length - .1, .035, top - .02), clay, math.atan2(along.y, along.x))

    if stage < 3 and part != "front":
        ball((0, 0, -.012), .62, material("#6d5b42", .3, 9, bump=.5), (1, .95, .04), .3, 7)
    if stage == 0:
        for name, x, y in (("back", -k, side), ("back", k, side), ("back", -k, -side), ("front", k, -side)):
            if part in (None, name):
                tube([(x, y, -.01), (x, y, .3)], .024, beam, 8)
        home_walls(wall, .1, part)
        if part != "back":
            for i in range(5):
                tube([(-.4 + rng.uniform(-.03, .03), -side - .12 - (i % 3) * .075, .035 + (i // 3) * .06), (.3, -side - .12 - (i % 3) * .075 + rng.uniform(-.02, .02), .035 + (i // 3) * .06)], .034, logs[i % 4], 9)
        return
    home_walls(wall, .4 if stage == 1 else high, part)
    if stage < 3:
        if stage == 2 and part != "back":
            home_frame(high, ridge, beam)
        return
    # Empenas, porta com pano, janelinha e telhado de tábuas compridas.
    pale = [material(c, .3, 7, bump=.5, stretch=(6, 6, .7)) for c in ("#7d6547", "#6d573e", "#866d4e")]
    gable = lambda t: (ridge - high - .02) * (1 - abs(2 * t - 1))
    for x in (-k, k):
        plank_wall((x, -side, 0), (x, side, 0), high - .02, high, rng, pale, gable, n=10)
        box((x, 0, high), (.06, 2 * side + .08, .05), beam)
    home_door(index, high, beam, None)
    box((-.05, -side - .038, .45), (.17, .02, .15), material("#17120d", 0, 1, bump=0))
    for z in (.37, .53):
        box((-.05, -side - .05, z), (.23, .03, .026), beam)
    for x in (-.15, .05):
        box((x, -side - .05, .45), (.026, .03, .17), beam)
    box((-.05, -side - .048, .45), (.018, .02, .15), beam)
    boards = [material(c, .35, 7, bump=.6, stretch=(6, 1, 1)) for c in ("#6e6253", "#5f5447", "#786b59", "#574d42")]
    slope = Vector((0, side + .1, -(ridge - high) * (side + .1) / side))
    for s in (-1, 1):
        lean = Vector((0, s * slope.y, slope.z))
        for i in range(13):
            x = -k - .06 + (2 * k + .12) * (i + .5) / 13
            reach = 1 + rng.uniform(-.03, .05)
            box(Vector((x, 0, ridge + .05 + (i % 2) * .014)) + lean * reach / 2, (slope.length * reach, .086, .018), rng.choice(boards), tilt=lean)
        # Uma vara amarrada por cima segura as tábuas no vento.
        at = lean * .66 + Vector((0, 0, ridge + .09))
        tube([(-k - .08, at.y, at.z), (0, at.y, at.z + .008), (k + .08, at.y, at.z)], .017, beam, 7)
    tube([(-k - .09, 0, ridge + .085), (k + .09, 0, ridge + .08)], .03, logs[1], 9)


def home_door(index, high, beam, planks):
    """Porta na parede da direita: um pano na cabana, folha de madeira pintada na casa."""
    k = HOME["k"]
    trim = material(TRIMS[index], .3, 8, bump=.3)
    box((k + .012, 0, (high - .06) / 2), (.05, .27, high - .06), material("#17120d", 0, 1, bump=0))
    for y in (-.145, .145):
        box((k + .035, y, (high - .04) / 2), (.05, .04, high - .04), beam)
    box((k + .04, 0, high - .05), (.06, .36, .045), beam)
    if planks is None:
        cloth([[Vector((k + .048 + .012 * math.sin(j * 1.7 + index) * (i / 6), -.115 + (.18 - .02 * i / 6) * j / 9, high - .075 - (high - .13) * i / 6)) for j in range(10)] for i in range(7)], trim)
        return
    for i in range(4):
        box((k + .045, -.09 + i * .06, (high - .08) / 2 + .01), (.025, .056, high - .1), trim)
    for z in (.12, high - .18):
        box((k + .062, 0, z), (.014, .23, .035), beam)
    ball((k + .07, .08, .27), .014, material("#2d2b29", .1, 5, .5))


def dwelling_works(form, stage, part=None):
    """
    A obra da casa em volta da barraca ou da cabana: alicerce, paredes a meia altura, paredes inteiras e caibros.
    `part` separa o que fica atrás e na frente de quem ainda mora ali. A casa de ofício sobe como a simples; o telheiro é aberto no fim.
    """
    f = FORMS[form]
    rng = random.Random(80)
    wood = [material(c, .35, 6, bump=.6, stretch=(6, 6, .7)) for c in ("#84704f", "#786446", "#8f7a58", "#6d5b41")]
    beam = material("#46382a", .3, 8, bump=.5)
    k, side, low, high, ridge = f["k"], f["y1"], f["low"], f["high"], f["rz"]
    floor = FLOOR if form == "family" else high
    tones = ("#7d7972", "#746f67", "#86817a", "#6b6862")

    def wall(start, end, top):
        long = math.dist(start, end)
        n, levels = max(2, round(long / .115)), max(1, round(min(top, low) / .085))
        for r in range(levels):
            for i in range(n + r % 2):
                c = Vector((*start, 0)).lerp(Vector((*end, 0)), min(max((i + (0 if r % 2 else .5)) / n, .03), .97))
                rock((c.x, c.y, .035 + r * .082), .078, (1, 1, .74), rng.randrange(200), rng.choice(tones), None if r else "#5a6238")
        if top > low:
            plank_wall((*start, 0), (*end, 0), low - .02, top, rng, wood, n=max(3, round(long / .1)), uneven=.012 if stage != 1 else .05)
            box(((start[0] + end[0]) / 2, (start[1] + end[1]) / 2, low), (long + .1, .075, .045), beam, math.atan2(end[1] - start[1], end[0] - start[0]))

    if part != "front":
        ball((0, 0, -.012), .62, material("#6d5b42", .3, 9, bump=.5), (1, .95, .04), .3, 7)
    for name, x, y in (("back", -k, side), ("back", k, side), ("back", -k, -side), ("front", k, -side)):
        if stage and part in (None, name):
            tall = high if stage == 2 else floor
            box((x, y, tall / 2 + .02), (.07, .07, tall), beam)
    home_walls(wall, (.09, .46, floor)[stage], part, k, side)
    if part == "back":
        return
    if stage == 0:
        for i in range(4):
            box((-.2 + rng.uniform(-.03, .03), -side - .13 - (i % 2) * .1, .03 + (i // 2) * .035), (.62, .09, .03), wood[i], rng.uniform(-.05, .05))
        for i in range(5):
            rock((.28 + (i % 3) * .1, -side - .13 - (i // 3) * .09, .04), .062, (1, 1, .8), 40 + i, tones[i % 4], None)
    if stage == 2:
        home_frame(high, ridge, beam, k, side)


# Três formas de casa e três telhados: `low` é a pedra, `high` a parede, `rz` a cumeeira, `left` e `right` os beirais.
FORMS = {
    "simple": dict(k=.44, y0=-.41, y1=.41, low=.18, high=.74, ry=0, rz=1.19, left=(-.51, .63), right=(.51, .63), door=0),
    "family": dict(k=.46, y0=-.44, y1=.44, low=.26, high=1.12, ry=0, rz=1.56, left=(-.53, 1.05), right=(.53, 1.05), door=0),
    "craft": dict(k=.46, y0=-.10, y1=.44, low=.26, high=.76, ry=.17, rz=1.25, left=(-.54, .6), right=(.54, .67), door=.17),
}
ROOFS = ("thatch", "board", "shingle")


# Altura do vão da porta: cabe uma pessoa em pé, com folga.
DOOR = .665

# Piso do andar de cima da casa de família.
FLOOR = .75


def dwelling(form, roof, parts=("walls", "roof")):
    """Partes: paredes, telhado, `patch` (remendo do último conserto) e `trim` (o que é pintado, em branco: o jogo dá a cor de quem mora ali)."""
    f = FORMS[form]
    if "walls" in parts:
        dwelling_walls(form, f)
    if "roof" in parts:
        dwelling_roof(form, f, roof)
    if "patch" in parts:
        dwelling_patch(form, f, roof)
    if "trim" in parts:
        dwelling_trim(form, f, material("#ffffff", .3, 8, bump=.3))


def dwelling_layer(form, roof, part):
    """Só uma camada, recortada pelo que a casa tem na frente dela, para o 2D pôr por cima do desenho da casa."""
    dwelling(form, roof)
    for thing in list(bpy.data.objects):
        if thing.type not in ("CAMERA", "LIGHT"):
            thing.is_holdout = True
    dwelling(form, roof, (part,))


def dwelling_top(f, y):
    """Altura do forro do telhado em cada ponto da empena."""
    (ey, ez) = f["left"] if y < f["ry"] else f["right"]
    t = (y - f["ry"]) / (ey - f["ry"])
    return f["rz"] + (ez - f["rz"]) * t


def dwelling_walls(form, f):
    rng = random.Random({"simple": 90, "family": 91, "craft": 92}[form])
    wood = [material(c, .35, 6, bump=.6, stretch=(6, 6, .7)) for c in ("#84704f", "#786446", "#8f7a58", "#6d5b41")]
    beam, dark = material("#46382a", .3, 8, bump=.5), material("#17120d", 0, 1, bump=0)
    lime = material("#93866c", .18, 9, bump=.3)
    tones = ("#7d7972", "#746f67", "#86817a", "#6b6862")
    k, y0, y1, low, high, door = (f[n] for n in ("k", "y0", "y1", "low", "high", "door"))

    def stones(start, end, top):
        a, b = Vector((*start, 0)), Vector((*end, 0))
        n, levels = max(2, round((b - a).length / .115)), max(1, round(top / .085))
        for r in range(levels):
            for i in range(n + r % 2):
                c = a.lerp(b, min(max((i + (0 if r % 2 else .5)) / n, .03), .97))
                rock((c.x, c.y, .035 + r * .082), .078, (1, 1, .74), rng.randrange(200), rng.choice(tones), None if r else "#5a6238")

    floor = FLOOR if form == "family" else None
    for start, end in (((-k, y0), (k, y0)), ((-k, y0), (-k, y1)), ((-k, y1), (k, y1)), ((k, y0), (k, door - .14)), ((k, door + .14), (k, y1))):
        long = math.dist(start, end)
        turn = math.atan2(end[1] - start[1], end[0] - start[0])
        middle = ((start[0] + end[0]) / 2, (start[1] + end[1]) / 2)
        stones(start, end, low)
        top = (floor or high) if start[0] != end[0] or form != "craft" else high
        wall_top = dwelling_top(f, y0) - .03 if form == "craft" and start[1] == end[1] == y0 else top
        plank_wall((*start, 0), (*end, 0), low - .02, wall_top, rng, wood, n=max(3, round(long / .1)))
        box((*middle, low), (long + .08, .075, .045), beam, turn)
    for x in (-k, k):
        for y in (y0, y1):
            box((x, y, high / 2 + .02), (.07, .07, high), beam)
    # Empenas, com a altura do telhado em cada tábua.
    for x in (-k, k):
        base = high - .02
        if form == "family":
            continue
        a, b = y0, y1
        plank_wall((x, a, 0), (x, b, 0), base, base, rng, wood, lambda t: max(.02, dwelling_top(f, a + (b - a) * t) - base - .05), n=10, uneven=.004)
        box((x, (a + b) / 2, high), (.07, b - a + .06, .05), beam)
    if form == "family":
        # Andar de cima em barro caiado, com a madeira à vista.
        box((0, 0, (floor + high) / 2), (2 * k + .03, y1 - y0 + .03, high - floor), lime)
        for x in (-k, k):
            for i in range(9):
                y = y0 + (y1 - y0) * (i + .5) / 9
                box((x, y, (high - .02 + dwelling_top(f, y) - .04) / 2), (.05, (y1 - y0) / 9 + .003, max(.02, dwelling_top(f, y) - .04 - high + .02)), lime, soft=.001)
        for z in (floor, high):
            box((0, y0 - .02, z), (2 * k + .12, .05, .05), beam)
            box((0, y1 + .02, z), (2 * k + .12, .05, .05), beam)
            for x in (-k - .02, k + .02):
                box((x, 0, z), (.05, y1 - y0 + .1, .05), beam)
        for x in (-.44, -.22, .02, .24, .44):
            box((x, y0 - .02, (floor + high) / 2), (.04, .035, high - floor), beam)
        for a, b in ((-.44, -.22), (.44, .24)):
            box(((a + b) / 2, y0 - .02, (floor + high) / 2), (.33, .03, .035), beam, tilt=(b - a, 0, high - floor))
        for x in (k + .025,):
            for y in (-.44, -.2, .2, .44):
                box((x, y, (floor + high) / 2), (.035, .04, high - floor), beam)
            box((x, 0, (high + f["rz"]) / 2 - .05), (.035, .04, f["rz"] - high - .1), beam)
            for s in (-1, 1):
                box((x, s * .25, high + .13), (.035, .035, .4), beam, tilt=None).rotation_euler = (s * .75, 0, 0)
    # Vão, batentes e verga da porta.
    head = DOOR
    box((k + .012, door, head / 2), (.05, .27, head), dark)
    for y in (door - .145, door + .145):
        box((k + .035, y, head / 2 + .01), (.05, .04, head + .02), beam)
    box((k + .04, door, head + .01), (.06, .36, .045), beam)
    box((k + .05, door, .02), (.07, .32, .045), material("#77736c", .3, 10, bump=.6))

    def window(x, z, w, h):
        glass = material("#1c1a18", .1, 4, .35, bump=0)
        box((x, y0 - .03, z), (w, .02, h), glass)
        for dx, dw, dz, dh in ((0, .018, 0, h), (0, w, 0, .016), (0, w + .07, -h / 2 - .01, .03), (0, w + .05, h / 2 + .01, .03)):
            box((x + dx, y0 - .046, z + dz), (dw, .03, dh), beam)

    if form == "simple":
        window(-.04, .47, .16, .16)
    elif form == "family":
        window(-.02, .5, .19, .17)
        window(-.1, .92, .13, .15)
        window(.13, .92, .13, .15)
        box((k + .03, 0, .95), (.02, .15, .17), material("#1c1a18", .1, 4, .35, bump=0))
        for z in (.86, 1.04):
            box((k + .045, 0, z), (.03, .21, .028), beam)
        for y in (-.085, 0, .085):
            box((k + .045, y, .95), (.03, .02, .17), beam)
        # Cobertura da porta, sobre mãos-francesas.
        for y in (-.17, .17):
            tube([(k + .02, y, .6), (k + .17, y, .7)], .014, beam, 6)
        for i in range(6):
            box((k + .11, -.2 + i * .08, .755), (.24, .075, .018), rng.choice(wood), tilt=(1, 0, -.42))
    else:
        # Telheiro de trabalho: esteios, bancada, lenha e ferramentas na parede.
        for x in (-.42, 0, .42):
            tube([(x, -.47, 0), (x, -.47, .64)], [.03, .025], beam, 8)
        box((0, -.47, .625), (.98, .05, .045), beam)
        for x in (-.42, .42):
            tube([(x, -.47, .47), (x + (.13 if x < 0 else -.13), -.47, .61)], .014, beam, 6)
        ball((0, -.3, -.012), .4, material("#6d5b42", .3, 9, bump=.5), (1.1, .5, .05), .2, 7)
        for x in (.02, .34):
            for y in (-.34, -.2):
                tube([(x, y, 0), (x, y, .2)], .018, beam, 7)
        for i in range(3):
            box((.18, -.34 + i * .06, .215), (.46, .056, .026), wood[i])
        box((.12, -.3, .245), (.16, .05, .03), wood[2], .4)
        cuts = [material(c, .3, 9, bump=.5) for c in ("#7a6243", "#6b5439", "#8c7350")]
        for r in range(3):
            for i in range(4 - r):
                y = -.37 + i * .064 + r * .032
                tube([(-.38, y, .035 + r * .055), (-.13, y + rng.uniform(-.006, .006), .035 + r * .055)], .031, cuts[(i + r) % 3], 9)
        steel, handle = material("#6d6f70", .2, 9, .5), material("#8a6b45", .3, 8, bump=.3)
        for x, h in ((.06, .2), (.18, .24), (.3, .18)):
            tube([(x, y0 - .055, .36), (x, y0 - .055, .36 + h)], .009, handle, 6)
            box((x + .02, y0 - .06, .36 + h - .01), (.07, .02, .04), steel)
        window(-.24, .53, .16, .16)
    # Chaminé de pedra.
    cx, cy = -.26, .13 if form != "craft" else .3
    base, tip = dwelling_top(f, cy) - .08, f["rz"] + (.2 if form != "simple" else .13)
    wide = .13 if form != "simple" else .105
    box((cx, cy, (base + tip) / 2), (wide, wide, tip - base), material("#4a4540", .3, 12, bump=.6))
    for r in range(max(2, round((tip - base) / .075))):
        for i in range(4):
            a = math.pi / 4 + i * math.pi / 2 + (r % 2) * .5
            rock((cx + wide * .54 * math.cos(a), cy + wide * .54 * math.sin(a), base + .03 + r * .075), wide / 2, (1, 1, .72), rng.randrange(200), rng.choice(tones), None)
    box((cx, cy, tip + .012), (.09, .09, .02), material("#15110e", 0, 1, bump=0))


def dwelling_slopes(f):
    for (ey, ez) in (f["left"], f["right"]):
        yield Vector((0, f["ry"], f["rz"] + .045)), Vector((0, ey - f["ry"], ez - f["rz"])), 1 if ey > f["ry"] else -1


def dwelling_roof(form, f, roof):
    rng = random.Random(70 + ROOFS.index(roof))
    beam = material("#46382a", .3, 8, bump=.5)
    reach = f["k"] + .08
    for top, down, s in dwelling_slopes(f):
        long, angle = down.length, s * math.atan2(down.z, abs(down.y))
        lift = Vector((0, -down.z * s, abs(down.y))).normalized()
        # Forro: fecha qualquer fresta entre as peças.
        under = box(top + down * .5 - lift * .03, (2 * reach - .04, long, .016), beam)
        under.rotation_euler = (angle, 0, 0)
        if roof == "shingle":
            tones = [material(c, .3, 7, bump=.5, stretch=(1, 5, 1), top=t) for c, t in
                     (("#5a4a40", None), ("#69564a", None), ("#4d4038", None), ("#625045", None), ("#574b3d", "#5c6440"))]
            rows = round(long / .083)
            for r in range(rows):
                for c in range(13):
                    p = top + down * ((r + .5) / rows) + Vector(((c + .5 + (r % 2) * .5 - .25) / 13 * 2 * (reach - .01) - reach + .01 + rng.uniform(-.006, .006), 0, 0))
                    piece = box(p, (2 * reach / 13 * .96 + rng.uniform(-.004, .004), long / rows * 1.5, .016), rng.choice(tones), soft=.004)
                    piece.rotation_euler = (angle + s * .07 + rng.uniform(-.02, .02), 0, rng.uniform(-.03, .03))
        elif roof == "board":
            tones = [material(c, .35, 7, bump=.6, stretch=(1, 6, 6)) for c in ("#716a5d", "#645d51", "#7a7264", "#5a544a")]
            for i in range(13):
                x = -reach + 2 * reach * (i + .5) / 13
                share = 1 + rng.uniform(-.03, .04)
                box(top + Vector((x, 0, 0)) + down * share / 2 + lift * ((i % 2) * .014), (long * share, .088, .018), rng.choice(tones), tilt=down)
            for t in (.3, .74):
                at = top + down * t + lift * .035
                tube([(-reach - .02, at.y, at.z), (0, at.y, at.z + .006), (reach + .02, at.y, at.z)], .015, beam, 6)
        else:
            tones = [material(c, .35, 22, bump=.9, stretch=(9, 1, 1)) for c in ("#74694b", "#6b6044", "#7b7053", "#635a42")]
            rows = max(5, round(long / .11))
            for r in range(rows):
                for c in range(11):
                    p = top + down * ((r + .55) / rows) + lift * .012 + Vector((-reach - .01 + (2 * reach + .02) * (c + .5 + (r % 2) * .3 - .15) / 11, 0, 0))
                    piece = box(p, (2 * reach / 11 * 1.14, long / rows * 1.75, .05), rng.choice(tones), soft=.012)
                    piece.rotation_euler = (angle + s * .1 + rng.uniform(-.03, .03), 0, rng.uniform(-.07, .07))
    y, z = f["ry"], f["rz"]
    if roof == "thatch":
        straw = [material(c, .35, 22, bump=.9, stretch=(9, 1, 1)) for c in ("#6b6044", "#74694b")]
        for i in range(9):
            x = -reach - .01 + (2 * reach + .02) * (i + .5) / 9
            tube([(x - .07, y, z + .075), (x + .07, y, z + .075 + rng.uniform(-.006, .008))], [(.075, .045), (.07, .042)], straw[i % 2], 8)
        for i in range(5):
            x = -reach + .1 + (2 * reach - .2) * i / 4
            for s in (-1, 1):
                tube([(x - s * .04, y - .13, z - .0), (x + s * .02, y + .05, z + .15)], .009, beam, 5)
                tube([(x + s * .04, y + .13, z - .0), (x - s * .02, y - .05, z + .15)], .009, beam, 5)
    elif roof == "board":
        tube([(-reach - .02, y, z + .075), (reach + .02, y, z + .07)], .03, material("#67543a", .35, 7, bump=.6, stretch=(1, 5, 5)), 9)
    else:
        tube([(-reach - .01, y, z + .068), (0, y, z + .06), (reach + .01, y, z + .068)], .028, beam)


def dwelling_patch(form, f, roof):
    """Remendo do último conserto: madeira nova, mais clara."""
    rng = random.Random(5)
    fresh = [material(c, .3, 7, bump=.5, stretch=(1, 6, 6)) for c in ("#7d6848", "#715c3e", "#857050")]
    for top, down, s in dwelling_slopes(f):
        lift = Vector((0, -down.z * s, abs(down.y))).normalized()
        for x, t in ((.1, .5), (.185, .52), (.27, .49)) if s < 0 else ((-.1, .35), (-.02, .37)):
            box(top + Vector((x, 0, 0)) + down * t + lift * (.05 if roof == "thatch" else .03), (.21 + rng.uniform(-.02, .02), .08, .016), rng.choice(fresh), tilt=down)


def dwelling_trim(form, f, trim):
    """O que é pintado: porta e folhas de janela, na cor de quem mora ali."""
    beam = material("#46382a", .3, 8, bump=.5)
    k, y0, door = f["k"], f["y0"], f["door"]
    head = DOOR
    for i in range(4):
        box((k + .045, door - .09 + i * .06, head / 2 + .005), (.025, .056, head - .03), trim)
    pairs = {"simple": ((-.04, .47, .16, .16, (-1,)),), "family": ((-.02, .5, .19, .17, (-1, 1)), (-.1, .92, .13, .15, (-1,)), (.13, .92, .13, .15, (1,))), "craft": ()}[form]
    for x, z, w, h, sides in pairs:
        for s in sides:
            wide = .1 if w > .14 else .07
            box((x + s * (w / 2 + wide / 2 + .015), y0 - .045, z), (wide, .022, h + .01), trim)
    if form == "family":
        for s in (-1, 1):
            box((k + .045, s * .155, .95), (.022, .085, .17), trim)


def trade_sign():
    """Placa de duas tábuas, com moldura e pregos, virada para +x; o desenho do ofício é pintado pelo jogo."""
    wood, frame, iron = material("#8a6a45", .3, 14, bump=.35), material("#4b3827", .3, 12, bump=.3), material("#3a3632", .2, 20)
    for z in (-.049, .049):
        box((0, 0, z), (.018, .23, .094), wood)
    for side in (-1, 1):
        box((.004, side * .115, 0), (.026, .02, .212), frame)
        box((.004, 0, side * .098), (.026, .25, .02), frame)
        for z in (-.098, .098):
            ball((.019, side * .115, z), .006, iron)


def plank_wall(start, end, z0, z1, rng, wood, tilt_gable=None, n=9, uneven=.012):
    """Tábuas verticais de tons e alturas um pouco diferentes."""
    start, end = Vector(start), Vector(end)
    along = end - start
    for i in range(n):
        c = start + along * ((i + .5) / n)
        top = z1 + (tilt_gable(((i + .5) / n)) if tilt_gable else 0) + rng.uniform(-uneven, uneven / 2)
        w = along.length / n
        box((c.x, c.y, (z0 + top) / 2), (w * .93, .035 + rng.uniform(0, .012), top - z0), rng.choice(wood), math.atan2(along.y, along.x))


def storehouse_works(stage, k, wall, ridge, rng, wood, beam):
    """Piso, esteios, tábuas que sobem e armação do telhado."""
    pale = [material(c, .3, 7, bump=.5, stretch=(.7, 6, 6)) for c in ("#8d7453", "#7f6748", "#98805d")]
    for i in range(8):
        box((0, -k + .055 + i * .113, .075), (2 * k, .106, .03), pale[i % 3])
    top = .08 + (wall - .08) * min(stage, 3) / 3
    for x in (-k, k):
        for y in (-k, k):
            box((x, y, wall / 2), (.075, .075, wall + (0 if stage > 2 else rng.uniform(.03, .09))), beam)
    if stage:
        ragged = 0 if stage > 2 else .05
        for start, end in (((-k, k, 0), (k, k, 0)), ((-k, -k, 0), (-k, k, 0)), ((-k, -k, 0), (k, -k, 0)), ((k, -k, 0), (k, k, 0))):
            gable = (lambda t: (ridge - wall - .03) * (1 - abs(2 * t - 1))) if stage == 5 and start[0] == end[0] else None
            for part in ((0, .33), (.62, 1)) if start == (-k, -k, 0) and end == (k, -k, 0) else ((0, 1),):
                # O vão da porta fica aberto até o fim da obra.
                a, b = Vector(start).lerp(Vector(end), part[0]), Vector(start).lerp(Vector(end), part[1])
                plank_wall(a, b, .07, top - rng.uniform(0, ragged), rng, wood, gable, max(3, round(9 * (part[1] - part[0]))), .012 + ragged)
    if stage >= 3:
        for y in (-k, k):
            box((0, y, wall), (2 * k + .1, .06, .06), beam)
        for x in (-k, k):
            box((x, 0, wall + .012), (.05, 2 * k + .14, .06), beam)
    if stage >= 4:
        box((0, 0, ridge), (2 * k + .22, .06, .06), beam)
        for i in range(6):
            x = -k - .05 + (2 * k + .1) * i / 5
            for side in (-1, 1):
                foot = Vector((x, side * .56, wall - .11))
                head = Vector((x, 0, ridge + .03))
                box((foot + head) / 2, ((head - foot).length, .04, .05), beam, tilt=head - foot)
    if stage in (0, 1, 2):
        # Tábuas à espera, no chão ao lado do vão.
        for i in range(4):
            box((-.1 + rng.uniform(-.03, .03), -k - .13 - (i % 2) * .1, .03 + (i // 2) * .035), (.62, .09, .03), pale[i % 3], rng.uniform(-.06, .06))
    else:
        # Escada de mão encostada na parede da direita.
        for y in (-.09, .09):
            tube([(k + .32, y - .1, 0), (k + .05, y - .1, wall + .22)], .016, pale[0], 8)
        for i in range(7):
            u = (i + .7) / 7.4
            tube([(k + .32 - .27 * u, -.2, (wall + .22) * u), (k + .32 - .27 * u, 0, (wall + .22) * u)], .011, pale[1], 6)


def storehouse(stage=6):
    """Armazém; etapas 0 a 5 são a obra: esteios, paredes em três alturas, caibros e meio telhado."""
    rng = random.Random(3)
    wood = [material(c, .35, 6, bump=.6, stretch=(6, 6, .7)) for c in ("#73604a", "#665541", "#7e6a50", "#5b4c3c", "#6d5c4c")]
    beam = material("#4d3d2d", .3, 8, bump=.5)
    k, wall, ridge = .45, .74, 1.36
    for x, y in [(a, b) for a in np.linspace(-k, k, 7) for b in (-k, k)] + [(a, b) for b in np.linspace(-k, k, 7) for a in (-k, k)]:
        rock((x * 1.04, y * 1.04, .035), .095, (1, 1, .75), rng.randrange(99), "#75716a")
    if stage < 6:
        storehouse_works(stage, k, wall, ridge, rng, wood, beam)
    else:
        plank_wall((-k, -k, 0), (k, -k, 0), .07, wall, rng, wood)
        plank_wall((k, -k, 0), (k, k, 0), .07, wall, rng, wood, lambda t: (ridge - wall - .03) * (1 - abs(2 * t - 1)))
        box((0, 0, .4), (k * 1.9, k * 1.9, .66), beam)
        for x in (-k, k):
            for y in (-k, k):
                box((x, y, wall / 2 + .02), (.075, .075, wall), beam)
        box((k + .015, 0, wall), (.05, 2 * k + .06, .06), beam)
        # Porta na parede da esquerda, com travessas e ferragem.
        door = [material("#54402d", .3, 7, bump=.5, stretch=(6, 6, .7)), material("#4b3827", .3, 7, bump=.5, stretch=(6, 6, .7))]
        for i in range(4):
            box((-.135 + i * .085, -k - .035, .345), (.08, .03, .55), door[i % 2])
        for z in (.18, .5):
            box((-.008, -k - .056, z), (.34, .02, .05), beam)
        box((-.008, -k - .03, .645), (.42, .06, .05), beam)
        ball((.11, -k - .07, .34), .016, material("#2d2b29", .1, 5, .5))
        # Janela do sótão.
        box((k + .03, 0, .98), (.03, .15, .16), material("#1a1410", 0, 1))
        box((k + .045, 0, 1.065), (.03, .2, .03), beam)
    if stage < 5:
        return
    # Telhas de madeira, uma a uma.
    shingles = [material(c, .3, 7, bump=.5, stretch=(1, 5, 1), top=t) for c, t in
                (("#5d5247", None), ("#6b5e50", None), ("#50473e", None), ("#665746", None), ("#5a5140", "#5c6440"))]
    eave, over = .58, .54
    slope = Vector((0, eave, -(ridge - wall) * eave / k))
    for side in (-1, 1) if stage == 6 else (-1,):
        rows, cols = 9, 13
        for r in range(rows) if stage == 6 else range(5, rows):
            for c in range(cols):
                t = (r + .5) / rows
                p = Vector(((c + .5 + (r % 2) * .5 - .25) / cols * 2 * over - over + rng.uniform(-.006, .006), side * slope.y * t, ridge + .05 + slope.z * t))
                shingle = box(p, (.078 + rng.uniform(-.004, .004), slope.length / rows * 1.5, .016), rng.choice(shingles), soft=.004)
                shingle.rotation_euler = (side * math.atan2(slope.z, slope.y) + side * .07 + rng.uniform(-.02, .02), 0, rng.uniform(-.03, .03))
    if stage < 6:
        return
    tube([(-over - .02, 0, ridge + .075), (0, 0, ridge + .06), (over + .02, 0, ridge + .075)], .03, beam)
    for side in (-1, 1):
        box((over + .005, side * eave / 2, ridge + .02 + slope.z / 2), (slope.length, .03, .055), beam, tilt=(0, side * slope.y, slope.z))


def workbench(stage=2):
    """Bancada; etapas 0 e 1 são a obra: material no chão e pés com metade do tampo."""
    wood = [material(c, .3, 7, bump=.5, stretch=(.7, 6, 6)) for c in ("#7c6447", "#6d573e", "#866d4e")]
    dark, iron = material("#4d3d2d", .3, 8), material("#565b60", .25, 9, .5)
    if stage == 0:
        for i in range(4):
            box((.02 * (i % 2), -.24 + i * .14, .03), (.86, .12, .045), wood[i % 3], .05 * (-1) ** i)
        for i in range(3):
            box((-.05, -.12 + i * .1, .075), (.42, .055, .055), dark, .3 + .1 * i)
        return
    for x in (-.34, .34):
        for y in (-.2, .2):
            box((x, y, .2), (.055, .055, .4), dark)
        box((x, 0, .12), (.04, .4, .04), dark)
    for i in range(4 if stage == 2 else 2):
        box((0, .205 - i * .135, .42), (.86, .125, .045), wood[i % 3])
    if stage == 1:
        for i in range(2):
            box((.03 * i, -.36 - i * .05, .03 + i * .04), (.8, .12, .04), wood[i], .04)
        return
    # Só a pedra de amolar e uma cunha: as ferramentas de verdade ficam no suporte, uma a uma.
    rock((.2, .02, .47), .075, (1.2, .9, .5), 4, "#8a867e")
    box((-.16, .02, .46), (.13, .05, .03), wood[2], .5)


RACK_BAR = .74


def tool_rack():
    """Suporte das ferramentas: dois esteios em forquilha e duas varas. As que estão livres são postas pelo jogo."""
    dark, pole = bark("#5a4937"), material("#7a6347", .3, 9, bump=.5)
    for x in (-.4, .4):
        tube([(x, 0, 0), (x + .012, .004, .4), (x, 0, RACK_BAR - .02)], [.03, .027, .023], dark, 10)
        for side in (-1, 1):
            tube([(x, 0, RACK_BAR - .05), (x, side * .035, RACK_BAR + .05)], [.018, .012], dark, 8)
    tube([(-.47, 0, RACK_BAR), (0, .004, RACK_BAR - .012), (.47, 0, RACK_BAR)], [.018, .02, .016], pole, 10)
    tube([(-.43, .012, .3), (.43, .012, .31)], [.015, .017], pole, 10)


def racked(kind):
    """Uma ferramenta no seu lugar do suporte, com a mesma origem dele."""
    from render_people import tool
    front = -.035
    if kind in ("axe", "hammer"):
        # De cabeça para cima, com o cabo passando pela vara de baixo.
        x = {"axe": -.29, "hammer": -.14}[kind]
        tool(kind, Vector((x, front, RACK_BAR - .2)), Vector((0, .06, 1)).normalized())
    elif kind in ("spear", "rod"):
        x = {"spear": .3, "rod": .39}[kind]
        tool(kind, Vector((x, -.09, .43)), Vector((.03, .14, 1)).normalized())
    elif kind == "knife":
        wood, iron, cord = material("#6d5338", .3, 10), material("#6d7277", .25, 9, .45), material("#a08a63", .3, 30, bump=.6)
        tube([(-.005, front, RACK_BAR), (-.005, front, RACK_BAR - .06)], .005, cord, 6)
        tube([(-.005, front, RACK_BAR - .06), (-.005, front, RACK_BAR - .15)], .014, wood, 8)
        box((-.005, front, RACK_BAR - .22), (.034, .01, .15), iron, soft=.004)
    elif kind == "net":
        cord = material("#9a8a68", .3, 30, bump=.6)
        for i in range(7):
            for way in (-1, 1):
                a = .0 + i * .035
                b = a + way * .07
                tube([(.07 + a, front, RACK_BAR + .012), (.07 + (a + b) / 2, front - .015, RACK_BAR - .17), (.07 + min(max(b, -.02), .23), front - .01, RACK_BAR - .34)], .005, cord, 5)
        for z in (.09, .18, .27, .34):
            tube([(.06, front - .01, RACK_BAR - z), (.18, front - .024, RACK_BAR - z - .012), (.3, front - .01, RACK_BAR - z)], .005, cord, 5)
    else:
        # Balde e cesto ficam no chão, do lado de fora, para a bancada não os esconder.
        before = set(bpy.context.scene.objects)
        bucket(False) if kind == "bucket" else basket(False)
        bpy.context.view_layer.update()
        for thing in set(bpy.context.scene.objects) - before:
            if thing.type == "MESH":
                thing.matrix_world = Matrix.Translation((.57, .02, 0) if kind == "bucket" else (.56, -.27, 0)) @ Matrix.Scale(.8, 4) @ thing.matrix_world


RACKED = ("axe", "hammer", "spear", "rod", "knife", "net", "bucket", "basket")

# Ângulo de cada tronco em volta da fogueira, no chão: meia-lua no fundo, para quem se senta mostrar o rosto.
SEAT_LOGS = (21, 67, 113, 159)


def seat_log(turn=0.0):
    """Tronco deitado, aparado em cima e calçado com pedras, para duas pessoas."""
    b, ends, top = bark("#5b4836"), material("#a58a63", .3, 16), material("#8c7453", .3, 7, bump=.4, stretch=(.7, 6, 6))
    before = set(bpy.context.scene.objects)
    tube([(-.46, 0, .105), (-.15, .008, .11), (.2, -.006, .108), (.46, 0, .1)], [.1, .105, .1, .092], b, 18)
    for x, r in ((-.462, .088), (.462, .08)):
        tube([(x - .003, 0, .104), (x + .003, 0, .104)], r, ends, 18)
    box((0, 0, .203), (.84, .115, .022), top, soft=.01)
    tube([(.3, .07, .13), (.35, .16, .2)], [.026, .016], b, 8)
    for x, y in ((-.3, -.1), (.28, -.1), (-.24, .1)):
        rock((x, y, .025), .05, (1.2, .8, .7), int(x * 100), "#7f7b73")
    bpy.context.view_layer.update()
    for thing in set(bpy.context.scene.objects) - before:
        if thing.type == "MESH":
            thing.matrix_world = Matrix.Rotation(turn, 4, "Z") @ thing.matrix_world


def market(stage=2):
    """
    Banca de feira: balcão virado para a direita, toldo de vela remendada e a caixinha das moedas. As mercadorias são
    postas pelo jogo, conforme o que há para vender. Na obra: material no chão e, depois, o balcão sem o toldo.
    """
    wood = [material(c, .3, 7, bump=.5, stretch=(6, .7, 6)) for c in ("#7c6447", "#6d573e", "#866d4e")]
    dark, rope = material("#54432f", .35, 9, bump=.6), material("#a08a63", .3, 30, bump=.6)
    if stage == 0:
        for i in range(4):
            box((-.3 + i * .15, .02 * (i % 2), .03), (.13, .8, .04), wood[i % 3], .04 * (-1) ** i)
        for i in range(3):
            tube([(-.2 + i * .13, -.4, .085), (-.12 + i * .1, .4, .085)], .026, dark, 10)
        return
    back, front, side = -.34, .16, .4
    for y in (-side, side):
        tube([(back, y, 0), (back - .01, y, .55), (back, y, 1.08)], [.03, .026, .022], dark, 10)
        tube([(front, y, 0), (front + .01, y, .5), (front, y, .93)], [.03, .026, .022], dark, 10)
        tube([(back, y, 1.05), (front + .12, y, .875)], [.018, .015], dark, 8)
    tube([(back, -side - .05, 1.07), (back, side + .05, 1.07)], .019, dark, 8)
    tube([(front, -side - .05, .92), (front, side + .05, .92)], .019, dark, 8)
    # Balcão: tampo de tábuas ao comprido, frente fechada e uma prateleira atrás.
    for i in range(3 if stage == 2 else 2):
        box((.1 + i * .115, 0, .4), (.108, .86, .035), wood[i % 3])
    for i in range(6 if stage == 2 else 3):
        box((.3, -.345 + i * .138, .19), (.028, .13, .34), wood[(i * 2) % 3])
    for y in (-.38, .38):
        box((.2, y, .19), (.2, .035, .38), dark)
    if stage == 1:
        box((-.12, -.02, .03), (.13, .7, .04), wood[1], .1)
        return
    # Toldo: a vela velha do barco, com faixas de pano tingido, um remendo e a barra solta na frente.
    sail, dyed, patch = (material(c, .22, 11, bump=.35) for c in ("#c4b48f", "#8a5a42", "#7f8a72"))
    bands, rng = 7, random.Random(8)
    for i in range(bands):
        y0, y1 = -.47 + i * .94 / bands, -.47 + (i + 1) * .94 / bands
        rows = []
        for x, z in ((back - .06, 1.13), (back + .16, 1.05), (front - .08, .985), (front + .13, .925)):
            sag = 0 if x in (back - .06, front + .13) else .012
            rows.append([(x, y0 + (y1 - y0) * k / 3, z - sag * math.sin(math.pi * ((i + k / 3) / bands))) for k in range(4)])
        hem = .095 + rng.uniform(-.012, .012)
        rows.append([(front + .145, y0 + (y1 - y0) * k / 3, .925 - hem * (.72 if k in (0, 3) else 1)) for k in range(4)])
        cloth(rows, dyed if i % 2 else sail)
    cloth([[(back + .1, -.2, 1.09), (back + .1, -.06, 1.09)], [(back + .27, -.21, 1.036), (back + .27, -.05, 1.036)]], patch)
    for y in (-side, side):
        tube([(front + .1, y, .92), (front + .02, y * 1.04, .8), (front, y * 1.02, .7)], .006, rope, 6)
    # A caixinha das moedas, com tampa de fenda, e duas moedas esquecidas ao lado.
    chest, iron = material("#5a3c28", .3, 10, bump=.4), material("#565b60", .25, 9, .5)
    box((.25, -.34, .455), (.1, .11, .075), chest)
    box((.25, -.34, .497), (.112, .122, .016), iron)
    box((.25, -.34, .506), (.012, .05, .004), material("#15100c", 0, 1, bump=0))
    coin = material("#b48a3c", .15, 20, .35, bump=0)
    for x, y in ((.29, -.255), (.255, -.235)):
        tube([(x, y, .418), (x, y, .424)], .017, coin, 12)


def workshop(stage=3):
    """
    Oficina de um negócio: telheiro aberto para a frente e para o lado, com bancada, ferramentas na parede e um toldo de
    tábuas. A placa e o que está sendo feito são postos pelo jogo. Na obra: material no chão, esteios e meia parede e,
    por fim, a armação do telhado.
    """
    rng = random.Random(21)
    wood = [material(c, .3, 7, bump=.5, stretch=(6, .7, 6)) for c in ("#75603f", "#66523a", "#82694a")]
    wall = [material(c, .3, 7, bump=.5, stretch=(6, 6, .7)) for c in ("#6f5a43", "#7c654b", "#63503b")]
    dark, iron, rope = material("#4d3d2d", .35, 9, bump=.6), material("#565b60", .25, 9, .5), material("#a08a63", .3, 30, bump=.6)
    if stage == 0:
        for i in range(4):
            box((-.3 + i * .15, .02 * (i % 2), .03), (.13, .84, .04), wood[i % 3], .04 * (-1) ** i)
        for i in range(3):
            tube([(-.24 + i * .14, -.42, .09), (-.16 + i * .11, .42, .09)], .03, dark, 10)
        return
    back, front, side = -.42, .3, .42
    high, low = 1.2, .93
    for y in (-side, side):
        tube([(back, y, 0), (back + .01, y, .6), (back, y, high)], [.036, .032, .028], dark, 10)
        tube([(front, y, 0), (front - .01, y, .5), (front, y, low)], [.034, .03, .026], dark, 10)
    top = .42 if stage == 1 else .98
    plank_wall((back, -side, 0), (back, side, 0), .02, top, rng, wall, n=8)
    plank_wall((back, side, 0), (front, side, 0), .02, top - .06, rng, wall, tilt_gable=(lambda t: -.16 * t) if stage > 1 else None, n=6)
    if stage == 1:
        for i in range(2):
            box((.02 + i * .16, -.1, .03 + i * .04), (.13, .7, .04), wood[i], .1)
        return
    for y in (-side, 0, side):
        tube([(back - .06, y, high + .025), (front + .14, y, low - .03)], [.022, .019], dark, 8)
    tube([(back, -side - .06, high), (back, side + .06, high)], .024, dark, 8)
    tube([(front, -side - .06, low), (front, side + .06, low)], .024, dark, 8)
    if stage == 2:
        box((-.03, -.08, .03), (.13, .7, .04), wood[1], .1)
        return
    # Telhado de tábuas sobrepostas, com pedras que seguram as pontas.
    rows = 5
    for r in range(rows):
        t = (r + .5) / rows
        x, z = back - .07 + t * (front + .16 - back + .07), high + .06 - t * (high - low + .085) + .006 * r
        slope = math.atan2(high - low + .085, front + .16 - back + .07)
        for i in range(6):
            piece = box((x + rng.uniform(-.008, .008), -.42 + i * .168, z), (.215, .16, .022), rng.choice(wood))
            piece.rotation_euler = (0, slope + .05, rng.uniform(-.02, .02))
    for x, y, r in ((-.28, -.3, .05), (-.2, .24, .055), (.12, -.05, .045)):
        rock((x, y, high + .085 - (x - back) * .36), r, (1.2, 1, .6), int(100 * r), "#7d7a72")
    # Bancada ao fundo, com uma morsa de madeira, e as ferramentas penduradas acima dela. Debaixo do telhado não neva.
    is_winter, WINTER["on"] = WINTER["on"], False
    wood = [material(c, .3, 7, bump=.5, stretch=(6, .7, 6)) for c in ("#745f3f", "#65523a", "#81694a")]
    dark, iron, rope = material("#4c3d2d", .35, 9, bump=.6), material("#555b60", .25, 9, .5), material("#9f8a63", .3, 30, bump=.6)
    WINTER["on"] = is_winter
    outside = set(bpy.context.scene.objects)
    for y in (-.3, .3):
        box((-.27, y, .19), (.2, .05, .38), dark)
    for i in range(2):
        box((-.33 + i * .115, 0, .4), (.108, .74, .04), wood[i])
    box((-.2, -.26, .45), (.05, .1, .06), dark)
    box((-.27, .12, .432), (.16, .022, .02), wood[2], .4)
    for y, long in ((-.22, .24), (-.05, .19), (.1, .22)):
        tube([(back + .035, y, .86), (back + .035, y + .01, .86 - long)], .01, wood[2], 6)
    box((back + .04, -.22, .64), (.02, .1, .05), iron)
    box((back + .04, -.05, .69), (.022, .075, .04), iron)
    box((back + .04, .12, .62), (.014, .05, .1), iron)
    tube([(back + .035, .24, .84), (back + .04, .3, .74), (back + .035, .24, .66), (back + .04, .19, .74), (back + .035, .24, .84)], .011, rope, 6)
    # Em 3D a neve cai na hora, e o modelo diz o que está coberto.
    for thing in set(bpy.context.scene.objects) - outside:
        thing["sheltered"] = True
    # Vara que sai da ponta da cumeeira, de onde pende a placa.
    tube([(front - .02, -side, low - .02), (front + .2, -side, low - .04)], [.017, .014], dark, 8)


def bank(stage=3):
    """
    Casa do banco, virada para a direita: base de pedra, paredes grossas, balcão com a portinhola erguida, o cofre à vista
    e uma moeda de madeira dourada na empena. Na obra: pedras e material no chão, paredes a meia altura e, por fim, a armação.
    """
    rng = random.Random(45)
    wall = [material(c, .3, 7, bump=.5, stretch=(6, 6, .7)) for c in ("#6a5a48", "#5f503f", "#746350")]
    wood = [material(c, .3, 7, bump=.5, stretch=(6, .7, 6)) for c in ("#7d6547", "#6d573e", "#866d4e")]
    beam, iron = material("#46382a", .3, 8, bump=.5), material("#50555a", .25, 9, .5)
    k, side, low, high, ridge = .36, .4, .16, .8, 1.2
    for y in np.linspace(-side, side, 6):
        for x in (-k, k):
            rock((x, y, .06), .095, (.9, 1, .95), rng.randrange(99), "#77736b")
    for x in np.linspace(-k, k, 5):
        for y in (-side, side):
            rock((x, y, .06), .095, (1, .9, .95), rng.randrange(99), "#77736b")
    if stage == 0:
        for i in range(4):
            box((-.2 + i * .13, .02 * (i % 2), .05), (.11, .72, .04), wood[i % 3], .04 * (-1) ** i)
        for i in range(3):
            tube([(-.18 + i * .13, -.36, .1), (-.12 + i * .1, .36, .1)], .026, beam, 10)
        return
    top = .46 if stage == 1 else high
    for x in (-k, k):
        for y in (-side, side):
            box((x, y, top / 2 + .02), (.075, .075, top + .03), beam)
    gable = lambda t: (ridge - high - .03) * (1 - abs(2 * t - 1))
    plank_wall((-k, side, 0), (k, side, 0), low - .06, top, rng, wall, n=7)
    plank_wall((-k, -side, 0), (k, -side, 0), low - .06, top, rng, wall, n=7)
    plank_wall((-k, -side, 0), (-k, side, 0), low - .06, top, rng, wall, gable if stage == 3 else None, n=8)
    # A frente é fechada até o balcão e acima do vão.
    plank_wall((k, -side, 0), (k, side, 0), low - .06, .4, rng, wall, n=8)
    if stage == 1:
        return
    box((k, 0, high), (.06, 2 * side + .06, .06), beam)
    if stage == 2:
        box((0, 0, ridge), (2 * k + .2, .05, .05), beam)
        for x in (-k - .04, 0, k + .04):
            for s in (-1, 1):
                foot, head = Vector((x, s * .5, high - .08)), Vector((x, 0, ridge + .02))
                box((foot + head) / 2, ((head - foot).length, .04, .045), beam, tilt=head - foot)
        return
    plank_wall((k, -side, 0), (k, side, 0), high, high, rng, wall, gable, n=8)
    # Lá dentro é escuro; o cofre de ferro fica logo atrás do balcão. Debaixo do telhado não neva.
    is_winter, WINTER["on"] = WINTER["on"], False
    dry, metal, band = material("#5a4027", .3, 9, bump=.5), material("#4b5056", .2, 9, .45), material("#7c8187", .2, 9, .4)
    night, gold = material("#17120e", 0, 1, bump=0), material("#b48a3c", .15, 20, .35, bump=0)
    ledger = material("#cdbf9b", .1, 14, bump=.1)
    WINTER["on"] = is_winter
    outside = set(bpy.context.scene.objects)
    box((k - .3, 0, .6), (.02, 2 * side - .1, .5), night)
    box((k - .15, 0, .41), (.3, 2 * side - .1, .02), night)
    box((k - .09, .17, .52), (.2, .26, .2), metal)
    for y in (.08, .26):
        box((k - .085, y, .525), (.215, .03, .215), band)
    box((k + .02, .17, .53), (.012, .05, .06), gold)
    for thing in set(bpy.context.scene.objects) - outside:
        thing["sheltered"] = True
    # Balcão, com o livro de contas aberto e umas moedas em pilha.
    for i in range(2):
        box((k + .03 + i * .11, 0, .42), (.104, 2 * side + .06, .035), wood[i])
    for y in (-.32, .32):
        box((k + .08, y, .34), (.13, .04, .12), beam)
    for turn in (-1, 1):
        box((k + .08, -.16 + turn * .055, .444), (.13, .105, .012), ledger, .02 * turn)
    for x, y, n in ((.07, .04, 4), (.11, .085, 2), (.05, .1, 3)):
        tube([(k + x, y - .03, .438), (k + x, y - .03, .438 + .011 * n)], .019, gold, 12)
    # Portinhola erguida, com a escora.
    shutter = box((k + .13, 0, .8), (.25, 2 * side - .06, .025), dry)
    shutter.rotation_euler = (0, .32, 0)
    for y in (-.3, .3):
        shutter = box((k + .13, y, .82), (.25, .04, .02), iron)
        shutter.rotation_euler = (0, .32, 0)
        tube([(k + .03, y, .5), (k + .23, y, .76)], .011, iron, 6)
    # Janela estreita com grades, na parede da esquerda.
    box((0, -side - .02, .58), (.2, .02, .2), night)
    for i in range(4):
        tube([(-.075 + i * .05, -side - .035, .47), (-.075 + i * .05, -side - .035, .69)], .009, iron, 6)
    for z in (.465, .695):
        box((0, -side - .035, z), (.26, .04, .035), beam)
    # A moeda pende da ponta da cumeeira, diante da empena.
    tube([(.53, 0, 1.24), (.53, 0, 1.09)], .008, iron, 6)
    tube([(.515, 0, 1.0), (.545, 0, 1.0)], .1, gold, 24)
    tube([(.54, 0, 1.0), (.556, 0, 1.0)], .064, material("#8f6a2a", .15, 20, .4, bump=0), 24)
    # Telhas de madeira, uma a uma.
    shingles = [material(c, .3, 7, bump=.5, stretch=(1, 5, 1)) for c in ("#54493f", "#62554a", "#483f37", "#5c4f41")]
    eave, over = .52, .5
    slope = Vector((0, eave, -(ridge - high) * eave / side))
    for s in (-1, 1):
        for r in range(7):
            for c in range(11):
                t = (r + .5) / 7
                p = Vector(((c + .5 + (r % 2) * .5 - .25) / 11 * 2 * over - over + rng.uniform(-.006, .006), s * slope.y * t, ridge + .045 + slope.z * t))
                shingle = box(p, (.084, slope.length / 7 * 1.5, .016), rng.choice(shingles), soft=.004)
                shingle.rotation_euler = (s * math.atan2(slope.z, slope.y) + s * .07 + rng.uniform(-.02, .02), 0, rng.uniform(-.03, .03))
    tube([(-over - .02, 0, ridge + .07), (over + .06, 0, ridge + .07)], .027, beam)


def pouch():
    """Saquinho de couro com as moedas, amarrado na boca e pendurado pelo cordão."""
    hide, cord = material("#8a5f38", .3, 9, .65, bump=.4), material("#d0b98a", .2, 14, bump=.3)
    ball((0, 0, .085), .09, hide, (.95, .85, .95), .05, 4)
    tube([(0, 0, .15), (0, 0, .178), (0, 0, .215)], [.05, .028, .052], hide, 14)
    tube([(0, 0, .172), (0, 0, .186)], .034, cord, 12)
    tube([(0, .03, .18), (0, .02, .25), (0, 0, .3), (0, -.02, .25), (0, -.03, .18)], .008, cord, 6)


def workblock():
    """Mesa baixa de serviço: um cepo largo sobre três pés, marcado de golpes."""
    top, legs, mark = material("#8a6f4c", .35, 9, bump=.5), material("#54432f", .35, 9, bump=.6), material("#5e4a33", .2, 12, bump=.3)
    for angle in (.5, 2.6, 4.7):
        tube([(.1 * math.cos(angle), .1 * math.sin(angle), .2), (.17 * math.cos(angle), .17 * math.sin(angle), 0)], [.028, .024], legs, 8)
    tube([(0, 0, .17), (0, 0, .3)], [.19, .185], top, 18)
    for x, y, turn in ((.03, .02, .4), (-.05, -.04, 1.2), (.05, -.08, 2.1)):
        box((x, y, .301), (.12, .01, .004), mark, turn)


def board(stage=2, sheets=0):
    """
    Mural do jornal, virado para a direita: dois esteios, um painel de tábuas claras, um telhadinho e a prateleira do carvão.
    Com folhas, a mais nova fica no meio, com a manchete, e as antigas dos lados. Na obra: material no chão e, depois, os
    esteios com metade do painel.
    """
    rng = random.Random(33)
    wood = [material(c, .3, 7, bump=.5, stretch=(6, .7, 6)) for c in ("#75603f", "#66523a", "#82694a")]
    pale = [material(c, .22, 9, bump=.4, stretch=(6, .7, 6)) for c in ("#9a835f", "#8d7655", "#a38c67")]
    dark = material("#4d3d2d", .35, 9, bump=.6)
    if stage == 0:
        for i in range(3):
            box((-.16 + i * .15, .02 * (i % 2), .03), (.13, .84, .04), pale[i], .04 * (-1) ** i)
        for i in range(2):
            tube([(-.1 + i * .16, -.42, .08), (-.06 + i * .13, .42, .08)], .03, dark, 10)
        return
    side, low, high = .43, .42, 1.0
    for y in (-side, side):
        tube([(-.02, y, 0), (-.01, y, .6), (-.02, y, high + .1)], [.036, .032, .027], dark, 10)
        rock((.03, y * 1.02, .02), .05, (1.2, 1, .6), int(50 + 9 * y), "#7d7a72")
    rows = 5
    for i in range(rows if stage == 2 else 2):
        box((.02, 0, low + .058 + i * .116), (.03, .84, .11), pale[i % 3], rng.uniform(-.004, .004))
    if stage == 1:
        return
    # Prateleira com o carvão, e o telhadinho de duas tábuas por cima.
    box((.075, 0, low - .02), (.1, .8, .022), wood[1])
    coal = material("#1f1c1a", .3, 20, .9)
    for y, turn in ((.27, .5), (.32, -.2)):
        box((.085, y, low + .002), (.016, .055, .016), coal, turn)
    tube([(-.02, -side - .07, high + .115), (-.02, side + .07, high + .115)], .022, dark, 8)
    for direction in (-1, 1):
        for i in range(2):
            x = -.02 + direction * (.05 + i * .085)
            piece = box((x, 0, high + .125 - i * .055), (.105, 1.04, .02), wood[(i + direction) % 3])
            piece.rotation_euler = (0, direction * .56, rng.uniform(-.01, .01))
    if not sheets:
        return
    # Debaixo do telhadinho as folhas ficam secas.
    is_winter, WINTER["on"] = WINTER["on"], False
    outside = set(bpy.context.scene.objects)
    paper, old, ink = material("#d8cba6", .12, 14, bump=.15), material("#b7a67e", .16, 14, bump=.15), material("#2b2622", .1, 20, bump=0)
    WINTER["on"] = is_winter
    front = .038
    places = [(0, .735, .31, .44, .02)] + [(-.285, .76, .2, .29, -.05), (.29, .74, .2, .3, .06)][:sheets - 1]
    for n, (y, z, wide, tall, turn) in enumerate(places):
        up, across = Vector((0, -math.sin(turn), math.cos(turn))), Vector((0, math.cos(turn), math.sin(turn)))
        at = lambda a, b, out=0.0: tuple(Vector((front + out, y, z)) + across * (a * wide) + up * (b * tall))
        # A ponta de baixo se descola um pouco da tábua.
        curl = lambda b: .004 + .022 * max(0, -b - .2) ** 1.4
        cloth([[at(-.5 + k / 4, b, curl(b)) for k in range(5)] for b in (.5, .25, 0, -.25, -.5)], paper if n == 0 else old)

        def stroke(a0, a1, b, thick):
            mesh([at(a, b + d, curl(b) + .012) for a, d in ((a0, -thick), (a1, -thick), (a1, thick), (a0, thick))], [(0, 1, 2, 3)], ink)

        stroke(-.38, .38, .37, .035)
        if n == 0:
            stroke(-.38, .2, .27, .022)
        for i in range(6 if n == 0 else 5):
            b = .15 - i * .1
            stroke(-.4, -.05 - .06 * (i % 3 == 2), b, .009)
            stroke(.05, .4 - .1 * (i % 2), b, .009)
        box(at(0, .47, .012), (.012, .016, .016), dark)
    for thing in set(bpy.context.scene.objects) - outside:
        thing["sheltered"] = True


def benches(stage=2):
    """Mesa da roda de conversa, com um jogo de pedrinhas; na obra, toras no chão e o tampo por montar."""
    wood = [material(c, .3, 7, bump=.5, stretch=(.7, 6, 6)) for c in ("#7c6447", "#6d573e", "#866d4e")]
    dark = material("#54432f", .35, 9, bump=.6)
    if stage == 0:
        for i in range(3):
            tube([(-.4, -.2 + i * .17, .07), (.4, -.17 + i * .17, .07)], .07, dark, 14)
        return
    tube([(0, 0, 0), (0, 0, .24)], [.17, .15], dark, 18)
    if stage == 1:
        for i in range(2):
            box((.34, -.28 + i * .1, .03 + i * .04), (.52, .13, .04), wood[i], .5)
        return
    for i in range(4):
        reach = (.42, .56, .56, .42)[i]
        box((0, -.195 + i * .13, .265), (reach, .122, .045), wood[i % 3])
    rng = random.Random(5)
    for i in range(9):
        ball((-.15 + i % 3 * .1, -.1 + i // 3 * .09, .3), .021, material(rng.choice(["#8a867e", "#4f4b46"]), .2, 6, bump=0), detail=2)
    tube([(.2, .1, .288), (.2, .1, .37)], [.035, .04], material("#6b4a34", .3, 8), 14)


def home_rug():
    """Tapete trançado diante da entrada e um banquinho de três pernas."""
    rng = random.Random(41)
    strands = [material(c, .3, 30, bump=.6) for c in ("#8a6a45", "#6f4a38", "#a08a62")]
    for i in range(11):
        y = -.17 + .034 * i
        ends = .13 + rng.uniform(-.012, .012)
        tube([(.62 - ends, y, .008), (.62, y + .004, .014), (.62 + ends, y, .008)], .017, strands[(i // 2) % 3], 6)
    wood, top = material("#5a4632", .3, 9, bump=.5), material("#8a7152", .3, 7, bump=.4)
    for i in range(3):
        a = .4 + i * math.tau / 3
        tube([(.6 + .1 * math.cos(a), -.36 + .1 * math.sin(a), 0), (.6 + .05 * math.cos(a), -.36 + .05 * math.sin(a), .16)], .018, wood, 6)
    tube([(.6, -.36, .155), (.6, -.36, .19)], .1, top, 18)


def home_line():
    """Varal entre duas forquilhas, com roupa pendurada, ao longo do lado da barraca."""
    wood, rope = material("#5f4933", .3, 10), material("#8d7c5c", .2, 20)
    y, top = -.53, .5
    sag = lambda x: .05 * math.cos(math.pi * x / .9)
    for x in (-.45, .45):
        tube([(x, y, -.01), (x * .99, y, top + .02)], [.02, .015], wood, 7)
        for side in (-1, 1):
            tube([(x * .99, y, top - .01), (x * .99 + side * .035, y, top + .06)], .01, wood, 5)
    tube([(-.45 + .9 * i / 10, y, top - sag(-.45 + .9 * i / 10)) for i in range(11)], .006, rope, 5)
    for left, width, drop, color in ((-.33, .17, .25, "#a89b82"), (-.09, .13, .19, "#6b4b3c"), (.11, .2, .22, "#5c6a6b")):
        grid = [[Vector((left + width * j / 8 + .01 * math.sin(i * 2 + left * 9), y + .014 * math.sin(j * 1.5 + left * 20) * (.3 + i / 7),
                         top - sag(left + width * j / 8) + .008 - drop * i / 7)) for j in range(9)] for i in range(8)]
        cloth(grid, material(color, .3, 9, bump=.3))


def home_garden(is_bare=False):
    """Canteiro cercado de pedras, com ervas e flores; no inverno só fica a terra."""
    rng = random.Random(17)
    ball((.63, .36, .0), .19, material("#4a3826", .35, 16, bump=.9), (.72, 1, .28), .15, 4)
    for i in range(13):
        a = i * math.tau / 13
        rock((.63 + .16 * math.cos(a), .36 + .215 * math.sin(a), .012), .036 + rng.uniform(-.005, .007), (1, 1, .8), 70 + i, "#7b766d", None)
    greens = [material(c, .3, 9) for c in (("#6b5a3c", "#5c4c34") if is_bare else ("#5f7040", "#74803f"))]
    for i in range(8 if is_bare else 26):
        x, y = .63 + rng.uniform(-.095, .095), .36 + rng.uniform(-.15, .15)
        lean, high = rng.uniform(-.04, .04), rng.uniform(.08, .15)
        tube([(x, y, .04), (x + lean * .4, y + lean * .3, .04 + high * .6), (x + lean, y + lean, .04 + high)], [.009, .007, .003], greens[i % 2], 5)
        if not is_bare and i % 3 == 0:
            ball((x + lean, y + lean, .05 + high), .02, material(("#b99a45", "#a4553f", "#c4bba3")[i // 3 % 3], .2, 6, bump=0), (1, 1, .7), detail=2)


def sapling():
    """Muda recém-plantada: terra revolvida, uma vara e as primeiras folhas."""
    ball((0, 0, 0), .1, material("#4a3826", .35, 16, bump=.9), (1, 1, .32), .2, 6)
    tube([(.035, .02, 0), (.03, .02, .33)], .009, material("#7d6547", .3, 10), 6)
    tube([(0, 0, .02), (.006, 0, .15), (0, .005, .27)], [.012, .009, .005], material("#66543a", .3, 10), 6)
    leaf = [material(c, .25, 9) for c in ("#6f8443", "#83934c")]
    for i in range(9):
        a, z = i * 2.4, .11 + i * .02
        ball((.05 * math.cos(a), .05 * math.sin(a), z), .036, leaf[i % 2], (1, .75, .4), .1, i, 2)


def bench(along_x):
    """Meia tora sobre dois calços."""
    log, top, dark = material("#5d4a36", .4, 9, bump=.7), material("#8a7152", .3, 7, bump=.4), material("#4d3d2d", .3, 8)
    place = (lambda a, b, z: (a, b, z)) if along_x else (lambda a, b, z: (b, a, z))
    for a in (-.26, .26):
        tube([place(a, -.1, .05), place(a, .1, .05)], .055, dark, 12)
    tube([place(-.42, 0, .14), place(.42, 0, .14)], .085, log, 16)
    box(place(0, 0, .205), (.82, .13, .03) if along_x else (.13, .82, .03), top)


def barrel():
    staves = material("#6f5438", .35, 7, bump=.5, stretch=(5, 5, .8))
    tube([(0, 0, 0), (0, 0, .1), (0, 0, .2), (0, 0, .3), (0, 0, .36)], [.105, .128, .135, .125, .108], staves, 20, False)
    for z, r in ((.07, .124), (.28, .13)):
        tube([(0, 0, z - .014), (0, 0, z + .014)], r + .004, material("#3f3d3b", .3, 8, .5), 20, False)
    tube([(0, 0, .32), (0, 0, .325)], .104, material("#2f5560", .2, 4, .08, bump=0), 20)


def basket(has_fruit=True):
    weave = material("#8a6c42", .35, 26, bump=.8, stretch=(1, 1, 4))
    tube([(0, 0, 0), (0, 0, .08), (0, 0, .17)], [.09, .12, .14], weave, 18)
    tube([(.14 * math.cos(a), .14 * math.sin(a), .17) for a in np.linspace(0, math.tau, 19)], .014, weave, 6)
    rng = random.Random(2)
    for i in range(34 if has_fruit else 0):
        a, r = rng.uniform(0, math.tau), .115 * math.sqrt(rng.random())
        ball((r * math.cos(a), r * math.sin(a), .185 + (.115 - r) * .35), .024, material(rng.choice(["#6f1d28", "#84242f", "#5a1822"]), .2, 6, .35, bump=0), detail=2)


def logs():
    b, rng = bark("#5f4c3a"), random.Random(1)
    ends = material("#a58a63", .3, 16)
    for x, z in ((-.14, .07), (.0, .07), (.14, .07), (-.07, .19), (.07, .19)):
        d = rng.uniform(-.03, .03)
        tube([(x, -.26 + d, z), (x, .24 + d, z)], [.068, .062], b, 12)
        tube([(x, -.264 + d, z), (x, -.258 + d, z)], .056, ends, 12)


def stones():
    for i, (x, y, z, r) in enumerate(((-.12, 0, .05, .11), (.1, -.05, .05, .12), (0, .12, .05, .1), (.0, -.14, .04, .08), (.0, .0, .15, .1))):
        rock((x, y, z), r, (1, 1, .8), 30 + i, "#817d75", None)


def hides():
    for i, c in enumerate(("#5e4633", "#7d6347", "#6b513a")):
        ball((0, 0, .03 + i * .05), .19 - i * .01, material(c, .3, 40, bump=.9), (1, .8, .18), .25, i)
    tube([(.02, -.15, .02), (.0, -.13, .14), (0, 0, .19), (0, .13, .14)], .008, material("#a08f6f", .1, 9), 6)


def boar(frame):
    fur, dark = material("#4a3a2e", .35, 30, bump=1.0, stretch=(1, 4, 4)), material("#2c221b", .3, 25, bump=.6)
    # O bicho olha para a direita da tela.
    f, s = Vector((.7071, .7071, 0)), Vector((.7071, -.7071, 0))
    at = lambda a, b, z: f * a + s * b + Vector((0, 0, z))
    tube([at(-.36, 0, .32), at(-.28, 0, .33), at(-.1, 0, .35), at(.1, 0, .37), at(.24, 0, .34), at(.36, 0, .27), at(.47, 0, .21), at(.52, 0, .19)],
         [.05, .13, .155, .17, .14, .09, .05, .04], fur, 16)
    for i in range(46):
        t = i / 45
        a = -.27 + .5 * t
        z = .47 + .06 * math.sin(math.pi * min(1, t * .8 + .15))
        mesh([at(a - .02, 0, z - .03), at(a + .02, .01, z - .03), at(a - .035, 0, z + .035)], [(0, 1, 2)], dark)
    for a, b, d in ((-.24, .08, -.1), (-.2, -.08, .09), (.14, .08, .1), (.17, -.08, -.09)):
        d *= frame
        tube([at(a, b, .27), at(a + d * .5, b, .13), at(a + d, b, 0)], [.05, .028, .022], dark, 8)
    for b in (-.055, .055):
        mesh([at(.24, b, .42), at(.3, b * 1.6, .4), at(.24, b * 1.9, .5)], [(0, 1, 2)], dark)
        tube([at(.44, b * .7, .19), at(.48, b * 1.1, .21), at(.485, b * 1.1, .245)], [.01, .008, .002], material("#c9bea3", .1, 5), 6)
    ball(at(.35, .062, .31), .011, material("#0c0a09", 0, 1, .2))
    tube([at(-.36, 0, .33), at(-.42, .02, .26), at(-.41, .03, .2)], [.01, .007, .012], dark, 6)


def wolf(frame):
    coat, dark, pale = material("#6a645b", .15, 9, bump=.45, stretch=(1, 2.5, 2.5)), material("#3d3934", .3, 14, bump=.5), material("#968d7e", .2, 14, bump=.4)
    f, s = Vector((.7071, .7071, 0)), Vector((.7071, -.7071, 0))
    at = lambda a, b, z: f * a + s * b + Vector((0, 0, z))
    # Cabeça baixa e pescoço grosso, de quem espreita.
    tube([at(-.4, 0, .43), at(-.32, 0, .45), at(-.12, 0, .44), at(.08, 0, .46), at(.22, 0, .5), at(.33, 0, .52), at(.4, 0, .52)],
         [.05, .1, (.09, .1), (.115, .14), (.11, .13), .095, .07], coat, 16)
    ball(at(.4, 0, .53), .08, coat, (1.05, 1.05, .9), .1, 2)
    tube([at(.43, 0, .51), at(.52, 0, .485), at(.58, 0, .475)], [.05, .036, .024], coat, 10)
    ball(at(.59, 0, .485), .016, material("#141210", 0, 1, .4, bump=0), detail=2)
    tube([at(.42, .0, .47), at(.54, 0, .45)], [.04, .02], pale, 8)
    ball(at(.14, 0, .38), .1, pale, (1, .9, .8), .2, 4)
    for b in (-.045, .045):
        mesh([at(.36, b * .5, .58), at(.41, b * 1.5, .57), at(.35, b * 1.5, .68), at(.33, b, .57)], [(0, 1, 2), (1, 3, 2), (3, 0, 2)], dark)
        ball(at(.465, b * 1.05, .535), .01, material("#c79a3a", 0, 1, .2, bump=0), detail=2)
    # Pelo eriçado no lombo.
    for i in range(54):
        t = i / 53
        a = -.3 + .58 * t
        z = .53 + .08 * t
        mesh([at(a - .02, 0, z - .03), at(a + .025, .012, z - .03), at(a - .04, 0, z + .032)], [(0, 1, 2)], dark)
    for a, b, d, high in ((-.31, .07, -.17, .4), (-.29, -.07, .16, .4), (.16, .075, .19, .38), (.19, -.075, -.16, .38)):
        d *= frame
        back = -.05 if a < 0 else .02
        tube([at(a + .02, b, high), at(a + d * .45 - back, b, .23), at(a + d * .8 + back, b, .12), at(a + d, b, .015)], [(.055, .085), .045, .026, .023], coat, 10)
        ball(at(a + d + .02, b, .018), .026, dark, (1.3, 1.1, .7), detail=2)
    tube([at(-.39, 0, .44), at(-.47, .0, .38 + .08 * frame), at(-.55, .0, .27 + .16 * frame), at(-.59, 0, .2 + .2 * frame)], [.03, .05, .045, .008], dark, 10)


def rabbit(frame):
    fur, pale = material("#7d6a54", .3, 40, bump=.8), material("#b8ab98", .2, 30, bump=.6)
    f, s = Vector((.7071, .7071, 0)), Vector((.7071, -.7071, 0))
    up = .05 * frame
    at = lambda a, b, z: f * a + s * b + Vector((0, 0, z + up))
    tube([at(-.13, 0, .08), at(-.08, 0, .1), at(0, 0, .1), at(.07, 0, .11), at(.1, 0, .12)], [.03, .08, .075, .05, .03], fur, 12)
    ball(at(.12, 0, .16), .045, fur, (1.1, 1.1, .95))
    for b in (-.02, .02):
        tube([at(.1, b, .19), at(.08 - .03 * frame, b * 1.3, .25), at(.05 - .06 * frame, b * 1.4, .3 - .03 * frame)], [.01, .016, .004], fur, 6)
        tube([at(.06, b * 1.8, .08), at(.08 + .07 * frame, b * 1.8, .0)], [.016, .011], fur, 6)
        tube([at(-.07, b * 2.6, .07), at(-.05 - .08 * frame, b * 2.6, .0)], [.035, .014], fur, 6)
    ball(at(-.15, 0, .1), .026, pale)
    ball(at(.145, .032, .17), .007, material("#0c0a09", 0, 1, .2))


def fallen(animal, lift):
    """O bicho caído de lado, com as patas para o alto e para longe de quem olha."""
    animal(0)
    bpy.context.view_layer.update()
    turn = Matrix.Translation((0, 0, lift)) @ Matrix.Rotation(math.radians(106), 4, Vector((.7071, .7071, 0)))
    for thing in bpy.context.scene.objects:
        if thing.type == "MESH":
            thing.matrix_world = turn @ thing.matrix_world


def skin(size, color, seed=3, wide=.72):
    """Pele aberta no chão, com o lado de dentro para cima e a beirada de pelo."""
    for scale, tone, z in ((1.0, color, .006), (.9, "#a98f6e", .012)):
        ring = []
        for i in range(28):
            a = math.tau * i / 28
            # Quatro pontas, onde ficavam as patas.
            r = size * scale * (1 + .3 * max(0, math.cos(4 * (a - .785))) ** 3 + .05 * math.sin(a * 5 + seed))
            ring.append((r * math.cos(a), r * wide * math.sin(a), z))
        mesh([(0, 0, z + .006), *ring], [(0, i + 1, (i + 1) % 28 + 1) for i in range(28)], material(tone, .3, 22, bump=.6))


def dressed(is_boar):
    """A carne já separada em cima da própria pele."""
    size, color = (.34, "#4a3a2e") if is_boar else (.19, "#7d6a54")
    skin(size, color)
    red, bone = material("#7c3a30", .3, 12, .55, bump=.4), material("#c4b698", .15, 10, .7)
    for x, y, r in ((-.12, .03, .085), (.07, -.05, .09), (.1, .09, .06)) if is_boar else ((-.03, 0, .05), (.05, .02, .036)):
        ball((x, y, r * .7), r, red, (1.25, .85, .75), .15, int(r * 100))
        tube([(x + r * .6, y, r * .7), (x + r * 1.7, y + .01, r * .75)], r * .17, bone, 8)


def stretched_hide():
    """A pele presa por estacas, para raspar."""
    skin(.3, "#5e4633", 5, .8)
    wood = material("#6d5338", .3, 10)
    for i in range(8):
        a = math.tau * (i + .5) / 8 if i % 2 else math.tau * i / 8
        x, y = .33 * math.cos(a), .27 * math.sin(a)
        tube([(x, y, 0), (x * 1.05, y * 1.05, .07)], [.012, .015], wood, 6)


def wolf_den():
    """Toca cavada no barranco: a boca escura sob uma laje, terra revirada na entrada e ossos velhos."""
    earth, dark, bone = material("#5a4836", .35, 9, bump=.9), material("#120e0b", .05, 4, 1, bump=0), material("#b9ad93", .15, 10, .7)
    f, s = Vector((.7071, -.7071, 0)), Vector((.7071, .7071, 0))
    at = lambda a, b, z: f * a + s * b + Vector((0, 0, z))
    ball(at(-.2, 0, .02), .4, earth, (1, 1.15, .72), .2, 6)
    ball(at(.05, 0, .07), .19, dark, (1.15, 1.15, .82), .04, 1)
    rock(at(-.02, .02, .27), .2, (1.1, 1.45, .42), 21, "#77726a")
    rock(at(.08, -.27, .07), .12, (1, .9, 1), 22, "#6f6a62")
    rock(at(.06, .28, .06), .1, (1, 1, .95), 23, "#7d776d")
    ball(at(.33, .02, -.01), .19, earth, (1.1, 1.35, .22), .3, 7)
    for a, b, turn, long in ((.36, .1, .5, .11), (.42, -.09, 2.2, .09), (.28, -.16, 1.2, .07)):
        way = Vector((math.cos(turn), math.sin(turn), 0)) * long / 2
        tube([at(a, b, .045) - way, at(a, b, .05) + way], .011, bone, 7)
        for end in (-1, 1):
            ball(at(a, b, .048) + way * end, .018, bone, detail=2)


def tuft(seed, color, flower=None):
    """Touceira de capim; flower acrescenta poucas flores miúdas."""
    rng = random.Random(seed)
    vertices, faces, tones = [], [], []
    for _ in range(46):
        a, r = rng.uniform(0, math.tau), .12 * math.sqrt(rng.random())
        foot = Vector((r * math.cos(a), r * math.sin(a), 0))
        lean = Vector((math.cos(a), math.sin(a), 0)) * rng.uniform(.02, .11) + Vector((.02, .02, 0))
        tall, k = rng.uniform(.06, .19), len(vertices)
        side = Vector((.7071, .7071, 0)) * .009
        vertices += [foot - side, foot + side, foot + lean * .4 + Vector((0, 0, tall * .65)) + side * .6, foot + lean + Vector((0, 0, tall))]
        faces.append((k, k + 1, k + 2, k + 3))
        v = rng.uniform(.7, 1.3)
        tones += [(v * .5,) * 3, (v * .5,) * 3, (v,) * 3, (v * 1.25,) * 3]
    mesh(vertices, faces, material(color, .15, 3, bump=0, use_tone=True), tones)
    if flower:
        for _ in range(5):
            a, r = rng.uniform(0, math.tau), .13 * math.sqrt(rng.random())
            ball((r * math.cos(a), r * math.sin(a), rng.uniform(.1, .17)), .015, material(flower, .1, 3, bump=0), (1, 1, .6), detail=2)


def berry():
    fruit = material("#7a1f2c", .2, 6, .35, bump=0)
    for x, y, z in ((-.03, .0, .02), (.03, .01, .015), (.0, -.03, .05)):
        ball((x, y, z), .026, fruit, detail=2)


def fish():
    """Peixe inteiro, virado para a esquerda da tela."""
    f = Vector((-.7071, -.7071, 0))
    at = lambda a, z: f * a + Vector((0, 0, z))
    scales, dark = material("#7d8b8f", .3, 30, .35, bump=.5), material("#465459", .3, 20, .4, bump=.3)
    tube([at(-.16, 0), at(-.08, .005), at(.02, .01), at(.12, .005), at(.19, -.005)], [(.008, .02), (.018, .042), (.028, .062), (.026, .052), (.008, .012)], scales, 14)
    mesh([at(-.14, 0), at(-.24, .07), at(-.21, 0), at(-.24, -.07)], [(0, 1, 2), (0, 2, 3)], dark)
    mesh([at(.06, .06), at(-.02, .105), at(-.07, .035)], [(0, 1, 2)], dark)
    ball(at(.14, .012) + Vector((.7071, -.7071, 0)) * .024, .008, material("#0d0f10", 0, 1, .2, bump=0), detail=2)


def fish_basket():
    basket(False)
    scales, dark = material("#7d8b8f", .3, 30, .35, bump=.5), material("#465459", .3, 20, .4)
    for x, y, a in ((-.04, -.03, .3), (.05, -.02, 1.2), (.0, .05, -.5)):
        w = Vector((math.cos(a), math.sin(a), 0))
        c = Vector((x, y, .19))
        tube([c - w * .11 + Vector((0, 0, .02)), c - w * .04 + Vector((0, 0, .02)), c + w * .05, c + w * .12], [.008, .03, .034, .006], scales, 10)
        n = Vector((-w.y, w.x, 0))
        mesh([c - w * .1 + Vector((0, 0, .02)), c - w * .16 + n * .04 + Vector((0, 0, .04)), c - w * .16 - n * .04 + Vector((0, 0, .03))], [(0, 1, 2)], dark)


def bucket(has_water):
    """Balde de aduelas com alça de corda."""
    staves = material("#7a5f40", .35, 7, bump=.5, stretch=(5, 5, .8))
    tube([(0, 0, 0), (0, 0, .11), (0, 0, .22)], [.095, .112, .13], staves, 20, False)
    for z, r in ((.05, .105), (.18, .127)):
        tube([(0, 0, z - .012), (0, 0, z + .012)], r + .003, material("#3f3d3b", .3, 8, .5), 20, False)
    level = .195 if has_water else .05
    tube([(0, 0, level), (0, 0, level + .004)], .12 if has_water else .098, material("#4d8194" if has_water else "#3b2d1f", .2, 4, .08 if has_water else .9, bump=0), 20)
    tube([(.128 * math.cos(a), 0, .2 + .17 * math.sin(a)) for a in np.linspace(0, math.pi, 13)], .011, material("#a08a63", .3, 30, bump=.6), 8)


def waterskin():
    """Cantil de couro com rolha e alça, para quem ainda não tem balde."""
    hide = material("#6e4a2f", .35, 9, .6, bump=.4)
    ball((0, 0, .1), .105, hide, (1.05, .62, .95), .06, 3)
    tube([(.03, 0, .17), (.07, 0, .23), (.085, 0, .26)], [.04, .026, .024], hide, 12)
    tube([(.085, 0, .255), (.097, 0, .29)], .017, material("#b0966b", .3, 12), 10)
    tube([(.06, 0, .22), (0, 0, .33), (-.08, 0, .27), (-.1, 0, .13)], .009, material("#3b2a1c", .3, 12), 8)


def eggs():
    basket(False)
    shell = [material(c, .08, 5, .5, bump=0) for c in ("#d8c3a2", "#c9a987", "#e2d6c0")]
    for i, (x, y) in enumerate(((-.05, -.03), (.04, -.05), (.06, .04), (-.03, .06), (0, 0))):
        ball((x, y, .165 + (.03 if i == 4 else 0)), .04, shell[i % 3], (1, .85, .85), detail=2)


def meat():
    """Quarto de caça com o osso à mostra, sobre um pedaço de couro."""
    ball((0, 0, .015), .15, material("#6b513a", .3, 14, bump=.6), (1.1, .8, .12), .2, 4)
    ball((-.02, 0, .07), .085, material("#7c3a30", .3, 12, .55, bump=.4), (1.25, .85, .8), .15, 2)
    tube([(.05, 0, .07), (.17, .01, .08)], .016, material("#c4b698", .15, 10, .7), 8)
    ball((.18, .01, .08), .025, material("#c4b698", .15, 10, .7), (1, 1.2, 1), detail=2)


def grave():
    """Terra mexida coberta de pedras e uma cruz de galhos amarrados."""
    ball((0, 0, 0), .24, material("#584736", .35, 12, bump=.8), (1, .62, .3), .25, 2)
    rng = random.Random(6)
    for i in range(13):
        a, r = math.tau * i / 9, .2 if i < 9 else .09
        rock((r * math.cos(a), r * .62 * math.sin(a), .05 if i < 9 else .09), rng.uniform(.045, .062), (1, 1, .8), 80 + i, "#77726a")
    wood = material("#6b553c", .35, 10, bump=.6)
    tube([(-.17, 0, 0), (-.175, .005, .28), (-.165, 0, .55)], [.022, .019, .015], wood)
    tube([(-.17, -.15, .4), (-.15, 0, .405), (-.165, .15, .42)], [.014, .017, .013], wood)
    ball((-.158, 0, .405), .027, material("#8d7c5c", .3, 30, bump=.8), (1, 1, .9))


def hull(missing=(), torn=0):
    """Casco de proa para cima e à direita, o rumo da chegada. missing: tábuas que faltam, como (lado, fiada, começo, fim), de 0 a 1."""
    rng = random.Random(4)
    strakes = [material(c, .35, 6, bump=.6, stretch=(6, .7, 6)) for c in ("#5f4a36", "#6d553d", "#554230", "#665039", "#74593f")]
    beam, rope = material("#46372a", .3, 8, bump=.5), material("#8d7c5c", .2, 20)
    stern, prow = -1.15, 1.3

    def rib(t, v):
        """Ponto do casco: t vai da popa à proa, e v, da água à borda."""
        y = stern + (prow - stern) * t
        wide = .43 * (math.sin(math.pi * min(1, .3 + t * .72)) ** .75 if t < 1 else 0) * (1 - max(0, t - .72) ** 1.3 * 3.6)
        rim = .3 + .2 * max(0, t - .45) ** 2 * 3 + .1 * max(0, .25 - t) * 2
        return Vector((max(.012, wide * (.62 + .38 * v ** .7)), y + .1 * v * (t > .97), -.03 + (rim + .03) * v))

    steps, planks = 26, 5
    for side in (-1, 1):
        for p in range(planks):
            low, high = p / planks, (p + 1.12) / planks
            holes = sorted((start, end) for s, row, start, end in missing if (s, row) == (side, p))
            at = 0
            for start, end in [*holes, (1, 1)]:
                if start - at > 1 / steps:
                    span = range(round(at * steps), round(start * steps) + 1)
                    cloth([[Vector((side * (q.x + .012 * (1 - k)), q.y, q.z)) for q in (rib(i / steps, min(1, low + (high - low) * k)) for i in span)] for k in (0, 1)], strakes[p], .022)
                at = end
        if not any(s == side and row == planks - 1 for s, row, *_ in missing):
            tube([Vector((side * q.x, q.y, q.z + .012)) for q in (rib(i / steps, 1) for i in range(steps + 1))], .024, beam, 8)
    # As cavernas só aparecem onde falta tábua.
    if missing:
        for i in range(8):
            t = .1 + i * .11
            tube([Vector((side * q.x * .96, q.y, q.z)) for side, vs in ((-1, (1, .75, .5, .25, 0)), (1, (0, .25, .5, .75, 1))) for q in (rib(t, v) for v in vs)], .022, beam, 6)
    # Popa reta, quilha da proa, fundo, cavernas e bancos.
    back = [rib(0, v) for v in (0, .5, 1)]
    mesh([Vector((q.x * sx, q.y, q.z)) for sx in (-1, 1) for q in back], [(0, 1, 4, 3), (1, 2, 5, 4)], material("#5a4734", .35, 6, bump=.5, stretch=(.7, 6, 6)))
    tube([(0, prow - .02, -.03), (0, prow + .07, .3), (0, prow + .1, .56)], [.035, .03, .025], beam)
    for i in range(9):
        t = .06 + i * .1
        q = rib(t, .1)
        box((0, q.y, .06), (q.x * 1.86, .22, .025), strakes[i % 5])
    for t in (.16, .36, .56, .76)[torn:]:
        q = rib(t, .72)
        box((0, q.y, q.z), (q.x * 1.98, .13, .03), strakes[4])
    return strakes, beam, rope, prow


def rigging(beam, rope, prow, mast=.28):
    """Mastro, verga e vela remendada, meio recolhida, com os cabos."""
    tube([(0, mast, .04), (0, mast, 1.72)], [.034, .02], beam)
    tube([(.02, mast - .5, 1.33), (.03, mast + .62, 1.68)], .017, beam)
    canvas = material("#a99a7c", .2, 5, bump=.35)
    grid = []
    for i in range(16):
        v = i / 15
        row = []
        for j in range(16):
            u = j / 15
            y = mast - .5 + 1.12 * u + .1 * v * (1 - u)
            high = 1.33 + .35 * u
            z = high - v * (high - .62)
            belly = .2 * math.sin(math.pi * u) * math.sin(math.pi * min(1, v * .9 + .1)) + .012 * math.sin(u * 23 + v * 3)
            row.append(Vector((.03 + belly, y, z)))
        grid.append(row)
    cloth(grid, canvas, .008)
    patch = [[grid[r][c] + Vector((.012, 0, 0)) for c in range(9, 13)] for r in range(8, 12)]
    cloth(patch, material("#8b7653", .25, 9, bump=.4), .006)
    for y, foot in ((mast + .02, prow), (mast, -.75)):
        tube([(0, y, 1.68), (0, foot, .42)], .006, rope, 5)


def boat():
    """Barco a remo e vela."""
    strakes, beam, rope, prow = hull()
    rigging(beam, rope, prow)
    # Carga da viagem: baú, barril, saco e remos.
    box((.05, -.93, .2), (.34, .24, .2), material("#54402d", .3, 7, bump=.5))
    for y in (-1.0, -.86):
        box((.05, y, .2), (.35, .025, .21), material("#3f3d3b", .3, 8, .5))
    ball((-.2, .75, .2), .13, material("#92805f", .2, 14, bump=.5), (1, 1, 1.1), .15, 3)
    for side in (-1, 1):
        tube([(side * .3, -.7, .33), (side * .26, .55, .36)], .014, strakes[4], 8)
        box((side * .305, -.82, .325), (.07, .3, .015), strakes[4])


def lean(turn, shift=(0, 0, 0)):
    """Inclina tudo o que já está na cena."""
    bpy.context.view_layer.update()
    for thing in bpy.data.objects:
        if thing.type == "MESH" and thing.parent is None:
            thing.matrix_world = Matrix.Translation(shift) @ turn @ thing.matrix_world


def rags(mast, beam, rope):
    """O que a tempestade deixou: meia verga e a vela em tiras."""
    tube([(.02, mast - .42, 1.1), (.03, mast + .3, 1.34)], .017, beam)
    canvas = material("#948668", .2, 5, bump=.35)
    for i, (start, length) in enumerate(((-.38, .62), (-.2, .34), (-.02, .74), (.14, .27))):
        top = 1.12 + .33 * (start + .4)
        cloth([[Vector((.03 + .13 * math.sin(v * 2.6 + i) * v, mast + start + u * .13 * (1 - v * .45) + .1 * v, top - v * length)) for u in (0, .5, 1)]
               for v in (k / 9 for k in range(10))], canvas, .007)
    tube([(0, mast + .02, 1.3), (.2, mast + .3, .8), (.36, mast + .5, .34)], .006, rope, 5)


def boat_adrift():
    """O mesmo barco depois da tempestade: adernado, com o mastro partido e a vela rasgada."""
    strakes, beam, rope, prow = hull(((1, 4, .3, .52),))
    mast = .28
    tube([(0, mast, .04), (.02, mast, 1.4)], [.034, .026], beam)
    rags(mast, beam, rope)
    box((.05, -.93, .2), (.34, .24, .2), material("#54402d", .3, 7, bump=.5))
    lean(Matrix.Rotation(math.radians(9), 4, "Y") @ Matrix.Rotation(math.radians(-4), 4, "X"))


def wreck(stage=2, is_bare=False):
    """O casco aberto na praia. stage: 2 inteiro, 1 com metade das tábuas tiradas, 0 só com a quilha e as cavernas."""
    holes = [(1, 2, .17, .37), (1, 3, .12, .43), (1, 4, .2, .36), (-1, 4, .55, .8)]
    if stage < 2:
        holes = [(side, row, .0 if row > 2 else .3, .78 if row > 2 else .66) for side in (-1, 1) for row in (1, 2, 3, 4)]
    if stage < 1:
        holes = [(side, row, 0, 1) for side in (-1, 1) for row in (1, 2, 3, 4)]
    strakes, beam, rope, prow = hull(holes, torn=2 - stage)
    mast = .28
    tube([(0, mast, .04), (.02, mast + .01, .62)], [.034, .03], beam)
    lean(Matrix.Rotation(math.radians(17), 4, "Y") @ Matrix.Rotation(math.radians(-5), 4, "X"), (0, 0, .02))
    if stage == 2:
        # O mastro caído sobre a borda, com o que sobrou da vela.
        tube([(.12, .34, .5), (.62, -.5, .06)], [.03, .02], beam)
        cloth([[Vector((.2 + .42 * u + .05 * math.sin(v * 7), .26 - .74 * u + .3 * v, .44 - .37 * u - .3 * v * (1 - u) + .015 * math.sin(u * 17 + v * 5))) for u in (k / 8 for k in range(9))]
               for v in (k / 5 for k in range(6))], material("#948668", .2, 5, bump=.35), .008)
    if is_bare:
        # O inverno soltou a tábua da proa: ela pende para fora, com o nome antigo à mostra.
        prow_plank(Matrix.Translation((.6, .62, .06)) @ Matrix.Rotation(math.radians(10), 4, "Z") @ Matrix.Rotation(math.radians(-12), 4, "Y") @ Matrix.Rotation(math.radians(7), 4, "X") @ Matrix.Scale(.9, 4))
        tube([(.42, 1.02, .52), (.5, 1.06, .44), (.55, 1.0, .36)], .012, rope, 6)
    rng = random.Random(9)
    for i in range((2 - stage) * 2 + 3):
        x, y, turn = rng.uniform(.5, .82) * (1 if i % 3 else -1), rng.uniform(-.95, .6), rng.uniform(0, math.pi)
        tube([(x - .19 * math.cos(turn), y - .19 * math.sin(turn), .02), (x + .19 * math.cos(turn), y + .19 * math.sin(turn), .03)], .022, strakes[i % 5], 5)


def reef():
    """As pedras em que o barco bateu, na mesma posição do casco: ficam na praia mesmo depois da última tábua."""
    wet, weed = "#5d5b55", "#4b4c42"
    rock((.8, -.3, .05), .29, (1.1, .9, .9), 31, wet, weed)
    rock((1.08, -.02, .0), .18, (1.2, 1, .7), 33, wet, weed)
    rock((.78, -.78, .0), .2, (1, 1.1, .7), 32, wet, weed)
    rock((1.2, -.5, -.02), .15, (1, 1, .7), 34, wet, weed)
    rock((-.98, .0, .0), .2, (1, 1.2, .7), 35, wet, weed)


def vow(stage=1):
    """A tábua gravada com a promessa, em dois paus fincados, com pedras no pé."""
    post, plank = material("#4d3d2e", .3, 8, bump=.6), material("#86694a", .3, 6, bump=.5, stretch=(6, .8, 6))
    for y in (-.2, .2):
        tube([(0, y, 0), (.01, y * 1.03, .62)], [.032, .026], post)
    box((.015, 0, .45), (.045, .56, .24), plank)
    carved = material("#33281e", .2, 8)
    for row, (start, end) in enumerate(((-.2, .19), (-.17, .21), (-.2, .06))):
        at = start
        rng = random.Random(row)
        while at < end:
            wide = rng.uniform(.025, .06)
            box((.04, at + wide / 2, .52 - row * .065), (.008, wide, .02), carved)
            at += wide + .02
    for i, (x, y) in enumerate(((.08, -.24), (-.06, -.17), (.09, .16), (-.05, .25))):
        rock((x, y, .02), .05, (1, 1, .7), 80 + i, "#77726a", None)


FONT = OUT.parent / "fonts" / "cinzel_600.woff2"


def carve(words, middle, tall, mat, lay):
    """Letras gravadas, em malha. lay leva cada ponto (ao longo, altura) para a superfície; middle é o meio da palavra."""
    letters = bpy.data.curves.new("words", "FONT")
    letters.body, letters.size, letters.font = words, tall, bpy.data.fonts.load(str(FONT))
    letters.resolution_u = 2
    shape = bpy.data.objects.new("words", letters)
    bpy.context.scene.collection.objects.link(shape)
    bpy.context.view_layer.update()
    flat = shape.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    outline, faces = [(v.co.x, v.co.y) for v in flat.vertices], [tuple(f.vertices) for f in flat.polygons]
    bpy.data.objects.remove(shape)
    wide = max(x for x, _ in outline)
    mesh([lay(middle[0] + x - wide / 2, middle[1] + y) for x, y in outline], faces, mat)


def relic_paper(on_sand=False):
    """O papel dos náufragos: na areia, debaixo de uma pedra; junto do fogo, em cima de um caixote virado."""
    lift = .0 if on_sand else .24
    if not on_sand:
        crate_box(.24, None)
    sheet = material("#d9caa2", .2, 9, bump=.2)
    grid = [[Vector((-.13 + .26 * u, -.18 + .36 * v, lift + .012 + .02 * math.sin(u * 5 + v * 3) ** 2 + .05 * max(0, u - .75) * 4 * v)) for v in (k / 8 for k in range(9))] for u in (k / 8 for k in range(9))]
    cloth(grid, sheet, .004)
    ink = material("#3b2f24", .1, 8)
    for row in range(5):
        box((-.09 + row * .035, -.02 + .01 * (row % 2), lift + .034), (.008, .2 - .05 * (row == 4), .004), ink)
    rock((.07, .1, lift + .045), .06, (1, 1, .7), 91, "#77726a", None)
    if on_sand:
        for i, (x, y) in enumerate(((-.2, -.2), (.2, -.12))):
            rock((x, y, .01), .035, (1, 1, .6), 92 + i, "#8b8374", None)


def street_sign():
    """Placa da rua: um esteio com pedras no pé e uma tábua de ponta cortada, com o nome gravado em traços."""
    post, plank, carved = material("#5c4833", .35, 9, bump=.5), material("#96764f", .35, 8, bump=.45, stretch=(6, .8, 6)), material("#2c2119", .1, 6)
    tube([(0, 0, -.02), (.004, 0, .3), (0, .004, .64)], [.03, .027, .023], post, 8)
    box((.03, .02, .53), (.024, .42, .12), plank)
    tip = [(x, y, z) for x in (.018, .042) for y, z in ((.23, .47), (.23, .59), (.31, .53))]
    mesh(tip, [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], plank)
    at = -.15
    for tall, wide in ((.06, .035), (.04, .03), (.04, .026), (0, .03), (.06, .036), (.04, .03), (.04, .024), (.04, .034), (.04, .028)):
        if tall:
            box((.044, at + wide / 2, .505 + tall / 2), (.006, wide * .72, tall), carved)
        at += wide + .008
    for y in (-.012, .03):
        ball((.046, y - .16, .53), .008, material("#3a3632", .2, 20), detail=1)
    for i, (x, y) in enumerate(((.05, -.05), (-.05, .03), (.03, .07))):
        rock((x, y, .015), .045, (1, 1, .7), 60 + i, "#77726a", None)


def crate_box(tall, inside):
    """Caixote de tábuas, com a boca para cima; inside é o que se vê dentro, e nulo quando ele está virado."""
    wood, dark = material("#8a6f4f", .4, 6, bump=.5, stretch=(6, .8, 6)), material("#5f4a35", .4, 6, bump=.5)
    for side in (-1, 1):
        for row in range(2):
            z = tall * (.27 + .47 * row)
            box((side * .17, 0, z), (.025, .46, tall * .42), wood)
            box((0, side * .225, z), (.34, .025, tall * .42), wood)
        for end in (-1, 1):
            box((side * .188, end * .2, tall / 2), (.02, .05, tall), dark)
    if inside is None:
        for i in range(4):
            box((-.135 + i * .09, 0, tall), (.082, .47, .022), wood)
    else:
        box((0, 0, .02), (.32, .44, .02), dark)


def relic_crate():
    """O caixote do porto, aberto: palha, a tampa encostada e nada mais."""
    crate_box(.26, True)
    rng, straw = random.Random(5), material("#c2a964", .3, 14, bump=.3)
    for _ in range(60):
        x, y, a = rng.uniform(-.12, .12), rng.uniform(-.18, .18), rng.uniform(0, math.tau)
        tube([(x, y, .13 + rng.uniform(0, .07)), (x + .09 * math.cos(a), y + .09 * math.sin(a), .14 + rng.uniform(0, .1))], .005, straw, 4)
    lid = material("#94785a", .4, 6, bump=.5, stretch=(6, .8, 6))
    for i in range(3):
        box((.27 + i * .035, .02, .05 + i * .085), (.022, .46, .082), lid, tilt=(-.38, 0, .92))
    ink = material("#2f251c", .1, 8)
    carve("Ferramentas", (.02, .1), .075, ink, lambda y, z: Vector((.33 + (z - .06) * -.0 + .02, y, z)))


def prow_plank(move):
    """A tábua da proa com o nome antigo; por cima dela, só restos da demão de tinta."""
    known = set(bpy.data.objects)
    plank, paint = material("#a98d66", .4, 7, bump=.5, stretch=(6, .8, 6)), material("#2f2a26", .35, 7, bump=.4)
    for row in range(2):
        box((0, 0, .08 + row * .155), (.035, .98 - .05 * row, .15), plank)
    # O que sobrou da tinta, nas pontas e em cima.
    for y, z, wide, tall in ((-.44, .16, .1, .3), (.45, .11, .07, .2), (.05, .305, .7, .03), (-.1, .02, .5, .025)):
        box((.02, y, z), (.008, wide, tall), paint)
    carve("Regresso", (0, .11), .2, material("#2a1f17", .1, 8), lambda y, z: Vector((.022, y, z)))
    bpy.context.view_layer.update()
    for thing in set(bpy.data.objects) - known:
        thing.matrix_world = move @ thing.matrix_world


def relic_prow():
    """A tábua da proa guardada junto do fogo, apoiada em duas pedras."""
    prow_plank(Matrix.Translation((0, 0, .08)) @ Matrix.Rotation(math.radians(-14), 4, "Y"))
    for i, y in enumerate((-.3, .3)):
        rock((-.02, y, .04), .085, (1, 1, .8), 95 + i, "#77726a", None)


def relic_board():
    """A tábua de quem viveu aqui antes: escura de velha, torta, com seis nomes, dois riscos e lenha seca coberta com casca."""
    post, plank = material("#4a453c", .35, 8, bump=.7), material("#7d776a", .4, 6, bump=.7, stretch=(6, .8, 6))
    for y in (-.22, .2):
        tube([(0, y, -.02), (-.02, y + .02, .7)], [.036, .026], post)
    box((.02, 0, .53), (.04, .6, .2), plank)
    box((.02, .01, .33), (.04, .56, .18), plank)
    cut = material("#2b241c", .1, 8)
    for row, words in enumerate(("Quem vier depois", "ainda acha fogo aqui")):
        carve(words, (0, .56 - row * .07), .06, cut, lambda y, z: Vector((.043, y, z)))
    rng = random.Random(3)
    for i in range(6):
        y, z = -.17 + (i % 3) * .16, .375 - (i // 3) * .07
        box((.043, y, z), (.006, rng.uniform(.08, .12), .02), cut)
    for y in (.24, .265):
        box((.043, y - .0, .33), (.006, .01, .12), cut)
    moss = material("#5a6238", .4, 9, bump=.6)
    for y, z, r in ((-.27, .62, .045), (.1, .63, .035), (-.24, .03, .06), (.2, .03, .05)):
        ball((.0, y, z), r, moss, (1, 1.3, .5), .3)
    # A lenha: três fiadas certas, com casca por cima para a chuva não entrar.
    old, ends = bark("#6b6152"), material("#a89a7e", .3, 16)
    for row, count in enumerate((4, 3, 2)):
        for i in range(count):
            y = -.62 - .105 * (i + row / 2)
            z = .055 + row * .092
            tube([(-.2, y, z), (.2, y, z)], [.054, .05], old, 10)
            tube([(.2, y, z), (.206, y, z)], .043, ends, 10)
    cover = material("#554a3b", .4, 8, bump=.8)
    for side in (-1, 1):
        cloth([[Vector((-.23 + .46 * u, -.777 + side * .24 * v, .36 - .2 * v + .012 * math.sin(u * 9 + v * 4))) for u in (k / 6 for k in range(7))] for v in (k / 4 for k in range(5))], cover, .014)
    # Um toco alto e velho, de outro machado.
    tube([(-.12, .56, -.01), (-.12, .56, .1), (-.13, .55, .33)], [.13, .095, .085], bark("#5a5347"), 14)
    tube([(-.13, .55, .325), (-.13, .55, .34)], .076, material("#7b7361", .3, 14), 14)


def pebbles():
    for i, (x, y, r) in enumerate(((-.07, -.03, .05), (.05, .04, .038), (.07, -.07, .03))):
        rock((x, y, .008), r, (1, 1, .6), 50 + i, "#77726a", None)


def litter(seed):
    """Um monte do que a vila larga no chão: folhas, cavacos, casca, espinha de peixe e um trapo."""
    rng = random.Random(seed)
    ball((0, 0, -.01), .2, material("#6e4f2a", .5, 22, bump=.9), (1.1, .9, .1), .3, seed)
    for i in range(58):
        a, r = rng.uniform(0, math.tau), .27 * math.sqrt(rng.random())
        at = Vector((r * math.cos(a), r * math.sin(a) * .85, .02 + (.27 - r) * .2))
        leaf, turn, size = material(rng.choice(["#7a5a2c", "#8f6a34", "#5f5a32", "#6b4426"]), .3, 9), rng.uniform(0, math.tau), rng.uniform(.03, .05)
        ahead = Vector((math.cos(turn), math.sin(turn), rng.uniform(-.3, .5))) * size
        side = Vector((-math.sin(turn), math.cos(turn), rng.uniform(-.3, .3))) * size * .5
        mesh([at - ahead, at + side, at + ahead, at - side], [(0, 1, 2, 3)], leaf)
    chip = material("#b08a58", .3, 14)
    for _ in range(7):
        a, r = rng.uniform(0, math.tau), rng.uniform(.06, .25)
        box((r * math.cos(a), r * math.sin(a), .04 + (.25 - r) * .18), (.085, .026, .014), chip, turn=rng.uniform(0, math.pi), soft=.003)
    if seed % 2:
        # A espinha: coluna, costelas e cabeça.
        bone = material("#d6cdb4", .15, 10, .6)
        start, along = Vector((-.1, -.14, .065)), Vector((.96, .2, .05))
        tube([start, start + along * .2], .007, bone, 6)
        ball(start, .024, bone, (1.3, .8, .7), detail=2)
        for i in range(5):
            mid, wide = start + along * (.05 + i * .032), Vector((-.2, .96, 0)) * (.04 - i * .005)
            tube([mid - wide, mid + Vector((0, 0, .008)), mid + wide], .0045, bone, 5)
    else:
        rag = material("#8a8064", .25, 9, bump=.5)
        cloth([[Vector((-.13 + u * .24, -.17 + v * .13, .075 + .025 * math.sin(u * 7 + v * 4))) for u in (0, .2, .4, .6, .8, 1)] for v in (0, .33, .66, 1)], rag)


def fire_work():
    """A roda de pedras pela metade, com os gravetos ainda por armar."""
    for i in range(6):
        a = math.tau * i / 9
        rock((.23 * math.cos(a), .23 * math.sin(a), .03), .062, (1, 1, .85), 60 + i, "#67625b", None)
    ball((0, 0, 0), .17, material("#4b3d2c", .4, 20, bump=.8), (1, 1, .1), .2)
    wood = bark("#5f4c3a")
    for i, (x, y) in enumerate(((-.03, -.05), (.03, .03), (-.02, .08))):
        tube([(x - .13, y, .03), (x + .13, y + .03, .035 + .02 * (i % 2))], [.022, .017], wood, 8)


def camp_mark():
    """Estaca com um pano amarrado, no lugar escolhido para o acampamento."""
    tube([(0, 0, -.01), (.01, 0, .4), (0, .01, .78)], [.026, .023, .018], bark("#5f4c3a"), 8)
    grid = []
    for i in range(8):
        u = i / 7
        grid.append([Vector((.02 + .3 * u, .03 * math.sin(u * 6 + v * 2), .74 - .2 * v * (1 - .25 * u) - .07 * u * u)) for v in (0, .33, .66, 1)])
    cloth(grid, material("#8a3f34", .2, 9, bump=.3), .006)
    for i in range(3):
        a = math.tau * i / 3
        rock((.06 * math.cos(a), .06 * math.sin(a), .015), .04, (1, 1, .8), 70 + i, "#67625b", None)


def fire_ring():
    """Pedras e lenha queimada; as chamas são pintadas por cima."""
    for i in range(9):
        a = math.tau * i / 9
        rock((.23 * math.cos(a), .23 * math.sin(a), .03), .062, (1, 1, .85), 60 + i, "#67625b", None)
    ball((0, 0, 0), .17, material("#1d1916", .4, 20, bump=.8), (1, 1, .18), .2)
    char = material("#2b221b", .5, 12, bump=.8)
    for a in (.3, 1.4, 2.5, 3.6, 4.7, 5.8):
        tube([(.17 * math.cos(a), .17 * math.sin(a), .02), (.02 * math.cos(a), .02 * math.sin(a), .16)], [.026, .018], char, 8)


def torch(stage=1):
    """Tocha alta: um poste calçado com pedras e, no fim da obra, a cesta de ferro com lenha."""
    rng = random.Random(23)
    wood = material("#5d4a39", .4, 9, bump=.7)
    tube([(0, 0, 0), (.015, 0, .55), (0, .01, 1.05 if stage else .7)], [.045, .04, .034], wood, 8)
    for i in range(5):
        angle = i * math.tau / 5
        rock((math.cos(angle) * .1, math.sin(angle) * .1, .03), .065, (1, 1, .8), i + 3, "#67625b", None)
    if stage == 0:
        return
    iron = material("#2f2b28", .3, 14, bump=.4)
    for i in range(6):
        angle = i * math.tau / 6
        dx, dy = math.cos(angle), math.sin(angle)
        tube([(dx * .03, dy * .03, 1.0), (dx * .09, dy * .09, 1.08), (dx * .1, dy * .1, 1.2)], .012, iron, 6)
    for i in range(4):
        angle = rng.uniform(0, math.tau)
        tube([(-math.cos(angle) * .07, -math.sin(angle) * .07, 1.07), (math.cos(angle) * .07, math.sin(angle) * .07, 1.18)], .024, wood, 6)


def flames():
    """Pinta três quadros de chama sobre a lenha."""
    from PIL import Image
    base = Image.open(OUT / "fire_out.png")
    w, h = base.size
    for frame in range(3):
        layer = np.zeros((h, w, 4), np.uint8)
        for y in range(h):
            up = (117 - y) / 104
            if not 0 <= up <= 1:
                continue
            for x in range(w):
                wave = noise.noise(Vector((frame * 7.3, up * 2.6 - frame * 1.9, 1))) * .5 * up
                u = (x - w / 2) / 34 + wave
                tongue = noise.noise(Vector((u * 2.6, up * 2.2 - frame * 2.1, frame * 3.7)))
                heat = 1.05 - abs(u) * (1.05 + 1.1 * up) - up * .95 - max(0, .16 - up) * 6 * (.35 + abs(u)) + tongue * .75 * (.35 + up)
                if heat <= 0:
                    continue
                k = min(1, heat * 1.5)
                layer[y, x] = (255, int(70 + 165 * k ** 1.1), int(18 + 130 * max(0, k - .55) * 1.6), int(255 * min(1, heat * 3.2) ** 1.2))
        Image.fromarray(layer).save(OUT / f"flame_{frame}.png")
        Image.alpha_composite(base, Image.fromarray(layer)).save(OUT / f"fire_{frame}.png")


def hen(frame, plumage="#8a4a28", tail="#3a2a22"):
    """Galinha virada para a direita da tela; no segundo quadro ela cisca."""
    feather, dark = material(plumage, .3, 26, bump=.7, stretch=(1, 3, 3)), material(tail, .3, 20, bump=.5)
    red, leg = material("#a2322a", .15, 8, bump=0), material("#b08a4a", .2, 8, bump=0)
    f, s = Vector((.7071, .7071, 0)), Vector((.7071, -.7071, 0))
    at = lambda a, b, z: f * a + s * b + Vector((0, 0, z))
    tube([at(-.13, 0, .2), at(-.08, 0, .18), at(0, 0, .165), at(.07, 0, .18), at(.11, 0, .21)], [.025, .068, .085, .07, .035], feather, 14)
    for b in (-.07, .07):
        ball(at(-.02, b, .18), .055, feather, (1.25, .5, .8), .1, 3)
    for i in range(5):
        tip = at(-.23 - .01 * (i % 2), (i - 2) * .02, .25 + .02 * (2 - abs(i - 2)))
        tube([at(-.11, (i - 2) * .008, .2), tip], [.026, .012], dark, 6)
    neck, beak = (at(.13, 0, .3), .3) if frame == 0 else (at(.22, 0, .08), .07)
    tube([at(.08, 0, .2), (at(.08, 0, .2) + neck) / 2 + Vector((.01, .01, .02)), neck], [.05, .034, .03], feather, 10)
    ball(neck, .034, feather, (1.1, 1, 1), 0, 1)
    ahead = f if frame == 0 else (f * .6 + Vector((0, 0, -.8)))
    tube([neck + ahead * .028, neck + ahead * .065], [.014, .002], leg, 6)
    for i in range(3):
        ball(neck + f * (.018 - .02 * i) + Vector((0, 0, .036 if frame == 0 else .03)), .013, red, detail=2)
    ball(neck + ahead * .02 + Vector((0, 0, -.034)), .012, red, detail=2)
    for b in (-.03, .03):
        tube([at(.0, b, .11), at(.01, b, 0)], .008, leg, 6)
        tube([at(-.015, b, .006), at(.045, b, .006)], .007, leg, 6)


def pig(frame):
    """Porco de criação: mais claro e redondo que o javali, com manchas e orelha caída."""
    skin, spot = material("#a97f68", .2, 9, bump=.25), material("#463630", .25, 12, bump=.3)
    f, s = Vector((.7071, .7071, 0)), Vector((.7071, -.7071, 0))
    at = lambda a, b, z: f * a + s * b + Vector((0, 0, z))
    tube([at(-.36, 0, .27), at(-.3, 0, .28), at(-.14, 0, .27), at(.06, 0, .275), at(.2, 0, .28), at(.31, 0, .26), at(.4, 0, .22), at(.44, 0, .21)],
         [.05, .135, .17, .175, .145, .105, .058, .05], skin, 18)
    for a, b, z, r in ((-.2, .1, .33, .1), (.02, .12, .28, .08), (-.05, -.02, .39, .09), (.17, .06, .36, .06)):
        ball(at(a, b, z), r, spot, (1, 1, .8), .25, int(a * 50) + 9)
    for a, b, d in ((-.25, .08, -.07), (-.21, -.08, .07), (.13, .08, .07), (.16, -.08, -.07)):
        d *= frame
        tube([at(a, b, .2), at(a + d * .5, b, .1), at(a + d, b, 0)], [.055, .034, .026], skin, 8)
    for b in (-.06, .06):
        mesh([at(.25, b * .7, .36), at(.3, b * 1.7, .35), at(.36, b * 1.5, .25)], [(0, 1, 2)], spot)
    ball(at(.445, 0, .21), .044, material("#8d5f51", .15, 8), (.5, 1, .9), detail=2)
    ball(at(.33, .075, .29), .011, material("#0c0a09", 0, 1, .2, bump=0), detail=2)
    tube([at(-.36, 0, .29), at(-.41, .02, .3), at(-.42, -.01, .26), at(-.4, .01, .24)], .009, skin, 6)


def fence(start, end, is_log, rng, ragged=0.0):
    """Cerca entre dois pontos: varas finas para as galinhas, toras deitadas para os porcos."""
    a, b = Vector((*start, 0)), Vector((*end, 0))
    way = b - a
    wood = [material(c, .3, 8, bump=.6, stretch=(1, 6, 6)) for c in (("#6a5641", "#5d4b39", "#77624a") if is_log else ("#80694c", "#6f5b42", "#8d7655"))]
    posts = max(2, round(way.length / (.47 if is_log else .6)) + 1)
    high = .42 if is_log else .4
    for i in range(posts):
        p = a + way * i / (posts - 1)
        tube([p, p + Vector((rng.uniform(-.01, .01), rng.uniform(-.01, .01), high + rng.uniform(0, .05)))], .036 if is_log else .025, wood[1], 8)
    for z in ((.12, .24, .36) if is_log else (.12, .3)):
        if rng.random() >= ragged:
            lift = Vector((0, 0, z + rng.uniform(-.012, .012)))
            tube([a + lift, a + way * .5 + lift + Vector((0, 0, rng.uniform(-.015, .01))), b + lift], .03 if is_log else .014, wood[0], 8)
    if not is_log:
        count = round(way.length / .062)
        for i in range(count):
            if rng.random() < ragged:
                continue
            p = a + way * (i + .5) / count
            tube([p, p + Vector((rng.uniform(-.012, .012), rng.uniform(-.012, .012), .33 + rng.uniform(-.03, .05)))], .014, rng.choice(wood), 6)


def pen(is_pig, part):
    """Cercado de duas células por duas. part: back (casinha e cerca do fundo), front (cerca da frente e porteira), 0 e 1 (obra)."""
    rng = random.Random(11 if is_pig else 7)
    k = .94
    wood = [material(c, .35, 6, bump=.6, stretch=(6, 6, .7)) for c in ("#73604a", "#665541", "#7e6a50")]
    beam = material("#4d3d2d", .3, 8, bump=.5)
    if part == 0:
        for x, y in [(x, y) for x in (-k, 0, k) for y in (-k, 0, k) if x or y]:
            tube([(x, y, 0), (x, y, .42 + rng.uniform(0, .05))], .03, beam, 8)
        for i in range(5):
            tube([(-.35 + rng.uniform(-.04, .04), -.35 + i * .09, .03 + (i % 2) * .03), (.45, -.3 + i * .09, .03 + (i % 2) * .03)], .034, wood[i % 3], 8)
        return
    if part in ("back", 1):
        fence((-k, k), (k, k), is_pig, rng)
        fence((-k, -k), (-k, k), is_pig, rng)
        # Palha e barro pisado.
        for i in range(70):
            x, y, t = rng.uniform(-.85, .85), rng.uniform(-.85, .85), rng.uniform(0, 3)
            tube([(x, y, .006), (x + .07 * math.cos(t), y + .07 * math.sin(t), .01)], .005, material(rng.choice(["#a08a55", "#8a7647"]), .2, 6, bump=0), 4)
        # A casinha fica no fundo, na célula de trás.
        x0, x1, y0, y1 = (-.86, .0, .18, .86) if is_pig else (-.84, -.12, .2, .84)
        floor, wall = (0, .42) if is_pig else (.16, .5)
        if not is_pig:
            for x in (x0 + .05, x1 - .05):
                for y in (y0 + .05, y1 - .05):
                    tube([(x, y, 0), (x, y, floor + .03)], .03, beam, 8)
        box(((x0 + x1) / 2, (y0 + y1) / 2, floor + .02), (x1 - x0, y1 - y0, .04), wood[0])
        plank_wall((x0, y0, 0), (x1, y0, 0), floor, wall, rng, wood, n=7)
        plank_wall((x1, y0, 0), (x1, y1, 0), floor, wall, rng, wood, lambda t: .2 * (1 - abs(2 * t - 1)), n=7)
        plank_wall((x0, y1, 0), (x1, y1, 0), floor, wall, rng, wood, n=7)
        # A porta dos bichos dá para o terreiro.
        hole = material("#17110d", 0, 1)
        if is_pig:
            box(((x0 + x1) / 2 + .08, y0 - .03, .17), (.36, .02, .32), hole)
        else:
            box(((x0 + x1) / 2 + .1, y0 - .03, floor + .13), (.17, .02, .2), hole)
            box(((x0 + x1) / 2 + .1, y0 - .16, .1), (.32, .14, .02), wood[2], tilt=(0, -.28, -.2))
        if part == "back":
            straw = [material(c, .3, 22, bump=.9, stretch=(9, 1, 1)) for c in ("#8b7443", "#7a663c", "#97814e")]
            middle, ridge = (y0 + y1) / 2, wall + .24
            for side in (-1, 1):
                for r in range(5):
                    for c in range(9):
                        t = (r + .5) / 5
                        x = x0 - .06 + (x1 - x0 + .12) * (c + .5) / 9
                        half = (y1 - y0) / 2 + .1
                        p = Vector((x, middle + side * half * t, ridge + .03 - .3 * t))
                        shade = box(p, (.1, .13, .03), rng.choice(straw), soft=.01)
                        shade.rotation_euler = (-side * .72, 0, rng.uniform(-.09, .09))
            tube([(x0 - .07, middle, ridge + .05), (x1 + .07, middle, ridge + .05)], .035, straw[1], 8)
            trough = material("#5b4a37", .3, 8, bump=.5)
            box((.45, .62, .05), (.5, .16, .08), trough)
            box((.45, .62, .095), (.44, .1, .012), material("#8a7850" if not is_pig else "#5c4a34", .4, 20, bump=.8))
            if is_pig:
                ball((.45, -.2, -.005), .3, material("#40342a", .25, 5, .35, bump=.3), (1.2, .9, .04), .2, 5)
    if part in ("front", 1):
        fence((k, -k), (k, k), is_pig, rng)
        fence((-k, -k), (.2, -k), is_pig, rng)
        for x in (.2, .8):
            tube([(x, -k, 0), (x, -k, .54)], .04, beam, 8)
        fence((.8, -k), (k, -k), is_pig, rng)
        # Porteira com travessa em diagonal.
        if part == "front":
            for z in (.12, .25, .38):
                box((.5, -k - .02, z), (.54, .025, .06), wood[2])
            box((.5, -k - .04, .25), (.58, .02, .05), wood[1], tilt=(.52, 0, .26))


def soil(state):
    """Um quadrado do canteiro. state: 0, terra limpa com restos de capim; 1, revirada em sulcos; 2, restolho da colheita."""
    rng = random.Random(31 + state)
    n, k = 30, .505
    vertices, tones = [], []
    for j in range(n + 1):
        for i in range(n + 1):
            x, y = -k + 2 * k * i / n, -k + 2 * k * j / n
            edge = min(1, (k - max(abs(x), abs(y))) / .07)
            ridge = .5 + .5 * math.cos(math.tau * (y + .008 * math.sin(x * 23)) / (.94 / 3))
            high = (.008 + (.05 * ridge if state == 1 else .022 * ridge if state == 2 else .012) + rng.uniform(-.006, .006)) * edge
            vertices.append((x, y, high))
            v = (.62 + .5 * ridge if state == 1 else .85 + .2 * ridge) * rng.uniform(.86, 1.14)
            tones.append((v,) * 3)
    faces = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(n) for i in range(n)]
    mesh(vertices, faces, material(("#6b5233", "#4c3218", "#5c4526")[state], .35, 14, bump=.8, use_tone=True), tones)
    clod = material(("#5c4a34", "#51391f", "#54432d")[state], .35, 12, bump=.7)
    for i in range((10, 34, 12)[state]):
        ball((rng.uniform(-.42, .42), rng.uniform(-.42, .42), .03 if state == 1 else .015), rng.uniform(.012, .026), clod, (1, 1, .7), .2, i, 2)
    dry = [material(c, .25, 8, bump=0) for c in ("#a08a55", "#8b7848")]
    if state == 2:
        for row, i in CORN_PLACES:
            x, y = i + rng.uniform(-.015, .015), row + rng.uniform(-.015, .015)
            tube([(x, y, .01), (x + rng.uniform(-.02, .02), y, rng.uniform(.05, .11))], .013, dry[0], 6)
    for i in range((14, 4, 34)[state]):
        x, y, t, long = rng.uniform(-.4, .4), rng.uniform(-.4, .4), rng.uniform(0, 3), rng.uniform(.04, .1)
        tube([(x, y, .03), (x + long * math.cos(t), y + long * math.sin(t), .036)], .005, dry[i % 2], 4)
    if state == 0:
        green = [material(c, .3, 9, bump=0) for c in ("#6b7040", "#7a7344")]
        for i in range(26):
            x, y = rng.uniform(-.42, .42), rng.uniform(-.42, .42)
            tube([(x, y, .01), (x + rng.uniform(-.03, .03), y + rng.uniform(-.03, .03), rng.uniform(.05, .1))], [.007, .002], green[i % 2], 4)


# Três fileiras de quatro pés em cada quadrado, no alto dos sulcos.
CORN_PLACES = [(row, i) for row in (-.94 / 3, 0, .94 / 3) for i in (-.345, -.115, .115, .345)]


def corn(stage, seed=0):
    """O milho de um quadrado do canteiro. stage: 0, broto; 1, na altura do joelho; 2, alto e com pendão; 3, seco, no ponto de colher."""
    rng = random.Random(50 + stage * 10 + seed)
    tall, count, long = ((.09, 3, .1), (.27, 6, .24), (.62, 9, .32), (.6, 9, .3))[stage]
    stalk = material(("#7f9a4a", "#6f8b41", "#6d8440", "#a68c50")[stage], .25, 9, bump=.2)
    leaf = material(("#7f9d48", "#5f8038", "#54742f", "#9a8142")[stage], .22, 7, .7, bump=.15, use_tone=True)
    silk, husk = material("#6e4326", .2, 9, bump=0), material("#7f9250" if stage == 2 else "#c0a866", .25, 14, bump=.3)
    kernel, tassel = material("#d0982f", .25, 30, .5, bump=.6), material("#b79a58", .2, 9, bump=0)
    vertices, faces, tones = [], [], []
    for row, i in CORN_PLACES:
        x, y = i + rng.uniform(-.025, .025), row + rng.uniform(-.02, .02)
        high, turn = tall * rng.uniform(.88, 1.1), rng.uniform(0, math.tau)
        sway = (rng.uniform(-.03, .03) * tall / .6, rng.uniform(-.03, .03) * tall / .6)
        at = lambda t: Vector((x + sway[0] * t * t, y + sway[1] * t * t, .03 + high * t))
        if stage:
            tube([at(0), at(.5), at(.92)], [.017 if stage > 1 else .012, .013 if stage > 1 else .009, .006], stalk, 6)
        for n in range(count):
            t = (n + .6) / count * (.86 if stage > 1 else .7)
            a = turn + n * math.pi + rng.uniform(-.45, .45)
            way, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
            reach = long * rng.uniform(.8, 1.12) * (1 - .35 * abs(t - .45))
            wide, droop = .03 * long / .3, (.34 if stage == 3 else .2 if stage == 2 else .12) * reach / .3
            k, foot = len(vertices), at(t)
            for s, w in ((0, .5), (.35, 1), (.7, .75), (1, .02)):
                p = foot + way * reach * s * (.8 if stage == 3 else .92) + Vector((0, 0, reach * .62 * s - droop * 2.4 * s * s))
                p.z = max(p.z, .035)
                vertices += [p - side * wide * w, p + side * wide * w]
                v = rng.uniform(.8, 1.05) * (.62 + .5 * t + .2 * s)
                tones += [(v,) * 3, (v * 1.12,) * 3]
            faces += [(k + q, k + q + 1, k + q + 3, k + q + 2) for q in (0, 2, 4)]
        if stage > 1:
            top = at(.92)
            for n in range(5):
                a = turn + n * 1.26
                tube([top, top + Vector((.03 * math.cos(a), .03 * math.sin(a), .07)), top + Vector((.06 * math.cos(a), .06 * math.sin(a), .1))], [.005, .005, .002], tassel, 4)
            for n in range(2 if stage == 3 or rng.random() < .5 else 1):
                a, foot = turn + n * math.pi + .6, at(.44 + .13 * n)
                tip = foot + Vector((.05 * math.cos(a), .05 * math.sin(a), .1))
                tube([foot, foot.lerp(tip, .5) + Vector((0, 0, .01)), tip], [.014, .027, .012], husk, 8)
                if stage == 3:
                    tube([foot.lerp(tip, .5) + Vector((.012 * math.cos(a), .012 * math.sin(a), .012)), tip + Vector((.004, 0, .012))], [.022, .009], kernel, 8)
                else:
                    tube([tip, tip + Vector((.02 * math.cos(a), .02 * math.sin(a), .015))], [.007, .002], silk, 5)
    mesh(vertices, faces, leaf, tones)


def field_fence(part):
    """Cerca baixa de estacas e cipó, só para o canteiro não ser pisado; aberta na frente. part: back, front, 0 e 1 (obra)."""
    rng = random.Random(23)
    k = .97
    wood = [material(c, .3, 8, bump=.6, stretch=(6, 6, 1)) for c in ("#77624a", "#665339", "#857052")]
    vine = material("#8b7549", .3, 12, bump=.5)

    def side(start, end):
        a, b = Vector((*start, 0)), Vector((*end, 0))
        posts = max(2, round((b - a).length / .32) + 1)
        points = [a.lerp(b, i / (posts - 1)) for i in range(posts)]
        for i, p in enumerate(points):
            tube([p, p + Vector((rng.uniform(-.015, .015), rng.uniform(-.015, .015), .24 + rng.uniform(-.02, .04)))], [.021, .017], wood[i % 3], 7)
        if part == 0:
            return
        for z in (.1, .19):
            line = [p + Vector((0, 0, z + rng.uniform(-.012, .012))) for p in points]
            tube([q for i, p in enumerate(line) for q in ((p,) if i == len(line) - 1 else (p, p.lerp(line[i + 1], .5) - Vector((0, 0, .014))))], .0095, vine, 6)

    if part in ("back", 0, 1):
        side((-k, k), (k, k))
        side((-k, -k), (-k, k))
    if part in ("front", 0, 1):
        side((k, -k), (k, k))
        side((-k, -k), (.18, -k))
        side((.82, -k), (k, -k))
    if part in (0, 1):
        # O capim arrancado fica em montes, e o cipó da cerca, enrolado, à espera.
        for i in range(60):
            x, y, t = .35 + rng.gauss(0, .13), .3 + rng.gauss(0, .13), rng.uniform(0, 3)
            tube([(x, y, .02), (x + .09 * math.cos(t), y + .09 * math.sin(t), .03 + rng.uniform(0, .07))], [.007, .003], material(rng.choice(["#6d7141", "#867b49"]), .2, 6, bump=0), 4)
        if part == 0:
            tube([(-.4 + .1 * math.cos(a), -.35 + .1 * math.sin(a), .02 + a * .003) for a in np.linspace(0, 4 * math.tau, 60)], .011, vine, 6)


def corn_basket(is_seed=False):
    """Cesto com as espigas da colheita ou, na primavera, com o punhado de semente."""
    basket(False)
    rng = random.Random(8)
    if is_seed:
        for i in range(46):
            a, r = rng.uniform(0, math.tau), .1 * math.sqrt(rng.random())
            ball((r * math.cos(a), r * math.sin(a), .125 + (.1 - r) * .3), .013, material(rng.choice(["#cf9a34", "#dcb052", "#b9812a"]), .2, 6, .5, bump=0), (1, 1, .7), detail=2)
        return
    grain, husk = [material(c, .3, 34, .5, bump=.8) for c in ("#d29a30", "#c58826")], material("#bda566", .3, 14, bump=.4)
    for i, (x, y, z, a) in enumerate(((-.05, -.05, .18, .4), (.05, -.04, .19, 1.0), (0, .05, .19, -.3), (-.04, .04, .225, 1.7), (.04, .01, .235, .1))):
        w = Vector((math.cos(a), math.sin(a), .12))
        c = Vector((x, y, z))
        tube([c - w * .1, c - w * .03, c + w * .05, c + w * .11], [.024, .034, .031, .01], grain[i % 2], 10)
        tube([c - w * .15, c - w * .1, c - w * .05], [.007, .024, .035], husk, 8)


DWELLING = (116, 152, 58, 120)

SPRITES = {
    **{f"field_soil_{i}": (72, 44, 36, 24, lambda i=i: soil(i)) for i in range(3)},
    **{f"corn_{i}{'b' if seed else ''}": (80, 92, 40, 70, lambda i=i, seed=seed: corn(i, seed)) for i in range(4) for seed in (0, 1)},
    **{f"field_{name}": (140, 112, 70, 74, lambda part=part: field_fence(part)) for name, part in (("back", "back"), ("front", "front"), ("work_0", 0), ("work_1", 1))},
    "tuft_a": (20, 16, 10, 12, lambda: tuft(1, "#59623a")), "tuft_b": (20, 16, 10, 12, lambda: tuft(2, "#6d6b41")),
    "flowers_a": (24, 18, 12, 13, lambda: tuft(3, "#5c653c", "#b9b3a0")), "flowers_b": (24, 18, 12, 13, lambda: tuft(4, "#656840", "#a68f4a")),
    "litter_a": (44, 32, 22, 18, lambda: litter(5)), "litter_b": (44, 32, 22, 18, lambda: litter(8)),
    "pebbles": (24, 14, 12, 9, pebbles), "fire_out": (32, 40, 16, 30, fire_ring),
    "fire_work": (32, 40, 16, 30, fire_work), "camp_mark": (36, 48, 12, 40, camp_mark), "tent_ground": (80, 66, 40, 46, lambda: tent(0, -1)),
    "pine_a": (56, 84, 26, 74, lambda: pine(1, "#4b6a45")), "pine_b": (56, 84, 26, 74, lambda: pine(7, "#567048", .4, 1.6)),
    "oak": (76, 84, 36, 74, lambda: oak(3, "#74853f")), "bush": (52, 40, 25, 31, bush), "stump": (28, 20, 13, 13, stump),
    "rock_large": (84, 76, 41, 60, rock_large), "rock_small": (68, 48, 33, 34, rock_small),
    **{f"tent_{i}": (80, 66, 40, 46, lambda i=i: tent(i)) for i in range(6)},
    **{f"cabin_{i}": (112, 108, 56, 76, lambda i=i: cabin(i)) for i in range(6)},
    **{f"cabin_work_{i}_{part}": (112, 108, 56, 76, lambda i=i, part=part: cabin(0, i, part)) for i in range(3) for part in SIDES},
    **{f"dw_{form}_{roof}": (*DWELLING, lambda form=form, roof=roof: dwelling(form, roof)) for form in FORMS for roof in ROOFS},
    **{f"dw_{form}_{roof}_{part}": (*DWELLING, lambda form=form, roof=roof, part=part: dwelling_layer(form, roof, part))
       for form in FORMS for roof in ROOFS for part in ("trim", "patch") if (roof, part) != ("thatch", "patch")},
    **{f"dw_{form}_work_{i}_{part}": (*DWELLING, lambda form=form, i=i, part=part: dwelling_works(form, i, part)) for form in ("simple", "family") for i in range(3) for part in SIDES},
    "storehouse": (112, 108, 56, 80, storehouse), "workbench": (76, 60, 38, 40, workbench),
    "home_rug": (112, 92, 48, 52, home_rug), "home_line": (112, 92, 48, 52, home_line), "home_garden": (112, 92, 48, 52, home_garden),
    "sapling": (24, 28, 12, 23, sapling),
    "barrel": (20, 24, 10, 20, barrel), "basket": (24, 20, 12, 15, basket), "logs": (34, 28, 17, 18, logs), "stones": (30, 22, 15, 17, stones),
    "hides": (30, 22, 15, 17, hides),
    **{f"boar_{i}": (60, 44, 27, 36, lambda i=i: boar(i)) for i in range(2)},
    **{f"wolf_{i}": (72, 56, 33, 46, lambda i=i: wolf(i)) for i in range(2)},
    **{f"storehouse_work_{i}": (112, 108, 56, 80, lambda i=i: storehouse(i)) for i in range(6)},
    **{f"tent_work_{i}": (80, 66, 40, 46, lambda i=i: tent(0, i)) for i in range(3)},
    "benches": (60, 46, 30, 30, benches), "bench_a": (62, 46, 31, 27, lambda: bench(True)), "bench_b": (62, 46, 31, 27, lambda: bench(False)),
    **{f"benches_work_{i}": (60, 46, 30, 30, lambda i=i: benches(i)) for i in range(2)},
    **{f"workbench_work_{i}": (76, 60, 38, 40, lambda i=i: workbench(i)) for i in range(2)},
    "tool_rack": (76, 72, 38, 52, tool_rack), **{f"rack_{kind}": (76, 72, 38, 52, lambda kind=kind: racked(kind)) for kind in RACKED},
    **{f"seat_log_{i}": (64, 48, 32, 28, lambda a=a: seat_log(math.radians(135 + a))) for i, a in enumerate(SEAT_LOGS)},
    "market": (84, 84, 42, 60, market), **{f"market_work_{i}": (84, 84, 42, 60, lambda i=i: market(i)) for i in range(2)},
    "workshop": (96, 96, 48, 66, workshop), **{f"workshop_work_{i}": (96, 96, 48, 66, lambda i=i: workshop(i)) for i in range(3)},
    "bank": (96, 100, 48, 72, bank), **{f"bank_work_{i}": (96, 100, 48, 72, lambda i=i: bank(i)) for i in range(3)},
    "workblock": (32, 30, 16, 21, workblock),
    "board": (84, 84, 42, 60, board), **{f"board_{i}": (84, 84, 42, 60, lambda i=i: board(sheets=i)) for i in range(1, 4)}, **{f"board_work_{i}": (84, 84, 42, 60, lambda i=i: board(i)) for i in range(2)},
    "berry": (8, 8, 4, 5, berry), "fish": (28, 16, 14, 8, fish), "grave": (36, 40, 17, 29, grave),
    "fish_basket": (24, 20, 12, 15, fish_basket), "corn": (24, 20, 12, 15, corn_basket), "meat": (24, 20, 12, 15, meat), "boat": (136, 124, 62, 88, boat),
    "boat_adrift": (136, 124, 62, 88, boat_adrift), **{f"wreck_{i}": (136, 124, 62, 88, lambda i=i: wreck(i)) for i in range(3)}, **{f"wreck_{i}_bare": (136, 124, 62, 88, lambda i=i: wreck(i, True)) for i in (1, 2)}, "vow": (44, 46, 22, 36, vow),
    "relic_paper": (40, 38, 20, 24, relic_paper), "relic_paper_sand": (40, 30, 20, 17, lambda: relic_paper(True)), "relic_crate": (48, 40, 24, 25, relic_crate),
    "relic_prow": (68, 58, 34, 38, relic_prow), "relic_board": (96, 82, 42, 54, relic_board), "reef": (136, 124, 62, 88, reef),
    **{f"hen_{i}": (28, 26, 13, 21, lambda i=i: hen(i)) for i in range(2)},
    **{f"hen_pale_{i}": (28, 26, 13, 21, lambda i=i: hen(i, "#b9a98c", "#6b5f50")) for i in range(2)},
    **{f"pig_{i}": (52, 40, 25, 32, lambda i=i: pig(i)) for i in range(2)},
    **{f"{name}_{part}": (140, 112, 70, 74, lambda p=is_pig, q=q: pen(p, q))
       for name, is_pig in (("hen_house", False), ("pig_pen", True)) for part, q in (("back", "back"), ("front", "front"), ("work_0", 0), ("work_1", 1))},
    "eggs": (24, 20, 12, 15, eggs), "torch": (28, 64, 14, 56, torch), "torch_work": (28, 64, 14, 56, lambda: torch(0)),
    "rabbit_down": (40, 30, 19, 20, lambda: fallen(rabbit, .09)), "boar_down": (70, 48, 32, 30, lambda: fallen(boar, .24)),
    "rabbit_dressed": (44, 30, 22, 17, lambda: dressed(False)), "boar_dressed": (76, 48, 38, 27, lambda: dressed(True)),
    "stretched_hide": (72, 48, 36, 27, stretched_hide), "wolf_den": (92, 74, 44, 46, wolf_den), "street_sign": (44, 50, 22, 40, street_sign),
    **{f"rabbit_{i}": (36, 30, 17, 25, lambda i=i: rabbit(i)) for i in range(2)},
}

SPRITES |= landscape.PLANTS | landscape.CREATURES
SPRITES |= {f"wind_tree_{name}": (84, 68, 30, 56, lambda seed=seed: wind_tree(seed)) for seed, name in ((7, "a"), (8, "b"))}

# No inverno, a neve cobre o que olha para cima, e o carvalho perde as folhas.
SPRITES |= {f"{name}_winter": SPRITES[name] for name in
            ("pine_a", "pine_b", "bush", "rock_large", "rock_small", "storehouse", "workbench", "tool_rack", "seat_log_0", "seat_log_1", "seat_log_2", "seat_log_3", "logs", "stones", "stump", "grave", "boat", "vow", "street_sign", "relic_paper", "relic_paper_sand", "relic_crate", "relic_prow", "relic_board", "wreck_1_bare", "wreck_2_bare", "reef", "wreck_0", "wreck_1", "wreck_2",
             *(f"cabin_{i}" for i in range(6)), *(f"{name}_work_{i}_{part}" for name in ("cabin", "dw_simple", "dw_family") for i in range(3) for part in SIDES), *(f"dw_{form}_{roof}" for form in FORMS for roof in ROOFS),
             *(f"tent_{i}" for i in range(6)), *(f"tent_work_{i}" for i in range(3)), *(f"storehouse_work_{i}" for i in range(6)), "workbench_work_0", "workbench_work_1",
             *(f"{name}_{part}" for name in ("hen_house", "pig_pen") for part in ("back", "front", "work_0", "work_1")),
             "market", "market_work_0", "market_work_1", "workshop", "workshop_work_0", "workshop_work_1", "workshop_work_2", "bank", "bank_work_0", "bank_work_1", "bank_work_2", "board", "board_1", "board_2", "board_3", "board_work_0", "board_work_1", "benches", "benches_work_0", "benches_work_1", "bench_a", "bench_b", "torch", "torch_work", "field_soil_0", "field_soil_2", "field_back", "field_front", "field_work_0", "field_work_1", "corn_3", "corn_3b", "home_rug", "home_line", "sapling", "fallen_log", "reeds_a", "reeds_b", "wind_tree_a", "wind_tree_b")}
SPRITES["oak_winter"] = (76, 84, 36, 74, bare_oak)
SPRITES["oak_bare"] = (76, 84, 36, 74, bare_oak)
SPRITES["home_garden_winter"] = (112, 92, 48, 52, lambda: home_garden(True))
SPRITES["oak_autumn"] = (76, 84, 36, 74, lambda: oak(3, "#8a6432", 6500))
SPRITES["bush_autumn"] = (52, 40, 25, 31, lambda: bush("#75683a"))

# Ninguém é mais alto que a porta: o que tem porta ou cobertura cresce, igual nos dois mundos (largura, altura).
GROWN = {
    "dw_": (1.28, 1.5), "cabin_": (1.18, 1.5), "tent_": (1.18, 1.22), "storehouse": (1.24, 1.56), "workshop": (1.12, 1.55), "market": (1.12, 1.62), "bank": (1.12, 1.6),
    "workbench": (1, 1.12), "tool_rack": (1, 1.12), "rack_": (1, 1.12), "board": (1, 1.5), "corn_": (1, 1.45),
}


def size_of(name):
    return next((size for start, size in GROWN.items() if name.startswith(start)), (1, 1))


def framed(name, width, height, ax, ay):
    """O quadro do desenho, maior se ele cresce; o da casa já vem na medida."""
    across, up = (1, 1) if name.startswith("dw_") else size_of(name)
    return math.ceil(width * across), math.ceil(ay * up) + math.ceil((height - ay) * across), math.ceil(ax * across), math.ceil(ay * up)


def grow(name):
    across, up = size_of(name)
    if (across, up) == (1, 1):
        return
    pivot = bpy.data.objects.new("grown", None)
    bpy.context.collection.objects.link(pivot)
    for thing in list(bpy.data.objects):
        if thing is not pivot and thing.parent is None and thing.type not in ("CAMERA", "LIGHT"):
            thing.parent = pivot
    pivot.scale = (across, across, up)


if __name__ == "__main__":
    # Blender keeps its own flags in sys.argv; asset names follow the "--" separator.
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    for name in arguments or SPRITES:
        *frame, draw = SPRITES[name]
        reset()
        WINTER["on"] = name.endswith("_winter")
        draw()
        grow(name)
        render(OUT / f"{name}.png", *framed(name, *frame))
        if name == "fire_out":
            flames()
