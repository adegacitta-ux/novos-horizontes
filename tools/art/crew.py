"""As pessoas do jogo em 3D, com roupa, rosto e dedos, postas em pose para os desenhos feitos no Blender.

As contas de cada osso são as de src/Presentation/World3D/Figure3D.cs. Medidas em metros; a frente da pessoa é o -y.
"""
import math

import bpy
from mathutils import Matrix, Vector

from blender_kit import OUT

MODELS = OUT.parent / "world3d" / "models"
HEIGHT, HIP, THIGH, SHIN, HIP_SIDE, ARM = 1.75, .515, .24, .23, .052, .165

# Cada material do modelo: aspereza, tamanho e força do relevo.
SURFACES = dict(skin=(.55, 60, .1), hair=(.5, 90, .5), cloth=(.95, 55, .5), worn=(.7, 30, .3))


def surface(name, number, dark):
    """As cores vêm gravadas nos vértices, com a raiz quadrada do valor de luz; a pele traz também o rosto da pessoa."""
    kind = name.split(".")[0]
    key = f"crew_{kind}_{number if kind == 'skin' else ''}_{dark}"
    if key in bpy.data.materials:
        return bpy.data.materials[key]
    rough, scale, bump = SURFACES.get(kind, (.8, 40, .3))
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    t = m.node_tree
    new, link = t.nodes.new, t.links.new
    shader = t.nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = rough
    shader.inputs["Specular IOR Level"].default_value = .25
    paint, square, shade = new("ShaderNodeVertexColor"), new("ShaderNodeMix"), new("ShaderNodeMix")
    paint.layer_name = "Color"
    for mix in (square, shade):
        mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
        mix.inputs["Factor"].default_value = 1
    if kind == "skin":
        face, tint = new("ShaderNodeTexImage"), new("ShaderNodeMix")
        face.image = bpy.data.images.load(str(MODELS.parent / "textures" / f"face_{number}.webp"))
        tint.data_type, tint.blend_type = "RGBA", "MULTIPLY"
        tint.inputs["Factor"].default_value = 1
        link(face.outputs[0], tint.inputs[6])
        link(square.outputs[2], tint.inputs[7])
        link(tint.outputs[2], shade.inputs[6])
        dark *= .64
    else:
        link(square.outputs[2], shade.inputs[6])
    link(paint.outputs[0], square.inputs[6])
    link(paint.outputs[0], square.inputs[7])
    shade.inputs[7].default_value = (dark, dark, dark, 1)
    link(shade.outputs[2], shader.inputs["Base Color"])
    where, grain, relief = new("ShaderNodeTexCoord"), new("ShaderNodeTexNoise"), new("ShaderNodeBump")
    grain.inputs["Scale"].default_value, grain.inputs["Detail"].default_value = scale, 4
    relief.inputs["Strength"].default_value, relief.inputs["Distance"].default_value = bump, .004
    link(where.outputs["Object"], grain.inputs["Vector"])
    link(grain.outputs["Fac"], relief.inputs["Height"])
    link(relief.outputs[0], shader.inputs["Normal"])
    return m


def at(front, side, high):
    return Vector((-side, -front, high))


def frame(up, front):
    """Giro que leva a pose de repouso (alto em z, frente em -y) a este alto e a esta frente."""
    up = up.normalized()
    front = (front - up * front.dot(up)).normalized()
    side = front.cross(up)
    return Matrix((side, front, up)).transposed() @ Matrix(((-1, 0, 0), (0, -1, 0), (0, 0, 1)))


def joint(start, end, first, second, hint):
    line = end - start
    far = min(line.length, (first + second) * .999)
    along = line.normalized()
    x = (first ** 2 - second ** 2 + far ** 2) / (2 * far)
    side = (hint - along * hint.dot(along)).normalized()
    return start + along * x + side * math.sqrt(max(0, first ** 2 - x * x)), start + along * far, side


def person(number, pose, place, heading, seat=0.0, curl=(.35, .35), elder=0.0, coat=None, thumb=None, dark=1.0):
    """
    Põe uma pessoa em cena. heading: para onde olha, em graus a partir de -y, contra o relógio. seat: altura do assento, em alturas da pessoa.
    curl: quanto cada mão se fecha. thumb: giro do polegar direito em relação à palma, para a pinça. Devolve o lugar da mão direita e da esquerda.
    """
    names = [MODELS / f"person_{number}.glb"] + ([MODELS / f"coat_{coat}.glb"] if coat else [])
    lean, sit = pose["lean"], pose.get("sit", False)
    hip = Vector((-lean * .35 - (.04 if sit else 0), 0, HIP - pose["crouch"] - .025 * min(1, pose["crouch"] * 12)))
    up = Vector((lean * 1.6, 0, 1)).normalized()
    ahead = Vector((up.z, 0, -up.x))
    spine = lambda front, side, high: at(*(hip + up * (high - HIP) + ahead * front + Vector((0, side, 0))))
    trunk = frame(at(*up), at(*ahead))
    head = trunk @ Matrix.Rotation(-pose["look"], 3, "Z") @ Matrix.Rotation(pose["nod"], 3, "X")
    move = Matrix.Translation(place) @ Matrix.Rotation(math.radians(heading), 4, "Z") @ Matrix.Scale(HEIGHT, 4)
    hands = []
    for path in names:
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.gltf(filepath=str(path))
        new = [o for o in bpy.context.scene.objects if o not in before]
        rig = next(o for o in new if o.type == "ARMATURE")
        rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}
        shoulder_side = rest["arm_l"].to_translation().x / HEIGHT if "arm_l" in rest else .103
        turns = dict(hips=(at(*hip), trunk), chest=(spine(0, 0, .6), trunk), head=(spine(0, 0, .875), head))
        for name, side, hand, foot, close in zip("rl", (1, -1), pose["hands"], pose["feet"], curl):
            shoulder = spine(0, side * shoulder_side, .79)
            elbow, wrist, back = joint(shoulder, at(*hand), ARM, ARM, at(-.7, side * .6, -.6))
            palm = frame(elbow - wrist, -back)
            turns[f"arm_{name}"] = shoulder, frame(shoulder - elbow, -back)
            turns[f"forearm_{name}"] = elbow, palm
            turns[f"hand_{name}"] = wrist, palm
            local = lambda bone: (rest[f"{bone}_{name}"].to_translation() - rest[f"hand_{name}"].to_translation()) / HEIGHT
            if f"fingers_{name}" in rest:
                knuckles = palm @ Matrix.Rotation(-side * close * 1.25, 3, "Y")
                knuckle = wrist + palm @ local("fingers")
                turns[f"fingers_{name}"] = knuckle, knuckles
                turns[f"tips_{name}"] = knuckle + knuckles @ (local("tips") - local("fingers")), knuckles @ Matrix.Rotation(-side * close * 1.45, 3, "Y")
                turns[f"thumb_{name}"] = wrist + palm @ local("thumb"), palm @ (thumb if thumb and side == 1 else Matrix.Rotation(side * close * .55, 3, Vector((.35 * side, -1, .35))))
            hands.append(move @ (wrist + palm @ Vector((0, 0, -.1))))
            start = at(*(hip + Vector((0, side * HIP_SIDE, 0))))
            knee, ankle, front = joint(start, at(foot[0] - .01, foot[1], foot[2] + .05 - seat), THIGH, SHIN, at(1, side * .12, .15))
            turns[f"thigh_{name}"], turns[f"shin_{name}"] = (start, frame(start - knee, front)), (knee, frame(knee - ankle, front))
            turns[f"foot_{name}"] = ankle, Matrix.Identity(3)
        for bone, (where, turn) in turns.items():
            if bone in rest:
                rig.pose.bones[bone].matrix = Matrix.Translation(where * HEIGHT) @ turn.to_4x4() @ Matrix.Translation(-rest[bone].to_translation()) @ rest[bone]
        for thing in new:
            if thing.type != "MESH":
                continue
            if thing.parent != rig and not any(m.type == "ARMATURE" for m in thing.modifiers):
                bpy.data.objects.remove(thing)
                continue
            for slot in thing.material_slots:
                slot.material = surface(slot.material.name, number, dark)
            keys = thing.data.shape_keys
            if keys and "elder" in keys.key_blocks:
                keys.key_blocks["elder"].value = elder
            if keys and "seated" in keys.key_blocks:
                keys.key_blocks["seated"].value = float(sit)
            if keys and "tucked" in keys.key_blocks:
                keys.key_blocks["tucked"].value = float(coat is not None)
        rig.matrix_world = move @ Matrix.Scale(1 / HEIGHT, 4)
    return hands
