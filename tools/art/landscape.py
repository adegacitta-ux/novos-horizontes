"""Plantas e bichos que só dão vida à paisagem: a costa, a mata e a lagoa. Não têm regra no jogo.

Cada um é montado uma vez e serve ao 2D (render_scenery.py) e ao 3D (tools/art3d/things.py). Os bichos olham para a direita da tela
e são um pouco maiores que os de verdade, para se verem com a câmera do jogo.
"""
from blender_kit import *


def ahead(rise=0.0):
    """Lugar a partir do bicho: para a frente, para o lado e para cima."""
    f, s = Vector((.7071, .7071, 0)), Vector((.7071, -.7071, 0))
    return lambda a, b, z: f * a + s * b + Vector((0, 0, z + rise))


def blades(seed, colors, count, spread, tall, wide, lean, wind=(0, 0)):
    """Folhas compridas que saem de um pé e se curvam; cada cor é uma malha."""
    rng = random.Random(seed)
    for color in colors:
        vertices, faces = [], []
        for _ in range(count // len(colors)):
            a, r = rng.uniform(0, math.tau), spread * math.sqrt(rng.random())
            foot = Vector((r * math.cos(a), r * math.sin(a), 0))
            high = rng.uniform(*tall)
            way = Vector((math.cos(a), math.sin(a), 0)) * rng.uniform(.3, 1) * lean * high + Vector((*wind, 0)) * high
            turn = rng.uniform(0, math.pi)
            side = Vector((math.cos(turn), math.sin(turn), 0)) * wide * rng.uniform(.7, 1.2)
            k = len(vertices)
            for t, thin in ((0, 1), (.4, 1), (.75, .75)):
                p = foot + way * t * t + Vector((0, 0, high * (t - .18 * t * t * lean)))
                vertices += [p - side * thin, p + side * thin]
            vertices.append(foot + way + Vector((0, 0, high * (1 - .3 * lean))))
            faces += [(k, k + 1, k + 3, k + 2), (k + 2, k + 3, k + 5, k + 4), (k + 4, k + 5, k + 6)]
        mesh(vertices, faces, material(color, .15, 5, bump=0))


def dune_grass(seed):
    """Capim de duna: touceira rala, cor de palha, penteada pelo vento do mar."""
    blades(seed, ("#8d8a58", "#a39a68", "#6f7449"), 60, .11, (.16, .34), .006, .55, (.22, .22))
    if seed == 1:
        ear = material("#b8a878", .2, 20, bump=0)
        for x, y, high in ((-.03, .02, .36), (.05, -.03, .4)):
            tube([(x, y, 0), (x + .03, y + .03, high * .7), (x + .09, y + .09, high)], [.004, .003, .003], ear, 5)
            tube([(x + .075, y + .075, high * .93), (x + .1, y + .1, high * 1.04), (x + .14, y + .14, high * 1.1)], [.003, .009, .002], ear, 6)


def fern(seed):
    """Samambaia: folhas em arco, com folhinhas dos dois lados que diminuem até a ponta."""
    rng = random.Random(seed)
    shades = [([], []) for _ in range(3)]
    for i in range(9):
        vertices, faces = shades[i % 3]
        a, long = math.tau * i / 9 + rng.uniform(-.25, .25), rng.uniform(.2, .3)
        out, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        rise = rng.uniform(.14, .21)
        at = lambda t: out * long * t + Vector((0, 0, .015 + rise * math.sin(min(1, t * 1.15) * 2.3)))
        for j in range(11):
            t = .14 + .86 * j / 11
            wide = .085 * math.sin(math.pi * min(1, .25 + .75 * t)) + .012
            for s in (-1, 1):
                k, p = len(vertices), at(t)
                vertices += [p, at(t + .075), p + side * s * wide + out * .03 - Vector((0, 0, wide * .35))]
                faces.append((k, k + 1, k + 2))
    for (vertices, faces), color in zip(shades, ("#4d6233", "#5d713a", "#425530")):
        mesh(vertices, faces, material(color, .2, 6, bump=0))


def mushrooms(tan=True):
    """Cogumelos do chão da mata, de chapéu pardo ou avermelhado; ninguém os colhe."""
    cap, stem = material("#96694a" if tan else "#8c3f2c", .25, 14, .6, bump=.1), material("#c9bb9f", .15, 12, bump=.1)
    for x, y, tall, wide in ((0, 0, .1, .05), (.07, -.035, .07, .036), (-.055, -.05, .05, .028), (.015, .075, .062, .032)):
        tube([(x, y, 0), (x + .004, y, tall * .6), (x, y, tall)], [.014 * wide / .036, .01 * wide / .036, .009 * wide / .036], stem, 7)
        tube([(x, y, tall * .88), (x, y, tall * .93), (x, y, tall + wide * .32), (x, y, tall + wide * .62)], [wide * .8, wide, wide * .78, wide * .15], cap, 10)


def fallen_log():
    """Tronco caído há muito tempo: casca gasta, musgo em cima e fungos do lado."""
    wood, heart = material("#5b4a3a", .35, 9, bump=.7, stretch=(1, 1, 4)), material("#8a7355", .3, 20, bump=.3)
    along = Vector((.94, .34, 0))
    path = [along * a + Vector((0, 0, z)) for a, z in ((-.5, .085), (-.25, .09), (.05, .085), (.3, .078), (.46, .07))]
    tube(path, [.092, .088, .08, .07, .062], wood, 12, cap=False)
    for end, inside, r in ((path[0], along, .086), (path[-1], -along, .056)):
        tube([end + inside * .012, end + inside * .02], r, heart, 12)
    tube([path[2], path[2] + Vector((.02, -.1, .09)), path[2] + Vector((.05, -.16, .17))], [.03, .02, .012], wood, 7)
    moss = material("#5a6b38", .35, 22, bump=.5)
    for i in range(9):
        a = -.42 + .095 * i
        ball(along * a + Vector((.34, -.94, 0)) * (.03 * math.sin(i * 2.3)) + Vector((0, 0, .168 - .05 * abs(a))), .05 - .012 * (i % 3), moss, (1.5, 1.2, .55), .3, i, 2)
    shelf = material("#b59a72", .3, 25, bump=.2)
    for a, z, r in ((-.3, .1, .045), (-.22, .07, .035), (-.13, .11, .03), (.14, .08, .036)):
        ball(along * a + Vector((.34, -.94, 0)) * .075 + Vector((0, 0, z)), r, shelf, (1, 1, .3), detail=2)


def edge_grass(seed):
    """Capim alto da beira da mata, com panículas claras: o meio do caminho entre as árvores e a relva."""
    blades(seed, ("#5f6a37", "#767a45", "#8b8550"), 54, .15, (.16, .36), .007, .5, (.06, .06))
    rng = random.Random(seed + 11)
    stalk, ear = material("#857f50", .2, 10, bump=0), material("#a08f63", .3, 30, bump=.2)
    for _ in range(5):
        a, r, high = rng.uniform(0, math.tau), rng.uniform(.02, .13), rng.uniform(.36, .5)
        foot = Vector((r * math.cos(a), r * math.sin(a), 0))
        top = foot * 1.8 + Vector((.03, .03, high))
        tube([foot, (foot + top) / 2, top], [.004, .003, .002], stalk, 4)
        tube([foot.lerp(top, .72), foot.lerp(top, .84), top], [.003, .011, .002], ear, 5)


def bramble(seed):
    """Moita baixa de ramos arqueados, sem fruta, que fecha a beira da mata."""
    rng = random.Random(seed)
    cane = material("#5a4433", .3, 12, bump=0)
    shades = [([], []) for _ in range(3)]
    for i in range(11):
        a, long, high = math.tau * i / 11 + rng.uniform(-.3, .3), rng.uniform(.17, .32), rng.uniform(.13, .27)
        out = Vector((math.cos(a), math.sin(a), 0))
        at = lambda t: out * long * t + Vector((0, 0, high * math.sin(min(1, t * 1.05) * 2.75)))
        tube([at(t) for t in (0, .3, .6, .95)], [.007, .006, .004, .002], cane, 4)
        for j in range(15):
            vertices, faces = shades[rng.randrange(3)]
            p = at(.16 + .82 * j / 14) + Vector([rng.uniform(-.03, .03) for _ in range(3)])
            turn, size = rng.uniform(0, math.tau), rng.uniform(.026, .046)
            long_side = Vector((math.cos(turn), math.sin(turn), rng.uniform(-.5, .2))) * size
            wide_side = Vector((-math.sin(turn), math.cos(turn), rng.uniform(-.2, .2))) * size * .55
            k = len(vertices)
            vertices += [p - long_side, p - wide_side, p + long_side, p + wide_side]
            faces.append((k, k + 1, k + 2, k + 3))
    for (vertices, faces), color in zip(shades, ("#46552f", "#566438", "#384727")):
        mesh(vertices, faces, material(color, .25, 6, bump=0))


def wrack(seed):
    """O que a maré deixa: algas escuras em tiras, gravetos e conchas, numa faixa que corre de um lado ao outro."""
    rng = random.Random(seed)
    shades = [([], []) for _ in range(3)]
    for i in range(46):
        vertices, faces = shades[i % 3]
        x, y, turn, long, wide = rng.uniform(-.42, .42), rng.gauss(0, .05), rng.gauss(0, .8), rng.uniform(.05, .11), rng.uniform(.012, .024)
        way, side = Vector((math.cos(turn), math.sin(turn), 0)), Vector((-math.sin(turn), math.cos(turn), 0))
        foot, bend, high = Vector((x, y, 0)), rng.uniform(-.035, .035), .006 + .0006 * i
        k = len(vertices)
        for t, thin in ((-1, .3), (-.3, 1), (.35, .9), (1, .25)):
            p = foot + way * long * t + side * bend * (1 - t * t) + Vector((0, 0, high + .014 * (1 - t * t)))
            vertices += [p - side * wide * thin, p + side * wide * thin]
        faces += [(k + j, k + j + 2, k + j + 3, k + j + 1) for j in (0, 2, 4)]
    for (vertices, faces), color in zip(shades, ("#5a5434", "#6a5636", "#4b4f33")):
        mesh(vertices, faces, material(color, .3, 14, .7, bump=0))
    twig, shell = material("#9c8c75", .25, 12, bump=.2), material("#c9bda6", .15, 20, bump=.1)
    for _ in range(3):
        x, turn = rng.uniform(-.3, .3), rng.uniform(-.7, .7)
        way = Vector((math.cos(turn), math.sin(turn), 0)) * rng.uniform(.06, .12)
        at = Vector((x, rng.uniform(-.06, .06), .02))
        tube([at - way, at + way], [.007, .004], twig, 5)
    for _ in range(4):
        ball(Vector((rng.uniform(-.38, .38), rng.uniform(-.09, .09), .008)), rng.uniform(.011, .017), shell, (1.2, 1, .5), detail=2)


def driftwood(seed):
    """Galho que o mar trouxe, liso e desbotado pelo sol, meio enterrado na areia."""
    wood = material("#a3937b", .25, 8, bump=.35, stretch=(1, 1, 4))
    bend = .05 if seed == 9 else -.06
    path = [Vector((-.38, 0, -.005)), Vector((-.15, bend, .035)), Vector((.12, bend * .6, .045)), Vector((.38, -bend, .025))]
    tube(path, [.03, .038, .032, .012], wood, 9)
    tube([path[1], path[1] + Vector((.07, .1, .05)), path[1] + Vector((.17, .16, .04))], [.02, .013, .005], wood, 6)
    if seed == 9:
        tube([path[2], path[2] + Vector((.06, -.08, .06)), path[2] + Vector((.15, -.12, .1))], [.018, .01, .004], wood, 6)


def reeds(seed):
    """Juncos e taboas da beira da lagoa, com a espiga marrom."""
    blades(seed, ("#66733f", "#7b7f49", "#525f37"), 30, .13, (.42, .8), .0085, .16)
    rng = random.Random(seed + 5)
    stalk, ear = material("#77784a", .2, 10, bump=0), material("#4f3524", .25, 30, bump=.3)
    for _ in range(4):
        a, r, high = rng.uniform(0, math.tau), rng.uniform(.03, .12), rng.uniform(.62, .84)
        foot = Vector((r * math.cos(a), r * math.sin(a), 0))
        top = foot * 1.6 + Vector((0, 0, high))
        tube([foot, (foot + top) / 2, top], [.006, .005, .003], stalk, 5)
        low = foot.lerp(top, .78)
        tube([low, low.lerp(top, .12), low.lerp(top, .62), low.lerp(top, .72)], [.006, .017, .017, .004], ear, 7)


def crab(frame):
    """Maria-farinha, o caranguejo claro que corre de lado na areia; na folha, o lado para onde ele corre é a direita da tela."""
    shell, leg, black = material("#c2a878", .2, 22, .7, bump=.2), material("#b08f5e", .2, 20, bump=0), material("#14110e", 0, 1, .2, bump=0)
    at = ahead()
    ball(at(0, 0, .06), .062, shell, (1.15, 1.15, .6), .06, 3)
    for a in (-.028, .028):
        tube([at(a, .05, .085), at(a * 1.15, .056, .122)], .006, leg, 5)
        ball(at(a * 1.15, .056, .128), .011, black, detail=2)
    for s in (-1, 1):
        for i, b in enumerate((-.045, -.01, .025)):
            step = .03 * (1 if (i + frame + (s > 0)) % 2 else -1)
            tube([at(s * .05, b, .055), at(s * .105, b * 1.7 + step * .4, .09), at(s * .15 + step * .5, b * 2.3 + step, .0)], [.011, .009, .004], leg, 5)
        big = 1.35 if s > 0 else .95
        elbow, hand = at(s * .085, .07, .06), at(s * .055, .115, .055)
        tube([at(s * .045, .04, .055), elbow, hand], [.012, .014 * big, .012 * big], leg, 6)
        ball(hand, .022 * big, shell, (1.2, 1.2, .8), detail=2)
        for d in (-.012, .012):
            tube([hand, hand + at(d - s * .015, .042 * big, d * .4)], [.009, .002], shell, 5)


def wing(at, side, foot, tip, high, colors):
    """Asa aberta de um pássaro: do ombro à ponta, com a mão mais escura."""
    (a0, b0, z0), (long, reach) = foot, tip
    rows = [(0, .55, -.5), (.35, .75, -.75), (.7, .55, -.7), (1, -.15, -.35)]
    points = []
    for t, front, back in rows:
        for x in (front, back):
            points.append(at(a0 + long * x, side * (b0 + reach * t), z0 + high * t * (1.25 - .25 * t)))
    mesh(points[:6], [(0, 1, 3, 2), (2, 3, 5, 4)], colors[0])
    mesh(points[4:], [(0, 1, 3, 2)], colors[1])


def wader(pose):
    """Piru-piru, ave preta e branca de bico vermelho que procura comida na beira do mar."""
    black, white, back = material("#26221f", .15, 14, bump=.2), material("#c9c4b6", .1, 14, bump=.2), material("#4d3f33", .2, 16, bump=.3)
    red, pink = material("#b5402a", .1, 9, .5, bump=0), material("#b08d80", .1, 9, bump=0)
    is_flying = pose.startswith("fly")
    at = ahead(-.1 if is_flying else 0)
    tube([at(-.17, 0, .17), at(-.1, 0, .175), at(0, 0, .172), at(.08, 0, .19), at(.12, 0, .215)], [.012, .046, .062, .05, .028], white, 12)
    tube([at(-.2, 0, .182), at(-.1, 0, .197), at(.02, 0, .2), at(.09, 0, .215)], [.012, .04, .053, .035], back, 10)
    if pose == "peck":
        neck, bill = at(.19, 0, .12), at(.235, 0, -.005)
    elif is_flying:
        neck, bill = at(.18, 0, .225), at(.29, 0, .215)
    else:
        neck, bill = at(.125, 0, .275), at(.23, 0, .262)
    tube([at(.06, 0, .19), at(.12, 0, .215) if pose != "peck" else at(.14, 0, .18), neck], [.048, .034, .028], black, 10)
    ball(neck, .033, black, (1.15, 1.15, 1), detail=2)
    tube([neck.lerp(bill, .22), neck.lerp(bill, .6), bill], [.011, .009, .003], red, 6)
    ball(neck + at(.012, .027, .008 + (.1 if is_flying else 0)), .008, red, detail=1)
    if is_flying:
        for s in (-1, 1):
            wing(at, s, (0, .035, .21), (.1, .27), .16 if pose == "fly_0" else -.11, (back, black))
        tube([at(-.1, 0, .15), at(-.24, 0, .16)], .006, pink, 5)
        return
    swing = .05 if pose == "step" else 0
    for b, d in ((-.022, swing), (.022, -swing)):
        tube([at(-.01, b, .13), at(-.005 + d * .4, b, .07), at(d, b, .006)], [.009, .006, .006], pink, 5)
        tube([at(d - .008, b, .004), at(d + .035, b, .004)], .006, pink, 5)


def songbird(pose):
    """Sabiá-laranjeira: costas pardas e barriga cor de ferrugem."""
    back, belly, bill = material("#5f5341", .2, 18, bump=.3), material("#a8602c", .15, 14, bump=.2), material("#a89048", .1, 9, bump=0)
    pale, black = material("#8d8168", .15, 14, bump=.1), material("#0e0c0a", 0, 1, .2, bump=0)
    is_flying = pose.startswith("fly")
    at = ahead(-.05 if is_flying else 0)
    lift = 0 if pose == "stand" else -.02
    tube([at(-.075, 0, .075), at(-.03, 0, .076), at(.03, 0, .082 + lift * .5), at(.065, 0, .1 + lift)], [.018, .038, .041, .022], belly, 11)
    tube([at(-.19, 0, .078 + (.012 if pose == "stand" else 0)), at(-.1, 0, .088), at(-.03, 0, .095), at(.045, 0, .112 + lift)], [(.016, .004), (.018, .012), (.033, .03), .025], back, 11)
    head = at(.075, 0, .128) if pose == "stand" else at(.1, 0, .105) if is_flying else at(.105, 0, .07)
    tube([at(.04, 0, .095 + lift), head], [.032, .026], pale, 9)
    ball(head, .029, back, (1.1, 1.1, 1), detail=2)
    beak = Vector((.7071, .7071, 0)) if pose != "peck" else Vector((.42, .42, -.8))
    tube([head + beak * .022, head + beak * .058], [.009, .002], bill, 6)
    ball(head + at(.012, .024, .006 + (.05 if is_flying else 0)), .006, black, detail=1)
    if is_flying:
        for s in (-1, 1):
            wing(at, s, (.01, .022, .1), (.065, .14), .09 if pose == "fly_0" else -.06, (back, pale))
        return
    for b in (-.034, .034):
        ball(at(-.025, b, .09), .042, back, (1.25, .35 if b > 0 else .35, .62), detail=2)
    for b in (-.014, .014):
        tube([at(0, b, .05), at(.006, b, .004), at(.026, b, .003)], .0045, bill, 5)


def butterfly(color):
    """Borboleta de asas abertas; o jogo as fecha e abre."""
    wings, edge = material(color, .15, 9, bump=0), material("#2b221b", .1, 9, bump=0)
    at = ahead()
    tube([at(-.028, 0, 0), at(0, 0, .002), at(.026, 0, .002)], [.003, .005, .003], edge, 5)
    for s in (-1, 1):
        for grow, z, mat in ((1, 0, edge), (.78, .002, wings)):
            lay = lambda a, b: at(a * grow + (0 if grow == 1 else .001), s * (.003 + b * grow), z)
            mesh([lay(.004, 0), lay(.045, .035), lay(.036, .066), lay(.004, .054)], [(0, 1, 2, 3)], mat)
            mesh([lay(.002, 0), lay(.002, .05), lay(-.026, .048), lay(-.038, .022)], [(0, 1, 2, 3)], mat)


def duck(pose):
    """Marreca de pé vermelho, de lagoa rasa. Nada com o ponto de apoio na linha da água; no segundo desenho, mergulha a cabeça."""
    brown, dark, cheek = material("#75583d", .25, 16, bump=.3), material("#3b2f26", .2, 16, bump=.2), material("#a8967a", .1, 12, bump=0)
    red, green = material("#a5402f", .1, 9, .5, bump=0), material("#33594d", .1, 8, .4, bump=0)
    at = ahead()
    if pose == "dabble":
        tube([at(-.13, 0, .15), at(-.06, 0, .1), at(.02, 0, .045), at(.06, 0, .012)], [.014, .05, .06, .035], brown, 12)
        tube([at(-.165, 0, .19), at(-.11, 0, .135), at(-.05, 0, .13)], [.004, .02, .03], dark, 8)
        for b in (-.035, .035):
            tube([at(-.05, b, .04), at(-.105, b * 1.2, .045)], [.009, .014], red, 5)
        return
    tube([at(-.19, 0, .075), at(-.12, 0, .045), at(0, 0, .035), at(.1, 0, .04), at(.15, 0, .06)], [.01, (.055, .04), (.082, .055), (.07, .055), .03], brown, 14)
    tube([at(-.21, 0, .088), at(-.1, 0, .085), at(.03, 0, .088)], [.008, (.045, .02), (.05, .018)], dark, 9)
    for b in (-.066, .066):
        ball(at(-.03, b, .06), .06, brown, (1.25, .45, .5), detail=2)
        ball(at(-.085, b * .95, .07), .026, green, (1.2, .4, .6), detail=2)
    tube([at(.11, 0, .06), at(.135, 0, .11), at(.14, 0, .15)], [.036, .026, .028], cheek, 9)
    ball(at(.148, 0, .165), .035, dark, (1.15, 1.15, .95), detail=2)
    for s in (-1, 1):
        ball(at(.152, s * .018, .152), .022, cheek, (1, .8, .8), detail=2)
    tube([at(.175, 0, .16), at(.205, 0, .15), at(.228, 0, .147)], [.012, (.012, .006), (.013, .004)], red, 7)


def frog(pose):
    """Rã da beira da lagoa, sentada ou no meio do salto."""
    skin, belly, black = material("#5b6b34", .3, 16, .5, bump=.2), material("#a39a6a", .15, 12, .5, bump=0), material("#12100c", 0, 1, .15, bump=0)
    at = ahead(0 if pose == "sit" else -.03)
    if pose == "sit":
        tube([at(-.06, 0, .025), at(-.02, 0, .042), at(.03, 0, .062), at(.075, 0, .058)], [.024, .042, .037, .014], skin, 11)
        ball(at(.03, 0, .042), .032, belly, (1, 1, .8), detail=2)
        for s in (-1, 1):
            tube([at(-.045, s * .03, .03), at(.0, s * .062, .034), at(-.05, s * .062, .01), at(.005, s * .076, .004)], [.018, .014, .009, .005], skin, 6)
            tube([at(.035, s * .03, .04), at(.045, s * .044, .018), at(.062, s * .048, .003)], [.01, .007, .005], skin, 5)
            ball(at(.045, s * .022, .088), .012, skin, detail=2)
            ball(at(.05, s * .029, .09), .0075, black, detail=1)
        return
    tube([at(-.06, 0, .05), at(-.01, 0, .058), at(.045, 0, .07), at(.085, 0, .072)], [.018, .035, .032, .012], skin, 11)
    for s in (-1, 1):
        tube([at(-.05, s * .02, .05), at(-.11, s * .045, .035), at(-.17, s * .035, .02), at(-.21, s * .045, .012)], [.016, .012, .008, .005], skin, 6)
        tube([at(.04, s * .025, .055), at(.075, s * .045, .035)], [.009, .005], skin, 5)
        ball(at(.055, s * .02, .096), .012, skin, detail=2)
        ball(at(.06, s * .026, .098), .0075, black, detail=1)


WINGS = {"butterfly_a": "#b98a35", "butterfly_b": "#b9b096", "butterfly_c": "#5f7f94"}

# Largura, altura e ponto que fica no chão, em pixels do jogo.
PLANTS = {
    **{f"dune_grass_{name}": (40, 34, 18, 26, lambda seed=seed: dune_grass(seed)) for seed, name in ((1, "a"), (2, "b"))},
    **{f"fern_{name}": (44, 34, 22, 20, lambda seed=seed: fern(seed)) for seed, name in ((3, "a"), (4, "b"))},
    "mushrooms_a": (20, 16, 10, 11, mushrooms), "mushrooms_b": (20, 16, 10, 11, lambda: mushrooms(False)),
    **{f"edge_grass_{name}": (44, 42, 22, 30, lambda seed=seed: edge_grass(seed)) for seed, name in ((11, "a"), (12, "b"))},
    **{f"bramble_{name}": (52, 40, 26, 25, lambda seed=seed: bramble(seed)) for seed, name in ((13, "a"), (14, "b"))},
    **{f"wrack_{name}": (68, 44, 34, 22, lambda seed=seed: wrack(seed)) for seed, name in ((15, "a"), (16, "b"))},
    **{f"driftwood_{name}": (64, 42, 32, 24, lambda seed=seed: driftwood(seed)) for seed, name in ((9, "a"), (10, "b"))},
    "fallen_log": (68, 44, 34, 28, fallen_log),
    **{f"reeds_{name}": (32, 50, 16, 40, lambda seed=seed: reeds(seed)) for seed, name in ((5, "a"), (6, "b"))},
}
CREATURES = {
    **{f"crab_{i}": (24, 18, 12, 12, lambda i=i: crab(i)) for i in range(2)},
    **{f"wader_{pose}": (40, 36, 19, 26, lambda pose=pose: wader(pose)) for pose in ("stand", "step", "peck", "fly_0", "fly_1")},
    **{f"songbird_{pose}": (28, 24, 15, 16, lambda pose=pose: songbird(pose)) for pose in ("stand", "peck", "fly_0", "fly_1")},
    **{name: (14, 10, 7, 5, lambda color=color: butterfly(color)) for name, color in WINGS.items()},
    **{f"duck_{pose}": (34, 26, 17, 17, lambda pose=pose: duck(pose)) for pose in ("swim", "dabble")},
    **{f"frog_{pose}": (24, 18, 13, 12, lambda pose=pose: frog(pose)) for pose in ("sit", "leap")},
}
