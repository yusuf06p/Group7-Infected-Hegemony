#ifndef HEGEMONY_DECK_LIGHT
#define HEGEMONY_DECK_LIGHT
// Kat 02 karakterleri, cesetleri ve kanı: bulundukları odanın ışığını ve rengini alır. Zemin katta _DeckOn 0, renk değişmez.
#include "RifleLight.cginc"
float _DeckOn,_DeckVision;
float4 _DeckRoom[12],_DeckLamps[40],_DeckTints[40],_FlashPoint;
float3 DeckLight(float3 world){
    if(_DeckOn<.5 || world.y<23.5)return float3(1.,1.,1.);
    float3 p=(floor(world*24.)+.5)/24.;          // ışık da piksel piksel değişir
    float2 grid=float2(floor(p.x/16.+.5),floor((p.z-28.)/16.+.5));
    int room=int(clamp(grid.x+1.,0.,3.)+clamp(grid.y,0.,2.)*4.+.5);
    float4 state=p.z<68.2?_DeckRoom[room]:float4(.62,.16,0.,1.);
    float3 glow=float3(.95,1.,1.05)*state.x+float3(.62,.86,1.25)*(state.y+.015)+float3(.62,.62,.62)*_DeckVision;
    for(int k=0;k<40;k++){
        float4 lamp=_DeckLamps[k],tint=_DeckTints[k];
        if(lamp.w<=0. || abs(tint.w-float(room))>.5)continue;
        float3 d=lamp.xyz-p;
        float dd=dot(d,d),fall=saturate(1.-dd/(lamp.w*lamp.w));
        glow+=tint.rgb*fall*fall/(1.+dd*.10)*.72;
    }
    float3 shot=_FlashPoint.xyz-p;
    float sd=dot(shot,shot);
    glow+=float3(1.,.55,.26)*_FlashPoint.w*.55*saturate(1.-sd/90.)/(1.+sd*.16)+RifleLight(p);
    return min(glow,float3(1.15,1.15,1.15));
}
#endif
