using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using CentroInnovacion.Core;

// Pruebas del Hito 6: grupos de niños con guía recorriendo la ruta.
static class Hito6Checks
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
        Console.WriteLine("\n--- Personas animadas (Hito 6) ---");
        string propsPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(layoutPath)), "props.json");
        var props = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(propsPath), Opt);
        var path = TourPlanner.Build(layout);
        var plan = PeoplePlanner.Plan(layout, path, props);

        Console.WriteLine("Vuelta de " + plan.duration.ToString("0") + " s, período " + plan.Period.ToString("0") + " s, " + plan.groups.Count + " grupos (" +
                          string.Join("+", plan.groups.Select(g => g.members.Count(m => !m.look.adult).ToString())) + " niños), " + plan.spots.Count(s => s.HasDwell) + " detenciones.");
        if (Environment.GetEnvironmentVariable("DBG6") != null)
        {
            var bp = BarcoPlanner.Plan(layout);
            for (float xx = bp.deckX0; xx <= bp.deckX1; xx += 0.4f) Console.WriteLine("  half@" + xx.ToString("0.0") + " = " + bp.DeckHalfWidthAt(xx).ToString("0.00"));
            Console.WriteLine("barco deck x " + bp.deckX0 + ".." + bp.deckX1 + " z " + bp.deckZ + " helm " + bp.helmX + "," + bp.helmZ + " mast " + bp.mastX + " stop4 " + path.stops.First(q => q.roomId == 4).x + "," + path.stops.First(q => q.roomId == 4).z);
            for (float t = 0; t < plan.Period * 2; t += 0.25f)
                foreach (var g in plan.groups) for (int m = 0; m < g.members.Count; m++)
                {
                    var p0 = PeopleSim.Pose(plan, path, g.id, m, t); var p1 = PeopleSim.Pose(plan, path, g.id, m, t + 0.25f);
                    if (p0.visible && p1.visible) { float v = (float)Math.Sqrt((p1.x - p0.x) * (p1.x - p0.x) + (p1.z - p0.z) * (p1.z - p0.z)) / 0.25f; if (v > 1.5f) Console.WriteLine("salto g" + g.id + " m" + m + " t=" + t + " v=" + v); }
                }
        }
        var issues = PeopleValidator.Validate(layout, path, props, plan);
        foreach (var i in issues) Console.WriteLine(i);
        Check(!issues.Any(i => i.Severity == Severity.Error), "personas: grupos completos, variados, sin atravesar muros ni utilería, sin saltos ni cruces");
        Check(plan.spots.Where(s => s.HasDwell).All(s => s.slots.Count >= 6), "personas: cada detención tiene lugar para guía y 5 niños");
        float occupied = PeopleSim.OccupiedStartTime(plan, path, 70f);
        Check(plan.groups.All(g => g.members.Select((m, i) => PeopleSim.Pose(plan, path, g.id, i, occupied)).All(p => p.visible)),
              "centro habitado: todos los grupos están presentes desde el inicio");
        var leaders = plan.groups.Select(g => PeopleSim.Pose(plan, path, g.id, 0, occupied)).ToList();
        Check(leaders.Select(p => RoomLocator.RoomAt(layout, p.x, p.z)?.id ?? -1).Distinct().Count() > 1,
              "centro habitado: visitantes distribuidos en diferentes salas");

        // Determinismo y progreso.
        var a = PeopleSim.Pose(plan, path, 0, 0, 40f); var b = PeopleSim.Pose(plan, path, 0, 0, 40f);
        Check(a.x == b.x && a.z == b.z, "personas: la simulación es determinista");
        var start = PeopleSim.Pose(plan, path, 0, 0, plan.groups[0].startTime + 0.5f);
        Check(start.visible && Math.Abs(start.x - 1.0f) < 1.5f, "personas: el grupo sale de la escalera (" + start.x.ToString("0.0") + "; " + start.z.ToString("0.0") + ")");
        var gone = PeopleSim.Pose(plan, path, 0, 0, plan.groups[0].startTime + plan.duration + 5f);
        Check(!gone.visible, "personas: tras salir por Melgarejo desaparecen hasta la próxima vuelta");
        bool anyActivity = false;
        for (float t = 0; t < plan.Period && !anyActivity; t += 1f) anyActivity = PeopleSim.Pose(plan, path, 0, 0, t).activity != Activity.None;
        Check(anyActivity, "personas: la guía hace una actividad en alguna sala");

        // Negativas.
        var bad = PeoplePlanner.Plan(layout, path, props);
        bad.groups[0].members.RemoveAll(m => m.look.adult);
        Check(PeopleValidator.Validate(layout, path, props, bad).Any(i => i.Code == "PE01"), "negativa: grupo sin guía -> PE01");
        bad = PeoplePlanner.Plan(layout, path, props);
        foreach (var m in bad.groups[1].members) { m.look.skin = 2; m.look.hair = 1; }
        Check(PeopleValidator.Validate(layout, path, props, bad).Any(i => i.Code == "PE02"), "negativa: todos iguales -> PE02");
        bad = PeoplePlanner.Plan(layout, path, props);
        bad.spots.First(s => s.HasDwell).slots[1] = new[] { 0.0f, 0.0f };
        Check(PeopleValidator.Validate(layout, path, props, bad).Any(i => i.Code == "PE03"), "negativa: una posición dentro de un muro -> PE03");
        bad = PeoplePlanner.Plan(layout, path, props);
        bad.speed = 2.0f;
        Check(PeopleValidator.Validate(layout, path, props, bad).Any(i => i.Code == "PE06"), "negativa: grupo corriendo -> PE06");
        return failures;
    }
}
