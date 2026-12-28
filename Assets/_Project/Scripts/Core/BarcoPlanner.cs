using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    public class ScreenSample
    {
        public float theta;   // grados; 0 = hacia la proa (+X), crece hacia el sur (a la derecha del timonel)
        public float x, z;    // posición de planta
    }

    public class AngleRange
    {
        public float a, b;
        public bool Contains(float t) { return t >= a && t <= b; }
    }

    /// <summary>
    /// Geometría de la sala del barco, calculada desde layout.json: cubierta fija con forma de casco, pilar
    /// como palo mayor, timón y pantalla envolvente en U (norte, este y sur) con huecos para las salidas.
    /// Plano en coordenadas de planta (X, Z). El Editor solo dibuja lo que se calcula aquí.
    /// </summary>
    public class BarcoPlan
    {
        public int roomId;
        public float roomX0, roomX1, roomZ0, roomZ1;
        public float innerX0, innerX1, innerZ0, innerZ1;     // rectángulo donde corre la pantalla
        public float viewerX, viewerZ;                        // centro desde donde se ve la pantalla
        public float deckX0, deckX1, deckZ, deckHalfBeam, deckHeight;
        public bool hasMast;
        public float mastX, mastZ;
        public float helmX, helmZ;
        public float screenBottom, screenTop, eyeHeight;
        public List<ScreenSample> screen = new List<ScreenSample>();
        public List<AngleRange> notches = new List<AngleRange>();

        public float ThetaMin { get { return screen[0].theta; } }
        public float ThetaMax { get { return screen[screen.Count - 1].theta; } }

        /// <summary>Ángulo dibujado en la pantalla (sin los huecos).</summary>
        public float Coverage
        {
            get
            {
                float c = ThetaMax - ThetaMin;
                foreach (var n in notches) c -= Math.Max(0f, Math.Min(n.b, ThetaMax) - Math.Max(n.a, ThetaMin));
                return c;
            }
        }

        public float AverageRadius
        {
            get
            {
                float s = 0;
                foreach (var p in screen) s += (float)Math.Sqrt((p.x - viewerX) * (p.x - viewerX) + (p.z - viewerZ) * (p.z - viewerZ));
                return s / screen.Count;
            }
        }

        /// <summary>Semiancho de la cubierta en x (casco: popa recta, proa en punta). Mismas constantes que el shader del agua.</summary>
        public float DeckHalfWidthAt(float x)
        {
            float t = (x - deckX0) / (deckX1 - deckX0);
            if (t < 0f || t > 1f) return 0f;
            return deckHalfBeam * (float)Math.Pow(1.0 - Math.Pow(t, 2.2), 0.6);
        }

        public bool DeckContains(float x, float z, float margin = 0f)
        {
            return x >= deckX0 + margin && x <= deckX1 - margin && Math.Abs(z - deckZ) <= DeckHalfWidthAt(x) - margin;
        }

        /// <summary>Radio de la pantalla en la dirección theta (interpolado); NaN si ahí no hay pantalla.</summary>
        public float RadiusAt(float theta)
        {
            if (theta < ThetaMin || theta > ThetaMax) return float.NaN;
            foreach (var n in notches) if (n.Contains(theta)) return float.NaN;
            for (int i = 0; i + 1 < screen.Count; i++)
            {
                if (theta > screen[i + 1].theta) continue;
                float t = (theta - screen[i].theta) / Math.Max(1e-6f, screen[i + 1].theta - screen[i].theta);
                float r0 = Radius(screen[i]), r1 = Radius(screen[i + 1]);
                return r0 + (r1 - r0) * t;
            }
            return Radius(screen[screen.Count - 1]);
        }

        float Radius(ScreenSample p)
        {
            return (float)Math.Sqrt((p.x - viewerX) * (p.x - viewerX) + (p.z - viewerZ) * (p.z - viewerZ));
        }

        public float ThetaOf(float x, float z)
        {
            return (float)(Math.Atan2(z - viewerZ, x - viewerX) * 180.0 / Math.PI);
        }
    }

    public static class BarcoPlanner
    {
        public const int BarcoRoomId = 4;
        public const float ScreenInset = 0.55f;     // la pantalla va 55 cm dentro de los muros (detrás quedan pilares y proyectores)
        public const float DeckLength = 3.8f;
        public const float DeckHalfBeam = 1.3f;
        public const float DeckHeight = 0.08f;      // escalón bajo (máx. 10 cm) para que nadie tropiece
        public const float SternOffset = 1.1f;      // popa a 1,1 m del muro de entrada: pasillo libre
        public const float SmoothDegrees = 8f;      // redondeo de las esquinas de la pantalla
        public const float NotchMargin = 0.3f;
        public const float EndTrimDegrees = 4f;
        public const float ScreenBottom = 0.10f, ScreenTop = 2.90f, EyeHeight = 1.45f;

        public static BarcoPlan Plan(LayoutDto d, int roomId = BarcoRoomId)
        {
            var room = d.rooms.FirstOrDefault(r => r.id == roomId);
            if (room == null) return null;
            var q = room.rects[0];
            var p = new BarcoPlan
            {
                roomId = roomId, roomX0 = q.x0, roomX1 = q.x1, roomZ0 = q.z0, roomZ1 = q.z1,
                innerX0 = q.x0 + ScreenInset, innerX1 = q.x1 - ScreenInset, innerZ0 = q.z0 + ScreenInset, innerZ1 = q.z1 - ScreenInset,
                deckHeight = DeckHeight, deckHalfBeam = DeckHalfBeam,
                screenBottom = ScreenBottom, screenTop = ScreenTop, eyeHeight = EyeHeight
            };

            // Palo mayor: el pilar de la sala más cercano al centro.
            var inside = d.pillars.Where(c => c.x > q.x0 && c.x < q.x1 && c.z > q.z0 && c.z < q.z1)
                                  .OrderBy(c => Dist2(c.x, c.z, q.CenterX, q.CenterZ)).ToList();
            if (inside.Count > 0) { p.hasMast = true; p.mastX = inside[0].x; p.mastZ = inside[0].z; }

            p.viewerX = q.x0 + 0.45f * (q.x1 - q.x0);
            p.viewerZ = p.hasMast ? p.mastZ : q.CenterZ;
            p.deckZ = p.viewerZ;
            p.deckX0 = q.x0 + SternOffset;
            p.deckX1 = p.deckX0 + DeckLength;
            p.helmX = (room.hasAnchor ? room.anchorX : p.deckX0 + 0.4f) + 1.3f;
            p.helmZ = p.deckZ;

            BuildScreen(p);
            BuildNotches(p, d, roomId);
            return p;
        }

        static void BuildScreen(BarcoPlan p)
        {
            // Abanico de rayos desde el centro hasta el rectángulo interior; la pantalla cubre los lados norte,
            // este y sur y se detiene en las dos esquinas del muro de entrada (oeste), que queda libre.
            // La esquina noroeste queda entre -180 y -90 grados y la suroeste entre 90 y 180: la pantalla va de una a otra pasando por 0.
            float lo = Deg(Math.Atan2(p.innerZ0 - p.viewerZ, p.innerX0 - p.viewerX));
            float hi = Deg(Math.Atan2(p.innerZ1 - p.viewerZ, p.innerX0 - p.viewerX));
            lo += EndTrimDegrees; hi -= EndTrimDegrees;   // los extremos se recortan para dejar libres las puertas del muro de entrada
            int n = (int)Math.Round((hi - lo) / 0.5f);
            var r = new float[n + 1];
            var th = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                th[i] = lo + (hi - lo) * i / n;
                r[i] = HitDistance(p, th[i]);
            }
            float step = (hi - lo) / n;
            int k = Math.Max(1, (int)Math.Round(SmoothDegrees / step));
            for (int i = 0; i <= n; i++)
            {
                float s = 0; int c = 0;
                for (int j = -k; j <= k; j++) { s += r[Math.Max(0, Math.Min(n, i + j))]; c++; }
                double a = th[i] * Math.PI / 180.0;
                float rs = Math.Min(s / c, r[i]);   // el promedio redondea las esquinas hacia adentro, nunca saca la pantalla del rectángulo
                p.screen.Add(new ScreenSample { theta = th[i], x = p.viewerX + rs * (float)Math.Cos(a), z = p.viewerZ + rs * (float)Math.Sin(a) });
            }
        }

        static float HitDistance(BarcoPlan p, float thetaDeg)
        {
            double a = thetaDeg * Math.PI / 180.0;
            float dx = (float)Math.Cos(a), dz = (float)Math.Sin(a);
            float best = float.MaxValue;
            if (dx > 1e-6f) best = Math.Min(best, (p.innerX1 - p.viewerX) / dx);
            if (dx < -1e-6f) best = Math.Min(best, (p.innerX0 - p.viewerX) / dx);
            if (dz > 1e-6f) best = Math.Min(best, (p.innerZ1 - p.viewerZ) / dz);
            if (dz < -1e-6f) best = Math.Min(best, (p.innerZ0 - p.viewerZ) / dz);
            return best;
        }

        static void BuildNotches(BarcoPlan p, LayoutDto d, int roomId)
        {
            foreach (var door in d.doors.Where(x => x.emergency && (x.a == roomId || x.b == roomId)))
            {
                float px = door.axis == "X" ? door.at : door.center, pz = door.axis == "X" ? door.center : door.at;
                float t = p.ThetaOf(px, pz);
                if (t < p.ThetaMin || t > p.ThetaMax) continue;
                float dist = (float)Math.Sqrt(Dist2(px, pz, p.viewerX, p.viewerZ));
                float half = Deg(Math.Atan((door.width / 2f + NotchMargin) / dist));
                p.notches.Add(new AngleRange { a = t - half, b = t + half });
            }
        }

        static float Deg(double rad) { return (float)(rad * 180.0 / Math.PI); }
        static float Dist2(float ax, float az, float bx, float bz) { return (ax - bx) * (ax - bx) + (az - bz) * (az - bz); }
    }
}
