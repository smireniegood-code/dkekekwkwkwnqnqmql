using UnityEngine;
using System.Collections.Generic;

// Independent procedural 3D room. No external meshes or scene assets required.
public sealed class TavernWalk {
    GameObject root;
    Vector3 pos;
    float yaw,pitch;
    readonly Vector3[] shrines={new Vector3(-3.2f,1.3f,3.8f),new Vector3(0,1.3f,5.1f),new Vector3(3.2f,1.3f,3.8f)};
    readonly Transform[] orbs=new Transform[3];
    readonly List<Bounds> obstacles=new List<Bounds>();
    Material wood,wall,trim,floor,red,blue,gold;
    int moveFinger=-1,lookFinger=-1;
    Vector2 origin,stick;
    Material Paint(Color c){var m=new Material(Resources.Load<Shader>("HallOpaque"));m.color=c;return m;}
    Transform Block(string name,Vector3 p,Vector3 scale,Material material,bool obstacle=false,PrimitiveType type=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(root.transform,false);
        o.transform.localPosition=p;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;
        if(obstacle)obstacles.Add(new Bounds(p,scale+new Vector3(.42f,0,.42f)));
        return o.transform;
    }
    void Box(string n,float x,float y,float z,float a,float b,float c,Material m,bool solid=false){Block(n,new Vector3(x,y,z),new Vector3(a,b,c),m,solid);}
    public void Build(){
        root=new GameObject("Midnight Hall");
        wood=Paint(new Color(.23f,.10f,.065f));wall=Paint(new Color(.10f,.075f,.13f));
        trim=Paint(new Color(.62f,.35f,.13f));floor=Paint(new Color(.17f,.11f,.12f));
        red=Paint(new Color(.95f,.30f,.19f));blue=Paint(new Color(.25f,.76f,.95f));gold=Paint(new Color(1,.74f,.25f));
        Box("Floor",0,-.12f,0,9,.24f,12,floor);Box("Ceiling",0,3.4f,0,9,.2f,12,wood);
        Box("North wall",0,1.65f,6,9,3.3f,.2f,wall);Box("South wall",0,1.65f,-6,9,3.3f,.2f,wall);
        foreach(int side in new[]{-1,1}){
            Box("Side wall",side*4.5f,1.65f,0,.2f,3.3f,12,wall);
            for(int z=-5;z<=5;z+=2){
                Box("Oak column",side*4.34f,1.65f,z,.18f,3.3f,.2f,wood);
                Box("Lantern",side*4.16f,2.4f,z,.24f,.45f,.28f,gold);
            }
            Box("Dado",side*4.33f,.48f,0,.12f,.8f,12,wood);
            Box("Brass rail",side*4.22f,1,0,.12f,.08f,12,trim);
            for(int z=-4;z<=0;z+=3){
                Box("Table",side*2.7f,.77f,z,1.25f,.13f,1.15f,wood,true);
                Box("Table leg",side*2.7f,.37f,z,.24f,.74f,.24f,trim);
            }
        }
        for(int i=-4;i<=4;i++)Box("Floor seam",i,.01f,0,.025f,.012f,12,wood);
        Box("Runner",0,.025f,0,1.65f,.025f,10.6f,red);
        Box("Door",0,1.25f,-5.86f,1.8f,2.5f,.14f,wood);
        Box("Door frame",0,2.55f,-5.72f,2.05f,.12f,.18f,trim);
        for(int i=0;i<3;i++){
            Vector3 p=shrines[i];
            Box("Pedestal",p.x,.55f,p.z,.8f,1.1f,.8f,wood,true);
            Box("Pedestal rim",p.x,1.11f,p.z,1,.1f,1,trim);
            orbs[i]=Block("Charm "+i,p+Vector3.up*.3f,Vector3.one*.42f,i==0?blue:i==1?red:gold,false,PrimitiveType.Sphere);
        }
        root.SetActive(false);
    }
    public void SetActive(bool active,bool rest){
        root.SetActive(active);moveFinger=lookFinger=-1;stick=Vector2.zero;
        if(active){pos=new Vector3(0,1.63f,rest?-5:-3.8f);yaw=0;pitch=0;}
    }
    public int Near(){
        int best=-1;float distance=1.65f;
        for(int i=0;i<3;i++){float d=Vector2.Distance(new Vector2(pos.x,pos.z),new Vector2(shrines[i].x,shrines[i].z));if(d<distance){distance=d;best=i;}}
        return best;
    }
    bool Free(Vector3 p){
        if(Mathf.Abs(p.x)>4.12f||Mathf.Abs(p.z)>5.62f)return false;
        foreach(var b in obstacles)if(p.x>b.min.x&&p.x<b.max.x&&p.z>b.min.z&&p.z<b.max.z)return false;
        return true;
    }
    void Move(Vector2 input,float dt){
        if(input.sqrMagnitude>1)input.Normalize();
        Vector3 delta=Quaternion.Euler(0,yaw,0)*new Vector3(input.x,0,input.y)*2.65f*dt;
        Vector3 candidate=pos+new Vector3(delta.x,0,0);if(Free(candidate))pos=candidate;
        candidate=pos+new Vector3(0,0,delta.z);if(Free(candidate))pos=candidate;
    }
    public void Tick(Camera cam,float dt){
        Vector2 input=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
        yaw+=((Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0))*100*dt;
        if(Input.GetMouseButton(1)){yaw+=Input.GetAxis("Mouse X")*3;pitch-=Input.GetAxis("Mouse Y")*3;}
        foreach(Touch touch in Input.touches){
            int id=touch.fingerId;Vector2 p=touch.position;
            if(touch.phase==TouchPhase.Began&&p.y<Screen.height*.76f){
                if(p.x<Screen.width*.44f&&moveFinger<0){moveFinger=id;origin=p;}
                else if(p.x>Screen.width*.56f&&lookFinger<0)lookFinger=id;
            }
            bool end=touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled;
            if(id==moveFinger){if(end){moveFinger=-1;stick=Vector2.zero;}else stick=Vector2.ClampMagnitude((p-origin)/(Screen.height*.12f),1);}
            if(id==lookFinger){if(end)lookFinger=-1;else if(touch.phase==TouchPhase.Moved){yaw+=touch.deltaPosition.x*.16f;pitch-=touch.deltaPosition.y*.16f;}}
        }
        if(Input.touchCount==0){moveFinger=lookFinger=-1;stick=Vector2.zero;}
        Move(input+stick,dt);pitch=Mathf.Clamp(pitch,-55,55);
        cam.transform.position=pos;cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        for(int i=0;i<3;i++)orbs[i].localPosition=shrines[i]+Vector3.up*(.3f+.08f*Mathf.Sin(Time.time*2+i));
    }
    public void DrawControls(float w){
        GUI.Box(new Rect(20,495,105,90),"Движение");
        GUI.Box(new Rect(w-125,495,105,90),"Обзор");
    }
}
