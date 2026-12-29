Shader "Hegemony/VeyraYard" {
 Properties {
 _Sheet("Salvaged finish",2D)="gray"{}
 _Detail("Detail",Range(0,1))=0
 _Model("Model",Float)=0
  _Color("Tint",Color)=(1,1,1,1) _Kind("Surface",Float)=0 _PostPower("Post",Float)=0 }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 vertex:POSITION;float3 normal:NORMAL;float4 tint:COLOR;};
 struct F {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;float4 tint:COLOR;};
 sampler2D _Sheet;float _Detail;
 float4 _Color;float _Kind,_PostPower,_Model;
 F vert(V v){F o;o.tint=v.tint;o.pos=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.local=v.vertex.xyz;o.n=UnityObjectToWorldNormal(v.normal);return o;}
 float grit(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float4 frag(F i):SV_Target{
 float3 n=abs(i.n);
 float2 p=n.y>.64?i.w.xz:n.x>.64?i.w.zy:i.w.xy;
 float2 pix=floor(p*42.);
 float2 plate=frac(pix/float2(112,84));
 float edge=min(min(plate.x,1-plate.x),min(plate.y,1-plate.y));
 float grain=grit(pix),patches=grit(floor(pix/7)),coarse=grit(floor(pix/23));
 float3 c=lerp(_Color.rgb,i.tint.rgb,_Model)*(.72+.31*grain+.21*patches+.12*coarse);
 if(_Model>.5){
   c*=.81+.33*grain;
 }else if(_Kind==1){
   c*=edge<.012?.32:edge<.025?1.28:.94;
   c*=.84+.21*grit(floor(pix/float2(112,84)));
   if(n.y>.9 && abs(i.w.x+4)<2.1 && abs(i.w.x+4)>1.94 && i.w.z< -32 && frac(p.y*.35)<.64 && grain>.24)c=float3(.63,.44,.21);
 }else if(_Kind==2){
   float2 local=abs(n.y>.64?i.local.xz:n.x>.64?i.local.zy:i.local.xy);
   float rim=max(local.x,local.y);
   float rust=patches*.44+grain*.26+coarse*.3+(rim>.45?.18:0);
   c=lerp(c,float3(.34,.155,.087),smoothstep(.73,.92,rust)*.8);
   if(rim>.49)c*=1.39;
   if(rim>.47 && grain<.24)c*=.47;
 }else if(_Kind==0)c*=.55+.62*coarse;
 float3 light=float3(.46,.58,.82)*(.75+.57*saturate(dot(i.n,normalize(float3(-.35,.8,-.5)))));
 float3 d=i.w-float3(-4,.45,-51);
 light+=float3(2.5,1.05,.12)/(1+dot(d,d));
 d=i.w-float3(10,3,-41);light+=float3(1.35,.65,.18)/(1+dot(d,d)*.4);
 d=i.w-float3(11.8,3.5,-41);
 light+=_PostPower*float3(.85,2.65,2.1)/(1+dot(d,d)*.22);
 if(_Detail>0){
    float2 sheetUV=p/float2(3.2,3.2);
    if(_Kind==1)sheetUV=p/float2(5.33333,4);
    if(_Model>.5)sheetUV=p/1.6;
    else if(_Kind>=2){
        float3 localN=abs(mul((float3x3)unity_WorldToObject,i.n));
        sheetUV=(localN.y>max(localN.x,localN.z)?i.local.xz:
                  localN.x>localN.z?i.local.zy:i.local.xy)+.5;
    }
    float3 detail=tex2D(_Sheet,sheetUV).rgb;
    float luma=dot(detail,float3(.28,.6,.12));
    #if !defined(UNITY_COLORSPACE_GAMMA)
    luma=sqrt(max(.0001,luma));
    #endif
    if(_Kind==3)c=c*(.18+1.35*luma)+detail*.33;
    else c=lerp(c,c*clamp(.52+1.85*luma,.57,1.55)+detail*.20,_Detail);
 }
 if(_Model>.5 && i.tint.a<.6)c=i.tint.rgb;
 else if(_Kind!=3)c*=light;
 float fog=smoothstep(14,106,distance(_WorldSpaceCameraPos,i.w));
 return float4(lerp(c,float3(.033,.043,.081),fog*.88),1);
 }
 ENDCG
 }
 }
}
