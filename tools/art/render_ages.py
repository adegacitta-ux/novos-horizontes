#!/usr/bin/env python3
"""Desenha as crianças e os idosos: as mesmas pessoas de render_people.py, em outras idades.

Cada aparência de LOOKS ganha três folhas em assets/sprites: child_N (até 6 anos), kid_N (7 a 11) e elder_N. As de cabelo
grisalho são só de adultos e idosos. O corpo é
montado como o do adulto e depois deformado: na criança, cabeça maior e pernas mais curtas; no idoso, costas curvas,
cabelo branco e uma bengala na mão livre. A arrumação de cada grupo fica em data/sprites, e as cores de pele e de cabelo,
que o jogo usa para o filho puxar aos pais, em data/sprites/looks.json.
Uso: python3 tools/art/render_ages.py [pasta dos quadros]. Com a pasta, só refaz os quadros que faltam nela.
Precisa dos pacotes bpy, pillow e imagequant.
"""
import colorsys
import json
import os
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor

import imagequant
from PIL import Image

import render_people as people
from blender_kit import *
from mathutils import Matrix

DATA = people.LAYOUT.parent


def run(phase):
    """Corrida de criança: passada larga, joelho alto e braços soltos."""
    p = people.step(phase)
    swing = math.cos(math.tau * phase)
    feet = tuple((x * 1.35, y, z * 1.9 + .035 * abs(math.sin(math.tau * phase))) for x, y, z in p["feet"])
    hands = ((.04 - .2 * swing, .17, .62 + .07 * abs(swing)), (.04 + .2 * swing, -.17, .62 + .07 * abs(swing)))
    return p | dict(feet=feet, hands=hands, lean=.09, crouch=-.01 + .02 * math.cos(2 * math.tau * phase))


CHILD_POSES = {
    "run": {f"run_{i}": run(i / 8) for i in range(8)} | {
        # No alto do pulo, com os braços para cima.
        "jump": people.pose(hands=((.06, .2, 1.0), (.04, -.2, 1.02)), feet=((.05, .07, .13), (-.12, -.07, .17)), nod=-.15)},
    "adult": ("stand", "walk_", "drink_", "eat_", "look", "hips", "stretch", "wipe", "talk_", "warm", "sit"),
}


def child_poses():
    return {n: p for n, p in people.POSES.items() if n.startswith(CHILD_POSES["adult"])} | CHILD_POSES["run"]


def aged(name, p):
    """Pose do idoso: mais inclinada, com passos curtos e, se há uma mão livre, a bengala."""
    p = p | dict(lean=p["lean"] + (.03 if p.get("sit") else .05), nod=p["nod"] - .06)
    if not p.get("sit") and p["tool"] is None and p["load"] != "arms" and not name.startswith(("reach", "dip", "hips", "stretch", "talk_1", "warm")):
        phase = int(name[-1]) / 8 if name[-1].isdigit() and name.startswith(("walk", "haul", "shoulder")) else None
        if phase is None:
            tip = (.17, -.17, 0)
        else:
            p["feet"] = tuple((x * .78, y, z * .7) for x, y, z in p["feet"])
            # A bengala acompanha o pé direito.
            foot = p["feet"][0]
            tip = (foot[0] + .1, -.17, foot[2] * .8)
        p["hands"] = (p["hands"][0], (tip[0] * .55 + .06, -.16, .5 + tip[2] * .5))
        p["cane"] = tip
    return p


def white(color):
    """Cabelo de idoso: quase branco, com um resto da cor antiga."""
    r, g, b = (int(color[i:i + 2], 16) / 255 for i in (1, 3, 5))
    h, l, s = colorsys.rgb_to_hls(r, g, b)
    r, g, b = colorsys.hls_to_rgb(h, .66 + .16 * l, s * .22)
    return "#" + "".join(f"{round(v * 255):02x}" for v in (r, g, b))


def child(head, legs):
    """Cresce a cabeça a partir do pescoço e encurta as pernas."""
    def warp(q, back=False):
        x, y, z = q
        if z > .8 and math.hypot(x - .02, y) < .17:
            k = 1 + (head - 1) * min(1, (z - .8) / .06)
            x, y, z = .02 + (x - .02) * k, y * k, .83 + (z - .83) * k if z > .83 else z
        z = z * legs if z < people.HIP else z - people.HIP * (1 - legs)
        return Vector((x, y, z))
    return warp


def hunched(q, back=False):
    """Costas curvas: quanto mais alto, mais à frente e mais baixo. De costas, ir à frente é subir na tela: curva-se menos e baixa mais."""
    bow = max(0, q.z - people.HIP + .02)
    ahead, down = (.1, .24) if back else (.42, .11)
    return Vector((q.x + ahead * bow * bow, q.y, q.z - down * bow))


def is_gray(look):
    r, g, b = (int(look["hair"][i:i + 2], 16) / 255 for i in (1, 3, 5))
    return max(r, g, b) - min(r, g, b) < .06 and r > .45


def looks(stage):
    return [n for n, look in enumerate(people.LOOKS) if stage == "elder" or not is_gray(look)]


CHILD_AWAY = ("beard", "hat", "vest", "wide")
STAGES = {
    # Escala do corpo, deformação, poses e aparência.
    "child": (.6, child(1.5, .88), child_poses(), lambda look: {k: v for k, v in look.items() if k not in CHILD_AWAY} | dict(wide=1.18)),
    "kid": (.77, child(1.2, .95), child_poses(), lambda look: {k: v for k, v in look.items() if k not in CHILD_AWAY}),
    "elder": (.97, hunched, {n: aged(n, p) for n, p in people.POSES.items()}, lambda look: look | dict(hair=white(look["hair"]), wide=look.get("wide", 1) * .96)),
}

SIZES = {"child": (52, 60, 22, 50), "kid": (52, 60, 22, 50), "elder": (people.W, people.H, people.AX, people.AY)}


def frames(stage):
    for coat in (False, True):
        for back in (False, True):
            for name, p in STAGES[stage][2].items():
                if not (back and p.get("sit")):
                    yield f"{'coat_' if coat else ''}{'back_' if back else ''}{name}", p, coat, back


def build(stage, look, p, coat, back):
    scale, warp, _, change = STAGES[stage]
    people.body(change(look), p, coat)
    if "cane" in p:
        wood, hand, tip = material("#5a4431", .3, 10), Vector(p["hands"][1]), Vector(p["cane"])
        tube([tip, hand, hand + (hand - tip).normalized() * .035], .012, wood, 8)
        tube([hand + Vector((-.045, 0, .035)), hand + Vector((.04, 0, .042))], .015, wood, 8)
    bpy.context.view_layer.update()
    for thing in bpy.context.scene.objects:
        if thing.type != "MESH":
            continue
        place = thing.matrix_world.copy()
        thing.parent, thing.matrix_world = None, Matrix.Identity(4)
        for v in thing.data.vertices:
            v.co = warp(place @ v.co, back) * scale


def draw(stage, number, folder):
    for name, p, coat, back in frames(stage):
        shot = Path(folder) / f"{stage}_{number}_{name}.png"
        if shot.exists():
            continue
        reset(24)
        # Tirar o ruído sem os passos extras fica igual neste tamanho e leva menos da metade do tempo.
        bpy.context.scene.cycles.denoising_quality, bpy.context.scene.cycles.denoising_prefilter = "BALANCED", "NONE"
        bpy.context.scene.render.threads_mode = "FIXED"
        bpy.context.scene.render.threads = 1
        build(stage, people.LOOKS[number], p, coat, back)
        people.turn_all(people.BACK if back else people.FRONT)
        render(shot, *SIZES[stage])


def pack(stage, folder):
    """Como em render_people.py: a mesma arrumação para todas as folhas do grupo, só que em 256 cores, para ocupar menos."""
    everyone, names, crops = looks(stage), [name for name, *_ in frames(stage)], {}
    for name in names:
        boxes = [Image.open(folder / f"{stage}_{n}_{name}.png").getchannel("A").point(lambda a: 255 * (a > 5)).getbbox() for n in everyone]
        crops[name] = (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
    layout, x, y, shelf, gap = {}, people.GAP, people.GAP, 0, people.GAP
    for name in sorted(names, key=lambda n: crops[n][1] - crops[n][3]):
        left, top, right, bottom = crops[name]
        if x + right - left + gap > people.SHEET_WIDTH:
            x, y, shelf = gap, y + shelf + gap, 0
        layout[name] = [x, y, right - left, bottom - top, SIZES[stage][2] * SCALE - left, SIZES[stage][3] * SCALE - top]
        x, shelf = x + right - left + gap, max(shelf, bottom - top)
    scale, warp, *_ = STAGES[stage]
    for name, p, _, back in frames(stage):
        if (point := people.grip(p)) is not None:
            layout[name] += [round(v * SCALE, 1) for v in people.project(warp(point, back) * scale, back)]
    for number in everyone:
        sheet = Image.new("RGBA", (people.SHEET_WIDTH, y + shelf + gap))
        for name in names:
            sheet.paste(Image.open(folder / f"{stage}_{number}_{name}.png").crop(crops[name]), tuple(layout[name][:2]))
        imagequant.quantize_pil_image(sheet, dithering_level=.6, max_colors=256).save(OUT / f"{stage}_{number}.png")
    (DATA / f"{stage}.json").write_text("{\n" + ",\n".join(f"  {json.dumps(n)}: {json.dumps(layout[n])}" for n in names) + "\n}\n")


def write_looks():
    colors = [dict(skin=look["skin"], hair=look["hair"], isGray=is_gray(look)) for look in people.LOOKS]
    (DATA / "looks.json").write_text("[\n" + ",\n".join(f"  {json.dumps(look)}" for look in colors) + "\n]\n")


if __name__ == "__main__":
    if sys.argv[1:2] == ["--draw"]:
        draw(sys.argv[2], int(sys.argv[3]), sys.argv[4])
        sys.exit()
    with tempfile.TemporaryDirectory() as temporary:
        frames_folder = Path(sys.argv[1] if len(sys.argv) > 1 else temporary)
        frames_folder.mkdir(parents=True, exist_ok=True)
        jobs = [(stage, n) for stage in STAGES for n in looks(stage)]
        with ThreadPoolExecutor(os.cpu_count()) as pool:
            list(pool.map(lambda job: subprocess.run(
                [sys.executable, __file__, "--draw", job[0], str(job[1]), str(frames_folder)], check=True, stdout=subprocess.DEVNULL), jobs))
        for group in STAGES:
            pack(group, frames_folder)
        write_looks()
