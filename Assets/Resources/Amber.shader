Shader "Melody/Amber" {
 Properties { _MainTex ("Texture",2D)="white"{} _Color ("Color",Color)=(1,1,1,1) _Gloss ("Gloss",Float)=0 }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _MainTex_ST; float4 _Color; float _Gloss;
 struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float3 v:TEXCOORD2;};
 Out vert(appdata_base a){
  Out o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=TRANSFORM_TEX(a.texcoord,_MainTex);
  o.n=UnityObjectToWorldNormal(a.normal);
  o.v=WorldSpaceViewDir(a.vertex);return o;
 }
 float4 frag(Out i):SV_Target {
  float4 c=tex2D(_MainTex,i.uv)*_Color;
  if(_Gloss>0){
   float3 n=normalize(i.n), v=normalize(i.v);
   float rim=pow(1-saturate(abs(dot(n,v))),3);
   float3 r=reflect(-v,n);
   float a=pow(saturate(1-abs(r.x+.6)),18);
   float b=pow(saturate(1-abs(r.x-.78)),25);
   c.rgb+=_Gloss*(a*float3(1,.7,.35)+b*float3(.55,.82,1)+rim*.56);
   c.a=saturate(c.a+_Gloss*(a+b+rim)*.65);
  }
  return c;
 }
 ENDCG
 }
 }
}
