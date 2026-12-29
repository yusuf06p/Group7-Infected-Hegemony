// Piksel duman (0), kıvılcım (1) ve kırıntı (2). uv.zw = tohum, tür.
Shader "Hegemony/Puff" {
SubShader { Tags { "Queue"="Transparent+5" "RenderType"="Transparent" } Pass {
    Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct A {float4 vertex:POSITION; float4 uv:TEXCOORD0; float4 color:COLOR;};
    struct V {float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float4 color:COLOR; float3 p:TEXCOORD1;};
    V vert(A a){V o;o.pos=UnityObjectToClipPos(a.vertex);o.p=mul(unity_ObjectToWorld,a.vertex).xyz;o.uv=a.uv;o.color=a.color;return o;}
    float rnd(float2 p){return frac(sin(dot(p,float2(123.4,47.3)))*3412.78);}
    float noise(float2 p){
        float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
        return lerp(lerp(rnd(a),rnd(a+float2(1,0)),b.x),lerp(rnd(a+float2(0,1)),rnd(a+1),b.x),b.y);
    }
    float4 frag(V v):SV_Target {
        if(v.uv.w>.5)return v.color;
        float2 st=(floor(v.uv.xy*22)+.5)/22;
        float r=length(st-.5)*2;
        float cloud=.62*noise(st*4.2+v.uv.z)+.38*noise(st*9+v.uv.z*1.7);
        float a=saturate((1-r)*1.5)*saturate(cloud*2.1-.42);
        a*=saturate(length(v.p-_WorldSpaceCameraPos)*1.1-.25);
        a=floor(a*v.color.a*14+.5)/14;
        return float4(v.color.rgb*(.74+.46*cloud),a);
    }
    ENDCG
} }
}
