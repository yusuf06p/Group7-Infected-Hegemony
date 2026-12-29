Shader "Hegemony/AtriumSurface" {
Properties {
    _MainTex("Paint",2D)="white"{}
    _Floor("Ceramic",Float)=0
}
SubShader { Tags { "RenderType"="Opaque" } Pass {
    Cull Off
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.0
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float _Floor;
    struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float2 surface:TEXCOORD2;};
    V vert(appdata_full a){
        V o;
        o.pos=UnityObjectToClipPos(a.vertex);
        o.p=mul(unity_ObjectToWorld,a.vertex).xyz;
        o.uv=a.texcoord.xy;
        o.surface=a.color.rg;
        return o;
    }
    float4 frag(V i):SV_Target{
        float3 p=i.p;
        float3 eye=normalize(_WorldSpaceCameraPos.xyz-p);
        if(_Floor>.5){
            // One 2m repeat, locked to the grid across all four floor slabs.
            // Use continuous derivatives for mip selection even at pixel boundaries.
            float2 tile=p.xz*.5;
            float2 dx=ddx(tile), dy=ddy(tile);
            float2 px=tile*256;
            float2 span=clamp((abs(dx)+abs(dy))*256,.01,1);
            float2 cell=floor(px+.5);
            float2 sampleUV=(cell+clamp((px-cell)/span,-.5,.5))/256;
            float3 red=tex2Dgrad(_MainTex,sampleUV,dx,dy).rgb;
            float edge=min(13.75-abs(p.x),13.75-abs(p.z-54));
            float rim=max(abs(p.x),abs(p.z-56))-4;
            float light=.63+.27*smoothstep(0,2,rim)+.13*saturate(1-abs(edge-1.6)*.4);
            float spec=pow(1-saturate(eye.y),4)*smoothstep(.13,.28,red.r);
            float band=saturate(1-abs(frac((p.x+p.z*.33)/6)-.5)*4);
            float3 c=red*float3(1.15,1.05,1.13)*light+float3(.055,.066,.082)*spec*band;
            return float4(c,1);
        }
        float2 uv=(floor(i.uv*float2(448,252))+.5)/float2(448,252);
        float3 c=tex2D(_MainTex,uv).rgb;
        float light=.77-.39*smoothstep(5.5,14,p.y)-.2*(1-smoothstep(0,.8,p.y));
        float along=abs(p.x)>13.48?p.z:p.x;
        float glint=saturate(1-abs(frac(along*.17+p.y*.11+dot(eye.xz,float2(.14,.21)))-.5)*13);
        float3 lit=c*float3(.88,.96,1.05)*light*i.surface.x;
        lit+=float3(.055,.075,.09)*floor(glint*3)/3*(i.surface.y>1.5?.8:c.r);
        if(i.surface.y>.5 && i.surface.y<1.5){
            float neon=smoothstep(.1,.34,c.g-c.r);
            lit+=neon*float3(.12,.56,.67);
        }
        return float4(lit,1);
    }
    ENDCG
} }
}
