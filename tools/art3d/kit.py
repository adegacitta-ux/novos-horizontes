"""Montagem de malhas com numpy, gravadas em GLB para o mundo em 3D.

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


def whole_weights(weights):
    """Pesos em um byte cada, somando sempre o todo."""
    small = np.round(weights * 255).astype(int)
    small[np.arange(len(small)), small.argmax(1)] += 255 - small.sum(1)
    return small.astype(np.uint8)


def write_glb(model, path):
    """Grava o modelo em glTF binário, com y para cima."""
    write_primitives({name: dict(points=points, faces=faces, uvs=uvs, normals=normals, colors=np.concatenate([np.clip(tones, 0, 1.6) / 1.6, np.ones((len(tones), 1))], 1))
                      for name, (points, faces, uvs, tones, normals) in model.merged().items()}, path)


def write_primitives(parts, path, joints=None, shapes=()):
    """
    Uma superfície por material: pontos, normais, uvs, cores e, se houver, extra (segunda posição na textura), bones com weights e targets,
    que dizem quanto cada ponto anda em cada uma das formas que shapes dá para a malha. parts pode ser também um dicionário de malhas, cada uma com as suas partes.
    joints dá o nome e o lugar de cada osso; todos ficam soltos, sem hierarquia, porque o jogo calcula o lugar de cada um.
    """
    blob, views, accessors, materials, meshes = bytearray(), [], [], [], []
    groups = parts if all("points" not in part for part in parts.values()) else {"m": parts}

    def push(data, kind, component, target=None, bounds=False, normalized=False):
        views.append(dict(buffer=0, byteOffset=len(blob), byteLength=data.nbytes) | (dict(target=target) if target else {}))
        entry = dict(bufferView=len(views) - 1, componentType=component, count=len(data), type=kind)
        if normalized:
            entry["normalized"] = True
        if bounds:
            entry |= dict(min=data.min(0).tolist(), max=data.max(0).tolist())
        accessors.append(entry)
        blob.extend(data.tobytes())
        blob.extend(b"\0" * (-len(blob) % 4))
        return len(accessors) - 1

    small = lambda a, kind: np.round(np.clip(a, 0, 1) * np.iinfo(kind).max).astype(kind)
    flip = lambda a: np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1).astype(np.float32)
    for group, parts in groups.items():
        primitives = []
        for name, part in parts.items():
            materials.append(dict(name=name, doubleSided=True))
            normals = part["normals"] / np.maximum(np.linalg.norm(part["normals"], axis=1, keepdims=True), 1e-9)
            attributes = dict(POSITION=push(flip(part["points"]), "VEC3", 5126, 34962, True), NORMAL=push(flip(normals), "VEC3", 5126, 34962),
                              TEXCOORD_0=push(part["uvs"].astype(np.float32), "VEC2", 5126, 34962), COLOR_0=push(small(part["colors"], np.uint8), "VEC4", 5121, 34962, normalized=True))
            if "extra" in part:
                attributes["TEXCOORD_1"] = push(small(part["extra"], np.uint16), "VEC2", 5123, 34962, normalized=True)
            if "bones" in part:
                attributes["JOINTS_0"] = push(part["bones"].astype(np.uint8), "VEC4", 5121, 34962)
                attributes["WEIGHTS_0"] = push(whole_weights(part["weights"]), "VEC4", 5121, 34962, normalized=True)
            entry = dict(material=len(materials) - 1, indices=push(part["faces"].astype(np.uint32).reshape(-1, 1), "SCALAR", 5125, 34963), attributes=attributes)
            if "targets" in part:
                entry["targets"] = [dict(POSITION=push(flip(move), "VEC3", 5126, 34962, True)) for move in part["targets"]]
            primitives.append(entry)
        meshes.append(dict(primitives=primitives, name=group) | (dict(weights=[0] * len(shapes[group]), extras=dict(targetNames=list(shapes[group]))) if "targets" in part else {}))
    scene = dict(asset=dict(version="2.0"), scene=0, scenes=[dict(nodes=list(range(len(groups))))], nodes=[dict(mesh=k, name=name) for k, name in enumerate(groups)], materials=materials, meshes=meshes)
    if joints:
        places = flip(np.array([place for _, place in joints], float))
        inverse = np.tile(np.eye(4, dtype=np.float32), (len(joints), 1, 1))
        inverse[:, 3, :3] = -places
        for node in scene["nodes"]:
            node["skin"] = 0
        scene["nodes"] += [dict(name=name, translation=place.tolist()) for (name, _), place in zip(joints, places)]
        scene["scenes"][0]["nodes"] = list(range(len(scene["nodes"])))
        scene["skins"] = [dict(joints=list(range(len(groups), len(scene["nodes"]))), inverseBindMatrices=push(inverse.reshape(-1, 16), "MAT4", 5126))]
    head = json.dumps(scene | dict(accessors=accessors, bufferViews=views, buffers=[dict(byteLength=len(blob))])).encode()
    head += b" " * (-len(head) % 4)
    with open(path, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(head) + len(blob)) + struct.pack("<I4s", len(head), b"JSON") + head + struct.pack("<I4s", len(blob), b"BIN\0") + blob)
