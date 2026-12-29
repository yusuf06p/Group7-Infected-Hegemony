Shader "Hegemony/PurifierGlass" {
Properties { _Fill("Liquid level",Float)=2.01 }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Back
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Fill;
 struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
 V vert(appdata_base a){
    V o;o.pos=UnityObjectToClipPos(a.vertex);o.p=a.vertex.xyz;return o;
 }
 float hash21(float2 p){return frac(sin(dot(p,float2(13.14,73.28)))*14751.3);}
 float4 frag(V v):SV_Target {
    float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
    float3 ray=normalize(v.p-eye);
    float2 axis=normalize(v.p.xz);
    float u=atan2(axis.x,axis.y);
    float2 p=floor(float2(u,v.p.y)*72)/72;
    float clock=floor(_Time.y*10)*.1;
    float surface=_Fill+.012*sin(8*p.x+clock*2)+.007*sin(19*p.x-clock);
    float edge=1-saturate(dot(-ray.xz,axis));
    float shine=step(.946,cos(p.x*6+ray.x*1.8))*.14+step(.994,cos(p.x*6+ray.x*1.8))*.27;
    float4 c=float4(.35,.62,.72,.12+.22*edge);
    if(p.y<surface){
        float2 cell=p*4;
        cell.y-=clock*(.32+.45*hash21(float2(floor(cell.x),2)));
        float2 offset=frac(cell)-.5;
        offset.x+=.28*sin(floor(cell.y)*15+floor(cell.x)*8);
        float bubble=step(length(offset),.036+.071*hash21(floor(cell)));
        float foam=step(surface-.028,p.y);
        float gold=.39+.32*saturate(p.y-.7)+.07*hash21(p)+.15*edge;
        float radiance=(.92+.08*sin(clock*2.))*saturate(1.-abs(p.y-surface+.4));
        c=float4(1,gold*.87+.136*radiance,.102+.043*radiance,.74);
        c=lerp(c,float4(1,.88,.44,.94),max(foam,bubble));
    }
    return lerp(c,float4(.9,.98,1,.85),shine);
 }
 ENDCG
 }
}
}
