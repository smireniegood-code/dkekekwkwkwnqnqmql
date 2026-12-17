bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for sign in [-1,1]:
    parent='Head'
    for i in range(3):
        bone=rig.data.edit_bones.new('Tress%d_%d'%(sign,i))
        bone.head=(sign*.149,-.04,1.58-.146*i)
        bone.tail=(sign*.149,-.04,1.434-.146*i)
        bone.parent=rig.data.edit_bones[parent]
        parent=bone.name
bpy.ops.object.mode_set(mode='OBJECT')
def lock(points,color=hair,sign=1,chain=False,swept=False):
    rows=[]
    for j in range(len(points)-1):
        a,b,c,d=[Vector(points[max(0,min(i,len(points)-1))]) for i in [j-1,j,j+1,j+2]]
        for k in range(5 if j==len(points)-2 else 4):
            t=k/4
            x,y,z,w=(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3)*.5
            w=max(.0004,w)
            weights={'Head':1}
            if chain:
                u=min(3,max(0,(1.64-z)/.146));idx=min(2,int(u))
                names=['Head']+['Tress%d_%d'%(sign,i) for i in range(3)]
                weights={names[idx]:1-(u-idx),names[idx+1]:u-idx}
            u=(w,0,0)
            if swept:
                # Keep the strand thick when the tip sweeps out horizontally.
                dx,_,dz,_=.5*((c-a)+2*(2*a-5*b+4*c-d)*t+3*(-a+3*b-3*c+d)*t*t)
                u=Vector((-dz,0,sign*dx)).normalized()*w
            rows.append(((sign*x,y,z),u,(0,w*.51,0),weights))
    loft('Silk',rows,color,'Head',10)
lock([(-.016,.002,1.72,.019),(-.009,.081,1.706,.043),(0,.121,1.65,.037),(.009,.134,1.589,.022),(.026,.138,1.526,.001)])
# Overlap the two rear fans at the nape, tapering into a separate centre lock.
lock([(0,-.045,1.698,.04),(.002,-.108,1.63,.068),(.004,-.139,1.534,.058),
      (-.005,-.151,1.403,.044),(.014,-.174,1.263,.001)],hair,1,True)
for sgn in [-1,1]:
    lock([(0,-.015,1.716,.04),(.047,.048,1.706,.058),(.077,.095,1.644,.049),(.108,.105,1.558,.026),(.105,.11,1.437+.014*sgn,.001)],hair,sgn)
    lock([(.021,.048,1.714,.015),(.062,.106,1.674,.023),(.1,.118,1.607,.013),(.126,.112,1.506,.001)],blue,sgn)
    lock([(.024,.068,1.718,.001),(.05,.101,1.697,.006),(.088,.125,1.635,.0005)],glint,sgn)
    for k in range(3):
        lock([(.03,.004,1.687,.019),(.092,.044,1.66-.016*k,.034),
              (.137,.056,1.603-.033*k,.021-.002*k),
              (.183-.006*k,.048,1.576-.042*k+.006*sgn,.012-.002*k),
              (.226-.015*k,.035,1.578-.057*k+.008*sgn,.0005)],
             hair if k!=1 else blue,sgn,swept=True)
    for k in range(4):
        lock([(.02,-.05,1.706,.041),(.099,-.064,1.644,.055),(.123+k*.007,-.126+k*.046,1.526,.034),(.145+k*.008,-.16+k*.057,1.422,.026),(.222+k*.006,-.158+k*.027,1.284,.031),(.254,-.153+k*.019,1.184+.018*sgn,.023),(.21,-.141,1.108+.028*k,.001)],hair,sgn,True)
    lock([(.025,-.03,1.69,.06),(.07,-.101,1.61,.062),(.062,-.122,1.48,.066),(.084,-.146,1.25,.04),(.078,-.162,1.14,.001)],hair,sgn,True)
    lock([(.012,-.034,1.711,.016),(.05,-.103,1.663,.034),(.076,-.143,1.546,.034),
          (.092,-.152,1.412,.021),(.071,-.166,1.33+.045*sgn,.0005)],blue,sgn,True)
for x,y,z,r in [(-.078,.118,1.69,.024),(-.116,.113,1.653,.019)]:
    pts=[Vector((x+r*cos(a),y,z+r*sin(a))) for a in [.1,2.194,4.289]]
    path=[]
    for i,q in enumerate(pts):
        a=q.lerp(pts[i-1],.13);b=q.lerp(pts[(i+1)%3],.13)
        path.extend([a.lerp(q,t).lerp(q.lerp(b,t),t) for t in (0,.25,.5,.75,1)])
    cord('Citrus',path+path[:2],.0042,clip,'Head')
