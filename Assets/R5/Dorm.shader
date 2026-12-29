Shader "Hegemony/Dorm"{

SubShader{Pass{
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#include "UnityCG.cginc"
sampler2D _RouteTile;

struct In{float4 pos:POSITION; float3 norm:NORMAL; float4 col:COLOR;float2 uv:TEXCOORD0;float3 dim:TEXCOORD1;};
struct Out{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float2 dim:TEXCOORD3;float4 c:COLOR;};
Out vert(In i){
 Out o;o.pos=UnityObjectToClipPos(i.pos);o.p=mul(unity_ObjectToWorld,i.pos).xyz;
 o.n=UnityObjectToWorldNormal(i.norm);o.uv=i.uv;o.dim=i.dim.xy;o.c=i.col;return o;
}
float rand2(float2 p){float3 a=frac(p.xyx*float3(.1031,.11369,.13787));a+=dot(a,a.yzx+19.19);return frac((a.x+a.y)*a.z);}

float _Vent;
float lamp(float3 d,float3 n){
 return (.19+.81*saturate(dot(n,normalize(d))))/(1+.59*dot(d,d));
}
float4 frag(Out i):SV_Target{
 float3 p=i.p,n=i.n,N=abs(n);
 float2 q=floor((N.y>.7?p.xz:N.z>.7?p.xy:p.zy)*64.);
 float grain=rand2(q);
 float2 border=min(i.uv,1-i.uv)*i.dim;
 float e=min(border.x,border.y);
 int id=(int)round(i.c.a*255);
 float3 c=i.c.rgb;
 float g=.78+.21*grain+.16*rand2(floor(q/5));
 if(id==135){
  float2 st=floor(float2(p.x,p.y)*52.);
  g=.64+.12*grain+.23*step(.71,frac((st.x+st.y*.45)*.024));
  c=lerp(c,float3(.59,.76,.71),saturate(p.y-1.4));
 }
 if(id==140){
  g=.71+.22*grain+.07*sin(q.x*1.57)+.11*sin(q.y*1.57);
  g+=.16*sin(q.y*.16+sin(q.x*.084)*3.+p.x)*sin(q.x*.17);
 }else{
  if(e<.012)g*=.44;else if(e<.026)g*=1.5;
  if(grain<.014)g*=.33;
  if(rand2(float2(q.x,floor(q.y/8)))>.976&&grain>.68)g*=1.55;
 }
 if(id==200 && frac((q.x+q.y)/14)<.5)g*=.17;
 if(id==180){
 g*=.67+.48*tex2Dlod(_RouteTile,float4(frac(p.xz*.5),0,0)).r;
  float2 cell=frac(p.xz*2.);
  float2 k=min(cell,1-cell);
  if(min(k.x,k.y)<.024)g*=.29;
  if(length(k-.079)<.036)g*=.35;
  g*=.82+.33*rand2(floor(p.xz*2.));
 }
 if(id<=110){
  float f=id==95?.43+.57*step(.53,frac(_Time.y*1.75)):id==90?1-_Vent*.92:1;
  return float4(c*f*(id==90?.38:.83)*(.92+.13*grain),1);
 }
 float3 l=float3(.016,.032,.075);
 for(int j=0;j<3;j++){
  float x=7.9+4.8*j;
  l+=float3(.48,.76,.83)*lamp(float3(x,2.97,10)-p,n)*.59*(1-_Vent*.9);
  l+=float3(1,.56,.24)*lamp(float3(x,2.73,14.6)-p,n)*.56;
  l+=float3(1,.49,.2)*lamp(float3(x,2.8,5.5)-p,n)*.46;
 }
 l+=float3(.13,.93,.89)*lamp(float3(14.4,1.99,4.99)-p,n)*2.1;
 l+=float3(1,.3,.08)*lamp(float3(8.35,2.1,4.98)-p,n)*1.9;
 l+=float3(.5,.74,.86)*lamp(float3(7,2.9,17)-p,n)*1.8;
 float ao=1;
 for(int k=0;k<5;k++){
  float2 b=float2(k==0?6:k<=2?11:16,k==2||k==4?6:13);
  float2 d=abs(p.xz-b);
  if(id==180)ao*=.29+.71*smoothstep(0,.61,length(max(0,d-float2(.65,1.48))));
  if(d.x<.84&&d.y<1.6){
   l+=float3(1,.49,.16)*1.35*lamp(float3(b.x+.41,1.47,b.y+.9)-p,n);
   if(p.y<1.62)ao*=.67;
  }
 }
 if(id==180)ao*=.43+.57*smoothstep(0,.67,min(min(p.z-4.3,15.7-p.z),min(p.x-4.3,17.7-p.x)));
 if(id==125){l+=.53;g=.94+.1*grain;}
 return float4(c*sqrt(l)*ao*g,1);
}
ENDCG
}}
}

