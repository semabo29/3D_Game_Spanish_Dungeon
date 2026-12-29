// Sombreado de todos los modelos generados por código, con color por vértice.
// El alfa del color marca la emisión: 1 = normal, 0 = brilla (ventanas, neones, farolillos).
// Los modelos esculpidos traen además en la primera UV: brillo, metal, sombra de rincón y patrón
// (1 tela, 2 piel, 3 pelo, 4 piedra, 5 madera, 7 cuero). Los de cubos no la llevan y se ven mates, como siempre.
Shader "SpanishDungeon/VoxelLit"
{
    Properties
    {
        _Color ("Tinte", Color) = (1,1,1,1)
        _EmissionBoost ("Intensidad de emisión", Range(0, 3)) = 1.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Esculpido fullforwardshadows noforwardadd vertex:vert
        #pragma target 3.0
        #pragma multi_compile_instancing

        // El tinte va por instancia: losas, muros y farolas iguales se dibujan de una vez
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)
        half _EmissionBoost;

        // Luces puntuales cercanas (las rellena Lamparas.cs): xyz posición, w = 1/alcance²
        float4 _LampPos[8];
        float4 _LampColor[8];
        float _LampNum;

        struct Input
        {
            float4 color : COLOR;
            float4 mat;
            float3 opos;
            float3 viewDir;
            float3 worldNormal;
            float3 worldPos;
        };

        struct Salida
        {
            fixed3 Albedo;
            fixed3 Normal;
            half3 Emission;
            half Alpha;
            half3 Spec;
            half Brillo;
            half Rincon;
            half Piel;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.mat = v.texcoord;
            o.opos = v.vertex.xyz;
        }

        sampler3D _Grano;
        float Hash (float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Ruido (float3 x)
        {
            // Con la textura de grano basta una lectura; sin ella (móviles sin texturas 3D) se calcula
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            #if defined(SHADER_API_D3D11) || defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE) || defined(SHADER_API_METAL) || defined(SHADER_API_VULKAN)
                return tex3Dlod(_Grano, float4((i + f + 0.5) / 32.0, 0.0)).r;
            #endif
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
        }

        half4 LightingEsculpido (Salida s, half3 lightDir, half3 viewDir, half atten)
        {
            half nl = dot(s.Normal, lightDir);
            // En la piel la luz se cuela un poco más allá del borde de la sombra
            half3 dif = saturate(nl) + s.Piel * half3(0.22, 0.07, 0.04) * saturate(0.6 - abs(nl));
            half3 h = normalize(lightDir + viewDir);
            half e = exp2(s.Brillo * 9.0 + 1.0);
            half sp = pow(saturate(dot(s.Normal, h)), e) * (e + 8.0) * 0.03 * s.Brillo * saturate(nl * 4.0);
            half4 c;
            c.rgb = (s.Albedo * dif + s.Spec * sp) * _LightColor0.rgb * atten * lerp(1.0, s.Rincon, 0.45);
            c.a = 1.0;
            return c;
        }

        void surf (Input IN, inout Salida o)
        {
            half3 c = IN.color.rgb * UNITY_ACCESS_INSTANCED_PROP(Props, _Color).rgb;
            half e = 1.0 - IN.color.a;
            half brillo = IN.mat.x, metal = saturate(IN.mat.y), rincon = 1.0 - IN.mat.z;
            float pat = brillo > 0.01 ? round(IN.mat.w) : 0.0;
            float3 p = IN.opos;

            // Detalle fino según el material
            half d = 1.0;
            if (pat == 1.0) d = 0.93 + 0.14 * Ruido(p * float3(70, 34, 70));
            else if (pat == 2.0) d = 0.96 + 0.08 * Ruido(p * 34.0);
            else if (pat == 3.0) d = 0.72 + 0.56 * Ruido(p * float3(95, 16, 95));
            else if (pat == 4.0) d = 0.76 + 0.3 * Ruido(p * 7.0) + 0.18 * Ruido(p * 31.0);
            else if (pat == 5.0) d = 0.74 + 0.5 * Ruido(p * float3(42, 5, 42) + Ruido(p * 5.0) * 1.5);
            else if (pat == 7.0) { d = 0.9 + 0.2 * Ruido(p * 26.0); brillo *= 0.7 + 0.6 * Ruido(p * 11.0); }
            c *= d;

            half3 V = normalize(IN.viewDir), N = normalize(IN.worldNormal);
            half fres = pow(1.0 - saturate(dot(V, N)), 4.0);
            // Reflejo barato del entorno: cielo arriba, suelo abajo
            half3 R = reflect(-V, N);
            half3 cielo = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb * 1.6 + 0.12, saturate(R.y * 1.4 + 0.45));

            o.Albedo = c * (1.0 - e) * (1.0 - metal * 0.35) * lerp(1.0, rincon, 0.55);
            o.Spec = lerp(half3(0.9, 0.9, 0.9), c * 1.6, metal) * (1.0 - e);
            o.Brillo = brillo;
            o.Rincon = rincon;
            o.Piel = pat == 2.0 ? 1.0 : 0.0;
            o.Emission = c * e * _EmissionBoost
                       + cielo * rincon * (1.0 - e) * (metal * c * 1.5 + fres * (0.1 + 0.5 * brillo) * step(0.01, brillo));
            for (int i = 0; i < 8; i++)
            {
                if (i >= (int)_LampNum) break;
                float3 l = _LampPos[i].xyz - IN.worldPos;
                float d2 = dot(l, l) * _LampPos[i].w;
                if (d2 >= 1.0) continue;
                l = normalize(l);
                half nl = dot(N, l);
                half3 dif = saturate(nl) + o.Piel * half3(0.22, 0.07, 0.04) * saturate(0.6 - abs(nl));
                half ex = exp2(brillo * 9.0 + 1.0);
                half sp = pow(saturate(dot(N, normalize(l + V))), ex) * (ex + 8.0) * 0.03 * brillo * saturate(nl * 4.0);
                o.Emission += (o.Albedo * dif + o.Spec * sp) * _LampColor[i].rgb * (saturate((1.0 - d2) * 4.0) / (1.0 + 25.0 * d2)) * lerp(1.0, rincon, 0.45);
            }
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
