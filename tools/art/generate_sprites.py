#!/usr/bin/env python3
"""Gera os SVGs de assets/sprites. Uso: python3 tools/art/generate_sprites.py

Luz vinda da esquerda e de cima. Uma célula do mapa tem 64x32 pixels; o ponto de apoio de cada
desenho é o centro da base, na coordenada informada em Anchors de Sprites.cs.
"""
import math
import random
from pathlib import Path

OUT = Path(__file__).resolve().parents[2] / "assets" / "sprites"


def shade(color, amount):
    """Clareia (positivo) ou escurece (negativo) uma cor #rrggbb."""
    channels = [int(color[i:i + 2], 16) for i in (1, 3, 5)]
    target = 255 if amount > 0 else 0
    return "#" + "".join(f"{round(c + (target - c) * abs(amount)):02x}" for c in channels)


class Svg:
    def __init__(self, width, height, ax, ay):
        self.w, self.h, self.ax, self.ay = width, height, ax, ay
        self.defs, self.body = [], []

    def grad(self, top, bottom, horizontal=False):
        name = f"g{len(self.defs)}"
        axis = 'x1="0" y1="0" x2="1" y2="0"' if horizontal else 'x1="0" y1="0" x2="0" y2="1"'
        self.defs.append(f'<linearGradient id="{name}" {axis}><stop offset="0" stop-color="{top}"/>'
                         f'<stop offset="1" stop-color="{bottom}"/></linearGradient>')
        return f"url(#{name})"

    def pt(self, x, y):
        return f"{self.ax + x:.2f},{self.ay + y:.2f}"

    def poly(self, points, fill, stroke=None, width=1, opacity=1):
        line = f' stroke="{stroke}" stroke-width="{width}" stroke-linejoin="round"' if stroke else ""
        self.body.append(f'<polygon points="{" ".join(self.pt(*p) for p in points)}" fill="{fill}"{line} opacity="{opacity}"/>')

    def line(self, points, stroke, width=1, opacity=1):
        self.body.append(f'<polyline points="{" ".join(self.pt(*p) for p in points)}" fill="none" stroke="{stroke}" '
                         f'stroke-width="{width}" stroke-linecap="round" stroke-linejoin="round" opacity="{opacity}"/>')

    def ellipse(self, x, y, rx, ry, fill, opacity=1):
        self.body.append(f'<ellipse cx="{self.ax + x:.2f}" cy="{self.ay + y:.2f}" rx="{rx:.2f}" ry="{ry:.2f}" fill="{fill}" opacity="{opacity}"/>')

    def path(self, d, fill, stroke=None, width=1):
        line = f' stroke="{stroke}" stroke-width="{width}" stroke-linecap="round"' if stroke else ""
        self.body.append(f'<path transform="translate({self.ax} {self.ay})" d="{d}" fill="{fill}"{line}/>')

    def shadow(self, rx, ry, x=3, y=1):
        for k, o in ((1, .10), (.85, .10), (.65, .12)):
            self.ellipse(x, y, rx * k, ry * k, "#10221c", o)

    def save(self, name):
        OUT.mkdir(parents=True, exist_ok=True)
        (OUT / f"{name}.svg").write_text(
            f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}">'
            f'<defs>{"".join(self.defs)}</defs>\n' + "\n".join(self.body) + "\n</svg>\n")


def iso(x, y, z=0):
    """Projeta coordenadas em células (x para a direita-baixo, y para a esquerda-baixo) e altura em pixels."""
    return ((x - y) * 32, (x + y) * 16 - z)


def pine(name, seed, color, snow=False):
    rng = random.Random(seed)
    s = Svg(56, 84, 26, 74)
    s.shadow(19, 8)
    s.poly([(-3.5, 1), (-2.5, -16), (2.5, -16), (3.5, 1)], s.grad("#8a5f3c", "#54371f", True))
    layers = 5
    for i in range(layers):
        t = i / (layers - 1)
        base, half, height = -9 - 11.5 * i, 20 - 13 * t, 21 - 5 * t
        left, right, n = [], [], 5
        for k in range(n + 1):
            x = -half + 2 * half * k / n
            y = base + (3.5 if k % 2 else 0) * (1 - t * .4) + rng.uniform(-1, 1) + 3 * (1 - (x / half) ** 2)
            left.append((x, y))
        c = shade(color, .10 * t)
        tip = (rng.uniform(-.7, .7), base - height)
        s.poly([tip, *reversed(left)], s.grad(shade(c, .16), shade(c, -.22)))
        s.poly([tip, *[p for p in reversed(left) if p[0] <= -half * .15], (-half * .1, base - 2)], shade(c, .22), opacity=.45)
        s.line(left, shade(c, -.38), 1.1, .55)
        if snow:
            # Neve acumulada na metade de cima de cada camada.
            cut = [(tip[0] + (p[0] - tip[0]) * (.62 if k % 2 else .48), tip[1] + (p[1] - tip[1]) * (.62 if k % 2 else .48)) for k, p in enumerate(left)]
            s.poly([tip, *reversed(cut)], s.grad("#ffffff", "#d5e4ee"))
    s.save(name)


def oak(name, seed, color, bare=False):
    rng = random.Random(seed)
    s = Svg(76, 84, 36, 74)
    s.shadow(25, 10)
    s.path("M-5 2 C-3 -8 -4 -16 -8 -26 L-3 -24 L0 -32 L3 -23 L9 -28 C4 -16 3 -8 6 2 Z", s.grad("#93694a", "#543821", True))
    if bare:
        # Sem folhas, com neve sobre os galhos.
        for points, width in ((((0, -22), (-2, -44), (-7, -60)), 4), (((-3, -28), (-15, -40), (-22, -53)), 3.2), (((3, -26), (15, -40), (21, -55)), 3.2),
                              (((-2, -42), (8, -54), (9, -66)), 2.6), (((-15, -40), (-25, -42)), 2.2), (((15, -40), (26, -43)), 2.2), (((-2, -46), (-13, -58)), 2.2)):
            s.line(points, "#54371f", width)
            s.line([(x - .4, y - width * .45) for x, y in points], "#f4f9fc", width * .45, .95)
        s.save(name)
        return
    blobs = [(-17, -34, 13), (16, -33, 13), (0, -30, 14), (-11, -47, 14), (12, -47, 13), (0, -56, 12), (0, -43, 16)]
    for x, y, r in blobs:
        s.ellipse(x + 1.5, y + 3, r, r * .86, shade(color, -.34))
    for x, y, r in blobs:
        s.ellipse(x, y, r, r * .86, s.grad(shade(color, .14), shade(color, -.16)))
    for _ in range(26):
        x, y, r = rng.choice(blobs)
        a, d = rng.uniform(math.pi * .9, math.pi * 1.75), rng.uniform(.1, .72)
        s.ellipse(x + math.cos(a) * r * d, y + math.sin(a) * r * d * .86, rng.uniform(1.6, 3), rng.uniform(1.2, 2.1), shade(color, .34), .6)
    s.save(name)


def stump():
    s = Svg(28, 20, 13, 13)
    s.shadow(10, 4.5, 2)
    s.path("M-7 -5 L-8.5 1.5 C-4 4.5 4 4.5 8.5 1.5 L7 -5 Z", s.grad("#8a5f3c", "#503520", True))
    s.ellipse(0, -5, 7, 3.4, "#d9b27c")
    s.ellipse(0, -5, 4.4, 2, "#c1935c")
    s.ellipse(0, -5, 1.8, .9, "#a87843")
    s.save("stump")


def bush(name="bush", color="#4f9443", snow=False):
    s = Svg(52, 40, 25, 31)
    s.shadow(20, 7)
    blobs = [(-12, -7, 9), (12, -7, 9), (0, -6, 11), (-6, -15, 9), (7, -15, 9)]
    for x, y, r in blobs:
        s.ellipse(x + 1, y + 2, r, r * .85, shade(color, -.36))
    for x, y, r in blobs:
        s.ellipse(x, y, r, r * .85, s.grad(shade(color, .18), shade(color, -.12)))
    rng = random.Random(4)
    for _ in range(20):
        x, y, r = rng.choice(blobs)
        s.ellipse(x + rng.uniform(-.6, .4) * r, y + rng.uniform(-.7, .1) * r, 1.8, 1.2, shade(color, .38), .65)
    if snow:
        for x, y, r in blobs[2:]:
            s.ellipse(x - .5, y - r * .42, r * .82, r * .42, s.grad("#ffffff", "#d5e4ee"))
    s.save(name)


def berry():
    s = Svg(8, 8, 4, 4)
    s.ellipse(0, .3, 2.7, 2.7, "#8e1a35")
    s.ellipse(0, 0, 2.4, 2.4, "#de3350")
    s.ellipse(-.8, -.9, .8, .7, "#ffc4c9")
    s.save("berry")


def rocks():
    def rock(s, x, y, w, h, c):
        top = [(x - w * .55, y - h * .62), (x - w * .1, y - h), (x + w * .5, y - h * .72), (x + w * .1, y - h * .42)]
        s.poly([(x - w, y - h * .15), top[0], top[3], (x + w * .02, y + h * .16), (x - w * .6, y + h * .1)], s.grad(shade(c, .12), shade(c, -.14)))
        s.poly([top[3], top[2], (x + w, y - h * .12), (x + w * .62, y + h * .12), (x + w * .02, y + h * .16)], s.grad(shade(c, -.18), shade(c, -.4)))
        s.poly(top, shade(c, .34))
        s.line([top[0], top[3], top[2]], shade(c, .5), .8, .6)
    s = Svg(84, 76, 41, 60)
    s.shadow(34, 13)
    rock(s, 13, -9, 20, 34, "#8d8a86")
    rock(s, -9, -4, 24, 48, "#9a958f")
    rock(s, 20, 4, 13, 16, "#857f7a")
    for x, y in ((-24, 5), (2, 9)):
        s.ellipse(x, y, 7, 2.6, "#5f8f45", .9)
    s.save("rock_large")
    s = Svg(68, 48, 33, 34)
    s.shadow(26, 10)
    rock(s, -8, 0, 18, 24, "#959089")
    rock(s, 13, 4, 13, 15, "#87827c")
    s.save("rock_small")


def ground_details():
    rng = random.Random(9)
    for name, tint in (("tuft_a", "#6fae49"), ("tuft_b", "#86bd55")):
        s = Svg(20, 14, 10, 12)
        for i in range(8):
            x = -6 + i * 1.7
            s.line([(x, 0), (x * 1.15 + rng.uniform(-1, 1), -rng.uniform(4, 9))], shade(tint, rng.uniform(-.28, .18)), 1.2)
        s.save(name)
    for name, petal in (("flowers_a", "#fff3f0"), ("flowers_b", "#ffd84f")):
        s = Svg(24, 16, 12, 13)
        for x, y in ((-7, -4), (0, -7), (6, -3)):
            s.line([(x, 0), (x, y)], "#4f8a38", 1)
            for a in range(5):
                s.ellipse(x + math.cos(a * 1.257) * 1.7, y + math.sin(a * 1.257) * 1.4, 1.25, 1.1, petal)
            s.ellipse(x, y, .95, .85, "#e59a2f")
        s.save(name)
    s = Svg(24, 14, 12, 9)
    for x, y, r in ((-5, 0, 3.6), (2, -2, 2.7), (6, 1.5, 2.2)):
        s.ellipse(x + .6, y + .9, r, r * .55, "#5a4d3a", .35)
        s.ellipse(x, y, r, r * .62, s.grad("#cfc7bb", "#918a80"))
    s.save("pebbles")


def box(s, x0, y0, x1, y1, z0, z1, color):
    """Paralelepípedo visto de cima: topo, lado esquerdo iluminado e lado direito na sombra."""
    s.poly([iso(x0, y1, z1), iso(x1, y1, z1), iso(x1, y1, z0), iso(x0, y1, z0)], s.grad(shade(color, .06), shade(color, -.12)))
    s.poly([iso(x1, y0, z1), iso(x1, y1, z1), iso(x1, y1, z0), iso(x1, y0, z0)], s.grad(shade(color, -.2), shade(color, -.38)))
    s.poly([iso(x0, y0, z1), iso(x1, y0, z1), iso(x1, y1, z1), iso(x0, y1, z1)], shade(color, .26))


def planks(s, a, b, z0, z1, color, count):
    """Frestas entre tábuas em uma parede que vai de a até b."""
    for i in range(1, count):
        t = i / count
        x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        s.line([iso(x, y, z0), iso(x, y, z1)], color, .8, .5)


def thatch(s, corners, color, rows, seed):
    """Telhado de palha: um quadrilátero (beiral esquerdo, beiral direito, cumeeira direita, cumeeira esquerda)."""
    rng = random.Random(seed)
    a, b, c, d = corners
    s.poly(corners, s.grad(shade(color, .16), shade(color, -.14)))
    mix = lambda p, q, t: (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)
    for r in range(rows):
        t = r / rows
        p, q = mix(a, d, t), mix(b, c, t)
        s.line([p, q], shade(color, -.42), 1, .5)
        for i in range(16):
            u = (i + rng.random()) / 16
            m, n = mix(p, q, u), mix(mix(a, d, t + 1 / rows), mix(b, c, t + 1 / rows), u)
            s.line([m, mix(m, n, .85)], shade(color, rng.uniform(-.3, .3)), .9, .5)


HUT_STAGES = 6


def hut(name, k, wall, ridge, wall_color, roof_color, stage=HUT_STAGES):
    """Armazém; etapas 0 a 5 são a obra: esteios, paredes em três alturas, caibros e meio telhado."""
    s = Svg(112, 108, 56, 80)
    beam = shade(wall_color, .1)
    s.poly([iso(-k - .08, k + .12), iso(k + .12, k + .12), iso(k + .3, -k + .1), iso(k, -k)], "#10221c", opacity=.22)
    box(s, -k, -k, k, k, 0, 3, "#8b8378")

    def post(x, y, top):
        s.line([iso(x, y, 3), iso(x, y, top)], shade(beam, -.5), 4)
        s.line([iso(x, y, 3), iso(x, y, top)], beam, 2.4)

    def beams(points):
        s.line(points, shade(beam, -.5), 3.6)
        s.line(points, shade(beam, .12), 2)

    height = 3 + (wall - 3) * min(stage, 3) / 3
    is_open = stage < 5
    if is_open:
        # Por dentro: piso de tábuas e as duas paredes do fundo.
        s.poly([iso(-k, -k, 3), iso(k, -k, 3), iso(k, k, 3), iso(-k, k, 3)], "#b08a5c")
        planks(s, (-k, -k), (k, -k), 3, 3, "#7d5c38", 2)
        for i in range(1, 6):
            v = -k + 2 * k * i / 6
            s.line([iso(-k, v, 3), iso(k, v, 3)], "#86653f", .8, .7)
        post(-k, -k, wall)
        if height > 3:
            s.poly([iso(-k, -k, height), iso(k, -k, height), iso(k, -k, 3), iso(-k, -k, 3)], shade(wall_color, -.42))
            s.poly([iso(-k, -k, height), iso(-k, k, height), iso(-k, k, 3), iso(-k, -k, 3)], shade(wall_color, -.5))
    if stage == 0:
        for i in range(3):
            s.line([iso(-.2 + i * .1, .16, 4), iso(.12 + i * .1, -.18, 4)], shade("#d3a56c", -.14 * i), 3)
    post(k, -k, wall)
    post(-k, k, wall)
    if height > 3:
        s.poly([iso(-k, k, height), iso(k, k, height), iso(k, k, 3), iso(-k, k, 3)], s.grad(shade(wall_color, .12), shade(wall_color, -.1)))
        planks(s, (-k, k), (k, k), 3, height, shade(wall_color, -.4), 9)
        side = [iso(k, -k, height), iso(k, k, height), iso(k, k, 3), iso(k, -k, 3)]
        if stage >= 5:
            side.insert(1, iso(k, 0, ridge))
        s.poly(side, s.grad(shade(wall_color, -.18), shade(wall_color, -.36)))
        planks(s, (k, k), (k, -k), 3, height, shade(wall_color, -.55), 8)
        door = min(24, height)
        is_hung = stage >= HUT_STAGES
        s.poly([iso(-.24, k, 3), iso(-.24, k, door), iso(.2, k, door), iso(.2, k, 3)], "#6b4527" if is_hung else "#2f2014", "#3e2816", 1.4)
        if is_hung:
            s.line([iso(-.24, k, 3), iso(.2, k, 24)], "#4a3019", 1.6)
            s.line([iso(-.24, k, 24), iso(.2, k, 3)], "#4a3019", 1.6)
        if stage < HUT_STAGES:
            s.line([iso(-k, k, height), iso(k, k, height), iso(k, -k, height)], shade(wall_color, .4), 1.4)
    if stage < 4:
        post(k, k, wall)
    e = .09
    if stage in (4, 5):
        # Cumeeira e caibros à mostra.
        beams([iso(-k, k, wall), iso(k, k, wall), iso(k, -k, wall)])
        beams([iso(-k - e, 0, ridge), iso(k + e, 0, ridge)])
        for i in range(5):
            u = -k - e + (2 * k + 2 * e) * i / 4
            if stage == 4:
                beams([iso(u, 0, ridge), iso(u, -k - e, wall - 3)])
            beams([iso(u, 0, ridge), iso(u, k + e, wall - 3)])
    if stage == 5:
        m = (wall + ridge) / 2 - .5
        thatch(s, [iso(-k - e, k + e, wall - 3), iso(k + e, k + e, wall - 3), iso(k + e, (k + e) / 2, m), iso(-k - e, (k + e) / 2, m)], roof_color, 3, 3)
    if stage >= HUT_STAGES:
        thatch(s, [iso(-k - e, k + e, wall - 3), iso(k + e, k + e, wall - 3), iso(k + e, 0, ridge + 2), iso(-k - e, 0, ridge + 2)], roof_color, 5, 3)
        s.poly([iso(k + e, 0, ridge + 2), iso(k + e, -k - e, wall - 3), iso(k + e, -k - e, wall - 6), iso(k + e, 0, ridge - 2)], shade(roof_color, -.42))
        s.poly([iso(k + e, 0, ridge + 2), iso(k + e, k + e, wall - 3), iso(k + e, k + e, wall - 6), iso(k + e, 0, ridge - 2)], shade(roof_color, -.3))
        s.line([iso(-k - e, 0, ridge + 2.5), iso(k + e, 0, ridge + 2.5)], shade(roof_color, .3), 3)
    s.save(name)


def tent_works():
    """Obra da barraca: estacas e lona dobrada, armação de varas e metade da lona."""
    def poles(s):
        for foot in ((-30, 3), (2, 13), (28, 0), (-4, -7)):
            s.line([foot, (-7, -35)], "#4f3319", 3.4)
            s.line([foot, (-7, -35)], "#a8743f", 2)
        s.line([(-9.6, -32), (-4, -31)], "#e6d3a4", 2.6)

    def canvas(s):
        s.poly([(8, 16), (22, 9), (28, 12), (14, 19)], "#cdb488", "#8c7148", 1)
        s.poly([(8, 13), (22, 6), (28, 9), (14, 16)], "#f0e0bd", "#8c7148", 1)

    for stage in range(3):
        s = Svg(76, 66, 38, 46)
        s.shadow(29, 11, 4, 2)
        s.poly([(-30, 3), (2, 13), (28, 0), (-4, -9)], "#a58457", "#7a5d38", 1)
        if stage == 0:
            for x, y in ((-30, 3), (2, 13), (28, 0), (-4, -9)):
                s.line([(x, y), (x, y - 9)], "#4f3319", 3.4)
                s.line([(x, y), (x, y - 9)], "#a8743f", 2)
            for i in range(3):
                s.line([(-15 + i * 3, 3 + i * 1.4), (6 + i * 3, -5 + i * 1.4)], shade("#c49561", -.12 * i), 2.6)
        else:
            poles(s)
        if stage == 2:
            s.poly([(-30, 3), (-7, -34), (2, 13)], s.grad("#f4e6c6", "#cdb488"), "#8c7148", 1)
        else:
            canvas(s)
        s.save(f"tent_work_{stage}")


def tent(name, trim):
    s = Svg(76, 62, 38, 46)
    s.shadow(29, 11, 4, 2)
    # Lona aberta para a frente direita.
    s.poly([(-30, 3), (-7, -34), (2, 13)], s.grad("#f4e6c6", "#cdb488"))
    s.poly([(-7, -34), (2, 13), (28, 0)], s.grad("#d8c193", "#a98d5f"))
    s.poly([(-6.4, -31), (6, 11), (18, 5)], "#3b2c1e")
    s.poly([(-6.6, -32), (18, 5), (28, 0)], s.grad("#eedcb6", "#c0a472"))
    s.line([(-30, 3), (-7, -34), (28, 0)], "#8c7148", 1.2)
    s.line([(-7, -34), (-8, -39)], "#6d4a2c", 2)
    for x, y in ((-16, -14), (-20, -2), (-8, -8)):
        s.line([(x, y), (x + 5, y + 5)], "#b3986a", 1, .8)
    s.poly([(-30, 3), (-27, -1.8), (2.6, 7.4), (2, 13)], trim)
    s.poly([(2, 13), (2.6, 7.4), (6.6, 6.4), (7.2, 10.6)], shade(trim, -.25))
    s.poly([(18.6, 5), (16.6, 1.6), (24.4, -4.6), (28, 0)], shade(trim, -.12))
    s.poly([(-8, -39), (-17, -36.5), (-8, -33.5)], trim)
    s.save(name)


def camp():
    for index, trim in enumerate(("#e0a02f", "#3f82c4", "#c04f43", "#7f58b5", "#4d9a78", "#d9774a")):
        tent(f"tent_{index}", trim)
    for frame in range(3):
        s = Svg(32, 40, 16, 30)
        for a in range(8):
            x, y = math.cos(a * .785) * 10, math.sin(a * .785) * 5
            s.ellipse(x, y + .8, 3, 2.1, "#5e5852")
            s.ellipse(x, y, 2.8, 1.8, "#a09991")
        s.line([(-6, 2), (6, -3)], "#5a3b22", 3)
        s.line([(-6, -3), (6, 2)], "#74502f", 3)
        lean = (-2, 1.5, 0)[frame]
        for h, w, c in ((22, 7, "#f0642a"), (16, 5, "#fba53a"), (9, 3, "#ffe791")):
            h += (0, 2, -2)[frame]
            s.path(f"M{-w} -2 C{-w - 1} {-h * .45} {lean - 2} {-h * .55} {lean} {-h} C{lean + 2} {-h * .6} {w + 1} {-h * .4} {w} -2 C{w * .5} 2 {-w * .5} 2 {-w} -2 Z", c)
        s.save(f"fire_{frame}")


def goods():
    s = Svg(20, 24, 10, 20)
    s.shadow(7.5, 3, 1.5, 0)
    s.path("M-6 -14 C-8 -9 -8 -5 -6 0 C-3 2.4 3 2.4 6 0 C8 -5 8 -9 6 -14 Z", s.grad("#c08a55", "#6d4526", True))
    for y in (-11, -3.4):
        s.path(f"M-7 {y} C-3 {y + 2.6} 3 {y + 2.6} 7 {y}", "none", "#4b4f55", 1.5)
    s.ellipse(0, -14, 6, 2.7, "#8a5f3a")
    s.ellipse(0, -14, 4.8, 2, "#58b4de")
    s.ellipse(-1.4, -14.4, 1.6, .6, "#d5f2ff")
    s.save("barrel")
    s = Svg(24, 20, 12, 15)
    s.shadow(8.5, 3.2, 1.5, 0)
    s.path("M-8 -7 L-6 1 C-3 2.8 3 2.8 6 1 L8 -7 Z", s.grad("#d8a75f", "#94672f", True))
    s.line([(-7, -3.4), (0, -1.6), (7, -3.4)], "#7d5526", .9)
    s.ellipse(0, -7, 8, 3.2, "#a87538")
    for x, y in ((-4.5, -7.6), (-1.5, -8.8), (1.8, -8.4), (4.6, -7.4), (-2.6, -6.4), (2, -6.2), (0, -10)):
        s.ellipse(x, y, 2, 1.9, "#d32f4c")
        s.ellipse(x - .6, y - .7, .6, .5, "#ffb9bf")
    s.save("basket")
    s = Svg(34, 24, 17, 18)
    s.shadow(12, 4.4, 2, 0)
    for x, y in ((-5, 0), (1.4, 0), (-1.8, -5)):
        s.line([(x + 9, y - 6), (x, y - 1.5)], "#6b4526", 6.4)
        s.line([(x + 8, y - 7), (x - 1, y - 2.5)], "#9a6b40", 2.4)
        s.ellipse(x, y - 1.5, 3.2, 3.2, "#e0b77f")
        s.ellipse(x, y - 1.5, 1.6, 1.6, "#bd8b52")
    s.save("logs")


def stones():
    """Monte de pedras do estoque."""
    s = Svg(30, 22, 15, 17)
    s.shadow(11, 4, 1.5, 0)
    for x, y, r, c in ((-5, -2, 5, "#8f8a84"), (4.5, -1.5, 5.4, "#9d9790"), (-.5, -7, 4.6, "#b0aaa3")):
        s.poly([(x - r, y), (x - r * .6, y - r * .8), (x + r * .3, y - r), (x + r, y - r * .2), (x + r * .7, y + r * .5), (x - r * .5, y + r * .6)],
               s.grad(shade(c, .2), shade(c, -.25)), shade(c, -.5), .8)
        s.line([(x - r * .5, y - r * .5), (x + r * .3, y - r * .7)], shade(c, .55), 1, .8)
    s.save("stones")


def fish_basket():
    s = Svg(24, 20, 12, 15)
    s.shadow(8.5, 3.2, 1.5, 0)
    s.path("M-8 -7 L-6 1 C-3 2.8 3 2.8 6 1 L8 -7 Z", s.grad("#d8a75f", "#94672f", True))
    s.line([(-7, -3.4), (0, -1.6), (7, -3.4)], "#7d5526", .9)
    s.ellipse(0, -7, 8, 3.2, "#a87538")
    for x, y in ((-3, -8), (3, -7.4), (0, -9.4)):
        fish(s, x, y, .52)
    s.save("fish_basket")


def fish(s, x, y, k=1):
    """Peixe virado para a esquerda, com 18 pixels de ponta a ponta."""
    p = lambda a, b: f"{x + a * k:.2f} {y + b * k:.2f}"
    s.path(f"M{p(4, 0)} L{p(10, -5)} L{p(8.6, 0)} L{p(10, 5)} Z", "#4f86a3", "#234a60", .9 * k)
    s.path(f"M{p(-9, .4)} C{p(-5, -6.6)} {p(2, -6)} {p(6, 0)} C{p(2, 5.6)} {p(-5, 5.8)} {p(-9, .4)} Z", s.grad("#8fc7de", "#dfeef2"), "#234a60", 1.1 * k)
    s.ellipse(x - 5 * k, y - 1 * k, 1.1 * k, 1.1 * k, "#16303d")
    s.path(f"M{p(-2.4, -3)} C{p(-1, -1)} {p(-1, 1)} {p(-2.4, 3.4)}", "none", "#4f86a3", .9 * k)


def workbench():
    """Bancada; etapas 0 e 1 são a obra: material no chão e pés com metade do tampo."""
    for stage in range(3):
        s = Svg(76, 60, 38, 40)
        s.poly([iso(-.42, .3), iso(.42, .34), iso(.52, -.26), iso(.4, -.3)], "#10221c", opacity=.2)
        wood = "#a8743f"
        if stage == 0:
            for i in range(4):
                s.line([iso(-.3, .22 - i * .13, 2), iso(.3, .22 - i * .13, 2)], shade(wood, -.4), 4.4)
                s.line([iso(-.3, .22 - i * .13, 3), iso(.3, .22 - i * .13, 3)], shade(wood, .1 * (i % 2)), 3)
        else:
            for x, y in ((-.34, -.2), (.34, -.2), (-.34, .2), (.34, .2)):
                s.line([iso(x, y, 0), iso(x, y, 17)], shade(wood, -.55), 5)
                s.line([iso(x, y, 0), iso(x, y, 17)], shade(wood, -.15), 3.4)
            s.line([iso(-.34, .2, 5), iso(.34, .2, 5)], shade(wood, -.35), 2.6)
            box(s, -.42, -.27, .42 if stage == 2 else 0, .27, 16, 20, "#b98450")
            for v in (-.09, .09):
                s.line([iso(-.42, v, 20), iso(.42 if stage == 2 else 0, v, 20)], "#7d5733", .8, .7)
        if stage == 2:
            # Martelo, pedra de amolar e vara encostada.
            x, y = iso(-.18, .02, 21)
            s.line([(x - 6, y + 2), (x + 5, y - 2)], "#5b3b20", 2.4)
            s.poly([(x + 3, y - 5), (x + 7, y - 4), (x + 7, y + 1), (x + 3, y)], "#aab3ba", "#434a51", .7)
            x, y = iso(.24, 0, 21)
            s.ellipse(x, y, 5.4, 3, "#6f6a65")
            s.ellipse(x - .4, y - 1.2, 5, 2.7, "#b3ada6")
            s.line([iso(.4, .3, 0), iso(.4, -.1, 38)], "#5b3b20", 2.2)
            s.line([iso(.4, .3, 0), iso(.4, -.1, 38)], "#c79a5b", 1.2)
        s.save("workbench" if stage == 2 else f"workbench_work_{stage}")


def animals():
    """Bichos virados para a direita: parados (0) e correndo (1)."""
    for frame in range(2):
        run = frame == 1

        s = Svg(36, 30, 17, 25)
        s.shadow(9, 3.4, 1, 0)
        fur = "#b08d6a"
        lift = -2.5 if run else 0
        for x, d in ((-5, -3.5), (4.5, 3.5)):
            s.line([(x, -4 + lift), (x + (d if run else 0), -.4 + lift * .3)], shade(fur, -.3), 2.6)
        s.ellipse(-8.2, -7 + lift, 2.6, 2.4, "#f7f1e8")
        s.ellipse(-1, -6.4 + lift, 8 if run else 7, 5 if run else 5.6, s.grad(shade(fur, .18), shade(fur, -.2)))
        for x, tilt in ((4.4, -3.4 if run else -1), (6.6, -2 if run else .8)):
            s.line([(x, -13 + lift), (x + tilt, -20 + lift)], shade(fur, -.35), 3.4)
            s.line([(x, -13 + lift), (x + tilt, -20 + lift)], fur, 2.4)
            s.line([(x, -14 + lift), (x + tilt * .9, -19 + lift)], "#e6a9a0", .9)
        s.ellipse(6.4, -11 + lift, 4.4, 4, s.grad(shade(fur, .2), shade(fur, -.12)))
        s.ellipse(7.8, -11.8 + lift, .95, 1.1, "#1d1512")
        s.ellipse(8.1, -12.2 + lift, .3, .3, "#ffffff")
        s.ellipse(10.5, -10.6 + lift, .8, .7, "#c9766b")
        s.save(f"rabbit_{frame}")

        s = Svg(60, 44, 27, 36)
        s.shadow(18, 6, 1, 0)
        fur = "#6b4b38"
        for x, tone, d in ((-9, -.45, 4), (8, -.45, -4), (-12, -.25, -5), (5, -.25, 5)):
            s.line([(x, -9), (x + (d if run else 0), -1)], shade(fur, tone), 4)
            s.line([(x + (d if run else 0), -1.6), (x + (d if run else 0) + 1, -.8)], "#2a1c15", 3.4)
        s.path("M-18 -13 C-18 -24 -6 -27 4 -25 C11 -24 14 -18 13 -12 C10 -6 -14 -5 -18 -13 Z", s.grad(shade(fur, .16), shade(fur, -.3)), shade(fur, -.5), .8)
        for i in range(11):
            x = -15 + i * 2.3
            y = -22.4 - 3.4 * math.sin(max(0, min(1, (x + 17) / 24)) * math.pi * .62)
            s.line([(x + 1.5, y + 3), (x - .6, y - 1.6)], shade(fur, -.5), 1.5)
        s.line([(-17.6, -16), (-21, -19), (-20, -22)], shade(fur, -.3), 1.5)
        s.path("M8 -23 C15 -24 20 -17 26 -13 L25.4 -8.6 C19 -7 11 -7 8 -11 Z", s.grad(shade(fur, .22), shade(fur, -.2)), shade(fur, -.5), .8)
        s.ellipse(25.8, -10.8, 1.9, 2.5, "#c48a78")
        s.poly([(9, -21), (8, -28.5), (14, -22.6)], shade(fur, -.2), shade(fur, -.55), .7)
        s.ellipse(17, -16, 1.1, 1.2, "#160f0b")
        s.ellipse(17.4, -16.4, .35, .35, "#ffffff")
        s.path("M20 -9.6 C21 -11.4 21.6 -13 21.4 -14.8", "none", "#fbf3e0", 1.8)
        s.save(f"boar_{frame}")

        s = Svg(68, 48, 31, 40)
        s.shadow(18, 5.6, 1, 0)
        fur = "#7d8590"
        for x, tone, d in ((-9, -.45, 6), (9, -.45, -6), (-12, -.22, -6), (6, -.22, 7)):
            s.line([(x, -14), (x + (d * .4 if run else -1), -7), (x + (d if run else 0), -1)], shade(fur, tone), 3.4)
        s.path("M-14 -18 C-22 -20 -25 -14 -28 -9 C-23 -10 -18 -11 -14 -14 Z", s.grad(shade(fur, .1), shade(fur, -.3)), shade(fur, -.5), .7)
        s.path("M-16 -17 C-14 -25 0 -24 9 -26 C14 -25 14 -16 11 -12 C4 -9 -6 -13 -13 -10 C-16 -11 -17 -14 -16 -17 Z", s.grad(shade(fur, .2), shade(fur, -.24)), shade(fur, -.5), .8)
        s.path("M7 -26 C10 -33 18 -33 21 -29 L29 -25.4 L28 -22.4 C22 -20 17 -19 12 -16 Z", s.grad(shade(fur, .26), shade(fur, -.12)), shade(fur, -.5), .8)
        s.path("M13 -20 C18 -21 23 -21.6 28 -22.6 L27 -21 C22 -18.6 17 -17.6 12 -15.4 Z", "#d9dde2")
        for x in (11, 15.4):
            s.poly([(x, -29.6), (x + .8, -37), (x + 5, -30.6)], shade(fur, -.2), shade(fur, -.55), .7)
        s.ellipse(28.6, -24.4, 1.3, 1.1, "#1c1c20")
        s.ellipse(20.4, -27, 1.5, 1.2, "#ffd447")
        s.ellipse(20.7, -27, .6, .9, "#1c1c20")
        s.save(f"wolf_{frame}")


def hides():
    """Peles esticadas, para o estoque, e o embrulho de carne."""
    s = Svg(30, 22, 15, 17)
    s.shadow(11, 4, 1.5, 0)
    for i, c in enumerate(("#7b5639", "#a47a52", "#8f6846")):
        y = -1 - i * 3.6
        s.path(f"M-10 {y} C-7 {y - 5} 7 {y - 5} 10 {y} C7 {y + 4} -7 {y + 4} -10 {y} Z", s.grad(shade(c, .22), shade(c, -.2)), shade(c, -.5), .8)
    s.line([(-3, -13), (-3.6, 2.4)], "#e6d6bd", 1.4)
    s.save("hides")
    s = Svg(24, 20, 12, 15)
    s.shadow(8.5, 3.2, 1.5, 0)
    meat(s, 0, -5, .78)
    s.save("meat")


def meat(s, x, y, k=1):
    """Pernil com o osso à mostra."""
    at = lambda a, b: (x + a * k, y + b * k)
    s.line([at(3, 3), at(9, 8)], "#8d7f6a", 4.4 * k)
    s.line([at(3, 3), at(9, 8)], "#fbf5e6", 3 * k)
    s.ellipse(*at(9.6, 7), 1.9 * k, 1.9 * k, "#fbf5e6")
    s.ellipse(*at(8, 9), 1.9 * k, 1.9 * k, "#fbf5e6")
    s.ellipse(*at(-2, -2), 8.6 * k, 7.4 * k, "#5e1f1a")
    s.ellipse(*at(-2, -2), 7.6 * k, 6.4 * k, s.grad("#d9674f", "#9c3a2f"))
    s.ellipse(*at(-4.4, -4), 2.6 * k, 1.8 * k, "#f2a48d", .8)


def embers():
    s = Svg(32, 40, 16, 30)
    for a in range(8):
        x, y = math.cos(a * .785) * 10, math.sin(a * .785) * 5
        s.ellipse(x, y + .8, 3, 2.1, "#5e5852")
        s.ellipse(x, y, 2.8, 1.8, "#a09991")
    s.ellipse(0, 0, 7, 3.4, "#3b3431")
    s.line([(-6, 2), (6, -3)], "#2c211b", 3)
    s.line([(-6, -3), (6, 2)], "#3a2b22", 3)
    for x, y in ((-2, -1), (2.6, .6), (0, 1.4)):
        s.ellipse(x, y, 1, .7, "#e8542a")
    s.save("fire_out")


def boat():
    """Barco a remo de proa para cima e à direita, o rumo da chegada."""
    s = Svg(136, 116, 62, 80)
    d, n = (.894, -.447), (.72, .5)
    def at(along, side, z=0):
        return (d[0] * along + n[0] * side, d[1] * along + n[1] * side - z)
    outline = [(-42, 0), (-40, 11), (-20, 17), (10, 16), (32, 9), (46, 0), (32, -9), (10, -16), (-20, -17), (-40, -11)]
    s.poly([at(a, b * 1.05, -9) for a, b in outline], "#0f3a4c", opacity=.28)
    rim = [at(a, b, 8 if abs(a) < 40 else 12) for a, b in outline]
    low = [at(a * .86, b * .7, -6) for a, b in outline]
    s.poly(rim[:6] + low[:6][::-1], s.grad("#a36a3a", "#5c371c"))
    for t in (.35, .68):
        s.line([(p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t) for p, q in zip(rim[:6], low[:6])], "#432815", 1, .6)
    s.poly(rim, "#5a3a20")
    s.poly([at(a * .9, b * .8, 6) for a, b in outline], s.grad("#76502f", "#4a301b"))
    for a in (-24, -4, 16):
        s.line([at(a, -14, 7), at(a, 14, 7)], "#a97a4b", 5)
    s.line(rim + rim[:1], "#d39c62", 2.6)
    s.line([at(8, 0, 6), at(8, 0, 58)], "#6b4526", 3.4)
    s.path("M9 -64 C30 -58 40 -42 36 -22 L9 -14 Z", s.grad("#fbf1d9", "#d8c49a"), "#a8906a", 1)
    s.line([(9, -48), (35, -42)], "#bfa67a", 1)
    s.line([(9, -31), (38, -29)], "#bfa67a", 1)
    s.poly([(9, -66), (20, -62), (9, -58)], "#c9463f")
    s.save("boat")


PERSON_W, PERSON_H = 54, 64
# Mão da frente e mão de trás em cada quadro, a partir dos pés, e a ferramenta com o ângulo do cabo.
POSES = [
    dict(front=(6.2, -17), back=(-6.6, -17)),
    dict(front=(8.6, -18.5), back=(-8.6, -19), step=1),
    dict(front=(3.2, -18), back=(-3.4, -18), step=-1),
    dict(front=(9, -43), back=(8, -25), tool="hammer", angle=-115),
    dict(front=(13, -22), back=(8, -21), tool="hammer", angle=-8, lean=1.6),
    dict(front=(5, -38), back=(8, -34), tool="axe", angle=-125),
    dict(front=(13, -21), back=(9, -19), tool="axe", angle=-12, lean=1.8),
    dict(front=(12, -13), back=(8.5, -11), lean=3.2),
    dict(front=(8.5, -21), back=(-7.5, -16), lean=.8, sit=True),
    dict(front=(9.5, -21), back=(5, -18), tool="rod", angle=-42),
    dict(front=(8.5, -25), back=(5, -20), tool="rod", angle=-72, lean=-1.2),
    dict(front=(4, -24), back=(-3, -22), tool="spear", angle=8, lean=-1),
    dict(front=(12, -20), back=(6, -20), tool="spear", angle=12, lean=2.4),
]


def person(s, look, pose, back):
    """Pessoa de 48 pixels virada para a direita, de frente ou de costas para quem olha."""
    shirt, skin, hair, pants = look["shirt"], look["skin"], look["hair"], look["pants"]
    step, lean = pose.get("step", 0), pose.get("lean", 0)
    bob = -.8 if step else abs(lean) * .4
    sit = pose.get("sit", False)
    if sit:
        s.ay += 12
    long = look.get("long")

    def leg(side):
        # Coxa, joelho, canela e bota.
        reach = step * side * 3.6
        lift = 2.2 if step == side else 0
        x = side * 2.7
        if sit:
            # No chão, com os joelhos dobrados à frente.
            knee, foot = (x + 7.5, -22.5 - side), (x + 10.5, -14.5 + side)
            tone = pants if side > 0 else shade(pants, -.22)
            s.line([(x, -17), knee], shade(tone, -.3), 5.6)
            s.line([(x, -17), knee, foot], tone, 4.6)
            s.ellipse(foot[0] + 1.6, foot[1] + 1.2, 3.6, 2, "#4b3220")
            return
        knee, foot = (x + reach * .55 + .7, -9.5 - lift * .5), (x + reach, -2.6 - lift)
        tone = pants if side > 0 else shade(pants, -.22)
        s.line([(x, -18), knee], shade(tone, -.3), 5.4)
        s.line([(x, -18), knee, foot], tone, 4.4)
        s.line([(x - .9, -17), (knee[0] - .9, knee[1])], shade(tone, .22), 1, .7)
        s.path(f"M{foot[0] - 2.3} {foot[1] - 1.8} L{foot[0] + 1.9} {foot[1] - 1.8} L{foot[0] + 4.4} {foot[1] + 1.4} "
               f"C{foot[0] + 4.2} {foot[1] + 3} {foot[0] - 2} {foot[1] + 3} {foot[0] - 2.5} {foot[1] + 1.8} Z", "#4b3220", "#2c1c11", .6)

    def arm(hand, shoulder, tone, with_tool):
        dx, dy = hand[0] - shoulder[0], hand[1] - shoulder[1]
        bend = 1.6 if abs(dx) < 6 else -2.2
        elbow = (shoulder[0] + dx * .5 - dy * .02 * bend + (bend if shoulder[0] > 0 else -bend) * .6, shoulder[1] + dy * .5 + 2)
        if with_tool and "tool" in pose:
            tool(s, pose["tool"], hand, pose["angle"])
        s.line([shoulder, elbow, hand], shade(skin, -.3), 4)
        s.line([elbow, hand], skin if tone == shirt else shade(skin, -.12), 3)
        s.line([shoulder, elbow], shade(tone, -.28), 5)
        s.line([shoulder, elbow], tone, 4.2)
        s.ellipse(*hand, 2.1, 2.1, shade(skin, -.3))
        s.ellipse(*hand, 1.7, 1.7, shade(skin, .06))

    s.shadow(9.5, 3.8, 1.5, -13 if sit else 0)
    top = -33 + bob
    front, rear = (lean + 5.6, top + 2.4), (lean - 5.4, top + 2.4)
    leg(-1)
    leg(1)
    if back:
        arm(pose["front"], front, shade(shirt, -.12), True)
    else:
        arm(pose["back"], rear, shade(shirt, -.2), False)

    # Tronco com gola, dobra e cinto.
    s.path(f"M{lean - 6.6} {top + 1.6} C{lean - 4} {top - 1.4} {lean + 4} {top - 1.4} {lean + 6.6} {top + 1.6} "
           f"L5.6 -16.4 C3 -14.8 -3 -14.8 -5.6 -16.4 Z", s.grad(shade(shirt, .16), shade(shirt, -.2), True), shade(shirt, -.42), .7)
    s.line([(lean * .6 + 2.2, top + 8), (1.6, -20)], shade(shirt, -.3), .8, .7)
    s.line([(-5.4, -18.2), (0, -17), (5.4, -18.2)], "#4a3018", 2)
    if look.get("coat"):
        # Colete de pele, com a borda felpuda.
        fur, fluff = "#8a6442", "#e6d6bd"
        s.path(f"M{lean - 7.4} {top + 1.2} C{lean - 4} {top - 2} {lean + 4} {top - 2} {lean + 7.4} {top + 1.2} "
               f"L6.8 -13.6 C3 -12 -3 -12 -6.8 -13.6 Z", s.grad(shade(fur, .14), shade(fur, -.24), True), shade(fur, -.5), .7)
        for i in range(8):
            s.ellipse(-6.6 + i * 1.9, -13.4 + (1 if 1 < i < 6 else 0), 1.5, 1.3, fluff)
            s.ellipse(lean - 6 + i * 1.72, top + (.2 if 1 < i < 6 else 1.4), 1.7, 1.5, fluff)
    elif not back:
        s.ellipse(.6, -17.1, 1.3, 1.1, "#d9b45a")
        s.poly([(lean - 2.4, top - .4), (lean + 3, top - .4), (lean + .5, top + 4)], shade(skin, -.14))
    s.line([(lean, top + .5), (lean + .2, top - 3)], shade(skin, -.2), 4)

    # Cabeça.
    x, y = lean * 1.2 + .4, top - 8
    if long and not back:
        # Mechas dos lados do rosto, por cima dos ombros.
        for side in (-1, 1):
            s.path(f"M{x + side * 3.6} {y - 2} L{x + side * 6.9} {y - 2} C{x + side * 8.2} {y + 4} {x + side * 7.6} {y + 9} {x + side * 5.4} {y + 12} "
                   f"C{x + side * 4.2} {y + 9} {x + side * 4.6} {y + 5} {x + side * 3.6} {y - 2} Z", s.grad(hair, shade(hair, -.25)))
    s.ellipse(x - 5.7 if not back else x + 5.5, y + .8, 1.4, 1.9, shade(skin, -.16))
    s.path(f"M{x - 5.8} {y - 1.5} C{x - 6} {y - 8.6} {x + 6} {y - 8.6} {x + 5.8} {y - 1.5} C{x + 5.8} {y + 3.6} {x + 2.8} {y + 6.6} {x + .5} {y + 6.6} "
           f"C{x - 2.6} {y + 6.6} {x - 5.7} {y + 3.4} {x - 5.8} {y - 1.5} Z", s.grad(shade(skin, .12), shade(skin, -.12), True), shade(skin, -.38), .6)
    if back:
        drop = 11 if long else 4.6
        s.path(f"M{x - 6.4} {y - 1} C{x - 7} {y - 10} {x + 7} {y - 10} {x + 6.4} {y - 1} C{x + 6.6} {y + drop * .7} {x + 4} {y + drop} {x} {y + drop} "
               f"C{x - 4} {y + drop} {x - 6.6} {y + drop * .7} {x - 6.4} {y - 1} Z", s.grad(shade(hair, .16), shade(hair, -.2), True))
        for i in (-3, 0, 3):
            s.line([(x + i * .6, y - 6), (x + i, y + drop - 2.4)], shade(hair, .26), .7, .55)
    else:
        if look.get("beard"):
            s.path(f"M{x - 5.7} {y} C{x - 5.6} {y + 9.6} {x + 6} {y + 9.6} {x + 5.7} {y} C{x + 4} {y + 2.4} {x + 2.6} {y + 2.2} {x + 1} {y + 2.4} "
                   f"C{x - 1.6} {y + 2.2} {x - 3.6} {y + 2.4} {x - 5.7} {y} Z", s.grad(shade(hair, .12), shade(hair, -.15)))
        s.line([(x - .7, y + 4), (x + 1, y + 4.6), (x + 2.8, y + 3.9)], "#a5483f", 1)
        s.line([(x + 1.3, y), (x + 2, y + 1.7), (x + .9, y + 2)], shade(skin, -.36), .8)
        for eye in (-2.1, 3.3):
            s.ellipse(x + eye, y - .5, 1.45, 1.3, "#fdfaf4")
            s.ellipse(x + eye + .35, y - .4, .85, 1.05, look["eyes"])
            s.ellipse(x + eye + .1, y - .8, .3, .3, "#ffffff")
            s.line([(x + eye - 1.4, y - 2.6), (x + eye + 1.2, y - 2.9)], shade(hair, -.2), .9)
        if long:
            for cheek in (-3.4, 4):
                s.ellipse(x + cheek, y + 1.9, 1.2, .8, "#e07a6a", .4)
        s.path(f"M{x - 6.4} {y + .6} C{x - 7.6} {y - 10.4} {x + 7.4} {y - 10.4} {x + 6.4} {y - .2} C{x + 5.4} {y - 3.6} {x + 3} {y - 4.6} {x + 1} {y - 4.8} "
               f"C{x - 2} {y - 4.4} {x - 5} {y - 3.6} {x - 6.4} {y + .6} Z", s.grad(shade(hair, .2), shade(hair, -.12), True))
        s.line([(x - 4.6, y - 4.6), (x - .5, y - 7.4), (x + 3.4, y - 7)], shade(hair, .34), .8, .6)
    if "hat" in look:
        c = look["hat"]
        s.ellipse(x, y - 4.4, 10.4, 3.4, shade(c, -.3))
        s.ellipse(x, y - 5.1, 10.4, 3.2, c)
        s.path(f"M{x - 5.6} {y - 5.2} C{x - 5.2} {y - 13.4} {x + 5.2} {y - 13.4} {x + 5.6} {y - 5.2} C{x + 3} {y - 3.6} {x - 3} {y - 3.6} {x - 5.6} {y - 5.2} Z", s.grad(shade(c, .24), shade(c, -.12), True))
        s.line([(x - 5.4, y - 6), (x, y - 4.7), (x + 5.4, y - 6)], "#8c4a2c", 1.5)

    if back:
        arm(pose["back"], rear, shirt, False)
    else:
        arm(pose["front"], front, shirt, True)


def tool(s, kind, hand, angle):
    """Martelo, machado ou vara, com o cabo saindo da mão no ângulo dado em graus."""
    a = math.radians(angle)
    along, side = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a))
    at = lambda u, v: (hand[0] + along[0] * u + side[0] * v, hand[1] + along[1] * u + side[1] * v)
    if kind == "rod":
        s.line([at(-5, 0), at(26, 0)], "#5b3b20", 2)
        s.line([at(-5, 0), at(26, 0)], "#c79a5b", 1.1)
        return
    if kind == "spear":
        s.line([at(-16, 0), at(16, 0)], "#5b3b20", 2.4)
        s.line([at(-16, 0), at(16, 0)], "#b98450", 1.4)
        s.poly([at(15, -2.4), at(21.5, 0), at(15, 2.4)], "#c3cad0", "#434a51", .8)
        return
    length = 11 if kind == "hammer" else 14
    s.line([at(-3, 0), at(length, 0)], "#5b3b20", 2.4)
    s.line([at(-3, 0), at(length, 0)], "#a8743f", 1.4)
    if kind == "hammer":
        s.poly([at(length - 2.2, -4), at(length + 2.2, -4), at(length + 2.2, 4.4), at(length - 2.2, 4.4)], "#9aa3ab", "#434a51", .8)
        s.line([at(length + 1.2, -3), at(length + 1.2, 3.4)], "#dfe5ea", .9)
    else:
        s.poly([at(length - 3, -1.4), at(length + 1.6, -1.4), at(length + 3.2, 6.4), at(length - 5, 6.4)], "#a9b2ba", "#434a51", .8)
        s.line([at(length - 4.6, 5.9), at(length + 2.8, 5.9)], "#eef3f6", 1.2)


def people():
    """Uma linha por pessoa; os quadros de POSES vistos de frente e, depois, os mesmos de costas."""
    looks = [
        dict(skin="#dba27a", hair="#4a2f1d", shirt="#e0a02f", pants="#6a5238", eyes="#3d2a1a", hat="#c9a35d", beard=True),
        dict(skin="#e8b893", hair="#8e4a24", shirt="#3f82c4", pants="#4f5866", eyes="#2f6b46", long=True),
        dict(skin="#a56b45", hair="#2b211c", shirt="#c04f43", pants="#5d4d36", eyes="#2a1a12", beard=True),
        dict(skin="#f0c6a2", hair="#d9a441", shirt="#7f58b5", pants="#4d5945", eyes="#2f5f9a", long=True),
        dict(skin="#c98d63", hair="#1f1a1c", shirt="#4d9a78", pants="#6b5a45", eyes="#2b1d14"),
        dict(skin="#8f5a3a", hair="#3a2219", shirt="#d9774a", pants="#55506a", eyes="#22160f", long=True),
    ]
    # As mesmas pessoas com roupa de pele ficam nas linhas de baixo.
    looks += [dict(look, coat=True, shirt=look["shirt"]) for look in looks]
    s = Svg(PERSON_W * 2 * len(POSES), PERSON_H * len(looks), 0, 0)
    for row, look in enumerate(looks):
        for col in range(2 * len(POSES)):
            s.ax, s.ay = PERSON_W * col + 20, PERSON_H * row + 58
            person(s, look, POSES[col % len(POSES)], col >= len(POSES))
    s.save("people")


def icons():
    """Ícones de 24 pixels para botões, tarefas e estoque."""
    def icon(name, draw):
        s = Svg(24, 24, 12, 12)
        draw(s)
        s.save(f"icon_{name}")

    def hammer(s):
        s.line([(-7.5, 8.5), (2.5, -2)], "#4e3018", 4.6)
        s.line([(-7.5, 8.5), (2.5, -2)], "#c98d4e", 3)
        s.poly([(-4.4, -5), (.4, -9.8), (9.8, -.4), (5, 4.4)], s.grad("#e3e9ed", "#8d98a2"), "#3b4249", 1.3)
        s.line([(-1.6, -5), (.6, -7.2)], "#ffffff", 1.2, .8)

    def drop(s):
        s.path("M0 -10 C5 -3.4 7.4 .4 7.4 3.4 C7.4 7.6 4 10 0 10 C-4 10 -7.4 7.6 -7.4 3.4 C-7.4 .4 -5 -3.4 0 -10 Z",
               s.grad("#8fdcf7", "#2b8fc9"), "#17577f", 1.2)
        s.path("M-4.2 3 C-4.2 5.6 -2.6 7 -.6 7.4", "none", "#e3f8ff", 1.6)

    def fruit(s):
        s.line([(-4, 3), (1, -8), (5, 3)], "#4f7a34", 1.6)
        s.path("M1 -8 C4 -11.4 8.4 -10.6 10 -8 C7 -5.4 3.4 -5.8 1 -8 Z", "#6fb04b", "#3f6f2b", .8)
        for x in (-4.6, 5):
            s.ellipse(x, 4.6, 5.2, 5.2, "#8e1a35")
            s.ellipse(x, 4.4, 4.5, 4.5, "#e23b56")
            s.ellipse(x - 1.6, 2.7, 1.3, 1, "#ffd0d5")

    def axe(s):
        s.line([(-6, 9.5), (4, -8)], "#4e3018", 4.4)
        s.line([(-6, 9.5), (4, -8)], "#c98d4e", 2.8)
        s.path("M.6 -8.6 L6 -5.4 C8.6 -2.6 9.6 .6 9 4.4 C5.4 3.6 1.4 1.4 -2.2 -3.4 Z", s.grad("#e9eef1", "#8d98a2"), "#3b4249", 1.2)

    def demolish(s):
        s.poly([(-9, 9), (-9, 1), (-4, 1), (-4, -3), (1, -3), (1, 9)], "#b98a5c", "#553a22", 1.2)
        s.line([(-9, 5), (1, 5)], "#553a22", 1)
        s.line([(3, -9), (10, -2)], "#7d1f1a", 4.4)
        s.line([(10, -9), (3, -2)], "#7d1f1a", 4.4)
        s.line([(3, -9), (10, -2)], "#f0614f", 2.6)
        s.line([(10, -9), (3, -2)], "#f0614f", 2.6)

    def logs(s):
        for x, y in ((-4.4, 5), (4.4, 5), (0, -2.6)):
            s.line([(x + 4, y - 4), (x, y)], "#4e3018", 9.4)
            s.line([(x + 4, y - 4), (x, y)], "#9a6b40", 7.4)
            s.ellipse(x, y, 4.3, 4.3, "#4e3018")
            s.ellipse(x, y, 3.5, 3.5, "#e8c08a")
            s.ellipse(x, y, 1.6, 1.6, "#bd8b52")

    def stone(s):
        s.poly([(-9.6, 5), (-7, -4), (-.6, -8.4), (6.6, -5.4), (9.8, 3), (6, 8.4), (-5.6, 8.6)], s.grad("#c9c4bd", "#7f7a75"), "#3f3c39", 1.3)
        s.poly([(-7, -4), (-.6, -8.4), (6.6, -5.4), (.4, -1.4)], "#e6e2dc")
        s.line([(.4, -1.4), (1.4, 8)], "#6b6661", 1.1)

    def bucket(s):
        s.path("M-7 -4 C-6 -13 6 -13 7 -4", "none", "#3b4249", 1.7)
        s.path("M-8 -4 L-5.6 8 C-3 10 3 10 5.6 8 L8 -4 Z", s.grad("#cf9a62", "#85572f", True), "#4e3018", 1.2)
        s.path("M-7 1.2 C-3 3.4 3 3.4 7 1.2", "none", "#4b4f55", 1.6)
        s.ellipse(0, -4, 8, 2.8, "#4e3018")
        s.ellipse(0, -4, 6.8, 2, "#58b4de")

    def basket(s):
        s.path("M-7.6 -2 C-6 -13 6 -13 7.6 -2", "none", "#8a5a28", 2)
        s.path("M-9 -2 L-6.4 8 C-3 9.8 3 9.8 6.4 8 L9 -2 Z", s.grad("#e3b46c", "#9c6d33", True), "#5f3f18", 1.2)
        for y in (1.2, 4.6):
            s.line([(-7.6, y), (0, y + 1.2), (7.6, y)], "#7d5526", 1)
        for x in (-4, 0, 4):
            s.line([(x, -1), (x * .8, 8.4)], "#7d5526", .9)
        s.ellipse(0, -2, 9, 2.6, "#7d5526")

    def rod(s):
        s.line([(-9, 9.5), (6, -9)], "#4e3018", 3)
        s.line([(-9, 9.5), (6, -9)], "#d9a765", 1.7)
        s.line([(6, -9), (8.4, 2.4)], "#e8f1f5", 1)
        s.path("M8.4 2.4 L8.4 6 C8.4 9.4 4 9 4.6 6", "none", "#c3ccd3", 1.6)

    def knife(s):
        s.line([(-8.5, 8.5), (-2.6, 2.6)], "#4e3018", 5)
        s.line([(-8.5, 8.5), (-2.6, 2.6)], "#c98d4e", 3.2)
        s.path("M-4 .6 L6 -9.4 C9.4 -9.6 9 -5 6.6 -2.4 L-.6 4 Z", s.grad("#eef2f5", "#929da7"), "#3b4249", 1.2)

    def spear(s):
        s.line([(-9.5, 9.5), (4, -4)], "#4e3018", 3.4)
        s.line([(-9.5, 9.5), (4, -4)], "#d9a765", 2)
        s.poly([(1.4, -3.4), (9.8, -9.8), (3.4, -1.4)], "#d3dade", "#3b4249", 1.2)
        s.line([(.6, -2.6), (2.6, -.6)], "#c0503f", 2)

    def coat(s):
        s.path("M-4 -9 L-10 -4.6 L-7.4 1 L-5.6 -.4 L-6 9 L6 9 L5.6 -.4 L7.4 1 L10 -4.6 L4 -9 Z", s.grad("#a47a52", "#6d4b31"), "#3e2816", 1.2)
        s.line([(0, -6), (0, 8)], "#3e2816", 1)
        for x in (-4.8, -2.4, 0, 2.4, 4.8):
            s.ellipse(x, 8.8, 1.7, 1.5, "#f0e3cd")
            s.ellipse(x * .8, -8.4 + (1.4 - abs(x) * .3), 1.7, 1.5, "#f0e3cd")

    def hide(s):
        s.path("M-3 -9.6 L3 -9.6 L4 -6 L9.4 -7.6 L8 -1.6 L6 1 L9 7.6 L4 6.4 L0 9.8 L-4 6.4 L-9 7.6 L-6 1 L-8 -1.6 L-9.4 -7.6 L-4 -6 Z",
               s.grad("#c0966a", "#825b3b"), "#46301d", 1.2)
        s.path("M-3 -4 C-1 -2 1 -2 3 -4", "none", "#e3c8a2", 1.2)
        s.path("M-2.6 2 C-1 4 1 4 2.6 2", "none", "#e3c8a2", 1.2)

    def net(s):
        s.line([(-10, 10), (-3, 3)], "#4e3018", 3.4)
        s.line([(-10, 10), (-3, 3)], "#d9a765", 2)
        s.ellipse(3, -3, 7.6, 7.6, "#4e3018")
        s.ellipse(3, -3, 6.2, 6.2, "#2f5568")
        for d in (-3.4, 0, 3.4):
            r = math.sqrt(6.2 ** 2 - d ** 2)
            s.line([(3 + d, -3 - r), (3 + d, -3 + r)], "#e8f1f5", .9)
            s.line([(3 - r, -3 + d), (3 + r, -3 + d)], "#e8f1f5", .9)

    def speaker(s):
        s.poly([(-9.6, -3.4), (-5.4, -3.4), (0, -8.4), (0, 8.4), (-5.4, 3.4), (-9.6, 3.4)], s.grad("#e9eef1", "#a3adb6"), "#3b4249", 1.3)

    def sound(s):
        speaker(s)
        s.path("M3 -3.6 C5 -1.6 5 1.6 3 3.6", "none", "#e9eef1", 1.9)
        s.path("M5.8 -6.6 C9.8 -3 9.8 3 5.8 6.6", "none", "#e9eef1", 1.9)

    def mute(s):
        speaker(s)
        s.line([(3.4, -3.4), (10, 3.4)], "#f0614f", 2.4)
        s.line([(10, -3.4), (3.4, 3.4)], "#f0614f", 2.4)

    for name, draw in dict(hammer=hammer, sound=sound, mute=mute, water=drop, food=fruit, wood=logs, demolish=demolish, stone=stone, axe=axe, bucket=bucket, basket=basket,
                           rod=rod, net=net, knife=knife, spear=spear, coat=coat, hide=hide, hunt=lambda s: meat(s, 0, 0, 1.02),
                            fish=lambda s: fish(s, 0, 0, 1.12)).items():
        icon(name, draw)


def grave():
    s = Svg(28, 30, 14, 24)
    s.shadow(9, 4, 1, 1)
    s.ellipse(0, 1, 9, 3.6, "#8a6b47")
    s.line([(0, 0), (0, -18)], "#7d5634", 3)
    s.line([(-5.5, -12), (5.5, -12)], "#96693f", 3)
    s.save("grave")


if __name__ == "__main__":
    pine("pine_a", 1, "#2f7a4b")
    pine("pine_b", 7, "#3a8550")
    oak("oak", 3, "#5a9a3f")
    pine("pine_a_winter", 1, "#2f6a52", snow=True)
    pine("pine_b_winter", 7, "#39755a", snow=True)
    oak("oak_autumn", 3, "#cf7a2c")
    oak("oak_winter", 3, "#5a9a3f", bare=True)
    stump()
    bush()
    bush("bush_autumn", "#a98a35")
    bush("bush_winter", "#5f7f5c", snow=True)
    berry()
    rocks()
    ground_details()
    hut("storehouse", .47, 32, 60, "#9c6a43", "#8f5a43")
    for stage in range(HUT_STAGES):
        hut(f"storehouse_work_{stage}", .47, 32, 60, "#9c6a43", "#8f5a43", stage)
    tent_works()
    camp()
    goods()
    stones()
    fish_basket()
    workbench()
    animals()
    hides()
    embers()
    boat()
    people()
    icons()
    grave()
    print(f"{len(list(OUT.glob('*.svg')))} desenhos em {OUT}")
