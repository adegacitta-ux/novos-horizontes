#!/usr/bin/env python3
"""Árvores, arbustos, capim e a bengala de galho do mundo em 3D, em metros, com as texturas de textures.py.

Uso: python3 tools/art3d/plants.py [nomes...]. Precisa do pacote numpy.
"""
import sys
from pathlib import Path

from kit import *

OUT = Path(__file__).resolve().parents[2] / "assets" / "world3d" / "models"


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
    # O pé de cada ramo fica para dentro da copa, e a ponta, para fora e um pouco para cima.
    right = np.cross(out + whole * .5 + [0, 0, .35] + rng.standard_normal((count, 3)) * .35, face)
    right /= np.linalg.norm(right, axis=1, keepdims=True)
    up = np.cross(face, right)
    s = (size * rng.uniform(.75, 1.25, count))[:, None]
    tone = (.45 + .55 * (depth - .62) / .38) * (.62 + .38 * (p[:, 2] - low) / (high - low)) * rng.uniform(.88, 1.12, count) * 1.15
    tint = np.stack([1 + warm + rng.normal(0, .07, count), np.ones(count), .92 + rng.normal(0, .06, count)], 1)
    m.cards(material, p, right * s, up * s, normal, tone[:, None] * tint)


def broadleaf(seed, height, spread, material, warm=0.0, count=1150):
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
        if not count:
            # Sem folhas, os galhos se dividem.
            for _ in range(5):
                tip = c + vec(*(rng.gauss(0, spread * .3) for _ in range(2)), rng.uniform(.1, spread * .5))
                m.tube([c * .75 + vec(0, 0, z * .22), (c + tip) / 2 + vec(0, 0, .15), tip], [.045, .03, .008], "bark", 4, .9, cap=False)
    if count:
        crown(m, blobs, count, spread * .18, material, warm)
    return m


def conifer(seed, height, reach, tint=(1, 1, 1)):
    m = Model(seed)
    rng = m.rng
    m.tube([(0, 0, -.3), (0, 0, height * .5), (0, 0, height * .97)], [.24, .14, .02], "bark", 8, .9)
    whorls = int(height * 3.4)
    points, normals, uvs, tones, faces = [], [], [], [], []
    for i in range(whorls):
        t = i / (whorls - 1)
        z = height * (.13 + .85 * t)
        long = reach * (1 - t) ** .85 * rng.uniform(.88, 1.1) + .28
        n = 10 if t < .6 else 8 if t < .88 else 5
        for k in range(n):
            a = math.tau * (k + rng.uniform(-.25, .25)) / n + i * 1.1
            out, side = vec(math.cos(a), math.sin(a), 0), vec(-math.sin(a), math.cos(a), 0)
            l = long * rng.uniform(.8, 1.12)
            tone = rng.uniform(.75, 1.15) * (.7 + .3 * t)
            b = len(points)
            wide = l * .30 + .08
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


def shrub(seed, material, size, count=170):
    m = Model(seed)
    blobs = [(math.cos(k * 2.4) * size * .5, math.sin(k * 2.4) * size * .5, size * m.rng.uniform(.3, .6), size * m.rng.uniform(.4, .55)) for k in range(5)]
    crown(m, blobs, count, size * .24, material)
    return m


def wind_tree(seed):
    """Árvore baixa da praia, deitada pelo vento do mar; inclina-se para -y."""
    m = Model(seed)
    rng = m.rng
    lean = lambda t: vec(.05 * math.sin(t * 6), -.75 * t ** 1.4, 1.1 * t ** .8)
    m.tube([lean(t) - (0, 0, .2 * (t == 0)) for t in (0, .2, .45, .7, 1)], [.1, .065, .053, .042, .024], "bark", 8, 1)
    blobs = []
    for along, reach, side, rise, size in ((.6, -.1, .07, .03, .23), (.8, .1, -.21, .1, .28), (.85, .17, .21, .17, .3), (1, .35, 0, .17, .3), (1, .66, -.12, .09, .23), (1, .7, .16, .03, .21), (1, .96, 0, 0, .14)):
        c = lean(along) + vec(side + rng.uniform(-.07, .07), -reach, rise)
        blobs.append((*c, size))
        m.tube([lean(along * .8), c], [.025, .009], "bark", 5, .9, cap=False)
    crown(m, blobs, 330, .17, "leaves_bush")
    return m


def tuft(material, wide, tall, cards=3):
    m = Model(1)
    angles = [math.pi * k / cards for k in range(cards)]
    m.cards(material, [(0, 0, tall / 2)] * cards, [vec(math.cos(a), math.sin(a), 0) * wide / 2 for a in angles], [(0, 0, tall / 2)] * cards,
            [(0, 0, 1)] * cards, [(1, 1, 1)] * cards)
    return m


def cane():
    """Bengala de galho, com a ponta na origem e o cabo curvo em cima."""
    m = Model(31)
    m.tube([(0, 0, 0), (.012, 0, .3), (-.008, 0, .62), (0, 0, .84), (0, .02, .895), (0, .06, .905), (0, .1, .885)], [.011, .013, .015, .016, .016, .016, .014], "bark", 7, 1.1)
    return m


def gull():
    """Gaivota de asas abertas, com a frente em -y; o jogo bate as asas."""
    m = Model(31)
    white, gray, black = vec(.95, .95, .93), vec(.50, .52, .55), vec(.05, .05, .06)
    path = [(0, y, z) for y, z in ((-.30, .015), (-.27, .025), (-.23, .03), (-.18, .02), (-.08, 0), (.05, -.005), (.16, .005), (.24, .015))]
    m.tube(path, [.012, .034, .040, .038, .062, .060, .036, .010], "gull", 10, white)
    m.tube([(0, -.285, .018), (0, -.33, .010), (0, -.35, .000)], [.012, .009, .002], "gull", 6, vec(.85, .55, .10))
    m.add("gull", [(-.02, .20, .012), (.02, .20, .012), (.075, .36, .015), (-.075, .36, .015)], [(0, 1, 2), (0, 2, 3)], [(0, 0)] * 4, white, [(0, 0, 1)] * 4)
    for side in (-1, 1):
        # Da raiz à ponta: distância do corpo, borda da frente, borda de trás e altura.
        rows = ((.03, -.11, .10, .02), (.16, -.14, .09, .035), (.32, -.15, .07, .05), (.46, -.10, .08, .05), (.60, -.02, .10, .04), (.74, .10, .14, .025))
        points, tones = [], []
        for x, front, back, z in rows:
            for t in (0, .35, 1):
                points.append((side * x, front + (back - front) * t, z + (.012 if t == .35 else 0)))
                tones.append(black if x > .58 else white if t == 1 else gray)
        faces = []
        for i in range(len(rows) - 1):
            for j in range(2):
                a = i * 3 + j
                faces += [(a, a + 1, a + 4), (a, a + 4, a + 3)] if side < 0 else [(a, a + 4, a + 1), (a, a + 3, a + 4)]
        m.add("gull", points, faces, [(0, 0)] * len(points), np.array(tones), [(0, 0, 1)] * len(points))
    return m


MODELS = {
    "cane": cane, "gull": gull,
    "oak_a": lambda: broadleaf(21, 5.2, 2.0, "leaves_a"), "oak_b": lambda: broadleaf(22, 4.5, 1.8, "leaves_a", .12),
    "oak_a_autumn": lambda: broadleaf(21, 5.2, 2.0, "leaves_dry", 0, 900), "oak_b_autumn": lambda: broadleaf(22, 4.5, 1.8, "leaves_dry", .1, 820),
    "oak_a_winter": lambda: broadleaf(21, 5.2, 2.0, "leaves_a", 0, 0), "oak_b_winter": lambda: broadleaf(22, 4.5, 1.8, "leaves_a", 0, 0),
    "pine_a": lambda: conifer(24, 6.2, 1.55), "pine_b": lambda: conifer(25, 5.0, 1.4, (.9, 1, .95)),
    "bush": lambda: shrub(27, "leaves_bush", .62), "bush_autumn": lambda: shrub(27, "leaves_dry", .62, 110), "bush_winter": lambda: shrub(27, "leaves_dry", .55, 34),
    "wind_tree_a": lambda: wind_tree(7), "wind_tree_b": lambda: wind_tree(8),
    "grass_a": lambda: tuft("grass_a", .55, .34), "grass_b": lambda: tuft("grass_b", .6, .42), "flowers": lambda: tuft("flowers", .5, .4),
}

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[1:] or MODELS:
        model = MODELS[name]()
        write_glb(model, OUT / f"{name}.glb")
        print(name, model.triangles())
