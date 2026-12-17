"""Blender contact preview for render_melody.py -- --sip, never exported."""
def preview_glass():
    # Revolve the Tavern glass profile at hand scale, with a transparent wall.
    rings = [(.084,.004),(.091,.016),(.090,.023),(.118,.253),(.119,.262),
             (.109,.262),(.080,.04)]
    vertices = []
    faces = []
    for j,(radius,height) in enumerate(rings):
        for i in range(48):
            angle = math.tau*i/48
            vertices.append((radius*.36*math.cos(angle),radius*.36*math.sin(angle),height*.36-.047))
            if j:
                a,b = 48*j+i,48*j+(i+1)%48
                faces.append((a-48,b-48,b,a))
    mesh = bpy.data.meshes.new('Tavern glass')
    mesh.from_pydata(vertices,[],faces)
    for name,color in [('Brass',(.94,.52,.11,1)),('Glass',(.62,.85,1,1))]:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        nodes = mat.node_tree.nodes
        bs = nodes['Principled BSDF']
        bs.inputs['Base Color'].default_value = color
        bs.inputs['Roughness'].default_value = .24
        if name == 'Glass':
            bs.inputs['Alpha'].default_value = .21
        mesh.materials.append(mat)
    for f in mesh.polygons:
        f.material_index = int(f.index//48 in (2,5))
        f.use_smooth = True
    ob = bpy.data.objects.new('Glass preview',mesh)
    bpy.context.collection.objects.link(ob)
    return ob


glass = preview_glass()
for i,(action,phase,view) in enumerate([
    ('DrinkCalm',.32,.16),('DrinkCalm',.55,-.65),
    ('DrinkSurprised',.65,-1.12),('DrinkTired',.72,.24)
]):
    start,end = bpy.data.actions[action].frame_range
    frame = round(start+phase*(end-start))
    pose(action,frame)
    p = rig.pose.bones
    glass.location = (p['RightHandIndex1'].head+p['RightHandPinky1'].head+2*p['RightHandThumb3'].head)/4
    u = min(1,max(0,((frame-start)/(end-start)-.48)/.16))
    glass.rotation_euler.x = math.radians(65*u*u*(3-2*u))
    shot(f'{14+i}_{action}',view,1.36 if i==0 else 1.53,1.50 if i==0 else .86)
bpy.data.objects.remove(glass,do_unlink=True)
