using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    public enum Severity { Info, Warning, Error }

    public class ValidationIssue
    {
        public Severity Severity;
        public string Code;
        public string Message;

        public override string ToString()
        {
            return "[" + Severity + " " + Code + "] " + Message;
        }
    }

    /// <summary>
    /// Valida geometría de salas/puertas y que el recorrido sea una ruta única
    /// desde la entrada (Aldunate) hasta la salida (Melgarejo).
    /// No usa UnityEngine: corre igual en el Editor y en un runner .NET.
    /// </summary>
    public static class LayoutValidator
    {
        const float Eps = 0.011f;
        const float MinDoorWidth = 0.9f;

        public static List<ValidationIssue> Validate(LayoutDto d)
        {
            var issues = new List<ValidationIssue>();
            Action<string, string> err = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Error, Code = c, Message = m });
            Action<string, string> warn = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Warning, Code = c, Message = m });
            Action<string, string> info = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Info, Code = c, Message = m });

            // ---- Índices e ids -------------------------------------------------------
            var rooms = new Dictionary<int, RoomDto>();
            foreach (var r in d.rooms)
            {
                if (rooms.ContainsKey(r.id)) err("S01", "Id de sala repetido: " + r.id);
                else rooms[r.id] = r;
                if (r.rects == null || r.rects.Count == 0) err("S02", Name(r) + " no tiene rectángulos.");
            }
            var doorIds = new HashSet<string>();
            foreach (var door in d.doors)
                if (!doorIds.Add(door.id)) err("S03", "Id de puerta repetido: " + door.id);

            // ---- Rectángulos dentro del edificio -----------------------------------
            float ix0 = d.shell.wallThickness, ix1 = d.shell.lengthX - d.shell.wallThickness;
            float iz0 = d.shell.wallThickness, iz1 = d.shell.widthZ - d.shell.wallThickness;
            foreach (var r in d.rooms)
            {
                foreach (var q in r.rects)
                {
                    if (q.x1 - q.x0 <= Eps || q.z1 - q.z0 <= Eps)
                        err("S04", Name(r) + ": rectángulo con tamaño nulo o invertido.");
                    if (q.x0 < -Eps || q.z0 < -Eps || q.x1 > d.shell.lengthX + Eps || q.z1 > d.shell.widthZ + Eps)
                        err("S05", Name(r) + ": rectángulo fuera del edificio (49,8 x 13,8 m).");
                    else if (q.x0 < ix0 - Eps || q.z0 < iz0 - Eps || q.x1 > ix1 + Eps || q.z1 > iz1 + Eps)
                        info("S06", Name(r) + ": llega hasta el eje del muro exterior; el greybox lo recorta al interior.");
                }
            }

            // ---- Solapes entre salas (solo se permite el hall declarado) ------------
            for (int i = 0; i < d.rooms.Count; i++)
                for (int j = i + 1; j < d.rooms.Count; j++)
                {
                    var a = d.rooms[i]; var b = d.rooms[j];
                    if (a.hallOverlaps.Contains(b.id) || b.hallOverlaps.Contains(a.id)) continue;
                    foreach (var qa in a.rects)
                        foreach (var qb in b.rects)
                        {
                            float ox = Math.Min(qa.x1, qb.x1) - Math.Max(qa.x0, qb.x0);
                            float oz = Math.Min(qa.z1, qb.z1) - Math.Max(qa.z0, qb.z0);
                            if (ox > Eps && oz > Eps)
                                err("G01", Name(a) + " se superpone con " + Name(b) + " (" + ox.ToString("0.00") + " x " + oz.ToString("0.00") + " m).");
                        }
                }

            // ---- Puertas: geometría --------------------------------------------------
            foreach (var door in d.doors)
            {
                RoomDto ra, rb;
                if (!rooms.TryGetValue(door.a, out ra)) { err("D01", "Puerta " + door.id + ": sala A inexistente (" + door.a + ")."); continue; }
                if (!rooms.TryGetValue(door.b, out rb)) { err("D01", "Puerta " + door.id + ": sala B inexistente (" + door.b + ")."); continue; }
                if (door.axis != "X" && door.axis != "Z") { err("D05", "Puerta " + door.id + ": eje debe ser \"X\" o \"Z\"."); continue; }
                if (door.width < MinDoorWidth - Eps)
                    err("D03", "Puerta " + door.id + ": ancho " + door.width.ToString("0.00") + " m < mínimo " + MinDoorWidth.ToString("0.0") + " m (accesibilidad).");

                int sideA, sideB;
                bool okA = FindEdge(ra, door, out sideA);
                bool okB = FindEdge(rb, door, out sideB);
                if (!okA) err("D02", "Puerta " + door.id + ": " + Name(ra) + " no tiene un borde en " + door.axis + "=" + door.at.ToString("0.00") + " que cubra la abertura.");
                if (!okB) err("D02", "Puerta " + door.id + ": " + Name(rb) + " no tiene un borde en " + door.axis + "=" + door.at.ToString("0.00") + " que cubra la abertura.");
                if (okA && okB && sideA == sideB)
                    err("D02", "Puerta " + door.id + ": " + Name(ra) + " y " + Name(rb) + " están del mismo lado del muro.");
            }

            // ---- Puertas contra pilares ---------------------------------------------
            float half = d.pillarSize * 0.5f;
            float wallBox = d.shell.wallThickness * 0.5f + 0.05f;
            foreach (var door in d.doors)
            {
                float bx0, bx1, bz0, bz1;
                if (door.axis == "X")
                { bx0 = door.at - wallBox; bx1 = door.at + wallBox; bz0 = door.center - door.width / 2; bz1 = door.center + door.width / 2; }
                else
                { bz0 = door.at - wallBox; bz1 = door.at + wallBox; bx0 = door.center - door.width / 2; bx1 = door.center + door.width / 2; }
                foreach (var p in d.pillars)
                {
                    if (p.x + half > bx0 + Eps && p.x - half < bx1 - Eps && p.z + half > bz0 + Eps && p.z - half < bz1 - Eps)
                        err("D04", "Puerta " + door.id + " choca con el pilar en (" + p.x.ToString("0.0") + "; " + p.z.ToString("0.0") + ").");
                }
            }

            // ---- Ventanales (V01-V05) -------------------------------------------------
            var windowIds = new HashSet<string>();
            foreach (var win in d.windows ?? new List<WindowDto>())
            {
                string wn = "Ventanal " + win.id;
                if (string.IsNullOrEmpty(win.id) || !windowIds.Add(win.id) || doorIds.Contains(win.id)) err("V01", wn + ": id vacío o repetido.");
                RoomDto ra, rb;
                if (!rooms.TryGetValue(win.a, out ra) || !rooms.TryGetValue(win.b, out rb)) { err("V01", wn + ": una de sus salas no existe."); continue; }
                if (win.axis != "X" && win.axis != "Z") { err("V01", wn + ": eje debe ser \"X\" o \"Z\"."); continue; }
                var asDoor = new DoorDto { id = win.id, a = win.a, b = win.b, axis = win.axis, at = win.at, center = win.center, width = win.width };
                int sideA, sideB;
                bool okA = FindEdge(ra, asDoor, out sideA), okB = FindEdge(rb, asDoor, out sideB);
                if (!okA || !okB || sideA == sideB) err("V01", wn + ": no está sobre el muro que separa " + Name(ra) + " de " + Name(rb) + ".");
                // V02: medidas razonables (antepecho a la altura de una baranda, dintel bajo el cielo).
                if (win.width < 0.6f || win.sill < 0.6f || win.head <= win.sill + 0.5f || win.head > d.shell.clearHeight - 0.3f)
                    err("V02", wn + ": medidas fuera de rango (ancho ≥ 0,6; antepecho ≥ 0,6; vidrio ≥ 0,5 de alto; dintel ≤ cielo − 0,3).");
                // V03: pilares.
                float wb0 = win.center - win.width / 2, wb1 = win.center + win.width / 2;
                foreach (var p in d.pillars)
                {
                    float pAt = win.axis == "X" ? p.x : p.z, pAlong = win.axis == "X" ? p.z : p.x;
                    if (Math.Abs(pAt - win.at) < half + wallBox && pAlong + half > wb0 + Eps && pAlong - half < wb1 - Eps)
                        err("V03", wn + " choca con el pilar en (" + p.x.ToString("0.0") + "; " + p.z.ToString("0.0") + ").");
                }
                // V04: no se monta sobre una puerta del mismo muro.
                foreach (var door in d.doors)
                    if (door.axis == win.axis && Math.Abs(door.at - win.at) < Eps &&
                        door.center + door.width / 2 > wb0 && door.center - door.width / 2 < wb1)
                        err("V04", wn + " se superpone con la puerta " + door.id + ".");
                // V05: las salas oscuras no tienen ventanales (la luz de al lado arruinaría la proyección).
                if (ra.IsDark || rb.IsDark) err("V05", wn + " da a una sala oscura.");
            }

            // ---- Ruta ----------------------------------------------------------------
            var order = d.route;
            if (order.Count < 2) { err("R01", "La ruta tiene menos de 2 salas."); return issues; }
            foreach (int id in order)
                if (!rooms.ContainsKey(id)) { err("R02", "La ruta nombra una sala inexistente: " + id); return issues; }

            var seen = new HashSet<int>();
            foreach (int id in order)
                if (!seen.Add(id)) err("R03", Name(rooms[id]) + " aparece más de una vez en la ruta (solo el hall puede cruzarse dos veces, y lo hace por geometría, no por el grafo).");
            foreach (var r in d.rooms)
            {
                if (r.InRoute && !seen.Contains(r.id)) err("R04", Name(r) + " es parte del recorrido pero falta en la ruta.");
                if (!r.InRoute && seen.Contains(r.id)) err("R04", Name(r) + " es un servicio y no debe estar en la ruta.");
            }
            if (rooms[order[0]].kind != RoomKind.Entry) err("R05", "La ruta debe empezar en la entrada (Aldunate).");
            if (rooms[order[order.Count - 1]].kind != RoomKind.Exit) err("R05", "La ruta debe terminar en la salida (Melgarejo).");

            // Grafo de puertas del recorrido (las de emergencia no cuentan).
            var edges = new HashSet<string>();
            var adj = new Dictionary<int, HashSet<int>>();
            foreach (var r in d.rooms) adj[r.id] = new HashSet<int>();
            foreach (var door in d.doors)
            {
                if (door.emergency || !rooms.ContainsKey(door.a) || !rooms.ContainsKey(door.b)) continue;
                edges.Add(Key(door.a, door.b));
                adj[door.a].Add(door.b); adj[door.b].Add(door.a);
            }

            var routePairs = new HashSet<string>();
            for (int i = 0; i + 1 < order.Count; i++)
            {
                routePairs.Add(Key(order[i], order[i + 1]));
                if (!edges.Contains(Key(order[i], order[i + 1])))
                    err("R06", "No hay puerta directa entre " + Name(rooms[order[i]]) + " y " + Name(rooms[order[i + 1]]) + ".");
            }
            foreach (var door in d.doors)
            {
                if (door.emergency || !rooms.ContainsKey(door.a) || !rooms.ContainsKey(door.b)) continue;
                if (!routePairs.Contains(Key(door.a, door.b)))
                    err("R07", "Puerta " + door.id + " (" + door.a + " <-> " + door.b + ") es un atajo o conecta un servicio: rompe la ruta única.");
            }

            // Alcanzabilidad desde la entrada y desde la salida (sin callejones sin salida).
            var fromEntry = Reach(adj, order[0]);
            var fromExit = Reach(adj, order[order.Count - 1]);
            foreach (int id in order)
            {
                if (!fromEntry.Contains(id)) err("R08", Name(rooms[id]) + " no es alcanzable desde la entrada.");
                if (!fromExit.Contains(id)) err("R08", Name(rooms[id]) + " no llega a la salida (callejón sin salida).");
            }
            foreach (var r in d.rooms.Where(x => !x.InRoute))
                if (adj[r.id].Count > 0) err("R09", Name(r) + " tiene puertas de recorrido; los servicios no deben tenerlas.");

            // ---- Salidas de emergencia en salas oscuras ------------------------------
            for (int i = 0; i < order.Count; i++)
            {
                var r = rooms[order[i]];
                if (!r.IsDark) continue;
                var neighbors = new HashSet<int>();
                if (i > 0) neighbors.Add(order[i - 1]);
                if (i + 1 < order.Count) neighbors.Add(order[i + 1]);
                bool ok = false;
                foreach (var door in d.doors)
                {
                    if (!door.emergency) continue;
                    int other;
                    if (door.a == r.id) other = door.b; else if (door.b == r.id) other = door.a; else continue;
                    RoomDto ro;
                    if (!rooms.TryGetValue(other, out ro)) continue;
                    if (neighbors.Contains(other) || ro.IsDark) continue;
                    ok = true;
                }
                if (!ok) err("E01", Name(r) + " es oscura y no tiene salida de emergencia hacia una sala iluminada ajena al recorrido inmediato.");
            }
            foreach (var door in d.doors.Where(x => x.emergency))
            {
                RoomDto ra, rb;
                if (rooms.TryGetValue(door.a, out ra) && rooms.TryGetValue(door.b, out rb) && ra.IsDark && rb.IsDark)
                    warn("E02", "Puerta de emergencia " + door.id + " une dos salas oscuras.");
            }

            // ---- Resumen -------------------------------------------------------------
            float total = 0;
            foreach (var r in d.rooms) foreach (var q in r.rects) total += q.Area;
            info("I01", "Superficie modelada: " + total.ToString("0") + " m2 (incluye solapes declarados del hall).");
            return issues;
        }

        public static bool HasErrors(IEnumerable<ValidationIssue> issues)
        {
            return issues.Any(i => i.Severity == Severity.Error);
        }

        static string Name(RoomDto r) { return "Sala " + r.id + " (" + r.name + ")"; }
        static string Key(int a, int b) { return a < b ? a + "-" + b : b + "-" + a; }

        // ¿La sala tiene un rectángulo con borde sobre el muro de la puerta que cubra la abertura?
        // side: -1 si la sala está del lado de coordenadas menores del muro, +1 si del mayor.
        static bool FindEdge(RoomDto room, DoorDto door, out int side)
        {
            side = 0;
            float lo = door.center - door.width / 2, hi = door.center + door.width / 2;
            foreach (var q in room.rects)
            {
                float edgeLow, edgeHigh, spanLo, spanHi;
                if (door.axis == "X") { edgeLow = q.x1; edgeHigh = q.x0; spanLo = q.z0; spanHi = q.z1; }
                else { edgeLow = q.z1; edgeHigh = q.z0; spanLo = q.x0; spanHi = q.x1; }
                if (spanLo > lo + Eps || spanHi < hi - Eps) continue;
                if (Math.Abs(edgeLow - door.at) <= Eps) { side = -1; return true; }
                if (Math.Abs(edgeHigh - door.at) <= Eps) { side = +1; return true; }
            }
            return false;
        }

        static HashSet<int> Reach(Dictionary<int, HashSet<int>> adj, int start)
        {
            var seen = new HashSet<int> { start };
            var q = new Queue<int>(); q.Enqueue(start);
            while (q.Count > 0)
            {
                int n = q.Dequeue();
                foreach (int m in adj[n]) if (seen.Add(m)) q.Enqueue(m);
            }
            return seen;
        }
    }
}
