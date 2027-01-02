#!/usr/bin/env python3
"""Gera os ícones SVG de assets/sprites. Uso: python3 tools/art/generate_icons.py

O resto dos desenhos vem de render_scenery.py e render_people.py.
"""
import colorsys
import math
import re
from pathlib import Path

OUT = Path(__file__).resolve().parents[2] / "assets" / "sprites"


def mute(color):
    """Tira a vivacidade da cor, para os ícones combinarem com os tons de terra do jogo."""
    hue, light, vivid = colorsys.rgb_to_hls(*(int(color[0][i:i + 2], 16) / 255 for i in (1, 3, 5)))
    return "#" + "".join(f"{round(c * 255):02x}" for c in colorsys.hls_to_rgb(hue, light * .86, vivid * .55))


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

    def save(self, name):
        OUT.mkdir(parents=True, exist_ok=True)
        (OUT / f"{name}.svg").write_text(
            f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}">'
            f'<defs>{re.sub("#[0-9a-f]{6}", mute, "".join(self.defs))}</defs>\n' + re.sub("#[0-9a-f]{6}", mute, "\n".join(self.body)) + "\n</svg>\n")


def fish(s, x, y, k=1):
    """Peixe virado para a esquerda, com 18 pixels de ponta a ponta."""
    p = lambda a, b: f"{x + a * k:.2f} {y + b * k:.2f}"
    s.path(f"M{p(4, 0)} L{p(10, -5)} L{p(8.6, 0)} L{p(10, 5)} Z", "#4f86a3", "#234a60", .9 * k)
    s.path(f"M{p(-9, .4)} C{p(-5, -6.6)} {p(2, -6)} {p(6, 0)} C{p(2, 5.6)} {p(-5, 5.8)} {p(-9, .4)} Z", s.grad("#8fc7de", "#dfeef2"), "#234a60", 1.1 * k)
    s.ellipse(x - 5 * k, y - 1 * k, 1.1 * k, 1.1 * k, "#16303d")
    s.path(f"M{p(-2.4, -3)} C{p(-1, -1)} {p(-1, 1)} {p(-2.4, 3.4)}", "none", "#4f86a3", .9 * k)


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

    def animals(s):
        """Galinha de perfil."""
        for x in (-1.6, 1.6):
            s.line([(x, 6), (x, 10)], "#c9a24a", 1.5)
        s.path("M-10 -5 C-8 -1 -5 -1 -2 -1 C1 -1 2 -4 2.6 -7 C3 -9.6 7 -9.6 7.4 -6.6 C7.6 -4 7 4 0 7 C-6 8 -10 2 -10 -5 Z", s.grad("#c0703f", "#7d3f22"), "#2b2f33", 1.2)
        s.path("M7.4 -6.4 L10.6 -5 L7.3 -4 Z", "#d9b25a", "#2b2f33", .7)
        s.path("M3 -8.6 C2.6 -11.6 5 -11 5 -10 C5.6 -11.8 8 -10.6 6.8 -8.6 Z", "#b5382c", "#2b2f33", .7)
        s.ellipse(5.4, -6.4, .9, .9, "#2b2f33")
        s.path("M-6 1 C-3 4 1 3 2.4 0", "none", "#5b2c17", 1.2)

    def field(s):
        s.line([(0, 10), (0, 2)], "#4f7a34", 2)
        s.path("M0 9 C-7 7 -9.6 1 -9 -5 C-4.6 -3 -1 2 0 9 Z", s.grad("#8fb257", "#4f7a34"), "#33521f", 1)
        s.path("M0 9 C7 7 9.6 1 9 -5 C4.6 -3 1 2 0 9 Z", s.grad("#8fb257", "#4f7a34"), "#33521f", 1)
        s.path("M0 5 C-3.8 3 -4.4 -5 0 -10.4 C4.4 -5 3.8 3 0 5 Z", s.grad("#f3cf62", "#cf922c"), "#7a5218", 1)
        for y in (-5.6, -2.8, 0, 2.6):
            s.line([(-2.4, y), (2.4, y)], "#8f641f", .7, .8)

    def broom(s):
        s.line([(-9, -10), (2, 2)], "#4e3018", 3.4)
        s.line([(-9, -10), (2, 2)], "#d9a765", 2)
        s.path("M0.4 4 L4.2 0.2 C8 2 10.4 5.4 10.6 9 C7.6 11 4.2 11 1.6 10.6 C0.4 8.4 -0.2 6.2 0.4 4 Z", s.grad("#e0b45a", "#a8752c"), "#5a3a16", 1)
        for a, b in (((2, 4.4), (3.4, 10.4)), ((3.2, 3.2), (6.8, 10.2)), ((4.4, 2.2), (9.4, 8.8))):
            s.line([a, b], "#7a5218", .8, .8)
        s.line([(0.2, 3.8), (4, 0.2)], "#8a3f2a", 1.8)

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

    def priorities(s):
        for y, x, color in ((-6.5, 4, "#c9a24a"), (0, -4, "#8a9a6a"), (6.5, 1, "#b5523c")):
            s.line([(-9.5, y), (9.5, y)], "#3b4249", 3.2)
            s.line([(-9.5, y), (9.5, y)], "#c3ccd3", 1.7)
            s.ellipse(x, y, 3.3, 3.3, "#2b2f33")
            s.ellipse(x, y, 2.4, 2.4, color)

    def newspaper(s):
        """Folha com manchete e duas colunas, com a ponta dobrada."""
        s.poly([(-8, -9.6), (8.4, -9.6), (8.4, 5.6), (4.4, 9.6), (-8, 9.6)], s.grad("#e2d3ab", "#b59c69"), "#2b2f33", 1.2)
        s.poly([(8.4, 5.6), (4.4, 9.6), (4.4, 5.6)], "#8f7a50", "#2b2f33", .9)
        s.line([(-5.4, -6.2), (5.8, -6.2)], "#3a3128", 2.4)
        for y in (-2.4, .4, 3.2, 6):
            s.line([(-5.4, y), (-1, y)], "#6d5a3c", 1.1)
            if y < 5:
                s.line([(1.4, y), (5.8, y)], "#6d5a3c", 1.1)

    def chronicle(s):
        """Livro aberto."""
        for side in (-1, 1):
            s.path(f"M0 -5 C{side * 3} -8 {side * 8} -8 {side * 10.4} -6 L{side * 10.4} 6.4 C{side * 8} 4.6 {side * 3} 4.6 0 7.4 Z", s.grad("#e2d3ab", "#b59c69"), "#2b2f33", 1.2)
            for y in (-3.2, -.4, 2.4):
                s.line([(side * 2.4, y), (side * 8, y - .7)], "#6b5630", 1)
        s.line([(0, -5), (0, 7.4)], "#2b2f33", 1.2)

    def stock(s):
        """Tábua de contas: riscos em grupos de cinco."""
        s.path("M-9.6 -7.6 L9.6 -8.4 L9.2 8 L-9.2 8.4 Z", s.grad("#b08a58", "#7a5a35"), "#2b2f33", 1.3)
        for x in (-5.6, 3):
            for i in range(3):
                s.line([(x + i * 2.6 - 1, -4), (x + i * 2.6 - 1, 4.2)], "#2f2214", 1.3)
            s.line([(x - 2.4, 2.6), (x + 5.6, -2.6)], "#2f2214", 1.3)

    def coins(s):
        """Pilha de moedas e uma encostada nela."""
        for y in (7, 3.6, .2, -3.2):
            s.ellipse(-3, y, 7.2, 3.9, "#2b2f33")
            s.ellipse(-3, y - .3, 6.1, 2.9, "#a5762c")
        s.ellipse(-3, -3.8, 6.1, 2.8, "#e0b659")
        s.ellipse(-3, -3.8, 3.6, 1.5, "#c0903c")
        s.ellipse(5.6, 4.4, 5.2, 5.6, "#2b2f33")
        s.ellipse(5.6, 4.4, 4.1, 4.5, "#e0b659")
        s.ellipse(5.6, 4.4, 2.3, 2.6, "#b0802f")

    def bank(s):
        """Cofre com cintas de ferro e uma moeda na frente."""
        s.path("M-10 -7.6 L10 -7.6 L10 8.4 L-10 8.4 Z", s.grad("#6d7680", "#434a52"), "#2b2f33", 1.3)
        for x in (-6.4, 6.4):
            s.line([(x, -7.4), (x, 8.2)], "#9aa2aa", 2)
        s.line([(-10, -2.4), (10, -2.4)], "#2b2f33", 1.2)
        s.ellipse(0, 1.6, 4.4, 4.4, "#2b2f33")
        s.ellipse(0, 1.6, 3.5, 3.5, "#e0b659")
        s.ellipse(0, 1.6, 1.8, 1.8, "#b0802f")

    def follow(s):
        """Bandeirola que marca quem o jogador acompanha."""
        s.path("M-6 -10 L6 -10 L6 9.4 L0 4 L-6 9.4 Z", s.grad("#e0b659", "#a5762c"), "#2b2f33", 1.3)
        s.ellipse(0, -3.6, 2.6, 2.6, "#5b3d17")

    def camp(s):
        """Barraca vista de frente."""
        s.poly([(-10, 8), (0, -8), (10, 8)], s.grad("#e0cfa4", "#a08a5c"), "#2b2f33", 1.3)
        s.poly([(-3.6, 8), (0, -2), (3.6, 8)], "#4e3018")
        s.line([(-2.2, -11), (0, -8), (2.2, -11)], "#8a5a28", 1.6)

    def fire(s):
        for a in (-1, 1):
            s.line([(-8 * a, 9), (7 * a, 5.6)], "#8a5a28", 3)
        s.path("M0 -11 C2 -6 8 -3 6 3 C5 7 -5 7 -6 3 C-7 -1 -3 -2 -3 -5 C-1 -5 0 -8 0 -11 Z", s.grad("#e8a04a", "#c04a2a"), "#2b2f33", 1.2)
        s.path("M0 -3 C2 0 3.4 1.4 2.6 3.6 C2 5.4 -2 5.4 -2.6 3.4 C-3 1.4 -.6 0 0 -3 Z", "#f4dc8a")

    def turn(side):
        """Seta em volta de um ponto, para girar a câmera."""
        def draw(s):
            points = [(side * 7.6 * math.cos(math.radians(a)), 7.6 * math.sin(math.radians(a))) for a in range(-200, 41, 15)]
            s.line(points, "#2b2f33", 5)
            s.line(points, "#e0b659", 3)
            tip = points[0]
            s.poly([(tip[0] - 5, tip[1] - 1), (tip[0] + 5, tip[1] - 1), (tip[0], tip[1] + 6)], "#e0b659", "#2b2f33", 1.1)
        return draw

    def zoom(is_in):
        """Lupa com mais ou menos."""
        def draw(s):
            s.line([(4, 4), (9, 9)], "#2b2f33", 5)
            s.line([(4, 4), (9, 9)], "#c98d4e", 3)
            s.ellipse(-2, -2, 8, 8, "#2b2f33")
            s.ellipse(-2, -2, 6.6, 6.6, "#d8dde0")
            s.line([(-5.4, -2), (1.4, -2)], "#2b2f33", 2.2)
            if is_in:
                s.line([(-2, -5.4), (-2, 1.4)], "#2b2f33", 2.2)
        return draw

    def founder(s):
        """Uma pessoa no meio da mira: a câmera volta a ela."""
        for x, y in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
            s.line([(x * 10, y * 5.5), (x * 10, y * 10), (x * 5.5, y * 10)], "#e0b659", 2)
        s.ellipse(0, 5, 5.6, 4.6, "#2b2f33")
        s.ellipse(0, 5, 4.5, 3.6, "#8a9a6a")
        s.ellipse(0, -2.6, 4, 4.2, "#2b2f33")
        s.ellipse(0, -2.6, 3, 3.2, "#d8b48c")

    def knowledge(s):
        """Livro aberto."""
        for side in (-1, 1):
            s.path(f"M0 -6 C{side * 3} -9 {side * 7} -9 {side * 10.4} -7.4 L{side * 10.4} 6.6 C{side * 7} 5 {side * 3} 5 0 8 Z", s.grad("#efe4c4", "#c9b88c"), "#2b2f33", 1.2)
            for y in (-3.6, -.6, 2.4):
                s.line([(side * 2.6, y), (side * 8, y - .8)], "#7a6a4a", 1.1)

    def people(s):
        for x, y, color in ((4, -1.2, "#8a9a6a"), (-3, .8, "#c9a24a")):
            s.ellipse(x, y + 8, 6.4, 5.6, "#2b2f33")
            s.ellipse(x, y + 8, 5.3, 4.6, color)
            s.ellipse(x, y - 2.6, 4.3, 4.6, "#2b2f33")
            s.ellipse(x, y - 2.6, 3.2, 3.5, "#d8b48c")

    def mood(color, mouth, brow):
        def face(s):
            s.ellipse(0, 0, 10, 10, "#2b2f33")
            s.ellipse(0, 0, 8.7, 8.7, color)
            for side in (-1, 1):
                s.ellipse(side * 3.4, -1.2, 1.2, 1.5, "#2b2f33")
                s.line([(side * 5.4, -4.4 + brow[0]), (side * 1.9, -4.4 + brow[1])], "#2b2f33", 1.2)
            s.line([(-3.8, 4 + mouth[0]), (-1.9, 4 + mouth[1]), (0, 4 + mouth[2]), (1.9, 4 + mouth[1]), (3.8, 4 + mouth[0])], "#2b2f33", 1.4)
        return face

    moods = dict(
        mood_content=mood("#8fae6b", (-1, .7, 1.2), (0, 0)), mood_calm=mood("#b9b08a", (0, .3, .4), (0, 0)),
        mood_tense=mood("#d0a04c", (.4, 0, 0), (-.3, .9)), mood_stressed=mood("#b5523c", (1.6, .2, -.4), (-.8, 1.4)),
        mood_grief=mood("#7f97ad", (1.5, .4, 0), (1.3, -.7)))
    for name, draw in (moods | dict(turn_left=turn(1), turn_right=turn(-1), zoom_in=zoom(True), zoom_out=zoom(False), founder=founder, knowledge=knowledge, camp=camp, fire=fire, people=people, chronicle=chronicle, newspaper=newspaper, stock=stock, coins=coins, bank=bank, follow=follow, animals=animals, field=field, priorities=priorities, hammer=hammer, sound=sound, mute=mute, water=drop, food=fruit, wood=logs, demolish=demolish, stone=stone, axe=axe, bucket=bucket, basket=basket,
                           rod=rod, broom=broom, net=net, knife=knife, spear=spear, coat=coat, hide=hide, hunt=lambda s: meat(s, 0, 0, 1.02),
                            fish=lambda s: fish(s, 0, 0, 1.12))).items():
        icon(name, draw)


if __name__ == "__main__":
    icons()
