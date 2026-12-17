Shader "Melody/Toon" {
 Properties {
  _MainTex("Atlas",2D)="white"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Glow("Emission",Range(0,1))=0
  _Hair("Hair",Range(0,1))=0
  _Outline("Contour",Range(0,.004))=.0009
  _Face("Face",Range(0,1))=0
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Cull Front
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile __ MELODY_LOW MELODY_HIGH
   #include "UnityCG.cginc"
   float _Outline;
   float4 vert(appdata_base a):SV_POSITION{
    #ifdef MELODY_LOW
     return float4(0,0,0,1);
    #else
     float3 p=mul(unity_ObjectToWorld,a.vertex).xyz+_Outline*UnityObjectToWorldNormal(a.normal);
     return UnityWorldToClipPos(p);
    #endif
   }
   fixed4 frag():SV_Target{return fixed4(.024,.022,.09,1);}
   ENDCG
  }
  Pass {
   Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile __ MELODY_LOW MELODY_HIGH
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   half4 _Color;
   half _Hair,_Glow,_Face;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1; half3 view:TEXCOORD2;};
   V vert(appdata_base v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;
    o.n=UnityObjectToWorldNormal(v.normal);o.view=WorldSpaceViewDir(v.vertex);
    return o;
   }
   fixed4 frag(V i):SV_Target{
    half3 n=normalize(i.n),v=normalize(i.view);
    half3 base=tex2D(_MainTex,i.uv).rgb*_Color.rgb;
    half d=dot(n,normalize(half3(-.4,.65,-.67)));
    half shade=smoothstep(-.04,.07,d+_Face*.18);
    half3 c=base*lerp(half3(.52,.56,.78)+_Face*.15,half3(.93,.95,1),shade);
    #ifndef MELODY_LOW
     half rim=1-saturate(dot(n,v));
     c+=half3(.09,.18,.31)*rim*rim*rim;
     c+=_Hair*half3(.02,.23,.37)*smoothstep(.76,.88,d)*(1-smoothstep(.88,.96,d));
    #endif
    #ifdef MELODY_HIGH
     c+=base*.08*smoothstep(.59,.68,d);
    #endif
    return fixed4(saturate(c+base*_Glow),1);
   }
   ENDCG
  }
 }
}
