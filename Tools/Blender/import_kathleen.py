import bpy,shutil,tempfile
from pathlib import Path
src=Path('SourceAssets/Kathleen')
bpy.ops.wm.read_factory_settings(use_empty=True)
with tempfile.TemporaryDirectory() as tmp:
    f=shutil.copy(next(src.glob('*.vrm')),Path(tmp)/'Kathleen.glb')
    bpy.ops.import_scene.gltf(filepath=str(f))
for o in bpy.data.objects:
    print(o.name,o.type,o.dimensions[:],o.location[:],o.rotation_euler[:])
    if o.type=='ARMATURE':
        print([(b.name,tuple(round(x,3) for x in o.matrix_world@b.head_local)) for b in o.data.bones][:65])
    if o.type=='MESH':
        print(len(o.data.vertices),o.data.shape_keys and o.data.shape_keys.key_blocks.keys())
print(bpy.data.images.keys())
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(src.absolute()/'Kathleen.blend'),compress=True)
