import bpy,math,sys
from mathutils import Vector
from pathlib import Path
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=3
s.cycles.max_bounces=2
s.cycles.use_denoising=False
s.render.resolution_x=1280
s.render.resolution_y=720
s.render.resolution_percentage=100
s.view_settings.view_transform='Standard'
s.world=bpy.data.worlds.new('Midnight')
s.world.color=(.035,.052,.11)
bpy.ops.object.camera_add()
cam=s.camera=bpy.context.object
cam.data.type='ORTHO'
def light(loc,power,c):
    bpy.ops.object.light_add(type='AREA',location=loc)
    ob=bpy.context.object
    ob.data.energy=power
    ob.data.size=2
    ob.data.color=c
    ob.rotation_euler=(Vector((0,0,1.4))-ob.location).to_track_quat('-Z','Y').to_euler()
light((1,2,3),85,(1,.9,.85))
light((-2,1,1.6),50,(.64,.8,1))
light((-.5,-1,2),90,(.4,.65,1))
def shot(name,a=0,z=1.38,width=1.45):
    v=Vector((math.sin(a)*3,math.cos(a)*3,.1))
    cam.location=Vector((0,0,z))+v
    cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=width
    s.render.filepath=str(Path('Reviews',name+'.png').absolute())
    bpy.ops.render.render(write_still=True)
if 'Kathleen.blend' in bpy.data.filepath: shot('00_Kathleen',width=1.95)
