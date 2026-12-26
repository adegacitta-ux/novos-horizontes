#!/usr/bin/env python3
"""Desenha em 3D as cenas da história que abre o jogo, em assets/opening: o cais, o papel, o barco em mar aberto e a tempestade.
O céu, o mar, a chuva, a luz e o movimento são do jogo.

Uso: python3 tools/art/render_opening.py [quay | paper | sail | storm] [parte da resolução]. Precisa dos pacotes bpy e pillow.
"""
import crew
import render_scenery as scenery
from blender_kit import *
from PIL import Image, ImageDraw, ImageFont
from render_people import POSES, SHOULDER, SIT, pose

OPENING = OUT.parent / "opening"
FONT = OUT.parent / "fonts" / "cinzel_600.woff2"

# O barco das cenas leva doze pessoas; o casco é o mesmo do jogo, na medida de gente.
BOAT = 2.9
SIZE = 1.0
ROLL = 95
MAST = .28


def stage(width, height, eye, target, lens, samples, sky, lights):
    """Câmera em perspectiva, com o ar da cena e as luzes dela: (força, cor, de onde vem, suavidade)."""
    reset(samples)
    scene = bpy.context.scene
    background = scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value = (*sky[0], 1)
    background.inputs[1].default_value = sky[1]
    for thing in list(scene.objects):
        if thing.type == "LIGHT":
            bpy.data.objects.remove(thing)
    for energy, color, source, angle in lights:
        sun = bpy.data.lights.new("sun", "SUN")
        sun.energy, sun.color, sun.angle = energy, color, angle
        lamp = bpy.data.objects.new("sun", sun)
        lamp.rotation_euler = (-Vector(source)).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(lamp)
    camera = scene.camera
    camera.data.type = "PERSP"
    camera.data.lens = lens
    camera.data.clip_end = 1000
    camera.location = eye
    camera.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = round(width * SIZE), round(height * SIZE)


def glow(place, energy, color, radius=.06):
    light = bpy.data.lights.new("glow", "POINT")
    light.energy, light.color, light.shadow_soft_size = energy, color, radius
    lamp = bpy.data.objects.new("glow", light)
    lamp.location = place
    bpy.context.scene.collection.objects.link(lamp)


def shining(color, strength):
    m = bpy.data.materials.new("shining")
    m.use_nodes = True
    shader = m.node_tree.nodes["Principled BSDF"]
    shader.inputs["Emission Color"].default_value = (*color, 1)
    shader.inputs["Emission Strength"].default_value = strength
    return m


def shoot(name, box=None, quality=90):
    """Grava o quadro inteiro, para as camadas de uma cena caírem umas sobre as outras; box corta, em partes da imagem."""
    OPENING.mkdir(exist_ok=True)
    path = Path("/tmp") / f"opening_{name}.png"
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    picture = Image.open(path)
    if box:
        picture = picture.crop(tuple(round(b * s) for b, s in zip(box, picture.size * 2)))
    picture.save(OPENING / f"{name}.webp", quality=quality, method=6)


def on_screen(point):
    from bpy_extras.object_utils import world_to_camera_view
    bpy.context.view_layer.update()
    x, y, _ = world_to_camera_view(bpy.context.scene, bpy.context.scene.camera, Vector(point))
    return round(x, 4), round(1 - y, 4)


def grouped(build, move):
    """Monta algo e leva tudo o que ele criou para outro lugar."""
    before = set(bpy.context.scene.objects)
    made = build()
    bpy.context.view_layer.update()
    new = [o for o in bpy.context.scene.objects if o not in before]
    for thing in new:
        thing.matrix_world = move @ thing.matrix_world
    return made, new


def sea_cut():
    water = mesh([(-400, -400, 0), (400, -400, 0), (400, 400, 0), (-400, 400, 0)], [(0, 1, 2, 3)], material("#223038"))
    water.is_holdout = True


def sack(place, size, color="#7a6a4e", seed=0):
    x, y, z = place
    ball((x, y, z + size * .8), size, material(color, .25, 14, bump=.6), (1, .85, .95), .2, seed)
    tube([(x, y, z + size * 1.55), (x + size * .1, y, z + size * 2)], [size * .28, size * .42], material(color, .25, 14, bump=.6), 9)


# --- O cais ------------------------------------------------------------------------------------


def quay():
    """Antes do amanhecer: a casa sem porta, a fila de quem vai embora e o barco à espera. A luz do céu vem de trás deles."""
    stage(1920, 1080, (.4, -10.4, 1.75), (.4, 0, 2.05), 36, 96, ((.2, .3, .5), .38),
          [(2.6, (.62, .72, 1), (.5, 1, .22), .25), (.35, (.5, .62, 1), (-.6, -.5, 1), .6)])
    # Um resto de luz do lado de cá, baixo e largo, para os rostos e as mãos se lerem sem tirar o frio da hora.
    for x in (-1.6, 1.2, 3.9):
        glow((x, -2.6, 1.9), 80, (.74, .8, 1), .9)
    WINTER["on"] = True
    rng = random.Random(7)
    # Pedras do cais, com a borda e o vão por onde se desce ao barco.
    for row in range(17):
        y = -8.4 + row * .68
        x = -9.5 + rng.uniform(-.4, .2)
        while x < 10.5:
            long = rng.uniform(.75, 1.35)
            box((x + long / 2, y, -.12 + rng.uniform(-.018, .018)), (long - .035, .645, .24), material(rng.choice(("#5d5c5b", "#686560", "#55565a")), .3, 5, bump=.7), soft=.03)
            x += long
    mesh([(-12, -12, -.16), (12, -12, -.16), (12, 3, -.16), (-12, 3, -.16)], [(0, 1, 2, 3)], material("#2c2b2a", .3, 6))
    for x in (-1.2, 2.0, 5.6):
        tube([(x, 2.75, 0), (x, 2.75, .5), (x + .02, 2.75, .56)], [.15, .13, .17], material("#4a3b2c", .3, 6, bump=.6), 14)
    rope = material("#8d7c5c", .2, 20, bump=.6)
    for k in range(5):
        tube([(2.0 + math.cos(a / 12 * math.tau) * .2, 2.75 + math.sin(a / 12 * math.tau) * .2, .12 + k * .05) for a in range(13)], .025, rope, 7)

    # A casa: paredes de pedra, o vão sem porta e o fogo aceso lá dentro com as tábuas dela.
    wall = [material(c, .3, 5, bump=.8) for c in ("#6b6660", "#77716a", "#5e5b58", "#706a60")]
    left, front, right = -8.6, .1, -3.0
    door = (-4.75, -3.9, 2.05)
    WINTER["on"] = False
    z = 0
    while z < 2.5:
        high = rng.uniform(.2, .3)
        x = left + rng.uniform(-.3, 0)
        while x < right:
            long = min(rng.uniform(.3, .62), right - x + .02)
            if z < door[2] and x < door[1] and x + long > door[0]:
                # A pedra se corta rente ao vão.
                long = door[0] - x if x < door[0] - .08 else 0
                if long <= 0:
                    x = door[1]
                    continue
            if long > .08:
                box((x + long / 2, front, z + high / 2), (long - .02, .4 + rng.uniform(-.03, .03), high - .02), rng.choice(wall), soft=.025)
            x += long
        y = front
        while y < 2.7:
            long = rng.uniform(.3, .6)
            box((right - .1, y + long / 2, z + high / 2), (.4 + rng.uniform(-.03, .03), long - .02, high - .02), rng.choice(wall), soft=.025)
            y += long
        z += high
    beam = material("#3e3024", .35, 6, bump=.7, stretch=(1, 6, 6))
    box(((door[0] + door[1]) / 2, front - .06, door[2] + .06), (1.25, .42, .16), beam)
    for x in door[:2]:
        box((x, front - .12, 1.0), (.1, .2, 2.05), beam)
    # As dobradiças ficaram; a porta, não.
    iron = material("#2b2a2a", .3, 9, .5)
    for high in (.45, 1.6):
        box((door[0] + .1, front - .24, high), (.2, .02, .05), iron)
    # Telhado de tábuas em duas águas, com geada em cima.
    WINTER["on"] = True
    ridge, eave = front + 1.4, 1.85
    for side in (-1, 1):
        for row in range(6):
            t = (row + .5) / 6
            x = left - .3
            while x < right + .35:
                long = min(rng.uniform(.9, 1.7), right + .37 - x)
                box((x + long / 2, ridge + side * eave * t, 3.62 - 1.25 * t + rng.uniform(-.012, .012)), (.44, long - .015, .05),
                    material(rng.choice(("#55483a", "#4d4236", "#5d4f3f")), .35, 6, bump=.7, stretch=(6, 1, 6)), tilt=(0, side * eave, -1.25))
                x += long
    WINTER["on"] = False
    for x in (right - .1,):
        mesh([(x + .1, front - .1, 2.45), (x + .1, front + 2.9, 2.45), (x + .1, ridge, 3.55)], [(0, 1, 2)], wall[0])
    box((left / 2 + right / 2, front - .05, 2.47), (right - left, .3, .1), beam)
    mesh([(left, 2.6, 0), (right, 2.6, 0), (right, 2.6, 2.5), (left, 2.6, 2.5)], [(0, 1, 2, 3)], material("#4c4640", .3, 5, bump=.6))
    glow((-4.95, 1.5, .5), 95, (1, .42, .12), .18)
    for k in range(6):
        a = k * 1.05
        box((-4.95 + math.cos(a) * .2, 1.55 + math.sin(a) * .2, .2), (.62, .14, .035), beam, tilt=(math.cos(a), math.sin(a), .9))
    ember = shining((1, .32, .06), 9)
    for k in range(9):
        a = k * .7
        tube([(-4.95 + math.cos(a) * .1, 1.55 + math.sin(a) * .1, .12), (-4.95 + math.cos(a + 1) * .07, 1.55, .38), (-4.95 + math.cos(a) * .03, 1.55, .55 + .3 * rng.random())], [.07, .05, .004], ember, 7)
    # Tábuas da porta, já partidas, encostadas do lado de fora, com o trinco ainda preso.
    for k in range(3):
        box((-3.5 + k * .2, front - .34 + k * .03, .45 - k * .07), (.95 - k * .16, .17, .035), beam, tilt=(.24 - k * .05, .08, 1))
    box((-3.45, front - .42, .62), (.14, .05, .03), iron)

    # A fila: cada um com o que coube nos braços; quem já está na ponta olha para trás.
    bundle = [("#6d5b45", 1), ("#55604f", 2), ("#775a49", 3), ("#5b5a66", 4)]
    queue = [
        (10, pose(hands=((.23, .1, .53), (.23, -.1, .53)), lean=.05, nod=.2), (-1.75, .35, 0), 105, "man", 0),
        (7, pose(hands=((.2, .09, .56), (.2, -.09, .56)), lean=.06, nod=.25), (-.85, .8, 0), 112, "woman", 1),
        (4, POSES["haul_stand"], (.05, 1.05, 0), 118, None, 2),
        (9, pose(hands=((.23, .1, .53), (.23, -.1, .53)), look=.5), (.95, 1.35, 0), 110, "woman", 3),
        (6, pose(hands=((.05, .15, .47), (SHOULDER[0], -SHOULDER[1], SHOULDER[2]))), (1.85, 1.7, 0), 125, None, None),
        (13, pose(hands=((.12, .06, .7), (.1, -.07, .66)), look=-1.0, lean=.02), (3.05, 1.95, 0), 20, "woman", None),
    ]
    for number, stance, place, heading, coat, load in queue:
        hands = crew.person(number, stance, place, heading, coat=coat, curl=(.6, .6), elder=float(number in (7, 10)))
        if load is not None:
            color, seed = bundle[load]
            middle = (hands[0] + hands[1]) / 2 if load != 2 else hands[0] + Vector((0, 0, -.42))
            sack(middle + Vector((0, 0, -.06)), .21 if load != 2 else .19, color, seed)
        if number == 6:
            # No ombro do lado do mar, para não cobrir o rosto de quem carrega.
            tube([Vector(place) + Vector((-.62, .1, 1.53)), Vector(place) + Vector((.56, .3, 1.57))], .11, material("#6a5a45", .25, 12, bump=.6), 14)
    # O homem da mesa: lanterna acesa, e os papéis debaixo de uma pedra.
    wood = material("#5a4632", .3, 7, bump=.6, stretch=(1, 6, 6))
    box((4.75, .6, .78), (1.25, .6, .05), wood)
    for x in (4.25, 5.25):
        for y in (.38, .82):
            box((x, y, .38), (.06, .06, .76), wood)
    paper = material("#c9bb98", .1, 9, bump=.1)
    for k in range(6):
        box((4.62 + rng.uniform(-.02, .02), .55, .812 + k * .004), (.24, .33, .003), paper, turn=rng.uniform(-.15, .15), soft=.0005)
    scenery.rock((4.62, .55, .86), .055, (1.1, .9, .6), 3)
    lantern(Vector((5.12, .62, .805)))
    crew.person(12, pose(hands=((.22, .1, .5), (.22, -.12, .5)), lean=.03, nod=.12, look=.1), (4.9, 1.2, 0), 14, curl=(.3, .3))

    print("porta", on_screen((-4.35, front, .8)), "lanterna", on_screen((5.12, .62, .95)), "horizonte", on_screen((3, 900, 1.75)))
    print("bocas", [on_screen(Vector(place) + Vector((math.sin(math.radians(turn)) * .14, 0, 1.58))) for _, _, place, turn, *_ in queue])
    shoot("quay")

    # O barco à espera, atrás da beira do cais.
    for thing in list(bpy.context.scene.objects):
        if thing.type == "MESH" or thing.name.startswith("glow"):
            bpy.data.objects.remove(thing)
    WINTER["on"] = False
    grouped(loaded_boat, Matrix.Translation((3.1, 5.4, -1.25)) @ Matrix.Rotation(math.radians(-82), 4, "Z"))
    edge = mesh([(-30, -12, 0), (30, -12, 0), (30, 3.0, 0), (-30, 3.0, 0), (30, 3.0, -9), (-30, 3.0, -9)], [(0, 1, 2, 3), (3, 2, 4, 5)], material("#223038"))
    edge.is_holdout = True
    print("linha d'agua do barco", on_screen((3.1, 5.4, -1.2)))
    shoot("quay_boat")


def lantern(place):
    iron = material("#2b2a2a", .3, 9, .5)
    tube([place, place + Vector((0, 0, .03))], .075, iron, 12)
    tube([place + Vector((0, 0, .2)), place + Vector((0, 0, .24)), place + Vector((0, 0, .29))], [.08, .06, .02], iron, 12)
    for k in range(4):
        a = k * math.tau / 4 + .4
        foot = place + Vector((math.cos(a) * .065, math.sin(a) * .065, .02))
        tube([foot, foot + Vector((0, 0, .19))], .005, iron, 5)
    tube([place + Vector((math.cos(a / 8 * math.pi) * .06, 0, .27 + math.sin(a / 8 * math.pi) * .1)) for a in range(9)], .005, iron, 5)
    tube([place + Vector((0, 0, .05)), place + Vector((0, 0, .1)), place + Vector((0, 0, .15))], [.02, .024, .003], shining((1, .55, .18), 60), 9)
    glow(place + Vector((0, -.09, .12)), 26, (1, .56, .22), .04)


# --- O papel -----------------------------------------------------------------------------------


def page():
    """O texto do contrato, como imagem."""
    width, height = 1500, 2100
    picture = Image.new("RGB", (width, height), "#cdbd97")
    draw = ImageDraw.Draw(picture)
    ink = "#33261a"
    font = lambda size: ImageFont.truetype(str(FONT), size)
    y = 190
    for text, size, gap in (("CONTRATO", 150, 60), ("DE TRABALHO", 88, 150)):
        draw.text((width / 2, y), text, ink, font(size), anchor="mt")
        y += size + gap
    draw.line([(300, y - 60), (1200, y - 60)], ink, 5)
    lines = ("Quem assina dá dez anos", "de trabalho em terra nova.", "", "No fim deles, recebe", "um pedaço dessa terra,", "com o seu nome.")
    for text in lines:
        draw.text((width / 2, y), text, ink, font(70), anchor="mt")
        y += 104 if text else 80
    draw.line([(330, 1790), (1170, 1790)], ink, 4)
    draw.text((width / 2, 1815), "NOME", ink, font(44), anchor="mt")
    picture.save("/tmp/page.png")
    return "/tmp/page.png"


def table_view(samples, dim=1.0):
    """A mesa vista de cima, à luz de uma vela que fica fora do quadro, à esquerda."""
    stage(1920, 1080, (0, -.02, 1.13), (0, 0, 0), 50, samples, ((.2, .28, .42), .16 * dim), [])
    glow((-.42, .2, .22), 4.6 * dim, (1, .6, .28), .025)


def paper():
    table_view(128)
    rng = random.Random(3)
    for k in range(7):
        plank = box((0, -.42 + k * .142, -.02), (1.5, .138, .03), material(rng.choice(("#4a3525", "#533c29", "#42301f")), .4, 9, .7, bump=.7, stretch=(.35, 4, 4)), soft=.004)
        plank.location.z += rng.uniform(-.001, .001)
    mesh([(-2, -2, -.04), (2, -2, -.04), (2, 2, -.04), (-2, 2, -.04)], [(0, 1, 2, 3)], material("#120d09", 0, 1))
    sheet = bpy.data.materials.new("sheet")
    sheet.use_nodes = True
    nodes = sheet.node_tree
    picture, stain, mix, relief = (nodes.nodes.new(n) for n in ("ShaderNodeTexImage", "ShaderNodeTexNoise", "ShaderNodeMix", "ShaderNodeBump"))
    shader = nodes.nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = .95
    picture.image = bpy.data.images.load(page())
    stain.inputs["Scale"].default_value, stain.inputs["Detail"].default_value = 5, 8
    ramp = nodes.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (.62, .5, .36, 1), (1, 1, 1, 1)
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = .3, .6
    mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
    mix.inputs["Factor"].default_value = 1
    nodes.links.new(stain.outputs["Fac"], ramp.inputs[0])
    nodes.links.new(picture.outputs[0], mix.inputs[6])
    nodes.links.new(ramp.outputs[0], mix.inputs[7])
    nodes.links.new(mix.outputs[2], shader.inputs["Base Color"])
    relief.inputs["Strength"].default_value, relief.inputs["Distance"].default_value = .4, .002
    nodes.links.new(stain.outputs["Fac"], relief.inputs["Height"])
    nodes.links.new(relief.outputs[0], shader.inputs["Normal"])
    # A folha tem as marcas de quem a dobrou em quatro e um canto que se levanta.
    wide, tall, n = .3, .42, 40
    points, faces, uvs = [], [], []
    for j in range(n + 1):
        for i in range(n + 1):
            u, v = i / n, j / n
            fold = .004 * (math.exp(-abs(v - .5) * 30) + math.exp(-abs(u - .5) * 30))
            curl = .03 * max(0, u + v - 1.55) ** 1.5 + .02 * max(0, .4 - u + v - .95) ** 1.5
            points.append(((u - .5) * wide, (v - .5) * tall, .002 + fold + curl + .0015 * noise.noise(Vector((u * 5, v * 6, 2)))))
    for j in range(n):
        for i in range(n):
            a = j * (n + 1) + i
            faces.append((a, a + 1, a + n + 2, a + n + 1))
    thing = mesh(points, faces, sheet, smooth=True)
    layer = thing.data.uv_layers.new()
    for polygon in thing.data.polygons:
        for loop in polygon.loop_indices:
            k = thing.data.loops[loop].vertex_index
            layer.data[loop].uv = (k % (n + 1) / n, k // (n + 1) / n)
    thing.matrix_world = Matrix.Translation((.02, .06, 0)) @ Matrix.Rotation(-.09, 4, "Z")
    # Outras folhas, já assinadas, o tinteiro e a mancha dele.
    plain = material("#bba981", .15, 6, bump=.2)
    for k in range(5):
        box((-.4 + rng.uniform(-.01, .01), -.08 + rng.uniform(-.01, .01), .002 + k * .0012), (.26, .36, .0008), plain, turn=.2 + rng.uniform(-.07, .07), soft=.0002)
    glass = material("#1c2326", .1, 9, .15, bump=0)
    tube([(.33, .12, 0), (.33, .12, .035), (.33, .12, .045), (.33, .12, .06)], [.034, .034, .016, .019], glass, 24)
    tube([(.33, .12, .055), (.33, .12, .0605)], .013, material("#08080a", 0, 1, .1, bump=0), 16)
    corner = lambda u, v: thing.matrix_world @ Vector(((u - .5) * wide, (v - .5) * tall, .004))
    print("linha do nome", [on_screen(corner(u, 1 - 1770 / 2100)) for u in (.24, .76)])
    shoot("paper")


def hand():
    """A mão com a pena, com a ponta dela no meio do quadro, e a sombra que faz no papel."""
    table_view(128)
    ground = mesh([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [(0, 1, 2, 3)], material("#cdbd97", 0, 1, bump=0))
    ground.is_shadow_catcher = True
    before = set(bpy.context.scene.objects)
    # O polegar se fecha contra o indicador.
    pinch = Matrix.Rotation(math.radians(32), 3, "X") @ Matrix.Rotation(math.radians(-10), 3, "Y")
    crew.person(2, pose(hands=((.3, .1, .6), (.1, -.2, .45))), (0, 0, 0), 0, curl=(.6, .3), thumb=pinch)
    bpy.context.view_layer.update()
    new = [o for o in bpy.context.scene.objects if o not in before]
    rig = next(o for o in new if o.type == "ARMATURE")
    for thing in new:
        if thing.type != "MESH":
            continue
        # Só o braço direito: o resto do corpo ficaria entre a mesa e a câmera.
        arm = {g.index for g in thing.vertex_groups if g.name in ("forearm_r", "hand_r", "fingers_r", "tips_r", "thumb_r")}
        kept = thing.vertex_groups.new(name="kept")
        kept.add([v.index for v in thing.data.vertices if sum(g.weight for g in v.groups if g.group in arm) > .35], 1, "REPLACE")
        mask = thing.modifiers.new("kept", "MASK")
        mask.vertex_group = "kept"
        thing.modifiers.new("smooth", "SUBSURF").render_levels = 1
    joint = lambda name: rig.matrix_world @ rig.pose.bones[name].head
    wrist, along = joint("hand_r"), (joint("hand_r") - joint("forearm_r")).normalized()
    # O braço vem de baixo, à direita, com a palma para o papel e o lado do mindinho apoiado.
    way = Vector((-.62, .78, -.1)).normalized()
    turn = Matrix.Rotation(math.radians(ROLL), 4, way) @ along.rotation_difference(way).to_matrix().to_4x4()
    rig.matrix_world = turn @ Matrix.Translation(-wrist) @ rig.matrix_world
    bpy.context.view_layer.update()

    def ends(names, count):
        """Os pontos da pele mais longe do punho entre os que seguem estes ossos."""
        found = []
        for thing in new:
            if thing.type == "MESH":
                groups = {g.index for g in thing.vertex_groups if g.name in names}
                thing.modifiers["kept"].show_viewport = thing.modifiers["smooth"].show_viewport = False
                bpy.context.view_layer.update()
                shaped = thing.evaluated_get(bpy.context.evaluated_depsgraph_get())
                found += [shaped.matrix_world @ shaped.data.vertices[v.index].co for v in thing.data.vertices if sum(g.weight for g in v.groups if g.group in groups) > .9]
        start = rig.matrix_world @ rig.pose.bones[names[0]].head
        return sorted(found, key=lambda q: -(q - start).length)[:count]

    middle = lambda points: sum(points, Vector()) / len(points)
    thumb_end = middle(ends(("thumb_r",), 30))
    # Do lado do polegar, a ponta mais perto dele é a do indicador.
    index_end = middle(sorted(ends(("tips_r",), 900), key=lambda q: (q - thumb_end).length)[:30])
    back = Vector((.5, -.28, .8)).normalized()
    grip = (thumb_end + index_end) / 2
    tip = grip - back * .034
    print("dedos", thumb_end, index_end, "ponta", tip)
    # A ponta da pena no meio do quadro, encostada no papel.
    rig.matrix_world = Matrix.Translation(Vector((0, 0, .001)) - tip) @ rig.matrix_world
    tip = Vector((0, 0, .001))
    curve = lambda t: tip + back * t + Vector((.0, -.03, -.05)) * t * t * 4
    tube([curve(t) for t in (0, .02, .05, .1, .16, .22, .28)], [.0006, .0016, .0024, .0024, .002, .0014, .0005], material("#d8cba6", .1, 20, .4), 10)
    vane = material("#8f8a80", .3, 60, .8, bump=.3)
    side = back.cross(Vector((0, 0, 1))).normalized()
    rows = []
    for k in range(24):
        t = .11 + .175 * k / 23
        wide = .017 * math.sin(math.pi * min(1, .12 + k / 23 * .88)) ** .6
        rows.append([curve(t) + side * wide * u - back * abs(u) * .012 + Vector((0, 0, .003 * abs(u))) for u in (-1, -.5, 0, .5, .8)])
    scenery.cloth(rows, vane, .0008)
    shoot("hand")


# --- O barco -----------------------------------------------------------------------------------


def loaded_boat(with_mast=True):
    size = Matrix.Scale(BOAT, 4)
    (strakes, beam, rope, prow), _ = grouped(scenery.hull, size)
    _, mast = grouped(lambda: scenery.rigging(beam, rope, prow, MAST), size)
    chest = material("#54402d", .3, 7, bump=.5)

    def cargo():
        box((.17, -.93, .18), (.2, .2, .16), chest)
        for side in (-1, 1):
            tube([(side * .3, -.7, .33), (side * .26, .55, .36)], .014, strakes[4], 8)
            box((side * .305, -.82, .325), (.07, .3, .015), strakes[4])
    grouped(cargo, size)
    name_on_bow()
    return strakes, rope, mast


def name_on_bow():
    """O nome pintado na proa, sobre uma demão de tinta mais escura do que o casco."""
    bpy.context.view_layer.update()
    scene, graph = bpy.context.scene, bpy.context.evaluated_depsgraph_get()

    def lay(points, off):
        """Encosta no casco o que foi desenhado de lado; os pontos são (ao longo do barco, altura)."""
        laid = []
        for y, z in points:
            hit, place, *_ = scene.ray_cast(graph, Vector((5, y, z)), Vector((-1, 0, 0)))
            laid.append(place + Vector((off, 0, 0)))
        return laid

    letters = bpy.data.curves.new("name", "FONT")
    letters.body, letters.size, letters.font = "Constância", .3, bpy.data.fonts.load(str(FONT))
    shape = bpy.data.objects.new("name", letters)
    scene.collection.objects.link(shape)
    bpy.context.view_layer.update()
    flat = shape.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    outline, faces = [(v.co.x, v.co.y) for v in flat.vertices], [tuple(f.vertices) for f in flat.polygons]
    bpy.data.objects.remove(shape)
    rise = lambda x: .54 + .1 * x
    wide = max(x for x, _ in outline)
    grid = [(1.34 + (wide + .3) * i / 30, rise(wide * i / 30) - .09 + .36 * j / 8) for j in range(9) for i in range(31)]
    coat = lay(grid, .006)
    mesh(coat, [(j * 31 + i, j * 31 + i + 1, j * 31 + i + 32, j * 31 + i + 31) for j in range(8) for i in range(30)], material("#2f2a26", .35, 7, bump=.4))
    mesh(lay([(1.5 + x, rise(x) + y) for x, y in outline], .012), faces, material("#cfc4a8", .3, 16, bump=.3))


def bench(row, across):
    """Lugar em um dos bancos do barco, em metros."""
    along = -1.15 + 2.45 * (.16, .36, .56, .76)[row]
    return Vector((across, along * BOAT, .52))


def branch_of_orchard(place, way):
    """O galho do pomar, com as últimas folhas secas."""
    way = Vector(way).normalized()
    wood = material("#5b4530", .3, 20, bump=.4)
    tube([place - way * .1, place + way * .12, place + way * .27 + Vector((0, .02, .01)), place + way * .42], [.013, .012, .009, .004], wood, 7)
    twigs = [(.12, (.02, .13, .07)), (.2, (.02, -.12, .09)), (.28, (.01, .1, .09))]
    for t, off in twigs:
        tube([place + way * t, place + way * t + Vector(off)], [.007, .003], wood, 5)
    ends = [place + way * t + Vector(off) for t, off in twigs] + [place + way * .42, place + way * .33 + Vector((.01, -.03, .01))]
    for k, end in enumerate(ends):
        ball(end, .036, material(("#96642a", "#7d4c22")[k % 2], .3, 12), (.4, .75, 1.15), .3, k, 2)


def blankets(place, turn):
    for k, color in enumerate(("#6b4a3a", "#4e5a63", "#7a6b4c")):
        box(place + Vector((0, 0, .03 + k * .055)), (.38 - k * .02, .28, .05), material(color, .25, 16, bump=.6), turn=turn + k * .06, soft=.022)


def sail():
    """Doze pessoas em mar aberto, em um dia cinzento."""
    stage(1920, 1200, (15.2, 2.6, 3.3), (0, .25, 2.1), 55, 96, ((.55, .63, .72), .62),
          [(3.4, (1, .9, .78), (.55, .8, .55), .12), (.7, (.7, .8, 1), (1, -.4, .6), .6)])
    loaded_boat()
    calm = dict(SIT, hands=((.2, .1, .3), (.2, -.1, .3)), feet=((.2, .07, 0), (.17, -.08, 0)))
    # Do lado de cá, onde se vê: Ana com o galho, Bento com os cobertores e Clara com o remo que conserta.
    ana = crew.person(1, pose(**calm | dict(hands=((.21, .04, .43), (.2, -.08, .36)), nod=.34, look=.05)), bench(2, .24) + Vector((0, -.12, 0)), 135, .12, (.8, .5))
    branch_of_orchard(ana[0], (0, .5, .85))
    bento = crew.person(2, pose(**calm | dict(hands=((.27, .09, .34), (.24, -.1, .29)), nod=.3, look=.1)), bench(1, .26), 130, .12, (.2, .2))
    blankets(bento[0].lerp(bento[1], .5) + Vector((0, 0, .02)), 1.5)
    clara = crew.person(3, pose(**calm | dict(hands=((.24, .06, .43), (.27, -.12, .44)), nod=.35, look=-.1, lean=.12)), bench(3, .06) + Vector((0, -.02, .14)), 165, .12, (.85, .85))
    tube([clara[1] + Vector((-.05, -.5, .0)), clara[0], clara[0] + (clara[0] - clara[1]).normalized() * .5], .02, material("#8b7355", .3, 8), 8)
    rope = material("#a08c66", .2, 30, bump=.6)
    for k in range(6):
        middle = clara[0].lerp(clara[1], .3 + k * .07)
        tube([middle + Vector((math.cos(a / 8 * math.tau) * .027, 0, math.sin(a / 8 * math.tau) * .027)) for a in range(9)], .006, rope, 5)
    others = [
        (4, pose(hands=((.12, .16, .5), (.2, -.12, .62)), lean=.03, look=.2), Vector((0, -2.95, .2)), 175, 0, None),
        (10, pose(**calm | dict(nod=.3, lean=.16)), bench(0, .2), 150, .12, "man"),
        (7, pose(**calm | dict(look=.4)), bench(0, -.3), 110, .12, "woman"),
        (13, pose(**calm | dict(nod=.55, lean=.18)), bench(1, -.4) + Vector((0, .68, 0)), 130, .12, None),
        (6, pose(**calm | dict(look=-.4)), bench(2, -.45) + Vector((0, .5, 0)), 100, .12, None),
        (12, pose(**calm | dict(look=.3)), bench(3, -.5) + Vector((0, -.53, 0)), 110, .12, None),
        (9, pose(hands=((.05, .13, .5), (.22, -.12, .72)), look=-.5), Vector((-.35, -1.6, .2)), 150, 0, "woman"),
        (5, pose(**calm | dict(nod=.2)), Vector((-.08, 2.56, .8)), 170, .12, None),
        (0, pose(hands=((.16, .06, .93), (.05, -.15, .47)), lean=.04), Vector((-.02, 3.0, .42)), 178, 0, None),
    ]
    for number, stance, place, heading, seat, coat in others:
        crew.person(number, stance, place, heading, seat, (.45, .45), float(number in (7, 10)), coat=coat, dark=.8)
    sea_cut()
    print("linha d'agua", on_screen((0, 0, 0)), "horizonte", on_screen((-900, 0, 3.3)))
    shoot("sail")


def storm():
    """A décima nona noite. O mar vem à frente e a luz do raio vem de trás; o mastro, que cai, é uma camada à parte, e a gente também: antes e depois."""
    def scene():
        stage(1920, 1200, (15.2, 1.4, 2.1), (0, .25, 2.1), 55, 72, ((.16, .24, .36), .55),
              [(8, (.66, .8, 1), (-.8, .45, .5), .06), (.5, (.5, .65, 1), (1, -.5, .7), .5)])
        return loaded_boat()

    rope = lambda: material("#8d7c5c", .2, 20, bump=.6)
    cower = lambda **more: pose(**dict(SIT, hands=((.24, .1, .42), (.22, -.1, .45)), feet=((.2, .07, 0), (.17, -.08, 0)), lean=.24, nod=.35) | more)

    def founder():
        """Quem cortou as cordas: de pé junto ao mastro, de capuz, com a machadinha no alto."""
        hands = crew.person(8, pose(hands=((.16, .2, 1.03), (.2, -.16, .66)), feet=((-.17, .12, 0), (.18, -.1, 0)), lean=.07, look=-.5, crouch=.03), Vector((.12, .2, .2)), 160, coat="man", curl=(.95, .7))
        hood = material("#3b3129", .3, 16, bump=.7)
        head = Vector((.12, .2, .2)) + Vector((-.03, .1, 1.62))
        ball(head, .155, hood, (1, 1, 1.12), .08, 4)
        way = Vector((.1, .45, .8)).normalized()
        tube([hands[0] - way * .12, hands[0] + way * .38], .017, material("#6d5338", .3, 10), 8)
        box(hands[0] + way * .36 + Vector((0, .07, -.03)), (.05, .17, .1), material("#83898f", .2, 9, .35), tilt=(1, 0, 0))

    def four():
        founder()
        crew.person(1, cower(look=.3), bench(1, .2), 160, .12, (.9, .9))
        crew.person(2, cower(hands=((.3, .08, .5), (.3, -.08, .48)), lean=.16), bench(2, -.25), 60, .12, (.9, .9))
        crew.person(3, cower(look=-.4), bench(0, .1), 170, .12, (.9, .9))

    def others():
        for number, place, heading, coat in ((4, Vector((0, -2.6, .45)), 170, None), (10, bench(0, -.35), 120, "man"), (7, bench(1, -.4), 130, "woman"), (13, bench(1, .1) + Vector((0, .45, 0)), 110, None),
                                             (6, bench(3, -.35) + Vector((0, -.4, 0)), 60, None), (12, bench(3, -.05) + Vector((0, -.05, .12)), 170, None), (9, Vector((-.12, 2.3, .8)), 175, "woman"), (5, Vector((-.05, 2.85, .9)), 0, None)):
            crew.person(number, cower(nod=.5, lean=.28), place, heading, .12, (.9, .9), float(number in (7, 10)), coat=coat)

    def broken(mast, beam_color="#46372a"):
        for thing in mast:
            bpy.data.objects.remove(thing)
        # O toco que fica, lascado.
        beam = material(beam_color, .3, 8, bump=.5)
        foot = Vector((0, MAST * BOAT, 0))
        tube([foot + Vector((0, 0, .12)), foot + Vector((0, 0, 1.15))], [.095, .088], beam, 12)
        for k in range(7):
            a = k * .9
            tube([foot + Vector((math.cos(a) * .055, math.sin(a) * .055, 1.05)), foot + Vector((math.cos(a) * .07, math.sin(a) * .07, 1.2 + .22 * (k * 7 % 5) / 5))], [.035, .004], beam, 5)

    # O casco com os doze.
    _, _, mast = scene()
    broken(mast)
    four()
    others()
    sea_cut()
    print("pe do mastro", on_screen((0, MAST * BOAT, 1.15)), "linha d'agua", on_screen((0, 0, 0)), "horizonte", on_screen((-900, 0, 2.1)))
    shoot("storm_twelve")
    # O casco com os quatro.
    _, _, mast = scene()
    broken(mast)
    four()
    sea_cut()
    shoot("storm_four")
    # O mastro inteiro acima do ponto em que parte, com a vela enrolada pelo vento e os cabos soltos.
    scene()
    for thing in list(bpy.context.scene.objects):
        if thing.type == "MESH":
            bpy.data.objects.remove(thing)
    beam = material("#46372a", .3, 8, bump=.5)
    size = Matrix.Scale(BOAT, 4)
    def spar():
        tube([(0, MAST, 1.12 / BOAT), (0, MAST, 1.72)], [.031, .02], beam)
        scenery.rags(MAST, beam, rope())
    grouped(spar, size)
    shoot("storm_mast")


if __name__ == "__main__":
    names = [n for n in sys.argv[1:] if not n[0].isdigit()]
    SIZE = next((float(n) for n in sys.argv[1:] if n[0].isdigit()), 1.0)
    for name in names or ("quay", "paper", "hand", "sail", "storm"):
        globals()[name]()
