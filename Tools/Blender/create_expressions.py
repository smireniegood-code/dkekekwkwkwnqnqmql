d=next(Path('SourceAssets/Kathleen').glob('*.vrm')).read_bytes()
v=json.loads(d[20:20+struct.unpack_from('<I',d,12)[0]])['extensions']['VRM']
keys=m.shape_keys.key_blocks
for group in v['blendShapeMaster']['blendShapeGroups']:
    for bind in group['binds']:
        name=group['name'].replace(' ','')
        keys['target_'+str(bind['index'])].name=name.upper() if len(name)==1 else name
print('target_12 affected vertices',sum((a.co-b.co).length>.00001 for a,b in zip(keys[0].data,keys['target_12'].data)))
for name,weights in {
'SmileSoft':{'Happy':.32},'SmileWide':{'Joy':.82},'Smirk':{'Happy':.47,'Angry':.23},
'Surprised':{'O':.94},'Confused':{'Sorrow':.55,'E':.22},'Embarrassed':{'Sorrow':.34,'Happy':.32},
'Dizzy':{'Blink':.37,'A':.28},'Sleepy':{'Blink':.64},'Annoyed':{'Angry':.78},
'Proud':{'Happy':.66,'Blink':.15},'Thinking':{'LookUp':.6,'U':.23},
'WinkLeft':{'Blink_L':1},'WinkRight':{'Blink_R':1},'MouthOpen':{'A':.87},'MouthSmall':{'U':.44},
'Sad':{'Sorrow':.86},'Laugh':{'Joy':.7,'A':.26},'Shocked':{'O':.75,'A':.23},
'Suspicious':{'Blink':.28,'Angry':.36},'Relaxed':{'Blink':.17,'Happy':.21}}.items():
    for k,w in weights.items():keys[k].value=w
    body.shape_key_add(name=name,from_mix=True)
    for k in weights:keys[k].value=0
puff=body.shape_key_add(name='CheekPuff',from_mix=False)
for pnt in puff.data:
    x,y,z=pnt.co
    if y>.03:pnt.co.y+=.013*math.exp(-((abs(x)-.066)/.033)**2-((z-1.487)/.032)**2)
