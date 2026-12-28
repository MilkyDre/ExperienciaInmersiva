using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    public class TourStop
    {
        public int roomId;
        public float distance;   // metros recorridos sobre la trayectoria
        public float x, z;       // posición de planta del punto de parada
        public bool hasLook;     // la cámara mira hacia (lookX, lookZ) mientras se detiene
        public float lookX, lookZ, lookY;   // lookY = 0: a la altura de los ojos
        public float y;          // altura del suelo en la parada
        public int floor;        // 0 = centro de un solo piso
    }

    /// <summary>Trayectoria de la cámara guiada (polilínea suave en coordenadas de planta).</summary>
    public class TourPath
    {
        public float[] xs, zs, cum;
        public float[] ys;       // altura del suelo por punto; null = todo a nivel 0
        public int[] floors;     // piso por punto; null = un solo piso
        public int[] legs;       // tramo caminable por punto; null = todo es un solo tramo
        public List<TourStop> stops = new List<TourStop>();

        public float Length { get { return cum[cum.Length - 1]; } }

        public void Sample(float d, out float x, out float z)
        {
            d = Math.Max(0f, Math.Min(Length, d));
            int i = Segment(d);
            float seg = cum[i + 1] - cum[i];
            float t = seg > 1e-6f ? (d - cum[i]) / seg : 0f;
            x = xs[i] + (xs[i + 1] - xs[i]) * t;
            z = zs[i] + (zs[i + 1] - zs[i]) * t;
        }

        /// <summary>Altura del suelo a la distancia d.</summary>
        public float SampleY(float d)
        {
            if (ys == null) return 0f;
            d = Math.Max(0f, Math.Min(Length, d));
            int i = Segment(d);
            float seg = cum[i + 1] - cum[i];
            float t = seg > 1e-6f ? (d - cum[i]) / seg : 0f;
            return ys[i] + (ys[i + 1] - ys[i]) * t;
        }

        int LegAt(float d)
        {
            if (legs == null) return 0;
            d = Math.Max(0f, Math.Min(Length, d));
            int i = Segment(d);
            return d >= cum[i + 1] - 1e-4f ? legs[i + 1] : legs[i];
        }

        /// <summary>false si entre ambas distancias hay una losa o un muro sin paso: la cámara no vuela, corta con un fundido.</summary>
        public bool SameLeg(float a, float b) { return LegAt(a) == LegAt(b); }

        /// <summary>
        /// Distancia sobre la trayectoria del punto más cercano a (x, z), buscando solo desde 'from' en adelante
        /// (el hall se cruza dos veces: sin esto una parada podría caer en la primera pasada).
        /// </summary>
        public float Project(float x, float z, float from = 0f)
        {
            float best = float.MaxValue, bestD = from;
            for (int i = 0; i + 1 < xs.Length; i++)
            {
                if (cum[i + 1] < from) continue;
                float vx = xs[i + 1] - xs[i], vz = zs[i + 1] - zs[i];
                float l2 = vx * vx + vz * vz;
                float t = l2 > 1e-9f ? ((x - xs[i]) * vx + (z - zs[i]) * vz) / l2 : 0f;
                t = Math.Max(0f, Math.Min(1f, t));
                float px = xs[i] + vx * t, pz = zs[i] + vz * t;
                float dd = (px - x) * (px - x) + (pz - z) * (pz - z);
                float cand = cum[i] + (float)Math.Sqrt(l2) * t;
                if (cand < from) continue;
                if (dd < best) { best = dd; bestD = cand; }
            }
            return bestD;
        }

        int Segment(float d)
        {
            int lo = 0, hi = cum.Length - 2;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (cum[mid] <= d) lo = mid; else hi = mid - 1;
            }
            return lo;
        }
    }

    /// <summary>
    /// Arma la trayectoria: por cada puerta del recorrido, un punto antes, el centro y un punto después
    /// (en línea recta, perpendicular al muro) y un punto de parada en cada sala. Luego suaviza las curvas.
    /// </summary>
    public static class TourPlanner
    {
        public const float Approach = 0.9f;

        class P { public float x, z; public int stopRoom = -1; }

        /// <summary>Separación artificial entre tramos: obliga a la cámara a cortar en vez de atravesar la losa o el muro.</summary>
        public const float LegGap = 5f;

        /// <summary>Trayectoria ya calculada (centro de varios pisos): solo mide distancias y ubica las paradas.</summary>
        static TourPath BuildFixed(LayoutDto d)
        {
            var rooms = d.rooms.ToDictionary(r => r.id);
            var pts = d.path;
            var path = new TourPath
            {
                xs = pts.Select(p => p.x).ToArray(), zs = pts.Select(p => p.z).ToArray(),
                ys = pts.Select(p => p.y).ToArray(), floors = pts.Select(p => p.floor).ToArray(), legs = pts.Select(p => p.leg).ToArray(),
                cum = new float[pts.Count]
            };
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0)
                {
                    float dx = path.xs[i] - path.xs[i - 1], dz = path.zs[i] - path.zs[i - 1];
                    path.cum[i] = path.cum[i - 1] + (pts[i].leg != pts[i - 1].leg ? LegGap : (float)Math.Sqrt(dx * dx + dz * dz));
                }
                if (pts[i].stop < 0) continue;
                var r = rooms[pts[i].stop];
                path.stops.Add(new TourStop
                {
                    roomId = r.id, x = pts[i].x, z = pts[i].z, y = pts[i].y, floor = pts[i].floor, distance = path.cum[i],
                    hasLook = r.hasLook, lookX = r.lookX, lookZ = r.lookZ, lookY = r.lookY
                });
            }
            return path;
        }

        public static TourPath Build(LayoutDto d)
        {
            if (d.path != null && d.path.Count > 1) return BuildFixed(d);
            var rooms = d.rooms.ToDictionary(r => r.id);
            var pts = new List<P>();
            var order = d.route;

            for (int i = 1; i < order.Count; i++)
            {
                var prev = rooms[order[i - 1]];
                var room = rooms[order[i]];
                var door = d.doors.First(x => !x.emergency &&
                    ((x.a == prev.id && x.b == room.id) || (x.a == room.id && x.b == prev.id)));
                int dir = DirectionInto(room, door);
                float cx = door.axis == "X" ? door.at : door.center;
                float cz = door.axis == "X" ? door.center : door.at;
                float nx = door.axis == "X" ? dir : 0, nz = door.axis == "X" ? 0 : dir;

                // Parada en la sala anterior (si es una sala del recorrido), antes de cruzar.
                if (prev.kind == RoomKind.Route) pts.Add(Anchor(prev));
                pts.Add(new P { x = cx - nx * Approach, z = cz - nz * Approach });
                pts.Add(new P { x = cx, z = cz });
                pts.Add(new P { x = cx + nx * Approach, z = cz + nz * Approach });
            }

            var smooth = Chaikin(Chaikin(pts));
            var path = new TourPath();
            path.xs = smooth.Select(p => p.x).ToArray();
            path.zs = smooth.Select(p => p.z).ToArray();
            path.cum = new float[path.xs.Length];
            for (int i = 1; i < path.xs.Length; i++)
            {
                float dx = path.xs[i] - path.xs[i - 1], dz = path.zs[i] - path.zs[i - 1];
                path.cum[i] = path.cum[i - 1] + (float)Math.Sqrt(dx * dx + dz * dz);
            }

            // Paradas, en el orden del recorrido (salas 0..14).
            foreach (int id in order)
            {
                var r = rooms[id];
                if (r.kind != RoomKind.Route) continue;
                var a = Anchor(r);
                float from = path.stops.Count > 0 ? path.stops[path.stops.Count - 1].distance + 0.5f : 0f;
                path.stops.Add(new TourStop
                {
                    roomId = id, x = a.x, z = a.z, distance = path.Project(a.x, a.z, from),
                    hasLook = r.hasLook, lookX = r.lookX, lookZ = r.lookZ, lookY = r.lookY
                });
            }
            return path;
        }

        public static void AnchorOf(RoomDto r, out float x, out float z)
        {
            var a = Anchor(r); x = a.x; z = a.z;
        }

        static P Anchor(RoomDto r)
        {
            if (r.hasAnchor) return new P { x = r.anchorX, z = r.anchorZ, stopRoom = r.id };
            var q = r.rects[0];
            return new P { x = q.CenterX, z = q.CenterZ, stopRoom = r.id };
        }

        // +1 / -1: sentido (sobre el eje perpendicular al muro) para pasar de la sala anterior a 'room'.
        static int DirectionInto(RoomDto room, DoorDto door)
        {
            foreach (var q in room.rects)
            {
                float low = door.axis == "X" ? q.x1 : q.z1, high = door.axis == "X" ? q.x0 : q.z0;
                if (Math.Abs(low - door.at) < 0.02f) return -1;   // la sala está del lado de coordenadas menores
                if (Math.Abs(high - door.at) < 0.02f) return +1;
            }
            throw new InvalidOperationException("Puerta " + door.id + " no toca la sala " + room.id);
        }

        // Corte de esquinas (Chaikin) conservando primer y último punto.
        static List<P> Chaikin(List<P> pts)
        {
            if (pts.Count < 3) return pts;
            var o = new List<P> { pts[0] };
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                if (i > 0) o.Add(new P { x = 0.75f * a.x + 0.25f * b.x, z = 0.75f * a.z + 0.25f * b.z });
                if (i + 1 < pts.Count - 1) o.Add(new P { x = 0.25f * a.x + 0.75f * b.x, z = 0.25f * a.z + 0.75f * b.z });
            }
            o.Add(pts[pts.Count - 1]);
            // Quitar puntos casi repetidos.
            var res = new List<P> { o[0] };
            for (int i = 1; i < o.Count; i++)
            {
                var l = res[res.Count - 1];
                if ((o[i].x - l.x) * (o[i].x - l.x) + (o[i].z - l.z) * (o[i].z - l.z) > 1e-6f) res.Add(o[i]);
            }
            return res;
        }
    }
}
