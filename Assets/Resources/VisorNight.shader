Shader "Hidden/Fener/NightVision" {
Properties { _MainTex("Scene",2D)="black"{} }
SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 float _Gain, _Dark, _Startup, _Exposure;
 float4 frag(v2f_img i):SV_Target {
    float3 src=tex2D(_MainTex,i.uv).rgb;
    if(_Gain<=0 && _Dark<=0)return float4(src*_Exposure,1);
    float2 px=floor(i.uv*_ScreenParams.xy*.5);
    float noise=frac(sin(dot(px,float2(13.19,78.23))+floor(_Time.y*12))*43758.5453);
    float lum=dot(src,float3(.28,.59,.13));
    float3 unlit=src*lerp(float3(.10,.16,.26),float3(.68,.78,.91),smoothstep(.19,.72,lum));
    float3 baseColor=lerp(src,unlit,_Dark);
    float2 d=(i.uv-.5)*float2(1.36,1.10);
    float2 stepUV=abs(_MainTex_TexelSize.xy)*2;
    float3 nearby=tex2D(_MainTex,i.uv+stepUV).rgb+tex2D(_MainTex,i.uv-stepUV).rgb
                 +tex2D(_MainTex,i.uv+float2(stepUV.x,-stepUV.y)).rgb
                 +tex2D(_MainTex,i.uv+float2(-stepUV.x,stepUV.y)).rgb;
    float local=dot(nearby,float3(.07,.1475,.0325));
    float detail=clamp(lum-local,-.075,.075);
    float darks=max(0,lum-.018+detail*.56);
    float value=darks/(darks+.155);
    float rim=smoothstep(.21,.78,length(d));
    float grain=(noise-.5)*.028;
    float3 tubes=lerp(float3(.004,.013,.013),float3(.34,.96,.64),value);
    tubes+=float3(.49,.19,.39)*smoothstep(.65,.89,value);
    tubes=(tubes+grain)*(1-.61*rim);
    // Every pixel changes mode together. The horizontal bands only texture startup.
    float3 image=lerp(baseColor,tubes,smoothstep(0,1,_Gain));
    if(_Startup>0 && _Startup<1){
        float envelope=smoothstep(0,.14,_Startup)*(1-smoothstep(.23,1,_Startup));
        float rows=frac(i.uv.y*156+_Startup*1.4);
        float fine=1-smoothstep(.14,.32,rows);
        float band=sin(i.uv.y*61+_Startup*12);
        image*=1+envelope*(.045*band-.19*fine);
        image+=float3(.007,.037,.019)*envelope*(1-fine);
    }
    return float4(image,1);
 }
 ENDCG
 }
}
}
