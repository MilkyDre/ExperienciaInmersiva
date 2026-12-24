using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    public class SkyStar
    {
        public string name;
        public float u, v;   // 0..1 dentro del cuadro de la constelación (v hacia arriba)
        public SkyStar(string name, float u, float v) { this.name = name; this.u = u; this.v = v; }
    }

    public class Constellation
    {
        public string name;
        public string note;
        public float widthMeters, heightMeters;
        public List<SkyStar> stars = new List<SkyStar>();
        public List<int[]> edges = new List<int[]>();   // pares de índices de estrellas
    }

    /// <summary>Constelaciones del cielo de Elqui (dibujos esquemáticos, no cartas astronómicas exactas).</summary>
    public static class SkyCatalog
    {
        public static Constellation CruzDelSur()
        {
            var c = new Constellation { name = "Cruz del Sur", widthMeters = 1.5f, heightMeters = 1.8f,
                note = "Sirve para encontrar el sur: alargando su palo mayor se llega al polo sur celeste." };
            c.stars.Add(new SkyStar("Acrux", 0.52f, 0.02f));
            c.stars.Add(new SkyStar("Gacrux", 0.50f, 0.98f));
            c.stars.Add(new SkyStar("Mimosa", 0.06f, 0.42f));
            c.stars.Add(new SkyStar("Imai", 0.94f, 0.62f));
            c.stars.Add(new SkyStar("Ginan", 0.80f, 0.26f));   // la quinta, pequeña: adorno
            c.edges.Add(new[] { 0, 1 });
            c.edges.Add(new[] { 2, 3 });
            return c;
        }

        public static Constellation Orion()
        {
            var c = new Constellation { name = "Orión", widthMeters = 1.6f, heightMeters = 2.0f,
                note = "El cazador: las tres estrellas del cinturón se ven alineadas en el cielo de verano." };
            c.stars.Add(new SkyStar("Betelgeuse", 0.12f, 0.88f));   // 0
            c.stars.Add(new SkyStar("Bellatrix", 0.88f, 0.86f));    // 1
            c.stars.Add(new SkyStar("Meissa", 0.50f, 1.00f));       // 2
            c.stars.Add(new SkyStar("Alnitak", 0.34f, 0.52f));      // 3
            c.stars.Add(new SkyStar("Alnilam", 0.50f, 0.48f));      // 4
            c.stars.Add(new SkyStar("Mintaka", 0.66f, 0.44f));      // 5
            c.stars.Add(new SkyStar("Saiph", 0.16f, 0.04f));        // 6
            c.stars.Add(new SkyStar("Rigel", 0.86f, 0.00f));        // 7
            foreach (var e in new[] { new[] { 2, 0 }, new[] { 2, 1 }, new[] { 0, 3 }, new[] { 1, 5 }, new[] { 3, 4 }, new[] { 4, 5 }, new[] { 3, 6 }, new[] { 5, 7 } })
                c.edges.Add(e);
            return c;
        }
    }

    /// <summary>
    /// Juego de trazar constelaciones con el dedo: se parte en una estrella y se arrastra hasta otra unida a ella
    /// por una línea de la constelación. Tocar una estrella que no corresponde no hace nada (sin castigo).
    /// </summary>
    public class ConstellationGame
    {
        public readonly Constellation C;
        readonly bool[] done;
        int last = -1;

        public ConstellationGame(Constellation c) { C = c; done = new bool[c.edges.Count]; }

        public int EdgesDone { get { return done.Count(d => d); } }
        public bool Complete { get { return EdgesDone == done.Length; } }
        public bool IsEdgeDone(int edge) { return done[edge]; }
        public int LastStar { get { return last; } }

        public void BeginStroke(int star) { last = star; }
        public void EndStroke() { last = -1; }

        /// <summary>El dedo pasa por 'star'. Devuelve el índice de la línea completada, o -1.</summary>
        public int Touch(int star)
        {
            if (last < 0 || star == last) { if (last < 0) last = star; return -1; }
            for (int e = 0; e < C.edges.Count; e++)
            {
                var p = C.edges[e];
                bool joins = (p[0] == last && p[1] == star) || (p[1] == last && p[0] == star);
                if (!joins) continue;
                last = star;
                if (done[e]) return -1;
                done[e] = true;
                return e;
            }
            return -1;   // estrella no unida a la actual: se ignora y se sigue desde la última válida
        }

        /// <summary>Estrella más cercana a (x, z) dentro de 'radius' (mismas unidades), o -1.</summary>
        public int NearestStar(float x, float z, float radius, Func<SkyStar, float[]> toPlan)
        {
            int best = -1; float bd = radius * radius;
            for (int i = 0; i < C.stars.Count; i++)
            {
                var p = toPlan(C.stars[i]);
                float d = (p[0] - x) * (p[0] - x) + (p[1] - z) * (p[1] - z);
                if (d <= bd) { bd = d; best = i; }
            }
            return best;
        }

        public void Reset() { for (int i = 0; i < done.Length; i++) done[i] = false; last = -1; }
    }

    /// <summary>Dónde cuelga cada constelación en el cielorraso de la sala (planta X, Z) vista por quien mira hacia el poniente.</summary>
    public static class SkyPlan
    {
        /// <summary>Quien mira hacia -X y levanta la vista ve: arriba = -X, derecha = -Z de planta (norte).</summary>
        public static float[] ToPlan(Constellation c, SkyStar s, float centerX, float centerZ)
        {
            float x = centerX - (s.v - 0.5f) * c.heightMeters;
            float z = centerZ - (s.u - 0.5f) * c.widthMeters;
            return new[] { x, z };
        }
    }
}
