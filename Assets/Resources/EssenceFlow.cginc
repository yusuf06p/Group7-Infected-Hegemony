float3 EssenceFlow(float3 world,float2 impact,float3 tint,float patches){
    // Quantized ripples near the spill, quieter reflections toward the edges.
    float3 q=floor(world*52.)/52.;
    float dist=length(q.xz-impact);
    float time=floor(_Time.y*10.)*.1;
    float phase=dist*33.-time*5.+patches*1.7;
    float ripple=sin(phase)*saturate(1.-dist*1.35);
    float glint=step(.78,sin(q.z*65.+sin(q.x*12.+time)+patches*2.))*step(.57,patches);
    float3 c=tint*(.82+.16*patches+.10*ripple);
    c+=float3(.23,.24,.12)*(glint+step(.64,ripple));
    return c;
}
