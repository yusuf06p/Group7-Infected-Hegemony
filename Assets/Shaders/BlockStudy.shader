Shader "Hegemony/Blok" {
Properties { _Tint("Renk", Color)=(1,1,1,1) }
SubShader {
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _RouteTile;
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
 bool quarantine=v.w.z>=0 && v.w.z<=40 && v.w.x>=-6.01 && v.w.x<=2.01;
 if(unity_OrthoParams.w<.5 && (quarantine || (v.w.z>3.7 && v.w.z<39.98 && v.w.x>-3.7 && v.w.x<28.4))){
    float3 n=abs(v.n);
    float2 st=n.y>.7?v.w.xz:(n.x>.7?v.w.zy:v.w.xy);
    float2 px=floor(st*64.);
    float grain=frac(sin(dot(px,float2(13.21,31.41)))*458.3);
    float2 border=abs(frac(st*float2(1,1.5))-.5);
    float trim=max(border.x,border.y);
    float glow=0;
    if(n.y>.7 && v.w.y<.1){
        float2 grid=quarantine ? float2((st.x+2)/1.42,st.y/1.25) : st;
        trim=max(abs(frac(grid.x*2)-.5),abs(frac(grid.y*2)-.5));
        c=float3(.24,.30,.35)*(.65+.22*grain+.35*tex2Dlod(_RouteTile,float4(frac(grid*.5),0,0)).r);
        if(quarantine)c*=float3(.85,.83,.71);
    }
    if(n.y<.7 && v.w.y<.29 && v.w.y>.22)glow=.5*step(.3,frac(st.x*.5));
    c*=trim>.478?.32:trim>.45?1.17:.82+.27*grain;
    float3 li=float3(.115,.185,.32);
    float3 dv=v.w-float3(18,2,24);
    li+=float3(.17,.68,.48)/(1.+dot(dv,dv)*.39);
    dv=v.w-float3(26.4,1.7,15.3);
    li+=float3(.13,.62,.84)/(1.+dot(dv,dv)*.65);
    float strip=pow(saturate(1.-abs(frac(st.x/5.)-.5)*2.),3.);
    li+=strip*float3(.11,.16,.21);
    c=c*li+glow*float3(.13,.48,.56);
    if(_Tint.b>.8 && _Tint.r<.4)c+=_Tint.rgb*.54;
    return float4(lerp(c,float3(.013,.025,.059),fog),1);
 }
 return float4(lerp(c,float3(.11,.15,.19),fog),1);
}
ENDCG
}
}
}
