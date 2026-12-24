using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    /// <summary>Comprueba que la trayectoria de la cámara guiada sea física y narrativamente correcta.</summary>
    public static class TourValidator
    {
        public const float CameraRadius = 0.25f;     // margen a muros
        public const float PillarClearance = 0.5f;   // distancia mínima al centro de un pilar (0,175 + 0,3)

        public static List<ValidationIssue> Validate(LayoutDto d, TourPath path, RoomInfoFile info = null)
        {
            var issues = new List<ValidationIssue>();
            Action<string, string> err = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Error, Code = c, Message = m });

            var rooms = d.rooms.ToDictionary(r => r.id);
            // Con trayectoria ya calculada (edificio IFC) los muros no salen de las puertas del layout: esos puntos los garantiza el NavMesh.
            bool fixedPath = d.path != null && d.path.Count > 1;
            var walls = fixedPath ? new List<WallBox>() : WallPlanner.Plan(d).Where(b => b.kind == "wall").ToList();

            // T01: ningún tramo atraviesa un muro (con margen de cámara).
            int hits = 0;
            for (int i = 0; i + 1 < path.xs.Length && hits < 5; i++)
                foreach (var w in walls)
                    if (SegmentHitsBox(path.xs[i], path.zs[i], path.xs[i + 1], path.zs[i + 1],
                                       w.x0 - CameraRadius, w.x1 + CameraRadius, w.z0 - CameraRadius, w.z1 + CameraRadius))
                    {
                        err("T01", "La trayectoria choca con un muro cerca de (" + path.xs[i].ToString("0.0") + "; " + path.zs[i].ToString("0.0") + ").");
                        hits++; break;
                    }

            // T02: distancia a pilares.
            foreach (var p in d.pillars)
            {
                float dist = DistanceToPath(path, p.x, p.z);
                if (dist < PillarClearance)
                    err("T02", "La trayectoria pasa a " + dist.ToString("0.00") + " m del pilar (" + p.x.ToString("0.0") + "; " + p.z.ToString("0.0") + ") (mínimo " + PillarClearance.ToString("0.0") + " m).");
            }

            // T03: una parada por sala del recorrido, dentro de su sala con margen.
            var routeRooms = d.route.Where(id => rooms[id].kind == RoomKind.Route).ToList();
            if (path.stops.Count != routeRooms.Count)
                err("T03", "Hay " + path.stops.Count + " paradas y " + routeRooms.Count + " salas del recorrido.");
            else
                for (int i = 0; i < routeRooms.Count; i++)
                {
                    var s = path.stops[i];
                    if (s.roomId != routeRooms[i]) err("T03", "Parada " + i + " no corresponde a la sala " + routeRooms[i] + ".");
                    var q = rooms[s.roomId].rects.FirstOrDefault(r => s.x >= r.x0 + 0.4f && s.x <= r.x1 - 0.4f && s.z >= r.z0 + 0.4f && s.z <= r.z1 - 0.4f);
                    if (q == null) err("T03", "La parada de la sala " + s.roomId + " queda fuera de la sala o pegada a un muro.");
                    if (i > 0 && s.distance <= path.stops[i - 1].distance + 1f)
                        err("T04", "Las paradas " + (i - 1) + " y " + i + " no avanzan sobre la trayectoria.");
                }

            // T05: pasa por el centro de cada puerta del recorrido, en orden.
            float last = -1;
            for (int i = 1; i < d.route.Count && !fixedPath; i++)
            {
                int a = d.route[i - 1], b = d.route[i];
                var door = d.doors.First(x => !x.emergency && ((x.a == a && x.b == b) || (x.a == b && x.b == a)));
                float cx = door.axis == "X" ? door.at : door.center, cz = door.axis == "X" ? door.center : door.at;
                float dd = path.Project(cx, cz);
                float px, pz; path.Sample(dd, out px, out pz);
                float off = (float)Math.Sqrt((px - cx) * (px - cx) + (pz - cz) * (pz - cz));
                if (off > 0.15f) err("T05", "La trayectoria no pasa por el centro de la puerta " + door.id + " (desvío " + off.ToString("0.00") + " m).");
                if (dd <= last) err("T05", "La puerta " + door.id + " se cruza fuera de orden.");
                last = dd;
            }

            // T06: toda sala del recorrido tiene ficha completa.
            if (info != null)
                foreach (int id in routeRooms)
                {
                    var f = info.Find(id);
                    if (f == null) { err("T06", "Falta la ficha de la sala " + id + "."); continue; }
                    if (string.IsNullOrWhiteSpace(f.titulo) || string.IsNullOrWhiteSpace(f.queSeHace) ||
                        string.IsNullOrWhiteSpace(f.tecnologia) || f.resguardos == null || f.resguardos.Count == 0)
                        err("T06", "La ficha de la sala " + id + " está incompleta (título, qué se hace, tecnología y resguardos).");
                }
            return issues;
        }

        public static float DistanceToPath(TourPath path, float x, float z)
        {
            float d = path.Project(x, z), px, pz;
            path.Sample(d, out px, out pz);
            return (float)Math.Sqrt((px - x) * (px - x) + (pz - z) * (pz - z));
        }

        // Segmento contra caja (método de las losas, 2D).
        static bool SegmentHitsBox(float x0, float z0, float x1, float z1, float bx0, float bx1, float bz0, float bz1)
        {
            float tmin = 0, tmax = 1, dx = x1 - x0, dz = z1 - z0;
            if (!Slab(x0, dx, bx0, bx1, ref tmin, ref tmax)) return false;
            if (!Slab(z0, dz, bz0, bz1, ref tmin, ref tmax)) return false;
            return tmax > tmin + 1e-6f;
        }

        static bool Slab(float o, float dir, float lo, float hi, ref float tmin, ref float tmax)
        {
            if (Math.Abs(dir) < 1e-9f) return o > lo && o < hi;
            float t1 = (lo - o) / dir, t2 = (hi - o) / dir;
            if (t1 > t2) { var t = t1; t1 = t2; t2 = t; }
            tmin = Math.Max(tmin, t1); tmax = Math.Min(tmax, t2);
            return tmin < tmax;
        }
    }
}
