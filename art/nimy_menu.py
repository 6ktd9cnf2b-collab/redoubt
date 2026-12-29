# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Two canal views and the campaign postcard. No external images.
blender -b --factory-startup --python art/nimy_menu.py
Pass -- --proof for smaller test renders in build/.
"""
from pathlib import Path
from math import pi
from random import Random
import sys
import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import nimy
from canopy import crown, grasses
from workshop import ROOT, OUT, linear
from scenery import Scene

proof = '--proof' in sys.argv
folder = ROOT / 'build' if proof else OUT / 'Start'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 4 if proof else 22
scene.cycles.max_bounces = 4
scene.cycles.use_denoising = True
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG' if proof else 'WEBP'
scene.render.image_settings.color_mode = 'RGB'
scene.render.image_settings.quality = 94
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'AgX - Medium High Contrast'
scene.view_settings.exposure = .35
scene.world = bpy.data.worlds.new('Ciel')
scene.world.use_nodes = True
sky = scene.world.node_tree
background = sky.nodes.get('Background')
direction = sky.nodes.new('ShaderNodeTexCoord')
split = sky.nodes.new('ShaderNodeSeparateXYZ')
sky.links.new(direction.outputs['Normal'], split.inputs[0])
dawn = sky.nodes.new('ShaderNodeValToRGB')
dawn.color_ramp.elements[0].color = (1.28, 1.1, .81, 1)
dawn.color_ramp.elements[1].position = .32
dawn.color_ramp.elements[1].color = (.32, .51, .84, 1)
up = sky.nodes.new('ShaderNodeMath')
up.operation = 'ABSOLUTE'
sky.links.new(split.outputs[2], up.inputs[0])
sky.links.new(up.outputs[0], dawn.inputs[0])
sky.links.new(dawn.outputs[0], background.inputs[0])
background.inputs[1].default_value = .82
bpy.ops.object.light_add(type='SUN')
sun = bpy.context.object
sun.rotation_euler = Vector((.52, -.65, -.39)).to_track_quat('-Z', 'Y').to_euler()
sun.data.color = (1, .77, .44)
sun.data.energy = 4.9
sun.data.angle = .085
bpy.ops.object.camera_add()
cam = scene.camera = bpy.context.object


def material(name, colour):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shade = mat.node_tree.nodes.get('Principled BSDF')
    shade.inputs['Base Color'].default_value = (*linear(colour), 1)
    return mat, shade


paint, surface = material('Briques et bois', '938774')
tint = paint.node_tree.nodes.new('ShaderNodeVertexColor')
tint.layer_name = 'Tint'
paint.node_tree.links.new(tint.outputs[0], surface.inputs['Base Color'])
surface.inputs['Roughness'].default_value = .68
canal, water = material('Eau', '365f61')
water.inputs['Roughness'].default_value = .154
water.inputs['Metallic'].default_value = .24
nodes = canal.node_tree.nodes
links = canal.node_tree.links
wave = nodes.new('ShaderNodeTexNoise')
wave.inputs['Scale'].default_value = 5.3
wave.inputs['Detail'].default_value = 4
wave.inputs['Roughness'].default_value = .47
bump = nodes.new('ShaderNodeBump')
bump.inputs['Distance'].default_value = .15
bump.inputs['Strength'].default_value = .57
links.new(nodes.new('ShaderNodeTexCoord').outputs['Object'], wave.inputs[0])
links.new(wave.outputs[0], bump.inputs['Height'])
links.new(bump.outputs[0], water.inputs['Normal'])


# Reuse the same meshes as in the game. Work in Blender axes here.
def asset(build, *args):
    before = set(scene.objects)
    build(*args)
    obj, = set(scene.objects) - before
    obj.data.materials.append(paint)
    mesh = obj.data
    bpy.data.objects.remove(obj, do_unlink=True)
    return mesh


def place(mesh, x, y, z=0, angle=0, scale=1):
    obj = bpy.data.objects.new(mesh.name, mesh)
    scene.collection.objects.link(obj)
    obj.location = (x, y, z)
    obj.rotation_euler.z = angle
    obj.scale = (scale,)*3
    return obj


def banks():
    m = Scene('Rives', 1)
    for s in (-1, 1):
        m.bar((0, -.54, s*17.54), (130, .97, 30), '71733c')
        m.bar((0, -.074, s*3.04), (130, .11, 1.06), '92775a')
        m.bar((0, -.138, s*12.7), (2, .15, 20.5), '92775a')
        for k in range(-10, 11):
            x = k*3+1.49
            m.link((x, 0, s*3.61), (x, 1.38, s*3.61), .041, '483323', sides=9)
            m.bar((x, 1.31, s*3.61), (.053, .055, .39), '49392b')
            for d in (-1, 1):
                m.bar((x, 1.35, s*3.61+d*.142), (.039, .074, .039), 'ddd2af', roundness=8)
                for j in range(6):
                    def wire(i):
                        return (x+i*.5, 1.356-.014*i*(6-i), s*3.61+d*.142)
                    m.link(wire(j), wire(j+1), .003, '463f34')
    m.finish()


bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, -.42))
lake = bpy.context.object
lake.dimensions = (132, 5.23, .1)
lake.data.materials.append(canal)
place(asset(banks), 0, 0)
quay = asset(nimy.quay, 2)
houses = [asset(nimy.building, 2, i, 0) for i in range(3)]
trees = [asset(crown, i, 1) for i in range(4)]
rush = asset(grasses, 1)
rng = Random(23081914)
for s in (-1, 1):
    for k in range(-10, 11):
        place(quay, 4*k, s*2.52, angle=0 if s==1 else pi)
    for i in range(43):
        x = i-21+rng.uniform(-.046, .046)
        if -9 < s*x < -3.25:
            continue
        if abs(x) > 1.5 and abs(x+17) > 1.5:
            place(rng.choice(houses), x, s*rng.uniform(4.4, 4.8), angle=0 if s==1 else pi,
                  scale=rng.uniform(1, 1.1))
        for _ in range(4):
            place(rng.choice(trees), x+rng.random(), s*rng.uniform(5.5, 11),
                  angle=rng.random()*pi, scale=rng.uniform(.85, 2.45))
        if abs(x) > 1.6:
            place(rush, x, s*3.72, angle=rng.random()*pi, scale=.0068)
    for x in (-7.15, -3.27, 2.01, 3.14, 8.53):
        if s*x>0:
            place(rng.choice(trees), x, s*3.84, angle=rng.random()*pi, scale=1.18)
    for _ in range(126):
        x = rng.uniform(-12, 12)
        y = rng.uniform(12, 19)
        place(rng.choice(trees), x, y*s, -.2, angle=rng.random()*pi, scale=rng.uniform(1.7, 3.8))
        place(rng.choice(trees), (11+y)*s, x+(3 if x>0 else -3), -.2,
              angle=rng.random()*pi, scale=rng.uniform(1, 3.5))

barge = asset(nimy.barge, 2)
place(barge, -4.85, 1.94, -.325)
place(barge, -8.81, -1.72, -.338, -.12)
for side, index in [('Nimy', 1), ('Nimy-Feldgrau', 2)]:
    group = [place(asset(m, 2, index), 0, 0) for m in (nimy.support, nimy.span)]
    if index==1:
        engine = asset(nimy.locomotive, 2)
        rail = asset(nimy.rails, 2)
        group.append(place(engine, .5, 3.84, angle=pi))
        for s in (-1, 1):
            for i in range(15):
                group.append(place(rail, 0, s*(3+i)))
    cam.location = (5.8, -4.95, 2.51) if index==1 else (-5.35, 3.24, .69)
    aim = Vector((-.68, .18, .27) if index==1 else (.56, .63, .18))
    cam.rotation_euler = (aim-cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 33
    for wide in [False, True] if index==1 else [False]:
        scene.render.resolution_x, scene.render.resolution_y = (1672, 494) if wide else (2304, 1440)
        if proof:
            scene.render.resolution_percentage = 40
        name = side + ('-Ansicht' if wide else '')
        scene.render.filepath = str(folder / (name + ('.png' if proof else '.webp')))
        bpy.ops.render.render(write_still=True)
    for obj in group:
        bpy.data.objects.remove(obj, do_unlink=True)
