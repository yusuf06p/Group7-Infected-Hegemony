Shader "Hegemony/RefineryDeck" {
Properties {
 _Supply("Circuit",Float)=0
 _Filling("Bottling line",Float)=0
}
SubShader { Tags { "RenderType"="Opaque" }
Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "../RifleLight.cginc"
 float _Supply, _Filling;
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
 V vert(appdata_base v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
 }
 float noiseAt(float2 p){return frac(sin(dot(p,float2(65.1,17.35)))*4293.35);}
 float4 frag(V i):SV_Target {
    float2 px=floor(i.world.xz*64);
    float2 p=(px+.5)/64;
    float2 local=frac(p)*64;
    float2 edge=min(local,64-local);
    float rim=min(edge.x,edge.y);
    float grain=noiseAt(px);
    float wear=noiseAt(floor(px/5));
    float3 c=float3(.204,.259,.312)*(.85+.18*noiseAt(floor(p)));
    if(rim<2)c*=rim<1?.31:1.36;
    if(length(edge-5)<1.65)c*=.34;
    if(edge.x>9 && edge.y>9 && edge.y<12)c*=.73;
    c*=1.+RifleLight(i.world);
    if(_Filling>.5){
        float lip=abs(p.y-72)-2;
        if(lip<0 || i.world.y<-.02)
            return float4(c*float3(.38,.43,.54)*saturate(1+i.world.y*.25),1);
        if(lip<.25 && frac((p.x+p.y)*2.5)<.58 && wear>.09)c=float3(.82,.51,.126);
        float dist=abs(p.x-28);
        if(abs(dist-1.13)<.071 && lip>.45)c=float3(.52,.37,.174);
        if(dist<.77 && min(abs(p.y-66),abs(p.y-77))<1.67)c*=.5;
        return float4(c*(.69+.21*grain+.1*wear),1);
    }
    // Recessed channels on the aisle side of each tank bank.
    float drain=abs(abs(p.y-54.5)-2.5);
    float dx=abs(frac((p.x-15)/6)-.5)*6;
    float dz=abs(abs(p.y-54.5)-4.5);
    float tank=max(dx,dz);
    if(tank<1.75 && tank>1.61 && frac((p.x+p.y)*3)<.59 && wear>.09)
        c=float3(.7,.423,.135);
    if(drain<.22 && p.x>14.65 && p.x<33.35){
        c=float3(.37,.44,.51);
        if(drain<.185)c*=.43;
        if(drain<.14 && edge.x>2)c*=frac(p.x*8)<.56?.29:1.6;
    }
    float broken=1-step(3,abs(p.x-24));
    float distanceXZ=length(float2(dx,dz));
    float amber=saturate(1-distanceXZ/3.45);
    c*=.69+.23*grain+.13*wear;
    c*=lerp(float3(.24,.31,.4),float3(1,1,1),_Supply);
    float flicker=.94+.06*sin(_Time.y*2.+p.x*.4);
    float pool=saturate(1.-length(float2(p.x-24.,abs(p.y-54.5)-2.61))*.53);
    c+=float3(.58,.246,.038)*flicker*(amber*lerp(1,.43,broken)+pool*pool);
    c+=float3(.035,.068,.09)*saturate(1-abs(abs(p.x-24)-4)*.78);
    c*=.55+.45*smoothstep(.22,1.45,min(10-abs(p.x-24),8-abs(p.y-54)));
    return float4(c,1);
 }
 ENDCG
}
}
}
