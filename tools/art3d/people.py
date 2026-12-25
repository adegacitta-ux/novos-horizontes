#!/usr/bin/env python3
"""Monta as pessoas em 3D, com ossos, e grava as poses que o jogo mistura.

A aparência de cada uma vem de LOOKS, e as poses, de POSES, em tools/art/render_people.py: os mesmos rostos e gestos do 2D.
O corpo é feito em pé, com os braços soltos. Medidas em relação à altura; f: frente, s: lado direito, z: para cima.
Uso: python3 tools/art3d/people.py. Precisa dos pacotes bpy e pillow, por causa de tools/art.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "art"))
import render_ages
import render_people as people
from blender_kit import linear

from kit import write_primitives

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "assets" / "world3d" / "models"
POSES = ROOT / "data" / "world3d" / "poses.json"
HEIGHT = 1.75

HIP, KNEE, ANKLE, SHOULDER, ELBOW, WRIST = .49, .265, .045, .79, .625, .46
BONES = ["hips", "chest", "head", "arm_r", "arm_l", "forearm_r", "forearm_l", "hand_r", "hand_l", "thigh_r", "thigh_l", "shin_r", "shin_l", "foot_r", "foot_l"]
LEATHER, DARK = "#3a2c21", "#17110e"

ramp = lambda x, a, b: float(np.clip((x - a) / (b - a), 0, 1)) if a != b else float(x > a)
soft = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


class Body:
    """Junta tubos e bolas, cada ponto com a cor e os ossos que o levam."""

    def __init__(self, look):
        self.look, self.wide = look, look.get("wide", 1) * (.93 if look.get("long") else 1)
        self.arm = .118 * self.wide
        self.parts, self.count = [], 0

    def grid(self, points, color, bones, vary=.12, scale=14.0, rough=.95, bump=.35, wrap=True, inside=None):
        """points: linhas x colunas x 3; color e bones podem ser funções do ponto."""
        points = np.asarray(points, float)
        rows, cols, _ = points.shape
        if wrap:
            points = np.concatenate([points, points[:, :1]], 1)
        index = np.arange(rows * points.shape[1]).reshape(rows, -1)
        a, b, c, d = index[:-1, :-1].ravel(), index[:-1, 1:].ravel(), index[1:, 1:].ravel(), index[1:, :-1].ravel()
        faces = np.concatenate([np.stack([a, b, c], 1), np.stack([a, c, d], 1)])
        flat = points.reshape(-1, 3)
        across = np.cross(flat[faces[:, 1]] - flat[faces[:, 0]], flat[faces[:, 2]] - flat[faces[:, 0]])
        middle = flat.mean(0) if inside is None else np.asarray(inside)
        if (across * (flat[faces].mean(1) - middle)).sum() < 0:
            faces, across = faces[:, ::-1], -across
        normals = np.zeros_like(flat)
        for k in range(3):
            np.add.at(normals, faces[:, k], across)
        if wrap:
            # Na emenda, a mesma normal dos dois lados.
            n = normals.reshape(rows, -1, 3)
            n[:, 0] += n[:, -1]
            n[:, -1] = n[:, 0]
        normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-12)
        step = np.linalg.norm(np.diff(points, axis=1, prepend=points[:, :1]), axis=2).cumsum(1).max(0)
        down = np.linalg.norm(np.diff(points, axis=0, prepend=points[:1]), axis=2).cumsum(0).max(1)
        uv = np.stack(np.broadcast_arrays(step[None, :], down[:, None]), -1).reshape(-1, 2) * scale / 8
        shades = np.array([np.sqrt(linear(color))] * len(flat)) if isinstance(color, str) else np.sqrt(np.array([color(p) for p in flat]))
        weights = np.zeros((len(flat), len(BONES)))
        for i, p in enumerate(flat):
            for name, w in (bones(p) if callable(bones) else {bones: 1}).items():
                weights[i, BONES.index(name)] = w
        keep = np.argsort(-weights, 1)[:, :4]
        held = np.take_along_axis(weights, keep, 1)
        held /= held.sum(1, keepdims=True)
        keep[held == 0] = 0
        self.parts.append(dict(points=flat, normals=normals, uvs=uv, colors=np.concatenate([shades, np.full((len(flat), 1), vary)], 1),
                               extra=np.tile([rough, bump], (len(flat), 1)), bones=keep, weights=held, faces=faces + self.count))
        self.count += len(flat)

    def loft(self, rings, color, bones, sides=16, cap=True, **kind):
        """Anéis deitados: centro (f, s, z), quanto vai à frente, atrás e para os lados."""
        rows = []
        for (f, s, z), front, back, side in rings:
            w = np.arange(sides) * math.tau / sides
            c = np.cos(w)
            rows.append(np.stack([f + np.where(c > 0, front, back) * c, s + side * np.sin(w), np.full(sides, z)], 1))
        self.closed(rows, color, bones, cap, **kind)

    def tube(self, path, radii, color, bones, sides=8, cap=True, **kind):
        path = np.asarray(path, float)
        radii = radii if isinstance(radii, (list, tuple)) else [radii] * len(path)
        rows, side = [], None
        for i, p in enumerate(path):
            along = path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]
            along /= np.linalg.norm(along)
            if side is None:
                side = np.cross(along, (0, 1, 0) if abs(along[1]) < .9 else (1, 0, 0))
            side = side - along * side.dot(along)
            side /= np.linalg.norm(side)
            other = np.cross(along, side)
            w = np.arange(sides)[:, None] * math.tau / sides
            rows.append(p + (np.cos(w) * side + np.sin(w) * other) * radii[i])
        self.closed(rows, color, bones, cap, **kind)

    def closed(self, rows, color, bones, cap, **kind):
        if cap:
            rows = [np.tile(rows[0].mean(0), (len(rows[0]), 1)), *rows, np.tile(rows[-1].mean(0), (len(rows[0]), 1))]
        self.grid(rows, color, bones, **kind)

    def ball(self, center, size, color, bones, detail=8, **kind):
        size = np.broadcast_to(np.asarray(size, float), 3)
        up = np.linspace(-math.pi / 2, math.pi / 2, detail)
        w = np.arange(detail + 4) * math.tau / (detail + 4)
        self.grid([np.stack([np.cos(e) * np.cos(w), np.cos(e) * np.sin(w), np.full(len(w), np.sin(e))], 1) * size + center for e in up], color, bones, **kind)

    def save(self, path):
        whole = {key: np.concatenate([p[key] for p in self.parts]) for key in self.parts[0]}
        # Do corpo (frente, direita, alto) para o espaço dos modelos, com a frente em -y.
        turn = np.array([[0, -1, 0], [-1, 0, 0], [0, 0, 1.]])
        whole["points"], whole["normals"] = whole["points"] @ turn.T * HEIGHT, whole["normals"] @ turn.T
        whole["faces"] = whole["faces"][:, ::-1]
        rest = dict(hips=(0, 0, HIP), chest=(0, 0, .6), head=(0, 0, .875))
        for name, side in (("r", 1), ("l", -1)):
            rest |= {f"arm_{name}": (0, side * self.arm, SHOULDER), f"forearm_{name}": (0, side * self.arm, ELBOW), f"hand_{name}": (0, side * self.arm, WRIST),
                     f"thigh_{name}": (0, side * .05, HIP), f"shin_{name}": (0, side * .05, KNEE), f"foot_{name}": (0, side * .05, ANKLE)}
        write_primitives({"worn": whole}, path, [(name, turn @ np.array(rest[name]) * HEIGHT) for name in BONES])
        return len(whole["faces"])


def spine(p):
    z = p[2]
    head, chest = ramp(z, .845, .885), ramp(z, .5, .67)
    return {"head": head, "chest": (1 - head) * chest, "hips": (1 - head) * (1 - chest)}


def limb(upper, lower, last, joint, end):
    def bones(p):
        low, tip = ramp(-p[2], -joint - .028, -joint + .028), ramp(-p[2], -end - .012, -end + .012) if last else 0
        return {upper: 1 - low, lower: low * (1 - tip), **({last: low * tip} if last else {})}
    return bones


# Altura e quanto o tronco vai à frente, atrás e para os lados: homem e mulher.
TORSO_M = [(.43, .058, .068, .088), (.47, .062, .074, .096), (.52, .06, .064, .09), (.57, .061, .056, .086), (.62, .064, .058, .092), (.67, .07, .062, .102), (.72, .073, .066, .111),
           (.76, .068, .066, .117), (.79, .056, .06, .116), (.812, .044, .052, .096), (.83, .035, .043, .062), (.845, .031, .036, .042)]
TORSO_F = [(.43, .06, .074, .1), (.47, .062, .08, .106), (.52, .056, .066, .094), (.57, .052, .052, .08), (.61, .054, .05, .081), (.65, .066, .052, .09), (.69, .082, .054, .1),
           (.72, .08, .056, .105), (.76, .062, .057, .11), (.79, .049, .053, .108), (.812, .04, .046, .088), (.83, .033, .039, .058), (.845, .029, .034, .039)]


def torso(b, color, grow=0.0, low=.43, high=.86, front=0.0, **kind):
    rings = [r for r in (TORSO_F if b.look.get("long") else TORSO_M) if low - .001 <= r[0] <= high]
    b.loft([((0, 0, z), f * 1 + grow + front, k + grow, s * b.wide + grow) for z, f, k, s in rings], color, spine, 24, **kind)


def legs(b):
    pants = b.look["pants"]
    for name, side in (("r", 1), ("l", -1)):
        bones = limb(f"thigh_{name}", f"shin_{name}", f"foot_{name}", KNEE, ANKLE + .01)
        at = lambda z, f=0.0: (f, side * .05, z)
        k = b.wide ** .7
        b.loft([(at(.5), .056 * k, .066 * k, .05 * k), (at(.44), .055 * k, .06 * k, .051 * k), (at(.37), .049 * k, .05 * k, .047 * k), (at(.31), .043, .042, .041), (at(.285), .042, .039, .039),
                (at(.265), .042, .037, .038), (at(.245), .039, .037, .037), (at(.21), .036, .043, .038), (at(.17), .034, .042, .037), (at(.13), .035, .038, .036)], pants, bones, 14, bump=.5)
        # Bota de cano: dobra em cima, tornozelo e o pé, com sola.
        b.loft([(at(.165), .041, .046, .043), (at(.155), .043, .048, .045), (at(.12), .036, .041, .038), (at(.08), .033, .037, .033), (at(.055), .034, .038, .033)], LEATHER, bones, 14, vary=.25, rough=.7, bump=.3)
        for color, low, high, out in ((LEATHER, .012, 1, 0), (DARK, 0, .014, .003)):
            rows = []
            for f, half, top in ((-.047, .014, .03), (-.04, .024, .05), (-.02, .029, .062), (.01, .029, .066), (.035, .031, .053), (.06, .034, .041), (.085, .033, .034), (.103, .025, .028), (.112, .012, .02)):
                w = np.arange(12) * math.tau / 12
                tall = min(top, high)
                rows.append(np.stack([np.full(12, f + out * (1 if f > .03 else -1)), side * .05 + (half + out) * np.cos(w), low + (tall - low) * (.5 + .5 * np.sin(w))], 1))
            b.closed(rows, color, f"foot_{name}", True, vary=.25, rough=.7, bump=.3)


def skirt(b):
    def bones(p):
        side = soft(p[1], -.06, .06)
        leg, shin = ramp(-p[2], -.5, -.41), ramp(-p[2], -.3, -.2) * .85
        return {"hips": 1 - leg, "thigh_r": leg * side * (1 - shin), "thigh_l": leg * (1 - side) * (1 - shin), "shin_r": leg * side * shin, "shin_l": leg * (1 - side) * shin}

    rows, w = [], np.arange(36) * math.tau / 36
    for z, f, k, s in ((.555, .06, .06, .086), (.52, .064, .074, .1), (.47, .074, .09, .115), (.4, .083, .095, .122), (.32, .09, .1, .128), (.24, .098, .106, .134), (.17, .106, .112, .14), (.125, .11, .116, .143), (.12, .1, .106, .133)):
        # Pregas que se abrem para baixo.
        fold = 1 + .05 * np.sin(w * 9) * ramp(-z, -.52, -.15)
        c = np.cos(w)
        rows.append(np.stack([np.where(c > 0, f, k) * c * fold, s * np.sin(w) * fold, np.full(36, z)], 1))
    b.grid(rows, b.look["pants"], bones, bump=.5)
    if "vest" not in b.look:
        # Avental de trabalho.
        rows = [[(f + .012 - .02 * (x / .06) ** 2 * (1 + (1 - z) * .3), x * (1 + (.55 - z) * .8), z) for x in np.linspace(-.06, .06, 9)] for z, f in ((.548, .058), (.5, .068), (.42, .082), (.33, .092), (.24, .1))]
        b.grid(rows, "#a39678", bones, wrap=False, inside=(-1, 0, .4), bump=.5)


def arms(b, sleeve, coat=False):
    skin, side_grow = b.look["skin"], .012 if coat else 0
    for name, side in (("r", 1), ("l", -1)):
        bones = limb(f"arm_{name}", f"forearm_{name}", f"hand_{name}", ELBOW, WRIST)
        s = side * b.arm
        at = lambda z: (0, s, z)
        g = side_grow
        thin = .9 if b.look.get("long") else 1
        # Ombro arredondado e manga; a da camisa é dobrada abaixo do cotovelo.
        end = .475 if coat else .575
        b.loft([((0, s - side * .012, .822), .012 + g, .014 + g, .014 + g), ((0, s - side * .006, .812), .03 * thin + g, .032 * thin + g, .026 * thin + g),
                (at(.79), .039 * thin + g, .041 * thin + g, .033 * thin + g), (at(.75), .038 * thin + g, .038 * thin + g, .034 * thin + g), (at(.7), .034 * thin + g, .034 * thin + g, .032 * thin + g),
                (at(.655), .032 * thin + g, .032 * thin + g, .03 * thin + g), (at(.625), .031 * thin + g, .032 * thin + g, .03 * thin + g), (at(.6), .031 * thin + g, .03 * thin + g, .03 * thin + g),
                (at(end + .012), .032 * thin + g, .031 * thin + g, .031 * thin + g), (at(end), .033 * thin + g, .032 * thin + g, .032 * thin + g), (at(end - .002), .024, .024, .023)],
               sleeve, bones, 14, bump=1 if coat else .5, vary=.4 if coat else .12, scale=34 if coat else 14)
        if coat:
            if name == "r":
                fur(b, (0, 0, .82), .062, .078, spine)
            fur(b, at(.478), .036, .034, bones, 9, .012)
            continue
        b.loft([(at(.64), .022, .022, .022), (at(.6), .027 * thin, .026 * thin, .026 * thin), (at(.56), .027 * thin, .026 * thin, .025 * thin), (at(.51), .021 * thin, .02 * thin, .019 * thin), (at(.47), .018 * thin, .017 * thin, .0145 * thin), (at(.452), .018 * thin, .017 * thin, .013 * thin)],
               skin, bones, 12, rough=.6, bump=.1)
        hand(b, side, s, f"hand_{name}", skin, thin)


def hand(b, side, s, bone, skin, thin):
    """Palma virada para a perna e dedos meio fechados, prontos para segurar."""
    kind = dict(rough=.6, bump=.1, vary=.08)
    b.loft([((0, s, .462), .016 * thin, .016 * thin, .012), ((0, s, .445), .021 * thin, .02 * thin, .0125), ((0, s, .425), .024 * thin, .023 * thin, .0125), ((0, s, .408), .023 * thin, .023 * thin, .011)], skin, bone, 12, **kind)
    for i, long in enumerate((.92, 1.06, 1.0, .8)):
        f = .0175 - i * .0118
        x = lambda inward, down: (f * thin, s - side * inward * long, .41 - down * long)
        b.tube([x(-.001, 0), x(-.001, .017), x(.007, .031), x(.02, .036), x(.029, .029)], [.0068 * thin, .0066 * thin, .0062 * thin, .0056 * thin, .0044 * thin], skin, bone, 6, **kind)
    b.tube([(.018, s - side * .003, .44), (.029, s - side * .01, .424), (.03, s - side * .02, .408), (.026, s - side * .027, .398)], [.009 * thin, .0082 * thin, .007 * thin, .005 * thin], skin, bone, 6, **kind)


def fur(b, center, deep, across, bones, count=18, size=.024):
    """Gola ou punho de pele."""
    for k in range(count):
        a = math.tau * k / count
        b.ball(np.array(center) + (deep * math.cos(a), across * math.sin(a), .004 * math.sin(k * 2.3)), (size, size, size * 1.1), "#8d7a62", bones, 5, vary=.35, scale=40, bump=1)


CENTER = np.array([.012, 0, .935])


def skull(az, el, look):
    """Ponto do rosto: az a partir do nariz, el a partir do meio da cabeça."""
    woman = look.get("long", False)
    c, e = np.cos(el), np.sin(el)
    low = np.clip(-e, 0, 1)
    jaw = 1 - (.30 if woman else .22) * low ** 1.5
    front = np.cos(az) > 0
    f = c ** .92 * np.cos(az) * np.where(front, .054 - .004 * low, .062)
    s = c ** .92 * np.sin(az) * .0465 * jaw
    z = e * np.where(e > 0, .063, .068)
    g = lambda a0, e0, wa, we: np.exp(-((az - a0) / wa) ** 2 - ((el - e0) / we) ** 2)
    pair = lambda a0, *rest: g(a0, *rest) + g(-a0, *rest)
    nose = .9 if woman else 1.12
    out = (g(0, .1, .12, .2) * .007 + g(0, -.13, .13, .13) * .0145 + g(0, -.2, .1, .06) * .003) * nose + pair(.15, -.2, .08, .06) * .0045 * nose
    out += -pair(.36, .07, .19, .1) * .0065 + pair(.33, .25, .3, .07) * (.0015 if woman else .0035) + pair(.62, -.14, .22, .15) * .003
    out += g(0, -.45, .24, .05) * .0038 - g(0, -.505, .25, .018) * .0025 + g(0, -.56, .2, .05) * .0045 - g(0, -.68, .25, .05) * .002 + g(0, -.92, .28, .16) * (.004 if woman else .007)
    # Atrás do queixo o rosto recua para o pescoço.
    f = f + out - np.where(front, 0, low * .012)
    return np.stack(np.broadcast_arrays(f, s, z), -1)


def head(b):
    look, kind = b.look, dict(rough=.6, bump=.1, vary=.06)
    skin, hair = np.array(linear(look["skin"])), np.array(linear(look["hair"]))
    b.loft([((-.006, 0, .8), .036, .036, .04), ((-.004, 0, .84), .029, .031, .03), ((.0, 0, .87), .028, .032, .029), ((.004, 0, .905), .03, .034, .032)], look["skin"], spine, 14, **kind)
    az = np.concatenate([np.linspace(-.8, .8, 33), np.linspace(.95, math.tau - .95, 17)])
    el = np.concatenate([np.linspace(-math.pi / 2, -.95, 5), np.linspace(-.86, .42, 38), np.linspace(.55, math.pi / 2, 8)])
    a, e = np.meshgrid(az, el)
    points = skull(a, e, look)
    folded = (a + math.pi) % math.tau - math.pi
    g = lambda a0, e0, wa, we: np.exp(-((folded - a0) / wa) ** 2 - ((e - e0) / we) ** 2)
    pair = lambda a0, *rest: g(a0, *rest) + g(-a0, *rest)
    paint = np.broadcast_to(skin, (*a.shape, 3)).copy()

    def tint(color, amount):
        paint[:] = paint + (np.asarray(color) - paint) * np.clip(amount, 0, 1)[..., None]

    tint(skin * (1.12, .86, .8), pair(.62, -.2, .25, .16) * .6 + g(0, -.15, .14, .1) * .5)
    tint(skin * (.55, .5, .5), pair(.36, .08, .2, .085) * .75)
    tint(skin * (.95, .55, .5), (g(0, -.45, .21, .05) + g(0, -.56, .19, .055)) * (.95 if look.get("long") else .6))
    tint(skin * .28, g(0, -.507, .2, .016) * .9)
    slant = .22 + .05 * np.sin(np.clip(np.abs(folded) - .15, 0, .5) * 5)
    tint(hair * .7, np.exp(-((np.abs(folded) - .36) / .19) ** 4 - ((e - slant) / (.028 if look.get("long") else .042)) ** 2) * 1.1)
    if not look.get("long") and not look.get("beard"):
        tint(skin * .62 + hair * .1, soft(-e, .3, .5) * soft(1.5 - np.abs(folded), 0, .4) * .45)
    colors = iter(np.concatenate([paint, paint[:, :1]], 1).reshape(-1, 3))
    b.grid(points + CENTER, lambda _: next(colors), "head", **kind)
    for side in (1, -1):
        eye = CENTER + skull(np.array(side * .36), np.array(.075), look) + (-.0062, 0, 0)
        b.ball(eye, .0098, "#cfc6b8", "head", 8, vary=0, rough=.25, bump=0)
        b.ball(eye + (.0062, side * .0006, 0), (.0042, .0047, .0047), "#241812", "head", 7, vary=0, rough=.12, bump=0)
        # Pálpebra de cima, que dá expressão ao olhar.
        b.tube([eye + (.0045, side * x, .0052 - abs(x - .001) * .32) for x in (-.0095, -.005, 0, .005, .0095)], [.0016, .0027, .003, .0027, .0016], look["skin"], "head", 6, **kind)
        ear = CENTER + (-.004, side * .0455, -.002)
        b.ball(ear, (.012, .0055, .0185), look["skin"], "head", 8, **kind)
    fringe(b, look, hair)


def fringe(b, look, hair):
    """Cabelo, barba e chapéu: cascas que saem da pele aos poucos."""
    # O jogo reconhece cabelo e barba por estes dois valores, para embranquecer um no idoso e esconder o outro na criança.
    strand = dict(vary=.35, scale=30, rough=.55, bump=.7)
    beard = strand | dict(rough=.60)

    def shell(mask, thick, seed, **kind):
        az, el = np.meshgrid(np.arange(56) * math.tau / 56 - math.pi, np.linspace(-math.pi / 2 + .05, math.pi / 2, 40))
        cover = mask(az, el)
        base = skull(az, el, look)
        away = base / np.linalg.norm(base, axis=2, keepdims=True)
        locks = 1 + .22 * np.sin(az * 13 + seed + 2 * np.sin(el * 5)) + .12 * np.sin(az * 29 + el * 9)
        b.grid(base + CENTER + away * (cover * thick * locks - .0045 * (1 - cover))[..., None], look["hair"], "head", **kind)

    woman = look.get("long", False)
    line = lambda az: np.interp(np.abs(az), (0, .5, .95, 1.25, 1.6, 2.1, math.pi), (.72, .66, .5, -.12 if not woman else .1, .12, -.45, -.62))
    shell(lambda az, el: soft(el - line(az), -.03, .13), .014 if woman else .011, 1, **strand)
    if woman:
        # Trança ou coque, conforme a pessoa.
        if look.get("skirt"):
            b.ball(CENTER + (-.07, 0, .012), (.027, .03, .029), look["hair"], "head", 10, **strand)
        else:
            fall = lambda p: {"head": ramp(p[2], .84, .9), "chest": 1 - ramp(p[2], .84, .9)}
            for i in range(9):
                b.ball((-.062 - .012 * math.sin(i * .5), .006 * (-1) ** i, .925 - i * .021), (.02 - i * .001, .022 - i * .0012, .016), look["hair"], fall, 7, **strand)
    if look.get("beard"):
        def chin(az, el):
            edge = np.interp(np.abs(az), (0, .3, .75, 1.15, 1.45), (-.3, -.33, -.38, -.05, .12))
            lips = np.exp(-(az / .26) ** 4 - ((el + .51) / .1) ** 4)
            return soft(edge - el, -.03, .1) * soft(1.65 - np.abs(az), 0, .25) * (1 - .95 * lips)
        shell(chin, .015, 4, **beard)
    if "hat" in look:
        felt = dict(vary=.25, scale=10, rough=.95, bump=.4)
        w = np.arange(32) * math.tau / 32
        wave = .01 * np.sin(w * 2 + .6)
        disc = lambda r, z: np.stack([CENTER[0] - .004 + r * 1.08 * np.cos(w), r * np.sin(w), CENTER[2] + z + wave * (r - .055) / .06], 1)
        b.grid([disc(.052, .034), disc(.085, .031), disc(.116, .036), disc(.117, .04), disc(.085, .036), disc(.058, .04), disc(.055, .06), disc(.05, .083), disc(.04, .095), disc(.02, .092), disc(0, .09)],
               look["hat"], "head", **felt)
        b.grid([disc(.0585, .039), disc(.0592, .041), disc(.058, .052), disc(.0572, .053)], LEATHER, "head", rough=.7)


def person(look):
    b = Body(look)
    legs(b)
    torso(b, look["shirt"], 0, bump=.5)
    if look.get("skirt"):
        skirt(b)
    belt = [r for r in (TORSO_F if look.get("long") else TORSO_M) if r[0] == .52][0]
    if not look.get("skirt"):
        b.loft([((0, 0, z), belt[1] + g, belt[2] + g, belt[3] * b.wide + g) for z, g in ((.506, .002), (.508, .006), (.53, .006), (.532, .001))], LEATHER, spine, 24, cap=False, rough=.6, vary=.25)
        b.ball((belt[1] + .006, 0, .519), (.003, .012, .01), "#8a7a55", spine, 6, rough=.4)
    if "vest" in look:
        vest(b, look["vest"])
    else:
        # Correia da bolsa, atravessada no peito, e a bolsa no quadril.
        rings = TORSO_F if look.get("long") else TORSO_M
        path = []
        for t in np.linspace(0, math.tau, 25):
            z = .665 + .145 * math.cos(t)
            f, k, s = (np.interp(z, [r[0] for r in rings], [r[i] for r in rings]) for i in (1, 2, 3))
            w = math.sin(t)
            across = math.cos(t) * .72
            path.append(((f if w > 0 else k) * w * math.sqrt(1 - across ** 2 * .75) + .004 * w, across * s * b.wide + .004 * across, z))
        b.tube(path, .0065, LEATHER, spine, 6, cap=False, rough=.7)
        b.ball((-.005, -.103 * b.wide, .5), (.036, .014, .034), "#5a4431", "hips", 8, rough=.75, vary=.3)
    # Gola aberta da camisa.
    b.loft([((0, 0, .826), .044, .047, .066), ((.002, 0, .842), .038, .042, .05), ((.002, 0, .852), .04, .043, .049), ((.002, 0, .85), .033, .037, .043)], look["shirt"], spine, 20, cap=False, bump=.5)
    arms(b, look["shirt"])
    head(b)
    return b


def vest(b, color):
    """Colete aberto na frente."""
    rings = [r for r in (TORSO_F if b.look.get("long") else TORSO_M) if .46 <= r[0] <= .815]
    rows = []
    for z, f, k, s in rings:
        opening = .16 + .5 * ramp(z, .66, .815)
        w = np.linspace(opening, math.tau - opening, 30)
        c = np.cos(w)
        rows.append(np.stack([np.where(c > 0, f + .008, k + .008) * c, (s * b.wide + .008) * np.sin(w), np.full(30, z)], 1))
    b.grid(rows, color, spine, wrap=False, inside=(0, 0, .65), vary=.2, bump=.5)


def coat(look):
    """Roupa de pele: vai por cima do corpo, com os mesmos ossos."""
    b = Body(look)
    rings = TORSO_F if look.get("long") else TORSO_M
    first = rings[0]

    def bones(p):
        leg = ramp(-p[2], -.45, -.34) * .8
        side = soft(p[1], -.06, .06)
        return {name: w * (1 - leg) for name, w in spine(p).items()} | {"thigh_r": leg * side, "thigh_l": leg * (1 - side)}

    skirted = .03 if look.get("skirt") else 0
    b.loft([((0, 0, z), f + .02 + skirted, k + .02 + skirted, s * b.wide + .02 + skirted) for z, f, k, s in ((.335, .062, .07, .1), (.35, .068, .076, .106), (.39, .064, .074, .1))]
           + [((0, 0, z), f + .02, k + .02, s * b.wide + .02) for z, f, k, s in rings if first[0] <= z <= .83], "#5d4835", bones, 26, vary=.4, scale=34, bump=1)
    b.loft([((0, 0, z), f + g, k + g, s * b.wide + g) for (z, f, k, s), g in zip([(.505, .06, .064, .091), (.508, .06, .064, .091), (.533, .06, .064, .09), (.536, .06, .064, .09)], (.018, .026, .026, .018))], LEATHER, spine, 26, cap=False, rough=.7)
    arms(b, "#5d4835", True)
    return b


def write_poses():
    """As poses, em uma linha cada: o jogo as mistura e dobra joelhos e cotovelos sozinho."""
    keep = lambda v: [round(float(x), 4) for x in v]
    lines = []
    for name, p in (people.POSES | {"jump": render_ages.CHILD_POSES["run"]["jump"]}).items():
        entry = dict(lean=p["lean"], crouch=p["crouch"], look=p["look"], nod=p["nod"], hands=[keep(h) for h in p["hands"]], feet=[keep(f) for f in p["feet"]])
        entry = {k: round(v, 4) if isinstance(v, float) else v for k, v in entry.items()}
        if p.get("sit"):
            entry["sit"] = True
        if p.get("tool"):
            entry |= dict(tool=p["tool"], aim=keep(p.get("aim", (1, 0, 0))))
        if p.get("load"):
            entry["load"] = p["load"]
        lines.append(f"  {json.dumps(name)}: {json.dumps(entry)}")
    POSES.parent.mkdir(parents=True, exist_ok=True)
    POSES.write_text("{\n" + ",\n".join(lines) + "\n}\n")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    write_poses()
    for number, look in enumerate(people.LOOKS):
        print(f"person_{number}", person(look).save(OUT / f"person_{number}.glb"))
    for name, look in (("man", dict(wide=1.06, skin="#000000")), ("woman", dict(long=True, skirt=True, skin="#000000"))):
        print(f"coat_{name}", coat(look).save(OUT / f"coat_{name}.glb"))
