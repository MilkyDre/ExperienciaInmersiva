using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    /// <summary>
    /// Reglas de la utilería (P01 a P08): los objetos quedan dentro de su sala, no tapan puertas, pasillos de emergencia
    /// ni la trayectoria de la cámara, no chocan con pilares ni entre sí, y cada sala inmersiva tiene sus piezas clave.
    /// </summary>
    public static class PropValidator
    {
        public const float WallMargin = 0.12f;
        public const float PathClearance = 0.8f;
        public const float DoorClearance = 0.9f;
        public const float EmergencyClearance = 1.1f;
        public const float PillarClearance = 0.25f;   // desde el centro del pilar hasta el borde del objeto

        // Piezas obligatorias por sala: (sala, tipo, mínimo).
        static object[][] Required => new[]
        {
            new object[] { 1, "pedestal_holo", 2 }, new object[] { 1, "arenero", 1 },
            new object[] { 5, "barril", 2 }, new object[] { 5, "cofre", 1 },
            new object[] { 6, "maqueta", 1 },
            new object[] { 8, "coral", 3 },
            new object[] { 3, "puesto_pc", 2 }, new object[] { 3, "pantalla_clase", 1 },
            new object[] { 11, "soporte_rv", 2 }, new object[] { 11, "estacion_visores", 1 },
            new object[] { 12, "banco_taller", 1 }, new object[] { 12, "impresora_3d", 2 },
            new object[] { 14, "cojin", 2 },
        };

        public static List<ValidationIssue> Validate(LayoutDto d, TourPath path, PropsFile file)
        {
            var issues = new List<ValidationIssue>();
            Action<string, string> err = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Error, Code = c, Message = m });
            var rooms = d.rooms.ToDictionary(r => r.id);
            var samples = SamplePath(path);

            for (int i = 0; i < file.props.Count; i++)
            {
                var p = file.props[i];
                string name = "'" + p.kind + "' de la sala " + p.room + " en (" + p.x.ToString("0.0") + "; " + p.z.ToString("0.0") + ")";
                RoomDto room;
                if (!rooms.TryGetValue(p.room, out room)) { err("P01", name + ": la sala no existe."); continue; }

                var box = Aabb(p);
                // P01: dentro de la sala con margen.
                bool inside = room.rects.Any(q => box[0] >= q.x0 + WallMargin && box[1] <= q.x1 - WallMargin && box[2] >= q.z0 + WallMargin && box[3] <= q.z1 - WallMargin);
                if (!inside) err("P01", name + " no cabe dentro de la sala (margen " + WallMargin.ToString("0.00") + " m).");

                // P08: no llega al techo (lo que cuelga del techo o va sobre una mesa, solo no lo atraviesa).
                if (p.y <= 0f && p.h > d.shell.clearHeight - 0.3f) err("P08", name + " mide " + p.h.ToString("0.0") + " m y casi toca el techo.");
                if (p.y > 0f && p.y + p.h > d.shell.clearHeight + 0.001f) err("P08", name + " atraviesa el techo (llega a " + (p.y + p.h).ToString("0.00") + " m).");

                // P02: lejos de la trayectoria de la cámara (que también es el camino de los visitantes).
                float near = float.MaxValue;
                foreach (var s in samples) near = Math.Min(near, DistToBox(s[0], s[1], box));
                if (near < PathClearance) err("P02", name + " queda a " + near.ToString("0.00") + " m del recorrido (mínimo " + PathClearance.ToString("0.0") + " m).");

                // P03: lejos de las puertas de su sala (las de emergencia, más).
                foreach (var door in d.doors.Where(x => x.a == p.room || x.b == p.room))
                {
                    float cx = door.axis == "X" ? door.at : door.center, cz = door.axis == "X" ? door.center : door.at;
                    float need = door.emergency ? EmergencyClearance : DoorClearance;
                    float dist = DistToBox(cx, cz, box);
                    if (dist < need) err("P03", name + " queda a " + dist.ToString("0.00") + " m de la puerta " + door.id + " (mínimo " + need.ToString("0.0") + " m).");
                }

                // P04: pilares.
                foreach (var pil in d.pillars)
                    if (DistToBox(pil.x, pil.z, box) < PillarClearance)
                        err("P04", name + " choca con el pilar (" + pil.x.ToString("0.0") + "; " + pil.z.ToString("0.0") + ").");

                // P05: entre objetos de la misma sala (0,05 m de aire).
                for (int j = i + 1; j < file.props.Count; j++)
                {
                    var q = file.props[j];
                    if (q.room != p.room) continue;
                    if (p.y >= q.y + q.h - 0.01f || q.y >= p.y + p.h - 0.01f) continue;   // uno encima del otro (sobre la mesa, colgando)
                    var b2 = Aabb(q);
                    // Apoyado sobre la cubierta del otro (notas sobre una mesa más baja que sus sillas): cabe dentro de su planta.
                    if ((p.y > 0f && box[0] >= b2[0] && box[1] <= b2[1] && box[2] >= b2[2] && box[3] <= b2[3])
                        || (q.y > 0f && b2[0] >= box[0] && b2[1] <= box[1] && b2[2] >= box[2] && b2[3] <= box[3])) continue;
                    if (box[0] < b2[1] + 0.05f && box[1] > b2[0] - 0.05f && box[2] < b2[3] + 0.05f && box[3] > b2[2] - 0.05f)
                        err("P05", name + " se superpone con '" + q.kind + "' en (" + q.x.ToString("0.0") + "; " + q.z.ToString("0.0") + ").");
                }
            }

            // P07: piezas clave de cada sala.
            foreach (var r in Required)
            {
                int room = (int)r[0]; string kind = (string)r[1]; int min = (int)r[2];
                int n = file.props.Count(p => p.room == room && p.kind == kind);
                if (n < min) err("P07", "La sala " + room + " necesita al menos " + min + " '" + kind + "' (hay " + n + ").");
            }
            return issues;
        }

        /// <summary>Caja que envuelve al objeto ya girado: xMin, xMax, zMin, zMax.</summary>
        public static float[] Aabb(PropDto p)
        {
            double a = p.rot * Math.PI / 180.0;
            float c = (float)Math.Abs(Math.Cos(a)), s = (float)Math.Abs(Math.Sin(a));
            float hx = (p.w * c + p.d * s) / 2f, hz = (p.w * s + p.d * c) / 2f;
            return new[] { p.x - hx, p.x + hx, p.z - hz, p.z + hz };
        }

        public static float DistToBox(float x, float z, float[] box)
        {
            float dx = Math.Max(Math.Max(box[0] - x, x - box[1]), 0f);
            float dz = Math.Max(Math.Max(box[2] - z, z - box[3]), 0f);
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        static List<float[]> SamplePath(TourPath path)
        {
            var l = new List<float[]>();
            for (float s = 0; s <= path.Length; s += 0.1f)
            {
                float x, z; path.Sample(s, out x, out z);
                l.Add(new[] { x, z });
            }
            return l;
        }
    }

    /// <summary>
    /// Luces de techo de las salas iluminadas y semioscuras: un foco hacia abajo por celda de ~3 m. El cono llega al piso solo hasta
    /// el muro más cercano (-5 cm), así una sala iluminada no filtra luz a la sala oscura de al lado (sin sombras en tiempo real).
    /// </summary>
    public static class LightPlanner
    {
        public const float Cell = 3.2f;
        public const float CeilingY = 3.0f;

        /// <summary>Luz localizada bajo lámparas y sobre mesas; el cono queda dentro de la sala.</summary>
        public static List<LightSpot> Accents(LayoutDto d, PropsFile props)
        {
            var result = new List<LightSpot>();
            foreach (var p in props.props)
            {
                bool pendant = p.kind == "lampara_techo";
                bool work = p.kind == "mesa_tablets" || p.kind == "mesa_robots";
                if (!pendant && !work) continue;
                var room = d.rooms.First(r => r.id == p.room);
                if (room.lighting == Lighting.Dark || room.lighting == Lighting.Natural) continue;
                var rect = room.rects.First(q => p.x >= q.x0 && p.x <= q.x1 && p.z >= q.z0 && p.z <= q.z1);
                float y = pendant ? p.y - 0.04f : d.shell.clearHeight - 0.16f;
                float wall = Math.Min(Math.Min(p.x - rect.x0, rect.x1 - p.x), Math.Min(p.z - rect.z0, rect.z1 - p.z));
                float radius = Math.Min(1.3f, wall - 0.18f);
                if (radius <= 0.1f || y <= 0f) continue;
                result.Add(new LightSpot {
                    roomId = p.room, x = p.x, z = p.z, y = y,
                    floorRadius = radius, spotAngle = 2f * (float)(Math.Atan(radius / y) * 180 / Math.PI),
                    range = (float)Math.Sqrt(y * y + radius * radius) + 0.15f,
                    intensity = p.room == 0 ? 2.4f : 3.5f,
                    temperature = p.room == 0 ? 3000f : 4200f,
                    lighting = room.lighting, panelW = pendant ? 0f : 0.12f
                });
            }
            return result;
        }

        public static List<LightSpot> Plan(LayoutDto d)
        {
            var list = new List<LightSpot>();
            foreach (var r in d.rooms)
            {
                if (r.kind != RoomKind.Route && r.kind != RoomKind.Entry) continue;
                if (r.lighting == Lighting.Dark || r.lighting == Lighting.Natural) continue;
                var q = r.rects[0];
                float w = q.x1 - q.x0, h = q.z1 - q.z0;
                int nx = Math.Max(1, (int)Math.Round(w / Cell)), nz = Math.Max(1, (int)Math.Round(h / Cell));
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float x = q.x0 + w * (ix + 0.5f) / nx, z = q.z0 + h * (iz + 0.5f) / nz;
                        float wall = Math.Min(Math.Min(x - q.x0, q.x1 - x), Math.Min(z - q.z0, q.z1 - z));
                        float floorRadius = Math.Max(0.8f, wall - 0.05f);
                        float spot = 2f * (float)(Math.Atan(floorRadius / CeilingY) * 180.0 / Math.PI);
                        float intensity = r.lighting == Lighting.Lit ? 3.2f : r.lighting == Lighting.Passage ? 2.2f : 1.3f;
                        list.Add(new LightSpot
                        {
                            roomId = r.id, x = x, z = z, y = CeilingY, floorRadius = floorRadius, spotAngle = spot,
                            range = (float)Math.Sqrt(CeilingY * CeilingY + floorRadius * floorRadius) + 0.3f,
                            intensity = intensity, panelW = Math.Min(1.4f, w / nx * 0.5f), panelD = 0.5f, lighting = r.lighting
                        });
                    }
            }
            return list;
        }
    }
}
