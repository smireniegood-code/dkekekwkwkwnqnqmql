import json,struct,zipfile,hashlib
from pathlib import Path
root=Path(__file__).resolve().parent
archive=root/'Kathleen-Broadside-4298.zip'
assert archive.stat().st_size==4768685
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for name in ['Kathleen-Broadside-4298.vrm','README.txt']:
        f=root/name
        if not f.exists(): f.write_bytes(z.read(name))
        assert f.read_bytes()==z.read(name)
    d=z.read('Kathleen-Broadside-4298.vrm')
assert struct.unpack_from('<4sII',d)==(b'glTF',2,len(d)) and len(d)==4768008
size,kind=struct.unpack_from('<I4s',d,12)
assert kind==b'JSON'
j=json.loads(d[20:20+size])
v=j['extensions']['VRM']
assert v['meta']['title']=='Kathleen #4298 · Broadside'
assert v['meta']['licenseName']=='CC0' and v['meta']['commercialUssageName']=='Allow'
assert len(v['humanoid']['humanBones'])==54 and len(v['blendShapeMaster']['blendShapeGroups'])==17
assert len(j['materials'])==2 and len(j['images'])==4
assert sum(j['accessors'][p['indices']]['count'] for m in j['meshes'] for p in m['primitives'])==9771*3
binary,kind=struct.unpack_from('<I4s',d,20+size)
assert kind==b'BIN\0' and binary+28+size==len(d)
for image in j['images']:
    b=j['bufferViews'][image['bufferView']]
    assert b['byteLength']>0 and b.get('byteOffset',0)+b['byteLength']<=binary
print(v['meta']['title'],'CC0 OK')
