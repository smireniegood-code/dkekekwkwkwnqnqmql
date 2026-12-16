"""Original procedural rig blockout, not final character art.
Run: blender -b -t 2 --python-exit-code 1 -P Tools/Blender/melody.py -- /tmp/melody
Blender 4.x. Output directory is explicit; no existing project assets overwritten.
"""
import bpy
import sys
import math
from pathlib import Path
from mathutils import Vector

def main():
    out = Path(sys.argv[sys.argv.index("--")+1]).resolve()
    out.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    def material(name, rgb):
        m = bpy.data.materials.new(name)
        m.diffuse_color = (*rgb, 1)
        m.use_nodes = True
        m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (*rgb, 1)
        return m
    skin = material("Skin", (.92,.86,.84))
    cloth = material("Cloth", (.018,.026,.055))
    hair = material("Hair", (.012,.065,.8))
    eye = material("Eye", (.025,.55,.88))
    dark = material("Pupil", (.55,.025,.18))
    arm = bpy.data.armatures.new("MelodySkeleton")
    rig = bpy.data.objects.new("MelodySkeleton", arm)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    def bone(name, head, tail, parent=None):
        b = arm.edit_bones.new(name)
        b.head, b.tail = head, tail
        if parent:
            b.parent = arm.edit_bones[parent]
        return b
    bone("Root",(0,0,0),(0,0,.1))
    bone("Spine",(0,0,.12),(0,0,.52),"Root")
    bone("Chest",(0,0,.52),(0,0,.79),"Spine")
    bone("Head",(0,0,.79),(0,0,1.12),"Chest")
    for s, sign in (("L",1),("R",-1)):
        bone("UpperArm."+s,(sign*.23,0,.7),(sign*.37,-.04,.43),"Chest")
        bone("Forearm."+s,(sign*.37,-.04,.43),(sign*.30,-.30,.38),"UpperArm."+s)
        bone("Hand."+s,(sign*.30,-.30,.38),(sign*.30,-.43,.38),"Forearm."+s)
    bpy.ops.object.mode_set(mode="OBJECT")
    def part(name, loc, scale, mat, weights, rotation=None):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=loc)
        obj = bpy.context.object
        obj.name = name
        obj.scale = scale
        if rotation:
            obj.rotation_euler = rotation
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        obj.data.materials.append(mat)
        for p in obj.data.polygons:
            p.use_smooth = True
        for bn, weight in weights.items():
            obj.vertex_groups.new(name=bn).add(list(range(len(obj.data.vertices))), weight, "REPLACE")
        obj.parent = rig
        mod = obj.modifiers.new("Skinning","ARMATURE")
        mod.object = rig
        return obj
    def segment(name, a, b, radius, mat, bn):
        a,b = Vector(a),Vector(b)
        d=b-a
        return part(name,(a+b)/2,(radius,radius,d.length*.57),mat,{bn:1},d.to_track_quat("Z","Y").to_euler())
    part("Torso",(0,0,.43),(.23,.13,.34),cloth,{"Spine":.65,"Chest":.35})
    part("Shoulders",(0,0,.67),(.29,.13,.13),cloth,{"Chest":1})
    part("Neck",(0,0,.78),(.065,.065,.13),skin,{"Head":1})
    part("Face",(0,-.015,.98),(.18,.145,.22),skin,{"Head":1})
    part("Hair cap",(0,.045,1.045),(.195,.16,.19),hair,{"Head":1})
    for sign in (-1,1):
        part("Hair lock",(sign*.17,.045,.85),(.065,.09,.26),hair,{"Head":1})
        part("Eye",(sign*.075,-.145,1.01),(.052,.024,.036),eye,{"Head":1})
        part("Pupil",(sign*.075,-.165,1.01),(.018,.012,.027),dark,{"Head":1})
    # Layered facial geometry; original stylized prototype.
    white = material("Sclera", (.92,.86,.81))
    lip = material("Lip", (.46,.13,.16))
    trim = material("Cloth trim", (.035,.72,.95))
    for sign in (-1,1):
        part("Ear",(sign*.177,-.005,.98),(.035,.045,.065),skin,{"Head":1})
        part("Sclera",(sign*.075,-.141,1.01),(.057,.025,.039),white,{"Head":1})
        part("Brow",(sign*.075,-.143,1.067),(.052,.012,.009),hair,{"Head":1},(0,sign*.14,0))
        part("Eye glint",(sign*.075-.006,-.177,1.021),(.006,.004,.008),white,{"Head":1})
        for i in range(3):
            part("Layered hair lock",(sign*(.105+i*.028),-.065+i*.025,1.075-i*.035),
                 (.038,.047,.115),hair,{"Head":1},(0,sign*(.35+i*.12),0))
        part("Collar trim",(sign*.065,-.115,.713),(.025,.018,.105),trim,{"Chest":1},(0,sign*.55,0))
    orange = material("Orange hair clips", (.95,.24,.065))
    glove = material("Gloves", (.012,.018,.035))
    for x,z in ((.09,1.17),(.145,1.12)):
        for a,b in (((x-.025,-.13,z-.025),(x+.025,-.13,z-.025)),((x+.025,-.13,z-.025),(x,-.13,z+.028)),((x,-.13,z+.028),(x-.025,-.13,z-.025))):
            segment("Triangular clip",a,b,.008,orange,"Head")
    part("Nose",(0,-.153,.963),(.025,.035,.035),skin,{"Head":1})
    part("Lower lip",(0,-.155,.893),(.039,.015,.009),lip,{"Head":1})
    mouth=part("Mouth",(0,-.15,.905),(.045,.018,.012),dark,{"Head":1})
    mouth.shape_key_add(name="Basis")
    smile=mouth.shape_key_add(name="Smile")
    for v in smile.data:
        v.co.z += abs(v.co.x)*.35
    for s, sign in (("L",1),("R",-1)):
        a=(sign*.23,0,.7); b=(sign*.37,-.04,.43); c=(sign*.30,-.30,.38)
        segment("Sleeve."+s,a,b,.075,cloth,"UpperArm."+s)
        segment("Forearm."+s,b,c,.047,skin,"Forearm."+s)
        part("Hand."+s,(sign*.30,-.35,.38),(.055,.085,.035),glove,{"Hand."+s:1})
    bpy.context.scene.render.fps=30
    rig.animation_data_create()
    def clip(name, frames):
        action=bpy.data.actions.new(name)
        rig.animation_data.action=action
        for frame, head, chest, hand in frames:
            for bn, angles in (("Head",head),("Chest",chest),("Forearm.R",hand)):
                p=rig.pose.bones[bn]
                p.rotation_mode="XYZ"
                p.rotation_euler=tuple(math.radians(v) for v in angles)
                p.keyframe_insert(data_path="rotation_euler",frame=frame,group=bn)
        action.use_fake_user=True
        rig.animation_data.action=None
    zero=(0,0,0)
    clip("Idle",[(1,zero,zero,zero),(31,(2,0,3),(1,0,0),zero),(61,zero,zero,zero)])
    clip("Drink",[(1,zero,zero,zero),(16,(-8,0,0),zero,(-65,0,0)),(32,(-16,0,0),zero,(-65,0,0)),(61,zero,zero,zero)])
    clip("Dizzy",[(1,zero,zero,zero),(31,(8,0,12),(0,5,0),zero),(61,zero,zero,zero)])
    for p in rig.pose.bones:
        p.rotation_euler=zero
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for obj in rig.children:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.wm.save_as_mainfile(filepath=str(out/"MelodyBlockout.blend"))
    bpy.ops.export_scene.fbx(filepath=str(out/"MelodyBlockout.fbx"),use_selection=True,
        axis_forward="-Z",axis_up="Y",add_leaf_bones=False,
        bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False)
if __name__ == "__main__":
    main()
