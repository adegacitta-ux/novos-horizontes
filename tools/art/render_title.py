#!/usr/bin/env python3
"""Desenha em 3D a ilha, a serra ao longe, o barco e os galhos de outono da tela de abertura, em assets/title. O céu, o mar e o
movimento são do jogo.

Uso: python3 tools/art/render_title.py [island | range | boat | branch]. Precisa dos pacotes bpy e pillow.
"""
import render_people as people
import render_scenery as scenery
from blender_kit import *
from mathutils import Matrix
from PIL import Image

TITLE = OUT.parent / "title"

# Direção da luz: o sol se põe atrás da ilha, à esquerda dela, e contorna tudo de dourado.
SUN_FROM = Vector((-.55, 1.0, .2))


def stage(width, height, eye, target, lens, samples, fill=.9, air=.42):
    """Câmera em perspectiva rente ao mar, sol baixo à frente dela e sombra azulada do fim da tarde; fill clareia o lado visto."""
    reset(samples)
    scene = bpy.context.scene
    background = scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value = (.34, .43, .6, 1)
    background.inputs[1].default_value = air
    for thing in list(scene.objects):
        if thing.type == "LIGHT":
            bpy.data.objects.remove(thing)
    for energy, color, source, angle in ((7.5, (1, .6, .3), SUN_FROM, .03), (fill, (1, .72, .5), Vector((-1, -.35, .5)), .4)):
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


def ridged(x, y, seed, octaves=5):
    """Cristas de montanha: de 0 nos vales a 1 no alto."""
    total, size, weight = 0, 1, .5
    for k in range(octaves):
        total += weight * (1 - abs(noise.noise(Vector((x * size, y * size, seed + k * 7))))) ** 2
        size, weight = size * 2.1, weight * .5
    return total


def ground(x, y):
    """Relevo da ilha: a montanha de pedra à direita do meio, morros de mata em volta e praia baixa à esquerda."""
    edge = 1 - (x / 34) ** 2 - (y / 13) ** 2
    if edge <= -.3:
        return -1.5
    hills = 11 * math.exp(-((x - 8) / 6.2) ** 2 - ((y - 3) / 6) ** 2) + 6.4 * math.exp(-((x - 17.5) / 5) ** 2 - ((y - 3) / 6) ** 2) \
        + 5 * math.exp(-((x + 3.5) / 6) ** 2 - ((y - 3) / 6) ** 2) + 2.2 * math.exp(-((x + 15) / 7) ** 2 - ((y - 1) / 6) ** 2)
    crest = (ridged(x * .13, y * .13, 4) - .62) * hills * .85
    rough = noise.fractal(Vector((x * .3, y * .3, 3)), 1, 2, 5) * (.3 + hills * .07)
    return min(1, max(-1, edge * 2.6)) * (.45 + hills + crest + rough) - .25


def terrain(height, xs, ys, nx, ny, choose):
    """Malha de relevo; choose(z, inclinação, x, y) diz de que material é cada pedaço."""
    points = [(xs[0] + (xs[1] - xs[0]) * i / nx, ys[0] + (ys[1] - ys[0]) * j / ny) for j in range(ny + 1) for i in range(nx + 1)]
    solid = [Vector((x, y, height(x, y))) for x, y in points]
    parts = {}
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            face = (a, a + 1, a + nx + 2, a + nx + 1)
            slope = (solid[a + 1] - solid[a]).cross(solid[a + nx + 1] - solid[a]).normalized().z
            parts.setdefault(choose(solid[a].z, slope, *points[a]), []).append(face)
    for mat, faces in parts.items():
        mesh(solid, faces, mat, smooth=True)


def island():
    stage(3000, 1000, (0, -78, 2.6), (0, 0, 6.6), 38, 72, 4.2, .75)
    sand, grass = material("#a98f69", .2, 2, bump=.3), material("#5d5a2f", .4, 1.3, bump=.5)
    stone = material("#77695c", .45, .9, bump=1)
    terrain(ground, (-38, 38), (-15, 15), 520, 210, lambda z, slope, x, y: sand if z < .42 else stone if slope < .55 or z > 9.6 else grass)
    rng = random.Random(12)
    models = []
    # Mata de clima ameno no outono: copas largas, a maioria já dourada ou cor de ferrugem, e pinheiros escuros entre elas.
    for build in (
        lambda: scenery.oak(5, "#9a5a24", 5000), lambda: scenery.oak(9, "#b07a2a", 5000), lambda: scenery.oak(14, "#5f6430", 5000),
        lambda: scenery.oak(21, "#84401f", 5000), lambda: scenery.pine(3, "#34472f"), lambda: scenery.pine(8, "#2e4030", .36, 1.95),
    ):
        before = set(bpy.context.scene.objects)
        build()
        models.append([o for o in bpy.context.scene.objects if o not in before])
    placed = 0
    while placed < 2600:
        x, y = rng.uniform(-31, 31), rng.uniform(-11.5, 8)
        z = ground(x, y)
        if z < .55 or z > 9.4 or abs(ground(x + .4, y) - z) > .62 or noise.noise(Vector((x * .2, y * .25, 20))) < -.34 + max(0, z - 6) * .12:
            continue
        placed += 1
        # As cores andam em manchas, como na mata de verdade.
        patch = noise.noise(Vector((x * .16, y * .22, 40))) + rng.gauss(0, .2)
        model = models[rng.choice((4, 5)) if patch < -.22 or (z > 6.5 and rng.random() < .6) else 2 if patch < 0 else rng.choice((0, 1, 1, 3))]
        move = Matrix.Translation((x, y, z - .1)) @ Matrix.Rotation(rng.uniform(0, math.tau), 4, "Z") @ Matrix.Scale(rng.uniform(.6, 1.05), 4)
        for part in model:
            copy = part.copy()
            copy.matrix_world = move
            bpy.context.scene.collection.objects.link(copy)
    for model in models:
        for part in model:
            part.hide_render = True
    for k in range(18):
        x = rng.uniform(-31, 31)
        y = -13 * math.sqrt(max(0, 1 - (x / 34) ** 2)) * rng.uniform(.86, 1.02)
        scenery.rock((x, y, .05), rng.uniform(.3, 1.0), (1, 1, rng.uniform(.6, 1.2)), k)
    sea_cut()
    shoot("island")


def mountains():
    """Serra distante, atrás da ilha: a névoa da tarde come os pés dela."""
    stage(2400, 700, (0, -150, 2.6), (0, 0, 13), 33, 48)

    def height(x, y):
        side = max(0, 1 - (abs(x) / 66) ** 3) * max(0, 1 - (y / 26) ** 2)
        swell = .55 + .45 * math.sin(x * .085 + 1.2) + .28 * math.sin(x * .19 + .4)
        return side * (2 + 17 * swell * ridged(x * .05, y * .06, 9, 6)) - .6

    rock = material("#5b5866", .3, .3, bump=.6)
    terrain(height, (-70, 70), (-26, 26), 560, 200, lambda z, slope, x, y: rock)
    sea_cut()
    shoot("range")
    picture = Image.open(TITLE / "range.png")
    haze = Image.new("RGB", picture.size, (176, 122, 104))
    foot = Image.linear_gradient("L").resize(picture.size).point(lambda v: int(120 + 125 * (v / 255) ** 1.5))
    picture.paste(Image.composite(haze, picture.convert("RGB"), foot), (0, 0), picture.getchannel("A").point(lambda v: 255))
    picture.putalpha(Image.open(TITLE / "range.png").getchannel("A"))
    picture.save(TITLE / "range.png")


def leaf(base, way, face, long, tone, vertices, faces, tones):
    """Folha de cinco pontas, dobrada na nervura do meio."""
    side = way.cross(face).normalized()
    lift = side.cross(way).normalized()
    half = ((0, 0), (.16, .13), (.1, .4), (.34, .32), (.48, .52), (.72, .3), (.66, .18), (1, 0))
    first = len(vertices)
    for sign in (1, -1):
        for u, v in half:
            vertices.append(base + way * long * u + side * long * v * sign + lift * long * (abs(v) * .35 - .25 * u * u))
            tones.append(tone)
        ring = list(range(first, first + len(half)))
        faces.extend((ring[0], ring[k], ring[k + 1]) if sign > 0 else (ring[0], ring[k + 1], ring[k]) for k in range(1, len(half) - 1))
        first += len(half)


def branch():
    """Galho de outono pendurado do alto, à direita, que emoldura a cena; a luz da tarde atravessa as folhas."""
    stage(1800, 1100, (0, -9, 0), (-.35, 0, .1), 50, 128, 1.6)
    rng = random.Random(6)
    wood = scenery.bark("#3d2f25")
    vertices, faces, tones = [], [], []

    def grow(start, way, long, thick, level):
        points = [start]
        for _ in range(5):
            way = (way + Vector((rng.gauss(0, .16), rng.gauss(0, .12), rng.gauss(-.05, .12)))).normalized()
            points.append(points[-1] + way * long / 5)
        tube(points, [thick * (1 - .13 * k) for k in range(6)], wood, 8)
        if level:
            for k in range(1, 6):
                for sign in (1, -1):
                    if rng.random() < .62:
                        turn = (way + Vector((sign * way.z, rng.gauss(0, .3), -sign * way.x)) * rng.uniform(.5, 1) + Vector((0, 0, -.15))).normalized()
                        grow(points[k], turn, long * rng.uniform(.34, .55), thick * .42, level - 1)
        else:
            for k in range(1, 6):
                for _ in range(rng.choice((1, 1, 2))):
                    out = (way * .5 + Vector((rng.gauss(0, .6), rng.gauss(0, .5), rng.gauss(-.45, .4)))).normalized()
                    face = Vector((rng.gauss(0, .5), -1, rng.gauss(.2, .5))).normalized()
                    red = rng.random()
                    tone = (rng.uniform(.75, 1.25), rng.uniform(.62, 1.1) * (1.1 - .75 * red), .5 * (1 - .6 * red))
                    leaf(points[k], out, face, rng.uniform(.15, .26), tone, vertices, faces, tones)

    grow(Vector((2.9, 0, 1.75)), Vector((-1, 0, -.12)), 3.3, .07, 2)
    grow(Vector((2.9, .3, .9)), Vector((-.75, 0, -.5)), 1.7, .045, 2)
    leaves = material("#c98a3a", .2, 6, rough=.6, bump=.1, use_tone=True)
    nodes = leaves.node_tree
    shader = nodes.nodes["Principled BSDF"]
    glow, mix = nodes.nodes.new("ShaderNodeBsdfTranslucent"), nodes.nodes.new("ShaderNodeMixShader")
    nodes.links.new(shader.inputs["Base Color"].links[0].from_socket, glow.inputs[0])
    mix.inputs[0].default_value = .6
    output = next(n for n in nodes.nodes if n.type == "OUTPUT_MATERIAL")
    nodes.links.new(shader.outputs[0], mix.inputs[1])
    nodes.links.new(glow.outputs[0], mix.inputs[2])
    nodes.links.new(mix.outputs[0], output.inputs[0])
    mesh(vertices, faces, leaves, tones)
    shoot("branch")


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
    for name in sys.argv[1:] or ("island", "range", "boat", "branch"):
        {"island": island, "range": mountains, "boat": boat, "branch": branch}[name]()
