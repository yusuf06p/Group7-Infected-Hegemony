// Kat 02'nin yüzeyleri: eşit aydınlık, piksel ızgarasına oturan oda yansıması. Zemin kat HallKit gölgelendiricisini kullanmayı sürdürür.
Shader "Hegemony/DeckGloss" {
Properties { _MainTex("Print",2D)="white"{} _Print("Printed",Float)=0 }
SubShader { Tags { "RenderType"="Opaque" } Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "../RifleLight.cginc"
 sampler2D _MainTex; float _Print;
 struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float4 paint:COLOR;};
 V vert(appdata_full a){
    V o;o.pos=UnityObjectToClipPos(a.vertex);
    o.p=mul(unity_ObjectToWorld,a.vertex).xyz;
    o.paint=a.color;
    o.uv=a.texcoord.xy;
    return o;
 }
 // Oda başına: x tavan ışığı, y taban aydınlık. Kapılardan sızan komşu ışığı ayrı gelir (+x, -x, +z, -z).
 float4 _DeckRoom[12];
 float4 _DeckGate[12];
 // Işık kaynakları: konum ve erim. Renk, w ait olduğu oda. Duvarın öbür yanına geçmez.
 float4 _DeckLamps[40];
 float4 _DeckTints[40];
 float4 _FlashPoint; float _DeckVision;
 float wedge(float depth,float side){
    float open=2.05+depth*.42;
    return (1.-smoothstep(open-.25-depth*.05,open+.12+depth*.10,abs(side)))*exp(-max(depth,0.)*.30);
 }
 float hash21(float2 p){return frac(sin(dot(p,float2(19.27,73.19)))*1458.17);}
 // Yansıyan ışının odada çarptığı yerin rengi. Oda 16 metrelik kutu, tavanda üç ışık şeridi var.
 float3 roomColor(float3 hit,float3 face,float dist,float yard,float tall){
    float soft=.025+.05*dist;
    if(face.y>.5){
        if(yard>.5)return float3(.035,.055,.10);
        float3 c=float3(.40,.47,.55);
        float ax=abs(hit.x);
        float d=min(ax,abs(ax-4.));
        c+=float3(.50,.92,1.)*(1.-smoothstep(.065,.065+soft,d))*(.13/(.13+soft*.55))*1.25;
        if(tall>6.)c+=float3(.9,.96,1.)*(1.-smoothstep(.31,.31+soft,abs(ax-4.4)))*(1.-smoothstep(5.5,5.5+soft,abs(hit.z)))*.85;
        return c;
    }
    if(face.y<-.5)return float3(.47,.53,.60);
    float side=abs(face.x)>.5?hit.z:hit.x;
    float3 c=lerp(float3(.25,.31,.40),float3(.68,.75,.81),smoothstep(.6-soft,.6+soft,hit.y));
    c=lerp(c,float3(.17,.21,.29),(1.-smoothstep(.06,.06+soft,abs(hit.y-1.28)))*.7);
    float post=1.-smoothstep(.04,.04+soft,abs(abs(side)-2.14));
    c=lerp(c,float3(.40,.47,.55),smoothstep(tall-2.6,tall,hit.y));      // duvar tavana yumuşak geçer
    c+=float3(.40,.80,.92)*post*step(abs(hit.y-2.),1.25)*(.10/(.10+soft))*1.6;
    return c*(yard>.5?.72:1.);
 }
 // 4 x 4 sıralı noktalama: ara tonlar eski oyunlardaki gibi nokta deseniyle geçer.
 float dither(float2 at){
    float2 k=at-4.*floor(at*.25);
    float2 hi=floor(k*.5),lo=k-2.*hi;
    float a=lo.x+lo.y-2.*lo.x*lo.y,b2=hi.x+hi.y-2.*hi.x*hi.y;
    return (8.*a+4.*lo.y+2.*b2+hi.y+.5)/16.;
 }
 // Ton basamakları parlaklıkta alınır. Karanlıkta sık, aydınlıkta seyrek olur, renk bozulmaz.
 float3 steps(float3 c,float2 tile){
    float y=dot(c,float3(.3,.59,.11))+.0004;
    float k=(floor(sqrt(y)*27.+dither(tile))+.15)/27.;
    return c*(k*k/y);
 }
 float3 shadeDeck(float3 world,float3 n,float3 eye,float4 paint){
    float3 p=world;
    n*=dot(n,p-eye)>0.?-1.:1.;
    float3 a=abs(n);
    if(a.y>.998)n=float3(0.,sign(n.y),0.);
    if(a.x>.998)n=float3(sign(n.x),0.,0.);
    if(a.z>.998)n=float3(0.,0.,sign(n.z));
    // Bütün ışık ve yansıma metrede 32 karelik ızgaranın ortasından hesaplanır.
    // Böylece parlaklık da doku gibi kare kare görünür.
    float2 face2=a.y>.7?world.xz:a.x>.7?world.zy:world.xy;
    float2 tile=floor(face2*32.);
    float2 mid2=(tile+.5)/32.;
    if(a.y>.7)p=float3(mid2.x,world.y,mid2.y);
    else if(a.x>.7)p=float3(world.x,mid2.y,mid2.x);
    else p=float3(mid2.x,mid2.y,world.z);
    float3 v=normalize(p-eye);
    float2 pixel=floor(face2*64.);
    float g=hash21(pixel),mottle=hash21(floor(pixel/7.));
    // Oda merkezi. Duvarın hangi odaya baktığını normal belirler.
    float3 q=p+n*.3;
    float2 grid=float2(floor(q.x/16.+.5),floor((q.z-28.)/16.+.5));
    float3 mid=float3(grid.x*16.,24.,28.+grid.y*16.);
    bool inside=q.y>23.8 && q.z<68.2;
    float yard=grid.x==0. && grid.y==0.?1.:0.;
    float tall=grid.x==0. && grid.y==1.?9.:5.;
    float3 local=p-mid;
    int room=int(clamp(grid.x+1.,0.,3.)+clamp(grid.y,0.,2.)*4.+.5);
    float4 state=inside?_DeckRoom[room]:float4(.62,.16,0.,1.);
    if(paint.a>.5){
        // Kehribar, kırmızı ve yerdeki güç hatları kendi ışığını taşır. Mavi beyaz lambalar odanın elektriğine bağlı.
        bool own=paint.a<.9 || paint.b<paint.g*.62 || paint.r>paint.g*1.35 || (local.y<.05 && state.x>.02);
        return paint.rgb*(own?lerp(.98,.14,state.z):lerp(.07,1.,saturate(state.x*1.8)));
    }
    // Bütün odalar aynı ışığı alır. Yön farkı küçük, bir duvar karanlıkta kalmaz.
    float light=.86+.10*n.y+.05*n.x-.04*n.z;
    float strip=min(abs(local.x),abs(abs(local.x)-4.));
    if(yard<.5)light+=.10*exp(-strip*strip*.9)*saturate(n.y);
    float2 edge=8.-abs(local.xz);
    if(n.y>.5 && inside)light*=.80+.20*smoothstep(0.,1.1,min(edge.x,edge.y));
    float3 glow=float3(.95,1.,1.05)*light*state.x+float3(.62,.86,1.25)*(state.y+.30*_DeckVision)*(.75+.25*n.y);
    float4 gate=inside?_DeckGate[room]:float4(0.,0.,0.,0.);
    float low2=.55+.45*exp(-local.y*.35);
    glow+=float3(.92,1.,1.08)*low2*(.55+.45*abs(n.y))*(gate.x*wedge(8.-local.x,local.z)+gate.y*wedge(8.+local.x,local.z)
        +gate.z*wedge(8.-local.z,local.x)+gate.w*wedge(8.+local.z,local.x));
    float3 r=reflect(v,n);
    float3 glint=float3(0.,0.,0.);
    for(int k=0;k<40;k++){
        float4 tint=_DeckTints[k];
        float4 lamp=_DeckLamps[k];
        if(lamp.w<=0. || abs(tint.w-float(room))>.5)continue;
        float3 d=lamp.xyz-p;
        float dd=dot(d,d);
        float fall=saturate(1.-dd/(lamp.w*lamp.w));
        fall*=fall/(1.+dd*.10);
        float3 way=d/sqrt(dd+.0001);
        glow+=tint.rgb*fall*(.30+.70*saturate(dot(n,way)));
        glint+=tint.rgb*fall*pow(saturate(dot(r,way)),26.);
    }
    float3 shot=_FlashPoint.xyz-p;
    float sd=dot(shot,shot);
    glow+=float3(1.,.55,.26)*_FlashPoint.w*.55*saturate(1.-sd/90.)/(1.+sd*.16);
    glow+=RifleLight(p);
    float3 c=paint.rgb*glow;
    // Zemin kattaki kum dokusunun aynısı, biraz daha temiz.
    float wear=.90+.13*g+.07*mottle;
    if(g<.06 && mottle<.13)wear*=.80;
    c*=wear;
    if(!inside)return steps(c,tile);
    float3 low=float3(-7.84,0.,-7.84),high=float3(7.84,tall,7.84);
    float3 start=clamp(local+n*.01,low,high);
    float3 rr=float3(abs(r.x)<.0001?.0001:r.x,abs(r.y)<.0001?.0001:r.y,abs(r.z)<.0001?.0001:r.z);
    float3 t3=(lerp(low,high,step(0.,rr))-start)/rr;
    float t=min(t3.x,min(t3.y,t3.z));
    float3 face=t==t3.y?float3(0.,sign(rr.y),0.):t==t3.x?float3(sign(rr.x),0.,0.):float3(0.,0.,sign(rr.z));
    float3 mirror=roomColor(start+rr*t,face,t,yard,tall)*(state.x+state.y*.8);
    // Cilalı zemin en parlak, beyaz emaye onu izler, koyu boya daha mat.
    float value=dot(paint.rgb,float3(.3,.59,.11));
    float polish=n.y>.9 && local.y<.1?.62:lerp(.20,.46,smoothstep(.25,.75,value));
    if(yard>.5)polish*=.62;
    float rim=1.-saturate(-dot(v,n));
    float fresnel=.16+.84*rim*rim*rim*rim;
    // Karo karo değişen cila: yansıma tek parça ayna gibi durmaz.
    float slab=hash21(floor(face2*.5)+3.);
    float amount=polish*fresnel*(.80+.24*slab)*(.90+.18*mottle);
    c=lerp(c,mirror,saturate(amount));
    // Işık şeritlerinin parıltısı yüzeyin rengini silmeden üstüne biner.
    c+=max(mirror-.72,0.)*polish*(.35+.5*rim);
    c+=glint*polish*1.25*(.90+.18*mottle);
    return steps(c,tile);
 }
 float4 frag(V v):SV_Target {
    float3 n=normalize(cross(ddy(v.p),ddx(v.p)));
    float4 paint=v.paint;
    if(_Print>.5){
        float4 ink=tex2D(_MainTex,v.uv);
        if(_Print>1.5)clip(ink.a-.5);                 // kan, çatlak ve cesetler: kenarı kesik baskı
        paint=float4(ink.rgb,0.);
    }      // afiş ve kâğıtlar da odanın ışığını alır
    return float4(shadeDeck(v.p,n,_WorldSpaceCameraPos,paint),1.);
 }
 ENDCG
} }
}
