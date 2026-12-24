// Piso de agua animada alrededor de la cubierta del barco, con espuma en el casco y estela a popa.
// Es un plano horizontal en el piso de la sala (URP, sin luces). La cubierta es un casco con popa recta y proa en punta:
// _Deck = (x del centro, z del centro, medio largo, medio ancho) en coordenadas de MUNDO (ver LayoutSpace).
// El ancho del casco usa la misma curva que BarcoPlan.DeckHalfWidthAt: ancho * (1 - t^2,2)^0,6.
// _Flow lo acumula BarcoExperience (más lento con movimiento reducido); no depende del reloj del juego.
Shader "CentroInnovacion/Barco/Agua"
{
    Properties
    {
        _Flow ("Desplazamiento del agua (x, z)", Vector) = (0, 0, 0, 0)
        _Phase ("Fase de animación (s)", Float) = 0
        _Deck ("Cubierta (cx, cz, medio largo, medio ancho)", Vector) = (34.4, -4.5, 1.9, 1.3)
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
                float4 _Flow;
                float _Phase;
                float4 _Deck;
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

            // Distancia aproximada (m) al casco: > 0 fuera, < 0 dentro.
            float DeckDistance(float2 xz)
            {
                float x0 = _Deck.x - _Deck.z, len = 2.0 * _Deck.z;
                float t = (xz.x - x0) / len;
                float tc = saturate(t);
                float hw = _Deck.w * pow(max(0.0, 1.0 - pow(tc, 2.2)), 0.6);
                float dx = max(max(x0 - xz.x, xz.x - (x0 + len)), 0.0);
                float dz = abs(xz.y - _Deck.y) - hw;
                return length(max(float2(dx, dz), 0.0)) + min(max(dx, dz), 0.0);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 xz = i.positionWS.xz;
                // El agua corre de proa a popa (hacia -x) y se inclina con el giro del timón.
                float2 p = xz * float2(1.0, 1.0) + _Flow.xy;

                float n1 = VNoise(p * 1.7 + float2(0.0, _Phase * 0.05));
                float n2 = VNoise(p * 3.9 - float2(_Phase * 0.04, 0.0));
                float swell = 0.5 + 0.5 * sin(p.x * 2.2 + n1 * 4.0 + _Phase * 0.35);

                float3 deep = float3(0.006, 0.030, 0.050);
                float3 shallow = float3(0.020, 0.095, 0.130);
                float3 col = lerp(deep, shallow, saturate(n1 * 0.7 + swell * 0.3));

                // Líneas de luz (cáusticas) que se mueven despacio.
                float c = abs(sin((n1 + n2) * 9.0 + _Phase * 0.4));
                col += float3(0.05, 0.14, 0.17) * pow(saturate(1.0 - c), 5.0);

                // Espuma: junto al casco, con borde irregular; más fuerte en la proa y una estela a popa.
                float d = DeckDistance(xz);
                float rough = (VNoise(p * 4.5 + float2(_Phase * 0.1, 0.0)) - 0.5) * 0.35;
                float foam = Fall(0.55, 0.0, d + rough);
                float x0 = _Deck.x - _Deck.z, len = 2.0 * _Deck.z;
                float t = (xz.x - x0) / len;
                foam *= 0.55 + 0.45 * smoothstep(0.3, 1.0, t);
                float behind = saturate(1.0 - (x0 - xz.x) / 1.8) * step(xz.x, x0) * Fall(0.9, 0.0, abs(xz.y - _Deck.y) + rough);
                foam = saturate(foam + behind * 0.55 * VNoise(p * 3.0));
                col = lerp(col, float3(0.70, 0.86, 0.90), foam * 0.85);

                return float4(col * _Brightness, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
