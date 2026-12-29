Shader "Hidden/Fener/NightVision" {
Properties { _MainTex("Scene",2D)="black"{} }
SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 float _Curve;
 // Inner wall of a shallow cylinder. Scale is 1 in the centre, larger toward the sides.
 // Stays inside the source image, so no empty border can appear.
 float2 bend(float2 uv){
    if(_Curve<.001)return uv;
    float2 q=uv*2-1;
    float ray=q.x*_Curve;
    return float2(atan(ray)/_Curve,q.y/sqrt(1+ray*ray))*.5+.5;
 }
 // Catmull-Rom in five taps. Bilinear alone would soften the pixel textures.
 float3 crisp(float2 uv){
    if(_Curve<.001)return tex2D(_MainTex,uv).rgb;
    float2 size=_MainTex_TexelSize.zw, texel=abs(_MainTex_TexelSize.xy);
    float2 at=uv*size, mid=floor(at-.5)+.5, f=at-mid;
    float2 w0=f*(-.5+f*(1-.5*f)), w1=1+f*f*(-2.5+1.5*f), w2=f*(.5+f*(2-1.5*f)), w3=f*f*(-.5+.5*f);
    float2 w12=w1+w2, p0=(mid-1)*texel, p3=(mid+2)*texel, p12=(mid+w2/w12)*texel;
    float4 sum=float4(tex2D(_MainTex,p12).rgb,1)*(w12.x*w12.y);
    sum+=float4(tex2D(_MainTex,float2(p12.x,p0.y)).rgb,1)*(w12.x*w0.y);
    sum+=float4(tex2D(_MainTex,float2(p0.x,p12.y)).rgb,1)*(w0.x*w12.y);
    sum+=float4(tex2D(_MainTex,float2(p3.x,p12.y)).rgb,1)*(w3.x*w12.y);
    sum+=float4(tex2D(_MainTex,float2(p12.x,p3.y)).rgb,1)*(w12.x*w3.y);
    return saturate(sum.rgb/sum.a);
 }
 ENDCG
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 float _Gain, _Dark, _Startup, _Exposure;
 float3 _Dash;
 float4 frag(v2f_img i):SV_Target {
    float2 uv=bend(i.uv);
    float3 src=crisp(uv);
    // Motion smear. The aiming area stays sharp, the smear grows toward the rim.
    // x: side thrust pans, y: forward thrust stretches outward, z: air jump pulls downward.
    if(dot(_Dash,_Dash)>.00001){
        float2 offset=uv-.5;
        float edge=smoothstep(.07,.47,length(offset));
        float2 trail=(offset*_Dash.y*.15+float2(-_Dash.x*.055,_Dash.z*.045))*edge;
        float3 sum=src*1.5;
        float total=1.5;
        [unroll] for(int k=1;k<=10;k++){
            float w=1-k*.055;
            sum+=tex2Dlod(_MainTex,float4(saturate(uv-trail*(k*.1)),0,0)).rgb*w;
            total+=w;
        }
        src=sum/total;
    }
    if(_Gain<=0 && _Dark<=0)return float4(src*_Exposure,1);
    float2 px=floor(i.uv*_ScreenParams.xy*.5);
    float noise=frac(sin(dot(px,float2(13.19,78.23))+floor(_Time.y*12))*43758.5453);
    float lum=dot(src,float3(.28,.59,.13));
    float3 unlit=src*lerp(float3(.10,.16,.26),float3(.68,.78,.91),smoothstep(.19,.72,lum));
    float3 baseColor=lerp(src,unlit,_Dark);
    float2 d=(i.uv-.5)*float2(1.36,1.10);
    float2 stepUV=abs(_MainTex_TexelSize.xy)*2;
    float3 nearby=tex2D(_MainTex,uv+stepUV).rgb+tex2D(_MainTex,uv-stepUV).rgb
                 +tex2D(_MainTex,uv+float2(stepUV.x,-stepUV.y)).rgb
                 +tex2D(_MainTex,uv+float2(-stepUV.x,stepUV.y)).rgb;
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
 // Bend only. Used before the weapon is drawn into the dark and night vision image.
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment only
 float4 only(v2f_img i):SV_Target { return float4(crisp(bend(i.uv)),1); }
 ENDCG
 }
}
}
