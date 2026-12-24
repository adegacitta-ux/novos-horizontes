#!/usr/bin/env python3
"""Desenha em 3D a ilha e o barco da tela de abertura, em assets/title. O céu, o mar e o movimento são do jogo.

Uso: python3 tools/art/render_title.py [island | boat]. Precisa dos pacotes bpy e pillow.
"""
import render_people as people
import render_scenery as scenery
from blender_kit import *
from mathutils import Matrix
from PIL import Image

TITLE = OUT.parent / "title"

# Direção da luz: o sol nasce atrás da ilha, à esquerda dela, e contorna tudo de dourado.
SUN_FROM = Vector((-.55, 1.0, .2))


def stage(width, height, eye, target, lens, samples):
    """Câmera em perspectiva rente ao mar, sol baixo à frente dela e sombra azulada do amanhecer."""
    reset(samples)
    scene = bpy.context.scene
    background = scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value = (.34, .43, .6, 1)
    background.inputs[1].default_value = .42
    for thing in list(scene.objects):
        if thing.type == "LIGHT":
            bpy.data.objects.remove(thing)
    for energy, color, source, angle in ((7.5, (1, .6, .3), SUN_FROM, .03), (.9, (1, .72, .5), Vector((-1, -.35, .5)), .4)):
        sun = bpy.data.lights.new("sun", "SUN")
        sun.energy, sun.color, sun.angle = energy, color, angle
        lamp = bpy.data.objects.new("sun", sun)
        lamp.rotation_euler = (-source).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(lamp)
    camera = scene.camera
    camera.data.type = "PERSP"
    camera.data.lens = lens
    camera.location = eye
    camera.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    camera.data.clip_end = 1000
    scene.render.resolution_x, scene.render.resolution_y = width, height


def sea_cut():
    """Recorta o que fica abaixo da água."""
    water = mesh([(-400, -400, 0), (400, -400, 0), (400, 400, 0), (-400, 400, 0)], [(0, 1, 2, 3)], material("#223038"))
    water.is_holdout = True


def shoot(name):
    """Grava só a figura: a base da imagem é a linha d'água."""
    TITLE.mkdir(exist_ok=True)
    path = TITLE / f"{name}.png"
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    picture = Image.open(path)
    picture.crop(picture.getchannel("A").point(lambda a: 255 * (a > 8)).getbbox()).save(path)


def ground(x, y):
    """Relevo da ilha: um pico de pedra à direita, morros de mata e praia baixa à esquerda."""
    edge = 1 - (x / 34) ** 2 - (y / 13) ** 2
    if edge <= -.3:
        return -1.5
    hills = 8.5 * math.exp(-((x - 9) / 6.5) ** 2 - ((y - 2) / 6) ** 2) + 4.6 * math.exp(-((x + 5) / 8) ** 2 - ((y - 3) / 6) ** 2) \
        + 3.4 * math.exp(-((x - 21) / 6) ** 2 - ((y - 1) / 6) ** 2)
    rough = noise.fractal(Vector((x * .22, y * .22, 3)), 1, 2, 5) * .8 + noise.noise(Vector((x * .8, y * .8, 7))) * .22
    peak = max(0, hills - 5) * (.55 + .9 * abs(noise.noise(Vector((x * .45, y * .45, 1)))))
    return min(1, max(-1, edge * 2.6)) * (.45 + hills + peak + rough * (.35 + hills * .16)) - .25


def island():
    stage(3000, 900, (0, -78, 2.6), (0, 0, 5.4), 38, 72)
    nx, ny = 420, 170
    points = [(-38 + 76 * i / nx, -15 + 30 * j / ny) for j in range(ny + 1) for i in range(nx + 1)]
    heights = [ground(x, y) for x, y in points]
    faces, sand, grass, stone = [], [], [], []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            face = (a, a + 1, a + nx + 2, a + nx + 1)
            z = heights[a]
            steep = max(heights[k] for k in face) - min(heights[k] for k in face)
            (sand if z < .42 else stone if steep > .34 or z > 9 else grass).append(face)
    solid = [(x, y, z) for (x, y), z in zip(points, heights)]
    for part, mat in ((sand, material("#a08c6b", .2, 2, bump=.3)), (grass, material("#4c5630", .4, 1.3, bump=.5)), (stone, material("#6f6a62", .4, 1.1, bump=.9))):
        mesh(solid, part, mat, smooth=mat is not None)
    rng = random.Random(12)
    models = []
    for index, build in enumerate((lambda: scenery.pine(3, "#33462f"), lambda: scenery.pine(8, "#2e4030", .36, 1.95), lambda: scenery.oak(5, "#4c5a30", 5000))):
        before = set(bpy.context.scene.objects)
        build()
        models.append([o for o in bpy.context.scene.objects if o not in before])
    placed = 0
    while placed < 620:
        x, y = rng.uniform(-30, 31), rng.uniform(-11, 8)
        z = ground(x, y)
        if z < .55 or z > 8.6 or abs(ground(x + .5, y) - z) > .75 or noise.noise(Vector((x * .16, y * .2, 20))) < -.16:
            continue
        placed += 1
        model = models[2 if z < 2.4 and rng.random() < .35 else rng.randrange(2)]
        move = Matrix.Translation((x, y, z - .08)) @ Matrix.Rotation(rng.uniform(0, math.tau), 4, "Z") @ Matrix.Scale(rng.uniform(.75, 1.25), 4)
        for part in model:
            copy = part.copy()
            copy.matrix_world = move
            bpy.context.scene.collection.objects.link(copy)
    for model in models:
        for part in model:
            part.hide_render = True
    for k in range(34):
        x = rng.uniform(-31, 31)
        y = -13 * math.sqrt(max(0, 1 - (x / 34) ** 2)) * rng.uniform(.86, 1.02)
        scenery.rock((x, y, .05), rng.uniform(.3, 1.0), (1, 1, rng.uniform(.6, 1.2)), k)
    sea_cut()
    shoot("island")


def boat():
    stage(1500, 1500, (-2.5, -5.4, 1.3), (.02, .1, .86), 60, 160)
    scenery.boat()
    crew = [
        (0, people.POSES["wipe"], (0, 1.0, .2), 90),
        (1, people.POSES["sit"], (-.12, .5, .16), 80),
        (2, people.POSES["sit_listen"], (.14, -.12, .14), 100),
        (3, people.POSES["sit"], (-.1, -.62, .16), 85),
    ]
    for look, pose, place, angle in crew:
        before = set(bpy.context.scene.objects)
        people.body(people.LOOKS[look], pose, False)
        bpy.context.view_layer.update()
        move = Matrix.Translation(place) @ Matrix.Rotation(math.radians(angle), 4, "Z") @ Matrix.Diagonal((.93, -.93, .93, 1))
        for thing in set(bpy.context.scene.objects) - before:
            thing.matrix_world = move @ thing.matrix_world
    sea_cut()
    shoot("boat")


if __name__ == "__main__":
    for name in sys.argv[1:] or ("island", "boat"):
        {"island": island, "boat": boat}[name]()
