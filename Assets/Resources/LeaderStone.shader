// Meydandaki Lider heykeli: dış sahanın ışığı ve sisi, 42 piksel/metre taş dokusu.
// Köşe rengi: taş, solmuş pelerin boyası, tunç, kırık yüzey ya da çatlak. Alfa: köşe gölgesi.
Shader "Hegemony/LeaderStone" {
SubShader { Tags { "RenderType"="Opaque" } Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct A {float4 vertex:POSITION;float3 normal:NORMAL;float4 tint:COLOR;};
 struct F {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 tint:COLOR;};
 F vert(A v){F o;o.pos=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);o.tint=v.tint;return o;}
 float grit(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float soft(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(grit(i),grit(i+float2(1,0)),f.x),lerp(grit(i+float2(0,1)),grit(i+float2(1,1)),f.x),f.y);}
 float4 frag(F i):SV_Target{
  float3 n=normalize(i.n),a=abs(n);
  float2 p=a.y>.64?i.w.xz:a.x>.64?i.w.zy:i.w.xy;
  float2 pix=floor(p*42);
  float3 cube=floor(i.w*42)/42;
  float grain=grit(pix),patches=grit(floor(pix/6)),cloud=soft(cube.xy*1.3+cube.z*1.7);
  float3 c=i.tint.rgb;
  float3 stone=float3(.56,.57,.585);
  // Yeni kırılmış yüzey: açık renk, iri taneli.
  float raw=step(.655,c.g)*step(.03,c.r-c.b);
  float crack=1-smoothstep(.16,.34,c.g);
  // Pelerin boyası dökülmüş, altından taş görünüyor.
  float dyed=step(.1,c.r-c.g)*step(abs(c.g-c.b),.05);
  float flake=soft(cube.xy*3.1+cube.zz*2.3)*.62+patches*.22+grain*.16;
  c=lerp(c,stone,dyed*smoothstep(.47,.56,flake)*.92);
  c*=.80+.19*grain+.13*patches+.14*cloud;
  c*=1+raw*(.24+.22*(patches-.5));
  if(grain>.93)c*=.74;
  // Yağmur izi ve is: yukarıdan aşağı uzayan dar lekeler.
  float run=soft(float2(dot(cube.xz,float2(7.3,5.1)),cube.y*.55));
  c*=1-.40*smoothstep(.56,.86,run)*saturate(1.15-a.y)*(1-crack);
  float soot=smoothstep(.52,.82,soft(cube.xy*.62+cube.z*.5+7.7))*saturate(1.25-cube.y*.13);
  c=lerp(c,c*float3(.40,.40,.43),soot*.5*(1-raw*.8));
  // Tunç yeşermesi
  float bronze=step(.12,c.r-c.b)*(1-dyed);
  c=lerp(c,float3(.17,.34,.31),bronze*step(.66,flake)*.7);
  float key=saturate(dot(n,normalize(float3(-.42,.74,-.56))));
  float shade=.46+.86*key*lerp(.55,1,i.tint.a)+.10*n.y;
  shade=floor(shade*9+(grain-.5)*.8+.5)/9;
  float3 light=float3(.61,.655,.75)*shade*lerp(.30,1.06,i.tint.a);
  light+=float3(.10,.13,.19)*pow(saturate(1-abs(dot(n,normalize(_WorldSpaceCameraPos-i.w)))),3)*i.tint.a;
  c*=light;
  float fog=smoothstep(14,106,distance(_WorldSpaceCameraPos,i.w));
  return float4(lerp(c,float3(.033,.043,.081),fog*.88),1);
 }
 ENDCG
} } }
