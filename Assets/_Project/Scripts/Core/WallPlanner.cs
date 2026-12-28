using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    public class WallBox
    {
        public float x0, x1, z0, z1, y0, y1;
        public string kind; // "wall" | "lintel" | "glass" (vidrio de un ventanal, entre antepecho y dintel)
    }

    /// <summary>
    /// Calcula los muros del greybox a partir de los bordes de las salas, quitando
    /// bordes duplicados, el interior del hall compartido y las aberturas de puertas.
    /// Trabaja en coordenadas de planta (X, Z); el Editor las pasa al mundo de Unity.
    /// </summary>
    public static class WallPlanner
    {
        const float Eps = 0.011f;

        class Seg { public bool alongX; public float at, lo, hi; }

        public static List<WallBox> Plan(LayoutDto d)
        {
            float t = d.shell.wallThickness, L = d.shell.lengthX, W = d.shell.widthZ, h = d.shell.clearHeight;
            float ix0 = t, ix1 = L - t, iz0 = t, iz1 = W - t;
            var segs = new List<Seg>();

            foreach (var r in d.rooms)
            {
                var partners = d.rooms.Where(p => p.id != r.id && (r.hallOverlaps.Contains(p.id) || p.hallOverlaps.Contains(r.id))).ToList();
                foreach (var q0 in r.rects)
                {
                    float x0 = Math.Max(q0.x0, ix0), x1 = Math.Min(q0.x1, ix1);
                    float z0 = Math.Max(q0.z0, iz0), z1 = Math.Min(q0.z1, iz1);
                    AddEdge(segs, partners, true, z0, x0, x1, ix0, ix1, iz0, iz1);
                    AddEdge(segs, partners, true, z1, x0, x1, ix0, ix1, iz0, iz1);
                    AddEdge(segs, partners, false, x0, z0, z1, ix0, ix1, iz0, iz1);
                    AddEdge(segs, partners, false, x1, z0, z1, ix0, ix1, iz0, iz1);
                }
            }

            // Unir segmentos colineales que se tocan o se superponen.
            var merged = new List<Seg>();
            foreach (var g in segs.GroupBy(s => (s.alongX, (long)Math.Round(s.at * 100))))
            {
                var list = g.OrderBy(s => s.lo).ToList();
                Seg cur = null;
                foreach (var s in list)
                {
                    if (cur != null && s.lo <= cur.hi + 0.005f) cur.hi = Math.Max(cur.hi, s.hi);
                    else { cur = new Seg { alongX = s.alongX, at = s.at, lo = s.lo, hi = s.hi }; merged.Add(cur); }
                }
            }

            var boxes = new List<WallBox>();

            // Perímetro exterior.
            boxes.Add(new WallBox { x0 = 0, x1 = t, z0 = 0, z1 = W, y0 = 0, y1 = h, kind = "wall" });
            boxes.Add(new WallBox { x0 = L - t, x1 = L, z0 = 0, z1 = W, y0 = 0, y1 = h, kind = "wall" });
            boxes.Add(new WallBox { x0 = t, x1 = L - t, z0 = 0, z1 = t, y0 = 0, y1 = h, kind = "wall" });
            boxes.Add(new WallBox { x0 = t, x1 = L - t, z0 = W - t, z1 = W, y0 = 0, y1 = h, kind = "wall" });

            foreach (var s in merged)
            {
                float lo = s.lo - t / 2, hi = s.hi + t / 2; // cubrir esquinas
                // Aberturas de puertas sobre este muro.
                var cuts = new List<float[]>();
                foreach (var door in d.doors)
                {
                    bool doorAlongX = door.axis == "Z";
                    if (doorAlongX != s.alongX || Math.Abs(door.at - s.at) > 0.02f) continue;
                    float a = door.center - door.width / 2, b = door.center + door.width / 2;
                    if (b > lo && a < hi) cuts.Add(new[] { a, b });
                }
                // Ventanales: el antepecho sigue siendo "wall" en toda la planta (nadie pasa por ahí), encima va el vidrio y el dintel.
                if (d.windows != null)
                    foreach (var win in d.windows)
                    {
                        bool winAlongX = win.axis == "Z";
                        if (winAlongX != s.alongX || Math.Abs(win.at - s.at) > 0.02f) continue;
                        float a = win.center - win.width / 2, b = win.center + win.width / 2;
                        if (b > lo && a < hi) cuts.Add(new[] { a, b, win.sill, win.head });
                    }
                cuts.Sort((p, q) => p[0].CompareTo(q[0]));
                float cursor = lo;
                foreach (var c in cuts)
                {
                    if (c[0] - cursor > Eps) boxes.Add(Make(s, cursor, c[0], t, 0, h, "wall"));
                    if (c.Length == 4)
                    {
                        boxes.Add(Make(s, c[0], c[1], t, 0, c[2], "wall"));
                        boxes.Add(Make(s, c[0], c[1], t, c[2], c[3], "glass"));
                        boxes.Add(Make(s, c[0], c[1], t, c[3], h, "lintel"));
                    }
                    else boxes.Add(Make(s, c[0], c[1], t, d.shell.doorHeight, h, "lintel"));
                    cursor = Math.Max(cursor, c[1]);
                }
                if (hi - cursor > Eps) boxes.Add(Make(s, cursor, hi, t, 0, h, "wall"));
            }
            return boxes;
        }

        static WallBox Make(Seg s, float a, float b, float t, float y0, float y1, string kind)
        {
            return s.alongX
                ? new WallBox { x0 = a, x1 = b, z0 = s.at - t / 2, z1 = s.at + t / 2, y0 = y0, y1 = y1, kind = kind }
                : new WallBox { x0 = s.at - t / 2, x1 = s.at + t / 2, z0 = a, z1 = b, y0 = y0, y1 = y1, kind = kind };
        }

        static void AddEdge(List<Seg> segs, List<RoomDto> partners, bool alongX, float at, float lo, float hi,
                            float ix0, float ix1, float iz0, float iz1)
        {
            if (hi - lo <= Eps) return;
            // El perímetro se construye aparte.
            if (alongX && (Math.Abs(at - iz0) < Eps || Math.Abs(at - iz1) < Eps)) return;
            if (!alongX && (Math.Abs(at - ix0) < Eps || Math.Abs(at - ix1) < Eps)) return;

            var pieces = new List<float[]> { new[] { lo, hi } };
            // Quitar la parte del borde que cae dentro del interior de un recinto con el que se comparte espacio (hall).
            foreach (var p in partners)
                foreach (var pr in p.rects)
                {
                    float across0 = alongX ? pr.z0 : pr.x0, across1 = alongX ? pr.z1 : pr.x1;
                    float cutLo = alongX ? pr.x0 : pr.z0, cutHi = alongX ? pr.x1 : pr.z1;
                    if (!(at > across0 + Eps && at < across1 - Eps)) continue;
                    var next = new List<float[]>();
                    foreach (var pc in pieces)
                    {
                        if (cutHi <= pc[0] || cutLo >= pc[1]) { next.Add(pc); continue; }
                        if (cutLo - pc[0] > Eps) next.Add(new[] { pc[0], cutLo });
                        if (pc[1] - cutHi > Eps) next.Add(new[] { cutHi, pc[1] });
                    }
                    pieces = next;
                }
            foreach (var pc in pieces) segs.Add(new Seg { alongX = alongX, at = at, lo = pc[0], hi = pc[1] });
        }
    }
}
