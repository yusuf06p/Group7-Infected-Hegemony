Shader "Hegemony/VeyraRelief" {
Properties {
    _MainTex("Reference",2D)="white"{}
    _Grid("Art pixel grid",Vector)=(234,308,0,0)
    _PostPower("Station power",Float)=0
}
SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
 #include "../RifleLight.cginc"
 float _YardSpillLive;
        sampler2D _MainTex;
        float4 _Grid;
        float _PostPower;
        struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 n:TEXCOORD2; float tint:TEXCOORD3; };
        V vert(appdata_full i){
            V o;
            o.pos=UnityObjectToClipPos(i.vertex);
            o.uv=i.texcoord.xy;
            o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
            o.n=UnityObjectToWorldNormal(i.normal);
            o.tint=i.color.a*1.59375;
            return o;
        }
        float4 frag(V i):SV_Target {
            float2 uv=(floor(i.uv*_Grid.xy)+.5)/_Grid.xy;
            // Use continuous derivatives for distance filtering despite the snapped UVs.
            float3 paint=tex2Dgrad(_MainTex,uv,ddx(i.uv),ddy(i.uv)).rgb;
            #if !defined(UNITY_COLORSPACE_GAMMA)
                paint=LinearToGammaSpace(paint);
            #endif
            paint=min(paint,float3(.68,.7,.74));
            paint=floor(paint*32+.5)/32;
            float3 key=normalize(float3(-.44,.78,-.55));
            float3 light=float3(.48,.60,.79)*(.69+.48*saturate(dot(i.n,key)));
            float3 d=i.world-float3(-4,.45,-51);
            light+=RifleLight(i.world);
            light+=_YardSpillLive*float3(2.5,1.05,.12)/(1+dot(d,d));
            d=i.world-float3(4.35,1.55,-9.16);
            light+=float3(.08,.53,.69)/(1+dot(d,d)*.48);
            d=i.world-float3(0,2,-8.8);
            light+=float3(.04,.32,.41)/(1+dot(d,d)*.12);
            d=i.world-float3(11.8,3.5,-41);
            light+=_PostPower*float3(.85,2.65,2.1)/(1+dot(d,d)*.22);
            float3 c=paint*i.tint*light;
            #if !defined(UNITY_COLORSPACE_GAMMA)
                c=GammaToLinearSpace(c);
            #endif
            float fog=smoothstep(14,106,distance(_WorldSpaceCameraPos,i.world));
            return float4(lerp(c,float3(.033,.043,.081),fog*.88),1);
        }
        ENDCG
    }
}
}
