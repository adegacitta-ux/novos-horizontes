#!/usr/bin/env python3
"""Leva para o 3D as construções, os bichos e os objetos que tools/art já monta para os desenhos em 2D.

A forma é a mesma; a cor, a mancha e o relevo de cada peça vão nos vértices, para o jogo desenhar tudo com um material só
(assets/world3d/shaders/worn.gdshader). Os modelos saem em metros, com a frente dos bichos e do barco para -y.
Uso: python3 tools/art3d/things.py [nomes...]. Precisa dos pacotes bpy e pillow.
"""
import math
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "art"))
import blender_kit
import landscape
import render_people as people
import render_scenery as scenery
from mathutils import Matrix, Vector

from kit import write_primitives

OUT = Path(__file__).resolve().parents[2] / "assets" / "world3d" / "models"

# Lado de uma célula do mapa, em metros; igual ao de Ground3D.
CELL = 1.75
SURFACES = {}


def material(color, vary=.25, scale=12.0, rough=.9, bump=.2, stretch=(1, 1, 1), top=None, use_tone=False):
    """No lugar do material do Blender, guarda o que ele descreve."""
    key = f"s{len(SURFACES)}"
    for name, known in SURFACES.items():
        if known == (color, vary, scale, rough, bump, stretch):
            return bpy.data.materials.get(name) or bpy.data.materials.new(name)
    SURFACES[key] = (color, vary, scale, rough, bump, stretch)
    return bpy.data.materials.new(key)


def plain_ball(center, radius, mat, squash=(1, 1, 1), rough=0.0, seed=0, detail=3):
    """As bolas pequenas não precisam de tantas faces no jogo."""
    size = radius if radius < 1 else STONE["size"]
    return BALL(center, radius, mat, squash, rough, seed, min(detail, 1 if size < .025 or STONE["is_wall"] else 2 if size < .13 else 3 if size < .3 else 4))


def plain_rock(center, radius, *rest):
    """A rocha nasce de uma esfera de raio 1; guarda o tamanho final para plain_ball."""
    STONE["size"] = radius
    return ROCK(center, radius, *rest)


def plain_bevel(thing, width=.008, segments=2):
    return BEVEL(thing, width, 1)


# As pedras de uma parede são muitas, uma encostada na outra: bastam poucas faces em cada uma.
STONE = {"size": 1, "is_wall": False}
# Aspereza de uma peça debaixo de um telhado, encolhida para a ponta baixa da escala: o material não põe neve nela.
SHELTERED = .05
BALL, BEVEL, ROCK = blender_kit.ball, blender_kit.bevel, scenery.rock
scenery.rock = plain_rock
for module in (blender_kit, landscape, scenery, people):
    module.material, module.ball, module.bevel = material, plain_ball, plain_bevel


def gather(move):
    """Junta a cena em uma malha: posição, normal, lugar na mancha, cor com o quanto varia, e aspereza com relevo."""
    bpy.context.view_layer.update()
    graph = bpy.context.evaluated_depsgraph_get()
    columns = []
    for thing in [o for o in bpy.context.scene.objects if o.type == "MESH"]:
        data = thing.evaluated_get(graph).to_mesh()
        data.calc_loop_triangles()
        if not data.loop_triangles:
            continue
        color, vary, scale, rough, bump, stretch = SURFACES[data.materials[0].name]
        local = np.array([v.co for v in data.vertices])
        loops = np.array([t.vertices for t in data.loop_triangles]).reshape(-1)
        smooth = np.repeat([t.use_smooth for t in data.loop_triangles], 3)
        flat = np.repeat([t.normal for t in data.loop_triangles], 3, 0)
        normal = np.where(smooth[:, None], np.array([v.normal for v in data.vertices])[loops], flat)
        # A mancha se projeta pelo lado para o qual a face mais olha, no espaço da própria peça.
        spread = local[loops] * np.array(stretch) * scale / 8
        side = np.abs(flat).argmax(1)
        uv = np.stack([np.where(side == 0, spread[:, 1], spread[:, 0]), np.where(side == 2, spread[:, 1], spread[:, 2])], 1)
        matrix = np.array(move @ thing.matrix_world)
        turn = np.linalg.inv(matrix[:3, :3]).T
        points = local[loops] @ matrix[:3, :3].T + matrix[:3, 3]
        normal = normal @ turn.T
        if np.linalg.det(matrix[:3, :3]) < 0:
            order = np.arange(len(loops)).reshape(-1, 3)[:, ::-1].reshape(-1)
            points, normal, uv = points[order], normal[order], uv[order]
        normal /= np.maximum(np.linalg.norm(normal, axis=1, keepdims=True), 1e-9)
        count = len(points)
        shade = np.tile([*np.sqrt(blender_kit.linear(color)), min(vary, 1)], (count, 1))
        columns.append(np.concatenate([points, normal, uv, shade, np.tile([rough * (SHELTERED if thing.get("sheltered") else 1), min(bump, 1)], (count, 1))], 1))
    corners = np.concatenate(columns)
    _, first, index = np.unique(np.round(corners, 4), axis=0, return_index=True, return_inverse=True)
    return corners[first], index.reshape(-1, 3)


# Plantas de folha fina, que se veem dos dois lados e balançam.
STALKS = ("dune_grass", "fern", "reeds", "edge_grass", "bramble")


def save(name, move=Matrix.Identity(4)):
    corners, faces = gather(Matrix.Scale(CELL, 4) @ move)
    if name.startswith("held_"):
        # O que vai na mão é pequeno: manchas largas o deixariam sujo.
        corners[:, 11] *= .4
        if name in ("held_cup", "held_food"):
            corners[:, 8:11] *= .8
    surface = "stalk" if name.startswith(STALKS) else "critter" if name in landscape.CREATURES else "worn"
    write_primitives({surface: dict(points=corners[:, :3], normals=corners[:, 3:6], uvs=corners[:, 6:8], colors=corners[:, 8:12], extra=corners[:, 12:14], faces=faces)},
                     OUT / f"{name}.glb")
    print(name, len(faces), flush=True)


def grown(across, up):
    return Matrix.Diagonal((across, across, up, 1))


# O que cresce por causa da porta segue a mesma lista das imagens do 2D.
def sized(name):
    return grown(*scenery.size_of(name))


STOREHOUSE, TENT, CABIN, DWELLING = (sized(name) for name in ("storehouse", "tent_", "cabin_", "dw_"))
TO_FRONT = Matrix.Rotation(math.radians(-135), 4, "Z")
HALF_TURN = Matrix.Rotation(math.pi, 4, "Z")
# As pessoas são montadas de frente para +x, com o lado direito em +y.
PERSON_TO_FRONT = Matrix(((0, -1, 0, 0), (-1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))


def tool(kind):
    """Ferramenta deitada para a frente a partir da mão; a pose a aponta."""
    return lambda: people.tool(kind, Vector((0, 0, 0)), Vector((1, 0, 0)))


MODELS = {
    **{f"tent_{i}": (lambda i=i: scenery.tent(i), TENT) for i in range(6)},
    **{f"tent_work_{i}": (lambda i=i: scenery.tent(0, i), TENT) for i in range(3)},
    **{f"cabin_{i}": (lambda i=i: scenery.cabin(i), CABIN) for i in range(6)},
    **{f"cabin_work_{i}": (lambda i=i: scenery.cabin(0, i), CABIN) for i in range(3)},
    **{f"dw_{form}_work_{i}": (lambda form=form, i=i: scenery.dwelling_works(form, i), DWELLING) for form in ("simple", "family") for i in range(3)},
    **{f"dw_{a}_walls": (lambda a=a: scenery.dwelling(a, "board", ("walls",)), DWELLING) for a in scenery.FORMS},
    **{f"dw_{a}_trim": (lambda a=a: scenery.dwelling(a, "board", ("trim",)), DWELLING) for a in scenery.FORMS},
    **{f"dw_{a}_{b}": (lambda a=a, b=b: scenery.dwelling(a, b, ("roof",)), DWELLING) for a in scenery.FORMS for b in scenery.ROOFS},
    **{f"dw_{a}_patch": (lambda a=a: scenery.dwelling(a, "thatch", ("patch",)), DWELLING) for a in scenery.FORMS},
    "trade_sign": (scenery.trade_sign, None),
    "storehouse": (scenery.storehouse, STOREHOUSE),
    **{f"storehouse_work_{i}": (lambda i=i: scenery.storehouse(i), STOREHOUSE) for i in range(6)},
    "workbench": (scenery.workbench, sized("workbench")), **{f"workbench_work_{i}": (lambda i=i: scenery.workbench(i), sized("workbench")) for i in range(2)},
    "tool_rack": (scenery.tool_rack, sized("workbench")), **{f"rack_{kind}": (lambda kind=kind: scenery.racked(kind), sized("workbench")) for kind in scenery.RACKED},
    "seat_log": (scenery.seat_log, None),
    "benches": (scenery.benches, grown(1, 1.35)), **{f"benches_work_{i}": (lambda i=i: scenery.benches(i), grown(1, 1.35)) for i in range(2)},
    "market": (scenery.market, sized("market")), **{f"market_work_{i}": (lambda i=i: scenery.market(i), sized("market")) for i in range(2)},
    "workshop": (scenery.workshop, sized("workshop")), **{f"workshop_work_{i}": (lambda i=i: scenery.workshop(i), sized("workshop")) for i in range(3)},
    "bank": (scenery.bank, sized("bank")), **{f"bank_work_{i}": (lambda i=i: scenery.bank(i), sized("bank")) for i in range(3)},
    "workblock": (scenery.workblock, grown(1, 1.25)),
    "board": (scenery.board, sized("board")), **{f"board_{i}": (lambda i=i: scenery.board(sheets=i), sized("board")) for i in range(1, 4)}, **{f"board_work_{i}": (lambda i=i: scenery.board(i), sized("board")) for i in range(2)},
    "bench": (lambda: scenery.bench(True), None),
    **{name: (getattr(scenery, name), None) for name in ("home_rug", "home_line", "sapling", "stump", "rock_large", "rock_small", "barrel", "basket", "fish_basket",
                                                         "logs", "stones", "hides", "eggs", "meat", "fish", "grave", "pebbles", "fire_ring", "fire_work", "camp_mark", "berry")},
    "tent_ground": (lambda: scenery.tent(0, -1), TENT),
    "home_garden": (scenery.home_garden, None), "home_garden_winter": (lambda: scenery.home_garden(True), None),
    "torch": (scenery.torch, grown(1, 1.25)), "torch_work": (lambda: scenery.torch(0), grown(1, 1.25)),
    "boat": (scenery.boat, HALF_TURN), "boat_adrift": (scenery.boat_adrift, HALF_TURN),
    **{f"wreck_{i}": (lambda i=i: scenery.wreck(i), HALF_TURN) for i in range(3)}, **{f"wreck_{i}_bare": (lambda i=i: scenery.wreck(i, True), HALF_TURN) for i in (1, 2)}, "vow": (scenery.vow, None),
    "relic_paper_sand": (lambda: scenery.relic_paper(True), None), **{name: (getattr(scenery, name), None) for name in ("relic_paper", "relic_crate", "relic_prow", "relic_board")}, "reef": (scenery.reef, HALF_TURN),
    **{f"field_soil_{i}": (lambda i=i: scenery.soil(i), None) for i in range(3)},
    **{f"corn_{i}{'b' if seed else ''}": (lambda i=i, seed=seed: scenery.corn(i, seed), sized("corn_")) for i in range(4) for seed in (0, 1)},
    **{f"field_{name}": (lambda part=part: scenery.field_fence(part), grown(1, 1.1)) for name, part in (("back", "back"), ("front", "front"), ("work_0", 0), ("work_1", 1))},
    "corn": (scenery.corn_basket, None),
    **{f"{name}_{part}": (lambda p=is_pig, part=part: scenery.pen(p, part), None)
       for name, is_pig in (("hen_house", False), ("pig_pen", True)) for part in ("back", "front", 0, 1)},
    **{name: (lambda build=build, plumage=plumage: build(0, *plumage), TO_FRONT) for name, build, plumage in (
        ("rabbit", scenery.rabbit, ()), ("boar", scenery.boar, ()), ("wolf", scenery.wolf, ()), ("pig", scenery.pig, ()),
        ("hen", scenery.hen, ()), ("hen_pale", scenery.hen, ("#b9a98c", "#6b5f50")))},
    **{f"{name}_down": (lambda animal=animal, lift=lift: scenery.fallen(animal, lift), TO_FRONT) for name, animal, lift in (("rabbit", scenery.rabbit, .09), ("boar", scenery.boar, .24))},
    **{f"{name}_dressed": (lambda big=big: scenery.dressed(big), None) for name, big in (("rabbit", False), ("boar", True))},
    "stretched_hide": (scenery.stretched_hide, None), "wolf_den": (scenery.wolf_den, None), "street_sign": (scenery.street_sign, None),
    **{name: (build, None) for name, (*_, build) in landscape.PLANTS.items()},
    **{name: (build, TO_FRONT) for name, (*_, build) in landscape.CREATURES.items()},
    **{f"held_{kind}": (tool(kind), PERSON_TO_FRONT) for kind in ("hammer", "axe", "spear", "rod", "hoe", "broom", "torch", "cup", "food", "charcoal", "knife", "scraper", "needle")},
    **{f"held_{name}": (build, PERSON_TO_FRONT) for name, (build, _) in people.HELD.items() if name not in ("axe", "hammer", "spear", "rod", "hoe", "torch") and not name.startswith("broom")},
    "litter_a": (lambda: scenery.litter(5), None), "litter_b": (lambda: scenery.litter(8), None),
}

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    # Blender keeps its own flags in sys.argv; model names follow the "--" separator.
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    for wanted in arguments or MODELS:
        build, move = MODELS[wanted]
        bpy.ops.wm.read_factory_settings(use_empty=True)
        SURFACES.clear()
        STONE["is_wall"] = wanted.startswith("dw_")
        build()
        save(wanted, move or Matrix.Identity(4))
