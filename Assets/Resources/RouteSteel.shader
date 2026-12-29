Shader "Hegemony/RouteSteel" {
SubShader { Pass {
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct In {float4 pos:POSITION;float3 n:NORMAL;float4 c:COLOR;};
struct Out {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;};
Out vert(In i){Out o;o.pos=UnityObjectToClipPos(i.pos);o.p=mul(unity_ObjectToWorld,i.pos).xyz;o.n=UnityObjectToWorldNormal(i.n);o.c=i.c;return o;}
float hash2(float2 p){return frac(sin(dot(p,float2(19.17,71.43)))*2845.7);}
float4 frag(Out i):SV_Target{
 float3 n=abs(i.n);
 float2 uv=(n.y>.7?i.p.xz:n.x>.7?i.p.zy:i.p.xy);
 float2 px=floor(uv*64.);
 float g=.72+.24*hash2(px)+.19*hash2(floor(px/6.));
 if(i.c.a<.65)return float4(i.c.rgb*g*.88,1);
 float3 l=float3(.26,.36,.56)*(.84+.45*i.n.y);
 float3 d=i.p-float3(18,1.65,24);
 l+=float3(.17,.62,.51)/(1+dot(d,d));
 d=i.p-float3(25.5,2.5,17.5+5*round((i.p.z-17.5)/5));
 l+=float3(.09,.3,.51)/(1+dot(d,d));
 l+=float3(.16,.26,.31)*saturate(1.-abs(i.p.z-10.)*.39);
 return float4(i.c.rgb*g*l,1);
}
ENDCG
}}
}