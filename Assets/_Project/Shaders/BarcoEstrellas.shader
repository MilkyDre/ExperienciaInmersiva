// Cielo estrellado en el cielorraso de la sala del barco (URP, sin luces).
// Plano horizontal que mira hacia abajo; estrellas por celdas de 15 cm en coordenadas de mundo,
// con una banda de Vía Láctea y titileo lento (< 0,5 Hz, sin destellos).
Shader "CentroInnovacion/Barco/Estrellas"
{
    Properties
    {
        _Phase ("Fase de animación (s)", Float) = 0
        _TwinkleHz ("Titileo de estrellas (Hz)", Float) = 0.35
        _Brightness ("Brillo", Range(0.2, 1.2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Unlit"
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Phase;
                float _TwinkleHz;
                float _Brightness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // 1 con x <= b, 0 con x >= a (a > b). Evita smoothstep con los bordes al revés, que no está definido en todas las GPU.
            float Fall(float a, float b, float x)
            {
                return 1.0 - smoothstep(b, a, x);
            }

            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 xz = i.positionWS.xz;
                // Banda de Vía Láctea en diagonal.
                float2 dir = normalize(float2(0.55, 0.83));
                float across = dot(xz - float2(34.0, -4.5), float2(-dir.y, dir.x));
                float band = exp(-across * across * 0.35);
                float haze = band * (0.35 + 0.65 * VNoise(xz * 0.7)) ;

                float3 col = float3(0.004, 0.008, 0.024) + float3(0.030, 0.034, 0.075) * haze;

                const float cellSize = 0.15;
                float2 cell = floor(xz / cellSize);
                float2 f = frac(xz / cellSize) - 0.5;
                float h = Hash21(cell);
                float prob = lerp(0.22, 0.55, band);
                if (h < prob)
                {
                    float2 c = (float2(Hash21(cell + 5.3), Hash21(cell + 9.1)) - 0.5) * 0.45;
                    float size = lerp(0.10, 0.22, Hash21(cell + 2.2));
                    float s = Fall(size, 0.0, length(f - c));
                    float tw = 0.80 + 0.20 * sin(6.2831853 * _TwinkleHz * _Phase + h * 90.0);
                    float3 tint = lerp(float3(0.75, 0.85, 1.0), float3(1.0, 0.9, 0.75), Hash21(cell + 4.4));
                    col += tint * s * tw * lerp(0.4, 1.0, Hash21(cell + 8.8));
                }
                return float4(col * _Brightness, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
