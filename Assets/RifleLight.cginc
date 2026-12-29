#ifndef HEGEMONY_RIFLE_LIGHT
#define HEGEMONY_RIFLE_LIGHT
float4 _RiflePoint, _RifleCore, _AmberPoint, _WatcherCore;
float3 RifleLight(float3 world){
    float3 delta=_AmberPoint.xyz-world;
    float radius2=dot(delta,delta);
    float3 amber=float3(1.,.38,.045)*_AmberPoint.w*saturate(1.-radius2/31.)/(1.+radius2*.65);
    float3 wd=_WatcherCore.xyz-world;
    float w2=dot(wd,wd);
    amber+=float3(.56,.08,1.)*_WatcherCore.w*saturate(1.-w2/16.)/(1.+w2);
    if(_RifleCore.w<=0.)return amber;
    float3 a=_RiflePoint.xyz-world;
    float3 b=_RifleCore.xyz-world;
    float d=dot(a,a), e=dot(b,b);
    float hot=_RiflePoint.w*saturate(1.-d/26.)/(1.+d*1.75);
    float violet=_RifleCore.w*saturate(1.-e/17.)/(1.+e*1.35);
    return amber+float3(1.,.63,.09)*hot+float3(.59,.095,1.)*violet;
}
#endif
