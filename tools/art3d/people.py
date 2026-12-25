#!/usr/bin/env python3
"""Monta as pessoas em 3D, com ossos, e grava as poses que o jogo mistura.

As cores e o que cada uma veste vêm de LOOKS, e as poses, de POSES, em tools/art/render_people.py: as mesmas pessoas e gestos do 2D.
O corpo e o rosto saem de human_base.py; a roupa é moldada por cima do corpo, e cabelo e barba são mechas presas na cabeça.
Medidas em relação à altura; f: frente, s: lado direito, z: para cima.
Uso: python3 tools/art3d/people.py [números]. Precisa dos pacotes bpy e pillow e dos dados de human_base.py.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "art"))
import bpy  # noqa: F401  mathutils só abre depois dele
import render_ages
import render_people as people
from blender_kit import linear
from mathutils.bvhtree import BVHTree
from PIL import Image

import human_base as human
from human_base import ANKLE, BONES, COUNT, ELBOW, HIP, KNEE, LEG, SHOULDER, WRIST
from kit import write_primitives

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "assets" / "world3d" / "models"
SKINS = ROOT / "assets" / "world3d" / "textures"
POSES = ROOT / "data" / "world3d" / "poses.json"
HEIGHT = 1.75
LEATHER, DARK = "#3f3026", "#1c1511"
HEAD = ("skin", "hair", "eye", "hat")

# O que o 2D não diz: a origem, a idade e os traços do rosto de cada pessoa, e como ela usa o cabelo.
FACES = [
    dict(race=dict(caucasian=.8, african=.2), old=.32, muscle=.62, weight=.5, hair="short", beard=.034,
         extras=[("nose/nose-hump-incr", .5), ("chin/chin-width-incr", .5), ("head/head-rectangular", .5), ("eyebrows/eyebrows-trans-down", .4)]),
    dict(race=dict(caucasian=1), old=.08, muscle=.45, weight=.45, hair="bun", extras=[("head/head-oval", .6), ("nose/nose-point-up", .4), ("mouth/mouth-scale-horiz-incr", .3)]),
    dict(race=dict(african=.75, caucasian=.25), old=.2, muscle=.8, weight=.6, hair="curly", beard=.026, extras=[("head/head-square", .6), ("chin/chin-prominent-incr", .3)]),
    dict(race=dict(caucasian=1), old=.12, muscle=.5, weight=.4, hair="braid", extras=[("head/head-diamond", .4), ("nose/nose-greek-incr", .4), ("cheek/l-cheek-bones-incr", .5), ("cheek/r-cheek-bones-incr", .5)]),
    dict(race=dict(caucasian=.4, african=.4, asian=.2), old=.05, muscle=.6, weight=.42, hair="short", extras=[("head/head-oval", .5), ("chin/chin-triangle", .4)]),
    dict(race=dict(african=.85, caucasian=.15), old=.1, muscle=.5, weight=.55, hair="bun", extras=[("head/head-round", .4), ("mouth/mouth-lowerlip-volume-incr", .3)]),
    dict(race=dict(caucasian=1), old=.35, muscle=.7, weight=.65, hair="medium", beard=.045, extras=[("nose/nose-scale-horiz-incr", .5), ("head/head-fat-incr", .3), ("eyes/l-eye-bag-incr", .4), ("eyes/r-eye-bag-incr", .4)]),
    dict(race=dict(asian=.3, caucasian=.5, african=.2), old=.55, muscle=.4, weight=.6, hair="bun", extras=[("head/head-round", .3), ("nose/nose-point-down", .4)]),
    dict(race=dict(african=1), old=.12, muscle=.85, weight=.55, hair="curly", extras=[("head/head-rectangular", .4), ("neck/measure-neck-circ-incr", .5)]),
    dict(race=dict(asian=.6, african=.25, caucasian=.15), old=.1, muscle=.5, weight=.42, hair="tail", extras=[("head/head-oval", .4), ("cheek/l-cheek-bones-incr", .4), ("cheek/r-cheek-bones-incr", .4)]),
    dict(race=dict(caucasian=1), old=.62, muscle=.45, weight=.5, hair="medium", beard=.055, extras=[("nose/nose-scale-vert-incr", .5), ("nose/nose-hump-incr", .6), ("head/head-invertedtriangular", .3)]),
    dict(race=dict(caucasian=1), old=.02, muscle=.45, weight=.38, hair="braid", extras=[("head/head-invertedtriangular", .5), ("nose/nose-scale-vert-decr", .4), ("eyes/l-eye-scale-incr", .3), ("eyes/r-eye-scale-incr", .3)]),
    dict(race=dict(caucasian=.6, african=.2, asian=.2), old=.22, muscle=.65, weight=.52, hair="short", beard=.02, extras=[("head/head-square", .4), ("nose/nose-width2-incr", .4)]),
    dict(race=dict(african=.4, caucasian=.4, asian=.2), old=.42, muscle=.45, weight=.62, hair="bun", extras=[("head/head-fat-incr", .3), ("nose/nose-base-down", .3)]),
]

ramp = lambda x, a, b: float(np.clip((x - a) / (b - a), 0, 1)) if a != b else float(x > a)
soft = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
bell = lambda x, middle, wide: np.exp(-((x - middle) / wide) ** 2)
folded = lambda a: (a + math.pi) % math.tau - math.pi


def dyed(color):
    """Tinta de planta em pano gasto: menos viva que a cor pedida."""
    c = np.array(linear(color))
    return c + (c.mean() - c) * .38


def noise(points, size, seed=0):
    """Ruído suave no espaço, de 0 a 1."""
    p = np.asarray(points, float) / size + seed * 17.3 + 100
    low = np.floor(p).astype(int)
    t = p - low
    t = t * t * (3 - 2 * t)
    total = 0
    for corner in np.ndindex(2, 2, 2):
        c = low + corner
        value = np.sin(c[..., 0] * 127.1 + c[..., 1] * 311.7 + c[..., 2] * 74.7) * 43758.5453
        total = total + (value - np.floor(value)) * np.prod(np.where(corner, t, 1 - t), -1)
    return total


def smooth(grid, down=1.0, around=1.0, wrap=True):
    """Amacia uma grade de raios, linha a linha e em volta."""
    grid = np.asarray(grid, float)
    for axis, amount in ((0, down), (1, around)):
        for _ in range(int(math.ceil(amount * 2))):
            pad = np.pad(grid, [(1, 1) if k == axis else (0, 0) for k in range(grid.ndim)], mode="wrap" if axis == 1 and wrap else "edge")
            cut = lambda a, b: tuple(slice(a, b) if k == axis else slice(None) for k in range(grid.ndim))
            grid = grid * .5 + (pad[cut(0, -2)] + pad[cut(2, None)]) * .25
    return grid


class Surface:
    """Uma parte da malha, para achar onde um raio que vem de fora toca o corpo."""

    def __init__(self, points, faces):
        self.tree = BVHTree.FromPolygons(points.tolist(), faces.tolist())

    def reach(self, center, way, far=.3):
        """Distância do centro à casca na direção dada; nan se não há nada ali."""
        way = way / np.linalg.norm(way)
        hit = self.tree.ray_cast((center + way * far).tolist(), (-way).tolist(), far)
        return math.nan if hit[0] is None else far - hit[3]


def fill(rows):
    """Completa em volta o que os raios não acharam."""
    rows = np.array(rows, float)
    for r in rows:
        bad = np.isnan(r)
        if bad.all():
            continue
        x = np.arange(len(r))
        r[bad] = np.interp(x[bad], x[~bad], r[~bad], period=len(r))
    for k in np.flatnonzero(np.isnan(rows).all(1)):
        good = np.flatnonzero(~np.isnan(rows).all(1))
        rows[k] = rows[good[np.abs(good - k).argmin()]]
    return rows


class Person:
    """Junta corpo, roupa e cabelo; cada ponto com a cor e os ossos que o levam."""

    def __init__(self, look, face):
        self.look, self.face, self.woman = look, face, look.get("long", False)
        self.shoulder = (.103 if self.woman else .112) * (1 + (look.get("wide", 1) - 1) * .7)
        traits = dict(shoulder=self.shoulder, sex="female" if self.woman else "male", race=face["race"], muscle=face["muscle"], weight=face["weight"], extras=face["extras"])
        old = face["old"]
        self.seated = None
        self.body = human.Figure(age=dict(young=1 - old, old=old), **traits)
        self.points, self.weights = self.body.points, self.body.weights
        _, self.quads, self.corners, self.uvs, groups = human.mesh()
        self.own = groups == "body"
        # Com a direita no segundo eixo, as faces da malha base giram ao contrário.
        self.quads, self.corners = self.quads[self.own][:, ::-1], self.corners[self.own][:, ::-1]
        self.aged = [self.variant(human.Figure(age=dict(old=1), **traits)), self.variant(human.Figure(age=dict(child=1), **traits), True)]
        self.parts = []
        w = self.weights
        bone = lambda *names: w[:, [BONES.index(n) for n in names]].sum(1)
        face_has = lambda mask: mask[self.quads].all(1)
        self.trunk = Surface(self.points, self.quads[face_has(bone("hips", "chest", "head", "thigh_r", "thigh_l") > .45)])
        self.arm = Surface(self.points, self.quads[face_has((bone("arm_r", "forearm_r", "hand_r") > .3) & (self.points[:, 1] > .05))])
        self.leg = Surface(self.points, self.quads[face_has((bone("thigh_r", "shin_r", "hips", "foot_r") > .3) & (self.points[:, 1] > -.004))])
        self.skull = Surface(self.points, self.quads[face_has(bone("head") > .9)])
        ball = self.points[14670:14742]
        self.eye, self.radius = ball.mean(0), np.ptp(ball[:, 2]) / 2
        self.lip = self.points[self.quads[self.lips()].ravel(), 2].mean()
        top = self.points[:13380, 2].max()
        self.crown = np.array([self.eye[0] - .045, 0, (self.eye[2] + .012 + top) / 2 - .004])

    def lips(self):
        """Faces dos lábios."""
        mask = np.asarray(Image.open(human.DATA / "textures" / "mpfb_lips.jpg").convert("L"))
        middle = self.uvs[self.corners].mean(1)
        return mask[np.clip((1 - middle[:, 1]) * 2047, 0, 2047).astype(int), np.clip(middle[:, 0] * 2047, 0, 2047).astype(int)] > 200

    def inside_mouth(self):
        """Faces de dentro da boca, que nunca aparecem: têm um canto só delas na textura."""
        middle = self.uvs[self.corners].mean(1)
        return (middle[:, 0] > .75) & (middle[:, 1] < .145)

    def variant(self, other, is_child=False):
        """Quanto cada ponto da cabeça anda para o rosto ficar com a outra idade, do mesmo tamanho e no mesmo lugar."""
        mine, theirs = self.points, other.points
        head = self.weights[:, 2]
        pick = head[:13380] > .95
        a, b = mine[:13380][pick], theirs[:13380][pick]
        size = np.ptp(a[:, 2]) / np.ptp(b[:, 2]) if is_child else 1
        moved = (theirs - b.mean(0)) * size + a.mean(0) - mine
        return moved * soft(head, .3, 1)[:, None]

    def add(self, material, points, normals, uvs, colors, bones, weights, faces, extra=None, bound=False):
        """colors em luz linear, com a quarta coluna livre; bound: os pontos são da própria malha e já trazem as outras idades."""
        self.parts.append(dict(material=material, points=np.asarray(points, float), normals=np.asarray(normals, float), uvs=np.asarray(uvs, float), colors=np.asarray(colors, float),
                               bones=bones, weights=weights, faces=np.asarray(faces), extra=np.zeros((len(points), 2)) if extra is None else np.asarray(extra, float), bound=bound))

    def held(self, points, bones):
        weights = np.zeros((len(points), len(BONES)))
        for i, p in enumerate(points):
            for name, w in (bones(p) if callable(bones) else {bones: 1}).items():
                weights[i, BONES.index(name)] += w
        return weights

    def grid(self, points, color, bones, vary=.05, rough=.95, bump=.5, wrap=True, inside=None, material="cloth", scale=1.0, open_ends=True):
        """points: linhas x colunas x 3; color e bones podem ser funções do ponto. A textura cobre 20 cm por volta."""
        points = np.asarray(points, float)
        rows = len(points)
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
        faces, across = faces[np.linalg.norm(across, axis=1) > 1e-12], across[np.linalg.norm(across, axis=1) > 1e-12]
        normals = np.zeros_like(flat)
        for k in range(3):
            np.add.at(normals, faces[:, k], across)
        if wrap:
            # Na emenda, a mesma normal dos dois lados.
            n = normals.reshape(rows, -1, 3)
            n[:, 0] += n[:, -1]
            n[:, -1] = n[:, 0]
        normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-12)
        step = np.linalg.norm(np.diff(points, axis=1, prepend=points[:, :1]), axis=2).cumsum(1)
        widest = step[step[:, -1].argmax()]
        turns = max(1, round(widest[-1] * HEIGHT / .2 * scale)) if wrap else widest[-1] * HEIGHT / .2 * scale
        down = np.linalg.norm(np.diff(points, axis=0, prepend=points[:1]), axis=2).cumsum(0).mean(1) * HEIGHT / .2 * scale
        uv = np.stack(np.broadcast_arrays((widest / max(widest[-1], 1e-9) * turns)[None, :], down[:, None]), -1).reshape(-1, 2)
        shades = np.array([dyed(color) if material == "cloth" else linear(color)] * len(flat)) if isinstance(color, str) else np.array([color(p) for p in flat])
        self.add(material, flat, normals, uv, np.concatenate([shades, np.full((len(flat), 1), vary)], 1), None, self.held(flat, bones), faces, np.tile([rough, bump], (len(flat), 1)))
        self.parts[-1]["hem"] = bones is hem

    def closed(self, rows, color, bones, cap=True, **kind):
        if cap:
            rows = [np.tile(rows[0].mean(0), (len(rows[0]), 1)), *rows, np.tile(rows[-1].mean(0), (len(rows[0]), 1))]
        self.grid(rows, color, bones, **kind)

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
        radii = radii if isinstance(radii, (list, tuple, np.ndarray)) else [radii] * len(path)
        rows, side = [], None
        for i, p in enumerate(path):
            along = human.unit(path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)])
            if side is None:
                side = np.cross(along, (0, 1, 0) if abs(along[1]) < .9 else (1, 0, 0))
            side = human.unit(side - along * side.dot(along))
            other = np.cross(along, side)
            w = np.arange(sides)[:, None] * math.tau / sides
            rows.append(p + (np.cos(w) * side + np.sin(w) * other) * radii[i])
        self.closed(rows, color, bones, cap, **kind)

    def ball(self, center, size, color, bones, detail=8, **kind):
        size = np.broadcast_to(np.asarray(size, float), 3)
        up = np.linspace(-math.pi / 2, math.pi / 2, detail)
        w = np.arange(detail + 4) * math.tau / (detail + 4)
        self.grid([np.stack([np.cos(e) * np.cos(w), np.cos(e) * np.sin(w), np.full(len(w), np.sin(e))], 1) * size + center for e in up], color, bones, **kind)

    # Corpo e rosto

    def show_skin(self, number):
        """Cabeça, pescoço, colo, antebraços e mãos; o resto fica sob a roupa. O rosto tem textura própria."""
        w, p = self.weights, self.points
        arm = w[:, [BONES.index(b) for b in BONES if b.startswith(("arm", "forearm", "hand", "fingers", "tips", "thumb"))]].sum(1) > .6
        chest = (p[:, 2] > .735) & (p[:, 0] > .02) & (np.abs(p[:, 1]) < .012 + .5 * (p[:, 2] - .735))
        seen = np.where(arm, p[:, 2] < ELBOW - .035, ((p[:, 2] > .80) & (np.hypot(p[:, 0] - .01, p[:, 1]) < .056)) | chest | (w[:, 2] > .5))
        keep = seen[self.quads].all(1) & ~self.inside_mouth()
        quads, corners = self.quads[keep], self.corners[keep]
        whole = np.concatenate([self.quads[:, [0, 1, 2]], self.quads[:, [0, 2, 3]]])
        normals = normals_of(p, whole)
        shade = self.occlusion(p, normals, np.unique(quads))
        pairs, index = np.unique(np.stack([quads.ravel(), corners.ravel()], 1), axis=0, return_inverse=True)
        faces = index.reshape(-1, 4)
        faces = np.concatenate([faces[:, [0, 1, 2]], faces[:, [0, 2, 3]]])
        at, uv = pairs[:, 0], self.uvs[pairs[:, 1]]
        on_head = (uv[:, 0] > .635) & (uv[:, 1] > .14) & (uv[:, 1] < .86)
        spot = np.stack([(uv[:, 0] - .635) / .365, (.86 - uv[:, 1]) / .72], 1)
        self.paint(number, p[at], normals[at], shade[at], spot, faces[on_head[faces].all(1)])
        uvs = np.where(on_head[:, None], spot, .004)
        tint = np.repeat(shade[at][:, None], 3, 1)
        nails = Image.open(human.DATA / "textures" / "mpfb_fingernails.jpg").convert("L")
        nail = np.array([nails.getpixel((int(u * 2047), int((1 - v) * 2047))) for u, v in uv]) / 255
        joints = noise(p[at], .012, 3)
        tint = tint * (1 - .12 * joints[:, None]) * (1 + nail[:, None] * (.25, .12, .1))
        tint[on_head] = 1
        far = [other[at] for other in self.aged]
        self.add("skin", p[at], normals[at], uvs, np.concatenate([tint, np.ones((len(at), 1))], 1), None, w[at], faces, np.tile([.55, 0], (len(at), 1)), bound=far)

    def occlusion(self, points, normals, which, rays=28, far=.05):
        """Sombra das dobras: quanto do céu cada ponto do corpo vê."""
        tree = BVHTree.FromPolygons(points.tolist(), self.quads.tolist())
        rng = np.random.default_rng(1)
        ways = rng.normal(size=(rays, 3))
        ways /= np.linalg.norm(ways, axis=1, keepdims=True)
        shade = np.ones(len(points))
        for i in which:
            n, total, open_sky = normals[i], 0, 0
            for way in ways:
                c = way @ n
                if c < 0:
                    way, c = -way, -c
                hit = tree.ray_cast((points[i] + n * .0006).tolist(), way.tolist(), far)
                total += c
                open_sky += c * (1 if hit[0] is None else hit[3] / far)
            shade[i] = open_sky / total
        return .35 + .65 * np.clip(shade * 1.15, 0, 1)

    def paint(self, number, points, normals, shade, spot, faces, wide=384, tall=768):
        """Textura da cabeça: pele, boca, sobrancelhas, olheiras, barba por fazer e a raiz do cabelo, que fica no canal alfa."""
        look, face = self.look, self.face
        fields = np.concatenate([points, normals, shade[:, None]], 1)
        canvas, covered = np.zeros((tall, wide, 7)), np.zeros((tall, wide), bool)
        corners = spot * (wide, tall) - .5
        for tri in faces:
            a, b, c = corners[tri]
            x0, y0 = np.maximum(np.floor(np.min([a, b, c], 0)).astype(int) - 1, 0)
            x1, y1 = np.minimum(np.ceil(np.max([a, b, c], 0)).astype(int) + 1, (wide - 1, tall - 1))
            area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
            if abs(area) < 1e-9 or x1 < x0 or y1 < y0:
                continue
            y, x = np.mgrid[y0:y1 + 1, x0:x1 + 1]
            v = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / area
            w = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / area
            u = 1 - v - w
            slack = .02 + 1.2 / max(1.5, math.sqrt(abs(area)))
            inner = (np.minimum(np.minimum(u, v), w) > -1e-6)
            near = (np.minimum(np.minimum(u, v), w) > -slack) & (inner | ~covered[y0:y1 + 1, x0:x1 + 1])
            canvas[y[near], x[near]] = (u[..., None] * fields[tri[0]] + v[..., None] * fields[tri[1]] + w[..., None] * fields[tri[2]])[near]
            covered[y[inner], x[inner]] = True
        filled = np.abs(canvas).sum(2) > 0
        p, n, ao = canvas[..., :3], canvas[..., 3:6], np.where(filled, canvas[..., 6], 1)
        f, s, z = p[..., 0], p[..., 1], p[..., 2]
        skin, hair = np.array(linear(look["skin"])), np.array(linear(look["hair"]))
        color = np.broadcast_to(skin, (tall, wide, 3)).copy()
        side, ze, fe = np.abs(s), self.eye[2], self.eye[0]
        light = np.clip(skin.mean() * 3.2, .3, 1)

        def tint(by, amount):
            color[:] = color + (color * by - color) * np.clip(amount, 0, 1)[..., None]

        lips = Image.open(human.DATA / "textures" / "mpfb_lips.jpg").convert("L").resize((1024, 1024), Image.BILINEAR)
        gu, gv = np.meshgrid((np.arange(wide) + .5) / wide * .365 + .635, 1 - (.86 - (np.arange(tall) + .5) / tall * .72))
        lips = np.asarray(lips)[(gv * 1023).astype(int), (gu * 1023).astype(int)] / 255
        front = soft(f, fe - .03, fe)
        tint((1.18, .84, .78), (bell(side, .026, .014) * bell(z, ze - .026, .015) * .55 + bell(side, 0, .009) * bell(z, ze - .026, .012) * .55) * front)
        tint((1.1, .8, .75), soft(side, .036, .043) * bell(z, ze - .01, .025) * .5)
        tint((.78, .70, .74), bell(side, self.eye[1], .013) * bell(z, ze - .0075, .005) * front * (.35 + face["old"] * .6))
        tint((.82, .74, .72), bell(side, self.eye[1], .014) * bell(z, ze + .004, .007) * front * .45)
        blot = noise(p, .012, number) * .6 + noise(p, .004, number + 5) * .4
        color *= (1 + (blot - .5) * .16)[..., None]
        if self.woman and number in (3, 11):
            tint((.72, .55, .45), soft(noise(p, .0022, 9), .72, .85) * bell(z, ze - .016, .014) * front * .7)
        lip = np.array([1.05, .60, .56]) if light > .5 else np.array([.95, .66, .64])
        tint(lip, lips * (.85 if self.woman else .55))
        # Borda das pálpebras, com os cílios.
        ball = np.linalg.norm(p - np.stack([np.full_like(s, fe), np.sign(s) * self.eye[1], np.full_like(s, ze)], -1), axis=-1)
        rim = (1 - soft(ball, self.radius + .0004, self.radius + .0016)) * (f > fe)
        tint((.22, .17, .15), rim * np.where(z > ze, 1, .55))
        color *= (ao ** 1.25)[..., None]
        # Sobrancelhas: fios inclinados para fora.
        t = (side - .0055) / .0265
        arch = ze + .0128 + .0034 * np.sin(np.clip(t, 0, 1) * 2.1) - .003 * np.clip(t - .7, 0, 1) - (.0012 if not self.woman else 0)
        thick = (.0021 if self.woman else .0034) * (1 - .55 * np.clip(t, 0, 1)) + .0006
        strand = noise(np.stack([side * 1.0 + z * .9, z * .3, s * 0], -1), .0011, 7)
        brow = soft(t, -.06, .1) * (1 - soft(t, .85, 1.05)) * bell(z, arch, thick) * front * (.55 + .6 * strand)
        # Raiz do cabelo e da barba, que somem aos poucos na pele.
        az, el = self.angles(p)
        edge = noise(p, .006, 11) * .16 - .08
        root = soft(el - self.hairline(az) + edge, -.05, .10)
        jaw = self.beard_area(p, az, el) if not self.woman else 0 * z
        grown = jaw * (.9 if face.get("beard") else .34) * (.7 + .5 * noise(p, .0016, 13))
        cover = np.clip(np.maximum(brow, root * .93), 0, 1)
        color = color + (hair * .75 - color) * np.clip(np.maximum(cover, grown), 0, 1)[..., None]
        color[~filled] = skin
        # Alfa: 1 é pele; de .5 para baixo, sobrancelha e raiz do cabelo, que embranquecem; entre .5 e 1, barba, que a criança não tem.
        alpha = np.where(cover > .02, .5 - .42 * cover, 1 - .45 * np.clip(grown, 0, 1))
        rgb = np.clip(color, 0, 1) ** (1 / 2.2)
        Image.fromarray((np.dstack([rgb, alpha]) * 255 + .5).astype(np.uint8), "RGBA").save(SKINS / f"face_{number}.webp", quality=88, alpha_quality=80, exact=True)

    def angles(self, p):
        """Direção de um ponto da cabeça a partir do meio dela: az a partir do nariz e el para cima."""
        d = np.asarray(p) - self.crown
        return np.arctan2(d[..., 1], d[..., 0]), np.arctan2(d[..., 2], np.hypot(d[..., 0], d[..., 1]))

    def hairline(self, az):
        """Até onde o cabelo desce: alto na testa, contorna a orelha e vai à nuca."""
        a = np.abs(az)
        if self.woman:
            return np.interp(a, (0, .45, .8, 1.05, 1.25, 1.5, 1.8, 2.1, math.pi), (.50, .44, .16, -.22, -.50, -.40, -.50, -.88, -1.02))
        bald = .22 * soft(self.face["old"], .3, .7)
        return np.interp(a, (0, .45, .75, 1.0, 1.2, 1.5, 1.8, 2.1, math.pi), (.54 + bald, .54 + bald, .24 + bald * .7, -.22, -.72, -.40, -.50, -.88, -1.0))

    def beard_area(self, p, az, el):
        """Onde nasce a barba: bigode, queixo e maxilar, até a frente da orelha."""
        f, s, z = p[..., 0], np.abs(p[..., 1]), p[..., 2]
        ze, lip = self.eye[2], self.lip
        top = np.interp(s, (0, .012, .022, .034, .045), (lip + .0125, lip + .0125, lip + .006, lip + .016, ze - .012))
        lips = np.exp(-(s / .0145) ** 4 - ((z - lip) / .0058) ** 4)
        return soft(top - z, -.002, .004) * soft(z, lip - .062, lip - .040) * soft(f, self.crown[0] - .008, self.crown[0] + .008) * (1 - lips)


def normals_of(points, faces):
    across = np.cross(points[faces[:, 1]] - points[faces[:, 0]], points[faces[:, 2]] - points[faces[:, 0]])
    normals = np.zeros_like(points)
    for k in range(3):
        np.add.at(normals, faces[:, k], across)
    return normals / np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-12)


def eyes(b):
    """Olhos de verdade: branco, íris com borda escura e pupila."""
    iris = {"dark": "#3a2415", "brown": "#5a3b20", "green": "#5d6440", "blue": "#54707f"}[b.face.get("eyes", "dark")]
    colors = {"pupil": "#050403", "iris": iris, "edge": "#17100c", "white": "#b9b1a6", "far": "#8d7468"}
    for side in (1, -1):
        middle = b.eye * (1, side, 1)
        rows, shades = [], []
        w = np.arange(18) * math.tau / 18
        for a, name in ((0, "pupil"), (.13, "pupil"), (.17, "iris"), (.40, "iris"), (.47, "edge"), (.52, "white"), (.8, "white"), (1.15, "far"), (1.7, "far")):
            rows.append(np.stack([np.full(18, math.cos(a)), math.sin(a) * np.sin(w), math.sin(a) * np.cos(w)], 1) * b.radius * 1.0 + middle)
            shades.append(name)
        lookup = {tuple(np.round(p, 6)): name for row, name in zip(rows, shades) for p in row}
        b.grid(rows, lambda p: linear(colors[lookup[tuple(np.round(p, 6))]]), "head", inside=middle, vary=0, rough=.12, bump=0, material="eye")


class Locks:
    """Mechas: fitas presas na cabeça, que seguem o crânio e afinam na ponta."""

    def __init__(self, b, color, seed=0, extra=.55):
        self.b, self.extra = b, extra
        shade = np.array(linear(color))
        self.color = shade + (shade.mean() - shade) * .22
        self.rng = np.random.default_rng(seed)
        self.points, self.normals, self.uvs, self.colors, self.faces, self.weights = [], [], [], [], [], []
        self.count = 0
        az, el = np.arange(73) * math.tau / 72 - math.pi, np.linspace(-1.35, math.pi / 2, 44)
        table = fill([[b.skull.reach(b.crown, np.array([math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e)])) for a in az] for e in el])
        # A orelha não empurra o cabelo.
        table = smooth(np.minimum(table, smooth(table, 5, 5) * 1.015), 1, 1)
        self.table, self.low = table, el[0]

    def radius(self, az, el):
        x = (folded(az) + math.pi) / math.tau * 72
        y = np.clip((el - self.low) / (math.pi / 2 - self.low) * 43, 0, 42.999)
        x0, y0 = np.floor(x).astype(int) % 72, np.floor(y).astype(int)
        tx, ty = x - np.floor(x), y - y0
        t = self.table
        return (t[y0, x0] * (1 - tx) + t[y0, x0 + 1] * tx) * (1 - ty) + (t[y0 + 1, x0] * (1 - tx) + t[y0 + 1, x0 + 1] * tx) * ty

    def on(self, way, off=0.0):
        """Ponto da pele na direção dada, afastado dela."""
        way = human.unit(way)
        return self.b.crown + way * (self.radius(math.atan2(way[1], way[0]), math.asin(np.clip(way[2], -1, 1))) + off)

    def ribbon(self, path, wide, tone=1.0, lane=None, bones=None, out=None, taper=(.75, 1, .55)):
        """Uma fita ao longo do caminho. out: para onde a frente dela olha em cada ponto."""
        path = np.asarray(path, float)
        k = len(path)
        lane = self.rng.integers(4) if lane is None else lane
        t = np.linspace(0, 1, k)
        w = wide * np.interp(t, (0, .4, 1), taper)
        along = np.gradient(path, axis=0)
        along /= np.maximum(np.linalg.norm(along, axis=1, keepdims=True), 1e-9)
        out = path - self.b.crown if out is None else np.asarray(out, float)
        out = out / np.maximum(np.linalg.norm(out, axis=1, keepdims=True), 1e-9)
        across = np.cross(along, out)
        across /= np.maximum(np.linalg.norm(across, axis=1, keepdims=True), 1e-9)
        face = np.cross(across, along)
        face *= np.sign((face * out).sum(1, keepdims=True))
        tilt = self.rng.uniform(-.25, .25)
        across = across * math.cos(tilt) + face * math.sin(tilt)
        points, normals, uvs = [], [], []
        # A normal abre para os lados, e a fita parece roliça.
        for x in (-1, 1):
            points.append(path + across * (x * w[:, None] / 2))
            normals.append(human_unit(out * .75 + face * .35 + across * x * .5))
            uvs.append(np.stack([np.full(k, (lane + .5 + x * .5) / 4), t], 1))
        points, normals, uvs = (np.stack(a, 1).reshape(-1, a[0].shape[1]) for a in (points, normals, uvs))
        r = np.arange(k - 1)[:, None] * 2
        faces = np.concatenate([r + [0, 1, 3], r + [0, 3, 2]])
        self.points.append(points)
        self.normals.append(normals)
        self.uvs.append(uvs)
        shade = np.repeat(tone * np.interp(t, (0, .3, 1), (.72, 1, 1.12)), 2)
        self.colors.append(self.color * shade[:, None])
        self.faces.append(faces + self.count)
        self.weights.append(self.b.held(points, bones or "head"))
        self.count += len(points)

    def done(self):
        n = self.count
        self.b.add("hair", np.concatenate(self.points), np.concatenate(self.normals), np.concatenate(self.uvs), np.concatenate([np.concatenate(self.colors), np.ones((n, 1))], 1), None,
                   np.concatenate(self.weights), np.concatenate(self.faces), np.tile([self.extra, .7], (n, 1)))


human_unit = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def scalp_roots(b, locks, count, margin=.0):
    """Raízes espalhadas por igual onde nasce cabelo, de baixo para cima, para as de cima cobrirem as outras."""
    k = np.arange(count * 3)
    z = 1 - (k + .5) / (count * 3) * 2
    a = k * 2.399963
    ways = np.stack([np.sqrt(1 - z * z) * np.cos(a), np.sqrt(1 - z * z) * np.sin(a), z], 1) + locks.rng.normal(0, .03, (len(k), 3))
    ways /= np.linalg.norm(ways, axis=1, keepdims=True)
    az, el = np.arctan2(ways[:, 1], ways[:, 0]), np.arcsin(ways[:, 2])
    ways = ways[el > b.hairline(az) + margin]
    return ways[np.argsort(ways[:, 2])]


def comb(locks, way, flow, length, off, rise, steps=6, gravity=0.0):
    """Caminho de uma mecha rente à cabeça, da raiz até o comprimento dado."""
    path, way = [], np.array(way, float)
    at = locks.on(way, off * .3)
    path.append(at)
    for i in range(1, steps):
        d = flow(way, i / (steps - 1))
        d = d - way * (d @ way)
        d = d / max(np.linalg.norm(d), 1e-6)
        at = at + d * length / (steps - 1)
        way = human.unit(at - locks.b.crown)
        base = locks.on(way, off * .3 + rise * math.sin(min(1, i / (steps - 1) * 1.15) * math.pi * .62))
        at = base if (base - locks.b.crown) @ way > 0 else at
        path.append(at)
    return path


def hair(b):
    face, look = b.face, b.look
    locks = Locks(b, look["hair"], sum(map(ord, look["hair"])))
    rng, style, hat = locks.rng, face["hair"], "hat" in look
    puff = .35 if hat else 1.0
    top = human.unit(np.array([-.55, .22 if not b.woman else 0, .8]))
    tone = lambda: rng.uniform(.75, 1.2)
    if style in ("short", "medium"):
        length = .040 if style == "short" else .072

        def flow(way, t):
            away = way - top * .9
            sweep = np.array([0, -1.0, 0]) * soft(way[0], .1, .7) * soft(way[2], .2, .7)
            if style == "medium":
                # Comprido, vai para trás e para os lados, sem cair nos olhos.
                return np.array([-1.0, .9 * np.sign(way[1]) * soft(way[0], -.2, .6), .25 * soft(way[0], .3, .8)]) + np.array([0, 0, -1.0]) * soft(-way[0], -.2, .5)
            return away * 1.1 + sweep + np.array([-.35 * soft(way[2], .2, .6), 0, -.35])

        for layer, (count, off) in enumerate(((150, .0015), (170, .004), (150, .0065))):
            for way in scalp_roots(b, locks, count, .02 + .03 * layer):
                high = soft(way[2], -.1, .8)
                size = length * rng.uniform(.8, 1.15) * (.55 + .6 * high)
                locks.ribbon(comb(locks, way, flow, size, off * puff, (.004 + .006 * high) * puff * (1.4 if style == "medium" else 1)), rng.uniform(.012, .018), tone())
    elif style == "curly":
        # Cabelo crespo e curto: muitas voltinhas para fora.
        for layer, (count, off) in enumerate(((330, .001), (330, .004))):
            for way in scalp_roots(b, locks, count, .02):
                turn = human.unit(np.cross(way, rng.normal(size=3)))
                base = locks.on(way)
                other = np.cross(way, turn)
                path = [base + way * ((off + .010 * math.sin(t * math.pi)) * puff) + (turn * math.sin(t * 5) + other * (1 - math.cos(t * 5))) * .0065 for t in np.linspace(0, 1, 5)]
                locks.ribbon(path, .011, tone() * .95, out=[way] * 5, taper=(1, 1, .9))
    else:
        # Preso atrás: tudo corre para o nó.
        knot = human.unit({"bun": np.array([-1, 0, .12]), "braid": np.array([-1, 0, -.35]), "tail": np.array([-1, 0, .28])}[style])
        flow = lambda way, t: knot - way * (knot @ way) + np.array([0, 0, .30 * (1 - t)]) * soft(way[0], -.2, .6)
        for layer, (count, off) in enumerate(((170, .002), (190, .005), (150, .0085))):
            for way in scalp_roots(b, locks, count, .015 + .035 * layer):
                far = math.acos(np.clip(way @ knot, -1, 1)) * .066
                if far < .008:
                    continue
                # As mechas partem do meio da testa para os lados.
                split = np.array([0, np.sign(way[1] + rng.normal(0, .03)) * .8 * soft(way[0], .1, .8), 0])
                locks.ribbon(comb(locks, way, lambda w, t: flow(w, t) + split * (1 - t), min(far, .085), off * puff, .005 * puff, 7), rng.uniform(.013, .019), tone(), taper=(.8, 1, .75))
        # Fios soltos nas têmporas.
        for side in (-1, 1):
            for k in range(2):
                way = human.unit(np.array([.50 - k * .14, side * .80, .20]))
                start = locks.on(way, .002)
                locks.ribbon([start + np.array([.004 * math.sin(t * 3 + k), side * (.003 + .003 * math.sin(t * 4)), -t * (.045 + .012 * k)]) for t in np.linspace(0, 1, 6)], .004, tone(), out=[(.4, side, 0)] * 6)
        base = locks.on(knot, .004)
        if style == "bun":
            middle = base + knot * .013 + np.array([0, 0, .004])
            up = human.unit(np.cross(knot, (0, 1, 0)))
            for k in range(46):
                a, lift = rng.uniform(0, math.tau), rng.uniform(-.9, 1.25)
                turn = lambda t: middle + (math.cos(a + t) * np.array([0, 1, 0]) + math.sin(a + t) * up) * .026 * math.cos(lift) + knot * .021 * math.sin(lift)
                path = [turn(t) for t in np.linspace(0, 1.5, 6)]
                locks.ribbon(path, .013, tone(), out=[p - middle for p in path], taper=(.9, 1, .9))
        else:
            ends = {"head": 0, "chest": 1}
            fall = lambda p: (lambda t: {"head": t, "chest": 1 - t})(ramp(p[2], .84, .9))
            back = lambda z: -b.trunk.reach(np.array([.02, 0, z]), np.array([-1., 0, 0])) + .02
            if style == "tail":
                for k in range(34):
                    a, r = rng.uniform(0, math.tau), math.sqrt(rng.uniform(.1, 1))
                    path = []
                    for t in np.linspace(0, 1, 8):
                        thick = .019 * math.sin(min(1, t * 2.2 + .25) * math.pi / 2) * (1 - .45 * t)
                        arc = base + np.array([-.030 * math.sin(min(1, t * 2.4) * math.pi / 2), 0, .008 * math.sin(t * 5) * (t < .5) - .135 * t ** 1.3])
                        arc[0] = min(arc[0], back(max(arc[2], .7)) - .018) if arc[2] < .845 else arc[0]
                        path.append(arc + np.array([math.cos(a) * r * thick, math.sin(a) * r * thick, 0]))
                    locks.ribbon(path, .014, tone(), out=[(math.cos(a) - .4, math.sin(a), .2)] * 8, bones=fall)
            else:
                for i in range(11):
                    z = base[2] - .004 - i * .0155
                    size = .0155 * (1 - i * .035)
                    x = min(base[0] - .008, (back(max(z, .7)) if z < .845 else base[0]) - .014)
                    for side in (-1, 1):
                        for k in range(4):
                            a = (k / 3 - .5) * 2.2
                            path = [np.array([x - size * (.55 + .5 * math.sin(t * math.pi)) * math.cos(a), side * size * (1.0 - 1.35 * t) + math.sin(a) * size * .25, z + size * (.75 - 1.5 * t) + math.sin(a) * size * .5])
                                    for t in np.linspace(0, 1, 5)]
                            locks.ribbon(path, size * .85, tone(), out=[(-1, side * .5 * (1 - 2 * t), .2) for t in np.linspace(0, 1, 5)], bones=fall, taper=(.8, 1.1, .8))
                b.ball((min(base[0] - .008, back(max(z, .7)) - .012), 0, z - .008), (.0085, .0085, .006), LEATHER, fall, 6, material="worn", rough=.7)
    locks.done()
    if face.get("beard"):
        beard(b, face["beard"])


def beard(b, long):
    """Fios que nascem do bigode ao maxilar e caem para a frente e para baixo."""
    locks = Locks(b, b.look["hair"], 5, extra=.60)
    rng = locks.rng
    points, normals = b.points[:13380], normals_of(b.points, np.concatenate([b.quads[:, [0, 1, 2]], b.quads[:, [0, 2, 3]]]))[:13380]
    az, el = b.angles(points)
    grows = b.beard_area(points, az, el) * (b.weights[:13380, 2] > .9) * (normals[:, 0] > -.55)
    pick = np.flatnonzero(grows > .45)
    pick = pick[np.argsort(points[pick, 2])]
    spots, last = [], []
    for i in rng.permutation(pick):
        if all(np.linalg.norm(points[i] - q) > .0042 for q in last):
            spots.append(i)
            last.append(points[i])
    for i in sorted(spots, key=lambda i: points[i][2]):
        p, n = points[i], normals[i]
        mustache = p[2] > b.lip + .003 and abs(p[1]) < .022
        side = np.sign(p[1]) if abs(p[1]) > .002 else rng.choice([-1, 1])
        size = (.017 if mustache else long * (.30 + .60 * soft(b.lip - p[2], -.03, .025) * soft(p[0], b.crown[0] + .005, b.crown[0] + .04))) * rng.uniform(.8, 1.15)
        fall = np.array([.10, side * 1.1, -.55]) if mustache else np.array([.18, -side * .10 * soft(abs(p[1]), .01, .04), -1.0])
        path = []
        at = p - n * .0006
        for t in np.linspace(0, 1, 5):
            path.append(at.copy())
            d = human_unit(n * (.42 - .55 * t) * (.8 if mustache else 1) + fall * (.45 + t))
            at = at + d * size / 4
        locks.ribbon(path, .0085 if mustache else rng.uniform(.0095, .0135), rng.uniform(.7, 1.15), out=[n + np.array([.3, 0, 0])] * 5)
    locks.done()


def hat(b):
    felt = dict(vary=.05, scale=1.2, rough=.95, bump=.5, material="hat")
    w = np.arange(36) * math.tau / 36
    wave = .009 * np.sin(w * 2 + .6)
    locks = Locks(b, "#000000")
    band = np.array([locks.radius(a, .36) for a in w]) + .009
    rest = b.crown[2] + math.sin(.36) * band.mean()
    ring = np.stack([np.cos(w) * math.cos(.36) * band, np.sin(w) * math.cos(.36) * band], 1)

    def disc(grow, z, lift=0.0):
        flat = ring * (1 + grow / np.linalg.norm(ring, axis=1)[:, None]) if grow > -.04 else ring * max(0, 1 + grow / .05)
        return np.concatenate([b.crown[:2] + flat, (rest + z + wave * lift)[:, None] if lift else np.full((36, 1), rest + z)], 1)

    crease = lambda row, deep: row - np.stack([0 * w, 0 * w, deep * np.exp(-(np.sin(w) / .5) ** 2)], 1)
    b.grid([disc(-.003, .004), disc(.004, .000), disc(.03, -.003, .5), disc(.058, .002, 1), disc(.0595, .0045, 1), disc(.03, .0005, .5), disc(.004, .0045), disc(.0015, .012), disc(.0, .026), disc(-.004, .046),
            crease(disc(-.010, .058), .006), crease(disc(-.020, .061), .010), crease(disc(-.035, .057), .008), disc(-.05, .050)], b.look["hat"], "head", **felt)
    b.grid([disc(.0035, .004), disc(.0045, .006), disc(.0035, .0165), disc(.002, .018)], LEATHER, "head", rough=.7, material="hat", vary=.1)


# Roupa


def spine(p):
    z = p[2]
    head, chest = ramp(z, .838, .885), ramp(z, .53, .68)
    return {"head": head, "chest": (1 - head) * chest, "hips": (1 - head) * (1 - chest)}


def hem(p, high=-.52, low=-.44, most=.92):
    """Barra de camisa, colete ou casaco: na frente acompanha as coxas; atrás, quase só a bacia."""
    leg = most * ramp(-p[2], high, low) * (.3 + .7 * soft(p[0], -.045, .03))
    side = soft(p[1], -.05, .05)
    return {name: w * (1 - leg) for name, w in spine(p).items()} | {"thigh_r": leg * side, "thigh_l": leg * (1 - side)}


def limb(upper, lower, last, joint, end):
    def bones(p):
        low, tip = ramp(-p[2], -joint - .03, -joint + .03), ramp(-p[2], -end - .012, -end + .012) if last else 0
        return {upper: 1 - low, lower: low * (1 - tip), **({last: low * tip} if last else {})}
    return bones


def around(b, heights, sides, ease, soften=(1.5, 1.5), turn=None):
    """Raio do tronco em cada altura e direção, com a folga da roupa."""
    w = np.arange(sides) * math.tau / sides if turn is None else turn
    middle = lambda z: np.array([np.interp(z, (.4, .5, .6, .72, .8, .86), (.012, .012, .02, .018, .008, .012)), 0, z])
    rows = fill([[b.trunk.reach(middle(z), np.array([math.cos(a), math.sin(a), 0])) for a in w] for z in heights])
    soft_rows = smooth(rows, *soften)
    # A cava da manga e a cintura não afundam.
    rows = np.maximum(rows, soft_rows) + ease
    return np.stack([np.stack([middle(z)[0] + r * np.cos(w), r * np.sin(w), np.full(len(w), z)], 1) for z, r in zip(heights, rows)])


def wrinkle(p, seed, deep=.0022):
    """Dobras do pano: ondas largas e tortas."""
    return (noise(np.asarray(p) * (1, 1, .45), .021, seed) - .5) * 2 * deep


def push(rows, amount):
    """Afasta cada ponto do meio da sua linha."""
    middle = rows.mean(1, keepdims=True)
    way = rows - middle
    way[..., 2] = 0
    return rows + human_unit(way) * np.asarray(amount)[..., None]


def shirt(b):
    look, seed = b.look, len(b.look["shirt"]) + int(b.look["shirt"][1:3], 16)
    tucked = look.get("skirt")
    heights = [z for z in (.425, .44, .46, .48, .50, .515, .53, .548, .57, .595, .62, .645, .67, .695, .72, .745, .765, .785, .80, .812, .822, .832, .842, .85) if z >= (.53 if tucked else 0)]
    sides = 52
    # A gola abre na frente, mais para o alto.
    open_at = np.array([.58 * soft(z, .745, .84) for z in heights])
    base = around(b, heights, sides, .0035)
    # Folga na bainha, por cima da calça, e nos ombros, por baixo da costura da manga.
    base = push(base, np.array([.006 * soft(-z, -.51, -.49) + .0035 * soft(z, .775, .80) for z in heights])[:, None] * np.ones(sides))
    base[:, :, 2] += np.array([.003 * soft(z, .79, .815) for z in heights])[:, None]
    w = np.arange(sides) * math.tau / sides
    rows = []
    for z, o, ring in zip(heights, open_at, base):
        turn = np.linspace(o, math.tau - o, sides)
        rows.append(np.stack([np.interp(turn, np.append(w, math.tau), np.append(ring[:, k], ring[0, k])) for k in range(3)], 1))
    rows = np.array(rows)
    zs = np.array(heights)[:, None]
    flare = .024 * soft(-zs, -.512, -.43)
    blouse = .0075 * bell(zs, .585 if tucked else .562, .02) - .001 * bell(zs, .519, .012)
    folds = wrinkle(rows, seed) * (1 - .8 * soft(zs, .78, .82)) + .004 * np.sin(np.linspace(0, math.tau, sides) * 11 + 1.3 * np.sin(zs * 70)) * soft(-zs, -.512, -.46) + .0018 * np.sin(np.linspace(0, math.tau, sides) * 17) * bell(zs, .585 if tucked else .545, .025)
    rows = push(rows, flare + blouse + folds)
    # A bainha e a borda da gola dobram para dentro.
    rows = np.concatenate([push(rows[:1], -.004)[:, :], rows])
    b.grid(rows, look["shirt"], hem, wrap=False, inside=(0, 0, .65))
    # Colarinho: uma tira que dobra para fora.
    zc = .842
    o = .42
    turn = np.linspace(o, math.tau - o, 34)
    neck = around(b, [.838, .852], 48, .004)
    pick = lambda ring: np.stack([np.interp(turn, np.arange(49) * math.tau / 48, np.append(ring[:, k], ring[0, k])) for k in range(3)], 1)
    low, high = pick(neck[0]), pick(neck[1])
    out = human_unit((high - [.012, 0, 0]) * (1, 1, 0))
    drop = .016 + .012 * np.exp(-((np.minimum(turn, math.tau - turn) - o) / .35) ** 2)
    collar = [low - out * .001, high + out * .002, high + out * .0045 + [0, 0, .0015], high + out * .0085 - [0, 0, .004], high + out * .0135 - np.stack([0 * drop, 0 * drop, drop], 1), high + out * .0115 - np.stack([0 * drop, 0 * drop, drop], 1)]
    b.grid(collar, look["shirt"], spine, wrap=False, inside=(.012, 0, .84))
    if not tucked:
        # Costura da frente com botões, embaixo da abertura.
        for z in (.755, .715, .675, .635, .595):
            front = b.trunk.reach(np.array([.015, 0, z]), np.array([1., 0, 0])) + .015
            b.ball((front + .0065, 0, z), (.0018, .0036, .0036), "#4a3b28", spine, 5, material="worn", rough=.5)


def sleeve(b, name, side, color, end, ease, cuff=.0, sides=18, material="cloth", seed=0, vary=.05, bump=.5):
    """Manga moldada ao braço: arredonda no ombro e franze no cotovelo e no punho."""
    s = b.shoulder
    w = np.arange(sides) * math.tau / sides
    rows = []
    cap = np.array([-.001, s - .010, SHOULDER - .004])
    for lift in (1.45, 1.1, .75, .4):
        rows.append([cap + (lambda way: way * (np.nan_to_num(b.arm.reach(cap, way), nan=.03) + ease))(np.array([math.cos(lift) * math.cos(a), math.cos(lift) * math.sin(a), math.sin(lift)])) for a in w])
    heights = np.concatenate([np.linspace(SHOULDER - .004, ELBOW + .035, 7), np.linspace(ELBOW + .02, ELBOW - .025, 5), np.linspace(ELBOW - .04, end, max(2, int((ELBOW - .04 - end) / .014) + 1))] if end < ELBOW - .045 else
                             [np.linspace(SHOULDER - .004, ELBOW + .035, 7), np.linspace(ELBOW + .02, end, 5)])
    radii = []
    for z in heights:
        radii.append([b.arm.reach(np.array([.0, s, z]), np.array([math.cos(a), math.sin(a), 0]), .12) for a in w])
    radii = fill(radii)
    radii = np.maximum(smooth(radii, 1, 1.5), radii * .97)
    for z, r in zip(heights, radii):
        elbow = .0022 * math.sin((z - ELBOW) * 420) * math.exp(-((z - ELBOW) / .035) ** 2)
        gather = .0035 * math.exp(-((z - end - .02) / .02) ** 2) + .0015 * math.sin(z * 480) * math.exp(-((z - end - .02) / .03) ** 2)
        spot = np.stack([r * np.cos(w), s + r * np.sin(w), np.full(sides, z)], 1)
        rows.append(np.stack([(r + ease + elbow + gather + wrinkle(spot, seed + 3, .002)) * np.cos(w), s + (r + ease + elbow + gather + wrinkle(spot, seed + 3, .002)) * np.sin(w), np.full(sides, z)], 1))
    last = np.array(rows[-1])
    middle = last.mean(0)
    if cuff:
        # Punho dobrado.
        rows += [middle + (last - middle) * (1 + cuff) + [0, 0, .001], middle + (last - middle) * (1 + cuff) - [0, 0, .016], middle + (last - middle) * .97 - [0, 0, .0165]]
    else:
        rows += [middle + (last - middle) * .88 + [0, 0, .001]]
    rows = np.array(rows, float) * (1, side, 1)
    up, fore = f"arm_{name}", f"forearm_{name}"
    base = limb(up, fore, None, ELBOW, WRIST)
    # Perto do pescoço a manga acompanha o tronco.
    bones = lambda p: (lambda c: {k: v * (1 - c) for k, v in base(p).items()} | {"chest": c})(.5 * ramp(p[2], .775, .82))
    b.grid(rows, color, bones, inside=np.array([0, side * s, .68]), material=material, vary=vary, bump=bump)


def legs(b):
    pants = b.look["pants"]
    sides = 20
    w = np.arange(sides) * math.tau / sides
    heights = np.concatenate([np.linspace(.505, .43, 6), np.linspace(.41, KNEE + .03, 6), np.linspace(KNEE + .015, KNEE - .03, 5), np.linspace(KNEE - .045, .135, 5)])
    radii = fill([[b.leg.reach(np.array([(.012 if z > .45 else np.interp(z, (.1, .28, .45), (-.012, 0, .012))), LEG, z]), np.array([math.cos(a), math.sin(a), 0]), .14) for a in w] for z in heights])
    radii = np.maximum(smooth(radii, 1, 1), radii)
    rows = []
    for z, r in zip(heights, radii):
        middle = np.array([.012 if z > .45 else np.interp(z, (.1, .28, .45), (-.012, 0, .012)), LEG, z])
        ease = np.interp(z, (.13, .17, .22, .3, .42, .5), (.003, .012, .011, .008, .002, -.004))
        knee = .002 * math.sin((z - KNEE) * 330) * math.exp(-((z - KNEE) / .04) ** 2) + .003 * math.sin(z * 300) * math.exp(-((z - .165) / .03) ** 2)
        spot = middle + np.stack([r * np.cos(w), r * np.sin(w), 0 * w], 1)
        full = r + ease + knee + wrinkle(spot, 21, .0024)
        ring = middle + np.stack([full * np.cos(w), full * np.sin(w), 0 * w], 1)
        # Do lado de dentro, uma perna não entra na outra.
        ring[:, 1] = np.maximum(ring[:, 1], np.interp(z, (.2, .4, .47, .5), (.004, .0015, -.001, -.006)))
        rows.append(ring)
    rows = np.array(rows)
    for name, side in (("r", 1), ("l", -1)):
        leg = limb(f"thigh_{name}", f"shin_{name}", None, KNEE, ANKLE)
        bones = lambda p, leg=leg: (lambda h: {k: v * (1 - h) for k, v in leg(p).items()} | {"hips": h})(ramp(p[2], .46, .53))
        b.grid(rows * (1, side, 1), pants, bones, inside=(0, side * LEG, .33))
        boot(b, name, side)


def boot(b, name, side):
    """Bota de couro: cano com vinco e dobra, pé com bico, sola e salto."""
    bones = limb(f"shin_{name}", f"foot_{name}", None, ANKLE + .012, 0)
    kind = dict(material="worn", vary=.09, rough=.6, bump=.18, scale=.6)
    at = lambda z, f=-.010: (f, side * LEG, z)
    crease = lambda k: .0016 * math.sin(k * 2.4)
    b.loft([(at(.168), .030, .032, .030), (at(.172), .0385, .0425, .039), (at(.170), .0405, .0445, .041), (at(.150), .0395, .0435, .040), (at(.147), .036, .040, .037)]
           + [(at(.140 - k * .0105, -.010 + k * .0008), .0355 - k * .0004 + crease(k), .0395 - k * .0012 + crease(k + 1), .0365 - k * .0009 + crease(k)) for k in range(8)] + [(at(.052, -.004), .036, .032, .029)], LEATHER, bones, 18, **kind)
    sections = ((-.049, .012, .036), (-.043, .0225, .056), (-.028, .0275, .066), (-.008, .0285, .070), (.012, .0285, .067), (.032, .0305, .056), (.052, .034, .046), (.072, .0355, .040), (.090, .033, .036), (.104, .026, .031), (.113, .015, .024), (.1155, .004, .018))
    w = np.arange(16) * math.tau / 16

    def section(f, half, low, high, out=0.0):
        # O pé vira de leve para fora e o bico pende para dentro.
        bend = side * (LEG + .004 * soft(f, 0, .1))
        up = np.sin(w)
        round_top = np.sign(up) * np.abs(up) ** np.where(up > 0, .9, .35)
        return np.stack([np.full(16, f), bend + (half + out) * np.cos(w) * np.where(up < 0, 1, np.sqrt(np.clip(1 - .25 * up ** 2, 0, 1))), low + (high - low) * (.5 + .5 * round_top)], 1)

    b.closed([section(f, half, .010, top) for f, half, top in sections], LEATHER, f"foot_{name}", **kind)
    b.closed([section(f * 1.02, half, .003 if f > .02 else 0, .0125, .0025) for f, half, _ in sections], DARK, f"foot_{name}", **kind)


def skirt_bones(p):
    side = soft(p[1], -.06, .06)
    leg, shin = ramp(-p[2], -.52, -.42), ramp(-p[2], -.3, -.2) * .85
    return {"hips": 1 - leg, "thigh_r": leg * side * (1 - shin), "thigh_l": leg * (1 - side) * (1 - shin), "shin_r": leg * side * shin, "shin_l": leg * (1 - side) * shin}


def skirt(b):
    bones = skirt_bones
    sides = 60
    w = np.arange(sides) * math.tau / sides
    waist = around(b, [.555, .548, .53, .51, .485, .46], sides, .0085, (.5, 1))
    rows = list(waist)
    hip = waist[-1]
    middle = np.array([.012, 0, 0])
    for z in (.43, .39, .34, .29, .24, .19, .15, .122, .119):
        t = (.46 - z) / .34
        spread = 1 + .32 * t ** .9
        ring = middle + (hip - middle) * (spread, spread, 0) + [0, 0, z]
        if z == .119:
            ring = middle + (ring - middle) * (.965, .965, 1)
        rows.append(ring)
    rows = np.array(rows)
    zs = rows[:, :1, 2]
    fold = np.sin(w * 13 + 1.6 * np.sin(w * 3) + .6 * np.sin(zs * 14)) * .0105 * soft(-zs, -.545, -.16) + np.sin(w * 26) * .0016 * soft(-zs, -.556, -.54) * soft(zs, .4, .5)
    rows = push(rows, fold + wrinkle(rows, 31, .003) * soft(-zs, -.55, -.5))
    b.grid(rows, b.look["pants"], bones)
    b.loft([((.012, 0, z), g + float(waist[0][0, 0]) - .012, g - float(waist[0][sides // 2, 0]) + .012, g + float(waist[0][sides // 4, 1])) for z, g in ((.545, .001), (.546, .0035), (.561, .0035), (.562, .0))], b.look["pants"], spine, 40, cap=False)
    if "vest" not in b.look:
        # Avental de trabalho, com as pregas da saia e amarrado atrás.
        cloth = []
        for k, z in enumerate((.557, .545, .52, .49, .45, .40, .35, .30, .25, .235)):
            i = int(np.abs(rows[:, 0, 2] - z).argmin())
            z0 = rows[:, 0, 2]
            ring = np.stack([[np.interp(-z, -z0, rows[:, j, c]) for c in range(3)] for j in range(sides)])
            half = np.interp(z, (.23, .54, .56), (1.02, .92, .55))
            turn = np.linspace(-half, half, 15)
            strip = np.stack([np.interp(turn % math.tau, np.append(w, math.tau), np.append(ring[:, c], ring[0, c])) for c in range(3)], 1)
            out = human_unit((strip - middle) * (1, 1, 0))
            cloth.append(strip + out * (.013 + .001 * math.sin(k)))
        b.grid(cloth, "#8f8469", bones, wrap=False, inside=(-1, 0, .4))


def belt(b):
    rows = around(b, [.511, .5125, .5265, .528], 44, 0, (1, 1))
    grow = np.array([.0045, .0085, .0085, .0045])[:, None]
    rows = push(rows, np.broadcast_to(grow, rows.shape[:2]))
    b.grid(rows, LEATHER, spine, material="worn", rough=.55, vary=.25, bump=.3)
    front = rows[1, 0, 0]
    for a, z in ((np.linspace(0, math.tau, 13), .5195),):
        b.tube([(front + .0025, .0105 * np.clip(1.5 * math.cos(t), -1, 1), z + .0085 * np.clip(1.5 * math.sin(t), -1, 1)) for t in a], .0014, "#8a7447", spine, 6, cap=False, material="worn", rough=.35, vary=.1)


def bag(b):
    """Correia atravessada no peito e a bolsa no quadril."""
    w = np.linspace(0, math.tau, 41)
    # Vai do ombro direito, pela frente, ao quadril esquerdo, e volta pelas costas; onde o corpo afunda, a correia passa reta.
    zs, turns = .665 + .15 * np.cos(w), math.pi / 2 - w
    reach = fill([[b.trunk.reach(np.array([.015, 0, z]), np.array([math.cos(t), math.sin(t), 0])) for z, t in zip(zs, turns)]])[0][:-1]
    reach = np.maximum(reach, smooth(reach[None], 0, 4)[0])
    reach = smooth(reach[None], 0, 2)[0] + .0125
    reach = np.append(reach, reach[0])
    path = np.stack([.015 + reach * np.cos(turns), reach * np.sin(turns), zs], 1)
    rows = []
    for i, p in enumerate(path[:-1]):
        along = human.unit(path[(i + 1) % 40] - path[i - 1 if i else 39])
        out = human_unit(np.array([p[0] - .015, p[1], 0]))
        across = np.cross(along, out)
        rows.append([p + across * x * .0085 + out * y * .0015 for x, y in ((-1, -1), (-1, 1), (1, 1), (1, -1))])
    rows.append(rows[0])
    b.grid(rows, LEATHER, spine, material="worn", rough=.6, vary=.25, bump=.3)
    low = path[20]
    for size, z, color in (((.021, .013, .030), 0, "#54402d"), ((.0225, .0145, .016), .013, "#48372a")):
        w = np.arange(16) * math.tau / 16
        box = lambda k: np.sign(np.sin(k)) * np.abs(np.sin(k)) ** .45
        b.closed([np.stack([low[0] + size[0] * s * box(w + math.pi / 2) * 1.35, low[1] - .010 + size[1] * s * box(w), np.full(16, low[2] - .018 + z + size[2] * h)], 1) for h, s in ((-1, .7), (-.9, .95), (0, 1.03), (.85, .95), (1, .75))],
                 color, "hips", material="worn", rough=.7, vary=.3, bump=.4)


def vest(b, color):
    """Colete aberto na frente, com a cava funda."""
    heights = [.468, .47, .49, .51, .53, .555, .58, .61, .64, .67, .70, .73, .755, .775, .79, .803, .815, .824, .832]
    ring = np.arange(56) * math.tau / 56
    base = around(b, heights, 56, .0135, (2, 2))
    rows = []
    for z, r in zip(heights, base):
        o = .10 + .16 * soft(-z, -.52, -.46) + .72 * soft(z, .69, .815)
        turn = np.linspace(o, math.tau - o, 48)
        rows.append(np.stack([np.interp(turn, np.append(ring, math.tau), np.append(r[:, k], r[0, k])) for k in range(3)], 1))
    rows = np.array(rows)
    zs = np.array(heights)[:, None]
    rows = push(rows, .006 * soft(zs, .775, .80) + wrinkle(rows, 41, .0018) + .019 * soft(-zs, -.525, -.462) + .003 * bell(zs, .56, .03))
    rows[0] = rows[1] - (rows[1] - rows[1].mean(0)) * (.03, .03, 0)
    b.grid(rows, color, hem, wrap=False, inside=(0, 0, .65), vary=.09, bump=.6, rough=.85)
    # Bordas grossas na frente.
    for column in (0, -1):
        b.tube(rows[1:, column], .0032, color, spine, 6, vary=.09)


def person(number):
    look, face = people.LOOKS[number], FACES[number]
    b = Person(look, face)
    b.show_skin(number)
    eyes(b)
    hair(b)
    if "hat" in look:
        hat(b)
    legs(b)
    shirt(b)
    for name, side in (("r", 1), ("l", -1)):
        sleeve(b, name, side, look["shirt"], ELBOW - .052, .005, .07, seed=number + side)
    if look.get("skirt"):
        skirt(b)
    else:
        belt(b)
    if "vest" in look:
        vest(b, look["vest"])
    else:
        bag(b)
    return b


def fur(b, center, deep, across, bones, count, size, seed=0, down=(0, 0, -1.0)):
    """Gola ou punho de pele: tufos que caem para fora."""
    locks = Locks(b, "#6a5842", seed)
    rng = locks.rng
    for k in range(count):
        a = math.tau * k / count + rng.normal(0, .1)
        out = np.array([math.cos(a), math.sin(a), 0])
        start = np.array(center) + out * (deep, across, 1) + [0, 0, rng.normal(0, size * .35)]
        path = [start + out * size * .9 * math.sin(t * 2.2) + np.array(down) * size * 1.1 * t * t for t in np.linspace(0, 1, 5)]
        locks.ribbon(path, size * 1.1, rng.uniform(.6, 1.05), out=[out + np.array([0, 0, .5])] * 5, bones=bones, taper=(1, 1, .8))
    locks.done()


def coat(woman):
    """Roupa de pele: vai por cima do corpo e da roupa de qualquer um, com os mesmos ossos."""
    look = dict(wide=1.08, skin="#808080", hair="#808080", shirt="#808080", pants="#808080", long=woman, skirt=woman)
    b = Person(look, dict(race=dict(caucasian=1), old=.3, muscle=.7, weight=.66, extras=[], hair="short"))
    hide = dict(vary=.1, bump=1.3, rough=.95, scale=1.5)

    bones = (lambda p: skirt_bones(p) if p[2] < .56 else spine(p)) if woman else hem
    heights = [.50, .515, .53, .55, .58, .61, .64, .67, .70, .73, .755, .775, .79, .803, .815, .826, .836]
    top = around(b, heights, 44, .023, (2, 2))
    top = push(top, np.array([.011 * woman * soft(-z, -.60, -.555) for z in heights])[:, None] * np.ones(44))
    hip = top[0]
    middle = np.array([.012, 0, 0])
    low = [middle + (hip - middle) * (k, k, 0) + [0, 0, z] for z, k in ((.352, 1.24 + .14 * woman), (.35, 1.31 + .16 * woman), (.38, 1.26 + .14 * woman), (.42, 1.19 + .11 * woman), (.46, 1.10 + .06 * woman))]
    # O forro aparece por baixo, quando a pessoa se senta ou anda.
    lining = [middle + (hip - middle) * (k, k, 0) + [0, 0, z] for z, k in ((.47, 1.03), (.42, 1.13 + .11 * woman), (.38, 1.20 + .14 * woman))]
    rows = np.concatenate([lining, low, top])
    zs = rows[:, :1, 2]
    rows = push(rows, wrinkle(rows, 51, .004) + .005 * np.sin(np.arange(44) * math.tau / 44 * 8) * soft(-zs, -.5, -.38) - .004 * bell(zs, .519, .01))
    b.grid(rows, "#6b5640", bones, inside=(0, 0, .62), **hide)
    ring = rows[9]
    for z0, z1 in ((.509, .531),):
        strap = [middle * (1, 1, 0) + (ring - middle) * (g, g, 0) + [0, 0, z] for z, g in ((z0, 1.0), (z0 + .0015, 1.055), (z1 - .0015, 1.055), (z1, 1.0))]
        b.grid(strap, LEATHER, spine, material="worn", rough=.6, vary=.25)
    for name, side in (("r", 1), ("l", -1)):
        sleeve(b, name, side, "#6b5640", .482, .017, seed=61, **{k: v for k, v in hide.items() if k in ("vary", "bump")})
        fur(b, (0, side * b.shoulder, .488), .030, .030, f"forearm_{name}", 26, .012, 3)
    fur(b, (.010, 0, .846), .046, .050, spine, 44, .021, 7)
    fur(b, (.008, 0, .838), .056, .064, spine, 48, .021, 8)
    edge = low[1]
    fur(b, (.012, 0, .356), float(edge[0, 0]) - .014, float(edge[11, 1]) - .002, bones, 70, .015, 9)
    b.parts = [p for p in b.parts if p["material"] != "skin"]
    b.seated = tuck
    return b


def tuck(p):
    """Quem se senta recolhe a barra do casaco: atrás ela sobe até o assento, e dos lados encosta nas coxas."""
    low = np.clip(.5 - p[:, 2], 0, 1)
    back = 1 - soft(p[:, 0], -.03, .06)
    side = np.clip(low / .15, 0, 1)
    return np.stack([-p[:, 0] * back * side * .25, -p[:, 1] * side * .2, low * back * .6], 1)


def save(b, path):
    """Do corpo (frente, direita, alto) para o espaço dos modelos, com a frente em -y. A cabeça vai à parte, com as formas de idoso e de criança."""
    turn = np.array([[0, -1, 0], [-1, 0, 0], [0, 0, 1.]])
    skull = np.flatnonzero(b.weights[:13380, 2] > .5)
    spots = b.points[skull]
    meshes = {}
    for part in b.parts:
        # O jogo reconhece cabelo e barba pelo material e pela aspereza.
        group = "face" if part["material"] in HEAD else "wear"
        material = {"eye": "worn", "hat": "cloth"}.get(part["material"], part["material"])
        n = len(part["points"])
        part["bones"] = np.argsort(-part["weights"], 1)[:, :4]
        held = np.take_along_axis(part["weights"], part["bones"], 1)
        part["held"] = held / held.sum(1, keepdims=True)
        part["bones"][held == 0] = 0
        moves = np.zeros((2, n, 3))
        if b.seated:
            moves = b.seated(part["points"])[None]
        elif group == "wear":
            # Debaixo do casaco, a barra da camisa e do colete se recolhe para dentro do cinto.
            low = np.clip(.525 - part["points"][:, 2], 0, 1) * part.get("hem", False)
            strap = (part["material"] == "worn") * bell(part["points"][:, 2], .66, .16)
            inward = -.13 * soft(low, 0, .03) - .08 * strap
            moves = np.stack([part["points"][:, 0] * inward, part["points"][:, 1] * inward, low * .95], 1)[None]
        elif group == "face":
            if part["bound"] is not False:
                moves = np.array(part["bound"])
            else:
                near = np.array([((spots - p) ** 2).sum(1).argsort()[:3] for p in part["points"]])
                share = part["weights"][:, 2:3]
                moves = np.array([other[skull][near].mean(1) * share for other in b.aged])
        part["moves"] = moves
        whole = meshes.setdefault(group, {}).setdefault(material, [])
        whole.append(part)
    result = {}
    shapes = dict.fromkeys(("face", "wear"), ["seated"]) if b.seated else dict(face=["elder", "child"], wear=["tucked"])
    for group, materials in meshes.items():
        result[group] = {}
        for material, parts in materials.items():
            start, faces = 0, []
            for part in parts:
                faces.append(part["faces"] + start)
                start += len(part["points"])
            joined = {key: np.concatenate([p[key] for p in parts]) for key in ("points", "normals", "uvs", "colors", "extra", "bones")}
            joined["weights"] = np.concatenate([p["held"] for p in parts])
            joined["points"], joined["normals"] = joined["points"] @ turn.T * HEIGHT, joined["normals"] @ turn.T
            joined["colors"][:, :3] = np.sqrt(np.clip(joined["colors"][:, :3], 0, 1))
            joined["faces"] = np.concatenate(faces)[:, ::-1]
            if len(shapes[group]) > 0:
                joined["targets"] = [np.concatenate([p["moves"][k] for p in parts]) @ turn.T * HEIGHT for k in range(len(parts[0]["moves"]))]
            result[group][material] = joined
    rest = dict(hips=(0, 0, HIP), chest=(0, 0, .6), head=(0, 0, .875))
    for name, side in (("r", 1), ("l", -1)):
        hand = b.body.hands[name]
        rest |= {f"arm_{name}": (0, side * b.shoulder, SHOULDER), f"forearm_{name}": (0, side * b.shoulder, ELBOW), f"hand_{name}": (0, side * b.shoulder, WRIST),
                 f"thigh_{name}": (0, side * LEG, HIP), f"shin_{name}": (0, side * LEG, KNEE), f"foot_{name}": (0, side * LEG, ANKLE),
                 f"fingers_{name}": hand["knuckle"], f"tips_{name}": hand["middle"], f"thumb_{name}": hand["thumb"]}
    write_primitives(result, path, [(name, turn @ np.array(rest[name], float) * HEIGHT) for name in BONES], shapes)
    return {group: {m: len(p["faces"]) for m, p in materials.items()} for group, materials in result.items()}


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
    chosen = sys.argv[1:]
    if not chosen:
        write_poses()
    for number in range(len(people.LOOKS)):
        if not chosen or str(number) in chosen:
            print(f"person_{number}", save(person(number), OUT / f"person_{number}.glb"), flush=True)
    for name in ("man", "woman"):
        if not chosen or name in chosen:
            print(f"coat_{name}", save(coat(name == "woman"), OUT / f"coat_{name}.glb"), flush=True)
