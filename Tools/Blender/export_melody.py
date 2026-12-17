import bpy
from pathlib import Path
rig=bpy.data.objects['Armature']
bpy.ops.object.select_all(action='DESELECT')
for ob in [rig,*rig.children]:
    if ob.type in ('MESH','ARMATURE'):ob.select_set(True)
bpy.context.view_layer.objects.active=rig
rig.animation_data.action=None
for bone in rig.pose.bones:bone.matrix_basis.identity()
bpy.context.view_layer.update()
path=Path('Assets/Characters/Melody/Melody.fbx').absolute()
bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,axis_forward='-Z',axis_up='Y',
    add_leaf_bones=False,use_mesh_modifiers=False,bake_anim=True,bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.45,bake_anim_step=1,path_mode='RELATIVE')
print('FBX',path.stat().st_size)
