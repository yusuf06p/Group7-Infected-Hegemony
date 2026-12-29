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
 if(_Mode==21){
    float2 uv=i.uv;
    if(front<0)uv.x=1-uv.x;
    float2 px=floor(uv*_Passage.xy);
    uv=(px+.5)/_Passage.xy;
    float3 ink=tex2D(_MainTex,_Atlas.xy+uv*_Atlas.zw).rgb;
    if(_Passage.z==1){
       // Torn lower right edge and a narrow split running in from the left.
       float tooth=frac(sin(dot(px,float2(12.31,37.17)))*713.41);
       float cut=uv.y+.78*(1-uv.x)-.107;
       if(uv.x<.28)cut=min(cut,abs(uv.y-.38-.33*uv.x)-(.045-.16*uv.x));
       cut=min(cut,uv.y-.008*(1+sin(px.x*.31)));
       cut+=tooth*.012;
       clip(cut-.003);
       if(cut<.011)ink=float3(.76,.61,.39);
    }
    if(_Passage.z==2){
       // A slanted chalk inscription separate from the official printed slogan.
       float2 q=float2((uv.x-.09)*8.5,(uv.y-.145-.18*uv.x)*11.33);
       float k=floor(q.x);
       float2 tile=float2(fmod(k,2),k==2 || k==5?0:1);
       float2 local=float2(frac(q.x),saturate(q.y));
       float chalk=tex2D(_Feed,(tile+local)*.5).g;
       if(k>=0 && k<7 && q.y>0 && q.y<1)
           ink=lerp(ink,float3(.97,.77,.43),saturate(chalk));
    }
    return float4(ink*float3(.69,.68,.71),1);
 }
 if(_Mode==20){
    float chalk=tex2D(_MainTex,i.uv).g;
    clip(chalk-.065);
    return float4(.86,.76,.58,saturate(chalk)*.79);
 }
 if(_Mode==19){
    float2 uv=floor(i.uv*float2(128,26))/float2(128,26);
    float drift=_Time.y*2.4;
    float crest=.57+.12*sin(uv.x*14+drift)+.09*sin(uv.x*35-drift);
    float fade=1-smoothstep(.22,.5,abs(uv.x-.5));
    float mist=fade*(1-smoothstep(.06,crest,uv.y))*saturate(_Linked);
    return float4(.57,.75,.9,mist*(.44+.09*sin(uv.x*48+uv.y*15+drift)));
 }
 if(_Mode==17 || _Mode==18){
    float y=saturate(i.uv.y);
    float x=abs(i.uv.x-.5)/lerp(.22,.49,y);
    float rays=.7+.3*step(.74,frac(x*19+_Time.y*.32));
    float3 hue=_Mode==18?float3(1,.23,.05):float3(.05,.94,.83);
    return float4(hue,(1-smoothstep(.88,1,x))*(1-y)*rays*.6);
 }
 // A17-A19 are imported as raw RGB. Remove the key before lighting conversion.
 if(_Mode>=14 && _Mode<=16){
    float3 rgb=tex2D(_MainTex,i.uv).rgb;
    bool greenKey=_Mode==15;
    float excess=greenKey?rgb.g-max(rgb.r,rgb.b):min(rgb.r,rgb.b)-rgb.g;
    float alpha=1.-smoothstep(.075,.98,excess);
    clip(alpha-(greenKey?.035:.12));
    if(greenKey)rgb.g=min(rgb.g,max(rgb.r,rgb.b));
    // Take the whole magenta share out of blended edge pixels. Colours under .02 are paint.
    else rgb.rb=max(float2(0.,0.),rgb.rb-max(0.,excess)*smoothstep(.02,.06,excess));
    if(_Mode==14){
        rgb=lerp(rgb,float3(.049,.054,.073),.39);
        alpha*=.92;
    }
    if(_Mode==16 && _Linked>.5)rgb=lerp(rgb,float3(.47,.66,.82),.15)*float3(.76,.91,1);
    #if !defined(UNITY_COLORSPACE_GAMMA)
    rgb=GammaToLinearSpace(rgb);
    #endif
    return float4(rgb,alpha);
 }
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
 else if(_Mode==-1){
    float energy=saturate((c.r-c.b)*2.5)*step(.55,c.r);
    c.rgb*=.85+energy*(.44+.16*sin(_Time.y*4.));
 }
 else c.rgb*=.81;
 return c;
 }
 ENDCG
 }
}
}
