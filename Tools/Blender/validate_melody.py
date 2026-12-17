import bpy,math
from pathlib import Path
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
for name in ('IdleRelaxed','Pour','DrinkCalm','ReactionStrong','Defeat1'):
    assert any(name in a.name and a.frame_range[1]>40 for a in bpy.data.actions),name
assert len(bpy.data.actions)>=35
print('Validated Melody')
