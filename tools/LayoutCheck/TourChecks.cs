using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CentroInnovacion.Core;

// Pruebas del recorrido guiado: trayectoria de cámara, fichas y máquina de estados (TourFlow).
static class TourChecks
{
    static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
    static int failures;

    static void Check(bool cond, string name)
    {
        Console.WriteLine((cond ? "OK     " : "FALLA  ") + name);
        if (!cond) failures++;
    }

    public static int Run(LayoutDto layout, string layoutPath)
    {
        failures = 0;
        Console.WriteLine("\n--- Recorrido guiado (Hito 2) ---");
        string infoPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(layoutPath)), "room_info.json");
        var info = JsonSerializer.Deserialize<RoomInfoFile>(File.ReadAllText(infoPath), Opt);

        var path = TourPlanner.Build(layout);
        Console.WriteLine("Trayectoria: " + path.xs.Length + " puntos, " + path.Length.ToString("0.0") + " m, " + path.stops.Count + " paradas.");
        Console.WriteLine("Paradas (sala@m): " + string.Join("  ", path.stops.Select(x => x.roomId + "@" + x.distance.ToString("0.0"))));
        var issues = TourValidator.Validate(layout, path, info);
        foreach (var i in issues) Console.WriteLine(i);
        Check(!LayoutValidator.HasErrors(issues), "trayectoria sin choques, 15 paradas, puertas en orden y fichas completas");

        // Pruebas negativas del validador de trayectoria.
        {
            var l = Clone(layout); l.pillars.Add(new PointDto(path.stops[3].x, path.stops[3].z + 0.2f));
            Check(TourValidator.Validate(l, TourPlanner.Build(l), info).Any(i => i.Code == "T02"), "negativa: pilar sobre la trayectoria -> T02");
            var l2 = Clone(layout); l2.rooms.First(r => r.id == 5).hasAnchor = true;
            l2.rooms.First(r => r.id == 5).anchorX = 26.1f; l2.rooms.First(r => r.id == 5).anchorZ = 0.2f;
            Check(TourValidator.Validate(l2, TourPlanner.Build(l2), info).Any(i => i.Code == "T03"), "negativa: parada pegada al muro -> T03");
            var i2 = Clone2(info); i2.salas.RemoveAll(s => s.id == 7);
            Check(TourValidator.Validate(layout, path, i2).Any(i => i.Code == "T06"), "negativa: falta una ficha -> T06");
        }

        FlowTests(path);
        return failures;
    }

    static void FlowTests(TourPath path)
    {
        var st = new TourSettings();
        const float dt = 0.05f;

        // Modo atracción: recorre 0..14 en orden, se detiene en cada sala y vuelve a empezar solo.
        var flow = new TourFlow(path, st);
        var seen = new List<int>(); int last = -2; int laps = 0; float t = 0;
        float prevDist = 0; bool monotonic = true;
        while (t < 600 && laps < 2)
        {
            flow.Tick(dt); t += dt;
            if (flow.AtStop && flow.StopIndex != last) { seen.Add(flow.StopIndex); last = flow.StopIndex; if (flow.StopIndex == path.stops.Count - 1) laps++; }
            if (!flow.AtStop && flow.StopIndex == -1) last = -2;
            if (flow.Distance + 1e-3f < prevDist && !flow.Fading && flow.FadeAlpha < 0.01f) monotonic = false;
            prevDist = flow.Distance;
            if (flow.Fading) prevDist = flow.Distance; // saltos permitidos solo bajo fundido
        }
        var expected = Enumerable.Range(0, path.stops.Count).ToList();
        Check(laps == 2, "atracción: completa 2 vueltas solo (" + t.ToString("0") + " s)");
        Check(seen.Take(15).SequenceEqual(expected) && seen.Skip(15).Take(15).SequenceEqual(expected), "atracción: se detiene en las 15 salas en orden, en cada vuelta");

        // Atracción con 'reducir movimiento': nunca vuela; solo salta con la pantalla en negro.
        var rm = new TourFlow(path, st) { ReduceMotion = true };
        float prev = rm.Distance; bool onlyUnderFade = true, everFlew = false;
        for (t = 0; t < 200; t += dt)
        {
            rm.Tick(dt);
            if (rm.Moving) everFlew = true;
            if (Math.Abs(rm.Distance - prev) > 1e-4f && rm.FadeAlpha < 0.999f && !(rm.Fading)) onlyUnderFade = false;
            prev = rm.Distance;
        }
        Check(!everFlew && onlyUnderFade, "reducir movimiento: sin vuelos; la cámara cambia de sala solo con fundido");

        // Guiado: comenzar, Siguiente x14, Anterior, terminar.
        var g = new TourFlow(path, st);
        g.Tick(dt);
        g.StartGuided();
        t = 0; while (!g.InfoVisible && t < 10) { g.Tick(dt); t += dt; }
        Check(g.Mode == TourMode.Guided && g.StopIndex == 0 && g.InfoVisible, "guiado: 'Comenzar recorrido' deja la ficha de la sala 0");
        g.Previous(); Check(g.StopIndex == 0, "guiado: 'Anterior' en la primera sala no hace nada");
        bool allOk = true;
        for (int k = 1; k < path.stops.Count; k++)
        {
            g.Next(); t = 0; while (!g.InfoVisible && t < 60) { g.Tick(dt); t += dt; }
            if (g.StopIndex != k || !g.InfoVisible) allOk = false;
        }
        Check(allOk && g.IsLastStop, "guiado: 'Siguiente' llega a las 15 salas una a una");
        g.Previous(); t = 0; while (!g.InfoVisible && t < 60) { g.Tick(dt); t += dt; }
        Check(g.StopIndex == path.stops.Count - 2 && g.Direction == -1, "guiado: 'Anterior' vuelve una sala (mirando hacia atrás)");
        g.Next(); t = 0; while (!g.InfoVisible && t < 60) { g.Tick(dt); t += dt; }
        g.Next(); // en la última: termina
        for (t = 0; t < 10; t += dt) g.Tick(dt);
        Check(g.Mode == TourMode.Attract, "guiado: 'Siguiente' en la última sala termina y vuelve al modo atracción");

        // Doble toque rápido: reorienta el destino sin quedar a medias.
        var dbl = new TourFlow(path, st); dbl.Tick(dt); dbl.StartGuided();
        t = 0; while (!dbl.InfoVisible && t < 10) { dbl.Tick(dt); t += dt; }
        dbl.Next(); dbl.Tick(dt); dbl.Next();
        t = 0; while (!dbl.InfoVisible && t < 60) { dbl.Tick(dt); t += dt; }
        Check(dbl.StopIndex == 2 && dbl.InfoVisible, "guiado: doble toque en 'Siguiente' salta a la sala 2 sin trabarse");

        // Inactividad: 60 s sin uso vuelve a la atracción; con actividad no.
        var idle = new TourFlow(path, st); idle.Tick(dt); idle.StartGuided();
        for (t = 0; t < 100; t += dt) { idle.Tick(dt); if (t % 30 < dt) idle.UserActivity(); }
        Check(idle.Mode == TourMode.Guided, "inactividad: con toques cada 30 s se queda en guiado");
        for (t = 0; t < 70; t += dt) idle.Tick(dt);
        Check(idle.Mode == TourMode.Attract, "inactividad: tras 60 s sin uso vuelve solo al modo atracción");
    }

    static LayoutDto Clone(LayoutDto d) { return JsonSerializer.Deserialize<LayoutDto>(JsonSerializer.Serialize(d, Opt), Opt); }
    static RoomInfoFile Clone2(RoomInfoFile d) { return JsonSerializer.Deserialize<RoomInfoFile>(JsonSerializer.Serialize(d, Opt), Opt); }
}
