// Godot Sprite3D karşılığı: gölgesiz, piksel filtresiz, alfa kesmeli (0,5), iki yüzlü.
Shader "Hegemony/PortSprite" {
Properties {
 _MainTex("Doku", 2D) = "white" {}
 _Color("Renk", Color) = (1,1,1,1)
 _Cutoff("Kesme", Range(0,1)) = 0.5
}
SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
 Cull Off
 Pass {
  CGPROGRAM
  #pragma target 3.0
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  #include "../DeckLight.cginc"
  sampler2D _MainTex; float4 _Color; float _Cutoff;
  struct a2v { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
  struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float4 color:COLOR; };
  v2f vert(a2v v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.color=v.color; return o; }
  float4 frag(v2f i):SV_Target {
   float4 c = tex2D(_MainTex, i.uv) * _Color * i.color;
   clip(c.a - _Cutoff);
   // Elektrik çarpması kendi ışır.
   float3 lit = _Color.b > 1.8 ? float3(1.,1.,1.) : DeckLight(i.world);
   return float4(c.rgb * lit, 1);
  }
  ENDCG
 }
}
}
