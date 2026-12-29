Shader "Hegemony/VeyraNight" {
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct skyout { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 skyout vert(float4 vertex:POSITION){
     skyout o;o.pos=UnityObjectToClipPos(vertex);o.dir=vertex.xyz;return o;
 }
 float seed(float2 v){
     float3 a=frac(v.xyx*.1031);
     a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);
 }
 float dust(float2 p){
     float2 i=floor(p),f=frac(p);
     f=f*f*(3-2*f);
     return lerp(lerp(seed(i),seed(i+float2(1,0)),f.x),lerp(seed(i+float2(0,1)),seed(i+1),f.x),f.y);
 }
 float4 frag(skyout i):SV_Target{
     float3 ray=normalize(i.dir);
     float3 q=normalize(floor(ray*480.)/480.);
     float horizon=pow(saturate(1.-q.y),4.);
     float3 sky=lerp(float3(.009,.012,.039),float3(.066,.079,.137),horizon);
     float2 p=q.xz/(max(0.,q.y)+.24);
     float star=seed(floor(p*147.));
     sky+=step(.9984,star)*smoothstep(.08,.52,q.y)*.29;
     float3 moon=normalize(float3(.48,.64,1));
     float a=length(q-moon);
     sky+=float3(.039,.045,.082)*exp(-a*6.);
     if(a<.176){
         float phase=smoothstep(.168,.187,length(q-moon+float3(.066,-.047,0)));
         sky=lerp(float3(.024,.028,.057),float3(.32,.34,.46),phase*(.54+.28*dust(q.xy*32)+.18*dust(q.xy*97)));
         sky+=float3(.2,.21,.26)*smoothstep(.17,.176,a);
     }
     float2 w=p*float2(1.7,3.6)+float2(floor(_Time.y*6)*.001,0);
     float plume=.51*dust(w)+.27*dust(w*2.35)+.15*dust(w*5.2)+.07*dust(w*12);
     float smoke=smoothstep(.37,.69,plume);
     float3 ash=lerp(float3(.085,.079,.13),float3(.015,.021,.039),floor(smoke*7.)/7.);
     sky=lerp(sky,ash,.93*smoke);
     sky+=float3(.126,.045,.02)*horizon*saturate(1.-abs(q.x+.55)*3)*plume;
     #if !defined(UNITY_COLORSPACE_GAMMA)
     sky=GammaToLinearSpace(sky);
     #endif
     return float4(sky,1);
 }
 ENDCG
 }
 }
}
