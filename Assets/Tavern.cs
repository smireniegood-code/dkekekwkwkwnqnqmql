using UnityEngine;
using static Match;
using System.Collections.Generic;

public class Tavern : MonoBehaviour {
    readonly Match m=new Match();
    readonly Texture2D[] pages=new Texture2D[6];
    readonly Transform[] glasses=new Transform[3], liquid=new Transform[3];
    AudioSource voice;
    Camera cam;
    Shader amber;
    Material portrait;
    Transform actor,room,rig;
    Animator rigAnimator;
    bool mute;
    int frame=-1;
    float focus;
    Material Mat(Color color,int order,float gloss=0){
        var mat=new Material(amber){color=color,renderQueue=order};
        mat.SetFloat("_Gloss",gloss);
        return mat;
    }
    Transform Quad(string name,Material mat,float z,float y,float size){
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name=name;q.transform.position=new Vector3(0,y,z);
        q.transform.localScale=Vector3.one*size;
        q.GetComponent<Renderer>().sharedMaterial=mat;
        Destroy(q.GetComponent<Collider>());
        return q.transform;
    }
    // Rotate a cross-section around the vertical axis. Each pair is radius, height.
    Transform Turn(Transform parent,string name,Material mat,params float[] profile){
        const int steps=48;
        var vertices=new List<Vector3>();var indices=new List<int>();
        for(int j=0;j<profile.Length;j+=2){
            for(int i=0;i<steps;i++){
                float angle=i*Mathf.PI*2/steps;
                vertices.Add(new Vector3(profile[j]*Mathf.Sin(angle),profile[j+1],profile[j]*Mathf.Cos(angle)));
                if(j==0)continue;
                int a=vertices.Count-1,b=a+(i==steps-1?1-steps:1);
                indices.AddRange(new[]{a-steps,b-steps,a,a,b-steps,b});
            }
        }
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);
        var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return obj.transform;
    }
    Material Surface(Color color,float gloss=.15f){
        var mat=new Material(Shader.Find("Standard"));
        mat.color=color;mat.SetFloat("_Glossiness",gloss);return mat;
    }
    void Solid(string name,Vector3 position,Vector3 size,Material material){
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;obj.transform.SetParent(room,false);
        obj.transform.localPosition=position;obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=material;
    }
    void Lamp(string name,Vector3 position,Color color,float intensity,float range){
        var obj=new GameObject(name);obj.transform.SetParent(room,false);
        obj.transform.localPosition=position;
        var light=obj.AddComponent<Light>();light.type=LightType.Point;
        light.color=color;light.intensity=intensity;light.range=range;
        light.shadows=LightShadows.None;
    }
    void BuildRoom(){
        room=new GameObject("Spatial tavern").transform;
        var oak=Surface(new Color(.22f,.105f,.045f));
        var dark=Surface(new Color(.075f,.038f,.025f));
        var plaster=Surface(new Color(.32f,.24f,.17f));
        var brass=Surface(new Color(.55f,.32f,.12f),.5f);
        Solid("Floor",new Vector3(0,-.12f,0),new Vector3(10,.24f,10),oak);
        Solid("Rear wall",new Vector3(0,1.8f,3.1f),new Vector3(10,3.6f,.2f),plaster);
        Solid("Left wall",new Vector3(-4.9f,1.8f,0),new Vector3(.2f,3.6f,6.2f),plaster);
        Solid("Right wall",new Vector3(4.9f,1.8f,0),new Vector3(.2f,3.6f,6.2f),plaster);
        Solid("Ceiling",new Vector3(0,3.65f,0),new Vector3(10,.2f,6.2f),dark);
        Solid("Table top",new Vector3(0,.745f,-.65f),new Vector3(2.5f,.1f,1.45f),oak);
        foreach(float x in new[]{-1.05f,1.05f})
            foreach(float z in new[]{-1.18f,-.12f})
                Solid("Table leg",new Vector3(x,.35f,z),new Vector3(.14f,.7f,.14f),dark);
        for(int i=-4;i<=4;i++){
            Solid("Wall timber",new Vector3(i*1.1f,1.8f,2.96f),new Vector3(.13f,3.6f,.16f),dark);
            Solid("Floor seam",new Vector3(i*1.1f,.005f,0),new Vector3(.018f,.012f,6),dark);
        }
        Solid("Wainscot",new Vector3(0,.65f,2.94f),new Vector3(9.8f,1.3f,.12f),oak);
        foreach(float x in new[]{-2.1f,2.1f}){
            Solid("Sconce",new Vector3(x,2.1f,2.76f),new Vector3(.16f,.34f,.18f),brass);
            Lamp("Warm sconce",new Vector3(x,2.35f,2.5f),new Color(1,.63f,.32f),1.6f,5);
        }
        Lamp("Table fill",new Vector3(0,2.8f,-1.2f),new Color(1,.82f,.62f),1.2f,5);
        RenderSettings.ambientLight=new Color(.32f,.28f,.24f);
    }
    void Start(){
        heart=Symbol(true);star=Symbol(false);
        bold=Resources.Load<Font>("PT_Sans-Web-Bold");
        body=Resources.Load<Font>("PT_Sans-Web-Regular");
        display=Resources.Load<Font>("PT_Serif-Web-Bold");
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=30;
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        Screen.orientation=ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait=false;
        Screen.autorotateToPortraitUpsideDown=false;
        Screen.autorotateToLandscapeLeft=true;
        Screen.autorotateToLandscapeRight=true;
        cam=gameObject.AddComponent<Camera>();cam.fieldOfView=36;cam.nearClipPlane=.05f;
        gameObject.AddComponent<AudioListener>();voice=gameObject.AddComponent<AudioSource>();
        m.play=id=>{voice.Stop();if(!mute&&id>=0){voice.clip=Resources.Load<AudioClip>(id.ToString());voice.Play();}};
        amber=Resources.Load<Shader>("Amber");
        BuildRoom();
        string[] names={"hearts","sip","reactions","pour","farewell","haunt"};
        for(int i=0;i<pages.Length;i++)pages[i]=Resources.Load<Texture2D>(names[i]);
        portrait=Mat(Color.white,3001);
        actor=Quad("Мелодия",portrait,0,1.59f,1.53f);
        // Optional Resources/MelodyRig prefab: authored facing +Z, seated at local origin.
        // Animator controller must expose Float Drunkenness and Int Pose.
        var prefab=Resources.Load<GameObject>("MelodyRig");
        if(prefab!=null){
            var instance=Instantiate(prefab);
            var animator=instance.GetComponentInChildren<Animator>();
            if(animator!=null && animator.runtimeAnimatorController!=null &&
                System.Array.Exists(animator.parameters,p=>p.name=="Drunkenness" && p.type==AnimatorControllerParameterType.Float) &&
                System.Array.Exists(animator.parameters,p=>p.name=="Pose" && p.type==AnimatorControllerParameterType.Int)){
                rig=instance.transform;rigAnimator=animator;
                animator.applyRootMotion=false;
                actor.gameObject.SetActive(false);
            }else{
                Debug.LogWarning("MelodyRig missing required animator parameters; retaining portrait.");
                Destroy(instance);
            }
        }
        var brass=Mat(new Color(.65f,.37f,.12f),3006,.65f);
        var clear=Mat(new Color(.75f,.91f,1,.19f),3005,.85f);
        var drink=Mat(new Color(.86f,.36f,.06f,.89f),3004,.38f);
        var shade=Mat(new Color(.07f,.025f,.01f,.52f),3002);
        for(int i=0;i<3;i++){
            var g=glasses[i]=new GameObject("Хрусталь "+(i+1)).transform;
            Turn(g,"Shadow",shade,0,0,.14f,0);
            Turn(g,"Glass",clear,0,.004f,.084f,.004f,.09f,.016f,.118f,.262f,.11f,.262f,.08f,.04f,0,.04f);
            Turn(g,"Foot",brass,.085f,.006f,.091f,.016f,.09f,.023f);
            Turn(g,"Lip",brass,.118f,.253f,.119f,.262f,.109f,.262f);
            liquid[i]=Turn(g,"Honey",drink,.077f,0,.098f,.155f,0,.155f);
            liquid[i].localPosition=Vector3.up*.039f;
        }
    }
    void Pose(int n){
        if(frame==n)return;frame=n;
        int cols=n>=24&&n<32?4:3,j=n>=32?n-32:n%(cols*2);
        portrait.mainTexture=pages[n>=32?5:n>=24?4:n/6];
        portrait.mainTextureScale=new Vector2(1f/cols-.002f,.498f);
        portrait.mainTextureOffset=new Vector2((j%cols)/(float)cols+.001f,.501f-j/cols*.5f);
    }
    void Update(){
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(m.state==MENU)Application.Quit();
            else if(m.state>=END)m.home();else Pause();
        }
        if(m.paused)return;
        float dt=Mathf.Min(.1f,Time.deltaTime);m.t+=dt;m.update();
        float t=m.t;
        int s=m.state,n=t%5>4.78f?1:t%5>3?2:0;
        bool table=s>=FILL&&s<=REACT&&!m.wheel;
        float f=(t-.36f)/m.pourTime();
        focus=Mathf.Lerp(focus,m.peek||s==LIFT?1:0,1-Mathf.Exp(-6*dt));
        cam.transform.position=new Vector3(Mathf.Sin(Time.time*.7f)*.018f,1.32f,-3.3f+focus*.13f);
        cam.transform.rotation=Quaternion.Euler(2.4f*focus,0,0);

        float ax=s==MENU?cam.aspect*.44f:0,ay=1.59f;
        if(s==FILL){
            float u=f-Mathf.Floor(f);
            n=f<0?18:u<.74f?20:19;
            ax=.58f*(Mathf.Clamp(Mathf.Floor(f)+Mathf.SmoothStep(0,1,Mathf.InverseLerp(.74f,1,u)),0,2)-1);
        }
        if(s==DRINK)n=m.ate?(t<.24?6:t<.58?7:t<1.01?12:t<1.98?13:14):(t<.18?6:t<.63?7:t<.97?8:t<1.2?9:t<1.74?10:t<2.1?9:11);
        if(s==REACT)n=m.ate?14:m.v[m.other]>=30?5:4;
        if(s==VISIT)n=t<.39f?36:37;
        if(s==SPIN)n=17;
        if(s==RESULT)n=m.hit?5:4;
        if(s==FALL){
            float z=t-(m.mogg?1.55f:0);
            n=z<0?5:!m.mel?16:z<.34?32:z<.72?33:z<1.35?34:35;
            if(n==35)ay+=z-1.6f;
        }
        if(s==END)n=m.ending==4?14:m.lives==0?15:16;
        if(s==CREDITS)n=24+Mathf.Min(7,(int)(t*1.6f)%8);
        Pose(n);
        actor.position=new Vector3(ax,ay,0);
        // Keep the existing portrait as a fallback until a licensed rig is imported.
        if(rig != null){
            rigAnimator.speed=1f;
            rig.position=new Vector3(ax,.795f,0);
            rig.rotation=Quaternion.Euler(0,180,0);
            rigAnimator.SetFloat("Drunkenness",Mathf.Clamp01(m.her/100f),.18f,dt);
            rigAnimator.SetInteger("Pose",n);
        }
        for(int i=0;i<3;i++){
            var g=glasses[i];
            bool visible=table&&!(s>=PICK&&s!=LIFT&&i==m.chosen)&&!(s>=DRINK&&i==m.other);
            g.gameObject.SetActive(visible);if(!visible)continue;
            float lift=s==LIFT&&m.chosen==i?Mathf.SmoothStep(0,1,t):0;
            g.position=new Vector3(.43f*(i-1)*(1-lift),.795f+.32f*Mathf.Sin(lift*2.7f),-.78f-lift*1.44f);
            g.rotation=Quaternion.Euler(lift*43,0,-lift*9);
            liquid[i].localScale=new Vector3(1,s==FILL?Mathf.Clamp01((f-i)*1.45f):1,1);
        }
    }
    void Pause(){
        m.paused=!m.paused;
        if(rigAnimator!=null)rigAnimator.speed=m.paused?0f:1f;
        if(m.paused)voice.Pause();else voice.UnPause();
    }
    GUIStyle text;
    Texture2D heart, star;
    static Texture2D Symbol(bool isHeart){
        const int n=96;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float a=Mathf.Abs(2f*(x+.5f)/n-1),b=2f*(y+.5f)/n-1;
            float dx=a*1.24f,dy=b*1.32f+.12f;
            float r=dx*dx+dy*dy-1;
            bool inside=isHeart?r*r*r<=dx*dx*dy*dy*dy:
                Mathf.Pow(a,.66f)+Mathf.Pow(Mathf.Abs(b),.66f)<.98f;
            tex.SetPixel(x,y,new Color(1,1,1,inside?1:0));
        }
        tex.wrapMode=TextureWrapMode.Clamp;tex.Apply(true,true);return tex;
    }
    void Icon(Texture2D icon,float x,float y,float size,Color tint){
        GUI.color=tint;
        GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),icon);
        GUI.color=Color.white;
    }
    void Score(float x,string name,int lives,int points){
        Tile(x,189,175,100,"",22);
        text.font=bold;text.wordWrap=false;text.fontSize=21;
        float top=m.wheel?189:171;
        GUI.Label(new Rect(x-86,top-16,118,32),name,text);
        Icon(heart,x+42,top,21,new Color(1,.54f,.43f));
        GUI.Label(new Rect(x+52,top-16,31,32),lives.ToString(),text);
        if(!m.wheel){
            text.fontSize=25;
            GUI.Label(new Rect(x-84,187,168,41),points+" / 100",text);
        }
    }
    Font bold,body,display;
    void RectFill(Rect r,Color color){
        GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    bool Tile(float x,float y,float width,float height,string s,int size,bool action=false){
        var r=new Rect(x-width/2,y-height/2,width,height);
        RectFill(r,new Color(.84f,.59f,.32f,.92f));
        RectFill(new Rect(r.x+1,r.y+1,width-2,height-2),action?new Color(.06f,.23f,.18f,.98f):new Color(.11f,.07f,.04f,.97f));
        text.font=size>=40?display:height>=100&&size<=21?body:bold;
        text.fontSize=size;
        text.wordWrap=height>=80;
        var content=new GUIContent(s);
        while(text.fontSize>15 && (text.wordWrap?text.CalcHeight(content,width)>height-4:text.CalcSize(content).x>width-4))
            text.fontSize--;
        if(action)return GUI.Button(r,content,text);
        GUI.Label(r,content,text);return false;
    }
    void OnGUI(){
        if(text==null){
            text=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,fontStyle=FontStyle.Normal,padding=new RectOffset(5,5,1,1)};
            text.normal.textColor=new Color(1,.93f,.8f);
        }
        Rect safe=Screen.safeArea;
        float scale=Mathf.Max(.01f,Mathf.Min(safe.height/600f,safe.width/960f));
        float w=safe.width/scale,x=w/2;
        float top=Screen.height-safe.yMax+(safe.height-600f*scale)*.5f;
        GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,top,0),Quaternion.identity,new Vector3(scale,scale,1));
        int s=m.state;
        if(s==MENU){
            float a=w*.26f;
            Tile(a,159,350,96,"Мелодия",56);
            if(Tile(a,275,330,68,"Дуэль на рюмках",27,true))m.start(false);
            if(Tile(a,359,330,68,"Русская рулетка",27,true))m.start(true);
            if(Tile(a,454,290,50,"Канал разработчика",19,true))Application.OpenURL("https://t.me/plugkids");
            return;
        }
        if(m.paused||s==RECAP){
            RectFill(new Rect(0,0,w,600),new Color(0,0,0,.62f));
            Tile(x,144,560,76,m.paused?"Пауза":m.endings[m.ending][0],32);
            Tile(x,248,560,120,!m.paused?m.endings[m.ending][1]:m.wheel?
                "Одна из шести звёзд отнимает жизнь. Передать ход можно один раз за ряд.":
                "При 100 очках сгорает сердце. Взгляд открывает рюмку, замена меняет все три. На 30 и 60 очках вы получаете обе карты.",21);
            if(m.paused&&Tile(x,354,320,58,"Продолжить",22,true))Pause();
            if(Tile(x,424,320,58,"Ещё партию",22,true))m.start(m.wheel);
            if(Tile(x,494,320,58,"К режимам",22,true))m.home();
            return;
        }
        if(s>=END){
            Tile(x,515,660,100,s==CREDITS?"Мелодия • @ko3aky\nГолос • Екатерина · ElevenLabs":m.sceneLines[m.ending][m.t<3.65?0:1],23);
            if(Tile(w-98,43,168,50,"Пропустить",19,true)){if(s==END)m.credits();else m.go(RECAP);}
            return;
        }
        if(Tile(89,42,138,52,"Меню",22,true))Pause();
        if(Tile(w-98,42,155,52,mute?"Без звука":"Звук",21,true)){mute=!mute;voice.mute=mute;}
        float a1=Mathf.Min(w*.115f,144);
        Score(a1,"ВЫ",m.mine,m.me);
        Score(w-a1,"МЕЛОДИЯ",m.lives,m.her);
        if(s==FALL||s==VISIT||s==DRINK&&m.ate&&m.t>.58f){
            Tile(x,462,400,72,s==VISIT?"БУХАЙ, БЛЯТЬ!":s==DRINK?"МАТЬ ЕБАЛ":m.mogg&&m.t<1.55?"МОГГНУТ":(m.mel?"Мелодия":"Вы")+"   −1 жизнь",29);
            return;
        }
        Tile(w-a1,325,180,90,m.talk,19);
        if(m.wheel){
            int k=s==SPIN?(m.spent+(int)(m.t*15))%6:s==RESULT?m.spent:-1;
            for(int i=0;i<6;i++){
                float sx=x+(i-2.5f)*72;
                Tile(sx,441,62,62,i<m.spent?"·":"",25);
                if(i>=m.spent)Icon(star,sx,441,i==k?42:25,i==k?new Color(1,.64f,.16f):Color.white);
            }
        }else for(int i=0;i<3;i++){
            if(!glasses[i].gameObject.activeSelf||s==FILL)continue;
            Vector3 at=cam.WorldToScreenPoint(glasses[i].position+Vector3.up*.123f);
            var r=new Rect((at.x-safe.x)/scale-57,(Screen.height-at.y-top)/scale-57,114,114);
            if(s==READY&&GUI.Button(r,GUIContent.none,GUIStyle.none))m.choose(i);
            Tile(r.center.x,r.center.y,53,36,m.known[i]?"+"+m.v[i]:"?",22);
        }
        if(Tile(130,551,220,62,m.wheel?"Испытать удачу":m.peek?"Отмена":"Взгляд  ×"+m.looks,21,s==READY&&(m.wheel||m.looks>0)))m.card(false);
        if(Tile(w-130,551,220,62,m.wheel?"Передать":"Замена  ×"+m.swaps,21,s==READY&&(m.wheel?!m.passed:m.swaps>0)))m.card(true);
        var sorted=(int[])m.v.Clone();System.Array.Sort(sorted);
        Tile(x,551,Mathf.Min(336,w-500),58,m.wheel?"Одна метка из "+(6-m.spent):"Раунд "+m.round+"    ·    "+string.Join(" / ",sorted),19);
    }
}
