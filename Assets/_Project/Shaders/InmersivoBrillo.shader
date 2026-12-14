// Cuadrados luminosos de las salas inmersivas (Hito 5): ondas en la pared, estrellas, líneas de constelación,
// fantasma holográfico y cáusticas del fondo marino. Aditivo, sin luces, sin destellos (todo se anima despacio).
// Modo (por objeto, con MaterialPropertyBlock): 0 disco suave, 1 anillo que se expande, 2 sólido, 3 línea, 4 fantasma (borde brillante), 5 cáusticas.
Shader "CentroInnovacion/Inmersivo/Brillo"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Intensity ("Intensidad", Float) = 1
        _Progress ("Progreso 0..1", Float) = 0
        _Mode ("Modo", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Unlit"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _SalaPhase;   // global: la acumula InteractionManager (más lenta con movimiento reducido)

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Intensity;
                float _Progress;
                float _Mode;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float a = 1.0;
                int mode = (int)(_Mode + 0.5);
                if (mode == 0)
                {
                    a = saturate(1.0 - r);
                    a = a * a;
                }
                else if (mode == 1)
                {
                    float ring = saturate(1.0 - abs(r - _Progress) / 0.14);
                    a = ring * saturate(1.0 - _Progress) * (r < 1.0 ? 1.0 : 0.0);
                }
                else if (mode == 3)
                {
                    a = saturate(1.0 - abs(p.x));
                    a = a * a;
                }
                else if (mode == 4)
                {
                    float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                    float rim = 1.0 - saturate(abs(dot(normalize(i.normalWS), v)));
                    a = 0.18 + 0.82 * pow(rim, 1.6);
                    a *= 0.85 + 0.15 * sin(_SalaPhase * 1.1 + i.positionWS.y * 9.0);   // barrido lento y suave
                }
                else if (mode == 5)
                {
                    float2 w = i.positionWS.xz * 2.3;
                    float t = _SalaPhase * 0.55;
                    float s = sin(w.x + sin(w.y * 1.3 + t)) + sin(w.y * 1.1 + sin(w.x * 0.9 - t * 0.8));
                    a = pow(saturate(1.0 - abs(s) * 0.55), 7.0) * 0.8;
                }
                float4 c;
                c.rgb = _Color.rgb * _Intensity;
                c.a = a * _Color.a;
                return c;
            }
            ENDHLSL
        }
    }
}
