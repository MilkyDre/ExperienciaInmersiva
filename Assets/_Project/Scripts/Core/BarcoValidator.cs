using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    /// <summary>
    /// Reglas de la sala del barco (códigos B01 a B09). Protegen lo que importa en una sala oscura con niños:
    /// pasillos libres, salida de emergencia abierta, escalón bajo y nada que parpadee.
    /// </summary>
    public static class BarcoValidator
    {
        public const float MinClearance = 0.9f;       // paso mínimo entre cubierta y muros
        public const float MaxStep = 0.10f;           // alto máximo de la cubierta
        public const float MinCoverage = 200f;        // grados de pantalla dibujada (objetivo ~250, ver nota en docs/HITO4.md)

        public static List<ValidationIssue> Validate(LayoutDto d, BarcoPlan p)
        {
            var issues = new List<ValidationIssue>();
            Action<string, string> err = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Error, Code = c, Message = m });
            Action<string, string> info = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Info, Code = c, Message = m });
            if (p == null) { err("B00", "No existe la sala del barco (id " + BarcoPlanner.BarcoRoomId + ")."); return issues; }

            // B01: la cubierta cabe dentro de la pantalla con 25 cm de aire.
            float m = 0.25f;
            if (p.deckX1 > p.innerX1 - m || p.deckX0 < p.innerX0 || p.deckZ - p.deckHalfBeam < p.innerZ0 + m || p.deckZ + p.deckHalfBeam > p.innerZ1 - m)
                err("B01", "La cubierta no cabe dentro de la pantalla (quedaría pegada o tras ella).");

            // B02: escalón bajo.
            if (p.deckHeight > MaxStep) err("B02", "La cubierta sube " + p.deckHeight.ToString("0.00") + " m (máximo " + MaxStep.ToString("0.00") + " m).");

            // B03: pasillo libre entre la popa y el muro de entrada, y entre la cubierta y la pantalla norte/sur.
            float west = p.deckX0 - (p.roomX0 + d.shell.wallThickness / 2f);
            if (west < MinClearance) err("B03", "Entre la popa y el muro de entrada hay " + west.ToString("0.00") + " m (mínimo " + MinClearance.ToString("0.0") + " m).");
            float north = (p.deckZ - p.deckHalfBeam) - p.innerZ0, south = p.innerZ1 - (p.deckZ + p.deckHalfBeam);
            if (north < MinClearance || south < MinClearance)
                err("B03", "Entre la cubierta y la pantalla norte/sur hay " + Math.Min(north, south).ToString("0.00") + " m (mínimo " + MinClearance.ToString("0.0") + " m).");

            // B04: los pilares de la sala son el palo mayor (dentro de la cubierta) o quedan detrás de la pantalla.
            foreach (var c in d.pillars.Where(c => c.x > p.roomX0 && c.x < p.roomX1 && c.z > p.roomZ0 && c.z < p.roomZ1))
            {
                if (p.DeckContains(c.x, c.z, d.pillarSize / 2f + 0.1f)) continue;   // palo mayor
                bool hidden = true;
                float h = d.pillarSize / 2f;
                foreach (var corner in new[] { new[] { -h, -h }, new[] { h, -h }, new[] { h, h }, new[] { -h, h } })
                {
                    float x = c.x + corner[0], z = c.z + corner[1];
                    float r = p.RadiusAt(p.ThetaOf(x, z));
                    if (float.IsNaN(r)) continue;   // fuera de la pantalla o en un hueco: no la tapa
                    float dist = (float)Math.Sqrt((x - p.viewerX) * (x - p.viewerX) + (z - p.viewerZ) * (z - p.viewerZ));
                    if (dist < r + 0.03f) hidden = false;
                }
                if (!hidden) err("B04", "El pilar (" + c.x.ToString("0.0") + "; " + c.z.ToString("0.0") + ") sobresale de la pantalla y no es el palo mayor.");
            }

            // B05: toda puerta de emergencia que mira a la pantalla tiene su hueco. B07: las puertas del muro de entrada quedan libres.
            foreach (var door in d.doors.Where(x => x.a == p.roomId || x.b == p.roomId))
            {
                float px = door.axis == "X" ? door.at : door.center, pz = door.axis == "X" ? door.center : door.at;
                float t = p.ThetaOf(px, pz);
                bool onScreen = t >= p.ThetaMin && t <= p.ThetaMax;
                if (onScreen && !p.notches.Any(n => n.Contains(t)))
                    err("B05", "La puerta " + door.id + " queda tapada por la pantalla (falta el hueco).");
                if (onScreen)
                {
                    var n = p.notches.FirstOrDefault(x => x.Contains(t));
                    if (n != null)
                    {
                        float dist = (float)Math.Sqrt((px - p.viewerX) * (px - p.viewerX) + (pz - p.viewerZ) * (pz - p.viewerZ));
                        float widthAtDoor = 2f * dist * (float)Math.Tan((n.b - n.a) / 2.0 * Math.PI / 180.0);
                        if (widthAtDoor < door.width + 0.2f) err("B05", "El hueco de la puerta " + door.id + " es más angosto que la puerta.");
                    }
                }
                else
                {
                    // Puerta en el muro de entrada: los extremos de la pantalla no pueden estorbar su paso.
                    var a = DoorSegment(door);
                    foreach (var e in new[] { p.screen[0], p.screen[p.screen.Count - 1] })
                    {
                        float dist = DistanceToSegment(e.x, e.z, a[0], a[1], a[2], a[3]);
                        if (dist < MinClearance) err("B07", "El extremo de la pantalla queda a " + dist.ToString("0.00") + " m de la puerta " + door.id + " (mínimo " + MinClearance.ToString("0.0") + " m).");
                    }
                }
            }

            // B06: cuánta pantalla se dibuja.
            if (p.Coverage < MinCoverage) err("B06", "La pantalla cubre solo " + p.Coverage.ToString("0") + " grados (mínimo " + MinCoverage.ToString("0") + ").");
            info("B06", "Pantalla envolvente: " + (p.ThetaMax - p.ThetaMin).ToString("0") + " grados de arco, " + p.Coverage.ToString("0") + " dibujados (huecos de emergencia descontados).");

            // B08: el timón está sobre la cubierta, a la vista desde la parada de la sala.
            if (!p.DeckContains(p.helmX, p.helmZ, 0.4f)) err("B08", "El timón no está sobre la cubierta con 40 cm de margen.");

            issues.AddRange(BarcoSafety.Validate());
            return issues;
        }

        static float[] DoorSegment(DoorDto door)
        {
            float h = door.width / 2f;
            return door.axis == "X"
                ? new[] { door.at, door.center - h, door.at, door.center + h }
                : new[] { door.center - h, door.at, door.center + h, door.at };
        }

        static float DistanceToSegment(float px, float pz, float ax, float az, float bx, float bz)
        {
            float vx = bx - ax, vz = bz - az;
            float l2 = vx * vx + vz * vz;
            float t = l2 > 1e-9f ? ((px - ax) * vx + (pz - az) * vz) / l2 : 0f;
            t = Math.Max(0f, Math.Min(1f, t));
            float cx = ax + vx * t, cz = az + vz * t;
            return (float)Math.Sqrt((px - cx) * (px - cx) + (pz - cz) * (pz - cz));
        }
    }
}
