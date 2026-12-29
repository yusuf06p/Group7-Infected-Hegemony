Shader "Hidden/Port/RifleBody" {
 Properties {
    _MainTex ("Original 4 poses",2D)="white"{}
    _Tail ("Extended sleeves",2D)="white"{}
    _Hand ("Room light",Vector)=(1,1,1,1)
 }
 SubShader { Pass {
 Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Tail;
 float _ShotAge;
 float4 _Hand;
 float4 frag(v2f_img i):SV_Target {
    // One original pose is 344 x 314. The lower sleeve extension is from the port atlas.
    float2 p=float2(i.uv.x,1.-i.uv.y)*float2(344.,396.);
    float2 q=floor(p)+.5;
    float2 uv=float2(q.x/1376.,1.-q.y/314.);
    float4 base=tex2D(_MainTex,uv);
    float4 blast=tex2D(_MainTex,uv+float2(.25,0));
    float4 sparks=tex2D(_MainTex,uv+float2(.5,0));
    float4 tail=tex2D(_Tail,float2(min(p.x*198./344.,196.5)/796.,1.-p.y/396.));
    // Only the muzzle region of each firing pose is used. The moving case
    // and the baked post-fire vapor have their own independent timelines.
    float4 c=base;
    if(_ShotAge<.058 && q.x<220. && q.y<202.)c=blast;
    else if(_ShotAge<.106 && (q.x<79. || q.y<77.) && q.y<161. && q.x<178.)c=sparks;
    if(p.y>309.)c=lerp(c,tail,saturate((p.y-309.)/5.));
    float hot=saturate(1.-_ShotAge/.143);
    float rail=saturate((min(base.r,base.b)-base.g)*5.5)*step(q.y,242.)*step(103.,q.x);
    float rim=saturate(1.-length(q-float2(99,104))/133.);
    c.rgb*=lerp(_Hand.rgb,float3(1.,1.,1.),saturate(hot*1.4));      // odanın ışığı, ateş ederken namlu alevi
    c.rgb+=float3(.53,.13,.9)*rail*(.19+hot*.95);
    c.rgb+=hot*(float3(.51,.29,.04)*rim*rim+float3(.105,.026,.17)*saturate(1.-abs(q.y-.68*q.x-19.)/74.));
    return c;
 }
 ENDCG
 } }
}
