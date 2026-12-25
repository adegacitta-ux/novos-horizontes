"""O corpo humano de onde saem as pessoas em 3D: a malha base do MakeHuman, com as formas de idade, porte, origem e rosto.

A malha, as formas e os pesos são de domínio público (CC0), do projeto MakeHuman (MPFB2). Vêm dentro do pacote anny, do PyPI:
  pip download anny==0.6.2 --no-deps -d /tmp/anny && unzip /tmp/anny/anny-*.whl -d /tmp/anny
O programa procura em /tmp/anny ou na pasta indicada em HUMAN_BASE. Só o resultado, já montado, entra no repositório.
"""
import gzip
import json
import os
from functools import lru_cache
from pathlib import Path

import numpy as np

DATA = Path(os.environ.get("HUMAN_BASE", "/tmp/anny")) / "anny" / "data" / "mpfb2"
COUNT = 19158


@lru_cache(None)
def mesh():
    """Pontos, faces de quatro lados (pontos e uvs), uvs e o grupo de cada face. Direita do corpo em -x, alto em y, frente em z."""
    points, uvs, faces, corners, group, groups = [], [], [], [], "", []
    for line in open(DATA / "3dobjs" / "base.obj"):
        part = line.split()
        if not part:
            continue
        if part[0] == "v":
            points.append([float(x) for x in part[1:4]])
        elif part[0] == "vt":
            uvs.append([float(x) for x in part[1:3]])
        elif part[0] == "g":
            group = part[1]
        elif part[0] == "f":
            pairs = [p.split("/") for p in part[1:]]
            pairs += pairs[-1:] * (4 - len(pairs))
            faces.append([int(p[0]) - 1 for p in pairs])
            corners.append([int(p[1]) - 1 for p in pairs])
            groups.append(group)
    return np.array(points), np.array(faces), np.array(corners), np.array(uvs), np.array(groups)


@lru_cache(None)
def shape(name):
    """Quanto cada ponto anda em uma forma, como nose/nose-hump-incr."""
    move = np.zeros((COUNT, 3))
    for line in gzip.open(DATA / "targets" / f"{name}.target.gz", "rt"):
        part = line.split()
        if part and part[0] != "#":
            move[int(part[0])] = [float(x) for x in part[1:4]]
    return move


@lru_cache(None)
def groups():
    return json.load(open(DATA / "mesh_metadata" / "basemesh_vertex_groups.json"))


@lru_cache(None)
def weights():
    """Peso de cada osso do MakeHuman em cada ponto."""
    held = json.load(open(DATA / "rigs" / "standard" / "weights.default.json"))["weights"]
    table = {}
    for bone, pairs in held.items():
        table[bone] = np.zeros(COUNT)
        for index, weight in pairs:
            table[bone][index] = weight
    return table


def morph(sex, age, race, muscle=.5, weight=.5, extras=()):
    """
    A pessoa: sex é male ou female; age, um dicionário de young, old, child; race, de african, asian, caucasian.
    muscle e weight vão de 0 a 1, com .5 no meio. extras: pares de forma e quanto dela.
    """
    points = mesh()[0].copy()

    def spread(x, kind):
        return {f"min{kind}": max(0, 1 - 2 * x), f"average{kind}": 1 - abs(2 * x - 1), f"max{kind}": max(0, 2 * x - 1)}

    for years, a in age.items():
        for origin, r in race.items():
            points += shape(f"macrodetails/{origin}-{sex}-{years}") * a * r
        for m, x in spread(muscle, "muscle").items():
            for w, y in spread(weight, "weight").items():
                if a * x * y > 0:
                    points += shape(f"macrodetails/universal-{sex}-{years}-{m}-{w}") * a * x * y
                    if sex == "female" and years != "child":
                        points += shape(f"breast/female-{years}-{m}-{w}-averagecup-averagefirmness") * a * x * y if (DATA / "targets" / f"breast/female-{years}-{m}-{w}-averagecup-averagefirmness.target.gz").exists() else 0
    for name, amount in extras:
        points += shape(name) * amount
    return points


def joint(points, name):
    first, last = groups()[f"joint-{name}"][0]
    return points[first:last + 1].mean(0)


# Lugar de cada junta no corpo do jogo, em relação à altura; os mesmos números estão em Figure3D.cs.
HIP, KNEE, ANKLE, SHOULDER, ELBOW, WRIST = .515, .275, .045, .79, .625, .46
LEG = .052
BONES = ["hips", "chest", "head", "arm_r", "arm_l", "forearm_r", "forearm_l", "hand_r", "hand_l", "thigh_r", "thigh_l", "shin_r", "shin_l", "foot_r", "foot_l",
         "fingers_r", "fingers_l", "tips_r", "tips_l", "thumb_r", "thumb_l"]


def unit(v):
    return v / np.linalg.norm(v)


def between(a, b):
    """Giro mais curto que leva a direção a até b."""
    a, b = unit(a), unit(b)
    axis, c = np.cross(a, b), a @ b
    k = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
    return np.eye(3) + k + k @ k / (1 + c)


def frame(down, front):
    down = unit(down)
    front = unit(front - down * (front @ down))
    return np.stack([down, front, np.cross(down, front)], 1)


class Figure:
    """A pessoa de pé, com os braços soltos e as juntas nos lugares do jogo. Pontos em (frente, direita, alto), com altura 1."""

    def __init__(self, shoulder, **traits):
        raw = morph(**traits)
        body = raw[:13380]
        low, tall = body[:, 1].min(), np.ptp(body[:, 1])
        turn = lambda p: np.stack([p[..., 2], -p[..., 0], p[..., 1] - low], -1) / tall
        at = lambda name: turn(joint(raw, name))
        # Primeiro as alturas; depois, braços e pernas, osso por osso.
        old = [0, at("l-ankle")[2], at("l-knee")[2], at("l-upper-leg")[2], at("l-shoulder")[2], 1]
        self.height = lambda z: np.interp(z, old, [0, ANKLE, KNEE, HIP, SHOULDER, 1])
        rise = lambda p: np.concatenate([p[..., :2], self.height(p[..., 2:])], -1)
        points = rise(turn(raw))
        self.shoulder = shoulder
        held, still, moves = weights(), np.ones(COUNT), []
        self.hands = {}
        for name, tag, side in (("r", "R", 1), ("l", "L", -1)):
            J = lambda n: rise(at(f"{name}-{n}"))
            down, front = np.array([0, 0, -1.]), np.array([1., 0, 0])

            def carry(start, end, new_start, new_end):
                """Gira e estica um osso ao longo dele."""
                a, b = end - start, new_end - new_start
                stretch = np.eye(3) + np.outer(unit(a), unit(a)) * (np.linalg.norm(b) / np.linalg.norm(a) - 1)
                return between(a, b) @ stretch, start, new_start

            s, e, w = J("shoulder"), J("elbow"), J("hand")
            place = lambda z: np.array([0, side * shoulder, z])
            upper, fore = carry(s, e, place(SHOULDER), place(ELBOW)), carry(e, w, place(ELBOW), place(WRIST))
            knuckles, middle = [J(f"finger-{i}-1") for i in (2, 3, 4, 5)], J("finger-3-1")
            hand = frame(down, front) @ frame(middle - w, knuckles[0] - knuckles[3]).T
            palm = (hand, w, place(WRIST))
            half = (between(hand @ unit(w - e), down) @ hand * .5 + fore[0] * .5, e, place(ELBOW))
            moves += [([f"shoulder01.{tag}"], .5, upper), ([f"upperarm01.{tag}", f"upperarm02.{tag}"], 1, upper), ([f"lowerarm01.{tag}"], 1, fore), ([f"lowerarm02.{tag}"], 1, half),
                      ([f"wrist.{tag}"] + [f"metacarpal{i}.{tag}" for i in (1, 2, 3, 4)] + [f"finger{i}-{k}.{tag}" for i in (1, 2, 3, 4, 5) for k in (1, 2, 3)], 1, palm)]
            h, k, a = J("upper-leg"), J("knee"), J("ankle")
            step = lambda z, f=0.0: np.array([f, side * LEG, z])
            foot = frame(down, front) @ frame(down, unit((J("toe-2-1") if f"joint-{name}-toe-2-1" in groups() else J("foot-1")) - a) * (1, 1, 0)).T
            moves += [([f"upperleg01.{tag}", f"upperleg02.{tag}"], 1, carry(h, k, step(HIP), step(KNEE))), ([f"lowerleg01.{tag}", f"lowerleg02.{tag}"], 1, carry(k, a, step(KNEE), step(ANKLE))),
                      ([b for b in held if b.endswith(tag) and (b.startswith("toe") or b == f"foot.{tag}")], 1, (foot, a, step(ANKLE)))]
            to = lambda n: hand @ (J(n) - w) + place(WRIST)
            self.hands[name] = dict(knuckle=np.mean([to(f"finger-{i}-1") for i in (2, 3, 4, 5)], 0), middle=np.mean([to(f"finger-{i}-2") for i in (2, 3, 4, 5)], 0),
                                    thumb=to("finger-1-2"), thumb_base=to("finger-1-1"))
        moved = np.zeros((COUNT, 3))
        for bones, share, (turned, start, end) in moves:
            w = sum(held[b] for b in bones if b in held) * share
            still = still - w
            moved += w[:, None] * ((points - start) @ turned.T + end)
        self.points = moved + points * np.clip(still, 0, 1)[:, None]
        self.weights = self.collapse(held)
        self.at = lambda name: rise(at(name))

    def collapse(self, held):
        """Os muitos ossos do MakeHuman nos poucos do jogo."""
        table = np.zeros((COUNT, len(BONES)))
        put = lambda bone, names, share=1.0: table.__setitem__((slice(None), BONES.index(bone)), table[:, BONES.index(bone)] + share * sum(held[n] for n in names if n in held))
        put("hips", ["root", "spine05", "pelvis.L", "pelvis.R", "spine04"])
        put("chest", ["spine03", "spine02", "spine01", "clavicle.L", "clavicle.R", "breast.L", "breast.R"])
        put("chest", ["neck01"])
        put("chest", ["neck02"], .5)
        put("head", ["neck02"], .5)
        used = set()
        for name, tag in (("r", "R"), ("l", "L")):
            put("chest", [f"shoulder01.{tag}"], .5)
            put(f"arm_{name}", [f"shoulder01.{tag}"], .5)
            for bone, names in ((f"arm_{name}", ["upperarm01", "upperarm02"]), (f"forearm_{name}", ["lowerarm01", "lowerarm02"]),
                                (f"hand_{name}", ["wrist"] + [f"metacarpal{i}" for i in (1, 2, 3, 4)] + ["finger1-1"]), (f"thumb_{name}", ["finger1-2", "finger1-3"]),
                                (f"fingers_{name}", [f"finger{i}-1" for i in (2, 3, 4, 5)]), (f"tips_{name}", [f"finger{i}-{k}" for i in (2, 3, 4, 5) for k in (2, 3)]),
                                (f"thigh_{name}", ["upperleg01", "upperleg02"]), (f"shin_{name}", ["lowerleg01", "lowerleg02"])):
                put(bone, [f"{n}.{tag}" for n in names])
            put(f"foot_{name}", [b for b in held if b.endswith(f".{tag}") and (b.startswith("toe") or b.startswith("foot"))])
        known = {"root", "spine05", "spine04", "spine03", "spine02", "spine01", "neck01", "neck02"}
        put("head", [b for b in held if b not in known and not b.startswith(("pelvis", "clavicle", "breast", "shoulder", "upperarm", "lowerarm", "wrist", "metacarpal", "finger", "upperleg", "lowerleg", "toe", "foot"))])
        total = table.sum(1, keepdims=True)
        table[:, 2] += np.where(total[:, 0] < 1e-6, 1, 0)
        return table / table.sum(1, keepdims=True)
