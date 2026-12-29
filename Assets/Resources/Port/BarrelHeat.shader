Shader "Hidden/Port/BarrelHeat"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} _Hand ("Room light", Vector) = (1,1,1,1) }
    SubShader
    {
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Frame;
            float _Heat;
            float4 _Hand;

            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                // Atlas pixels in the idle frame. Keep the grip and glove cool.
                float2 p = (i.uv - _Frame.xy) / _Frame.zw * float2(420,-320);
                float2 d = p - float2(251,111);
                float2 local = float2(dot(d,float2(.81,.59)), dot(d,float2(-.59,.81)));
                float halo = saturate(1 - length(local / float2(76,38)));
                float hot = smoothstep(.025,.32,c.r - max(c.g,c.b));
                float heat = _Heat * (.96 + .04 * sin(_Time.y * 22));
                c.rgb *= _Hand.rgb;      // odanın ışığı, kızgın namlu kendi ışır
                c.rgb += heat * halo * float3(.92,.022,.006);
                c.rgb += heat * heat * hot * saturate(halo * 3) * float3(1,.38,.16);
                // Amber between the red coil and the white-hot vents.
                float amber = smoothstep(.46,.74,_Heat);
                float peak = smoothstep(.74,1.0,_Heat);
                float3 tint = lerp(float3(.19,.225,.027)*amber,float3(.2,.42,.29),peak);
                c.rgb += hot * saturate(halo * 3) * tint;
                return c;
            }
            ENDCG
        }
    }
}
