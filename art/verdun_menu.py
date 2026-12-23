# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Blender -b --factory-startup --python art/verdun_menu.py -- path/to/front/captures
Input: our Metal close-ups of the Blender models, --front --vergleich --verdun
--aufnahme=user://. (French side, full resolution, without HUD).
"""
from pathlib import Path
import sys
import bpy

root = Path(__file__).resolve().parents[1]
captures = Path(sys.argv[sys.argv.index('--') + 1])
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 3
scene.cycles.use_denoising = False
scene.view_settings.view_transform = 'Standard'
scene.render.resolution_percentage = 100
bpy.ops.object.camera_add(location=(0, 0, 2))
scene.camera = bpy.context.object
scene.camera.data.type = 'ORTHO'
scene.camera.data.ortho_scale = 2
bpy.ops.mesh.primitive_plane_add()
paper = bpy.data.materials.new('Tirage')
paper.use_nodes = True
bpy.context.object.data.materials.append(paper)
nodes, links = paper.node_tree.nodes, paper.node_tree.links


def node(kind, **values):
    n = nodes.new('ShaderNode' + kind)
    for k, v in values.items():
        setattr(n, k, v)
    return n


def mix(mode, a, b, weight):
    n = node('MixRGB', blend_type=mode)
    for i, value in enumerate((weight, a, b)):
        if isinstance(value, bpy.types.NodeSocket):
            links.new(value, n.inputs[i])
        else:
            n.inputs[i].default_value = value
    return n.outputs[0]


uv = node('TexCoord').outputs['UV']
image = node('TexImage', extension='MIRROR')
mapping = node('Mapping')
links.new(uv, mapping.inputs[0])
links.new(mapping.outputs[0], image.inputs[0])
# Feather the shadow across the menu at the left of the print.
x = node('SeparateXYZ')
links.new(uv, x.inputs[0])
fade = node('ValToRGB')
fade.color_ramp.interpolation = 'EASE'
fade.color_ramp.elements[0].position = .26
fade.color_ramp.elements[1].position = .64
links.new(x.outputs[0], fade.inputs[0])
grain = node('TexNoise')
grain.inputs['Scale'].default_value = 720
links.new(uv, grain.inputs[0])
light = node('Emission')
links.new(light.outputs[0], nodes.get('Material Output').inputs[0])
for fort, name, wide in [('Souville', 'Verdun', False), ('Douaumont', 'Verdun-Feldgrau', False),
                         ('Douaumont', 'Verdun', True)]:
    image.image = bpy.data.images.load(str(captures / ('Verdun-' + fort + '.png')))
    scene.render.resolution_x, scene.render.resolution_y = (1524, 450) if wide else (2560, 1600)
    # The camera crops the square plane to the image ratio. Preserve
    # proportions and include the flag above the narrow panorama.
    ratio = image.image.size[0] / image.image.size[1]
    mapping.inputs['Location'].default_value = (0 if wide else -.20, (.57 if wide else .5) - ratio/2, 0)
    mapping.inputs['Scale'].default_value = (1, ratio, 1)
    source = image.outputs[0]
    toned = mix('MULTIPLY', source, (1, .9, .75, 1), .55)
    shadow = mix('MULTIPLY', toned, (.028, .035, .05, 1), 1)
    shadow = mix('ADD', shadow, (.005, .008, .012, 1), 1)
    print_color = toned if wide else mix('MIX', shadow, toned, fade.outputs[0])
    links.new(mix('OVERLAY', print_color, grain.outputs[0], .16), light.inputs[0])
    scene.render.image_settings.file_format = 'PNG' if wide else 'WEBP'
    scene.render.image_settings.quality = 94
    scene.render.image_settings.color_mode = 'RGB'
    folder = root / ('Game' if wide else 'Game/Workshop/Start')
    scene.render.filepath = str(folder / (name + ('.png' if wide else '.webp')))
    bpy.ops.render.render(write_still=True)
