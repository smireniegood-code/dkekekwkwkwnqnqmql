"""Bind the jacket piping to the same deform bones as the cloth under it."""
from collections import defaultdict
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform


def bind_jacket_trim(body, piping):
    mesh = body.data
    mesh.calc_loop_triangles()
    triangles = [tuple(t.vertices) for t in mesh.loop_triangles
                 if mesh.materials[t.material_index].name == 'MelodyClothes']
    coords = [v.co.copy() for v in mesh.vertices]
    surface = BVHTree.FromPolygons(coords, triangles, all_triangles=True)
    in_body = body.matrix_world.inverted() @ piping.matrix_world
    torso = {g.index for g in piping.vertex_groups if g.name in ('Spine1', 'Spine2')}
    unit_weights = (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
    count = 0
    for v in piping.data.vertices:
        original = [g.group for g in v.groups if g.weight > 0]
        if len(original) != 1 or original[0] not in torso:
            continue
        point, _, face, distance = surface.find_nearest(in_body @ v.co)
        if distance > .025:
            raise ValueError(f'Jacket piping vertex {v.index} is {distance:.3f} m from cloth')
        indices = triangles[face]
        factors = barycentric_transform(point, *(coords[i] for i in indices), *unit_weights)
        weights = defaultdict(float)
        for i, factor in zip(indices, factors):
            for link in mesh.vertices[i].groups:
                weights[body.vertex_groups[link.group].name] += max(0, factor) * link.weight
        top = sorted(((name, weight) for name, weight in weights.items() if weight > 0),
                     key=lambda item: item[1], reverse=True)[:4]
        total = sum(weight for _, weight in top)
        if total <= 0:
            raise ValueError(f'Missing cloth weights at piping vertex {v.index}')
        piping.vertex_groups[original[0]].remove([v.index])
        for name, weight in top:
            group = piping.vertex_groups.get(name) or piping.vertex_groups.new(name=name)
            group.add([v.index], weight / total, 'REPLACE')
        count += 1
    if not count:
        raise ValueError('No jacket piping vertices found')
    return count
