import bpy,math,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from check_sip import check_sip
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(Path('Assets/Characters/Melody/Melody.fbx').absolute()))
objects=list(bpy.context.scene.objects)
meshes=[o for o in objects if o.type=='MESH']
rig,=[o for o in objects if o.type=='ARMATURE']
face=next(o for o in meshes if o.data.shape_keys)
bones=rig.data.bones
print('FBX round trip',len(meshes),len(bones),len(face.data.shape_keys.key_blocks),len(bpy.data.actions),face.dimensions[:])
print([a.name for a in bpy.data.actions][:40])
assert len(meshes)>=5 and not any('Icosphere' in o.name for o in objects)
assert len(bones)>=75 and bones['Head'].parent.name=='Neck'
assert len(face.data.shape_keys.key_blocks)>=38 and 'target_12' in face.data.shape_keys.key_blocks
assert 1.65<face.dimensions.z<1.85
assert bones['LeftEye'].head_local.y>bones['Head'].head_local.y
assert all(name in bones for name in ('Tress-1_0','Tress1_2'))
for o in meshes:
    assert o.data.uv_layers and o.find_armature()==rig,o.name
    assert all(1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<.01
               and all(math.isfinite(x) for x in v.co) for v in o.data.vertices),o.name
# Shape-key tracks must not count towards the 35 skeletal actions.
motions = {a.name.rsplit('|',1)[-1]:a for a in bpy.data.actions
           if any(c.data_path.startswith('pose.bones[') for c in a.fcurves)}
assert len(motions)==35 and all(a.frame_range[1]>40 for a in motions.values()),list(motions)
for name in ('DrinkCalm','DrinkSurprised','DrinkTired'):
    rig.animation_data.action=motions[name]
    check_sip(bpy.context.scene,rig,motions[name])
print('Validated Melody',len(motions),'skeletal actions')
