"""Bake local-space FK clips from a two-bone wrist solver on Kathleen's bind skeleton."""
import bpy
from math import cos, sin, pi, sqrt, radians
from mathutils import Quaternion, Vector, Euler

rig = bpy.data.objects['Armature']
pose = rig.pose.bones
scene = bpy.context.scene
scene.render.fps = 30
scene.frame_start = 1
anim = rig.animation_data_create()
basis = {b.name:b.matrix_local.to_quaternion() for b in rig.data.bones}
last = {}
clips = {}


def key(name, q, frame):
    b = pose[name]
    b.rotation_mode = 'QUATERNION'
    local = basis[name].inverted() @ q @ basis[name]
    if name in last and local.dot(last[name]) < 0:
        local.negate()
    last[name] = local
    b.rotation_quaternion = local
    b.keyframe_insert(data_path='rotation_quaternion', frame=frame, group=name)


def rotate(name, frame, x=0, y=0, z=0):
    key(name, Euler(tuple(map(radians,(x,y,z)))).to_quaternion(), frame)


def limb(side, s, target, curl, roll, frame):
    # All offsets in bind space from the upper-arm origin. The shoulder
    # follows the chest, while the bend pole keeps the elbow low and out.
    arm, fore, hand = [side+n for n in ('Arm','ForeArm','Hand')]
    origin, joint, tip = [rig.data.bones[n].head_local for n in (arm,fore,hand)]
    a, b = joint-origin, tip-joint
    length = max(.085,min(a.length+b.length-.003,target.length))
    ray = target.normalized()
    pole = Vector((.55*s,-.65,-1))
    bend = (pole-ray*pole.dot(ray)).normalized()
    along = (a.length_squared-b.length_squared+length**2)/(2*length)
    elbow = ray*along + bend*sqrt(max(0,a.length_squared-along**2))
    lower = ray*length-elbow
    qa = a.rotation_difference(elbow)
    qf = (qa@b).rotation_difference(lower) @ qa
    key(arm,qa,frame)
    key(fore,qa.inverted()@qf,frame)
    key(hand,Quaternion((s,0,0),radians(roll)),frame)
    for i, finger in enumerate(('Index','Middle','Ring','Pinky')):
        for j in (1,2,3):
            rotate(hand+finger+str(j),frame,y=s*curl*(.74+.08*i)*(.72 if j==3 else 1))
    rotate(hand+'Thumb1',frame,z=-s*curl*.55)


def ramp(t,l,r):
    x = max(0,min(1,(t-l)/(r-l)))
    return x*x*(3-2*x)


def align_sip(target, curl, roll, frame, t):
    # Match the rim of the scaled Tavern glass to the mouth in head space.
    # The hand centre changes with finger curl and wrist rotation.
    weight = ramp(t,.37,.54)*(1-ramp(t,.75,.91))
    if not weight:
        return
    angle = radians(65*ramp(t,.48,.64)*(1-ramp(t,.74,.87)))
    c, s = cos(angle), sin(angle)
    rim = Vector((0, -.047*s-.043*c, .047*c-.043*s))
    goal = None
    for _ in range(5):
        scene.frame_set(frame)
        grip = (pose['RightHandIndex1'].head + pose['RightHandPinky1'].head +
                2*pose['RightHandThumb3'].head)/4
        if goal is None:
            head = pose['Head']
            mouth = head.matrix @ head.bone.matrix_local.inverted() @ Vector((0,.109,1.467))
            goal = grip.lerp(mouth-rim, weight)
        error = goal-grip
        if error.length < .0005:
            break
        shoulder = pose['RightArm'].parent
        rotation = shoulder.matrix.to_quaternion() @ basis[shoulder.name].inverted()
        target = target + rotation.inverted() @ error
        limb('Right',1,target,curl,roll,frame)


def clip(name,seconds,kind,index,params=(0,0,0,0,0)):
    end = round(seconds*30)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    anim.action = clips[name] = action
    last.clear()
    samples = 24 if kind in ('pour','sip','wave') else 16
    for k in range(samples+1):
        frame = 1+round(end*k/samples)
        t = k/samples
        wave = sin(2*pi*t)
        breath = sin(4*pi*t)
        reach = ramp(t,.13,.43)*(1-ramp(t,.72,.98))
        pulse = reach-.13*sin(pi*min(1,t/.16))+.08*sin(pi*ramp(t,.76,1))
        pitch,lean,yaw,lift,grip = params
        e = 1 if kind=='idle' else pulse
        nod = pitch*e + 1.15*breath
        tilt = lean*e + 1.4*wave
        turn = yaw*e + 2*wave
        if kind=='sip':
            nod += (12+index*3)*ramp(t,.48,.68)*(1-ramp(t,.72,.85))
        if kind=='pour':
            turn += (t-.5)*42*reach
        if kind=='laugh':
            nod += 6*sin(10*pi*t)*reach
        if kind=='dizzy':
            tilt += 12*sin(5*pi*t)*reach
        rotate('Spine',frame,nod*.21+.9*breath,tilt*.23,turn*.15)
        rotate('Spine1',frame,nod*.16,tilt*.12,turn*.12)
        rotate('Neck',frame,nod*.18,tilt*.2,turn*.23)
        rotate('Head',frame,nod*.45,tilt*.45,turn*.5)
        for side,s in (('Left',-1),('Right',1)):
            rotate(side+'Eye',frame,nod*.22,0,turn*.26+3*sin(6*pi*t))
            rotate(side+'Shoulder',frame,y=-s*(breath*.8+lift*17*e))
            rest = Vector((s*(.075+.008*wave),.13+.012*breath,-.408))
            target = rest.copy()
            curl = 10+2*wave
            roll = 0
            if kind=='idle':
                poses = [rest,(s*.06,.24+.013*wave,-.33),
                         (s*.04,.32,-.245),(-s*.055,.117,.037),
                         (s*.11,.08,-.403)]
                target = Vector(poses[index])
                if index==3:
                    roll = s*56
                    curl = 5
            elif kind in ('wave','win') and s>0:
                target = rest.lerp(Vector((.18+.08*sin((6+index*2)*pi*t),.21,.095+.025*index)),reach)
                curl -= 9*reach
                roll = (38+12*index)*reach
            elif kind in ('pick','sip','pour') and s>0:
                # The right shoulder is offset from centre. Positive X is
                # screen left, and PlayfulPick is routed to the last glass.
                slot = min(index,2)
                dest = Vector((.136-.202*slot,.36,-.185))
                if kind=='pick':
                    dest.x += .048*sin((index+1)*pi*t)*reach
                if kind=='sip':
                    up = ramp(t,.34,.54)*(1-ramp(t,.75,.94))
                    dest = dest.lerp(Vector((-.118,.196,.091)),up)
                    roll = 60*ramp(t,.53,.73)*(1-ramp(t,.76,.9))
                if kind=='pour':
                    up = ramp(t,.24,.35)*(1-ramp(t,.77,.89))
                    dest = Vector((.16,.27,-.18)).lerp(Vector((.14-.34*ramp(t,.32,.76),.35,-.054)),up)
                    roll = 72*up*(.5+.5*sin(12*pi*(t-.33)))
                take = ramp(t,.09,.26)*(1-ramp(t,.90,1))
                target = rest.lerp(dest,take)
                curl += 44*ramp(t,.22,.33)*(1-ramp(t,.85,.95))
            else:
                target = rest.lerp(Vector((s*(.08+index%3*.033),.29,-.245+lift*(1 if s>0 else .7))),reach)
                curl += grip*reach
            limb(side,s,target,curl,roll,frame)
            if kind=='sip' and s>0:
                align_sip(target,curl,roll,frame,t)
    for curve in action.fcurves:
        for pt in curve.keyframe_points:
            pt.interpolation = 'BEZIER'
            pt.handle_left_type = pt.handle_right_type = 'AUTO_CLAMPED'


for i,(label,nod,tilt,turn) in enumerate([
    ('Relaxed',0,0,0),('Curious',-5,8,7),('HandsOnTable',-8,1,0),
    ('Cheeks',-12,-4,0),('Waiting',2,-3,-12)]):
    clip('Idle'+label,6+i*.4,'idle',i,(nod,tilt,turn,0,0))
for i in range(3):
    clip('Welcome'+str(i+1),3.6+.4*i,'wave',i,(5,4-i*5,7-i*6,.12,0))
    clip('Victory'+str(i+1),3.4+.3*i,'win',i,(8,8-i*6,-9,.19,28))
    clip('Defeat'+str(i+1),4.2+.3*i,'fall',i,(-43-i*6,7-i*8,6,0,2))
    clip(('DrinkCalm','DrinkSurprised','DrinkTired')[i],3+.4*i,'sip',i,(-4,3-i*4,4,0,0))
clip('Pour',5.4,'pour',0,(-12,3,0,0,0))
for i,label in enumerate(('Confident','Hesitant','Suspicious','Playful')):
    clip(label+'Pick',1.8+i*.35,'pick',i,(-9-i*2,-6+i*4,i*6-7,0,0))
for i,(label,nod,tilt,yaw,lift,grip) in enumerate([
    ('Happy',6,6,8,.20,10),('Surprised',13,-3,0,.32,0),
    ('Strong',-14,4,-6,.03,39),('Sweet',2,-9,3,.18,12),
    ('Confused',-3,13,9,.14,4),('Embarrassed',-13,-8,17,.24,16),
    ('Angry',-9,1,0,.06,47),('Suspicious',-5,-8,-14,.04,21),
    ('Laugh',10,4,0,.21,27),('Dizzy',-7,-3,4,.09,7),
    ('Sleepy',-22,7,0,.01,2),('Victory',9,8,4,.33,39),('Defeat',-30,-6,9,.0,2)]):
    clip('Reaction'+label,2.4+i%4*.25,label.lower(),i,(nod,tilt,yaw,lift,grip))

anim.action = clips['IdleRelaxed']
scene.frame_end = 181
scene.frame_set(1)
bpy.context.view_layer.update()
for side in ('Left','Right'):
    wrist = pose[side+'Hand'].head
    delta = wrist-pose[side+'Arm'].head
    print(side,'idle wrist',tuple(wrist),'shoulder offset',tuple(delta))
    assert -.42 < delta.z < -.39 and .12 < delta.y < .14
assert len(clips)==35 and all(len(a.fcurves)>100 for a in clips.values())
print('Verified',len(clips),'skeletal actions')
