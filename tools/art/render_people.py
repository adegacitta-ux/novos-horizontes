#!/usr/bin/env python3
"""As posturas (POSES) e as aparências (LOOKS) das pessoas, e a folha do que elas levam nas mãos, assets/sprites/held.png.

A ordem de LOOKS é a das pessoas no cenário: grupo inicial, náufragos e visitantes. tools/art3d/people.py monta os corpos em 3D
e grava as posturas, e render_sheets.py tira deles as folhas das pessoas; o jogo encaixa cada coisa de HELD no ponto em que a pose
a segura. O corpo simples daqui só aparece, pequeno, na tela de abertura.
Uso: python3 tools/art/render_people.py. Precisa dos pacotes bpy e pillow.
"""
import json
import tempfile

from PIL import Image

import render_scenery as scenery
from blender_kit import *
from mathutils import Matrix

HELD_LAYOUT = OUT.parents[1] / "data" / "sprites" / "held.json"
FRONT, BACK = math.radians(-8), math.radians(98)
GAP = 6

# Medidas em relação à altura, com cabeça de um sétimo e meio do corpo. f: frente; s: lado direito; z: altura.
HIP, KNEE, CHEST, NECK = .49, .27, .74, .85


def pose(**changes):
    base = dict(lean=0.0, crouch=0.0, hands=((.05, .15, .47), (.03, -.15, .47)), feet=((.03, .065, 0), (-.03, -.065, 0)), tool=None, look=0.0, nod=0.0, load=None)
    return base | changes


def between(a, b, t, lift=0.0):
    """Pose intermediária; lift afasta as mãos para a frente, para o golpe fazer um arco."""
    mix = lambda p, q: tuple(x + (y - x) * t for x, y in zip(p, q))
    p = a | {k: a[k] + (b[k] - a[k]) * t for k in ("lean", "crouch", "look", "nod")}
    p["hands"] = tuple((f + lift, s, z) for f, s, z in (mix(*pair) for pair in zip(a["hands"], b["hands"])))
    p["feet"] = tuple(mix(*pair) for pair in zip(a["feet"], b["feet"]))
    if a.get("aim"):
        p["aim"] = mix(a["aim"], b["aim"])
    return p


# Mãos de quem leva algo: nos dois braços, pendurado do lado direito e no ombro direito.
ARMS = ((.23, .1, .53), (.23, -.1, .53))
SIDE = (.03, .165, .465)
SHOULDER = (.17, .125, .93)


def step(phase, load=None):
    """Passo inteiro, de 0 a 1: um pé apoiado vai para trás enquanto o outro passa pelo ar."""
    def foot(t, side):
        t %= 1
        if t < .5:
            return (.19 - .76 * t, side * .055, 0)
        swing = (t - .5) * 2
        return (-.19 + .38 * swing, side * .055, .075 * math.sin(math.pi * swing) ** 1.2)

    swing = math.cos(math.tau * phase)
    hands = [(.02 - .15 * swing, .15, .49 + .03 * abs(swing)), (.02 + .15 * swing, -.15, .49 + .03 * abs(swing))]
    if load == "arms":
        hands = ARMS
    elif load == "side":
        # O braço carregado quase não balança.
        hands[0] = (.03 - .03 * swing, *SIDE[1:])
    elif load == "shoulder":
        hands[0] = SHOULDER
    lean = {"arms": -.02, "side": .02, "shoulder": .03, None: .035}[load]
    return pose(feet=(foot(phase, 1), foot(phase + .5, -1)), hands=tuple(hands), lean=lean, load=load,
                crouch=.012 + .012 * math.cos(2 * math.tau * phase))


HAMMER = (
    pose(tool="hammer", aim=(-.35, 0, 1), hands=((.12, .13, .98), (.24, -.1, .58)), feet=((-.1, .08, 0), (.12, -.08, 0)), lean=-.02),
    pose(tool="hammer", aim=(1, 0, -.15), hands=((.33, .07, .55), (.25, -.1, .53)), feet=((-.12, .08, 0), (.14, -.08, 0)), lean=.13, crouch=.03))
AXE = (
    pose(tool="axe", aim=(-.55, .25, .8), hands=((.1, .16, .93), (.17, .06, .8)), feet=((-.12, .09, 0), (.13, -.08, 0)), lean=-.03),
    pose(tool="axe", aim=(1, 0, -.1), hands=((.35, .02, .5), (.25, -.02, .52)), feet=((-.13, .09, 0), (.15, -.08, 0)), lean=.17, crouch=.04))
HOE = (
    pose(tool="hoe", aim=(.25, .06, 1), hands=((.2, .13, .82), (.17, -.03, .62)), feet=((-.11, .09, 0), (.14, -.08, 0)), lean=-.01),
    pose(tool="hoe", aim=(.72, 0, -.69), hands=((.34, .06, .47), (.2, -.03, .57)), feet=((-.13, .09, 0), (.17, -.08, 0)), lean=.2, crouch=.05, nod=.15))
# Varrer: as duas mãos no cabo e a ponta rente ao chão, de um lado ao outro.
SWEEP = (
    pose(tool="broom", aim=(.42, .5, -1), hands=((.29, .13, .41), (.16, -.02, .65)), feet=((-.1, .09, 0), (.13, -.08, 0)), lean=.17, nod=.2, look=-.12),
    pose(tool="broom", aim=(.48, -.42, -1), hands=((.31, .03, .41), (.17, .1, .65)), feet=((-.1, .09, 0), (.13, -.08, 0)), lean=.19, nod=.2, look=.12))
REACH = (
    pose(hands=((.36, .09, .3), (.35, -.08, .27)), feet=((-.1, .09, 0), (.13, -.08, 0)), lean=.3, crouch=.1),
    pose(hands=((.2, .1, .58), (.19, -.09, .55)), feet=((-.08, .09, 0), (.11, -.08, 0)), lean=.05, crouch=.01, nod=.2))
ROD = (
    pose(tool="rod", aim=(1, 0, 1.35), hands=((.22, .07, .58), (.13, -.02, .5))),
    pose(tool="rod", aim=(.3, 0, 1), hands=((.18, .07, .68), (.12, -.02, .57)), feet=((.13, .07, 0), (-.12, -.08, 0)), lean=-.08))
SPEAR = (
    pose(tool="spear", aim=(1, 0, .1), hands=((-.05, .15, .68), (.2, .07, .66)), feet=((-.14, .09, 0), (.15, -.07, 0))),
    pose(tool="spear", aim=(1, 0, -.12), hands=((.18, .12, .62), (.42, .06, .58)), feet=((-.2, .09, 0), (.22, -.07, 0)), lean=.17, crouch=.05))
SIT = dict(sit=True, hands=((.27, .1, .33), (.27, -.1, .31)), feet=((.36, .09, 0), (.33, -.1, 0)), lean=.09, crouch=.38)

KNEEL = dict(feet=((-.22, .1, 0), (.1, -.09, 0)), lean=.32, crouch=.27, nod=.1)


def creep(phase, tool=None):
    """Passo de quem se aproxima abaixado, sem barulho."""
    def foot(t, side):
        t %= 1
        along = .14 - .56 * t if t < .5 else -.14 + .28 * (t - .5) * 2
        return (along, side * .075, 0 if t < .5 else .05 * math.sin(math.pi * (t - .5) * 2))

    hands = ((-.03, .15, .5), (.21, .05, .47)) if tool else ((.14, .14, .4), (.17, -.13, .4))
    return pose(feet=(foot(phase, 1), foot(phase + .5, -1)), hands=hands, lean=.27, nod=-.18, crouch=.15 + .012 * math.cos(2 * math.tau * phase),
                **(dict(tool=tool, aim=(1, 0, -.04)) if tool else {}))


# Golpes: do preparo, 0, ao fim do movimento, 3 ou 2.
POSES = {
    "stand": pose(),
    **{f"walk_{i}": step(i / 8) for i in range(8)},
    **{f"carry_{i}": step(i / 8, "arms") for i in range(8)},
    **{f"haul_{i}": step(i / 8, "side") for i in range(8)},
    **{f"shoulder_{i}": step(i / 8, "shoulder") for i in range(8)},
    "carry_stand": pose(hands=ARMS, lean=-.03, load="arms"),
    "haul_stand": pose(hands=(SIDE, (.03, -.15, .47)), load="side"),
    "shoulder_stand": pose(hands=(SHOULDER, (.03, -.15, .47)), load="shoulder"),
    "dip_0": pose(hands=((.24, .13, .34), (.13, -.13, .4)), feet=((-.12, .09, 0), (.17, -.08, 0)), lean=.24, crouch=.16, nod=.2, load="side"),
    "dip_1": pose(hands=((.16, .15, .42), (.08, -.14, .44)), feet=((-.1, .09, 0), (.13, -.08, 0)), lean=.1, crouch=.06, nod=.1, load="side"),
    "drink_0": pose(tool="cup", aim=(0, 0, 1), hands=((.2, .06, .74), (.03, -.15, .47)), nod=.12),
    "drink_1": pose(tool="cup", aim=(-.75, 0, .65), hands=((.135, .035, .92), (.03, -.15, .47)), nod=-.28, lean=-.03),
    "eat_0": pose(tool="food", aim=(0, 0, 1), hands=((.2, .06, .72), (.16, -.06, .66)), nod=.2),
    "eat_1": pose(tool="food", aim=(0, 0, 1), hands=((.125, .03, .9), (.16, -.06, .66)), nod=.05),
    **{f"hammer_{i}": between(*HAMMER, t, lift) for i, (t, lift) in enumerate(((0, 0), (.35, .05), (.7, .05), (1, 0)))},
    **{f"axe_{i}": between(*AXE, t, lift) for i, (t, lift) in enumerate(((0, 0), (.35, .06), (.7, .06), (1, 0)))},
    **{f"hoe_{i}": between(*HOE, t, lift) for i, (t, lift) in enumerate(((0, 0), (.35, .05), (.7, .05), (1, 0)))},
    **{f"sweep_{i}": between(*SWEEP, t) for i, t in enumerate((0, .35, .7, 1))},
    **{f"reach_{i}": between(*REACH, t) for i, t in enumerate((0, .5, 1))},
    **{f"rod_{i}": between(*ROD, t) for i, t in enumerate((0, .5, 1))},
    **{f"spear_{i}": between(*SPEAR, t) for i, t in enumerate((0, .5, 1))},
    # A caça: chegar abaixado, com a lança ou com a faca, saltar com a faca e, ajoelhado, separar a carne da pele.
    **{f"stalk_{i}": creep(i / 4, "spear") for i in range(4)},
    **{f"creep_{i}": creep(i / 4) for i in range(4)},
    "knife_0": pose(tool="knife", aim=(.7, 0, -.7), hands=((.13, .17, .72), (.24, -.12, .45)), feet=((-.17, .09, 0), (.15, -.08, 0)), lean=.14, crouch=.12, nod=-.05),
    "knife_1": pose(tool="knife", aim=(.6, 0, -.8), hands=((.4, .05, .2), (.36, -.12, .2)), feet=((-.24, .09, 0), (.2, -.08, 0)), lean=.36, crouch=.19, nod=-.2),
    "dress_0": pose(**KNEEL | dict(tool="knife", aim=(.8, -.2, -.45), hands=((.31, .05, .15), (.33, -.1, .1)))),
    "dress_1": pose(**KNEEL | dict(tool="knife", aim=(.8, .2, -.35), hands=((.22, .13, .19), (.35, -.08, .14)), lean=.24)),
    # A roupa: raspar a pele esticada no chão e depois costurar.
    "scrape_0": pose(**KNEEL | dict(tool="scraper", aim=(.6, 0, -.8), hands=((.38, .05, .13), (.36, -.05, .14)), lean=.36)),
    "scrape_1": pose(**KNEEL | dict(tool="scraper", aim=(.6, 0, -.8), hands=((.2, .06, .15), (.19, -.05, .16)), lean=.22)),
    "sew_0": pose(tool="needle", aim=(.2, -1, 0), hands=((.22, .07, .62), (.22, -.1, .58)), nod=.25, load="arms"),
    "sew_1": pose(tool="needle", aim=(.3, -.6, .7), hands=((.17, .2, .78), (.22, -.1, .58)), nod=.15, load="arms"),
    "look": pose(look=.75, hands=((.04, .15, .47), (.05, -.15, .48))),
    # Diante do mural: o carvão corre pela folha, e quem lê leva a mão ao queixo.
    "write_0": pose(tool="charcoal", aim=(.8, 0, .5), hands=((.31, .1, .83), (.05, -.15, .48)), feet=((-.07, .08, 0), (.09, -.07, 0)), lean=.03, nod=-.04),
    "write_1": pose(tool="charcoal", aim=(.8, 0, .5), hands=((.32, -.03, .75), (.05, -.15, .48)), feet=((-.07, .08, 0), (.09, -.07, 0)), lean=.05, nod=.06),
    "read": pose(hands=((.115, .035, .845), (.14, .0, .6)), look=.06, nod=.02, lean=-.01),
    "hips": pose(hands=((.03, .11, .53), (.03, -.11, .53)), feet=((.05, .08, 0), (-.03, -.08, 0)), look=-.4, lean=-.03),
    "stretch": pose(hands=((-.05, .13, 1.08), (-.03, -.13, 1.06)), lean=-.07, nod=-.25),
    "wipe": pose(hands=((.1, .03, .94), (.03, -.15, .47)), nod=.15),
    "talk_0": pose(hands=((.23, .13, .63), (.05, -.14, .48)), look=.15),
    "talk_1": pose(hands=((.2, .19, .72), (.2, -.17, .62)), look=-.15, lean=.03),
    # O casamento: de frente um para o outro, de mãos dadas e depois abraçados, e quem assiste batendo palmas. Quem espera um filho pousa as mãos na barriga.
    "vow": pose(hands=((.27, .075, .6), (.27, -.075, .6)), nod=.06),
    "hug": pose(hands=((.2, .1, .72), (.22, -.09, .62)), lean=.07, nod=.12),
    "clap_0": pose(hands=((.2, .075, .7), (.2, -.075, .68))),
    "clap_1": pose(hands=((.21, .02, .7), (.21, -.02, .69)), nod=.03),
    "cradle": pose(hands=((.215, .05, .53), (.22, -.04, .62)), nod=.14),
    "warm": pose(hands=((.27, .09, .56), (.27, -.09, .55)), lean=.08, nod=.15),
    "sit": pose(**SIT),
    "sit_listen": pose(**SIT | dict(look=.55, lean=.05)),
    "sit_talk_0": pose(**SIT | dict(hands=((.3, .15, .5), (.27, -.1, .31)), look=-.3)),
    "sit_talk_1": pose(**SIT | dict(hands=((.22, .16, .5), (.27, -.1, .31)), look=.2, lean=.08)),
    "sit_laugh": pose(**SIT | dict(hands=((.2, .1, .34), (.2, -.1, .33)), lean=-.02, nod=-.3)),
    "sit_tired": pose(**SIT | dict(hands=((.31, .06, .29), (.31, -.06, .28)), lean=.24, nod=.4)),
    "sit_wipe": pose(**SIT | dict(hands=((.17, .02, .53), (.27, -.1, .31)), lean=.12, nod=.15)),
    "sit_drink_0": pose(**SIT | dict(tool="cup", aim=(0, 0, 1), hands=((.25, .06, .4), (.27, -.1, .31)), nod=.15)),
    "sit_drink_1": pose(**SIT | dict(tool="cup", aim=(-.75, 0, .65), hands=((.2, .035, .54), (.27, -.1, .31)), nod=-.25, lean=.02)),
    "sit_eat_0": pose(**SIT | dict(tool="food", aim=(0, 0, 1), hands=((.27, .06, .38), (.25, -.07, .34)), nod=.25)),
    "sit_eat_1": pose(**SIT | dict(tool="food", aim=(0, 0, 1), hands=((.21, .03, .52), (.25, -.07, .34)), nod=.1)),
    "sit_sleep": pose(**SIT | dict(hands=((.3, .03, .3), (.3, -.05, .31)), lean=.2, nod=.65, look=.2)),
    # Só das crianças: no alto do pulo, com os braços para cima.
    "jump": pose(hands=((.06, .2, 1.0), (.04, -.2, 1.02)), feet=((.05, .07, .13), (-.12, -.07, .17)), nod=-.15),
}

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
    neck_down = set(bpy.context.scene.objects)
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


    if p["look"] or p["nod"]:
        pivot = Matrix.Translation(spine(.005, 0, .9))
        turn = pivot @ Matrix.Rotation(p["look"], 4, "Z") @ Matrix.Rotation(p["nod"], 4, "Y") @ pivot.inverted()
        bpy.context.view_layer.update()
        for thing in set(bpy.context.scene.objects) - neck_down:
            thing.matrix_world = turn @ thing.matrix_world


def tool(kind, hand, aim):
    wood, iron = material("#6d5338", .3, 10), material("#6d7277", .25, 9, .45)
    if kind == "cup":
        tube([hand - aim * .04, hand + aim * .055], [.036, .043], material("#8f7148", .3, 14), 14)
        return
    if kind == "food":
        ball(hand + Vector((.025, -.01, .03)), .05, material("#a87a45", .3, 12, .8, bump=.4), (1.3, .9, .75), .15, 4)
        return
    if kind == "charcoal":
        tube([hand - aim * .03, hand + aim * .02, hand + aim * .075], [.013, .015, .008], material("#1f1c1a", .3, 20, .9), 7)
        return
    if kind == "knife":
        tube([hand - aim * .045, hand + aim * .045], .015, wood, 8)
        tube([hand + aim * .045, hand + aim * .1, hand + aim * .17], [(.016, .007), (.019, .006), .002], iron, 8)
        return
    if kind == "scraper":
        ball(hand + aim * .03, .045, material("#6f6c66", .25, 9, .7, bump=.5), (.75, 1.1, .6), .12, 3)
        return
    if kind == "needle":
        tube([hand - aim * .02, hand + aim * .07], [.006, .003], material("#d8ceb4", .1, 10, .5), 6)
        return
    side = aim.cross(Vector((0, 1, 0))).normalized()
    back, reach = {"hammer": (.05, .24), "axe": (.16, .3), "rod": (.12, .78), "spear": (.42, .46), "hoe": (.2, .56), "broom": (.34, .3), "torch": (.1, .3)}[kind]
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
    elif kind == "hoe":
        # Lâmina larga, atravessada no cabo e virada para quem trabalha.
        face = side if side.z < 0 else -side
        tube([tip - aim * .015, tip + aim * .025], .02, iron, 8)
        a, y = tip + aim * .005, Vector((0, .055, 0))
        top, low = a + face * .012, a + face * .12 - aim * .035
        thin = aim * .007
        mesh([top - y * .6 - thin, top + y * .6 - thin, low + y - thin, low - y - thin, top - y * .6 + thin, top + y * .6 + thin, low + y, low - y],
             [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], iron)
    elif kind == "broom":
        # Galhos finos amarrados na ponta, abertos como um leque achatado.
        twig, rope = material("#7d5f35", .4, 30, bump=.8), material("#4f4029", .2, 20)
        across = aim.cross(side).normalized()
        for i in range(-4, 5):
            for j in (-1, 0, 1):
                spread = side * (i * .019) + across * (j * .015)
                tube([tip - aim * .05 + spread * .25, tip + aim * .05 + spread * .55, tip + aim * (.17 - abs(i) * .006) + spread], [.007, .007, .003], twig, 5)
        for at in (-.02, .015):
            tube([tip + aim * (at - .007), tip + aim * (at + .007)], .021, rope, 10)
    elif kind == "torch":
        # Panos enrolados na ponta, já pretos; a chama é do jogo.
        tube([tip - aim * .05, tip - aim * .01, tip + aim * .04, tip + aim * .07], [.016, .032, .034, .018], material("#2a211a", .5, 22, bump=.9), 12)
    elif kind == "spear":
        tube([tip - aim * .01, tip + aim * .03, tip + aim * .12], [.012, .026, .001], iron, 4)


def turn_all(angle):
    """Vira a figura; o corpo foi montado olhando para +x, com o lado direito em +y."""
    bpy.context.view_layer.update()
    # O y é espelhado para o lado direito ficar mesmo à direita de quem olha para a frente.
    move = Matrix.Rotation(angle, 4, "Z") @ Matrix.Diagonal((1, -1, 1, 1))
    for thing in bpy.context.scene.objects:
        if thing.type == "MESH":
            thing.matrix_world = move @ thing.matrix_world


def held(build, scale=1.0, lift=0.0):
    """Coisa montada com a base no chão, encolhida e descida para a mão ficar na origem."""
    build()
    bpy.context.view_layer.update()
    for thing in bpy.context.scene.objects:
        if thing.type == "MESH":
            thing.matrix_world = Matrix.Translation((0, 0, -lift)) @ Matrix.Scale(scale, 4) @ thing.matrix_world


def shoulder_logs():
    """Dois troncos ao longo do ombro, com a mão por cima."""
    b, ends = scenery.bark("#5f4c3a"), material("#a58a63", .3, 16)
    for y, z, r, back, front in ((.01, 0, .052, -.36, .4), (.045, .078, .036, -.3, .33)):
        tube([(back, y, z), (.05, y - .006, z + .006), (front, y, z)], [r, r * .97, r * .92], b, 14)
        for x in (back, front):
            tube([(x - .004, y, z), (x + .004, y, z)], r * .84, ends, 14)


def basket_of_stones():
    scenery.basket(False)
    for i, (x, y) in enumerate(((-.05, -.04), (.05, -.03), (0, .06), (.01, 0))):
        scenery.rock((x, y, .17 + (.05 if i == 3 else 0)), .062, (1.1, .95, .8), i, "#8a867e")


# Nome, como desenhar e quanto o objeto desce abaixo da mão: serve também para apoiá-lo no chão.
BUCKET, BASKET = .74, .82
HELD = {
    "logs": (shoulder_logs, .052),
    "bucket_empty": (lambda: held(lambda: scenery.bucket(False), BUCKET, .37 * BUCKET), .37 * BUCKET),
    "bucket_full": (lambda: held(lambda: scenery.bucket(True), BUCKET, .37 * BUCKET), .37 * BUCKET),
    "waterskin": (lambda: held(scenery.waterskin, .9, .33 * .9), .33 * .9),
    **{name: (lambda build=build: held(build, BASKET, .12), .12) for name, build in (
        ("basket_empty", lambda: scenery.basket(False)), ("basket", scenery.basket), ("fish_basket", scenery.fish_basket),
        ("eggs", scenery.eggs), ("stones", basket_of_stones), ("corn", scenery.corn_basket), ("seeds", lambda: scenery.corn_basket(True)))},
    "pouch": (lambda: held(scenery.pouch, 1.0, .3), .3),
    "barrel": (lambda: held(scenery.barrel, .78, .14), .14),
    "meat": (lambda: held(scenery.meat, 1.0, .03), .03),
    "hide": (lambda: held(scenery.hides, .62, .06), .06),
    **{kind: (lambda kind=kind, aim=aim: tool(kind, Vector((0, 0, 0)), Vector(aim).normalized()), .02) for kind, aim in (
        ("axe", (1, 0, -.3)), ("hammer", (1, 0, -.35)), ("spear", (.18, 0, 1)), ("rod", (.5, 0, 1)), ("hoe", (.35, 0, 1)),
        # Varrendo, a ponta vai e volta pelo chão.
        ("broom", (.3, 0, 1)), ("torch", (.35, 0, 1)))},
    **{f"broom_{i}": (lambda aim=aim: tool("broom", Vector((0, 0, 0)), Vector(aim).normalized()), .02) for i, aim in enumerate(((.25, 0, -1), (.5, .2, -.9), (.75, 0, -.8)))},
}
HELD_SIZE = (84, 84, 42, 48)


def draw_held(folder):
    """Folha do que se leva nas mãos, na mesma vista das pessoas; a origem de cada quadro é a mão."""
    shots = {}
    for name, (build, drop) in HELD.items():
        for back in (False, True):
            shot = folder / f"held_{'back_' if back else ''}{name}.png"
            reset(48)
            build()
            turn_all(BACK if back else FRONT)
            render(shot, *HELD_SIZE)
            image = Image.open(shot)
            shots[("back_" if back else "") + name] = image, image.getchannel("A").point(lambda a: 255 * (a > 5)).getbbox(), drop * HEIGHT * SCALE
    sheet, layout, x, y, shelf = Image.new("RGBA", (1024, 1024)), {}, GAP, GAP, 0
    for name, (image, box, drop) in sorted(shots.items(), key=lambda s: s[1][1][1] - s[1][1][3]):
        w, h = box[2] - box[0], box[3] - box[1]
        if x + w + GAP > sheet.width:
            x, y, shelf = GAP, y + shelf + GAP, 0
        sheet.paste(image.crop(box), (x, y))
        layout[name] = [x, y, w, h, HELD_SIZE[2] * SCALE - box[0], HELD_SIZE[3] * SCALE - box[1], round(drop, 1)]
        x, shelf = x + w + GAP, max(shelf, h)
    sheet.crop((0, 0, sheet.width, y + shelf + GAP)).save(OUT / "held.png")
    HELD_LAYOUT.write_text("{\n" + ",\n".join(f"  {json.dumps(n)}: {json.dumps(v)}" for n, v in layout.items()) + "\n}\n")


def write_looks():
    """As cores de pele e de cabelo, que o jogo usa para o filho puxar aos pais; as aparências grisalhas são só de adultos e idosos."""
    def is_gray(look):
        r, g, b = (int(look["hair"][i:i + 2], 16) / 255 for i in (1, 3, 5))
        return max(r, g, b) - min(r, g, b) < .06 and r > .45

    colors = [dict(skin=look["skin"], hair=look["hair"], isGray=is_gray(look)) for look in LOOKS]
    HELD_LAYOUT.with_name("looks.json").write_text("[\n" + ",\n".join(f"  {json.dumps(look)}" for look in colors) + "\n]\n")


if __name__ == "__main__":
    write_looks()
    with tempfile.TemporaryDirectory() as temporary:
        draw_held(Path(temporary))
