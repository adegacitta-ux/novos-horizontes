"""Montagem de malhas com numpy: a mesma malha vai para o GLB do 3D e para o Blender, que desenha o 2D.

Metros, z para cima. Cada peça tem material (o nome da textura), posição na textura, tom por vértice e normal própria.
"""
import json
import math
import random
import struct

import numpy as np

vec = lambda *p: np.array(p, dtype=float)


def unit(v):
    return v / (np.linalg.norm(v) or 1)


class Model:
    def __init__(self, seed=0):
        self.parts, self.stack, self.rng = {}, [np.eye(4)], random.Random(seed)

    # Posição corrente.
    def at(self, x=0, y=0, z=0, yaw=0.0):
        c, s = math.cos(yaw), math.sin(yaw)
        self.stack.append(self.stack[-1] @ np.array([[c, -s, 0, x], [s, c, 0, y], [0, 0, 1, z], [0, 0, 0, 1.]]))
        return self

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.stack.pop()

    def add(self, material, points, faces, uvs, tones, normals=None):
        """faces são triângulos; sem normais, cada triângulo fica com a sua."""
        points, faces, uvs = np.asarray(points, float), np.asarray(faces, int), np.asarray(uvs, float)
        tones = np.broadcast_to(np.asarray(tones, float), (len(points), 3)) if np.ndim(tones) else np.full((len(points), 3), float(tones))
        m = self.stack[-1]
        points = points @ m[:3, :3].T + m[:3, 3]
        if normals is None:
            corners = points[faces]
            flat = np.cross(corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0])
            flat /= np.maximum(np.linalg.norm(flat, axis=1, keepdims=True), 1e-9)
            index = faces.ravel()
            points, uvs, tones, normals = points[index], uvs[index], tones[index], np.repeat(flat, 3, 0)
            faces = np.arange(len(index)).reshape(-1, 3)
        else:
            normals = np.asarray(normals, float) @ m[:3, :3].T
        self.parts.setdefault(material, []).append((points, faces, uvs, tones, normals))

    def merged(self):
        out = {}
        for name, pieces in self.parts.items():
            base, faces = 0, []
            for p in pieces:
                faces.append(p[1] + base)
                base += len(p[0])
            out[name] = [np.concatenate([p[i] for p in pieces]) if i != 1 else np.concatenate(faces) for i in range(5)]
        return out

    def poly(self, points, material, tone=1.0, size=2.0, up=(0, 0, 1)):
        """Polígono plano com a textura no tamanho real; up é o sentido do veio."""
        points = [np.asarray(p, float) for p in points]
        n = unit(np.cross(points[1] - points[0], points[2] - points[0]))
        v = np.asarray(up, float)
        v = unit(v - n * v.dot(n)) if abs(unit(v).dot(n)) < .99 else unit(np.cross(n, (1, 0, .01)))
        u = np.cross(v, n)
        shift = (self.rng.random(), self.rng.random())
        self.add(material, points, [(0, i, i + 1) for i in range(1, len(points) - 1)],
                 [(p.dot(u) / size + shift[0], -p.dot(v) / size + shift[1]) for p in points], tone)

    def box(self, center, size, material="wood", grain=2, turn=None, tone=None, tile=1.0, wear=.012):
        """Caixa; grain é o eixo do veio, e turn a matriz 3x3 que a gira."""
        tone = self.rng.uniform(.78, 1.16) if tone is None else tone
        h = np.asarray(size, float) / 2
        turn = np.eye(3) if turn is None else turn
        shift = (self.rng.random(), self.rng.random())
        w = min(wear, *(h * .4))
        points, faces, uvs = [], [], []
        # Quinas chanfradas: cada face encolhe w, e tiras ligam as faces vizinhas.
        corner = {}
        for axis in range(3):
            for sign in (-1, 1):
                a, b = (axis + 1) % 3, (axis + 2) % 3
                ring = []
                for sa, sb in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = np.zeros(3)
                    p[axis], p[a], p[b] = sign * h[axis], sa * (h[a] - w), sb * (h[b] - w)
                    ring.append(len(points))
                    s = [0, 0, 0]
                    s[axis], s[a], s[b] = sign, sa, sb
                    corner[(axis, *s)] = len(points)
                    points.append(p)
                    g = grain if axis != grain else a
                    o = 3 - axis - g
                    uvs.append((p[o] / tile + shift[0] + axis * .3, p[g] / tile + shift[1]))
                if sign < 0:
                    ring = ring[::-1]
                faces += [(ring[0], ring[1], ring[2]), (ring[0], ring[2], ring[3])]
        for e in range(3):
            a, b = (e + 1) % 3, (e + 2) % 3
            for sa in (-1, 1):
                for sb in (-1, 1):
                    quad = []
                    for axis, se in ((a, -1), (a, 1), (b, 1), (b, -1)):
                        s = [0, 0, 0]
                        s[e], s[a], s[b] = se, sa, sb
                        quad.append(corner[(axis, *s)])
                    if sa * sb > 0:
                        quad = quad[::-1]
                    faces += [(quad[0], quad[1], quad[2]), (quad[0], quad[2], quad[3])]
        self.add(material, np.asarray(points) @ np.asarray(turn).T + np.asarray(center, float), faces, uvs, tone)

    def beam(self, a, b, wide=.14, deep=None, material="wood", tone=None):
        a, b = np.asarray(a, float), np.asarray(b, float)
        z = unit(b - a)
        x = unit(np.cross((0, 1, 0) if abs(z[1]) < .9 else (1, 0, 0), z))
        self.box((a + b) / 2, (wide, deep or wide, np.linalg.norm(b - a)), material, 2, np.stack([x, np.cross(z, x), z], 1), tone)

    def tube(self, path, radii, material="wood", sides=8, tone=None, cap=True, tile=1.0):
        tone = self.rng.uniform(.8, 1.15) if tone is None else tone
        path = [np.asarray(p, float) for p in path]
        radii = radii if isinstance(radii, (list, tuple)) else [radii] * len(path)
        points, normals, uvs, faces, far = [], [], [], [], 0
        around = max(1, round(math.tau * max(radii) / tile))
        shift = self.rng.random()
        for i, p in enumerate(path):
            z = unit(path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)])
            x = unit(np.cross((0, 1, 0) if abs(z[1]) < .9 else (1, 0, 0), z))
            y = np.cross(z, x)
            far += np.linalg.norm(p - path[i - 1]) if i else 0
            for k in range(sides + 1):
                w = math.tau * k / sides
                n = x * math.cos(w) + y * math.sin(w)
                points.append(p + n * radii[i])
                normals.append(n)
                uvs.append((k / sides * around + shift, far / tile + shift))
        s = sides + 1
        for i in range(len(path) - 1):
            for k in range(sides):
                a, b, c, d = i * s + k, i * s + k + 1, (i + 1) * s + k + 1, (i + 1) * s + k
                faces += [(a, b, c), (a, c, d)]
        self.add(material, points, faces, uvs, tone, normals)
        if cap:
            for i, order in ((0, -1), (len(path) - 1, 1)):
                ring = points[i * s:i * s + sides][::order]
                self.add(material, ring, [(0, k, k + 1) for k in range(1, sides - 1)], [(p[0], p[1] + p[2]) for p in ring], tone * .9)

    def cards(self, material, centers, rights, ups, normals, tones, bend=None):
        """Folhas de textura recortada, uma por linha; normals aponta para fora da copa e amacia a luz."""
        c, r, u, n, t = (np.asarray(a, float) for a in (centers, rights, ups, normals, tones))
        k = len(c)
        points = np.stack([c - r - u, c + r - u, c + r + u, c - r + u], 1).reshape(-1, 3)
        uvs = np.tile([(0, 1), (1, 1), (1, 0), (0, 0)], (k, 1))
        base = np.arange(k)[:, None] * 4
        faces = np.concatenate([base + [0, 1, 2], base + [0, 2, 3]], 1).reshape(-1, 3)
        self.add(material, points, faces, uvs, np.repeat(t, 4, 0), np.repeat(n, 4, 0) if n.ndim == 2 else n.reshape(-1, 3))

    def triangles(self):
        return sum(len(p[1]) for p in self.merged().values())


def write_glb(models, path):
    """Grava o modelo em glTF binário, com y para cima."""
    blob, views, accessors, primitives, materials = bytearray(), [], [], [], []

    def push(data, kind, component, target, bounds=False):
        views.append(dict(buffer=0, byteOffset=len(blob), byteLength=data.nbytes, target=target))
        entry = dict(bufferView=len(views) - 1, componentType=component, count=len(data), type=kind)
        if bounds:
            entry |= dict(min=data.min(0).tolist(), max=data.max(0).tolist())
        accessors.append(entry)
        blob.extend(data.tobytes())
        blob.extend(b"\0" * (-len(blob) % 4))
        return len(accessors) - 1

    flip = lambda a: np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1).astype(np.float32)
    for name, (points, faces, uvs, tones, normals) in models.merged().items():
        materials.append(dict(name=name, doubleSided=True))
        normals = normals / np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)
        colors = np.concatenate([np.clip(tones, 0, 1.6) / 1.6, np.ones((len(tones), 1))], 1).astype(np.float32)
        primitives.append(dict(material=len(materials) - 1, indices=push(faces.astype(np.uint32).reshape(-1, 1), "SCALAR", 5125, 34963), attributes=dict(
            POSITION=push(flip(points), "VEC3", 5126, 34962, True), NORMAL=push(flip(normals), "VEC3", 5126, 34962),
            TEXCOORD_0=push(uvs.astype(np.float32), "VEC2", 5126, 34962), COLOR_0=push(colors, "VEC4", 5126, 34962))))
    head = json.dumps(dict(asset=dict(version="2.0"), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name="m")], meshes=[dict(primitives=primitives)],
                           materials=materials, accessors=accessors, bufferViews=views, buffers=[dict(byteLength=len(blob))])).encode()
    head += b" " * (-len(head) % 4)
    with open(path, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(head) + len(blob)) + struct.pack("<I4s", len(head), b"JSON") + head + struct.pack("<I4s", len(blob), b"BIN\0") + blob)
