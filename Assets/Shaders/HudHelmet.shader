// Kask camı birleştirme (hud_maket_v2 adımlarının gerçek zamanlı karşılığı):
// HUD fıçı eğriliği (k=0,045), 1 px renk sapması, ışıma, kask kenarı kararması ve iç kenar parıltısı,
// çok hafif çapraz cam yansıması, tarama çizgileri ve hasar paraziti. Önçarpımlı "over" ile ekrana biner.
Shader "Hegemony/HudHelmet"
{
    Properties
    {
        [HideInInspector] _GlassStains ("Glass stains", 2D) = "clear" {}
        _MainTex ("HUD", 2D) = "black" {}
        _K ("Eğrilik", Float) = 0.045
        _CornerBend ("Köşe kavisi", Float) = 0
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
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float4 _GlassShift, _LightTint; float2 _LightBias;
            float _Reading, _BootAge, _MapOpening, _K, _CornerBend, _Aspect, _Glitch, _FlipY, _Overlay, _ScreenH, _T;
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
                float rim = smoothstep(.24,.87,length(n));
                s += rim * _GlassShift.xy;
                // Physical glass follows the visor, independent of electronic glitches.
                float4 stains = tex2D(_GlassStains, s);
                stains.rgb=lerp(stains.rgb,float3(.025,.14,.069)*stains.r,_GlassShift.w);
                stains.a *= _GlassShift.z * (1.0 - smoothstep(.96,1.0,max(abs(s.x-.5),abs(s.y-.5))*2.0));
                // Ray onto the inner wall of a shallow cylindrical visor.
                // Pin the horizontal limits and set vertical scale at the gauge centres.
                if (_CornerBend > 0.0) {
                    float2 q = uv * 2.0 - 1.0;
                    float radiusSlope = 4.0 * _CornerBend;
                    float ray = q.x * radiusSlope;
                    float2 panel = float2(atan(ray) / atan(radiusSlope),
                        q.y * sqrt((1.0 + .60 * radiusSlope * radiusSlope) / (1.0 + ray * ray)));
                    float weight = smoothstep(.15,.62,abs(q.x)) * saturate(_CornerBend / .145);
                    s += .5 * weight * (panel - q * f);
                }
                // Keep central text on the inside of the visor. The side gauges retain their own profile.
                float2 screen = uv*2-1;
                float upper = (_FlipY>.5 ? -screen.y : screen.y);
                float upperWeight = max(1-smoothstep(.51,.74,abs(screen.x)),smoothstep(.0,.68,upper)) * saturate(_CornerBend/.145);
                float2 topPanel = screen * float2(1+.026*(1-screen.x*screen.x),1-.085*screen.x*screen.x);
                s = lerp(s,topPanel*.5+.5,upperWeight);
                // hasar paraziti: bant bant yatay kayma
                float band = floor(uv.y * 54.0);
                float tick = floor(_T * 30.0);
                s.x += (hash(band + tick * 7.0) - 0.5) * 0.035 * _Glitch * step(0.55, hash(band * 3.1 + tick));
                if (_Reading > .5) s = topPanel*.5+.5;
                if (_FlipY > 0.5) s.y = 1.0 - s.y;
                float inside = step(0.0, s.x) * step(s.x, 1.0) * step(0.0, s.y) * step(s.y, 1.0);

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
                float px = _MainTex_TexelSize.x * (.42 + 4.0 * _Glitch);
                float4 c  = tex2Dlod(_MainTex, float4(s, 0, blur));
                float4 cr = tex2Dlod(_MainTex, float4(s + float2(px, 0), 0, blur));
                float4 cb = tex2Dlod(_MainTex, float4(s - float2(px, 0), 0, blur));
                float4 hud = float4(cr.r, c.g, cb.b, max(c.a, max(cr.a, cb.a)));
                float4 glow = (tex2Dlod(_MainTex, float4(s, 0, 2.5)) + tex2Dlod(_MainTex, float4(s, 0, 3.5))) * 0.5 * 0.40;
                float flick = 0.96 + 0.04 * hash(floor(_T * 24.0)) - 0.35 * _Glitch * hash(tick + 3.0);
                hud *= inside * flick; glow *= inside;
                hud = over(layer(float3(106,255,201),sweep),hud);

                float4 acc = float4(stains.rgb * stains.a, stains.a);
                float reflection = 0;
                if (_Overlay > 0.5)
                {
                    float2 d = float2((uv.x - 0.5) / 0.62, (uv.y - 0.5) / 0.66);
                    float rr = length(d);
                    float v = smoothstep(.88,1.16,rr)*.66;
                    acc = over(layer(float3(4, 7, 9), v), acc);
                    float e = saturate(1.0 - abs(rr - 1.06) / 0.025) * 0.12;
                    acc = over(layer(float3(90, 150, 130), e), acc);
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
