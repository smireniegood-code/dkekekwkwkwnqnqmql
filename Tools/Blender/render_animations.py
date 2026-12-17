"""Render four phases of every production action for review contact sheets."""
import bpy
import math
import sys
from mathutils import Vector
from pathlib import Path

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
out = Path(next((a[6:] for a in args if a.startswith('--out=')), 'Reviews/animations/frames')).resolve()
samples = next((int(a[10:]) for a in args if a.startswith('--samples=')), 10)
resume = '--resume' in args
out.mkdir(parents=True, exist_ok=True)

s = bpy.context.scene
s.render.engine = 'CYCLES'
s.cycles.samples = 3
s.cycles.max_bounces = 2
s.cycles.use_denoising = True
s.render.resolution_x = 1280
s.render.resolution_y = 720
s.render.resolution_percentage = 100
s.view_settings.view_transform = 'Standard'
s.world = bpy.data.worlds.new('Midnight')
s.world.color = (.035, .052, .11)
bpy.ops.object.camera_add()
cam = s.camera = bpy.context.object
cam.data.type = 'ORTHO'


def light(loc, power, c):
    bpy.ops.object.light_add(type='AREA', location=loc)
    ob = bpy.context.object
    ob.data.energy = power
    ob.data.size = 2
    ob.data.color = c
    ob.rotation_euler = (Vector((0, 0, 1.4)) - ob.location).to_track_quat('-Z', 'Y').to_euler()


light((1, 2, 3), 85, (1, .9, .85))
light((-2, 1, 1.6), 50, (.64, .8, 1))
light((-.5, -1, 2), 90, (.4, .65, 1))


def shot(name, a=0, z=1.38, width=1.45):
    if resume and (out / (name + '.png')).stat().st_size > 0 if (out / (name + '.png')).exists() else False:
        return
    v = Vector((math.sin(a) * 3, math.cos(a) * 3, .1))
    cam.location = Vector((0, 0, z)) + v
    cam.rotation_euler = (-v).to_track_quat('-Z', 'Y').to_euler()
    cam.data.ortho_scale = width
    s.render.filepath = str(out / (name + '.png'))
    bpy.ops.render.render(write_still=True)


rig = bpy.data.objects['Armature']
s.render.resolution_x = 240
s.render.resolution_y = 224
s.render.use_persistent_data = True
s.cycles.samples = samples
for action in sorted(bpy.data.actions, key=lambda a: a.name):
    rig.animation_data.action = action
    start, end = action.frame_range
    for index, phase in enumerate((0.0, .32, .64, .9)):
        s.frame_set(round(start + phase * (end - start)))
        shot(f'{action.name}-{index}', .22, 1.31, 1.12)
print('Rendered', len(bpy.data.actions), 'actions to', out)
