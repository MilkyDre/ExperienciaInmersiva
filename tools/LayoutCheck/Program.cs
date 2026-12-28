using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CentroInnovacion.Core;

// Uso: dotnet run --project tools/LayoutCheck [ruta/layout.json]
// Valida el layout y además corre pruebas negativas: rompe el layout a propósito
// y comprueba que el validador detecta cada falla.
static partial class Program
{
    static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };

    static LayoutDto Load(string path) { return JsonSerializer.Deserialize<LayoutDto>(File.ReadAllText(path), Opt); }
    static LayoutDto Clone(LayoutDto d) { return JsonSerializer.Deserialize<LayoutDto>(JsonSerializer.Serialize(d, Opt), Opt); }

    static int Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : "Assets/_Project/Data/layout.json";
        var layout = Load(path);
        var issues = LayoutValidator.Validate(layout);
        foreach (var i in issues) Console.WriteLine(i);
        bool ok = !LayoutValidator.HasErrors(issues);
        Console.WriteLine(ok ? "\nLAYOUT VÁLIDO: ruta única Aldunate -> Melgarejo." : "\nLAYOUT CON ERRORES.");

        Console.WriteLine("\n--- Pruebas negativas (cada una debe producir el código esperado) ---");
        var tests = new List<(string name, string code, Action<LayoutDto> mutate)>
        {
            ("quitar puerta P08 (7->8)", "R06", d => d.doors.RemoveAll(x => x.id == "P08")),
            ("puerta atajo 1<->10", "R07", d => d.doors.Add(new DoorDto { id = "X1", a = 1, b = 10, axis = "Z", at = 9.2f, center = 14f, width = 1.2f })),
            ("sala 7 sin emergencia", "E01", d => d.doors.RemoveAll(x => x.id == "E07")),
            ("solape sala 1 con 2", "G01", d => d.rooms.First(r => r.id == 2).rects[0].x0 = 17f),
            ("puerta fuera del muro", "D02", d => d.doors.First(x => x.id == "P03").at = 26.5f),
            ("puerta sobre pilar", "D04", d => { var p = d.doors.First(x => x.id == "P12"); p.center = 8.9f; }),
            ("sala repetida en ruta", "R03", d => d.route.Insert(5, 3)),
            ("puerta muy angosta", "D03", d => d.doors.First(x => x.id == "P01").width = 0.7f),
            ("servicio conectado al recorrido", "R09", d => d.doors.Add(new DoorDto { id = "X2", a = 201, b = 0, axis = "Z", at = 9.2f, center = 3f, width = 1.0f })),
            ("ruta sin salida al final", "R05", d => d.route.RemoveAt(d.route.Count - 1)),
        };
        int failed = 0;
        foreach (var t in tests)
        {
            var d = Clone(layout);
            t.mutate(d);
            var res = LayoutValidator.Validate(d);
            bool found = res.Any(r => r.Severity == Severity.Error && r.Code == t.code);
            Console.WriteLine((found ? "OK   " : "FALLA") + "  " + t.name + " -> " + t.code);
            if (!found) failed++;
        }
        if (failed > 0) Console.WriteLine(failed + " pruebas negativas fallaron.");

        int wallFailures = CheckWalls(layout);
        int tourFailures = TourChecks.Run(layout, path);
        int freeFailures = FreeChecks.Run(layout);
        int barcoFailures = BarcoChecks.Run(layout);
        int hito5Failures = Hito5Checks.Run(layout, path) + Hito6Checks.Run(layout, path) + Hito7Checks.Run(layout) + Hito8Checks.Run(layout, path);
        return ok && failed == 0 && wallFailures == 0 && tourFailures == 0 && freeFailures == 0 && barcoFailures == 0 && hito5Failures == 0 ? 0 : 1;
    }

    // Comprueba que el planificador de muros deja libres las puertas y cierra todo borde que no es puerta.
    static int CheckWalls(LayoutDto d)
    {
        Console.WriteLine("\n--- Muros del greybox ---");
        var boxes = WallPlanner.Plan(d);
        var walls = boxes.Where(b => b.kind == "wall").ToList();
        Console.WriteLine(walls.Count + " muros, " + boxes.Count(b => b.kind == "lintel") + " dinteles.");
        float t = d.shell.wallThickness;
        int bad = 0;

        // 1) Ninguna abertura de puerta queda tapada por un muro.
        foreach (var door in d.doors)
        {
            float a0, a1, b0, b1;
            float lo = door.center - door.width / 2 + 0.02f, hi = door.center + door.width / 2 - 0.02f;
            if (door.axis == "X") { a0 = door.at - t / 2 + 0.02f; a1 = door.at + t / 2 - 0.02f; b0 = lo; b1 = hi; }
            else { b0 = door.at - t / 2 + 0.02f; b1 = door.at + t / 2 - 0.02f; a0 = lo; a1 = hi; }
            var blocker = walls.FirstOrDefault(w => w.x0 < a1 && w.x1 > a0 && w.z0 < b1 && w.z1 > b0);
            if (blocker != null) { Console.WriteLine("FALLA  puerta " + door.id + " tapada por un muro."); bad++; }
        }

        // 2) Todo borde de sala (salvo perímetro, hall compartido y puertas) tiene muro.
        float ix0 = t, ix1 = d.shell.lengthX - t, iz0 = t, iz1 = d.shell.widthZ - t;
        int sampled = 0;
        foreach (var r in d.rooms)
        {
            var partners = d.rooms.Where(p => p.id != r.id && (r.hallOverlaps.Contains(p.id) || p.hallOverlaps.Contains(r.id))).ToList();
            foreach (var q in r.rects)
            {
                float x0 = Math.Max(q.x0, ix0), x1 = Math.Min(q.x1, ix1), z0 = Math.Max(q.z0, iz0), z1 = Math.Min(q.z1, iz1);
                for (int side = 0; side < 4; side++)
                {
                    bool alongX = side < 2;
                    float at = side == 0 ? z0 : side == 1 ? z1 : side == 2 ? x0 : x1;
                    if (alongX && (Math.Abs(at - iz0) < 0.02 || Math.Abs(at - iz1) < 0.02)) continue;
                    if (!alongX && (Math.Abs(at - ix0) < 0.02 || Math.Abs(at - ix1) < 0.02)) continue;
                    float lo = alongX ? x0 : z0, hi = alongX ? x1 : z1;
                    for (float s = lo + 0.05f; s < hi; s += 0.1f)
                    {
                        float px = alongX ? s : at, pz = alongX ? at : s;
                        bool inPartner = partners.Any(p => p.rects.Any(pr => px > pr.x0 + 0.02 && px < pr.x1 - 0.02 && pz > pr.z0 + 0.02 && pz < pr.z1 - 0.02));
                        if (inPartner) continue;
                        bool inDoor = d.doors.Any(dr => dr.axis == (alongX ? "Z" : "X") && Math.Abs(dr.at - at) < 0.02 &&
                                                         s > dr.center - dr.width / 2 - 0.01 && s < dr.center + dr.width / 2 + 0.01);
                        if (inDoor) continue;
                        sampled++;
                        bool covered = walls.Any(w => px >= w.x0 - 0.01 && px <= w.x1 + 0.01 && pz >= w.z0 - 0.01 && pz <= w.z1 + 0.01);
                        if (!covered) { Console.WriteLine("FALLA  borde sin muro en sala " + r.id + " (" + px.ToString("0.00") + "; " + pz.ToString("0.00") + ")"); bad++; if (bad > 10) return bad; }
                    }
                }
            }
        }
        Console.WriteLine(bad == 0 ? "OK     puertas libres y " + sampled + " puntos de borde cubiertos." : bad + " problemas de muros.");
        return bad;
    }
}
