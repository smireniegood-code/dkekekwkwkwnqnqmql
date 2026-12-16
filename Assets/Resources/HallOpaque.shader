Shader "Melody/HallOpaque" {
 Properties { _Color ("Color", Color) = (1,1,1,1) }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Back ZWrite On
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct v2f { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; };
 v2f vert(appdata_base v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.normal=UnityObjectToWorldNormal(v.normal); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; return o; }
 fixed4 frag(v2f i):SV_Target {
 float3 n=normalize(i.normal);
 float light=.48+.45*saturate(dot(n,normalize(float3(.45,.8,-.4))));
 float warm=.23/(1+abs(i.world.x+3)*.65);
 float cold=.15/(1+abs(i.world.x-3)*.65);
 return fixed4(_Color.rgb*(light+warm*float3(1,.7,.35)+cold*float3(.45,.7,1)),1);
 }
 ENDCG
 }
 }
}