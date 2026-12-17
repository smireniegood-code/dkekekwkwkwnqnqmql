using UnityEngine;
using V = UnityEngine.Vector3;

public partial class Tavern {
    static readonly V[] hallSpots={
        new V(-4.57f,1.73f,-3),new V(3.54f,1.32f,-1),new V(-3.54f,1.14f,-1),
        new V(4.55f,1.8f,-3),new V(0,1.5f,-6.84f),new V(0,.94f,-11.65f),
        new V(0,1.24f,-.89f)
    };
    static readonly string[] spotNames={"Картина","Граммофон","Шкатулка","Часы","Дверь","Записка","Начать дуэль"};
    bool exploring,hallPaused;
    int nearSpot=-1,walkTouch=-1,lookTouch=-1;
    float hallYaw,hallPitch,walkPhase,doorAngle,lidAngle,clockAngle;
    V eye,pace;
    Vector2 stick,lastPointer;
    string reading;
    AudioSource record;

    void EnterHall(){
        exploring=true;hallPaused=false;reading=null;
        eye=new V(0,1.48f,-3.3f);hallPitch=hallYaw=0;nearSpot=-1;
        doorAngle=(m.profile.events&HallRules.Door)!=0?93:0;
        moonDoor.localRotation=Quaternion.Euler(0,doorAngle,0);
        DecorateHall(1);
        actor.position=new V(0,1.59f,0);Pose(0);
        if(rig!=null)rig.position=V.zero;
        foreach(var g in glasses)g.gameObject.SetActive(false);
        StopWalking();
    }
    void LeaveHall(){
        exploring=false;chamber.SetActive(false);
        if(record!=null)record.Stop();
        cam.fieldOfView=36;
        actor.rotation=Quaternion.identity;
        SaveGame();
    }
    void StopWalking(){
        walkTouch=lookTouch=-1;stick=Vector2.zero;pace=V.zero;
    }
    void SetHallPause(bool value){
        hallPaused=value;StopWalking();
        if(record!=null){if(value)record.Pause();else record.UnPause();}
    }
    void InspectSpot(){
        if(nearSpot<0)return;
        if(nearSpot==6){LeaveHall();RequestMatch(false);return;}
        var p=m.profile;
        int bit=1<<nearSpot;
        reading=HallRules.Inspect(bit,ref p.events,ref p.items,ref p.keys);
        if(bit==HallRules.Music&&(p.events&bit)!=0&&!mute)PlayRecord();
        StopWalking();SaveGame();
    }
    // A six-bar waltz played from the gramophone, generated once on first use.
    void PlayRecord(){
        if(record==null){
            var obj=new GameObject("Двенадцатый такт");
            obj.transform.SetParent(room,false);obj.transform.localPosition=hallSpots[1];
            record=obj.AddComponent<AudioSource>();record.loop=true;
            record.spatialBlend=1;record.minDistance=1.6f;record.volume=.36f;
            const int rate=16000,beat=7200;
            int[] notes={74,69,65,72,69,64,70,65,62,69,64,61,65,69,74,73,69,64};
            var pcm=new float[beat*notes.Length];
            for(int i=0;i<notes.Length;i++){
                float hz=440*Mathf.Pow(2,(notes[i]-69)/12f);
                for(int j=0;j<beat;j++){
                    float a=2*Mathf.PI*hz*j/rate,t=(float)j/beat;
                    float env=Mathf.Min(t*100,1)*Mathf.Exp(-4*t)*(1-t);
                    pcm[i*beat+j]=env*(.48f*Mathf.Sin(a)+.21f*Mathf.Sin(a*2.005f)
                        +(i%3==0?.27f:.08f)*Mathf.Sin(a*.25f));
                }
            }
            record.clip=AudioClip.Create("Вальс",pcm.Length,1,rate,false);
            record.clip.SetData(pcm,0);
        }
        record.Play();
    }
    static Vector2 HallPoint(Vector2 pixel){
        Rect a=Screen.safeArea;
        float scale=Mathf.Max(.01f,Mathf.Min(a.height/600f,a.width/960f));
        return new Vector2((pixel.x-a.x)/scale,300+(a.center.y-pixel.y)/scale);
    }
    static readonly Vector2 stickOrigin=new Vector2(130,460);
    void ReadControls(){
        Vector2 drag=Vector2.zero;
        for(int i=0;i<Input.touchCount;i++){
            var touch=Input.GetTouch(i);
            Vector2 point=HallPoint(touch.position);
            int id=touch.fingerId;
            if(touch.phase==TouchPhase.Began){
                if((point-stickOrigin).magnitude<115&&walkTouch<0)walkTouch=id;
                else if(touch.position.x>Screen.safeArea.center.x&&point.y<460&&lookTouch<0)lookTouch=id;
            }
            if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled){
                if(walkTouch==id)walkTouch=-1;
                if(lookTouch==id)lookTouch=-1;
                continue;
            }
            if(id==walkTouch)stick=Vector2.ClampMagnitude((point-stickOrigin)/80,1);
            if(id==lookTouch)drag=point-HallPoint(touch.position-touch.deltaPosition);
        }
        if(Input.touchCount==0){
            walkTouch=lookTouch=-1;
            var mouse=HallPoint(Input.mousePosition);
            if(Input.GetMouseButton(1)&&!Input.GetMouseButtonDown(1))drag=mouse-lastPointer;
            lastPointer=mouse;
        }
        if(walkTouch<0){
            float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float y=(Input.GetKey(KeyCode.S)?1:0)-(Input.GetKey(KeyCode.W)?1:0);
            stick=Vector2.ClampMagnitude(new Vector2(x,y),1);
        }
        hallYaw+=drag.x*.18f;hallPitch=Mathf.Clamp(hallPitch+drag.y*.16f,-48,59);
    }
    void DecorateHall(float dt){
        bool reached=(m.profile.events&HallRules.Door)!=0;
        if(chamber.activeSelf!=reached)chamber.SetActive(reached);
        bool opened=(m.profile.events&HallRules.Chest)!=0;
        bool midnight=(m.profile.events&HallRules.Clock)!=0;
        lidAngle=Mathf.MoveTowards(lidAngle,opened?96:0,175*dt);
        clockAngle=Mathf.MoveTowards(clockAngle,midnight?-33:0,85*dt);
        boxLid.localRotation=Quaternion.Euler(lidAngle,0,0);
        clockHand.localRotation=Quaternion.Euler(clockAngle,0,0);
        if(clockKey.gameObject.activeSelf==midnight)clockKey.gameObject.SetActive(!midnight);
    }
    bool HallUpdate(){
        if(!exploring)return false;
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(reading!=null)reading=null;
            else SetHallPause(!hallPaused);
            return true;
        }
        if(hallPaused)return true;
        float dt=Mathf.Min(.066f,Time.deltaTime);
        if((m.profile.events&HallRules.Door)!=0&&doorAngle<93){
            doorAngle=Mathf.MoveTowards(doorAngle,93,110*dt);
            moonDoor.localRotation=Quaternion.Euler(0,doorAngle,0);
        }
        DecorateHall(dt);
        if(reading!=null){
            float blend=1-Mathf.Exp(-7*dt);
            var toward=Quaternion.LookRotation(hallSpots[nearSpot]-eye);
            cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,toward,blend);
            cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,34,blend);
            return true;
        }
        ReadControls();
        var target=Quaternion.Euler(0,hallYaw,0)*new V(stick.x,0,-stick.y)*2.12f;
        pace=V.MoveTowards(pace,target,dt*11);
        V start=eye;
        bool open=doorAngle>=90;
        if(HallRules.Clear(eye.x+pace.x*dt,eye.z,open))eye.x+=pace.x*dt;
        if(HallRules.Clear(eye.x,eye.z+pace.z*dt,open))eye.z+=pace.z*dt;
        walkPhase+=(eye-start).magnitude*8;
        float bob=m.profile.sway?.014f*Mathf.Sin(walkPhase)+.004f*Mathf.Sin(Time.time*1.6f):0;
        cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,59,1-Mathf.Exp(-9*dt));
        var view=Quaternion.Slerp(cam.transform.rotation,Quaternion.Euler(hallPitch,hallYaw,0),1-Mathf.Exp(-18*dt));
        cam.transform.SetPositionAndRotation(eye+V.up*bob,view);
        if(rig==null)actor.rotation=Quaternion.LookRotation(new V(-eye.x,0,-eye.z));
        nearSpot=-1;float best=.72f;
        for(int i=0;i<hallSpots.Length;i++){
            if(i==4&&open)continue;
            V d=hallSpots[i]-eye;
            if(d.sqrMagnitude>5.76f)continue;
            float dot=V.Dot(cam.transform.forward,d.normalized);
            if(dot>best){best=dot;nearSpot=i;}
        }
        if(Input.GetKeyDown(KeyCode.E))InspectSpot();
        return true;
    }
    bool HallGUI(float w){
        if(!exploring)return false;
        float x=w*.5f;
        if(hallPaused||reading!=null){
            if(hallPaused){
                Dim(w);
                Tile(x,194,426,76,"Пауза",34);
                if(Tile(x,295,312,64,"Вернуться в зал",22,true))SetHallPause(false);
                if(Tile(x,378,312,64,"Главное меню",22,true))LeaveHall();
            }else{
                Tile(x,58,420,60,spotNames[nearSpot],28);
                Tile(x,430,657,126,reading,21);
                if(Tile(x,539,276,62,"Закрыть",22,true))reading=null;
            }
            return true;
        }
        if(Tile(106,45,168,60,"Пауза",22,true))SetHallPause(true);
        if(Tile(w-120,45,192,60,"К режимам",22,true)){LeaveHall();return true;}
        if(Time.unscaledTime<warningUntil)Tile(x,45,450,58,"Не удалось записать сохранение",19);
        else if(m.profile.events==0)Tile(x,46,486,82,"Джойстик слева, обзор справа. Найдите картину у левой стены.",19);
        Icon(star,x,300,13,Color.white);
        RectFill(new Rect(44,374,172,172),new Color(.05f,.08f,.16f,.48f));
        Icon(star,130,460,138,new Color(1,.77f,.35f,.48f));
        Icon(star,130+stick.x*78,460+stick.y*78,58,azure);
        for(int i=0;i<hallSpots.Length;i++){
            if(i==4&&doorAngle>=90)continue;
            var d=hallSpots[i]-eye;
            if(d.sqrMagnitude>13||V.Dot(cam.transform.forward,d)<=0)continue;
            var pos=HallPoint(cam.WorldToScreenPoint(hallSpots[i]+V.up*.22f));
            Icon(star,pos.x,pos.y,i==nearSpot?42:25,i==nearSpot?gold:azure);
        }
        if(nearSpot>=0&&Tile(w-158,523,276,72,spotNames[nearSpot],24,true))InspectSpot();
        return true;
    }
}
