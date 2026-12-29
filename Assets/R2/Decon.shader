Shader "Hegemony/Decon" {
SubShader {
Tags {"Queue"="Transparent" "RenderType"="Transparent"}
Pass {
Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float _Age;
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
V vert(appdata_base v){
 V o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;
}
float rnd(float2 p){return frac(sin(dot(p,float2(123.4,47.3)))*3412.78);}
float noise(float2 p){
 float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
 return lerp(lerp(rnd(a),rnd(a+float2(1,0)),b.x),lerp(rnd(a+float2(0,1)),rnd(a+1),b.x),b.y);
}
float4 frag(V i):SV_Target{
 float t=floor(_Age*18)/18;
 float2 st=floor(i.uv*float2(76,176))/float2(76,176);
 float y=1-st.y;
 float seed=floor(i.world.z*.2);
 float2 p=float2(st.x*7+seed,y*6-t*6);
 float cloud=.54*noise(p)+.31*noise(p*2.3)+.15*noise(p*6);
 float x=st.x-.5+(.5-noise(p*.6))*.21*y;
 float w=.02+.48*y;
 float a=1-smoothstep(.18,1.,abs(x)/w);
 a*=smoothstep(0,.30,.35+t*3.5-y)*(1-smoothstep(1.05,1.68,t-y*.65));
 a*=saturate(1.5-y*1.4)*saturate(cloud*1.9-.45);
 a*=saturate(length(i.world-_WorldSpaceCameraPos)*1.4);
 return float4(lerp(float3(.33,.52,.63),float3(.86,.97,1),cloud),floor(a*9)*.078);
}
ENDCG
}
}
}

