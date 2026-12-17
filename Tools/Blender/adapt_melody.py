import bpy,math,sys,bmesh,json,struct
from mathutils import Vector
from math import sin,cos,pi
from pathlib import Path
import numpy as np
tools=Path(__file__).parent
sys.path.insert(0,str(tools))
rig=bpy.data.objects['Armature']
body=bpy.data.objects['Broadside_4298']
m=body.data
assert len(m.vertices)==6232
dest=Path('Assets/Characters/Melody').absolute()
tex=dest/'Textures'
tex.mkdir(parents=True,exist_ok=True)
out=Path('SourceAssets/Melody').absolute()
out.mkdir(parents=True,exist_ok=True)
def mat(name,c,glow=0):
    a=bpy.data.materials.new('Melody'+name)
    a.use_nodes=True
    a.diffuse_color=(*c,1)
    n=a.node_tree.nodes.get('Principled BSDF')
    n.inputs['Base Color'].default_value=(*c,1)
    n.inputs['Roughness'].default_value=.49
    n.inputs['Emission Color'].default_value=(*c,1)
    n.inputs['Emission Strength'].default_value=glow
    return a
hair=mat('Hair',(.006,.058,.78),.16)
blue=mat('HairShadow',(.006,.055,.5),.15)
glint=mat('HairLight',(.006,.22,1),.3)
cloth=mat('Clothes',(.009,.015,.037))
glove=mat('Gloves',(.004,.007,.015))
trim=mat('Emission',(.05,.73,1),1.25)
clip=mat('Clips',(1,.19,.018),.65)
enamel = bpy.data.images.load(str(tex / 'ClipEnamel.png'))
enamel.pack()
paint = clip.node_tree.nodes.new('ShaderNodeTexImage')
paint.image = enamel
surface = clip.node_tree.nodes.get('Principled BSDF')
for channel in ('Base Color', 'Emission Color'):
    clip.node_tree.links.new(paint.outputs['Color'], surface.inputs[channel])

# Paint a new UV atlas on the pinned base mesh. Retain the source alpha for lashes.
img=bpy.data.images['Model_4298_Mat1_Albedo.png']
p=np.array(img.pixels[:],dtype='f').reshape(1024,1024,4)[::-1]
y,x=np.indices((1024,1024),dtype='f')*(450/1024)
skin=(x<228)&(y<132)
blush=np.exp(-((abs(x-95)-22)/9)**2-((y-86)/5)**2)*.85
p[skin,:3]=np.stack([1-.02*blush,.936-.21*blush,.947-.14*blush],axis=-1)[skin]
px=450/1024
dx=abs(x-96.1)
curve=96.45-.023*dx**2
half=1.05*(1-.6*(np.minimum(dx,7.2)/7.2)**2)
mouth=np.clip((half+px*.5-abs(y-curve))/px,0,1)*np.clip((7.2+px*.5-dx)/px,0,1)*skin
p[...,:3]=p[...,:3]*(1-mouth[...,None])+np.array((.22,.065,.132))*mouth[...,None]
p[skin,3]=1
brow_y=65.5-.24*(dx-6)
brow_half=.78*np.sqrt(np.clip(1-((dx-14)/8)**2,0,1))
brow=np.clip((brow_half+px*.5-abs(y-brow_y))/px,0,1)
brow*=np.clip((22+px*.5-dx)/px,0,1)*np.clip((dx-6+px*.5)/px,0,1)*skin
p[...,:3]=p[...,:3]*(1-brow[...,None])+np.array((.06,.046,.16))*brow[...,None]
p[skin,3]=1
nose=np.exp(-((x-96)/.72)**2-((y-86)/.59)**2)
p[...,:3]+=nose[...,None]*np.array((-.11,-.26,-.28))
for cx,cy in [(376,40),(424,51)]:
    u=(x-cx)/16;v=(y-cy)/16
    u,v=-v,u
    r=np.hypot(u,v)
    p[r<1.46,:3]=1
    p[r<.97,:3]=(.018,.021,.09)
    a=np.clip((v+.3)*.84,0,1)
    p[r<.87,:3]=np.stack([.024+a*.02,.04+a*.79,.165+a*.83],axis=-1)[r<.87]
    p[np.hypot(u,v+.12)<.53,:3]=(.008,.015,.067)
    for dx,dy,rad in [(.4,.4,.18),(-.48,-.4,.075)]:
        p[np.hypot(u+dx,v+dy)<rad,:3]=1
img.pixels.foreach_set(p[::-1].copy().ravel())
img.filepath_raw=str(tex/'MelodyFace.png')
img.file_format='PNG'
img.save()
img.pack()
m.materials[0].name='MelodySkin'
m.materials[1]=cloth
eyes=m.materials[0].copy()
eyes.name='MelodyEyes'
for a in [hair,glove,eyes,blue]:m.materials.append(a)
# Mouth and cheek vertices are interleaved in the source VRM. Follow the
# separate inner-mouth islands so the dark lining never spills onto an eyelid.
links=[[] for _ in m.vertices]
for edge in m.edges:
    a,b=edge.vertices
    links[a].append(b)
    links[b].append(a)
inside=set()
pending=[2136,2151,2821,2848,2959,2971]
while pending:
    i=pending.pop()
    if i not in inside:
        inside.add(i)
        pending.extend(links[i])
assert len(inside)==360 and all(m.vertices[i].co.z<1.50 for i in inside)
for f in m.polygons:
    i=min(f.vertices)
    if 3361<=i<3967:f.material_index=2
    elif 142<=i<1658:f.material_index=3
    elif 3073<=i<3361:f.material_index=4
    elif i in inside:f.material_index=3
    elif i<102:f.material_index=5
def loft(name,rows,material,bone,sides=12):
    # Rows are center, two radius vectors, optional deform weights.
    verts=[];faces=[]
    for j,(center,u,v,*_) in enumerate(rows):
        for k in range(sides):
            a=2*pi*k/sides
            verts.append(Vector(center)+Vector(u)*cos(a)+Vector(v)*sin(a))
            if j:
                i=(j-1)*sides+k;h=(j-1)*sides+(k+1)%sides
                faces.append((i,h,h+sides,i+sides))
    faces.extend([tuple(reversed(range(sides))),tuple(range(len(verts)-sides,len(verts)))])
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh);bm.free()
    uv=mesh.uv_layers.new()
    for f in mesh.polygons:
        f.use_smooth=True
        for l in f.loop_indices:
            j,k=divmod(mesh.loops[l].vertex_index,sides)
            uv.data[l].uv=(1 if k==0 and f.index%sides==sides-1 else k/sides,j/(len(rows)-1))
    o=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(o)
    o.parent=rig
    mesh.materials.append(material)
    for j,row in enumerate(rows):
        for bn,w in (row[3] if len(row)>3 else {bone:1}).items():
            (o.vertex_groups.get(bn) or o.vertex_groups.new(name=bn)).add(list(range(j*sides,(j+1)*sides)),w,'REPLACE')
    o.modifiers.new('Skin','ARMATURE').object=rig
    return o
def cord(name,points,r,material,bone):
    rows=[]
    for i,c in enumerate(points):
        d=(Vector(points[min(i+1,len(points)-1)])-Vector(points[max(i-1,0)])).normalized()
        u=d.cross(Vector((0,1,0))).normalized()
        rows.append((c,r*u,r*d.cross(u)))
    loft(name,rows,material,bone,8)
for part in ['create_hair','create_outfit','create_expressions']:
    exec((tools/(part+'.py')).read_text())
# Consolidate skinned accessories by material.
for material in [hair,blue,glint,clip,cloth,trim]:
    parts=[o for o in rig.children if o.type=='MESH' and o!=body and o.active_material==material]
    if len(parts)<2:continue
    bpy.ops.object.select_all(action='DESELECT')
    for ob in parts:ob.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    bpy.context.object.name=material.name
from bind_jacket_trim import bind_jacket_trim
rebound=bind_jacket_trim(body,bpy.data.objects['MelodyEmission'])
assert rebound>1000,rebound
print('Rebound',rebound,'jacket trim vertices to cloth weights')
if (tools/'create_animations.py').exists():import create_animations
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Melody.blend'),compress=True)
