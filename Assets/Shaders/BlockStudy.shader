Shader "Hegemony/Blok" {
Properties { _Tint("Renk", Color)=(1,1,1,1) }
SubShader {
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Tint;
struct V { float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1; };
V vert(appdata_base v){
 V o;o.p=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);
 o.w=mul(unity_ObjectToWorld,v.vertex).xyz;return o;
}
float4 frag(V v):SV_Target {
 float light=.72+.27*dot(v.n,normalize(float3(.6,1,-.43)));
 float3 c=_Tint.rgb*light;
 float fog=unity_OrthoParams.w>.5?0:saturate(distance(v.w,_WorldSpaceCameraPos)/85)*.64;
 if(_Tint.b>.9 && _Tint.r<.6 && _Tint.g>.8)clip(.12-frac(v.w.y*5));
 return float4(lerp(c,float3(.11,.15,.19),fog),1);
}
ENDCG
}
}
}
