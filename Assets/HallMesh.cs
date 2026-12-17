using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

// Static scenery batched at construction. The low byte selects the surface response.
internal sealed class HallMesh {
    readonly List<V> positions=new List<V>(), normals=new List<V>();
    readonly List<Color32> colours=new List<Color32>();
    readonly List<Vector2> coords=new List<Vector2>();
    readonly List<int> triangles=new List<int>();
    readonly Transform root;
    readonly Material material;
    readonly string label;
    V pivot;
    Quaternion rotation=Quaternion.identity;
    internal HallMesh(Transform parent,Material surface,string name){
        root=parent; material=surface; label=name;
    }
    internal void Frame(float x=0,float z=0,float angle=0){
        pivot=new V(x,0,z); rotation=Quaternion.Euler(0,angle,0);
    }
    internal void Flush(){
        if(positions.Count==0)return;
        var mesh=new Mesh{name=label};
        mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetColors(colours);
        mesh.SetUVs(0,coords);mesh.SetTriangles(triangles,0);mesh.UploadMeshData(true);
        var obj=new GameObject(label);
        obj.transform.SetParent(root,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        positions.Clear();normals.Clear();colours.Clear();coords.Clear();triangles.Clear();
    }
    void Face(uint tint,V a,V b,V c,V d){
        if(positions.Count>=60000)Flush();
        var n=V.Cross(b-a,c-a).normalized;
        if(n.sqrMagnitude==0)return;
        var color=new Color32((byte)(tint>>24),(byte)(tint>>16),(byte)(tint>>8),(byte)tint);
        int start=positions.Count;
        var u=(b-a).normalized;var v=V.Cross(n,u);
        void Point(V p){
            positions.Add(pivot+rotation*p);normals.Add(rotation*n);
            colours.Add(color);coords.Add(new Vector2(V.Dot(u,p),V.Dot(v,p)));
        }
        Point(a);Point(b);Point(c);
        triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
        if(c!=d){
            Point(d);
            triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
        }
    }
    internal void Panel(uint tint,float x,float y,float z,float w,float h,float depth,
                        float bevel=.022f,float angle=0){
        float r=Mathf.Min(bevel,Mathf.Min(w,h)*.32f),l=-w/2,b=-h/2;
        var q=Quaternion.AngleAxis(angle,V.forward);
        V center=new V(x,y,z);
        var front=center-V.forward*(depth/2);var back=center+V.forward*(depth/2);
        V Offset(int i){
            switch(i%8){
                case 0:return new V(l+r,b);case 1:return new V(-l-r,b);
                case 2:return new V(-l,b+r);case 3:return new V(-l,-b-r);
                case 4:return new V(-l-r,-b);case 5:return new V(l+r,-b);
                case 6:return new V(l,-b-r);default:return new V(l,b+r);
            }
        }
        // Each cap shares its perimeter vertices. Its side wall still has hard normals.
        void Cap(V origin,int winding){
            int start=positions.Count;
            var color=new Color32((byte)(tint>>24),(byte)(tint>>16),(byte)(tint>>8),(byte)tint);
            V normal=rotation*V.forward*winding;
            for(int i=0;i<8;i++){
                V local=Offset((8+winding*i)%8);
                positions.Add(pivot+rotation*(origin+q*local));normals.Add(normal);
                colours.Add(color);coords.Add(new Vector2(local.x+x,local.y+y));
                if(i<2)continue;
                triangles.Add(start);triangles.Add(start+i-1);triangles.Add(start+i);
            }
        }
        if(positions.Count+48>=60000)Flush();
        Cap(front,-1);Cap(back,1);
        for(int i=0;i<8;i++){
            V a=q*Offset(i),c=q*Offset(i+1);
            Face(tint,front+a,front+c,back+c,back+a);
        }
    }
    // A profile consists of radius / distance pairs along a local spindle.
    internal void Lathe(uint tint,V p,V axis,int steps,params float[] profile){
        var q=Quaternion.FromToRotation(V.up,axis);
        for(int i=0;i<steps;i++){
            V Ray(int k){
                float a=2*Mathf.PI*k/steps;
                return q*new V(Mathf.Sin(a),0,Mathf.Cos(a));
            }
            V u=Ray(i),v=Ray(i+1);
            for(int j=2;j<profile.Length;j+=2){
                V a=p+axis*profile[j-1],b=p+axis*profile[j+1];
                float r=profile[j-2],s=profile[j];
                if(r==0)Face(tint,a,b+v*s,b+u*s,b+u*s);
                else Face(tint,a+u*r,a+v*r,b+v*s,b+u*s);
            }
        }
    }
    internal void Pole(uint tint,V a,V b,float radius,int steps=8){
        Lathe(tint,a,(b-a).normalized,steps,0,0,radius,0,radius,(b-a).magnitude,0,(b-a).magnitude);
    }
}
