using System;

namespace CentroInnovacion.Core
{
    /// <summary>
    /// Cardumen de "Bajo el mar": cada pez nada despacio por un volumen (coordenadas de planta X, Z y altura Y).
    /// Al tocar el piso, los peces cercanos se apartan y después vuelven a nadar a su alrededor.
    /// Sin UnityEngine: se prueba con .NET.
    /// </summary>
    public class FishSchool
    {
        public readonly int Count;
        public readonly float[] X, Y, Z;
        public readonly float[] Heading;   // grados: 0 = hacia +X de planta, crece hacia +Z de planta

        public float MinX, MaxX, MinZ, MaxZ, MinY, MaxY;
        public float CruiseSpeed = 0.5f;     // m/s nadando tranquilo
        public float FleeSpeed = 1.6f;       // m/s al asustarse (baja a la velocidad normal)
        public float FleeSeconds = 2.5f;
        public float ScareRadius = 2.0f;

        readonly float[] flee, phase, baseY;
        float time;

        public FishSchool(int count, float minX, float maxX, float minZ, float maxZ, float minY, float maxY, int seed)
        {
            Count = count;
            MinX = minX; MaxX = maxX; MinZ = minZ; MaxZ = maxZ; MinY = minY; MaxY = maxY;
            X = new float[count]; Y = new float[count]; Z = new float[count]; Heading = new float[count];
            flee = new float[count]; phase = new float[count]; baseY = new float[count];
            var r = new Random(seed);
            for (int i = 0; i < count; i++)
            {
                X[i] = Lerp(minX, maxX, (float)r.NextDouble());
                Z[i] = Lerp(minZ, maxZ, (float)r.NextDouble());
                baseY[i] = Lerp(minY + 0.2f, maxY - 0.2f, (float)r.NextDouble());
                Y[i] = baseY[i];
                Heading[i] = (float)(r.NextDouble() * 360.0);
                phase[i] = (float)(r.NextDouble() * 6.2831853);
            }
        }

        /// <summary>El toque en (x, z) asusta a los peces dentro de ScareRadius: huyen en línea recta, alejándose.</summary>
        public int Scare(float x, float z)
        {
            int n = 0;
            for (int i = 0; i < Count; i++)
            {
                float dx = X[i] - x, dz = Z[i] - z;
                if (dx * dx + dz * dz > ScareRadius * ScareRadius) continue;
                Heading[i] = (float)(Math.Atan2(dz, dx) * 180.0 / Math.PI);
                flee[i] = FleeSeconds;
                n++;
            }
            return n;
        }

        /// <summary>calm: 1 normal; con movimiento reducido todo va al 35 %.</summary>
        public void Update(float dt, float calm = 1f)
        {
            time += dt * calm;
            float cx = (MinX + MaxX) / 2f, cz = (MinZ + MaxZ) / 2f;
            for (int i = 0; i < Count; i++)
            {
                float speed = CruiseSpeed;
                if (flee[i] > 0f)
                {
                    float k = flee[i] / FleeSeconds;
                    speed = Lerp(CruiseSpeed, FleeSpeed, k);
                    flee[i] = Math.Max(0f, flee[i] - dt * calm);
                }
                else
                {
                    // Nado tranquilo: giro lento y suave.
                    Heading[i] += (float)Math.Sin(time * 0.35 + phase[i]) * 28f * dt * calm;
                }

                float h = Heading[i] * (float)Math.PI / 180f;
                float step = speed * calm * dt;
                float nx = X[i] + (float)Math.Cos(h) * step, nz = Z[i] + (float)Math.Sin(h) * step;

                // Cerca de un borde del volumen, gira hacia el centro.
                bool outside = nx < MinX + 0.25f || nx > MaxX - 0.25f || nz < MinZ + 0.25f || nz > MaxZ - 0.25f;
                if (outside)
                {
                    float want = (float)(Math.Atan2(cz - Z[i], cx - X[i]) * 180.0 / Math.PI);
                    float diff = Delta(Heading[i], want);
                    float turn = Math.Min(Math.Abs(diff), 160f * dt);
                    Heading[i] += Math.Sign(diff) * turn;
                    h = Heading[i] * (float)Math.PI / 180f;
                    nx = X[i] + (float)Math.Cos(h) * step; nz = Z[i] + (float)Math.Sin(h) * step;
                }

                X[i] = Clamp(nx, MinX, MaxX);
                Z[i] = Clamp(nz, MinZ, MaxZ);
                Y[i] = Clamp(baseY[i] + 0.22f * (float)Math.Sin(time * 0.6 + phase[i]), MinY, MaxY);
                Heading[i] = Wrap(Heading[i]);
            }
        }

        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        static float Clamp(float v, float lo, float hi) { return Math.Max(lo, Math.Min(hi, v)); }
        static float Wrap(float d) { d %= 360f; return d < 0f ? d + 360f : d; }
        static float Delta(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }
    }
}
