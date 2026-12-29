Shader "Hegemony/VeyraNight" {
 Properties { _Clouds("Veyra cloud layer",2D)="black"{} }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _Clouds;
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
     // Mirror the painted band at the sides and fade it out before the zenith.
     float azimuth=atan2(q.x,q.z+.00001)/6.2831853;
     float u=1.-abs(frac(azimuth*2.+.25)*2.-1.);
     float v=saturate(asin(clamp(q.y,-1.,1.))*.91+.035);
     float3 clouds=tex2D(_Clouds,float2(u,v)).rgb;
     sky=lerp(sky,clouds*float3(.58,.62,.71),.83*(1.-smoothstep(.77,1.,v)));
     float2 p=q.xz/(max(0.,q.y)+.24);
     float star=seed(floor(p*147.));
     sky+=step(.9984,star)*smoothstep(.08,.52,q.y)*.29;
     float3 moon=normalize(float3(.48,.64,1));
     float a=length(q-moon);
     // A crescent cut out of the cloud layer, with no emissive rim on the dark edge.
     float phase=smoothstep(.163,.18,length(q-moon+float3(.066,-.047,0)));
     float disc=1.-smoothstep(.171,.178,a);
     float3 lunar=float3(.29,.33,.415)*(.60+.25*dust(q.xy*32)+.15*dust(q.xy*97));
     sky=lerp(sky,lunar,phase*disc*.87);
     float2 w=p*float2(1.7,3.6)+float2(floor(_Time.y*6)*.001,0);
     float plume=.51*dust(w)+.27*dust(w*2.35)+.15*dust(w*5.2)+.07*dust(w*12);
     float smoke=smoothstep(.37,.69,plume);
     float3 ash=lerp(float3(.085,.079,.13),float3(.015,.021,.039),floor(smoke*7.)/7.);
     sky=lerp(sky,ash,.32*smoke);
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
