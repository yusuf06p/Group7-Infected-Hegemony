// HUD dokusuna çizim: köşe rengi x doku. _AlphaOnly=1 yazı tipi atlası (yalnız alfa) için.
// Renk önçarpımlı birikir: Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha.
Shader "Hegemony/HudDraw"
{
    Properties { _MainTex ("Doku", 2D) = "white" {} _AlphaOnly ("Yalnız alfa", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        ZTest Always ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _AlphaOnly;
            struct a2v { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                t = lerp(t, fixed4(1, 1, 1, t.a), _AlphaOnly);
                return t * i.color;
            }
            ENDCG
        }
    }
}
