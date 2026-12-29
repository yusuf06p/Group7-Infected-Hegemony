Shader "Hegemony/HallKit" {
Properties {
 _Shutter("Roller",Float)=0
 _MessDeck("Western rooms",Float)=0
 _Loyalty("Assembly floor",Float)=0
 _WestFloor("West service deck",Float)=0
 _DockFloor("Freight deck",Float)=0
 _Leak("Liquid",Float)=0
 _Supply("Circuit",Float)=1
 _Cold("Cold room",Float)=0
 _DormFloor("Bunk room floor",Float)=0
}
SubShader { Tags { "RenderType"="Opaque" } Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "../RifleLight.cginc"
 #include "EssenceFlow.cginc"
 float _Shutter,_DockFloor,_Leak,_WestFloor,_Loyalty,_MessDeck;
 float _Supply, _Cold, _DormFloor;
 struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float4 paint:COLOR;};
 V vert(appdata_full a){
    V o;o.pos=UnityObjectToClipPos(a.vertex);
    o.p=mul(unity_ObjectToWorld,a.vertex).xyz;
    o.paint=a.color;
    return o;
 }
 float grain(float2 p){return frac(sin(dot(p,float2(19.27,73.19)))*1458.17);}
 float4 frag(V v):SV_Target {
    float3 p=v.p;
    if(_Shutter>.5)clip(4.-p.y);
    float3 n=normalize(cross(ddy(p),ddx(p)));
    n*=dot(n,_WorldSpaceCameraPos-p)<0?-1:1;
    float3 a=abs(n);
    float2 pixel=floor((a.y>.7?p.xz:a.x>.7?p.zy:p.xy)*64);
    float g=grain(pixel),mottle=grain(floor(pixel/7));
    float wear=.89+.16*g+.08*mottle;
    if(g<.095 && mottle<.11)wear*=.52;
    float f=.6+.22*dot(n,normalize(float3(-.35,.8,-.48)));
    float3 lit=float3(.87,.96,1.09)*f;
    if(p.y>12)lit+=.21;
    if(_Cold<.5 && p.z>38 && p.z<41)lit+=float3(.008,.165,.009)*saturate(1-abs(p.y-3)*.4);
    float3 c=v.paint.rgb*wear*lit;
    if(p.y<0){
        float t=smoothstep(0,7.95,-p.y);
        c*=1-t;
        c+=float3(.07,.18,.25)*saturate(1-abs(p.y+.35)*1.45);
        c+=float3(.12,.058,.23)*t*t*saturate(1-length(p.xz-float2(0,56))*.15);
    }
    if(_Cold>.5){
        float crust=grain(floor(pixel/19))*.27+mottle*.22+g*.11;
        if(_Cold>1.5){
            float2 tile=frac(pixel/64)*64;
            float2 d=min(tile,64-tile);
            float seam=min(d.x,d.y);
            float tread=step(.67,frac((pixel.x+pixel.y)*.125))*step(.38,frac((pixel.x-pixel.y)*.0625));
            c=float3(.156,.211,.284)*wear*(.93+tread*.22);
            if(seam<2)c*=seam<1?.38:1.33;
            if(length(d-5)<1.8)c*=.39;
            float wall=min(5-abs(p.x-25),4-abs(p.z-42));
            crust+=.39*saturate(1.45-wall)+.14*saturate(1-seam*.16);
        }else{
            c*=float3(.72,.87,.99);
            crust+=.26*saturate(1.1-p.y)+.13*step(.87,a.y);
        }
        c=lerp(c,float3(.55,.703,.8)*wear,smoothstep(.475,.81,crust)*.86);
    }
    if(v.paint.a>.5 && _Cold<1.5)c=v.paint.rgb*(p.y>12?.81:1);
    if(_MessDeck>.5){
        float2 uv=pixel/64.;
        float2 local=uv-float2(-23.,56.);
        float2 tile=abs(frac(uv)-.5);
        float seam=max(tile.x,tile.y);
        if(uv.y>70.){
            c=float3(.232,.27,.314)*wear;
            c*=seam>.477 ? .46 : 1.;
            float stripe=abs(abs(uv.y-75.)-1.26);
            if(stripe<.138 && frac((uv.x+uv.y)*1.71)<.5)c=float3(.76,.48,.115)*wear;
            c+=float3(.24,.101,.013)*saturate(1.-length(uv-float2(-35.,75.))*.56);
        }else{
            c=float3(.368,.41,.429)*wear*(.87+.14*grain(floor(uv)));
            if(seam>.485)c*=.36;
            if(abs(abs(local.x)-2.36)<.078)c=float3(.426,.118,.148)*wear;
            float2 distTable=abs(uv-float2(uv.x < -23. ? -28. : -18.25,clamp(floor((uv.y+2.5)/5.)*5.,50.,60.)));
            c*=.52+.48*smoothstep(-.32,.39,max(distTable.x-2.,distTable.y-.8));
            c*=.58+.42*smoothstep(0.,1.42,min(9.-abs(local.x),10.-abs(local.y)));
        }
    }
    if(_Loyalty>.5){
        float2 uv=pixel/64.-float2(-23.,75.);
        float2 slab=abs(frac(uv/float2(1.75,1.5))-.5);
        float seam=max(slab.x,slab.y);
        c=float3(.232,.243,.287)*wear*(seam>.489 ? .4 : 1.);
        float aisle=abs(uv.y);
        if(aisle<1.59){
            c=float3(.37,.064,.088)*(.8+.27*g+.11*mottle);
            if(abs(aisle-1.46)<.026 || abs(aisle-1.37)<.014)c=float3(.73,.52,.29)*wear;
        }
        float row=abs(frac((uv.x+4.56)/1.746+.5)-.5);
        float bench=step(-5.12,uv.x)*step(uv.x,3.)*step(abs(aisle-3.87),1.86);
        c*=1.-.54*bench*(1.-smoothstep(.07,.34,row));
        c*=.48+.52*smoothstep(0.,1.55,min(7.-abs(uv.x),9.-aisle));
        c+=float3(.19,.098,.036)*saturate(1.-length((uv-float2(5.54,0.))*float2(.5,.35)));
    }
    if(_WestFloor>.5){
        float2 uv=pixel/64.;
        float2 joint=abs(frac((uv-float2(0,87))/float2(2.,1.5))-.5)*float2(128.,96.);
        float side=abs(uv.y-87.);
        float plate=.84+.18*grain(floor((uv-float2(0,87))/float2(2.,1.5)));
        c=float3(.206,.257,.311)*wear*plate;
        if(joint.x>62. || joint.y>46.)c*=.42;
        if(side>1.68 && side<2.15)c*=frac(uv.x*7.)<.35 ? .31 : .71;
        float2 turn=float2(uv.x+19.,uv.y-87.);
        float lane=turn.x<0. && turn.y>0. ? length(turn) : abs(max(-turn.x,turn.y));
        if(abs(lane-.94)<.052 && g+.34*mottle>.24)c=float3(.84,.56,.17)*wear;
        if(uv.x> -16. && abs(uv.y-87.)<.38 && abs(frac((uv.x-abs(turn.y))/3.)-.5)<.035)c=float3(.71,.51,.167)*wear;
        float lamp=saturate(1.-abs(frac((uv.x+1.)*.25)-.5)*2.);
        c*=.68+.36*lamp;
    }
    if(_DockFloor>.5){
        float2 cell=frac(pixel/128.)*128.;
        float2 edge=min(cell,128.-cell);
        float seam=min(edge.x,edge.y);
        float steel=.84+.19*grain(floor(pixel/128.));
        c=float3(.208,.259,.307)*wear*steel;
        if(seam<2.)c*=seam < 1.0 ? .34 : 1.28;
        if(length(edge-6.)<2.1)c*=.45;
        float2 uv=pixel/64.;
        float lane=abs(uv.y-86.875);
        float stripe=min(abs(lane-1.03),abs(abs(uv.x-28.)-1.61));
        if(stripe<.06 && (abs(lane-1.03)<.06 || uv.y<86.) && g+.46*mottle>.36)
            c=float3(.79,.53,.163)*wear;
        if(abs(lane-.67)<.095 && mottle>.23)c*=.65;
        if(uv.x< -3.9 && abs(uv.y-87.)<3. && frac((uv.x+uv.y)*1.42)<.49)c=lerp(c,float3(.82,.52,.11),.65*wear);
        c*=.62+.38*smoothstep(0.,1.6,min(20.-abs(p.x-14.),8.-abs(p.z-88.)));
        c+=float3(.25,.105,.013)*saturate(1.-length(uv-float2(19.92,89.))*.55);
    }
    if(_Leak>.5){
        float2 impact=float2(24.,p.z<54.5?51.58:57.42);
        return float4(EssenceFlow(p,impact,v.paint.rgb,mottle),1);
    }
    if(_DormFloor>.5){
        float2 seam=abs(frac(pixel/float2(64,96))-.5)*float2(64,96);
        float patch=grain(floor(pixel/float2(64,96)));
        c=float3(.24,.276,.29)*wear*(.67+.29*patch);
        if(seam.x>30.5 || seam.y>46.5)c*=.39;
        if(seam.x<28 && seam.y<43)c*=.86+.11*step(.46,frac((pixel.x+pixel.y)*.125));
        float2 bed=abs(abs(p.xz-float2(39,67.5))-float2(2,3.5));
        c*=.29+.71*smoothstep(0,.65,max(bed.x-.5,bed.y-.98));
    }
    if(p.x>34.27 && p.x<44 && p.z>62 && p.z<74 && p.y<2.61){
        float warm=saturate(1-distance(p,float3(43,1,68))*.54);
        float lamp=saturate(1-abs(abs(p.z-68)-3.4)*.32);
        c*=float3(.44,.51,.62)+lamp*.22;
        c+=float3(.52,.215,.032)*warm*warm*wear;
    }
    if(p.x>14. && p.x<34. && p.z>46. && p.z<62. && p.y<3.8){
        float2 tank=float2(clamp(18.+6.*floor((p.x-15.)/6.),18.,30.),p.z<54.5?50.:59.);
        float broken=1.-step(2.,abs(tank.x-24.));
        float3 delta=p-float3(tank.x,lerp(1.35,.57,broken),tank.y);
        float intensity=saturate(1.-length(delta*float3(.48,.75,.48)));
        c+=float3(.48,.206,.026)*intensity*(.95+.05*sin(_Time.y*2.+tank.x));
    }
    return float4(c*(lerp(float3(.17,.24,.34),float3(1,1,1),_Supply)+RifleLight(p)),1);
 }
 ENDCG
} }
}
