#!/usr/bin/env python3
"""Monta as folhas das pessoas, assets/sprites/{people,elder,kid,child,expecting}_N.webp, a partir dos modelos em 3D.

O Godot posa e fotografa os modelos de assets/world3d (render_sheets.gd), na vista e na luz dos outros desenhos; aqui cada
quadro é aparado e arrumado do mesmo jeito em todas as folhas do grupo. data/sprites/GRUPO.json diz onde está cada um. Quem anda tem
STEPS quadros por passo. As posturas são as de render_people.py, gravadas em data/world3d/poses.json.
Uso: GODOT=/caminho/do/godot python3 tools/art/render_sheets.py [grupo...]. Precisa de pillow, numpy e, sem monitor, de xvfb-run.
Depois, importe com `godot --headless --import`.
"""
import json
import os
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT, DATA = ROOT / "assets" / "sprites", ROOT / "data" / "sprites"
SCALE, SHARP = 4, 2  # pontos da folha por pixel do jogo, e da foto por ponto da folha
SIDE, ANCHOR, GRID = 96, (44, 74), 5
STEPS, SHEET_WIDTH, GAP = 12, 2048, 6
WALKS = {"walk": "", "carry": "arms", "haul": "side", "shoulder": "shoulder"}
GROUPS = ("people", "elder", "kid", "child", "expecting")
HOLDS = {"side": 0, "arms": 1, "shoulder": 2}


def frames(group):
    poses = json.loads((ROOT / "data" / "world3d" / "poses.json").read_text())
    young = group in ("kid", "child")
    # Varrer é só dos modelos em 3D: nas folhas, a vassoura vem de held.png.
    poses = {n: p for n, p in poses.items() if not n.startswith("sweep_")}
    names = {n: p.get("load") or "" for n, p in poses.items() if n.rsplit("_", 1)[0] not in WALKS or n.endswith("_stand")}
    if not young:
        names.pop("jump")
    else:
        # Criança não trabalha a terra, não caça nem costura.
        names = {n: load for n, load in names.items() if not n.startswith(("hoe_", "stalk_", "creep_", "knife_", "dress_", "scrape_", "sew_"))}
    if group != "expecting":
        names.pop("cradle")
    else:
        # Quem espera um filho não caça.
        names = {n: load for n, load in names.items() if not n.startswith(("stalk_", "creep_", "knife_", "spear_", "dress_"))}
    for walk, load in (WALKS | ({"run": ""} if young else {})).items():
        names |= {f"{walk}_{i}": load for i in range(STEPS)}
    return [dict(name=f"{'coat_' if coat else ''}{'back_' if back else ''}{n}", pose=n, coat=coat, back=back, load=load)
            for coat in (False, True) for back in (False, True) for n, load in names.items() if not (back and n.startswith("sit"))]


def looks(group):
    colors = json.loads((DATA / "looks.json").read_text())
    if group == "expecting":
        return list(range(1, len(colors), 2))
    return [n for n, look in enumerate(colors) if group in ("people", "elder") or not look["isGray"]]


def photograph(folder, sheets):
    """Um Godot por núcleo, cada um com a sua parte das folhas."""
    count = min(os.cpu_count(), len(sheets))
    base = dict(folder=str(folder), side=SIDE, grid=GRID, scale=SCALE * SHARP, anchor=ANCHOR, steps=STEPS, frames={g: frames(g) for g in GROUPS})
    screen = [] if os.environ.get("DISPLAY") else ["xvfb-run", "-a", "-s", "-screen 0 640x480x24"]

    def run(part):
        order = folder / f"order_{part}.json"
        order.write_text(json.dumps(base | dict(name=str(part), sheets=[dict(group=g, look=n) for g, n in sheets[part::count]])))
        subprocess.run([*screen, os.environ.get("GODOT", "godot"), "--rendering-driver", "opengl3", "--audio-driver", "Dummy", "--path", str(ROOT),
                        "-s", "tools/art/render_sheets.gd", "--", str(order)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    with ThreadPoolExecutor(count) as pool:
        list(pool.map(run, range(count)))
    grips = {}
    for part in range(count):
        grips |= json.loads((folder / f"grips_{part}.json").read_text())
    return grips


def shots(folder, group, look):
    """Os quadros de uma folha, já no tamanho dela. A foto vem com a cor multiplicada pela transparência."""
    size, result = SIDE * SCALE, []
    for page in range(-(-len(frames(group)) // GRID ** 2)):
        pixels = np.asarray(Image.open(folder / f"{group}_{look}_{page}.png").convert("RGBA")).astype(np.uint16)
        alpha = pixels[..., 3:]
        color = np.minimum(pixels[..., :3] * 255 // np.maximum(alpha, 1), 255)
        # Ao encolher, o Pillow já pesa cada ponto pela transparência.
        photo = Image.fromarray(np.concatenate([color, alpha], 2).astype(np.uint8), "RGBA").resize((size * GRID,) * 2, Image.BOX)
        result += [photo.crop((x * size, y * size, (x + 1) * size, (y + 1) * size)) for y in range(GRID) for x in range(GRID)]
    return result[:len(frames(group))]


def pack(folder, group, grips):
    order = frames(group)
    images = {n: shots(folder, group, n) for n in looks(group)}
    layout, x, y, shelf, crops = {}, GAP, GAP, 0, []
    for i in range(len(order)):
        boxes = [images[n][i].getchannel("A").point(lambda a: 255 * (a > 5)).getbbox() for n in images]
        crops.append((min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes)))
    for i in sorted(range(len(order)), key=lambda i: crops[i][1] - crops[i][3]):
        left, top, right, bottom = crops[i]
        if x + right - left + GAP > SHEET_WIDTH:
            x, y, shelf = GAP, y + shelf + GAP, 0
        # Lugar na folha, tamanho e o ponto do chão dentro do quadro; quem leva algo tem também o ponto em que segura.
        box = [x, y, right - left, bottom - top, ANCHOR[0] * SCALE - left, ANCHOR[1] * SCALE - top]
        if order[i]["load"]:
            hold = np.mean([grips[f"{group}_{n}"][i][HOLDS[order[i]["load"]]] for n in images], 0)
            box += [round(float(v) * SCALE, 1) for v in hold]
        layout[i] = box
        x, shelf = x + right - left + GAP, max(shelf, bottom - top)
    for n, pictures in images.items():
        sheet = Image.new("RGBA", (SHEET_WIDTH, -(-(y + shelf + GAP) // 4) * 4))
        for i, picture in enumerate(pictures):
            sheet.paste(picture.crop(crops[i]), tuple(layout[i][:2]))
        sheet.save(OUT / f"{group}_{n}.webp", quality=92, alpha_quality=100, method=5)
    (DATA / f"{group}.json").write_text("{\n" + ",\n".join(f"  {json.dumps(order[i]['name'])}: {json.dumps(layout[i])}" for i in range(len(order))) + "\n}\n")
    print(group, sheet.size, len(order), "quadros")


if __name__ == "__main__":
    groups = sys.argv[1:] or GROUPS
    with tempfile.TemporaryDirectory() as temporary:
        folder = Path(os.environ.get("SHEETS", temporary))
        folder.mkdir(parents=True, exist_ok=True)
        grips = photograph(folder, [(g, n) for g in groups for n in looks(g)])
        for group in groups:
            pack(folder, group, grips)
