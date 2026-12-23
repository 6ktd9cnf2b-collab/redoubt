# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Original field details in board units. Run in Blender, optionally with -- --proof."""
import math
from math import cos, sin, tau
from pathlib import Path
from random import Random
import sys
import bpy
import numpy as np
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from scenery import Scene, WOOD, GRASS, EARTH
from workshop import OUT, export, linear


def stalks(level, ripe):
    m = Scene(("Wheat" if ripe else "Oats")+"L", level)
    rng = Random(986)
    for i in range((8, 24, 46)[level]):
        x, z = rng.uniform(-.42, .42), rng.choice((-.255, -.085, .085, .255)) + rng.uniform(-.03, .03)
        h = rng.uniform(.097, .159)
        lean = rng.uniform(-.027, .031)
        base = Vector((x, -.014, z))
        tip = Vector((x+lean, h, z+.012))
        shaft = "be9950" if ripe else "828544"
        husk = "efcb78" if ripe else "b6af63"
        # Curving blade, tapered awn and paired kernels. Keep the low LOD sparse.
        for j in range(1+level):
            a = i*2.39+j*2.4
            side = Vector((cos(a), 0, sin(a)))*(.009 if level else .019)
            t = base.lerp(tip, .22*j)
            end = tip if j == 0 else t+Vector((.037*sin(a), .065, -.037*cos(a)))
            mid = t.lerp(end, .59)+Vector((0, .014 if j else 0, 0))
            ids = [m.vertex(p, linear(shaft), shade) for p, shade in
                   [(t-side*.41, .47), (t+side*.41, .47), (mid+side*.66, .84), (mid-side*.66, .82), (end, 1.15)]]
            m.face(ids[:4], GRASS)
            m.face(ids[2:], GRASS)
        if level:
            m.link(tip-Vector((0,.026,0)), tip+Vector((lean*.33,.017,.007)), .007, husk, GRASS)
        if m.fine:
            for j in range(4):
                p = tip+Vector((0,.008*j-.016,0))
                m.link(p, p+Vector(((-1)**j*.009,.019,.005)), .004, husk, GRASS)
    m.finish()


def wood(level, broken):
    m = Scene(("Splinter" if broken else "Pale")+"L", level)
    if broken:
        m.link((-.35,-.018,.087),(.27,.064,-.09),.068,'69513b',sides=5+level)
        for i in range(2+level*2):
            a = i*2.4
            m.link((.056,.03,-.023), (.16+.14*cos(a),.047+.066*abs(sin(a)),.24*sin(a)), .018,'77553a')
            m.link((.22,.056,-.08), (.28+.051*sin(a),.071+.026*cos(a),-.096+.03*sin(a)), .012,'d3aa74')
    else:
        for i in range(5):
            if i == 2:
                continue
            x = i*.18-.36
            h = (.227,.147,0,.087,.19)[i]
            m.bar((x,h*.5-.029,0),(.046,h+.076,.044),'775332',roll=.15*sin(i+1),edge=.003 if level else 0)
            if level:
                m.bar((x-h*.069*sin(i+1),h+.009,0),(.037,.013,.043),'b49165',roll=.26*cos(i))
        for x, angle in [(-.272, -.34),(.272,.29)]:
            m.bar((x,.117,0),(.36,.032,.029),'96754c',roll=angle)
            m.bar((x,.059,.011),(.34,.027,.02),'755033',roll=angle*.48)
    m.finish()


def texture():
    # Tileable, lightly wandering furrows and clods. RGB are relative height,
    # broken edges and stubble. The game supplies colour for each crop.
    n = 1024
    y, x = np.indices((n, n), dtype=np.float32)*tau/n
    rng = np.random.default_rng(411)
    fine = rng.random((n,n),dtype=np.float32)
    wave = 6*y+.31*np.sin(x*3+y*2)+.17*np.sin(7*x-y*3)+.09*np.cos(19*x+11*y)
    ridge = np.sin(wave)+.21*np.cos(2*wave+.8)
    clod = np.sin(x*27+y*22)*np.sin(x*31-y*38)+.48*np.cos(84*x+54*y)
    data = np.stack((.48+.32*ridge+.091*clod, .42+.21*clod+.34*(fine-.5),
                     .36+.29*np.sin(wave*2+.28*np.sin(x*47))+.38*fine, np.ones_like(x)), axis=-1)
    image = bpy.data.images.new("Furrows", width=n, height=n, alpha=False, is_data=True)
    image.pixels.foreach_set(np.clip(data,0,1).ravel())
    image.filepath_raw = str(OUT/"Furrows.png")
    image.file_format = "PNG"
    image.save()


def proof(name="Parcels"):
    scene = bpy.context.scene
    objs = sorted([obj for obj in scene.objects if obj.type=='MESH'], key=lambda obj: obj.name)
    mat = bpy.data.materials.new("Tint")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    tint = nodes.new("ShaderNodeVertexColor")
    tint.layer_name = 'Tint'
    mat.node_tree.links.new(tint.outputs[0],nodes.get("Principled BSDF").inputs['Base Color'])
    count = len(objs)//3
    for i, obj in enumerate(objs):
        obj.data.materials.append(mat)
        obj.location = ((i//3-(count-1)*.5)*1.31,(i%3-1)*1.25,0)
    bpy.ops.object.light_add(type='SUN', rotation=(.56,-.44,-.3))
    bpy.context.object.data.energy = 3.8
    bpy.ops.object.camera_add(location=(0,-6,5))
    camera = scene.camera = bpy.context.object
    camera.rotation_euler = (Vector((0,0,.12))-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO'
    camera.data.ortho_scale=max(5.5,count*1.35)
    scene.world=bpy.data.worlds.new("Overcast")
    scene.world.color=(.26,.28,.31)
    scene.render.engine='CYCLES'
    scene.cycles.samples=6
    scene.render.resolution_x=1800
    scene.render.resolution_y=920
    scene.render.filepath=str(OUT.parent.parent/"build"/(name+".png"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for level in range(3):
        for state in (False, True):
            stalks(level,state)
            wood(level,state)
    texture()
    export("Parcels.glb")
    if "--proof" in sys.argv:
        proof()
