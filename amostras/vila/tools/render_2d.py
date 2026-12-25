#!/usr/bin/env python3
"""Desenha a vila para a amostra A: cada modelo vira uma imagem isométrica, com a sombra à parte, em uma folha só.

Uso: python3 tools/render_2d.py. Precisa dos pacotes bpy e pillow. Grava sprites/atlas.png, sprites/shadows.png e data/village_2d.json.
"""
import json
import math
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import models

ROOT = Path(__file__).resolve().parents[1]
SCALE = 40  # pixels por metro
PEOPLE = 2.5  # as pessoas têm mais pixels, para aguentar a câmera de perto
SUN = np.array([-.883 * math.cos(math.radians(36)), -.469 * math.cos(math.radians(36)), -math.sin(math.radians(36))])
TINT = {"leaves_a": (.60, .56, .60), "leaves_b": (.62, .56, .62), "leaves_bush": (.66, .60, .62), "needles": (.78, .74, .80), "grass_a": (.52, .49, .50), "grass_b": (.50, .46, .44),
        "flowers": (.58, .54, .55), "crop": (.62, .58, .6), "wood": (1.35, 1.28, 1.2), "planks": (1.45, 1.36, 1.26), "thatch": (.88, .86, .86), "bark": (1.15, 1.12, 1.08),
        "iron": (.09, .09, .095), "glass": (.05, .06, .07), "glass_lit": (.10, .075, .05), "pool": (.04, .06, .065), "stone_raw": (2.1, 2.2, 2.3)}
SOURCE = {"iron": "plain", "glass": "plain", "glass_lit": "plain", "pool": "plain", "cloth": "plain", "stone_raw": "bark"}
CUTOUT = ("leaves_a", "leaves_b", "leaves_bush", "needles", "crop", "grass_a", "grass_b", "flowers")
GRID = [45, 135, 225, 315]
LOOSE = ("oak", "birch", "pine", "bush", "rocks", "grass", "flowers", "crop")


def snap(degrees, options):
    return min(options, key=lambda o: abs((degrees - o + 180) % 360 - 180))


def arrange():
    """Leva a vila para a grade: casas em quatro direções, com o quintal girando junto."""
    village = json.loads((ROOT / "data" / "village.json").read_text())
    houses = [i for i in village["items"] if i["m"] in ("house_large", "house_medium", "cabin", "hall", "scaffold")]
    trail = np.concatenate([np.array(p) for p in village["paths"]])
    out = []
    for item in village["items"]:
        u, v, degrees, kind = item["u"], item["v"], math.degrees(item["yaw"]), item["m"]
        if kind == "dock" or not (-75 < u < 80 and -60 < v < 118):
            if kind != "dock":
                continue
        if item["home"] >= 0 and item not in houses:
            house = houses[item["home"]]
            turn = snap(math.degrees(house["yaw"]), GRID) - math.degrees(house["yaw"])
            c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
            du, dv = u - house["u"], v - house["v"]
            u, v, degrees = house["u"] + du * c - dv * s, house["v"] + du * s + dv * c, degrees + turn
            if np.hypot(trail[:, 0] - u, trail[:, 1] - v).min() < 2.4:
                continue
        if kind.startswith("person"):
            degrees = snap(degrees, range(0, 360, 45))
        elif kind.startswith(LOOSE):
            degrees = 0 if u * 7 % 2 < 1 else 135
        else:
            degrees = snap(degrees, GRID) if kind != "dock" else 25
        out.append([f"{kind}@{degrees}", round(u, 2), round(v, 2), item["s"], item["t"]])
    names = {o[0] for o in out} | {f"{k}@0" for k in ("grass_a", "grass_b", "flowers", "crop")}
    names |= {f"person_{n}_{p}@{d}" for n in range(6) for p in (0, 1, 2) for d in range(0, 360, 45)}
    return out, sorted(names)


def blender_material(name):
    import bpy
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    shader, out = t.nodes["Principled BSDF"], t.nodes["Material Output"]
    picture = t.nodes.new("ShaderNodeTexImage")
    picture.image = bpy.data.images.load(str(ROOT / "textures" / f"{SOURCE.get(name, name)}.png"), check_existing=True)
    tone, first, second = t.nodes.new("ShaderNodeVertexColor"), t.nodes.new("ShaderNodeMix"), t.nodes.new("ShaderNodeMix")
    tone.layer_name = "tone"
    for mix in (first, second):
        mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
        mix.inputs["Factor"].default_value = 1
    t.links.new(picture.outputs[0], first.inputs[6])
    t.links.new(tone.outputs[0], first.inputs[7])
    t.links.new(first.outputs[2], second.inputs[6])
    # Na folha, parte da luz atravessa e se perde; o ganho devolve o tom visto no 3D.
    second.inputs[7].default_value = (*(v * (1.75 if name in CUTOUT else 1.12) for v in TINT.get(name, (1, 1, 1))), 1)
    t.links.new(second.outputs[2], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = .9
    shader.inputs["Specular IOR Level"].default_value = .15
    if name in CUTOUT:
        glow, blend, clear, cut = (t.nodes.new(k) for k in ("ShaderNodeBsdfTranslucent", "ShaderNodeMixShader", "ShaderNodeBsdfTransparent", "ShaderNodeMixShader"))
        t.links.new(second.outputs[2], glow.inputs[0])
        blend.inputs[0].default_value = .3
        t.links.new(shader.outputs[0], blend.inputs[1])
        t.links.new(glow.outputs[0], blend.inputs[2])
        t.links.new(picture.outputs[1], cut.inputs[0])
        t.links.new(clear.outputs[0], cut.inputs[1])
        t.links.new(blend.outputs[0], cut.inputs[2])
        t.links.new(cut.outputs[0], out.inputs[0])
    else:
        relief = bpy.data.images.load(str(ROOT / "textures" / f"{SOURCE.get(name, name)}_n.png"), check_existing=True)
        relief.colorspace_settings.name = "Non-Color"
        bump, normal = t.nodes.new("ShaderNodeTexImage"), t.nodes.new("ShaderNodeNormalMap")
        bump.image = relief
        t.links.new(bump.outputs[0], normal.inputs[1])
        t.links.new(normal.outputs[0], shader.inputs["Normal"])
        if name == "glass_lit":
            shader.inputs["Emission Color"].default_value = (.55, .28, .08, 1)
            shader.inputs["Emission Strength"].default_value = 1.2
    return m


def draw(names, folder):
    import bpy
    from mathutils import Vector
    # As pessoas são montadas no Blender e limpam a cena; por isso todos os modelos vêm antes.
    built = {kind: models.MODELS[kind]().merged() for kind in {n.split("@")[0] for n in names}}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.render.threads_mode, scene.render.threads = "FIXED", 1
    scene.cycles.use_denoising, scene.cycles.max_bounces, scene.cycles.transparent_max_bounces = True, 3, 24
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("w")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.62, .68, .74, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .62
    light = bpy.data.lights.new("sun", "SUN")
    light.energy, light.angle, light.color = 6.2, .02, (1, .84, .62)
    lamp = bpy.data.objects.new("sun", light)
    lamp.rotation_euler = Vector(SUN).to_track_quat("-Z", "Y").to_euler()
    lens = bpy.data.cameras.new("c")
    lens.type = "ORTHO"
    camera = bpy.data.objects.new("c", lens)
    camera.rotation_euler = (math.radians(60), 0, 0)
    scene.camera = camera
    bpy.ops.mesh.primitive_plane_add(size=120)
    floor = bpy.context.object
    floor.is_shadow_catcher = True
    for thing in (lamp, camera):
        scene.collection.objects.link(thing)
    info = {}
    for name in names:
        kind, degrees = name.split("@")
        a = math.radians(int(degrees))
        turn = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1.]])
        things, clouds = [], []
        for material, (points, faces, uvs, tones, normals) in built[kind].items():
            points, normals = points @ turn.T, normals @ turn.T
            data = bpy.data.meshes.new("m")
            data.from_pydata(points.tolist(), [], faces.tolist())
            data.uv_layers.new().data.foreach_set("uv", np.stack([uvs[:, 0], 1 - uvs[:, 1]], 1)[faces.ravel()].astype(np.float32).ravel())
            data.color_attributes.new("tone", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.concatenate([tones, np.ones((len(tones), 1))], 1).astype(np.float32).ravel())
            data.polygons.foreach_set("use_smooth", [True] * len(data.polygons))
            data.normals_split_custom_set_from_vertices((normals / np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)).tolist())
            data.materials.append(blender_material(material))
            thing = bpy.data.objects.new("m", data)
            scene.collection.objects.link(thing)
            things.append(thing)
            clouds.append(points)
        cloud = np.concatenate(clouds)
        cast = cloud + SUN * (np.maximum(cloud[:, 2:], 0) / -SUN[2])
        dense = SCALE * (PEOPLE if kind.startswith("person") else 1)
        flat = lambda p: np.stack([p[:, 0], p[:, 1] * .5 + p[:, 2] * math.cos(math.radians(30))], 1) * dense
        entry = {}
        for shadow, spots, samples in ((False, flat(cloud), 40), (True, np.concatenate([flat(cast), flat(cloud * [1, 1, 0])]), 24)):
            if kind.startswith(("grass", "flowers", "crop")) and shadow:
                continue
            low, high = np.floor(spots.min(0)) - 4, np.ceil(spots.max(0)) + 4
            wide, tall = (high - low).astype(int)
            middle = (low + high) / 2 / dense
            camera.location = Vector((middle[0], 0, 0)) + Vector((0, .5, math.cos(math.radians(30)))) * middle[1] + Vector((0, -math.cos(math.radians(30)), .5)) * 60
            lens.ortho_scale = max(wide, tall) / dense
            scene.render.resolution_x, scene.render.resolution_y = int(wide), int(tall)
            scene.cycles.samples = samples
            floor.hide_render = not shadow
            for thing in things:
                thing.visible_camera = not shadow
            scene.render.filepath = f"{folder}/{name}{'~' if shadow else ''}.png"
            # O que já foi desenhado fica em build/2d; apague a imagem para refazer.
            if not Path(scene.render.filepath).exists():
                bpy.ops.render.render(write_still=True)
            # Do ponto do chão até o canto de cima da imagem.
            entry["shadow" if shadow else "body"] = [int(low[0]), int(-high[1]), int(wide), int(tall)]
        info[name] = entry
        for thing in things:
            bpy.data.meshes.remove(thing.data)
    Path(folder, f"info_{names[0]}.json").write_text(json.dumps(info))


def pack(pictures, width):
    """Encaixa as imagens em prateleiras, das mais altas para as mais baixas."""
    x = y = row = 0
    places = {}
    for name, image in sorted(pictures.items(), key=lambda p: -p[1].height):
        if x + image.width + 4 > width:
            x, y, row = 0, y + row + 4, 0
        places[name] = (x, y)
        x += image.width + 4
        row = max(row, image.height)
    sheet = Image.new("RGBA", (width, (y + row + 3) // 4 * 4))
    for name, image in pictures.items():
        sheet.paste(image, places[name])
    return sheet, places


def main():
    items, names = arrange()
    folder = ROOT / "build" / "2d"
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob("info_*.json"):
        old.unlink()
    # As maiores primeiro, repartidas entre quatro processos.
    names.sort(key=lambda n: n.startswith("person"))
    jobs = [subprocess.Popen([sys.executable, __file__, "--draw", str(folder), *names[k::4]], stdout=subprocess.DEVNULL) for k in range(4)]
    if any(job.wait() for job in jobs):
        raise SystemExit("Falha ao desenhar.")
    info = {}
    for part in Path(folder).glob("info_*.json"):
        info |= json.loads(part.read_text())
    (ROOT / "sprites").mkdir(exist_ok=True)
    frames = {n: {} for n in info}
    for layer, mark, file, width in (("body", "", "atlas", 4096), ("shadow", "~", "shadows", 4096)):
        pictures = {n: Image.open(Path(folder, f"{n}{mark}.png")).convert("RGBA") for n, e in info.items() if layer in e}
        if mark:
            # Tira o véu de luz ambiente que chega até a beira da imagem.
            for n, image in pictures.items():
                image.putalpha(image.getchannel("A").point(lambda a: max(0, a - 26) * 255 // 229))
        sheet, places = pack(pictures, width)
        sheet.save(ROOT / "sprites" / f"{file}.png")
        print(file, sheet.size, len(pictures), "imagens")
        for n, (x, y) in places.items():
            ox, oy, w, h = info[n][layer]
            frames[n][layer] = [x, y, w, h, ox, oy]
    (ROOT / "data" / "village_2d.json").write_text(json.dumps(dict(scale=SCALE, people=PEOPLE, items=items, frames=frames)))


if __name__ == "__main__":
    if sys.argv[1:2] == ["--draw"]:
        draw(sys.argv[3:], sys.argv[2])
    else:
        main()
