using UnityEngine;
using V = UnityEngine.Vector3;

public partial class Tavern {
    const uint Oak=0x9c503200, Walnut=0x562b2200, Dark=0x341e2200, Gold=0xeaa24bb0,
        Lapis=0x19357a60, Plum=0x52223760, Wax=0xffdb9560, Flame=0xffdc86ff,
        Moon=0x9af8ffff, Aqua=0x368fe5ff, Indigo=0x382c8160, Ink=0x110e2260;
    Transform moonDoor,boxLid,clockKey,clockHand;
    GameObject chamber;
    static Texture2D Grain(){
        var wood=new Texture2D(256,128,TextureFormat.RGBA32,true);
        var pixels=new Color32[256*128];
        for(int j=0;j<128;j++)for(int i=0;i<256;i++){
            float x=i/256f,y=j/128f;
            float wave=Mathf.Sin(2*Mathf.PI*x),offset=wave*(1.2f+.8f*Mathf.Cos(19*y));
            float value=.8f+.1f*Mathf.Sin(75.4f*y+offset)+.07f*Mathf.Cos(345.6f*y+3*offset)
                       +.14f*Mathf.PerlinNoise(i*.03f,j*.55f);
            pixels[i+j*256]=new Color(value,value,value,1);
        }
        wood.SetPixels32(pixels);wood.Apply(true,true);return wood;
    }
    void BuildHall(){
        room=new GameObject("Таверна • Двенадцатый такт").transform;
        var surface=new Material(Resources.Load<Shader>("Nocturne")){mainTexture=Grain()};
        var h=new HallMesh(room,surface,"Зал");
        for(int i=0;i<16;i++){
            float z=2.69f-.625f*i;
            for(int j=-2;j<=2;j++){
                h.Panel((i+j)%3==0?Walnut:Oak,j*2,-.067f,z,1.995f,.13f,.62f,.004f);
                h.Panel(Dark,j*2,3.68f,z,2.01f,.16f,.63f);
            }
            if(i%4==1)h.Panel(Walnut,0,3.47f,z,10,.26f,.22f);
        }
        for(int i=0;i<4;i++){
            h.Frame(i==1?5:i==3?-5:0,i==0?3:i==2?-7:-2,90*i);
            for(int j=-2;j<=2;j++){
                float x=j*2;
                if(i==2&&j==0){
                    h.Panel(Dark,x,3.1f,0,2,1.2f,.2f);continue;
                }
                h.Panel(Plum,x,1.8f,.08f,2.01f,3.6f,.2f);
                h.Panel(Walnut,x,.56f,-.07f,2,1.12f,.1f);
                h.Panel(Gold,x,1.13f,-.1f,2,.034f,.17f);
                h.Panel(Walnut,x,3.26f,-.13f,2,.23f,.22f);
                foreach(int side in new[]{-1,1}){
                    h.Panel(Dark,x+side*.96f,1.8f,-.1f,.11f,3.6f,.21f);
                    h.Panel(Oak,x+side*.45f,.54f,-.13f,.71f,.81f,.035f,.09f);
                }
                if((i%2==1&&(j==0||j==1))||(i==0&&Mathf.Abs(j)==2))
                    Rose(h,x,2.15f,-.19f);
                if(i==2||i%2==1&&j==-2){
                    h.Panel(Gold,x,1.74f,-.24f,.24f,.04f,.46f);
                    h.Panel(Walnut,x,1.68f,-.064f,.32f,.48f,.1f,.075f);
                    Candle(h,x,1.76f,-.33f);
                }
            }
        }
        h.Frame();
        Bar(h);
        for(int side=-1;side<=1;side+=2){
            float x=3.54f*side;
            Table(h,x,-5.56f);
            Stool(h,x,-4.56f);
            Stool(h,x-side*1.03f,-5.56f);
            Candle(h,x,.91f,-5.56f);
            Bottle(h,x+.33f,.91f,-5.74f,0);
            Table(h,x,-1);
            if(side>0)Gramophone(h,x,-1);
            else Chest(h,x,-1,surface);
        }
        h.Frame(-4.77f,-3,270);
        Picture(h);
        h.Frame(4.77f,-3,90);
        ClockFace(h,surface);
        h.Frame();
        Chandelier(h);
        h.Flush();
        chamber=new GameObject("Комната эха");
        chamber.transform.SetParent(room,false);
        chamber.SetActive(false);
        h=new HallMesh(chamber.transform,surface,"Коридор и комната эха");
        for(int i=0;i<6;i++){
            float z=-7.5f-i;
            float w=i<2?2:6;
            h.Panel(i%2==0?Oak:Walnut,0,-.08f,z,w,.16f,.997f);
            h.Panel(Dark,0,3.64f,z,w,.18f,1);
            foreach(int side in new[]{-1,1}){
                h.Panel(Indigo,side*w/2,1.8f,z,.18f,3.61f,1.01f);
                h.Panel(Walnut,side*w/2,1.5f,z+.46f,.28f,3,.14f);
                h.Panel(Gold,side*w/2,1,z,.23f,.04f,1);
            }
        }
        foreach(int side in new[]{-1,1}){
            h.Panel(Plum,side*2,1.8f,-9,2,3.6f,.16f);
            h.Panel(Gold,side*.83f,1.62f,-8,.35f,.04f,.24f);
            Candle(h,side*.73f,1.64f,-8);
        }
        h.Frame(0,-13,180);
        h.Panel(Lapis,0,1.8f,0,6,3.6f,.16f);
        for(int i=-1;i<2;i++)Rose(h,1.91f*i,2.04f,-.17f);
        h.Frame();
        Table(h,0,-11.65f);
        h.Panel(Wax,0,.92f,-11.65f,.4f,.02f,.53f);
        for(int i=0;i<5;i++)h.Panel(Ink,-.02f,.934f,-11.76f+.05f*i,.27f,.005f,.01f);
        Candle(h,.44f,.91f,-11.65f);
        h.Flush();
        moonDoor=new GameObject("Дверь часовщика").transform;
        moonDoor.SetParent(room,false);moonDoor.localPosition=new V(-1,0,-7);
        h=new HallMesh(moonDoor,surface,"Дверь");
        for(int i=0;i<8;i++)h.Panel(Walnut,.125f+i*.25f,1.25f,0,.245f,2.5f,.14f);
        foreach(float y in new[]{.22f,2.24f})h.Panel(Gold,1,y,.08f,1.91f,.058f,.034f);
        h.Panel(Gold,1,1.51f,.08f,.75f,.75f,.038f,.04f,45);
        h.Panel(Lapis,1,1.51f,.105f,.67f,.67f,.04f,.04f,45);
        h.Pole(Gold,new V(1.7f,1,.05f),new V(1.7f,1,.22f),.07f);
        h.Flush();
        Lamp("Левое бра",new V(-2.42f,2.14f,2.4f),new Color(1,.63f,.32f),1.6f,5);
        Lamp("Правое бра",new V(2.42f,2.14f,2.4f),new Color(1,.63f,.32f),1.6f,5);
        Lamp("Люстра",new V(0,2.8f,-1.2f),new Color(1,.82f,.62f),1.2f,5);
        RenderSettings.ambientLight=new Color(.32f,.28f,.24f);
    }
    static void Rose(HallMesh h,float x,float y,float z){
        V p=new V(x,y,z);
        h.Lathe(Gold,p,V.back,32,.81f,0,.79f,.07f,.74f,.07f,.73f,0);
        h.Lathe(Lapis,p,V.back,32,.76f,.008f,0,.008f);
        for(int i=0;i<12;i++){
            float angle=i*30;
            V a=Quaternion.AngleAxis(angle,V.back)*V.up;
            h.Panel(i%2==0?Aqua:Indigo,x+a.x*.472f,y+a.y*.472f,z-.023f,.18f,.48f,.022f,.088f,-angle);
            h.Pole(Gold,p+a*.28f+V.back*.044f,p+a*.71f+V.back*.044f,.009f,4);
        }
        h.Lathe(Gold,p,V.back,24,.28f,.01f,.27f,.07f,.245f,.07f);
        h.Lathe(Moon,p,V.back,24,.25f,.05f,0,.05f);
        h.Lathe(Lapis,p+V.right*.067f+V.up*.04f,V.back,24,.181f,.062f,0,.062f);
    }
    static void Bar(HallMesh h){
        h.Panel(Oak,0,.745f,-.65f,2.5f,.1f,1.45f,.047f);
        h.Panel(Gold,0,.694f,-.65f,2.49f,.018f,1.44f);
        h.Panel(Dark,0,.34f,-.65f,2.32f,.68f,1.26f);
        for(int i=-2;i<=2;i++){
            h.Panel(Walnut,i*.44f,.35f,-1.297f,.4f,.54f,.05f,.07f);
            h.Panel(Gold,i*.44f,.35f,-1.33f,.14f,.14f,.02f,.01f,45);
        }
        foreach(int side in new[]{-1,1}){
            float x=side*3.1f;
            h.Panel(Walnut,x,.51f,.18f,3.73f,1.02f,.68f);
            h.Panel(Oak,x,1.03f,.18f,3.8f,.09f,.84f);
            h.Panel(Gold,x,.977f,.18f,3.79f,.023f,.83f);
            for(int j=0;j<5;j++)Bottle(h,x+(j-2)*.24f,1.075f,.22f,j);
            Candle(h,side*1.74f,1.075f,.07f);
            h.Panel(Gold,side*2.42f,1.82f,2.66f,.24f,.04f,.69f);
            Candle(h,side*2.42f,1.84f,2.45f);
        }
        for(int i=0;i<3;i++){
            float y=1+i*.61f;
            h.Panel(Walnut,0,y,2.64f,4.36f,.075f,.53f);
            h.Panel(Gold,0,y,2.36f,4.36f,.023f,.02f);
            for(int j=-8;j<=8;j++){
                float x=j*.24f;
                if((j+9+i)%7<4)Bottle(h,x,y+.038f,2.59f,j+9+i);
                else for(int k=-1;k<=1;k++){
                    float height=.27f+.03f*((j+10+k)%5);
                    h.Panel(k==0?Lapis:Plum,x+k*.08f,y+.038f+height/2,2.61f,.073f,height,.26f);
                    h.Panel(Gold,x+k*.08f,y+.12f,2.47f,.073f,.017f,.02f);
                }
            }
        }
    }
    static void Bottle(HallMesh h,float x,float y,float z,int k){
        float t=.29f+k%4*.039f;
        var p=new V(x,y,z);
        h.Lathe(k%3==0?0x307a66b0u:k%3==1?0x883957b0u:0x255886b0u,p,V.up,10,
            .071f,0,.081f,.024f,.081f,t*.63f,.036f,t*.78f,.034f,t,.04f,t+.018f,0,t+.018f);
        h.Lathe(k%2==0?Wax:Gold,p,V.up,10,.082f,.064f,.082f,.153f);
    }
    static void Candle(HallMesh h,float x,float y,float z){
        var p=new V(x,y,z);
        h.Lathe(Gold,p,V.up,10,0,0,.11f,0,.032f,.053f,.032f,.19f,.096f,.22f,0,.22f);
        h.Lathe(Wax,p,V.up,10,.052f,.22f,.052f,.39f,0,.39f);
        h.Lathe(Flame,p,V.up,8,0,.39f,.036f,.43f,0,.54f);
    }
    static void Table(HallMesh h,float x,float z){
        var p=new V(x,0,z);
        h.Lathe(Dark,p,V.up,20,.53f,.002f,0,.002f);
        h.Lathe(Walnut,p,V.up,20,.43f,0,.42f,.055f,.13f,.18f,.093f,.64f,.35f,.805f,.59f,.815f,.62f,.854f);
        h.Lathe(Gold,p,V.up,24,.621f,.854f,.621f,.868f);
        h.Lathe(Oak,p,V.up,24,.62f,.868f,.595f,.91f,0,.91f);
    }
    static void Stool(HallMesh h,float x,float z){
        var p=new V(x,0,z);
        h.Lathe(Dark,p,V.up,16,.29f,.002f,0,.002f);
        h.Lathe(Walnut,p,V.up,16,.22f,0,.216f,.044f,.06f,.135f,.06f,.44f,.26f,.55f);
        h.Lathe(Gold,p,V.up,16,.26f,.55f,.26f,.575f);
        h.Lathe(Plum,p,V.up,16,.26f,.575f,.24f,.62f,0,.64f);
    }
    static void Gramophone(HallMesh h,float x,float z){
        h.Panel(Walnut,x,1.024f,z,.68f,.228f,.56f);
        h.Panel(Gold,x,1.087f,z,.687f,.024f,.574f);
        var p=new V(x,1.14f,z);
        h.Lathe(Ink,p,V.up,24,.238f,0,.238f,.018f,0,.018f);
        h.Lathe(Gold,p,V.up,16,.066f,.02f,0,.02f);
        V neck=p+new V(.22f,.27f,.18f);
        h.Pole(Gold,p+new V(.22f,0,.18f),neck,.03f);
        h.Lathe(Gold,neck,new V(-.7f,.58f,-.41f).normalized,14,.034f,0,.061f,.15f,
            .14f,.28f,.33f,.39f,.34f,.41f,.317f,.41f,.13f,.29f,.038f,.15f,0,0);
    }
    void Chest(HallMesh h,float x,float z,Material surface){
        h.Panel(Walnut,x,1.036f,z,.63f,.252f,.43f,.04f);
        h.Panel(Plum,x,1.17f,z,.56f,.014f,.39f,.04f);
        boxLid=new GameObject("Крышка шкатулки").transform;
        boxLid.SetParent(room,false);boxLid.localPosition=new V(x,1.171f,z+.215f);
        var lid=new HallMesh(boxLid,surface,"Резная крышка");
        lid.Panel(Oak,0,.057f,-.215f,.63f,.102f,.43f,.041f);
        lid.Panel(Gold,0,.058f,-.215f,.066f,.108f,.44f);
        lid.Flush();
        h.Panel(Gold,x,1.163f,z,.637f,.023f,.436f);
        h.Panel(Gold,x,1.104f,z-.228f,.106f,.135f,.04f);
        h.Panel(Ink,x,1.107f,z-.253f,.032f,.054f,.012f);
    }
    static void Picture(HallMesh h){
        h.Panel(Gold,0,1.73f,0,1.49f,1.19f,.12f);
        h.Panel(Dark,0,1.73f,-.061f,1.412f,1.115f,.04f);
        h.Panel(Indigo,0,1.73f,-.089f,1.34f,1.04f,.03f);
        h.Lathe(Flame,new V(.25f,1.89f,-.11f),V.back,32,.26f,0,0,0);
        for(int i=-3;i<=3;i++){
            float height=.13f+.09f*((i+4)%4);
            h.Panel(Lapis,i*.189f,1.235f+height/2,-.13f,.19f,height,.012f);
            h.Panel(Aqua,i*.189f,1.21f+height,-.142f,.038f,.067f,.01f);
        }
    }
    void ClockFace(HallMesh h,Material surface){
        V p=new V(0,1.8f,0);
        h.Lathe(Gold,p,V.back,36,.57f,0,.59f,.09f,.55f,.138f,.51f,.138f);
        h.Lathe(Ink,p,V.back,36,.525f,.118f,0,.118f);
        p+=V.back*.14f;
        for(int i=0;i<12;i++){
            V a=Quaternion.AngleAxis(i*30,V.forward)*V.up;
            h.Pole(Flame,p+a*.41f,p+a*.475f,.015f,6);
        }
        h.Pole(Gold,p,p+V.up*.41f,.018f);
        clockHand=new GameObject("Часовая стрелка").transform;
        clockHand.SetParent(room,false);clockHand.localPosition=new V(4.63f,1.8f,-3);
        var hand=new HallMesh(clockHand,surface,"Стрелка");
        hand.Pole(Gold,V.zero,new V(0,.23f,.15f),.026f);hand.Flush();
        clockKey=new GameObject("Ключ часовщика").transform;
        clockKey.SetParent(room,false);clockKey.localPosition=new V(4.57f,1.58f,-3);
        var key=new HallMesh(clockKey,surface,"Латунный ключ");
        key.Lathe(Gold,V.zero,V.left,14,.04f,0,.048f,.014f,.028f,.014f,.028f,0);
        key.Pole(Gold,V.down*.04f,V.down*.21f,.014f);
        foreach(float y in new[]{-.16f,-.20f})key.Pole(Gold,V.up*y,V.up*y+V.forward*.047f,.012f);
        key.Flush();
    }
    static void Chandelier(HallMesh h){
        V p=new V(0,2.66f,-2.8f);
        h.Lathe(Gold,p,V.up,24,.81f,0,.865f,.04f,.865f,.106f,.81f,.12f,.81f,0);
        for(int i=0;i<8;i++){
            var a=p+Quaternion.AngleAxis(45*i,V.up)*V.right*.84f;
            Candle(h,a.x,a.y+.11f,a.z);
            if(i%2==0)h.Pole(Gold,a,p+V.up*.86f,.018f);
        }
    }
}
