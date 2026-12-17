"""Run inside Melody.blend. Sample the evaluated body mesh of each production action."""
import bpy
import numpy as np

scene = bpy.context.scene
rig = bpy.data.objects['Armature']
body = bpy.data.objects['Broadside_4298']
assert body.find_armature() == rig
assert len(bpy.data.actions) == 35

for clip in sorted(bpy.data.actions, key=lambda a: a.name):
    rig.animation_data.action = clip
    first, last = clip.frame_range
    baseline = None
    peak = 0.0
    moved = np.zeros(len(body.data.vertices), dtype=bool)
    for frame in np.linspace(first, last, 13):
        scene.frame_set(int(frame), subframe=float(frame % 1))
        mesh = body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
        xyz = np.empty((len(mesh.vertices), 3), dtype=np.float32)
        mesh.vertices.foreach_get('co', xyz.ravel())
        assert np.isfinite(xyz).all(), (clip.name, frame)
        if baseline is None:
            baseline = xyz
        distances = np.linalg.norm(xyz - baseline, axis=1)
        moved |= distances > .001
        peak = max(peak, float(distances.max()))
    print(f'{clip.name}: {moved.sum()} vertices moved over 1 mm, peak {peak:.4f} local units')
    assert moved.any(), clip.name
