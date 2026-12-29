Shader "Hidden/Port/RifleSteam"
{
    Properties { _MainTex ("Vapor", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex,i.uv);
                float value = max(c.r,max(c.g,c.b));
                return float4(value * float3(.78,.51,1), c.a*.74);
            }
            ENDCG
        }
    }
}

