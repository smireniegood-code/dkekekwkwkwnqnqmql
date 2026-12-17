"""Run inside Melody.blend. Check rig, weights, shape keys and baked actions."""
import bpy
import numpy as np
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from check_sip import check_sip

scene = bpy.context.scene
rig = bpy.data.objects['Armature']
body = bpy.data.objects['Broadside_4298']
assert body.find_armature() == rig
assert len(bpy.data.actions) == 35

# The mouth lining shares the glove material. No eye or cheek may use it.
for face in body.data.polygons:
    if body.data.materials[face.material_index].name == 'MelodyGloves':
        assert all(body.data.vertices[i].co.z < 1.50 for i in face.vertices), face.index

meshes = [o for o in rig.children if o.type == 'MESH']
assert body in meshes and len(meshes) >= 7, [o.name for o in meshes]
trim = bpy.data.objects['MelodyEmission']
blended = sum(len(v.groups) > 1 for v in trim.data.vertices)
print(f'Jacket piping vertices with blended weights: {blended}/{len(trim.data.vertices)}')
assert blended > 500, blended

for obj in meshes:
    assert obj.find_armature() == rig, obj.name
    assert obj.data.uv_layers, obj.name
    for v in obj.data.vertices:
        assert all(np.isfinite(c) for c in v.co), (obj.name, v.index)
        assert 1 <= len(v.groups) <= 4, (obj.name, v.index, len(v.groups))
        assert abs(sum(g.weight for g in v.groups) - 1.0) < .01, (obj.name, v.index)

keys = body.data.shape_keys.key_blocks
assert len(keys) >= 38, len(keys)
for key in list(keys)[1:]:
    distances = [(a.co - b.co).length for a, b in zip(key.data, keys[0].data)]
    assert sum(d > .00001 for d in distances) > 0, ('empty shape key', key.name)
    if not key.name.startswith('target_'):
        assert max(distances) > .001, ('tiny expression key', key.name)
print(f'{len(keys) - 1} non-empty facial shape keys')

def xyz_of(mesh):
    out = np.empty((len(mesh.vertices), 3), dtype=np.float32)
    mesh.vertices.foreach_get('co', out.ravel())
    return out


for clip in sorted(bpy.data.actions, key=lambda a: a.name):
    rig.animation_data.action = clip
    if clip.name.startswith('Drink'):
        check_sip(scene,rig,clip)
    first, last = clip.frame_range
    baseline = {}
    peak = 0.0
    moved = np.zeros(len(body.data.vertices), dtype=bool)
    other_peak = {}
    for frame in np.linspace(first, last, 13):
        scene.frame_set(int(frame), subframe=float(frame % 1))
        graph = bpy.context.evaluated_depsgraph_get()
        for obj in meshes:
            mesh = obj.evaluated_get(graph).data
            xyz = xyz_of(mesh)
            assert np.isfinite(xyz).all(), (clip.name, frame, obj.name)
            if obj is not body:
                base = baseline.get(obj.name)
                if base is None:
                    baseline[obj.name] = xyz
                else:
                    other_peak[obj.name] = max(other_peak.get(obj.name, 0.0),
                                               float(np.abs(xyz - base).max()))
                continue
            if 'body' not in baseline:
                baseline['body'] = xyz
            distances = np.linalg.norm(xyz - baseline['body'], axis=1)
            moved |= distances > .001
            peak = max(peak, float(distances.max()))
    print(f'{clip.name}: {moved.sum()} body vertices moved over 1 mm, peak {peak:.4f}')
    assert moved.any(), clip.name
    for obj in meshes:
        if obj is body:
            continue
        assert other_peak.get(obj.name, 0.0) > .0001, (clip.name, obj.name)
