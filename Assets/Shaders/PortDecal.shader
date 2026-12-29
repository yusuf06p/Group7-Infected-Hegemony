// Godot Decal karşılığı: zemine/duvara yapışık, alfa karışımlı, gölgesiz leke.
Shader "Hegemony/PortDecal" {
Properties {
 _MainTex("Doku", 2D) = "white" {}
 _Color("Renk", Color) = (1,1,1,1)
}
SubShader {
 Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Offset -1, -1
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex; float4 _Color;
  struct a2v { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
  struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
  v2f vert(a2v v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
  float4 frag(v2f i):SV_Target { return tex2D(_MainTex, i.uv) * _Color; }
  ENDCG
 }
}
}
