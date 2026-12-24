// Horizonte nocturno de la sala del barco, dibujado en la pantalla envolvente (URP, sin luces).
// Todo es procedural: cielo con luna y estrellas, mar con reflejo, costa con faro y veleros con luces.
// uv.x = grados desde la proa (0 = proa, crece a la derecha); uv.y = 0 abajo, 1 arriba.
// Lo que se ve en cada grado es (_Heading + uv.x): al girar el timón cambia _Heading y el mundo desfila.
// Seguridad: nada parpadea. El faro pulsa suave cada _LightPeriod s; las estrellas titilan a _TwinkleHz (< 0,5 Hz).
Shader "CentroInnovacion/Barco/Horizonte"
{
    Properties
    {
        _Heading ("Rumbo (grados)", Float) = 0
        _Phase ("Fase de animación (s)", Float) = 0
        _VDeg ("Grados de altura por unidad de v", Float) = 42
        _Horizon ("Altura del horizonte (v)", Float) = 0.48
        _LightPeriod ("Periodo del faro (s)", Float) = 6
        _LightRise ("Subida del pulso del faro (s)", Float) = 0.5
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
                float _Heading;
                float _Phase;
                float _VDeg;
                float _Horizon;
                float _LightPeriod;
                float _LightRise;
                float _TwinkleHz;
                float _Brightness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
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

            // Diferencia de ángulos por el camino corto (-180..180).
            float WrapDelta(float a, float b)
            {
                return fmod(a - b + 540.0, 360.0) - 180.0;
            }

            // Estrellas: una por celda de 1,4 grados con probabilidad 0,3; titileo lento y suave.
            float Stars(float az, float el)
            {
                float2 cell = floor(float2(az, el) / 1.4);
                float2 f = frac(float2(az, el) / 1.4) - 0.5;
                float h = Hash21(cell);
                if (h > 0.30) return 0.0;
                float2 c = (float2(Hash21(cell + 7.1), Hash21(cell + 13.7)) - 0.5) * 0.5;
                float d = length(f - c);
                float size = lerp(0.08, 0.18, Hash21(cell + 3.3));
                float star = Fall(size, 0.0, d);
                float tw = 0.78 + 0.22 * sin(6.2831853 * _TwinkleHz * _Phase + h * 60.0);
                return star * tw * lerp(0.35, 1.0, Hash21(cell + 21.0));
            }

            // Velero: x e y en grados; centro sobre el agua en (0, 0). Devuelve (silueta, luz).
            float2 Boat(float dx, float y, float scale, float bob)
            {
                float2 p = float2(dx, y - bob) / scale;
                float hull = step(0.0, p.y) * step(p.y, 0.22) * step(abs(p.x), 1.0 - p.y * 1.4);
                float mast = step(abs(p.x), 0.03) * step(0.0, p.y) * step(p.y, 1.75);
                float sailA = step(0.28, p.y) * step(p.y, 1.55) * step(p.x, -0.04) * step(-0.04 - (1.55 - p.y) * 0.55, p.x);
                float sailB = step(0.28, p.y) * step(p.y, 1.20) * step(0.06, p.x) * step(p.x, 0.06 + (1.20 - p.y) * 0.75);
                float sil = saturate(hull + mast + sailA + sailB);
                float lamp = Fall(0.16, 0.0, length(p - float2(0.0, 1.78)));
                float stern = Fall(0.12, 0.0, length(p - float2(-0.85, 0.30)));
                return float2(sil, saturate(lamp * 0.9 + stern * 0.5));
            }

            float4 frag(Varyings i) : SV_Target
            {
                float az = fmod(_Heading + i.uv.x + 720.0, 360.0);
                float y = (i.uv.y - _Horizon) * _VDeg;     // grados sobre (+) o bajo (-) el horizonte
                float3 col;

                // ---- Cielo ----
                float3 skyTop = float3(0.004, 0.010, 0.030);
                float3 skyLow = float3(0.045, 0.085, 0.150);
                col = lerp(skyLow, skyTop, saturate(y / 22.0));
                if (y > 0.0)
                {
                    col += Stars(az, y) * float3(0.85, 0.92, 1.0) * saturate(y / 2.5);

                    // Luna con halo.
                    float2 m = float2(WrapDelta(az, 35.0), y - 14.0);
                    float md = length(m);
                    col += float3(1.0, 0.96, 0.82) * Fall(2.1, 1.7, md);
                    col += float3(0.55, 0.62, 0.78) * exp(-md * 0.45) * 0.28;
                }

                // ---- Mar ----
                if (y <= 0.0)
                {
                    float depth = max(0.35, -y);
                    float3 seaFar = float3(0.030, 0.075, 0.120);
                    float3 seaNear = float3(0.004, 0.022, 0.040);
                    col = lerp(seaFar, seaNear, saturate(depth / 14.0));
                    // Olas en perspectiva: más finas hacia el horizonte; avanzan hacia el espectador.
                    // El azimut salta de 360 a 0: ahí se usa el azimut con signo (salta en 180) y se mezclan lejos de ambos saltos.
                    float azs = WrapDelta(az, 0.0);
                    float qx = azs / depth * 0.9, qx2 = az / depth * 0.9;
                    float qy = 4.0 / depth + _Phase * 0.55;
                    float w = lerp(sin(qx * 1.7 + sin(qy * 1.3)) * sin(qy * 2.1 + qx * 0.4),
                                   sin(qx2 * 1.7 + sin(qy * 1.3)) * sin(qy * 2.1 + qx2 * 0.4), smoothstep(60.0, 120.0, abs(azs)));
                    col += float3(0.05, 0.11, 0.17) * saturate(w) * saturate(1.2 - depth / 16.0);
                    // Reflejo de la luna: columna que se ensancha hacia abajo y brilla con las olas.
                    float dm = WrapDelta(az, 35.0);
                    float width = 1.0 + depth * 0.22;
                    float refl = exp(-(dm * dm) / (width * width));
                    float glitter = saturate(0.45 + 0.55 * sin(qy * 3.1 + qx * 2.3));
                    col += float3(0.95, 0.92, 0.78) * refl * glitter * 0.55 * saturate(1.5 - depth / 12.0);
                }

                // ---- Costa y faro (centrada en 205 grados) ----
                float dc = WrapDelta(az, 205.0);
                float edge = Fall(40.0, 30.0, abs(dc));
                float ridge = (1.1 + 0.9 * sin(dc * 0.33) + 0.55 * sin(dc * 0.91 + 1.0) + 0.25 * sin(dc * 2.3)) * edge;
                float land = step(y, ridge) * step(0.0, y + 0.15) * step(0.01, edge);
                float3 landCol = float3(0.006, 0.012, 0.016);
                col = lerp(col, landCol, land);

                // Faro: torre de 5,5 grados sobre la loma, con linterna que late despacio (nunca destella).
                float dl = WrapDelta(az, 198.0);
                float baseY = (1.1 + 0.9 * sin(dl * 0.33) + 0.55 * sin(dl * 0.91 + 1.0) + 0.25 * sin(dl * 2.3)) * Fall(40.0, 30.0, abs(dl + 7.0));
                float ty = y - baseY;
                float tw = 0.42 - 0.18 * saturate(ty / 5.5);
                float tower = step(0.0, ty) * step(ty, 5.5) * step(abs(dl), tw);
                col = lerp(col, landCol * 1.4, tower);
                float ph = frac(_Phase / _LightPeriod);
                float rise = saturate(_LightRise / _LightPeriod);
                float pulse = smoothstep(0.0, rise, ph) * Fall(rise * 2.6 + 0.12, rise, ph);
                float2 lp = float2(dl, ty - 5.9);
                float glow = exp(-dot(lp, lp) * 1.6);
                col += float3(1.0, 0.86, 0.55) * glow * (0.35 + 0.65 * pulse);
                // Haz tenue hacia el mar, solo cuando el pulso está alto.
                float beam = exp(-pow(ty - 5.9, 2.0) * 9.0) * smoothstep(0.0, 14.0, dl) * Fall(34.0, 18.0, dl);
                col += float3(1.0, 0.9, 0.65) * beam * pulse * 0.10;

                // ---- Veleros (az, distancia bajo el horizonte, tamaño) ----
                float bobT = _Phase * 0.8;
                float2 b;
                b = Boat(WrapDelta(az, 20.0), y + 0.9, 0.9, 0.05 * sin(bobT));
                col = lerp(col, float3(0.004, 0.008, 0.012), b.x); col += float3(1.0, 0.75, 0.40) * b.y;
                b = Boat(WrapDelta(az, 78.0), y + 1.8, 1.5, 0.08 * sin(bobT + 1.7));
                col = lerp(col, float3(0.004, 0.008, 0.012), b.x); col += float3(1.0, 0.75, 0.40) * b.y;
                b = Boat(WrapDelta(az, 140.0), y + 0.6, 0.7, 0.04 * sin(bobT + 3.1));
                col = lerp(col, float3(0.004, 0.008, 0.012), b.x); col += float3(0.6, 0.85, 1.0) * b.y;
                b = Boat(WrapDelta(az, 268.0), y + 1.3, 1.2, 0.06 * sin(bobT + 4.4));
                col = lerp(col, float3(0.004, 0.008, 0.012), b.x); col += float3(1.0, 0.75, 0.40) * b.y;
                b = Boat(WrapDelta(az, 318.0), y + 2.6, 2.0, 0.10 * sin(bobT + 5.6));
                col = lerp(col, float3(0.004, 0.008, 0.012), b.x); col += float3(1.0, 0.8, 0.45) * b.y;

                // Bordes: se funden a oscuro arriba (cielorraso) y abajo (agua del piso).
                col *= smoothstep(0.0, 0.05, i.uv.y) * Fall(1.0, 0.93, i.uv.y);
                // Un poco de ruido para que los degradados oscuros no hagan bandas en la pantalla 4K.
                col += (Hash21(i.uv * 913.0 + _Phase) - 0.5) / 255.0;
                return float4(col * _Brightness, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
