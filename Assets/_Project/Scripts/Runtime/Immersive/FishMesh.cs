using System.Collections.Generic;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Peces procedurales para "Bajo el mar": cuerpo fusiforme con sección elíptica, cola en horquilla
    /// (pieza aparte para que se mueva), aleta dorsal y aletas pectorales; y una textura por especie con
    /// lomo oscuro, panza clara, patrón y ojo. Largo 1 a lo largo de +Z (la nariz en +0,5), para escalar.
    /// </summary>
    public static class FishMesh
    {
        public enum Especie { Jurel, Sardina, Cabrilla, Franjas, Payaso }
        public static readonly Especie[] Todas = { Especie.Jurel, Especie.Sardina, Especie.Cabrilla, Especie.Franjas, Especie.Payaso };

        const float FinU = 0.02f;            // columna de la textura con el color de las aletas
        const int TexW = 128, TexH = 64;

        /// <summary>Medio alto y medio ancho del cuerpo (en largos) según la especie.</summary>
        public static Vector2 Proporcion(Especie e)
        {
            switch (e)
            {
                case Especie.Sardina: return new Vector2(0.11f, 0.055f);
                case Especie.Jurel: return new Vector2(0.14f, 0.06f);
                case Especie.Cabrilla: return new Vector2(0.17f, 0.08f);
                case Especie.Franjas: return new Vector2(0.24f, 0.05f);   // alto y plano, como un pez mariposa
                default: return new Vector2(0.17f, 0.085f);              // payaso: rechoncho
            }
        }

        public static Mesh Body(Especie e)
        {
            var p = Proporcion(e);
            float H = p.x, W = p.y;
            const int rings = 16, seg = 14;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float s = i / (float)rings;                    // 0 = raíz de la cola, 1 = nariz
                float z = s - 0.5f;
                float k = Profile(s);
                for (int j = 0; j <= seg; j++)
                {
                    float a = j / (float)seg * Mathf.PI * 2f;
                    float y = Mathf.Cos(a), x = Mathf.Sin(a);
                    v.Add(new Vector3(x * W * k, y * H * k, z));
                    uv.Add(new Vector2(0.06f + 0.94f * s, 0.5f + 0.5f * y));   // v: 0 panza, 1 lomo
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = i * (seg + 1) + j, b = a + seg + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b);
                    t.Add(b); t.Add(a + 1); t.Add(b + 1);
                }

            // Aleta dorsal (sobre el lomo, entre 35 % y 65 % del largo) y pectorales (a los lados, detrás de la cabeza).
            float dorsal = e == Especie.Franjas ? 0.7f : 0.45f;
            Fin(v, uv, t, new Vector3(0f, H * Profile(0.33f) * 0.95f, -0.17f), new Vector3(0f, H * Profile(0.62f) * 0.95f, 0.12f), new Vector3(0f, H * (1f + dorsal), -0.12f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * W * Profile(0.72f) * 0.9f;
                Fin(v, uv, t, new Vector3(x, -H * 0.15f, 0.2f), new Vector3(x, -H * 0.45f, 0.14f), new Vector3(x + side * W * 1.4f, -H * 0.6f, 0.02f));
            }
            return Build("Pez_cuerpo", v, uv, t);
        }

        /// <summary>Cola en horquilla con el pivote en la raíz (z = 0): se rota en Y para nadar.</summary>
        public static Mesh Tail(Especie e)
        {
            float H = Proporcion(e).x;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var root0 = new Vector3(0f, H * 0.22f, 0.01f); var root1 = new Vector3(0f, -H * 0.22f, 0.01f);
            var top = new Vector3(0f, H * 1.25f, -0.24f); var notch = new Vector3(0f, 0f, -0.15f); var bot = new Vector3(0f, -H * 1.25f, -0.24f);
            Fin(v, uv, t, root0, notch, top);
            Fin(v, uv, t, root0, root1, notch);
            Fin(v, uv, t, root1, bot, notch);
            return Build("Pez_cola", v, uv, t);
        }

        /// <summary>Alto relativo del cuerpo a lo largo (0 cola, 1 nariz): delgado en la cola, máximo al 60 % y nariz roma.</summary>
        static float Profile(float s)
        {
            float d = (s - 0.6f) / (s < 0.6f ? 0.68f : 0.42f);
            float k = Mathf.Sqrt(Mathf.Max(0f, 1f - d * d));
            return Mathf.Max(0.18f, s > 0.97f ? k * 0.85f : k);
        }

        /// <summary>Triángulo de aleta visible por ambas caras, con el color de las aletas.</summary>
        static void Fin(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            uv.Add(new Vector2(FinU, 0.3f)); uv.Add(new Vector2(FinU, 0.5f)); uv.Add(new Vector2(FinU, 0.8f));
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 1);
        }

        static Mesh Build(string name, List<Vector3> v, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---- Textura por especie ------------------------------------------------------------------------------

        public static Texture2D Texture(Especie e)
        {
            var tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, true) { name = "Pez_" + e, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[TexW * TexH];
            Color back, belly, fin;
            switch (e)
            {
                case Especie.Jurel: back = new Color(0.16f, 0.36f, 0.42f); belly = new Color(0.86f, 0.9f, 0.92f); fin = new Color(0.85f, 0.75f, 0.3f); break;
                case Especie.Sardina: back = new Color(0.1f, 0.22f, 0.4f); belly = new Color(0.9f, 0.93f, 0.96f); fin = new Color(0.55f, 0.65f, 0.75f); break;
                case Especie.Cabrilla: back = new Color(0.45f, 0.22f, 0.14f); belly = new Color(0.9f, 0.68f, 0.5f); fin = new Color(0.6f, 0.3f, 0.2f); break;
                case Especie.Franjas: back = new Color(0.98f, 0.82f, 0.12f); belly = new Color(1f, 0.93f, 0.55f); fin = new Color(0.98f, 0.78f, 0.1f); break;
                default: back = new Color(0.98f, 0.42f, 0.06f); belly = new Color(1f, 0.6f, 0.25f); fin = new Color(0.98f, 0.45f, 0.08f); break;
            }
            var rnd = new System.Random((int)e * 97 + 13);
            for (int y = 0; y < TexH; y++)
                for (int x = 0; x < TexW; x++)
                {
                    float u = (x + 0.5f) / TexW, v = (y + 0.5f) / TexH;
                    Color c = Color.Lerp(belly, back, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.8f, v)));
                    float s = Mathf.InverseLerp(0.06f, 1f, u);   // posición a lo largo del cuerpo
                    switch (e)
                    {
                        case Especie.Jurel:   // línea lateral amarilla y brillo plateado
                            if (Mathf.Abs(v - 0.56f) < 0.025f) c = Color.Lerp(c, new Color(0.95f, 0.85f, 0.35f), 0.7f);
                            break;
                        case Especie.Sardina: // fila de manchas oscuras
                            if (Mathf.Abs(v - 0.62f) < 0.05f && Mathf.Repeat(s * 9f, 1f) < 0.35f && s > 0.3f && s < 0.85f) c = Color.Lerp(c, back * 0.5f, 0.8f);
                            break;
                        case Especie.Cabrilla: // manchas y bandas difusas
                            if (Mathf.Abs(Mathf.Sin(s * 18f)) > 0.85f && v > 0.35f) c *= 0.7f;
                            break;
                        case Especie.Franjas: // bandas negras verticales y antifaz
                            if (Mathf.Abs(Mathf.Repeat(s * 4f, 1f) - 0.5f) < 0.09f && s < 0.8f) c = new Color(0.08f, 0.08f, 0.1f);
                            if (Mathf.Abs(s - 0.86f) < 0.03f) c = new Color(0.08f, 0.08f, 0.1f);
                            break;
                        default:              // payaso: tres bandas blancas con borde negro
                            foreach (float b in new[] { 0.22f, 0.52f, 0.8f })
                            {
                                float d = Mathf.Abs(s - b);
                                if (d < 0.055f) c = Color.white; else if (d < 0.075f) c = new Color(0.05f, 0.05f, 0.05f);
                            }
                            break;
                    }
                    // Opérculo (agalla) y ojo: blanco, iris y pupila.
                    if (Mathf.Abs(s - 0.8f) < 0.008f && v > 0.25f && v < 0.8f) c *= 0.75f;
                    float ex = (u - 0.9f) * TexW, ey = (v - 0.62f) * TexH;
                    float er = Mathf.Sqrt(ex * ex + ey * ey);
                    if ((ex - 1.3f) * (ex - 1.3f) + (ey - 1.3f) * (ey - 1.3f) < 1.1f) c = new Color(0.95f, 0.95f, 0.95f);   // brillo, corrido hacia arriba
                    else if (er < 3.4f) c = new Color(0.02f, 0.02f, 0.03f);     // pupila
                    else if (er < 5.4f) c = e == Especie.Franjas || e == Especie.Payaso ? new Color(0.9f, 0.55f, 0.1f) : new Color(0.85f, 0.85f, 0.8f);
                    // Escamas: un leve moteado.
                    c *= 0.94f + 0.06f * (float)rnd.NextDouble();
                    if (u < 0.05f) c = Color.Lerp(fin, c, 0.15f);
                    c.a = 1f;
                    px[y * TexW + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
