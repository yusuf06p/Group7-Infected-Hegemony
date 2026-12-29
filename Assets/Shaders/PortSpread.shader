// kit/plasma/spread.gdshader karşılığı: kafa vuruşu sonrası yayılan kan gölü ve kopan parçalar.
// _Piece >= 0: tek parça (elips içi), _Piece < 0: göl (taşınan bölgeler gölün düz kısmından doldurulur,
// _Fill ile kenardan büyür).
Shader "Hegemony/PortSpread" {
Properties {
 _MainTex("Sayfa", 2D) = "white" {}
 _Origin("Bölge başı (piksel)", Vector) = (0,0,0,0)
 _Region("Bölge (x,y,w,h, sayfa pikseli)", Vector) = (0,0,1,1)
 _Fill("Doluluk", Float) = 0
 _Piece("Parça", Float) = -1
}
SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
 Cull Off
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma target 3.5
  #include "UnityCG.cginc"
  sampler2D _MainTex; float4 _MainTex_TexelSize;
  float4 _Origin; float _Fill; float _Piece;
  float4 _Parts[6];
  struct a2v { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
  struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
  v2f vert(a2v v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
  // Godot UV (üst-sol) <-> Unity UV (alt-sol)
  float4 Ink(float2 guv){ return tex2D(_MainTex, float2(guv.x, 1.0-guv.y)); }
  bool InsidePiece(float2 p, float4 a){ float2 d=(p-a.xy)/a.zw; return dot(d,d)<1.0; }
  float4 frag(v2f i):SV_Target {
   float2 size = _MainTex_TexelSize.zw;
   float2 guv = float2(i.uv.x, 1.0-i.uv.y);
   float4 ink = Ink(guv);
   if (ink.a < 0.45) discard;
   float2 p = floor(guv*size - _Origin.xy) + 0.5;
   int piece = (int)round(_Piece);
   if (piece >= 0) {
    if (!InsidePiece(p, _Parts[piece])) discard;
    // atlasın koyu zeminini ele, çizimin çevresinde bir piksel gölge bırak
    if (ink.g < 0.011) {
     float neighbor = 0;
     for (int y=-1;y<=1;y++) for (int x=-1;x<=1;x++)
      neighbor = max(neighbor, Ink(guv + float2(x,y)/size).g);
     if (neighbor < 0.011) discard;
     ink.rgb *= 0.55;
    }
   } else {
    for (int k=0;k<6;k++)
     if (InsidePiece(p, _Parts[k]))
      ink = Ink((_Origin.xy + float2(111,49) + fmod(p, float2(17,8)))/size);
    bool hand = p.y < 28.0 && abs(p.x-124.0) > 40.0 && abs(p.x-124.0) < 78.0 && ink.r < max(0.006, ink.g*2.0);
    float2 q = (p - float2(124,0)) / float2(128,74);
    float edge = length(q) + 0.032*sin(p.x*0.21) + 0.028*sin(p.y*0.53 + p.x*0.12);
    if (!hand && _Fill < 1.0 && edge > _Fill*1.18) discard;
   }
   return float4(ink.rgb, 1);
  }
  ENDCG
 }
}
}
