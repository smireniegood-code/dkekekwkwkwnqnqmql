import bpy,math,sys
from mathutils import Vector
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
only={name for a in args if a.startswith('--only=') for name in a[7:].split(',') if name}
samples=next((int(a[10:]) for a in args if a.startswith('--samples=')),None)
out=Path(next((a[6:] for a in args if a.startswith('--out=')),'Reviews')).resolve()
out.mkdir(parents=True,exist_ok=True)
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=3
s.cycles.max_bounces=2
s.cycles.use_denoising=True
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
    if only and name not in only:return
    v=Vector((math.sin(a)*3,math.cos(a)*3,.1))
    cam.location=Vector((0,0,z))+v
    cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=width
    s.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)
if 'Kathleen.blend' in bpy.data.filepath: shot('00_Kathleen',width=1.95)
else:
    # Direct normal ramp, deterministic studio key, no noisy indirect samples.
    # This emission-only pass needs edge sampling but no indirect light denoiser.
    s.cycles.use_denoising=False
    s.cycles.samples=samples or 32
    for a in bpy.data.materials:
        if not a.use_nodes:continue
        nodes=a.node_tree.nodes
        link=a.node_tree.links.new
        bs=nodes.get('Principled BSDF')
        if not bs:continue
        geo=nodes.new('ShaderNodeNewGeometry')
        dot=nodes.new('ShaderNodeVectorMath')
        dot.operation='DOT_PRODUCT'
        link(geo.outputs['Normal'],dot.inputs[0])
        dot.inputs[1].default_value=(.42,.58,.69)
        ramp=nodes.new('ShaderNodeValToRGB')
        link(dot.outputs[1],ramp.inputs[0])
        stops=ramp.color_ramp.elements
        stops[0].color=(.42,.47,.68,1)
        stops[0].position=.09
        stops[1].position=.82
        stops.new(.2).color=(.78,.82,.97,1)
        if 'Hair' in a.name:
            stops.new(.73).color=(.58,.72,1,1)
            stops.new(.81).color=(1.1,2.4,1.3,1)
            stops[0].color=(.17,.25,.49,1)
        mix=nodes.new('ShaderNodeMixRGB')
        mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=1
        link(ramp.outputs[0],mix.inputs[1])
        inp=bs.inputs['Base Color']
        if inp.is_linked:link(inp.links[0].from_socket,mix.inputs[2])
        else:mix.inputs[2].default_value=inp.default_value
        emit=nodes.new('ShaderNodeEmission')
        link(mix.outputs[0],emit.inputs[0])
        emit.inputs[1].default_value=1.6 if 'Emission' in a.name or 'Clip' in a.name else 1
        link(emit.outputs[0],nodes.get('Material Output').inputs[0])
    if '--sip' not in args or '--suite' in args:
        shot('05_Face',0,1.544,.775)
        shot('03_ThreeQuarter',.63,1.39,1.46)
    rig=bpy.data.objects['Armature']
    keys=bpy.data.objects['Broadside_4298'].data.shape_keys.key_blocks
    def pose(action,frame):
        rig.animation_data.action=bpy.data.actions[action]
        s.frame_set(frame)
    if '--suite' in args:
        shot('01_Front',0,.87,3.24)
        shot('02_Side',math.pi/2,1.35,1.56)
        shot('04_Back',math.pi,1.35,1.56)
        shot('06_Hair',2.55,1.445,1.25)
        shot('07_Outfit',0,1.13,1.27)
        keys['WinkLeft'].value=.93
        keys['SmileSoft'].value=.8
        shot('08_Expressions',-.2,1.53,.81)
        keys['WinkLeft'].value=keys['SmileSoft'].value=0
        pose('IdleHandsOnTable',30)
        shot('09_Hands',.12,1.035,1.39)
        pose('ReactionHappy',31)
        keys['Happy'].value=.68
        shot('13_Reaction',-.1,1.415,1.37)
        keys['Happy'].value=0
    if '--sip' in args:
        exec(Path(__file__).with_name('render_sip.py').read_text())
    if '--reel' in args:
        s.render.resolution_percentage=40
        s.render.use_persistent_data=True
        s.cycles.samples=1
        for label,action,n in [('Turntable','IdleRelaxed',48),('Idle','IdleRelaxed',60),('FacialExpressions','IdleCurious',40),('Reactions','ReactionHappy',24),('PickGlass','ConfidentPick',18),('Drink','DrinkCalm',30),('Pour','Pour',54)]:
            for i in range(n):
                pose(action,1+(0 if label=='Turntable' else i*3))
                for key in keys:key.value=0
                if label=='FacialExpressions':
                    keys[['SmileWide','WinkRight','Surprised','Sleepy'][i//10]].value=.82*math.sin(math.pi*(i%10)/10)
                if label=='Reactions':keys['Happy'].value=.76*math.sin(math.pi*i/n)
                shot('frames/'+label+'%03d'%i,2*math.pi*i/n if label=='Turntable' else 0,1.54 if label=='FacialExpressions' else 1.31,.81 if label=='FacialExpressions' else 1.71)
