// Kask camı birleştirme (hud_maket_v2 adımlarının gerçek zamanlı karşılığı):
// HUD fıçı eğriliği (k=0,045), 1 px renk sapması, ışıma, kask kenarı kararması ve iç kenar parıltısı,
// çok hafif çapraz cam yansıması, tarama çizgileri ve hasar paraziti. Önçarpımlı "over" ile ekrana biner.
Shader "Hegemony/HudHelmet"
{
    Properties
    {
        [HideInInspector] _GlassStains ("Glass stains", 2D) = "clear" {}
        [HideInInspector] _Cracks ("Cracks", 2D) = "black" {}
        [HideInInspector] _Suit ("Suit", Vector) = (0,0,-1,0)
        _MainTex ("HUD", 2D) = "black" {}
        _K ("Eğrilik", Float) = 0.045
        _CornerBend ("Köşe kavisi", Float) = 0
        _Lip ("Vizör dudağı", Float) = 0
        _Aspect ("En/boy", Float) = 1.7778
        _Glitch ("Parazit", Float) = 0
        _FlipY ("Ters", Float) = 0
        [HideInInspector] _BootAge ("Boot", Float) = -1
        _Overlay ("Kask katmanı", Float) = 1
        _ScreenH ("Ekran yüksekliği", Float) = 1080
        _T ("Zaman", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        ZTest Always ZWrite Off Cull Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _GlassStains;
            sampler2D _Cracks;
            // Suit: worn level, level after repair, repair sweep (-1 idle), red pulse.
            float4 _Suit, _Impact; float _Fault, _CrackSide;
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float4 _GlassShift, _LightTint; float2 _LightBias;
            float _Reading, _BootAge, _MapOpening, _K, _CornerBend, _Lip, _Aspect, _Glitch, _FlipY, _Overlay, _ScreenH, _T;
            struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float3 srgb(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return GammaToLinearSpace(c);
            #endif
            }
            float4 over(float4 top, float4 acc) { return float4(top.rgb + acc.rgb * (1 - top.a), top.a + acc.a * (1 - top.a)); }
            float4 layer(float3 c255, float a) { return float4(srgb(c255 / 255.0) * a, a); }

            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;                       // uv.y = 0 ekranın altı
                float2 n = float2((uv.x - 0.5) * 2.0, (uv.y - 0.5) * 2.0 / _Aspect);
                float f = 1.0 + _K * dot(n, n);
                float2 s = float2(n.x * f * 0.5 + 0.5, n.y * f * _Aspect * 0.5 + 0.5);
                // Physical glass follows the visor, independent of electronic glitches.
                float4 stains = tex2D(_GlassStains, s);
                stains.rgb=lerp(stains.rgb,float3(.025,.14,.069)*stains.r,_GlassShift.w);
                stains.a *= _GlassShift.z * (1.0 - smoothstep(.96,1.0,max(abs(s.x-.5),abs(s.y-.5))*2.0));
                // The whole HUD lies on one concave cylinder, the same shape the world is bent to.
                // Horizontal limits stay pinned and vertical scale is 1 at the gauge centres.
                float2 screen = uv*2-1;
                float2 topPanel = screen * float2(1+.026*(1-screen.x*screen.x),1-.085*screen.x*screen.x);
                if (_CornerBend > 0.0) {
                    float slope = 4.0 * _CornerBend;
                    float ray = screen.x * slope;
                    float2 panel = float2(atan(ray) / atan(slope),
                        screen.y * sqrt((1.0 + .72 * slope * slope) / (1.0 + ray * ray)));
                    s = panel*.5+.5;
                }
                // hasar paraziti: bant bant yatay kayma
                float band = floor(uv.y * 54.0);
                float tick = floor(_T * 30.0);
                s.x += (hash(band + tick * 7.0) - 0.5) * 0.035 * _Glitch * step(0.55, hash(band * 3.1 + tick));
                if (_Reading > .5) s = topPanel*.5+.5;
                if (_FlipY > 0.5) s.y = 1.0 - s.y;
                // A stepped inner lip in all four corners, under the projected instruments.
                float2 inset=min(uv,1-uv)*float2(_Aspect,1)*1080;
                float cut=min(inset.x+inset.y*.64-156,inset.x*.32+inset.y-89);
                float notch=1-smoothstep(7,10,abs(inset.y-112));
                cut+=notch*11;
                // Upper and lower lip of the visor, deepest in the middle like the rim of a curved screen.
                float side=screen.x/.8;
                cut=min(cut,inset.y-_Lip*(1-side*side));
                float inside = step(0.0, s.x) * step(s.x, 1.0) * step(0.0, s.y) * step(s.y, 1.0);
                // No instrument is ever drawn over the frame.
                if (_Overlay > .5 && _Reading < .5) inside *= smoothstep(0,3,cut);

                // Animate only the projected map, leaving the visor and world stable.
                float blur = 0, sweep = 0;
                if (_MapOpening > 0) {
                    float progress = 1 - _MapOpening;
                    float extent = min(.87, 1160.0/(1080.0*_Aspect))*.5;
                    float height = .41*smoothstep(0,.23,progress);
                    float open = saturate((progress-.085)/.915);
                    float width = .002 + (extent+.016)*(1-pow(1-open,2));
                    float2 delta = abs(s-.5);
                    float vertical = 1-smoothstep(height,height+.007,delta.y);
                    float edge = delta.x-width;
                    inside *= vertical*(1-smoothstep(-.005,.005,edge))*smoothstep(0,.16,progress);
                    sweep = vertical*(1-smoothstep(.0008,.005,abs(edge)))*.68*(1-smoothstep(.72,1,progress));
                    blur = 3.6*(1-smoothstep(.14,1,progress));
                }
                float px = _MainTex_TexelSize.x * (.42 + 4.0 * _Glitch + 1.3 * _Suit.x);
                float4 c  = tex2Dlod(_MainTex, float4(s, 0, blur));
                float4 cr = tex2Dlod(_MainTex, float4(s + float2(px, 0), 0, blur));
                float4 cb = tex2Dlod(_MainTex, float4(s - float2(px, 0), 0, blur));
                float4 hud = float4(cr.r, c.g, cb.b, max(c.a, max(cr.a, cb.a)));
                float4 glow = (tex2Dlod(_MainTex, float4(s, 0, 2.5)) + tex2Dlod(_MainTex, float4(s, 0, 3.5))) * 0.5 * 0.40;
                float flick = 0.96 + 0.04 * hash(floor(_T * 24.0)) - 0.35 * _Glitch * hash(tick + 3.0);
                // A failing suit loses whole rows for a moment, then recovers.
                float lost = 1 - _Fault * .85 * step(.70, hash(floor(uv.y*27.0)*1.7 + tick));
                hud *= inside * flick * lost; glow *= inside * lost;
                hud = over(layer(float3(106,255,201),sweep),hud);

                float4 acc = float4(stains.rgb * stains.a, stains.a);
                float reflection = 0;
                // Bullet marks and cracks. Each texel appears once the damage passes its own level.
                float mended = step(0, _Suit.z) * step(uv.y, _Suit.z * 1.12);
                float worn = lerp(_Suit.x, _Suit.y, mended);
                if (max(_Suit.x, _Suit.y) > .001) {
                    float2 cuv = float2((uv.x-.5)*_CrackSide+.5, uv.y);
                    float3 mark = tex2Dlod(_Cracks, float4(cuv, 0, 0)).rgb;
                    float seen = step(mark.r, worn - .001) * step(.004, mark.g + mark.b);
                    float fresh = 1 - smoothstep(0, .09, worn - mark.r);
                    acc = over(layer(float3(3,6,8), mark.b * .8 * seen), acc);
                    acc = over(layer(float3(188,214,222) + 60*fresh, mark.g * (.5 + .22*worn) * seen), acc);
                    // Current jumps along the broken glass while the suit is failing.
                    acc = over(layer(float3(96,196,255), mark.g * seen * _Fault * step(.62, hash(floor(uv.x*31)+floor(uv.y*17)*7+tick)) * .9), acc);
                }
                if (_Suit.z >= 0) {
                    // Repair sweep: cold line with a plate grid that settles behind it.
                    float gap = _Suit.z * 1.12 - uv.y;
                    float2 cell = frac(float2(uv.x*_Aspect, uv.y)*26);
                    float grid = 1 - smoothstep(.04, .09, min(min(cell.x,1-cell.x), min(cell.y,1-cell.y)));
                    float border = smoothstep(.2, .85, length((uv-.5)*2));
                    float tail = step(0, gap) * (1 - smoothstep(0, .24, gap));
                    acc = over(layer(float3(72,176,255), tail * grid * (.10 + .34*border)), acc);
                    acc = over(layer(float3(176,228,255), (1 - smoothstep(.001, .006, abs(gap))) * (.22 + .5*border)), acc);
                }
                if (_Impact.z > 0) {
                    float2 away = (uv - _Impact.xy) * float2(_Aspect, 1);
                    float reach = length(away);
                    if (_Impact.w < .5) {
                        float ray = pow(abs(sin(atan2(away.y, away.x) * 4.5 + _Impact.x * 40)), 14);
                        float star = saturate(1 - reach / (.035 + .11 * ray * (1.3 - _Impact.z)));
                        acc = over(layer(float3(255,226,170), star * _Impact.z), acc);
                    } else acc = over(layer(float3(120,2,4), (1 - smoothstep(.02, .34, reach)) * .55 * _Impact.z), acc);
                }
                if (_Overlay > 0.5)
                {
                    float2 d = float2((uv.x - 0.5) / 0.62, (uv.y - 0.5) / 0.66);
                    float rr = length(d);
                    float v = smoothstep(.88,1.16,rr)*.66;
                    acc = over(layer(float3(4, 7, 9), v), acc);
                    float e = saturate(1.0 - abs(rr - 1.06) / 0.025) * 0.12;
                    acc = over(layer(float3(90, 150, 130), e), acc);
                    float shell=1-smoothstep(-1,1,cut);
                    float bevel=1-smoothstep(0,3,abs(cut+4));
                    float seam=1-smoothstep(0,2,abs(cut+16));
                    float plate=smoothstep(-48,-10,cut);
                    float3 metal=lerp(float3(5,10,15),float3(28,42,49),plate);
                    metal+=float3(21,40,42)*bevel;
                    metal*=1-.72*seam;
                    float slit=(1-smoothstep(1,2,abs(cut+10)))*step(37,inset.y)*step(inset.y,72);
                    metal+=float3(23,91,69)*slit;
                    acc=over(layer(metal,.96*shell),acc);
                    // Restrict the two moving highlights to the periphery.
                    float t = uv.y - .5 + _LightBias.y;
                    float center = .72 + _LightBias.x + t * (.22 + _LightBias.x*.33);
                    float dx = abs(uv.x - center) * _Aspect;
                    float wide = 1 - smoothstep(.035,.112,dx);
                    float thin = 1 - smoothstep(.004,.028,abs((uv.x-center)*_Aspect-.13));
                    float edge = smoothstep(.13,.44,length((uv-.5)*float2(_Aspect,1)));
                    reflection = (.007+.034*_LightTint.w)*edge*(wide+.68*thin);
                    reflection *= (1-saturate(hud.a))*(1-.7*stains.a);
                }
                float shade = smoothstep(.76,1.035,length((uv-.5)*float2(1.74,1.65)));
                acc = over(layer(float3(3,12,14),.29*shade*_Overlay),acc);
                // Low essence: red pulse, strongest at the rim so the aim stays clear.
                float rimRed = smoothstep(.2, 1.0, length((uv-.5)*float2(1.7,1.62)));
                acc = over(layer(float3(188,8,6), _Suit.w * (.06 + .44*rimRed)), acc);
                // Exposure is handled in the camera pass. Keep boot independent of glass shading.
                if (_BootAge >= 0) {
                    float exposure = smoothstep(5.5,21.8,_BootAge);
                    acc *= exposure;
                    acc.a += 1-exposure;
                    reflection = 0;
                    float activation = smoothstep(2.65,4.88,_BootAge)*(1-smoothstep(5.2,8.0,_BootAge));
                    float rowPos = lerp(-.1,1.1,saturate((_BootAge-2.65)/4.55));
                    float sweepLine = 1-smoothstep(.002,.048,abs(1-uv.y-rowPos));
                    float grille = .5+.5*sin(uv.y*_ScreenH*1.57);
                    acc = over(layer(float3(44,234,140),activation*(.042+.026*grille+.29*sweepLine)),acc);
                }
                // The page alone uses curved UVs. Dim every framebuffer pixel, even outside "inside".
                if(_Reading>.5){
                    acc=float4(.002,.006,.011,.82);
                    reflection=0;
                }
                acc = over(glow, acc);
                acc = over(hud, acc);
                // tarama çizgileri: 1080p'de 3 pikselde bir
                float step3 = max(1.0, round(3.0 * _ScreenH / 1080.0));
                float row = floor(uv.y * _ScreenH);
                float scan = (fmod(row, step3) < max(1.0, step3 / 3.0)) ? 26.0 / 255.0 : 0.0;
                acc = over(float4(0, 0, 0, scan), acc);
                return over(layer(_LightTint.rgb*255, reflection), acc);
            }
            ENDCG
        }
    }
}
