Shader "Hegemony/SecurityGlass"{
SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"}
Pass{
Blend SrcAlpha OneMinusSrcAlpha
ZWrite Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V{float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
float4 frag(V i):SV_Target{
 float2 p=floor(i.p.zy*64);
 float h=frac(sin(dot(p,float2(11.31,79.3)))*3874.3);
 float b=frac((p.x-p.y*.42)/161);
 float glint=(b<.019||(b>.053&&b<.131))?.089:0;
 float alpha=.24+.08*h+.13*pow(1-abs(normalize(_WorldSpaceCameraPos-i.p).x),3);
 return float4(float3(.018,.095,.13)+glint,alpha);
}
ENDCG
}}
}
