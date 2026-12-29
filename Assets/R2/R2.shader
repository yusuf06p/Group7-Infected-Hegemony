Shader "Hegemony/R2" {
Properties {
 _MainTex("Yüzey",2D)="white"{}
 _Kind("Parça",Float)=0
 _LevelOne("Level one access",Float)=0
}
SubShader {
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "UnityCG.cginc"
 #include "../RifleLight.cginc"
 sampler2D _MainTex;
 float _Kind,_LevelOne;
 float _QAlarm, _DeckBloodOn;
 sampler2D _DeckBlood;
 float4 _FlashPoint, _CoilPoint;
 struct InputData {
 float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;
 float2 uv:TEXCOORD0;float3 local:TEXCOORD1;float3 norm:TEXCOORD2;
 };
 struct Vary {
 float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;
 float2 uv:TEXCOORD2;float3 local:TEXCOORD3;float3 norm:TEXCOORD4;float4 color:COLOR;
 };
 Vary vert(InputData v){
 Vary o;
 o.position=UnityObjectToClipPos(v.vertex);
 o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.normal=UnityObjectToWorldNormal(v.normal); o.color=v.color;
 o.uv=v.uv;o.local=v.local;o.norm=v.norm;return o;
 }
 float wrap(float x,float y){return x-y*floor(x/y);}
 float2 wrap(float2 x,float y){return x-y*floor(x/y);}
float grain(float2 p){
	float3 a=frac(p.xyx*float3(.1031,.11369,.13787));
	a+=dot(a,a.yzx+19.19);
	return frac((a.x+a.y)*a.z);
}
float depth_at(float2 p){
	return tex2Dlod(_MainTex,float4((p.x+.5)/256.,1.-(p.y+.5)/256.,0.,0.)).r*32.;
}
float3 metal_finish(float2 p,float3 base,float fleck){
	float z=depth_at(p);
	float2 x=float2(1.,0.), y=x.yx;
	float4 h=float4(depth_at(p-x),depth_at(p+y),depth_at(p+x),depth_at(p-y))-z;
	float ridge=max(-h.x,-h.y);
	float rim=max(-h.z,-h.w);
	float recess=max(max(h.x,h.y),max(h.z,h.w));
	float ao=max(depth_at(p+3.*y),depth_at(p-3.*x))-z;
	float3 paint=base*float3(1.13,1.04,.94);
	// Kenar çizgisi, üstte aşınmış çelik ve alta düşen kısa gölge.
	if(ao>1.3) paint*=.56;
	if(rim>.62) paint*=.32;
	if(ridge>.46){
		paint*=1.65;
		if(fleck>.27)paint+=float3(.066,.077,.089)*(.55+fleck);
	}
	if(recess>.42)paint*=.18;
	if(h.y>.6 && h.y<2. && fleck>.6)paint+=float3(.025,.021,.02);
	// Sac panelde kılcal ekler ve köşelerde perçinler.
	if(abs(z-5.5)<.2 && p.y>74. && p.y<177.){
		float seam=min(abs(p.x-77.),abs(p.x-175.));
		float slot=min(abs(p.y-88.),abs(p.y-165.));
		if(seam==0. || (slot==0. && p.x<175.))paint*=.24;
		else if(p.x==78. || p.x==176. || (p.y==87. && p.x<175.))paint*=1.8;
		float2 screw=float2(min(abs(seam-5.),abs(p.x-42.)),abs(slot-4.));
		if(length(screw)<2.1)paint*=screw.y==0.? .16:1.85;
		if(p.x>47. && p.x<69. && p.y>99. && p.y<108.){
			paint=float3(.014,.013,.018);
			if(p.y>100. && p.y<107. && wrap(p.x-p.y,7.)<3. && fleck>.13)paint=float3(.21,.105,.035);
		}
	}
	// Kavisli borularda kesintili parlama ve bağlantı halkaları.
	if(z>7. && z<19. && (abs(p.y-52.)<8. || abs(p.y-189.)<9. || abs(p.y-66.)<4.)){
		float joint=wrap(p.x+11.,54.);
		if(joint<2.)paint*=.2;
		else if(joint==2.)paint+=float3(.09,.078,.067);
		if((p.y==55. || p.y==192. || p.y==68.) && fleck>.18)paint+=float3(.115,.10,.11);
	}
	// Terminal kasasının yan vidaları ve gömülü tuşların çevresi.
	if(abs(z-19.)<.2 && p.x>86. && p.x<165.){
		float bolt=length(float2(abs(abs(p.x-126.)-36.),min(abs(p.y-152.),abs(p.y-117.))));
		if(bolt<1.9)paint*=bolt<1.1? .1:2.5;
	}
	if(z>22.7 && p.y>=104. && p.y<109. && p.x>94. && p.x<155.){
		if(p.y==108.)paint*=2.;
		if(p.y==104.)paint*=.33;
	}
	return paint;
}
float hash(float2 p){return frac(sin(dot(p,float2(53.31,71.91)))*413.43);}

 float falloff(float3 d,float3 n,float range){
 float d2=dot(d,d);
 float nd=floor(5.*saturate(dot(d*rsqrt(.01+d2),n))+.5)/5.;
 return nd*pow(saturate(1.-d2/(range*range)),2.)/(1.+.42*d2);
 }
 float4 frag(Vary v):SV_Target{
 if(_Kind<-.5){
 float2 d=floor(float2(abs(v.world.x),v.world.y)*64.);
 float h=grain(d);
 float b=.085+.035*h+.04*grain(floor(d/8.));
 if(d.x<2. || d.y<4. || wrap(d.y,48.)<2.) b*=.35;
 if(d.x>68. || d.y>192.) b*=.48;
 if((abs(d.x-72.)<2. && d.y<194.) || (abs(d.y-194.)<2. && d.x<73.))return float4(1,.16,.045,1);
 return float4(b*1.27,b*.55,b*.59,1);
 }
 float3 albedo=0,glow=0;
 float3 pos=v.local,norm=v.norm,local=v.local;
 bool wall=_Kind>2.5, engraved=wall;
 if(_Kind>7){
   if(_LevelOne>.5 && v.color.a<.6)v.color.rgb=float3(.12,1,.16);
   if(v.color.a>.9 && abs(v.world.y-3.195)<.57 && abs(abs(v.world.x+2)-3.04)<.022)discard;
   if((abs(v.world.y-2.7)<.154 || abs(v.world.y-4.05)<.24) && v.color.a>.41 && v.color.a<.46 && (abs(v.world.z-40)<.53 || abs(v.world.x-2)<.53 && abs(v.world.z-23)<1))discard;
 float3 N=abs(v.normal);
 float2 uv=N.x>.7?v.world.zy:(N.y>.7?v.world.xz:v.world.xy);
 float2 px=floor(uv*64);
 float noise=grain(px);
 float g=.76+.18*grain(floor(px/5))+.18*noise;
 float2 border=min(v.uv,1-v.uv)*v.local.xy;
 float e=min(border.x,border.y);
 if(e<.013)g*=.45;
 else if(e<.028)g*=1.46;
 if(noise<.018)g*=.5;
 if(grain(float2(floor(px.y/6),px.x))>.965 && noise>.76)g*=1.6;
 if(v.color.a<.9 && v.color.a>.7 && wrap(px.x+px.y,14)<7)g*=.12;
 albedo=pow(abs(v.color.rgb),2.2)*g;
 if(v.color.a<.6){
   float off=saturate((_QAlarm-floor((40-v.world.z)/4)*.105)*9);
   float blink=.45+.55*pow(.5+.5*sin(_Time.y*5),3);
   glow=pow(v.color.rgb,2.1)*(v.world.y>3.3?.61:1.22);
   if(v.color.a<.1)glow*=1-off*.985;
   else if(v.color.a<.3)glow*=.03+off*blink*2;
   else glow*=.89;
 }
 }else if(_Kind>1.5 && _Kind<2.5){
float2 p=floor(local.xz*64.);
	float2 cell=wrap(p,32.);
	float2 edge=min(cell,31.-cell);
	float rim=min(edge.x,edge.y);
	float3 tile=tex2D(_MainTex,v.uv).rgb;
	float3 base=lerp(float3(.013,.017,.023),float3(.082,.092,.107),tile.r);
	base*=.73+.32*hash(floor(p/32.))+.08*floor(hash(p)*3.);
	if(tile.r>tile.b*1.35) base*=float3(1.,.46,.31);
	if(rim<2.) base*=.33;
	if(rim==2. && (cell.x<3. || cell.y<3.)) base*=1.6;
	if(length(edge-4.)<1.4) base*=.22;
	float side=abs(p.x+.5);
	if(side>85. && side<91. && rim>1. && hash(p)>.12) base=float3(.29,.152,.039);
	if(side>77. && side<85. && wrap(p.y+side,16.)<7. && rim>1.) base*=.26;
	if(hash(float2(p.x+p.y,floor(p.x/8.)))>.98) base*=1.8;
	albedo=base*lerp(1.,.3,smoothstep(89.,132.,side));
	glow=albedo*.04;

 }else if(_Kind>.5){
float3 n=abs(norm);
	float2 p=floor((n.z>=max(n.x,n.y)?pos.xy:(n.x>n.y?pos.zy:pos.xz))*64.0);
	float fine=grain(p);
	float patchy=grain(floor(p/float2(5.,9.)));
	float stain=grain(floor((p+float2(1.,5.))/float2(3.,14.)));
	float3 paint=pow(v.color.rgb,2.35)*(.8+.045*floor(fine*3.)+.055*floor(3.*patchy));
	if(stain>.88 && patchy+fine>1.15) paint=lerp(paint,float3(.064,.021,.012),.76);
	if(grain(float2(p.y-p.x,floor(p.x/9.)))>.984 && fine>.18) paint*=2.25;
	if(fine<.016) paint*=.38;
	// Panelin üzerinde boru ve taşıyıcıların temas gölgeleri.
	if(wall && pos.z*64.<6.1 && norm.z>.99){
		float band=min(abs(p.y-55.),abs(p.y-193.));
		paint*=lerp(.18,1.,smoothstep(9.,20.,band)*smoothstep(28.,47.,p.x));
	}
	if(engraved && v.color.a>.5){
		if(norm.z>.38)paint=metal_finish(floor(pos.xy*64.),paint,fine);
		else paint*=.61;
	}
	albedo=paint;
	glow=v.color.a<.5?pow(v.color.rgb,1.9)*1.15:paint*.05;
	if(engraved && v.color.a<.5){
		// Koyu kırmızı tarama çizgileri ve silahın enerji paneline yakın renk.
		float row=floor(pos.y*64.);
		float col=floor(pos.x*64.);
		if(v.color.r>.85){
			glow=float3(1.15,.079,.048);
			if(row>118. && row<155. && (wrap(col+row*7.,13.)<2. || (col==113. && row<147.)))glow*=.12;
			if(row==108.)glow+=float3(.25,.33,.23);
		}
		if(wrap(row,3.)==0.)glow*=.78;
	}

 }else albedo=pow(abs(v.color.rgb),2.2);
 float3 deckPos=(v.world-float3(-2,0,0))*float3(.625, .666667, .8);
 if(_DeckBloodOn>.5 && deckPos.z>=0 && deckPos.z<32){
    bool overhead=deckPos.y>2.65 && abs(deckPos.x)<1.87;
    bool ground=deckPos.y<.16;
    float band=ground?416.0:(overhead?256.0:(deckPos.x<0?0.0:128.0));
    float height=(ground||overhead)?deckPos.x+2.5:deckPos.y;
    float2 cell=floor(float2(deckPos.z,height)*32.);
    cell.y=clamp(cell.y,0.,(ground||overhead)?159.:127.);
    float2 uvBlood=(cell+float2(.5,band+.5))/float2(1024.,576.);
    float wet=tex2Dlod(_DeckBlood,float4(uvBlood,0,0)).r;
    float detail=clamp(.62+dot(albedo,float3(.85,1.35,.4)),.58,1.6);
    float3 red=pow(float3(130.,4.,6.)/255.,2.2)*detail;
    albedo=lerp(albedo,red,wet);
    glow=lerp(glow,red*(.22+.38*step(.998,wet)),wet);
 }
 float3 light=float3(.017,.033,.079);
 float3 n=normalize(v.normal);
 int nearest=(int)floor(v.world.z/4);
 [unroll] for(int offset=-2;offset<=2;offset++){
 int j=nearest+offset;
 float3 d=float3(-2,4.82,j*4+2)-v.world;
 float off=saturate((_QAlarm-(9-j)*.105)*9);
 float3 c=lerp(float3(.19,.38,.66),float3(.085,.165,.32)+float3(.46,.022,.008)*(.16+.6*pow(.5+.5*sin(_Time.y*5),3)),off);
 light+=c*(j%5==2?.48:2.28)*falloff(d,n,6.6);
 }
 light+=float3(.015,1.45,1.27)*falloff(float3(-4.35,1.65,5.6)-v.world,n,3.6);
 light+=float3(.03,1.25,.055)*falloff(float3(-2,3.85,38.9)-v.world,n,3.25);
 light+=float3(1.1,.44,.085)*falloff(float3(.72,1.95,23)-v.world,n,2.65);
 light+=RifleLight(v.world);
 light+=_CoilPoint.w*float3(.055,.58,1)*falloff(_CoilPoint.xyz-v.world,n,5.5);
 light+=_FlashPoint.w*float3(1,.09,.045)*falloff(_FlashPoint.xyz-v.world,n,6.3);
 float3 col=albedo*light+glow*.72;
 float fog=saturate(length(_WorldSpaceCameraPos-v.world)*.013);
 return float4(pow(max(.00001,lerp(col,float3(.001,.003,.011),fog)),.454545),1);
 }
 ENDCG
 }
}
}
