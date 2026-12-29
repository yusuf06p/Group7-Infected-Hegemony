Shader "Hegemony/VeyraYard" {
 Properties {
 _Sheet("Salvaged finish",2D)="gray"{}
 _Detail("Detail",Range(0,1))=0
 _Model("Model",Float)=0
 _Essence("Live essence line",Float)=0
 _Socket("Receiver center and indicator",Vector)=(0,0,0,0)
 _Unlock("Gate release",Range(0,1))=0
  _Color("Tint",Color)=(1,1,1,1) _Kind("Surface",Float)=0 _PostPower("Post",Float)=0 }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "../RifleLight.cginc"
 #include "EssenceFlow.cginc"
 float _YardSpillLive;
 struct V {float4 vertex:POSITION;float3 normal:NORMAL;float4 tint:COLOR;};
 struct F {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;float4 tint:COLOR;};
 sampler2D _Sheet;float _Detail;
 float4 _Socket;
 float4 _Color;float _Kind,_PostPower,_Model,_Unlock,_Essence;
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
 light+=RifleLight(i.w);
 light+=_YardSpillLive*float3(2.5,1.05,.12)/(1+dot(d,d));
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
 if(_Model>.5 && i.tint.a<.2){
    float pulse=.84+.12*sin(_Time.y*2.8);
    c=lerp(i.tint.rgb*pulse,float3(.15,1,.52),_Unlock);
 }else if(_Model>.5 && i.tint.a<.6)c=i.tint.rgb;
 else if(_Kind!=3)c*=light;
 // Only the A05 meshes receive this property while the spill is active.
 if(_Essence>1.5){
    c=EssenceFlow(i.w,float2(-5.24,-50.96),i.tint.rgb,patches);
 }else if(_Essence>.5){
    float3 offset=i.w-float3(clamp(i.w.x,-6.23,-5.28),.24,-51.);
    float glow=saturate(1.-dot(offset,offset)*4.2);
    c+=float3(.69,.25,.034)*glow*glow*(.94+.06*sin(_Time.y*2.));
 }
 // A16 shares the release ramp with the ring on the main door.
 if(_Socket.w>.5){
    float2 delta=i.w.xy-_Socket.xy;
    float radius=length(delta);
    float power=smoothstep(0.,.42,_Unlock);
    float3 energy=lerp(float3(.08,.59,1.),float3(.12,1.,.62),smoothstep(.72,1.,_Unlock));
    float pulse=.93+.07*sin(_Time.y*4.);
    // A16 idle locator: leave the recessed core dark until the pistol supplies power.
    float idle=(1.-power)*(.82+.10*sin(_Time.y*2.4));
    float rimDistance=abs(radius-.172);
    float3 locator=float3(.06,.73,1.);
    c+=locator*idle*.22*saturate(1.-rimDistance/.065);
    if(rimDistance<.009)c=lerp(c,locator,idle);
    if(i.tint.r>i.tint.b*2. && i.tint.r>.65)
        c+=float3(.46,.19,.045)*idle;
    c+=energy*power*pulse*.42*saturate(1.-radius/.183);
    if(radius<.043){
        float core=1.-smoothstep(.004,.043,radius);
        c=lerp(float3(.012,.021,.038),lerp(energy,float3(.85,1.,1.),core)*pulse,power);
    }
    if(abs(delta.y-_Socket.z)<.009 && abs(delta.x)<.0895){
        float segment=floor((delta.x+.0895)/.0179);
        c=(segment+.5<_Unlock*10.)?energy:float3(.035,.155,.165);
    }
 }
 float fog=smoothstep(14,106,distance(_WorldSpaceCameraPos,i.w));
 return float4(lerp(c,float3(.033,.043,.081),fog*.88),1);
 }
 ENDCG
 }
 }
}
