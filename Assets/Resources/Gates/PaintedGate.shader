// M03 / M04 boyalı kapılar. Ön yüzlerde görselin boyası, yan yüzlerde (uv.x < 0) kenardan alınan düz ton.
// Köşe alfası: temas gölgesi x ortam seviyesi. Amber ve yeşil ışık pikselleri kendiliğinden parlar.
Shader "Hegemony/PaintedGate" {
Properties { _MainTex("Boya",2D)="white"{} }
SubShader { Tags { "RenderType"="Opaque" } Pass {
    Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float4 tint:COLOR;};
    V vert(appdata_full a){
        V o;o.pos=UnityObjectToClipPos(a.vertex);
        o.p=mul(unity_ObjectToWorld,a.vertex).xyz;
        o.uv=a.texcoord.xy;o.tint=a.color;
        return o;
    }
    float grain(float2 p){return frac(sin(dot(p,float2(19.27,73.19)))*1458.17);}
    float4 frag(V v):SV_Target {
        float3 n=normalize(cross(ddy(v.p),ddx(v.p)));
        n*=dot(n,_WorldSpaceCameraPos-v.p)<0?-1:1;
        float3 a=abs(n);
        float3 paint=tex2D(_MainTex,v.uv).rgb;
        float glow=max(step(.62,paint.r)*step(paint.b*1.45,paint.r),step(.5,paint.g)*step(paint.r*1.3,paint.g)*step(paint.b*1.25,paint.g));
        if(v.uv.x<0){
            float2 px=floor((a.y>.7?v.p.xz:a.x>.7?v.p.zy:v.p.xy)*64);
            paint=v.tint.rgb*(.88+.11*grain(px)+.08*grain(floor(px/5)));
            glow=0;
        }
        float3 lit=float3(.9,.97,1.07)*(.8+.2*n.y-.05*min(a.x,a.z))*v.tint.a;
        return float4(lerp(paint*lit,paint*1.05,glow),1);
    }
    ENDCG
} }
}
