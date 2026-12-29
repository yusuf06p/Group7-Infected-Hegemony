Shader "Hegemony/Security"{
Properties{[HideInInspector] _Project("Projection",Float)=0 _Outside("Meydan",2D)="black"{} _Hall("Karantina",2D)="black"{}}
SubShader{Pass{
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#include "UnityCG.cginc"
float _Project;
sampler2D _RouteTile;
sampler2D _Hall,_Outside;
struct In{float4 pos:POSITION; float3 norm:NORMAL; float4 col:COLOR;float2 uv:TEXCOORD0;float3 dim:TEXCOORD1;};
struct Out{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float2 dim:TEXCOORD3;float4 c:COLOR;};
Out vert(In i){
 Out o;o.pos=UnityObjectToClipPos(i.pos);o.p=mul(unity_ObjectToWorld,i.pos).xyz;
 o.n=UnityObjectToWorldNormal(i.norm);o.uv=i.uv;o.dim=i.dim.xy;o.c=i.col;return o;
}
float rand2(float2 p){float3 a=frac(p.xyx*float3(.1031,.11369,.13787));a+=dot(a,a.yzx+19.19);return frac((a.x+a.y)*a.z);}
float3 screen(float2 uv,int id){
 float2 q=floor(uv*float2(128,72));
 float t=floor(_Time.y*9);
 float noise=rand2(q+t);
 float2 st=q/float2(128,72);
 float f=0;
 if(id==1||id==2){
 st.x+=.014*(rand2(float2(q.y,t))-.5);
 float3 pic=id==1?tex2D(_Outside,st).rgb:tex2D(_Hall,st).rgb;
 f=dot(pic,float3(.45,.9,.3))+.08*noise;
 if(q.y>65&&q.x<9)f=1;
 }else if(id==3){
 f=noise*.38+.2*rand2(float2(q.y,t));
 if(q.y>28&&q.y<44)f=.02;
 }else if(id==4){
 float2 d=abs(q-float2(64,36));
 f=.15+.12*step(.93,frac(q.x/16))+.12*step(.92,frac(q.y/12));
 if(abs(length(d)-25)<1||abs(length(d)-14)<1||abs(d.y)<1)f=.63;
 if(length(d)<26)f+=.5*pow(saturate(dot(normalize(q-float2(64.1,36)),float2(sin(t*.14),cos(t*.14)))),6);
 }else if(id==5){
 f=.06+.12*noise;
 if(q.y>10&&q.y<59&&abs(q.x-64)<50&&frac(q.x/8)<.67) f+=step(q.y/65,rand2(float2(floor(q.x/8),floor(t*.2))))*.62;
 }else{
 f=noise*.075;
 if(q.y>6 && q.y<66 && q.x>6 && q.x<118 && frac(q.y/6)<.45 && frac(q.x/4)<.82 && q.x<35+rand2(float2(floor(q.y/6),id))*87)f=.73;
 if(q.y>60 || q.y<6)f+=.26;
 }
 f*=.72+.28*step(.2,frac(q.y*.5));
 return (.04+f)*(id==6?float3(1,.13,.05):(id==4||id==5||id==7?float3(1,.54,.17):float3(.49,.86,1)));
}
float lamp(float3 delta,float3 n){
 float d=dot(delta,delta);
 return (.21+.79*saturate(dot(n,normalize(delta))))/(1+.52*d);
}
float4 frag(Out i):SV_Target{
 float3 p=i.p,n=i.n,N=abs(n);
 if(_Project>.5){
    if(p.z>26.78 && p.z<27.135 && p.y>1.055 && p.y<3.265 && abs(p.x-8.25)<2.7)discard;
    if(p.z>25.24 && p.z<25.72 && p.y>1.166 && p.y<2.06)discard;
    if(p.z<25.24 && p.y>1.255 && p.y<1.31){
       float3 hue=p.x<7.68?float3(.03,1,.48):p.x<8.98?float3(.08,.42,1):float3(1,.065,.11);
       return float4(hue*(.16+.78*step(.78,frac(dot(floor(p.xz*13),float2(.34,.57))+floor(_Time.y*3)*.13))),1);
    }
 }
 if(all(abs(p-float3(12.56,3.27,26.))<float3(.58,.55,.48)))discard;
 float2 px=floor((N.y>.7?p.xz:N.z>.7?p.xy:p.zy)*64.);
 float grain=rand2(px), pat=rand2(floor(px/6));
 float2 edge=min(i.uv,1-i.uv)*i.dim;
 float dist=min(edge.x,edge.y);
 int tag=(int)round(i.c.a*255);
 if(tag>=1&&tag<=7&&n.z<-.7)return float4(screen(float2(i.uv.y,i.uv.x),tag),1);
 float flick=frac(_Time.y*.233);
 float fault=(flick<.022||(flick>.047&&flick<.062))?.17:1;
 float3 c=i.c.rgb;
 float g=.84+.22*grain+.12*pat;
 if(grain<.016)g*=.51;
 if(rand2(float2(px.x,floor(px.y/8)))>.987&&grain>.67)g*=1.74;
 if(dist<.013)g*=.38;else if(dist<.032)g*=1.39;
 if(tag==200 && frac((px.x+px.y)/16)<.47)g*=.13;
 if(tag==180){
 g*=.67+.48*tex2Dlod(_RouteTile,float4(frac(p.xz*.5),0,0)).r;
 float2 k=frac((p.xz+.5)*2.);
 float2 b=min(k,1-k);
 if(min(b.x,b.y)<.028)g*=.42;
 if(length(b-.081)<.032)g*=.35;
 g*=.8+.32*rand2(floor((p.xz+.5)*2.));
 }
 if(tag>=90&&tag<=125){
 if(p.z>26.6 && p.z<26.84 && p.x>3.4 && p.x<4.85){
    float row=floor(p.y/.24);
    float code=frac(floor(p.x*2)*.35+row*.73);
    c=code<.18?float3(1,.04,.05):code<.6?float3(.04,.49,1):float3(.03,1,.43);
    c*=.39+.8*step(.24,frac(code+floor(_Time.y*3)*.21));
 }
 float pulse=tag==100?fault:tag==95?.36+.64*step(.3,frac(_Time.y*1.8)):1;
 return float4(c*(.92+.18*grain)*pulse*(p.y>3.42?.38:.86),1);
 }
 float3 l=float3(.018,.036,.082);
 for(int x=0;x<3;x++)for(int z=0;z<2;z++)
 l+=float3(.16,.33,.61)*lamp(float3(4+x*4,3.46,20.6+z*4.8)-p,n)*.74*(x==0&&z==0?fault:1);
 l+=float3(.04,1,.54)*1.65*lamp(float3(6.96,1.8,24.65)-p,n);
 l+=float3(.08,.31,1)*2*lamp(float3(8.32,1.9,24.65)-p,n);
 l+=float3(1,.05,.09)*1.7*lamp(float3(9.65,1.8,24.65)-p,n);
 l+=float3(.15,.68,.96)*1.35*lamp(float3(8,2.6,26.95)-p,n);
 l+=float3(1,.06,.04)*.85*lamp(float3(13,2.46,20)-p,n);
 l+=float3(1,.044,.033)*.76*lamp(float3(2.5,2,23)-p,n);
 l+=float3(.89,.43,.14)*1.14*lamp(float3(7,2.61,18.9)-p,n);
 float ao=min(1.,.52+.8*p.y+.52*N.y);
 if(tag==180){
 float2 s=abs(p.xz-float2(8.1,25.33))-float2(2.48,.57);
 float2 r=abs(p.xz-float2(5.7,25.68))-float2(.55,1.41);
 float2 t=abs(p.xz-float2(10.97,21.58))-float2(.43,.31);
 float nearObj=min(min(length(max(s,0)),length(max(r,0))),length(max(t,0)));
 float wall=min(min(p.x-2.35,13.65-p.x),min(p.z-18.35,27.65-p.z));
 if(p.z<20 && (p.x<5.75||p.x>8.25))wall=min(wall,p.z-19.37);
 ao*=.36+.64*smoothstep(-.12,.69,min(nearObj,wall));
 }
 return float4(c*sqrt(l)*g*ao,1);
}
ENDCG
}}
}


