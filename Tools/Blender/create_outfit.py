loft('Collar',[((0,-.012,z),(w,0,0),(0,w*.92,0)) for z,w in [(1.34,.126),(1.376,.106),(1.407,.112),(1.417,.106)]],cloth,'Spine2',32)
for sign,side in [(-1,'Left'),(1,'Right')]:
    rows=[]
    for x,w in [(.161,.04),(.23,.092),(.284,.105),(.324,.11),(.34,.091),(.366,.081),(.395,.07),(.418,.078),(.463,.084),(.505,.077),(.53,.079),(.569,.056),(.581,.044),(.607,.046)]:
        f=max(0,min(1,(x-.33)/.105))
        rows.append(((sign*x,-.026+.035*f,1.344),(0,w,0),(0,0,w),{side+'Arm':1-f,side+'ForeArm':f}))
    loft('Sleeve',rows,cloth,None,20)
    for x,w in [(.313,.111),(.574,.057),(.6,.047)]:
        loft('Cuff',[((sign*(x+d),-.026 if x<.35 else .009,1.344),(0,w,0),(0,0,w)) for d in [-.004,.004]],trim,side+('Arm' if x<.35 else 'ForeArm'),24)
    for offset in [0,.025]:
        path=[]
        for i in range(25):
            t=i/24
            x=sign*(.152*(1-t)+.007*t)
            z=1.35-.161*t-offset
            hit,loc,_,_=body.ray_cast(Vector((x,.4,z)),Vector((0,-1,0)))
            if hit:path.append((x,loc.y+.003,z))
        cord('Yoke',path,.0038,trim,'Spine2')
    cord('Zip',[(sign*.007,body.ray_cast(Vector((0,.4,z)),Vector((0,-1,0)))[1].y+.004,z) for z in np.linspace(1.19,.86,25)],.003,trim,'Spine1')
