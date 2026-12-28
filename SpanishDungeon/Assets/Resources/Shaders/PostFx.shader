// Luz volumétrica y acabado de imagen (lo maneja PostFx.cs):
//  0 Volumen   haces de sol/luna con sombra + halos de los puntos de luz (rgb) y oclusión ambiental (a)
//  1 Suavizado respetando los bordes de la escena
//  2 Bloom: se queda con lo muy brillante     3 Bloom: reducir     4 Bloom: ampliar
//  5 Composición y color     6 Suavizado de dientes de sierra (FXAA)
Shader "Hidden/SpanishDungeon/PostFx"
{
    Properties { _MainTex ("", 2D) = "white" {} }

    CGINCLUDE
    #include "UnityCG.cginc"
    #pragma target 3.0

    sampler2D _MainTex; float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _CameraDepthTexture_TexelSize;

    // Esquinas de la pantalla en el mundo, en el plano cercano y en el lejano
    float3 _NearO, _NearX, _NearY, _FarO, _FarX, _FarY;
    float3 _ClipInfo;                 // cerca, lejos, 1 si la cámara es ortográfica

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

    // Fracción 0..1 del segmento cerca-lejos en la que está la superficie visible
    float RayT (float2 uv)
    {
        float d = SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0));
        #if defined(UNITY_REVERSED_Z)
        d = 1.0 - d;
        #endif
        float n = _ClipInfo.x, f = _ClipInfo.y;
        float persp = (n * f / (f - d * (f - n)) - n) / (f - n);
        return lerp(persp, d, _ClipInfo.z);
    }
    float3 NearP (float2 uv) { return _NearO + _NearX * uv.x + _NearY * uv.y; }
    float3 FarP (float2 uv) { return _FarO + _FarX * uv.x + _FarY * uv.y; }
    float3 WorldP (float2 uv) { return lerp(NearP(uv), FarP(uv), RayT(uv)); }
    float Grain (float2 px) { return frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))); }
    float Luma (float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0: volumen y oclusión
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #define STEPS 16
            #define MAX_LAMPS 8
            sampler2D _SunDepth, _BeamNoise;
            float4x4 _SunMatrix;
            float3 _SunRight, _SunUp, _SunColor;
            float3 _VolMin, _VolMax;
            float4 _VolParams;            // densidad, contraste de haces, tiempo, oclusión
            float4 _Lamps[MAX_LAMPS];     // posición, alcance
            float4 _LampColors[MAX_LAMPS];
            float _LampCount;

            float SunVisible (float3 p)
            {
                float3 s = mul(_SunMatrix, float4(p, 1)).xyz;
                if (any(s.xy < 0.0) || any(s.xy > 1.0)) return 1.0;
                float d = tex2Dlod(_SunDepth, float4(s.xy, 0, 0)).r;
                #if defined(UNITY_REVERSED_Z)
                d = 1.0 - d;
                #endif
                return s.z < d + 0.002 ? 1.0 : 0.0;
            }

            float Beams (float3 p)
            {
                float2 q = float2(dot(p, _SunRight), dot(p, _SunUp));
                float n = tex2Dlod(_BeamNoise, float4(q * 0.075 + float2(_VolParams.z * 0.006, 0), 0, 0)).r * 0.65
                        + tex2Dlod(_BeamNoise, float4(q * 0.19 - float2(_VolParams.z * 0.009, 0.3), 0, 0)).r * 0.35;
                return lerp(1.0, smoothstep(0.46, 0.66, n) * 2.4, _VolParams.y);
            }

            float Occlusion (float2 uv, float2 px, float3 p, float t)
            {
                float2 e = _CameraDepthTexture_TexelSize.xy * 1.5;
                float3 r = WorldP(uv + float2(e.x, 0)) - p, l = p - WorldP(uv - float2(e.x, 0));
                float3 u = WorldP(uv + float2(0, e.y)) - p, d = p - WorldP(uv - float2(0, e.y));
                float3 dx = dot(r, r) < dot(l, l) ? r : l;
                float3 dy = dot(u, u) < dot(d, d) ? u : d;
                float3 n = normalize(cross(dy, dx));
                float3 toCam = NearP(uv) - FarP(uv);
                if (dot(n, toCam) < 0.0) n = -n;

                const float R = 0.55;
                float2 rad = R / float2(length(lerp(_NearX, _FarX, t)), length(lerp(_NearY, _FarY, t)));
                float a = Grain(px) * 6.2832, sum = 0.0;
                [loop] for (int i = 0; i < 8; i++)
                {
                    float k = (i + 0.5) / 8.0;
                    float s, c; sincos(a + i * 2.4, s, c);
                    float3 v = WorldP(uv + float2(c, s) * rad * k) - p;
                    float vv = dot(v, v);
                    sum += max(0.0, dot(v, n) - 0.03) / (vv + 0.02) * saturate(1.0 - vv / (R * R * 1.6)) * 0.45;
                }
                return saturate(1.0 - sum / 8.0 * 1.9);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 px = floor(i.uv * _ScreenParams.xy);
                float t = RayT(i.uv);
                float3 a = NearP(i.uv), b = FarP(i.uv);
                float len = length(b - a);
                float3 dir = (b - a) / len;
                dir = abs(dir) < 1e-4 ? 1e-4 : dir;
                float hit = t * len;

                // Tramo del rayo dentro del aire de la sala
                float3 t0 = (_VolMin - a) / dir, t1 = (_VolMax - a) / dir;
                float3 lo = min(t0, t1), hi = max(t0, t1);
                float enter = max(0.0, max(lo.x, max(lo.y, lo.z)));
                float leave = min(hit, min(hi.x, min(hi.y, hi.z)));

                float3 light = 0.0;
                if (leave > enter && _VolParams.x > 0.0)
                {
                    float ds = (leave - enter) / STEPS, sum = 0.0, h = _VolMax.y - _VolMin.y;
                    float3 p = a + dir * (enter + ds * Grain(px));
                    [loop] for (int s = 0; s < STEPS; s++)
                    {
                        float2 edge = min(p.xz - _VolMin.xz, _VolMax.xz - p.xz);
                        float dens = saturate(min(edge.x, edge.y) * 0.6) * saturate((_VolMax.y - p.y) / h * 1.3);
                        if (dens > 0.0) sum += dens * SunVisible(p) * Beams(p);
                        p += dir * ds;
                    }
                    light = _SunColor * sum * ds * _VolParams.x;
                }

                // Puntos de luz: integral exacta de 1/distancia² a lo largo del rayo hasta la superficie
                [loop] for (int j = 0; j < MAX_LAMPS; j++)
                {
                    if (j >= _LampCount) break;
                    float3 q = _Lamps[j].xyz - a;
                    float m = dot(q, dir), d2 = max(dot(q, q) - m * m, 0.0), R = _Lamps[j].w;
                    float win = saturate(1.0 - d2 / (R * R));
                    float hh = sqrt(d2 + 0.03);
                    light += _LampColors[j].rgb * win * win * (atan((hit - m) / hh) + atan(m / hh)) / hh;
                }

                float ao = 1.0;
                if (_VolParams.w > 0.0 && hit < 70.0) ao = lerp(1.0, Occlusion(i.uv, px, a + dir * hit, t), _VolParams.w);
                return float4(light, ao);
            }
            ENDCG
        }

        Pass // 1: suavizado con bordes
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float2 _BlurDir;
            float4 frag (v2f i) : SV_Target
            {
                float range = _ClipInfo.y - _ClipInfo.x;
                float d0 = RayT(i.uv) * range, w = 1.0;
                float4 sum = tex2Dlod(_MainTex, float4(i.uv, 0, 0));
                [unroll] for (int k = -3; k <= 3; k++)
                {
                    if (k == 0) continue;
                    float2 uv = i.uv + _BlurDir * k;
                    float g = exp(-k * k * 0.16) * saturate(1.0 - abs(RayT(uv) * range - d0) * 1.2);
                    sum += tex2Dlod(_MainTex, float4(uv, 0, 0)) * g; w += g;
                }
                return sum / w;
            }
            ENDCG
        }

        Pass // 2: lo muy brillante
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float _Threshold;
            float4 frag (v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy; float3 s = 0.0; float w = 0.0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float3 c = min(tex2D(_MainTex, i.uv + e * float2(k % 2 ? 1 : -1, k / 2 ? 1 : -1)).rgb, 8.0);
                    float g = 1.0 / (1.0 + Luma(c)); s += c * g; w += g;   // menos parpadeo de puntitos
                }
                s /= w;
                float m = max(s.r, max(s.g, s.b));
                return float4(s * smoothstep(0.0, 0.6, m - _Threshold), 1);
            }
            ENDCG
        }

        Pass // 3: reducir
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target
            {
                float4 e = _MainTex_TexelSize.xyxy * float4(-1, -1, 1, 1);
                return (tex2D(_MainTex, i.uv + e.xy) + tex2D(_MainTex, i.uv + e.zy) + tex2D(_MainTex, i.uv + e.xw) + tex2D(_MainTex, i.uv + e.zw)) * 0.25;
            }
            ENDCG
        }

        Pass // 4: ampliar y sumar
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target
            {
                float4 e = _MainTex_TexelSize.xyxy * float4(-1, -1, 1, 1);
                float4 s = tex2D(_MainTex, i.uv) * 4.0;
                s += (tex2D(_MainTex, i.uv + float2(e.x, 0)) + tex2D(_MainTex, i.uv + float2(e.z, 0)) + tex2D(_MainTex, i.uv + float2(0, e.y)) + tex2D(_MainTex, i.uv + float2(0, e.w))) * 2.0;
                s += tex2D(_MainTex, i.uv + e.xy) + tex2D(_MainTex, i.uv + e.zy) + tex2D(_MainTex, i.uv + e.xw) + tex2D(_MainTex, i.uv + e.zw);
                return s / 16.0;
            }
            ENDCG
        }

        Pass // 5: composición
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _VolTex, _BloomTex;
            float4 _VolTex_TexelSize;
            float4 _Grade;            // bloom, saturación, contraste, viñeta
            float3 _ShadowTint, _LightTint;
            float _Exposure;

            float4 Volume (float2 uv)
            {
                // Ampliación guiada por la profundidad: la luz no se sale de los bordes
                float range = _ClipInfo.y - _ClipInfo.x, d0 = RayT(uv) * range, w = 1e-4;
                float4 s = float4(0, 0, 0, 1) * w;
                float2 st = uv * _VolTex_TexelSize.zw - 0.5, f = frac(st), b = (floor(st) + 0.5) * _VolTex_TexelSize.xy;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 o = float2(k % 2, k / 2), q = b + o * _VolTex_TexelSize.xy;
                    float g = (o.x ? f.x : 1.0 - f.x) * (o.y ? f.y : 1.0 - f.y) + 0.02;
                    g /= 0.05 + abs(RayT(q) * range - d0);
                    s += tex2Dlod(_VolTex, float4(q, 0, 0)) * g; w += g;
                }
                return s / w;
            }

            float3 Knee (float3 c) { return c < 0.8 ? c : 0.8 + 0.2 * (1.0 - exp((0.8 - c) / 0.12)); }

            float4 frag (v2f i) : SV_Target
            {
                float3 c = max(tex2D(_MainTex, i.uv).rgb, 0.0);
                float4 v = Volume(i.uv);
                // Lo que brilla no se ensucia con la oclusión
                c *= lerp(v.a, 1.0, smoothstep(0.9, 1.4, max(c.r, max(c.g, c.b))));
                c = c * (1.0 - 0.2 * saturate(Luma(v.rgb))) + v.rgb;
                c = (c + tex2D(_BloomTex, i.uv).rgb * _Grade.x) * _Exposure;

                float l = Luma(c);
                c *= lerp(_ShadowTint, _LightTint, smoothstep(0.02, 0.6, l));
                c = lerp(Luma(c).xxx, c, _Grade.y);
                c = 0.18 * pow(max(c, 1e-5) / 0.18, _Grade.z);
                // Altas luces que se aplanan con suavidad, conservando el color (los farolillos no se queman a blanco)
                float m = max(c.r, max(c.g, max(c.b, 1e-4)));
                c = lerp(Knee(c), c * (Knee(m.xxx).x / m), 0.75);
                float2 q = i.uv - 0.5;
                c *= 1.0 - _Grade.w * smoothstep(0.25, 0.85, dot(q, q) * 1.9);
                return float4(saturate(c), 1);
            }
            ENDCG
        }

        Pass // 6: FXAA
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float L (float3 c) { return dot(sqrt(max(c, 0.0)), float3(0.299, 0.587, 0.114)); }
            float4 frag (v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy;
                float3 m = tex2Dlod(_MainTex, float4(i.uv, 0, 0)).rgb;
                float nw = L(tex2Dlod(_MainTex, float4(i.uv + e * float2(-0.5, -0.5), 0, 0)).rgb), ne = L(tex2Dlod(_MainTex, float4(i.uv + e * float2(0.5, -0.5), 0, 0)).rgb);
                float sw = L(tex2Dlod(_MainTex, float4(i.uv + e * float2(-0.5, 0.5), 0, 0)).rgb), se = L(tex2Dlod(_MainTex, float4(i.uv + e * float2(0.5, 0.5), 0, 0)).rgb);
                float lm = L(m), mn = min(lm, min(min(nw, ne), min(sw, se))), mx = max(lm, max(max(nw, ne), max(sw, se)));
                if (mx - mn < max(0.04, mx * 0.1)) return float4(m, 1);
                float2 d = float2(-((nw + ne) - (sw + se)), (nw + sw) - (ne + se));
                float r = max((nw + ne + sw + se) * 0.03, 0.008);
                d = clamp(d / (min(abs(d.x), abs(d.y)) + r), -6.0, 6.0) * e;
                float3 A = 0.5 * (tex2Dlod(_MainTex, float4(i.uv - d / 6.0, 0, 0)).rgb + tex2Dlod(_MainTex, float4(i.uv + d / 6.0, 0, 0)).rgb);
                float3 B = A * 0.5 + 0.25 * (tex2Dlod(_MainTex, float4(i.uv - d * 0.5, 0, 0)).rgb + tex2Dlod(_MainTex, float4(i.uv + d * 0.5, 0, 0)).rgb);
                float lb = L(B);
                return float4(lb < mn || lb > mx ? A : B, 1);
            }
            ENDCG
        }
    }

    Fallback Off
}
