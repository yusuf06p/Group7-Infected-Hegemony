Shader "Hegemony/RouteDisplay" {
Properties { _Feed("Camera",2D)="black"{}  _MainTex("Pixel surface",2D)="white"{} _Mode("Mode",Float)=0 _Linked("Linked",Float)=0 }
SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _Feed,_MainTex; float4 _MainTex_ST; float _Mode,_Linked;
 struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
 V vert(appdata_base v){V o;o.p=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
 float4 _Atlas, _Passage;
 float4 frag(V i,float front:VFACE):SV_Target{
 if(_Mode==13){
    float2 uv=i.uv;
    float t=floor(_Time.y*10)*.1;
    uv.x+=floor(sin(uv.y*9.-t*1.3+i.world.z)*uv.y*4.)/76.;
    uv.y+=floor(sin(uv.y*12.-t*2.)*uv.y*2.)/148.;
    float4 cloud=tex2D(_MainTex,uv);
    cloud.a*=smoothstep(0,.12,uv.y)*(1-smoothstep(.82,1.,uv.y));
    return cloud;
 }
 if(_Mode==12){
    float2 q=float2((i.world.x+2)/5.96+.5,i.uv.y);
    q=floor(q*float2(244,50))/float2(244,50);
    float3 light=float3(.079,.157,.188)*(.74+.26*sin(q.y*3.14));
    light+=float3(.04,.092,.103)*smoothstep(.55,.94,q.y);
    light*=.76+.24*step(.09,frac(q.x*17));
    if(_Passage.w>.5){
       float2 uv=float2((q.x-_Passage.x)/_Passage.z+.5,(q.y-_Passage.y)*.64+.40);
       float2 texPos=_Atlas.xy+saturate(uv)*_Atlas.zw;
       float inFrame=step(0,min(uv.x,uv.y))*step(max(uv.x,uv.y),1);
       float silhouette=tex2D(_Feed,texPos).a*inFrame;
       float diffusion=1-smoothstep(.015,.27,abs(q.x-_Passage.x));
       light*=1-.51*diffusion;
       light*=1-.99*silhouette;
       light+=float3(.013,.039,.045)*smoothstep(.21,.29,abs(q.x-_Passage.x));
    }
    return float4(light,1);
 }
 if(_Mode>=5){
    float2 uv=i.uv;
    if(front<0)uv.x=1-uv.x;
    float4 h=tex2D(_MainTex,uv);
    float sweepLight=1-smoothstep(0,.047,abs(uv.y-frac(_Time.y*.31+i.world.x*.008)));
    if(_Mode<=6){
       float2 q=(uv*float2(192,118)-float2(5,8))/float2(182,92);
       if(all(q>0)&&all(q<1)){
          float3 feed=tex2D(_Feed,floor(q*float2(182,92))/float2(182,92)).rgb;
          float3 hue=_Mode==5?float3(.15,.69,1):float3(.15,1,.63);
          h=float4(feed*.54+hue*(.1+dot(feed,float3(.29,.58,.13))*.65),.86);
       }
    }else if(_Mode==7){
       float2 cell=floor(uv*float2(5,16));
       float tick=floor(_Time.y*4+cell.y*.37);
       h.rgb*=.23+step(.48,frac(dot(cell,float2(.31,.77))+tick*.33));
       return h;
    }else if(_Mode==8){
       float2 v=floor(uv*float2(128,88))-float2(64,41);
       float arc=frac(atan2(v.y,v.x+.001)*.159155+_Time.y*.46);
       if(length(v)<27)h+=float4(.04,.93,.58,.58)*pow(arc,8);
    }else if(_Mode==10)h.rgb*=.83+.17*sin(_Time.y*5);
    if(_Mode>=8){
       float beam=saturate((.31-uv.y)*3.2)*saturate(1-abs(uv.x-.5)*2.6);
       h+=float4(.016,.35,.46,.47)*beam;
    }
    h.rgb*=.88+.12*step(.5,frac(uv.y*45));
    h.rgb+=sweepLight*float3(.06,.25,.32);
    return h;
 }
 float2 readable=i.uv;
 if(front<0 && _Mode!=3)readable.x=1-readable.x;
 float4 c=tex2D(_MainTex,readable);
 float d=distance(i.world,_WorldSpaceCameraPos);
 if(_Mode==1){
 float scan=1-smoothstep(0,.038,abs(frac(_Time.y*.21)-i.uv.y));
 float row=fmod(floor(i.uv.y*204),3);
 c.rgb*=.92+.08*step(1,row);
 c.rgb+=float3(.018,.22,.24)*scan;
 float ping=length((readable-float2(.677,.277))*float2(1.73,1));
 c.rgb+=float3(.2,.85,.64)*(1-smoothstep(0,.006,abs(ping-.076*frac(_Time.y*.86))));
 c.rgb+=float3(.02,.22,.1)*_Linked*step(i.uv.y,.13);
 c.a*=.93;
 }else if(_Mode==2)c.a*=1-smoothstep(4.4,5.7,d);
 else if(_Mode==3){clip(c.a-.48);c.rgb*=float3(.54,.58,.72);}
 else if(_Mode==4)c.rgb*=float3(.61,.60,.63);
 else c.rgb*=.81;
 return c;
 }
 ENDCG
 }
}
}