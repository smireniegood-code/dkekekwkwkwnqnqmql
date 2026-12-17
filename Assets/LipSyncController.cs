using UnityEngine;
using System;

// Speech.bytes contains 30 Hz amplitudes sampled at the current audio cursor.
// Read in LateUpdate so animation clips cannot reset the weights before rendering.
public sealed class LipSyncController : MonoBehaviour {
    static readonly string[] Names={"A","E","I","O","U","Blink","Happy","Joy","Sorrow","Angry","LookLeft","LookRight","LookDown"};
    readonly int[] keys=new int[Names.Length];
    readonly float[] weights=new float[Names.Length];
    readonly float[] samples=new float[256];
    SkinnedMeshRenderer face;
    AudioSource voice;
    byte[] data;
    int start,end;
    float blinkDelay=2,blinkTime;
    bool again;
    public bool paused;
    public int pose;
    public float horizontal,down,drunkenness;

    public void Bind(AudioSource source){
        voice=source;
        var track=Resources.Load<TextAsset>("Speech");
        if(track!=null)data=track.bytes;
        foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            var mesh=skin.sharedMesh;
            if(mesh==null||mesh.blendShapeCount==0)continue;
            for(int i=0;i<keys.Length;i++){
                keys[i]=-1;
                for(int j=0;j<mesh.blendShapeCount;j++){
                    string label=mesh.GetBlendShapeName(j);
                    if(label==Names[i]||label.EndsWith("."+Names[i],StringComparison.Ordinal)){keys[i]=j;break;}
                }
            }
            if(keys[0]>=0){face=skin;break;}
        }
        enabled=face!=null;
    }
    public void Line(int id){
        start=end=0;
        if(data==null||data.Length<172||id<0||id>=42)return;
        int a=BitConverter.ToInt32(data,id*4),b=BitConverter.ToInt32(data,id*4+4);
        if(a>=172&&a<b&&b<=data.Length){start=a;end=b;}
    }
    void Weight(int i,float target,float speed){
        if(keys[i]<0)return;
        weights[i]=Mathf.Lerp(weights[i],target,1-Mathf.Exp(-speed*Time.deltaTime));
        face.SetBlendShapeWeight(keys[i],weights[i]);
    }
    void LateUpdate(){
        if(paused||face==null)return;
        int frame=voice.isPlaying?start+5*Mathf.FloorToInt(voice.time*30):end;
        float fallback=0;
        if(start==0&&voice.isPlaying){
            voice.GetOutputData(samples,0);
            float power=0;
            foreach(float value in samples)power+=value*value;
            fallback=Mathf.Min(85,Mathf.Sqrt(power/samples.Length)*650);
        }
        for(int i=0;i<5;i++)Weight(i,frame>=start&&frame+4<end?data[frame+i]:i==0?fallback:0,32);
        blinkDelay-=Time.deltaTime;
        if(blinkDelay<=0){
            blinkTime=.17f;
            again=!again&&UnityEngine.Random.value<.09f;
            blinkDelay=again?.29f:UnityEngine.Random.Range(2,6f);
        }
        blinkTime=Mathf.Max(0,blinkTime-Time.deltaTime);
        float lid=Mathf.SmoothStep(0,35,Mathf.InverseLerp(.45f,1,drunkenness));
        Weight(5,Mathf.Max(lid,100*Mathf.Sin(Mathf.PI*blinkTime/.17f)),80);
        Weight(6,pose==4?55:pose==2||voice.isPlaying?16:0,11);
        Weight(7,pose==14||pose==16?65:0,10);
        Weight(8,pose==15||pose>=32&&pose<=35?62:0,8);
        Weight(9,pose==5||pose==37?56:0,12);
        float gaze=Mathf.Lerp(18,6,drunkenness);
        Weight(10,Mathf.Max(0,horizontal)*36,gaze);
        Weight(11,Mathf.Max(0,-horizontal)*36,gaze);
        Weight(12,down*38,gaze);
    }
}
