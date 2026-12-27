#!/usr/bin/env python3
"""Acrescenta aos modelos de mulher e à roupa de pele delas a forma "expecting", a barriga da gravidez.

Mexe só nos .glb prontos de assets/world3d/models, sem o corpo de base que people.py usa. Rode depois dele; repetir não muda nada.
Uso: python3 tools/art3d/belly.py. Precisa de numpy.
"""
import json
import struct
from pathlib import Path

import numpy as np

MODELS = Path(__file__).resolve().parents[2] / "assets" / "world3d" / "models"
HEIGHT = 1.75
SHAPE = "expecting"
SIZES = {5121: np.uint8, 5123: np.uint16, 5126: np.float32}


def bell(x, middle, low, high):
    return np.exp(-((x - middle) / np.where(x < middle, low, high)) ** 2)


def reach(points):
    """Quanto cada ponto vai para a frente, em metros: mais na altura do umbigo, nada nas costas."""
    x, y, z = points.T
    front = np.clip((z + .02) / .09, 0, 1)
    return .23 * bell(y / HEIGHT, .59, .075, .075) * np.exp(-(x / .165) ** 2) * front * front * (3 - 2 * front)


def add(path):
    data = path.read_bytes()
    size = struct.unpack("<I", data[12:16])[0]
    scene, blob = json.loads(data[20:20 + size]), bytearray(data[28 + size:])
    if any(SHAPE in m["extras"]["targetNames"] for m in scene["meshes"] if "extras" in m):
        return False

    def read(index):
        a = scene["accessors"][index]
        view = scene["bufferViews"][a["bufferView"]]
        width = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        start = view.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(bytes(blob), SIZES[a["componentType"]], a["count"] * width, start).reshape(-1, width), a.get("normalized", False)

    def push(values):
        values = np.asarray(values, np.float32)
        blob.extend(b"\0" * (-len(blob) % 4))
        scene["bufferViews"].append(dict(buffer=0, byteOffset=len(blob), byteLength=values.nbytes, target=34962))
        blob.extend(values.tobytes())
        scene["accessors"].append(dict(
            bufferView=len(scene["bufferViews"]) - 1, componentType=5126, count=len(values), type="VEC3",
            min=[float(v) for v in values.min(0)], max=[float(v) for v in values.max(0)]))
        return len(scene["accessors"]) - 1

    names = [scene["nodes"][i]["name"] for i in scene["skins"][0]["joints"]]
    trunk = np.array([n in ("hips", "chest", "thigh_r", "thigh_l") for n in names])
    for mesh in scene["meshes"]:
        if mesh["name"] != "wear":
            continue
        for part in mesh["primitives"]:
            at = part["attributes"]
            points, normals = (read(at[k])[0].astype(float) for k in ("POSITION", "NORMAL"))
            joints, (weights, is_whole) = read(at["JOINTS_0"])[0], read(at["WEIGHTS_0"])
            share = (weights / (255 if is_whole else 1) * trunk[joints]).sum(1)
            moves = np.zeros_like(points)
            moves[:, 2] = reach(points) * share
            # A luz acompanha a curva: a normal se inclina contra a subida da barriga.
            step = 1e-3
            slope = np.stack([(reach(points + step * axis) - reach(points - step * axis)) / (2 * step) for axis in np.eye(3)], 1) * share[:, None]
            bent = normals - slope * (normals[:, 2:] / (1 + slope[:, 2:]))
            bent /= np.linalg.norm(bent, axis=1, keepdims=True)
            part["targets"].append(dict(POSITION=push(moves), NORMAL=push(bent - normals)))
        mesh["extras"]["targetNames"].append(SHAPE)
        mesh["weights"].append(0)
    blob.extend(b"\0" * (-len(blob) % 4))
    scene["buffers"][0]["byteLength"] = len(blob)
    text = json.dumps(scene, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    path.write_bytes(struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(blob)) + struct.pack("<I4s", len(text), b"JSON") + text
                     + struct.pack("<I4s", len(blob), b"BIN\0") + blob)
    return True


if __name__ == "__main__":
    women = sorted(p for p in MODELS.glob("person_*.glb") if int(p.stem.split("_")[1]) % 2 == 1)
    for model in [*women, MODELS / "coat_woman.glb"]:
        print(model.name, "ganhou a barriga" if add(model) else "já tinha")
