#!/usr/bin/env python3
"""Desenha as pessoas em 3D e monta uma folha para cada, assets/sprites/people_N.png.

Duas linhas, a segunda com roupa de pele; os quadros de POSES vistos de frente e de costas. A ordem de LOOKS é a das
pessoas no cenário: grupo inicial, náufragos e visitantes.
Uso: python3 tools/art/render_people.py [número das pessoas a refazer; sem nenhum, todas]. Precisa dos pacotes bpy e pillow.
"""
import tempfile

from PIL import Image

from blender_kit import *

W, H, AX, AY = 54, 64, 20, 58

# Medidas em relação à altura, com cabeça de um sétimo e meio do corpo. f: frente; s: lado direito; z: altura.
HIP, KNEE, CHEST, NECK = .49, .27, .74, .85


def pose(**changes):
    base = dict(lean=0.0, crouch=0.0, hands=((.05, .15, .47), (.03, -.15, .47)), feet=((.03, .065, 0), (-.03, -.065, 0)), tool=None)
    return base | changes


POSES = [
    pose(),
    pose(feet=((.19, .05, .0), (-.2, -.05, .06)), hands=((-.12, .15, .5), (.17, -.14, .53)), lean=.03),
    pose(feet=((-.2, .05, .06), (.19, -.05, .0)), hands=((.17, .15, .53), (-.12, -.14, .5)), lean=.03),
    pose(tool="hammer", aim=(-.35, 0, 1), hands=((.12, .13, .98), (.24, -.1, .58)), feet=((-.1, .08, 0), (.12, -.08, 0)), lean=-.02),
    pose(tool="hammer", aim=(1, 0, -.15), hands=((.33, .07, .55), (.25, -.1, .53)), feet=((-.12, .08, 0), (.14, -.08, 0)), lean=.13, crouch=.03),
    pose(tool="axe", aim=(-.55, .25, .8), hands=((.1, .16, .93), (.17, .06, .8)), feet=((-.12, .09, 0), (.13, -.08, 0)), lean=-.03),
    pose(tool="axe", aim=(1, 0, -.1), hands=((.35, .02, .5), (.25, -.02, .52)), feet=((-.13, .09, 0), (.15, -.08, 0)), lean=.17, crouch=.04),
    pose(hands=((.36, .09, .3), (.35, -.08, .27)), feet=((-.1, .09, 0), (.13, -.08, 0)), lean=.3, crouch=.1),
    pose(sit=True, hands=((.27, .1, .33), (.27, -.1, .31)), feet=((.36, .09, 0), (.33, -.1, 0)), lean=.09, crouch=.38),
    pose(tool="rod", aim=(1, 0, 1.35), hands=((.22, .07, .58), (.13, -.02, .5)), lean=.0),
    pose(tool="rod", aim=(.3, 0, 1), hands=((.18, .07, .68), (.12, -.02, .57)), feet=((.13, .07, 0), (-.12, -.08, 0)), lean=-.08),
    pose(tool="spear", aim=(1, 0, .1), hands=((-.05, .15, .68), (.2, .07, .66)), feet=((-.14, .09, 0), (.15, -.07, 0)), lean=.0),
    pose(tool="spear", aim=(1, 0, -.12), hands=((.18, .12, .62), (.42, .06, .58)), feet=((-.2, .09, 0), (.22, -.07, 0)), lean=.17, crouch=.05),
]

LOOKS = [
    dict(skin="#a67c5f", hair="#4a3b30", shirt="#8b7340", pants="#51473b", hat="#7d6a4c", beard=True, vest="#4a3d30"),
    dict(skin="#b88d72", hair="#5e3a28", shirt="#4f6474", pants="#4a4740", long=True, skirt=True),
    dict(skin="#75503a", hair="#241d1a", shirt="#7a4539", pants="#4b4336", beard=True, wide=1.08),
    dict(skin="#bd977c", hair="#94754a", shirt="#625463", pants="#474a3d", long=True, vest="#574a3a"),
    dict(skin="#92694d", hair="#211c1b", shirt="#56674f", pants="#544a3d", vest="#3f3a31"),
    dict(skin="#6b4a37", hair="#2c1f1a", shirt="#8c6045", pants="#46434c", long=True, skirt=True),
    dict(skin="#b08a6c", hair="#6b3f26", shirt="#6d6f72", pants="#4d3b2c", beard=True, vest="#5b4630", wide=1.06),
    dict(skin="#8a6248", hair="#8d8983", shirt="#6f7450", pants="#5a4a38", long=True, skirt=True, vest="#4a4433"),
    dict(skin="#5f4332", hair="#1d1815", shirt="#a08a62", pants="#3e4a55", wide=1.1),
    dict(skin="#8c5f43", hair="#191514", shirt="#3f6a68", pants="#57503f", long=True, hat="#8f7c55"),
    dict(skin="#c09a80", hair="#a5a099", shirt="#463f3a", pants="#39363a", beard=True, vest="#5e3a2c", hat="#3b342c"),
    dict(skin="#c39c82", hair="#7b2f1c", shirt="#7d7f6a", pants="#45403a", long=True, vest="#36424a"),
    dict(skin="#9a7050", hair="#3a2a1e", shirt="#7f3f33", pants="#4f4a3c", beard=True, hat="#5c5240"),
    dict(skin="#7d5840", hair="#5c5650", shirt="#6a4a5e", pants="#4b4a52", long=True, skirt=True),
]


def bend(a, b, first, second, hint):
    """Joelho ou cotovelo entre dois pontos, dobrado para o lado indicado."""
    a, b = Vector(a), Vector(b)
    line = b - a
    d = min(line.length, (first + second) * .999)
    x = (first ** 2 - second ** 2 + d * d) / (2 * d)
    h = math.sqrt(max(0, first ** 2 - x * x))
    along = line.normalized()
    hint = Vector(hint)
    side = (hint - along * hint.dot(along)).normalized()
    return a + along * x + side * h, a + along * d


def body(look, p, coat):
    fabric = lambda c, n=.1: material(c, n, 14, bump=.45)
    skin = material(look["skin"], .1, 6, .6, bump=.05)
    shirt, pants, leather = fabric(look["shirt"]), fabric(look["pants"]), material("#3a2c21", .3, 12, .7, bump=.3)
    hair = material(look["hair"], .3, 30, .6, bump=.6, stretch=(3, 3, .6))
    wide = look.get("wide", 1) * (.93 if look.get("long") else 1)
    drop, lean = p["crouch"], p["lean"]
    hip = Vector((-lean * .35 - (.04 if p.get("sit") else 0), 0, HIP - drop))
    up = Vector((lean * 1.6, 0, 1)).normalized()
    ahead = Vector((up.z, 0, -up.x))
    spine = lambda f, s, z: hip + up * (z - HIP) + ahead * f + Vector((0, s, 0))

    for side, foot in zip((1, -1), p["feet"]):
        start = hip + Vector((0, side * .05, 0))
        ankle = Vector(foot) + Vector((-.01, 0, .055))
        knee, ankle = bend(start, ankle, .225, .22, (1, side * .12, .15))
        tube([start + Vector((0, 0, .03)), start.lerp(knee, .5), knee, knee.lerp(ankle, .35), ankle], [.062 * wide, .056 * wide, .042, .044, .032], pants, 12)
        # Bota de cano, com o bico para a frente.
        tube([ankle + Vector((0, 0, .1)), ankle + Vector((0, 0, .02)), ankle + Vector((0, 0, -.045))], [.041, .036, .036], leather, 12)
        ball(ankle + Vector((.035, 0, -.03)), .034, leather, (1.75, .92, .75))

    # Tronco: quadril, cintura, peito e ombros; a camisa passa do cinto.
    def torso(mat, grow, low, high=NECK):
        rings = [(low, .068, .098), (.52, .067, .092), (.58, .062, .084), (.66, .07, .1), (.74, .072, .117), (.8, .06, .112), (.835, .043, .066), (NECK, .032, .036)]
        rings = [r for r in rings if r[0] <= high]
        path = [spine(-.004, 0, z) for z, _, _ in rings]
        tube(path, [((b + grow) * wide, a + grow) for _, a, b in rings], mat, 20)

    torso(shirt, 0, .4 if not look.get("skirt") else .46)
    if look.get("skirt"):
        # Saia comprida que acompanha as pernas.
        middle = (Vector(p["feet"][0]) + Vector(p["feet"][1])) / 2
        spread = abs(p["feet"][0][0] - p["feet"][1][0]) / 2
        low = Vector((middle.x, 0, .13))
        if p.get("sit"):
            tube([hip + Vector((-.02, 0, .04)), hip + Vector((.12, 0, .1)), Vector((.27, 0, .2)), Vector((.33, 0, .07))], [(.1, .08), (.12, .08), (.12, .07), (.13, .07)], pants, 20)
        else:
            tube([hip + Vector((0, 0, .06)), hip + Vector((0, 0, -.04)), hip.lerp(low, .55), low],
                 [(.088, .064), (.11, .085), (.125, .1 + spread * .4), (.14, .11 + spread * .75)], pants, 24)
    tube([spine(0, 0, .5), spine(0, 0, .53)], [(.099 * wide, .076), (.096 * wide, .074)], leather, 20)
    if coat:
        torso(material("#5d4835", .4, 34, bump=1.0), .02, .37, .84)
        fluff = material("#8d7a62", .35, 40, bump=1.0)
        for k in range(16):
            a = math.tau * k / 16
            ball(spine(.03 + .062 * math.cos(a), .082 * math.sin(a), .835), .03, fluff, rough=.5, seed=k, detail=2)
    elif "vest" in look:
        torso(fabric(look["vest"]), .009, .45, .8)
        # Abertura do colete, com a camisa aparecendo.
        tube([spine(.07, 0, .5), spine(.076, 0, .62), spine(.082, 0, .73), spine(.062, 0, .81)], [(.012, .008), (.018, .01), (.026, .012), (.036, .012)], shirt, 8)
    else:
        tube([spine(.065, -.085, .52), spine(.09, 0, .68), spine(.02, .1, .82)], .01, leather, 6)

    for side, hand in zip((1, -1), p["hands"]):
        shoulder = spine(0, side * .112 * wide, .79)
        elbow, wrist = bend(shoulder, Vector(hand), .165, .165, (-.7, side * .6, -.6))
        sleeve = shoulder.lerp(elbow, .5)
        tube([shoulder + Vector((0, -side * .02, .012)), sleeve, elbow, elbow.lerp(wrist, .35)], [.045, .042, .036, .036], shirt, 12)
        tube([elbow.lerp(wrist, .3), wrist], [.026, .02], skin, 10)
        ball(wrist, .029, skin, (1.1, .8, 1.1))
        if side == 1 and p["tool"]:
            tool(p["tool"], wrist, Vector(p["aim"]).normalized())

    # Cabeça pequena, com queixo, nariz e orelhas.
    tube([spine(0, 0, .83), spine(.012, 0, .9)], .03, skin, 12)
    head = spine(.02, 0, .935)
    ball(head, .058, skin, (1, .84, 1.16))
    ball(head + Vector((.022, 0, -.034)), .038, skin, (1, .9, .95))
    ball(head + Vector((.06, 0, -.008)), .012, skin, (1.1, .8, 1.5), detail=2)
    for side in (-1, 1):
        ball(head + Vector((0, side * .049, -.004)), .013, skin, (1, .5, 1.4), detail=2)
        ball(head + Vector((.05, side * .021, .008)), .0065, material("#16110e", 0, 1, .3, bump=0), detail=2)
    ball(head + Vector((-.014, 0, .02)), .062, hair, (1, .93, 1.02), .15, 3)
    if look.get("long"):
        ball(head + Vector((-.058, 0, -.01)), .034, hair, (.9, 1, 1), .2, 5)
        tube([head + Vector((-.055, 0, -.01)), head + Vector((-.075, .01, -.08)), head + Vector((-.07, .015, -.16))], [.026, .024, .01], hair, 10)
    if look.get("beard"):
        ball(head + Vector((.028, 0, -.05)), .037, hair, (.95, 1.05, .95), .25, 2)
    if "hat" in look:
        felt = material(look["hat"], .25, 10, bump=.4)
        brim = tube([head + Vector((0, 0, .036)), head + Vector((0, 0, .044))], [.115, .112], felt, 28)
        for v in brim.data.vertices:
            v.co.z += .012 * math.sin(math.atan2(v.co.y, v.co.x) * 2 + .6)
        tube([head + Vector((0, 0, .035)), head + Vector((0, 0, .09)), head + Vector((0, 0, .108))], [.064, .055, .036], felt, 20)
        tube([head + Vector((0, 0, .044)), head + Vector((0, 0, .058))], [.066, .064], leather, 20)


def tool(kind, hand, aim):
    wood, iron = material("#6d5338", .3, 10), material("#6d7277", .25, 9, .45)
    side = aim.cross(Vector((0, 1, 0))).normalized()
    back, reach = {"hammer": (.05, .24), "axe": (.16, .3), "rod": (.12, .78), "spear": (.42, .46)}[kind]
    tip = hand + aim * reach
    tube([hand - aim * back, tip], .011 if kind != "rod" else [.015, .008], wood, 8)
    if kind == "hammer":
        box(tip, (.05, .055, .13), iron, tilt=aim, soft=.006)
    elif kind == "axe":
        face = side if side.z < 0 else -side
        a, y = tip - aim * .03, Vector((0, .012, 0))
        points = [a - aim * .025, a + aim * .025, a + aim * .055 + face * .1, a - aim * .055 + face * .1]
        mesh([q + y for q in points] + [q - y * (1 if i < 2 else -.8) for i, q in enumerate(points)],
             [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], iron)
    elif kind == "spear":
        tube([tip - aim * .01, tip + aim * .03, tip + aim * .12], [.012, .026, .001], iron, 4)


def turn_all(before, angle):
    """Vira a figura; o corpo foi montado olhando para +x, com o lado direito em +y."""
    bpy.context.view_layer.update()
    from mathutils import Matrix
    # O y é espelhado para o lado direito ficar mesmo à direita de quem olha para a frente.
    move = Matrix.Rotation(angle, 4, "Z") @ Matrix.Diagonal((1, -1, 1, 1))
    for thing in bpy.context.scene.objects:
        if thing.type == "MESH" and thing not in before:
            thing.matrix_world = move @ thing.matrix_world


if __name__ == "__main__":
    for number in [int(a) for a in sys.argv[1:]] or range(len(LOOKS)):
        sheet = Image.new("RGBA", (W * 2 * len(POSES) * SCALE, H * 2 * SCALE))
        with tempfile.TemporaryDirectory() as folder:
            for row in range(2):
                for col in range(2 * len(POSES)):
                    reset(24)
                    body(LOOKS[number], POSES[col % len(POSES)], coat=row == 1)
                    # De frente, olha para a direita e para baixo da tela; de costas, para a direita e para cima.
                    turn_all((), math.radians(-8 if col < len(POSES) else 98))
                    shot = Path(folder) / "frame.png"
                    render(shot, W, H, AX, AY)
                    sheet.paste(Image.open(shot), (W * SCALE * col, H * SCALE * row))
        sheet.save(OUT / f"people_{number}.png")
