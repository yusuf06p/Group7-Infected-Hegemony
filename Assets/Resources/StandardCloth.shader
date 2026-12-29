Shader "Hegemony/StandardCloth" {
 Properties {
    _MainTex ("Flag", 2D) = "white" {}
    _Shape ("Width, height, wind, phase", Vector) = (1,1,0,0)
 }
 SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Geometry" }
    Pass {
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _Shape;
        struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float shade:TEXCOORD1; float3 world:TEXCOORD2; };
        V vert(appdata_base v){
            V o;
            float2 q=v.texcoord.xy;
            float t=_Time.y, phase=_Shape.w;
            o.uv=q;
            o.shade=1;
            if(_Shape.z>0){
                // A travelling gust with a fixed hoist edge.
                float a=9*q.x-3.7*t+phase+1.15*q.y;
                float b=16*q.x-5.2*t-2*q.y+phase;
                float gust=.83+.17*sin(t*1.9+phase);
                v.vertex.z+=_Shape.x*q.x*gust*(.115*sin(a)+.034*sin(b));
                v.vertex.y+=q.x*(.043*sin(a+.8)-.072);
                v.vertex.x-=q.x*(.062+.024*cos(b));
                o.shade=.83+.16*cos(a)+.08*cos(b);
            }else if(_Shape.z==0){
                float drop=1-q.y;
                float a=16*q.x+drop*.72*sin(t*1.7+phase)+phase;
                float b=26*q.x+2*drop-t*1.6;
                float amount=saturate(drop*5);
                v.vertex.z-=_Shape.x*amount*(.036+.024*sin(a)+.008*drop*sin(b));
                v.vertex.x+=drop*drop*.009*sin(t*1.4+phase);
                v.vertex.y+=.005*drop*cos(a);
                o.shade=.85+amount*(.14*cos(a)+.045*drop*cos(b));
            }else{
                o.shade=.62+.38*abs(v.normal.y);
                if(_Shape.z<-1.5){
                    // Modelled mast: fixed key light from the approach side.
                    float3 n=UnityObjectToWorldNormal(v.normal);
                    o.shade=.42+.63*saturate(dot(n,float3(-.46,.62,-.636)))+.16*saturate(-n.z);
                }
            }
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.pos=UnityObjectToClipPos(v.vertex);
            return o;
        }
        // Preserve the four sewn edges and the original scale of the central
        // insignia. Only extend the unprinted strips between those regions.
        fixed4 frag(V i):SV_Target{
            if(_Shape.z<-1.5){
                // uv.x picks the material tone, the rest is pixel wear.
                float3 tone=i.uv.x<.125?float3(.40,.46,.54):i.uv.x<.375?float3(.15,.18,.24):i.uv.x<.625?float3(.68,.72,.77):i.uv.x<.875?float3(.47,.055,.075):float3(.25,.29,.36);
                float3 cell=floor(i.world*26);
                float speck=frac(sin(dot(cell,float3(12.99,78.23,37.72)))*43758.55);
                float grime=frac(sin(dot(floor(i.world*5),float3(39.3,11.1,83.2)))*24634.6);
                tone*=speck>.93?1.13:speck<.12+.1*grime?.87:1;
                // Run-off below fixings and near the footing.
                if(frac(sin(dot(cell.xz,float2(27.6,57.6)))*7533.3)>.86 && grime>.45)tone=lerp(tone,float3(.27,.13,.075),.5);
                return float4(tone*i.shade,1);
            }
            if(_Shape.z<0)return float4(float3(.44,.49,.55)*i.shade,1);
            float2 uv=i.uv;
            if(_Shape.z==0){
                float2 d=abs(uv-.5)*float2(780,780*_Shape.y/_Shape.x);
                float2 span=float2(390,390*_Shape.y/_Shape.x);
                float2 border=span-d;
                float2 center=float2(295,364);
                float2 extent=float2(576,432);
                float2 seam=float2(58,44);
                float2 stretch=lerp(center,extent-seam,saturate((d-center)/(span-seam-center)));
                float2 src=lerp(d,stretch,step(center,d));
                src=lerp(src,extent-border,step(border,seam));
                uv=.5+sign(uv-.5)*src/(extent*2);
            }
            uv=(floor(uv*float2(384,288))+.5)/float2(384,288);
            return float4(tex2D(_MainTex,uv).rgb*i.shade,1);
        }
        ENDCG
    }
 }
}
