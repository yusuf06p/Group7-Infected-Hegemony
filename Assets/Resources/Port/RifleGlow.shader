Shader "Hidden/Port/RifleGlow"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Power, _Flare;
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = floor((i.uv-.5)*96+.5)/48;
                float2 q = float2(dot(p,float2(.96,-.28)),dot(p,float2(.28,.96)));
                float r = length(q);
                float halo = pow(saturate(1-r),3);
                float window = saturate(1-length(q*float2(2.55,5.2)));
                float ribs = window * (.35+.65*step(.48,frac(q.x*8.5)));
                float spikes = saturate(1-abs(q.x*q.y)*43-r*1.15);
                float core = lerp(ribs,spikes*spikes+2*saturate(1-r*4),_Flare);
                float3 c = float3(.52,.087,.96)*halo + float3(1,.67,.15)*core;
                return float4(c*_Power,0);
            }
            ENDCG
        }
    }
}

