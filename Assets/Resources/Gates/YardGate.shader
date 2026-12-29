// Dış kapı ve karantina mührü. Ön yüzler görselin boyası, yan yüzler (uv.x < 0) kenar tonu.
// Işık YardRelief ile aynı. _Pocket: |x| bundan büyükse kanat duvar yuvasının içindedir, çizilmez.
Shader "Hegemony/YardGate" {
Properties {
    _MainTex("Boya",2D)="white"{}
    _Pocket("Duvar yuvasi",Float)=0
    _Unlock("Kilit isigi",Range(0,1))=0
    _PostPower("Kule gucu",Float)=0
}
SubShader { Tags { "RenderType"="Opaque" } Pass {
    Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float _Pocket,_Unlock,_PostPower;
    struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float4 tint:COLOR;};
    V vert(appdata_full a){
        V o;o.pos=UnityObjectToClipPos(a.vertex);
        o.p=mul(unity_ObjectToWorld,a.vertex).xyz;
        o.uv=a.texcoord.xy;o.tint=a.color;
        return o;
    }
    float grain(float2 p){return frac(sin(dot(p,float2(19.27,73.19)))*1458.17);}
    float4 frag(V v):SV_Target {
        if(_Pocket>0 && abs(v.p.x)>_Pocket)discard;
        float3 n=normalize(cross(ddy(v.p),ddx(v.p)));
        n*=dot(n,_WorldSpaceCameraPos-v.p)<0?-1:1;
        float3 a=abs(n);
        float3 paint=tex2D(_MainTex,v.uv).rgb;
        float ion=step(.62,paint.b)*step(paint.r*1.16,paint.b);
        float alarm=step(.78,paint.r)*step(paint.g*1.55,paint.r);
        if(v.uv.x<0){
            float2 px=floor((a.y>.7?v.p.xz:a.x>.7?v.p.zy:v.p.xy)*64);
            paint=v.tint.rgb*(.86+.13*grain(px)+.09*grain(floor(px/5)));
            ion=alarm=0;
        }
        float3 light=float3(.62,.74,.93)*(.71+.42*saturate(dot(n,normalize(float3(-.44,.78,-.55))))+.10*n.y);
        float3 d=v.p-float3(4.35,1.55,-9.16);
        light+=float3(.08,.53,.69)/(1+dot(d,d)*.48);
        d=v.p-float3(0,2.9,-9.2);
        light+=lerp(float3(.05,.30,.40),float3(.05,.46,.24),_Unlock)/(1+dot(d,d)*.16);
        d=v.p-float3(11.8,3.5,-41);
        light+=_PostPower*float3(.85,2.65,2.1)/(1+dot(d,d)*.22);
        float3 c=paint*light*v.tint.a;
        float pulse=.90+.10*sin(_Time.y*3.1);
        c=lerp(c,lerp(paint,float3(.35,1,.60),_Unlock)*pulse,ion);
        c=lerp(c,paint*(.78+.22*step(.35,frac(_Time.y*.8))),alarm);
        float fog=smoothstep(14,106,distance(_WorldSpaceCameraPos,v.p));
        return float4(lerp(c,float3(.033,.043,.081),fog*.88),1);
    }
    ENDCG
} }
}
