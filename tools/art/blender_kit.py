"""Base dos desenhos em 3D: câmera isométrica do jogo, luz, materiais e formas simples.

Uma célula do mapa mede 1 e vira 64x32 pixels. O x do jogo é o x do Blender, e o y do jogo é o -y.
"""
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

OUT = Path(__file__).resolve().parents[2] / "assets" / "sprites"
SCALE = 4
PIXELS = 64 / math.sqrt(2)
HEIGHT = PIXELS * math.cos(math.radians(30))


def linear(color, amount=0.0):
    c = [int(color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    c = [v + ((1 if amount > 0 else 0) - v) * abs(amount) for v in c]
    return [((v + .055) / 1.055) ** 2.4 if v > .04045 else v / 12.92 for v in c]


def reset(samples=40):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 4
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.use_persistent_data = False
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (.74, .8, .92, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = .95
    # Sol à esquerda de quem olha, um pouco à frente do desenho.
    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy, sun.angle, sun.color = 4.6, .05, (1, .9, .74)
    lamp = bpy.data.objects.new("sun", sun)
    lamp.rotation_euler = Vector((1.0, .62, -.95)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(lamp)
    camera = bpy.data.cameras.new("c")
    camera.type = "ORTHO"
    scene.camera = bpy.data.objects.new("c", camera)
    scene.collection.objects.link(scene.camera)
    MATERIALS.clear()


def render(path, width, height, ax, ay):
    """Grava um quadro de width x height pixels do jogo, com o centro da célula em (ax, ay)."""
    scene = bpy.context.scene
    camera = scene.camera
    view = Vector((1, -1, 0)).normalized() * math.cos(math.radians(30)) + Vector((0, 0, .5))
    right = Vector((1, 1, 0)).normalized()
    up = view.cross(right)
    center = right * ((width / 2 - ax) / PIXELS) + up * ((ay - height / 2) / PIXELS)
    camera.location = center + view * 20
    camera.rotation_euler = (-view).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = max(width, height) / PIXELS
    scene.render.resolution_x, scene.render.resolution_y = width * SCALE, height * SCALE
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


MATERIALS = {}
WINTER = {"on": False}


def material(color, vary=.25, scale=12.0, rough=.9, bump=.2, stretch=(1, 1, 1), top=None, use_tone=False):
    """Superfície gasta: duas escalas de mancha e relevo. top cobre o que olha para cima (musgo, neve)."""
    top = "#e3e9ef" if WINTER["on"] else top
    key = (color, vary, scale, rough, bump, stretch, top, use_tone)
    if key in MATERIALS:
        return MATERIALS[key]
    m = bpy.data.materials.new(color)
    m.use_nodes = True
    t = m.node_tree
    new, link = t.nodes.new, t.links.new
    shader = t.nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = rough
    shader.inputs["Specular IOR Level"].default_value = .2
    where, mapping = new("ShaderNodeTexCoord"), new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = stretch
    link(where.outputs["Object"], mapping.inputs[0])
    grain = new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value, grain.inputs["Detail"].default_value = scale, 6
    link(mapping.outputs[0], grain.inputs["Vector"])
    ramp = new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = .32, .68
    ramp.color_ramp.elements[0].color = (*linear(color, -vary * 1.3), 1)
    ramp.color_ramp.elements[1].color = (*linear(color, vary * .7), 1)
    link(grain.outputs["Fac"], ramp.inputs[0])
    out = ramp.outputs[0]
    if use_tone:
        # Cada peça da malha tem o próprio tom, gravado nos vértices.
        tone, mix = new("ShaderNodeVertexColor"), new("ShaderNodeMix")
        tone.layer_name = "tone"
        mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
        mix.inputs["Factor"].default_value = 1
        link(out, mix.inputs[6])
        link(tone.outputs[0], mix.inputs[7])
        out = mix.outputs[2]
    if top:
        normal, split, cut, mix = new("ShaderNodeNewGeometry"), new("ShaderNodeSeparateXYZ"), new("ShaderNodeMapRange"), new("ShaderNodeMix")
        link(normal.outputs["Normal"], split.inputs[0])
        patch = new("ShaderNodeMath")
        patch.operation = "ADD"
        link(split.outputs[2], patch.inputs[0])
        link(grain.outputs["Fac"], patch.inputs[1])
        cut.inputs[1].default_value, cut.inputs[2].default_value = ((1.2, 1.32) if use_tone else (.98, 1.16)) if WINTER["on"] else (1.28, 1.45)
        link(patch.outputs[0], cut.inputs[0])
        mix.data_type = "RGBA"
        link(cut.outputs[0], mix.inputs["Factor"])
        link(out, mix.inputs[6])
        mix.inputs[7].default_value = (*linear(top), 1)
        out = mix.outputs[2]
    link(out, shader.inputs["Base Color"])
    if bump:
        relief = new("ShaderNodeBump")
        relief.inputs["Strength"].default_value, relief.inputs["Distance"].default_value = bump, .03
        link(grain.outputs["Fac"], relief.inputs["Height"])
        link(relief.outputs[0], shader.inputs["Normal"])
    MATERIALS[key] = m
    return m


def mesh(vertices, faces, mat, tones=None, smooth=False):
    """Malha a partir de pontos no espaço do Blender; tones dá um tom por vértice."""
    data = bpy.data.meshes.new("m")
    data.from_pydata([tuple(v) for v in vertices], [], faces)
    if tones is not None:
        layer = data.color_attributes.new("tone", "FLOAT_COLOR", "POINT")
        layer.data.foreach_set("color", np.concatenate([np.asarray(tones, dtype=float).reshape(-1, 3), np.ones((len(vertices), 1))], axis=1).ravel())
    if smooth:
        data.polygons.foreach_set("use_smooth", [True] * len(data.polygons))
    data.materials.append(mat)
    thing = bpy.data.objects.new("m", data)
    bpy.context.scene.collection.objects.link(thing)
    return thing


def bevel(thing, width=.008, segments=2):
    modifier = thing.modifiers.new("b", "BEVEL")
    modifier.width, modifier.segments = width, segments
    return thing


def box(center, size, mat, turn=0.0, tilt=None, soft=.008):
    """Caixa com quinas gastas; turn gira em torno da vertical, e tilt é a direção do comprimento (x)."""
    x, y, z = (s / 2 for s in size)
    points = [Vector((a, b, c)) for a in (-x, x) for b in (-y, y) for c in (-z, z)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    thing = mesh(points, faces, mat)
    thing.location = center
    if tilt is not None:
        thing.rotation_mode = "QUATERNION"
        thing.rotation_quaternion = Vector(tilt).to_track_quat("X", "Z")
    else:
        thing.rotation_euler = (0, 0, turn)
    return bevel(thing, soft)


def tube(path, radii, mat, sides=10, cap=True):
    """Tubo por uma lista de pontos; cada raio pode ser um número ou (largura, profundidade)."""
    path = [Vector(p) for p in path]
    vertices, faces = [], []
    for i, p in enumerate(path):
        along = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        a = along.cross(Vector((0, 0, 1)) if abs(along.z) < .95 else Vector((0, 1, 0))).normalized()
        b = along.cross(a)
        r = radii[i] if isinstance(radii, (list, tuple)) else radii
        ra, rb = r if isinstance(r, (list, tuple)) else (r, r)
        for k in range(sides):
            w = math.tau * k / sides
            vertices.append(p + a * math.cos(w) * ra + b * math.sin(w) * rb)
    for i in range(len(path) - 1):
        for k in range(sides):
            n = (k + 1) % sides
            faces.append((i * sides + k, i * sides + n, (i + 1) * sides + n, (i + 1) * sides + k))
    if cap:
        faces += [tuple(range(sides))[::-1], tuple(range((len(path) - 1) * sides, len(path) * sides))]
    return mesh(vertices, faces, mat, smooth=True)


def ball(center, radius, mat, squash=(1, 1, 1), rough=0.0, seed=0, detail=3):
    """Esfera deformada por ruído."""
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=detail, radius=1)
    thing = bpy.context.object
    for v in thing.data.vertices:
        k = 1 + rough * noise.noise(v.co * 1.7 + Vector((seed * 3.1, seed * 1.7, 0)))
        v.co = Vector([v.co[i] * squash[i] * radius * k for i in range(3)])
    thing.data.polygons.foreach_set("use_smooth", [True] * len(thing.data.polygons))
    thing.data.materials.append(mat)
    thing.location = center
    return thing
