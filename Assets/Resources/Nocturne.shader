Shader "Melody/Nocturne" {
 Properties { _MainTex ("Grain",2D)="white"{} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile __ MELODY_LOW MELODY_HIGH
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct Varyings {
     float4 pos:SV_POSITION;
     half4 color:COLOR;
     float2 uv:TEXCOORD0;
     half3 light:TEXCOORD1;
     half spec:TEXCOORD2;
 };
 float fall(float3 p,float3 l) {
     float3 delta=p-l;
     return 1/(1+dot(delta,delta)*.53);
 }
 Varyings vert(appdata_full v){
     Varyings o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.color=v.color;
     o.uv=v.texcoord.xy;
     float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
     float3 n=UnityObjectToWorldNormal(v.normal);
     float3 eye=normalize(WorldSpaceViewDir(v.vertex));
     float3 key=float3(0,3,-2)-p;
     float3 l=normalize(key);
     float3 folded=float3(abs(p.x),p.y,p.z);
     float warm=fall(p,float3(0,2.55,-2.8))+fall(folded,float3(2.42,2.14,2.4))
                +fall(folded,float3(3.82,1.52,-5.7))+fall(p,float3(0,2,-8.2));
     float cold=fall(folded,float3(4.5,2,-2.8))+fall(p,float3(0,2,-12));
     half3 light=half3(.52,.47,.66)+warm*half3(1.6,.9,.28)+cold*half3(.12,.7,1.6);
     o.light=light*(.73+.35*max(0,dot(n,l))+.15*n.y);
     #if defined(MELODY_LOW)
         o.spec=0;
     #else
         o.spec=pow(saturate(dot(n,normalize(l+eye))),24);
     #endif
     return o;
 }
 fixed4 frag(Varyings i):SV_Target {
     half3 col=i.color.rgb;
     #if defined(MELODY_HIGH)
         if(i.color.a<.2)col*=tex2D(_MainTex,i.uv).rgb*(.85+.17*tex2D(_MainTex,2.1*i.uv).r);
     #else
         if(i.color.a<.2)col*=tex2D(_MainTex,i.uv).rgb;
     #endif
     if(i.color.a<.9)col=col*i.light+i.spec*(i.color.a>.5?.34:.045);
     return fixed4(saturate(col),1);
 }
 ENDCG
 }
 }
}
