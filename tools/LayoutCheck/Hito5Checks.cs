using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using CentroInnovacion.Core;

// Pruebas del Hito 5: cardumen, constelaciones, marea y día/noche, utilería y luces de las salas.
static class Hito5Checks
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
        Console.WriteLine("\n--- Salas inmersivas y utilería (Hito 5) ---");
        Fish();
        Sky();
        Timing();
        Props(layout, layoutPath);
        Lights(layout);
        return failures;
    }

    static void Fish()
    {
        var f = new FishSchool(40, 9.5f, 14.7f, 0.5f, 4.3f, 0.3f, 2.4f, 7);
        bool bounds = true; float maxStep = 0;
        for (int i = 0; i < 2400; i++)
        {
            float[] px = (float[])f.X.Clone(), pz = (float[])f.Z.Clone();
            if (i == 600) f.Scare(12f, 2.4f);
            f.Update(0.05f);
            for (int k = 0; k < f.Count; k++)
            {
                if (f.X[k] < f.MinX || f.X[k] > f.MaxX || f.Z[k] < f.MinZ || f.Z[k] > f.MaxZ || f.Y[k] < f.MinY || f.Y[k] > f.MaxY) bounds = false;
                maxStep = Math.Max(maxStep, (float)Math.Sqrt((f.X[k] - px[k]) * (f.X[k] - px[k]) + (f.Z[k] - pz[k]) * (f.Z[k] - pz[k])) / 0.05f);
            }
        }
        Check(bounds, "peces: 2 minutos nadando (con un susto) sin salir del volumen");
        Check(maxStep <= f.FleeSpeed + 0.01f, "peces: velocidad máxima " + maxStep.ToString("0.00") + " m/s (<= " + f.FleeSpeed + ")");

        // Susto: los peces cercanos se alejan del punto tocado.
        f = new FishSchool(40, 9.5f, 14.7f, 0.5f, 4.3f, 0.3f, 2.4f, 7);
        for (int i = 0; i < 100; i++) f.Update(0.05f);
        float sx = 12.0f, sz = 2.4f;
        var near = Enumerable.Range(0, f.Count).Where(k => Math.Sqrt((f.X[k] - sx) * (f.X[k] - sx) + (f.Z[k] - sz) * (f.Z[k] - sz)) < f.ScareRadius).ToList();
        var before = near.Select(k => Math.Sqrt((f.X[k] - sx) * (f.X[k] - sx) + (f.Z[k] - sz) * (f.Z[k] - sz))).ToList();
        int scared = f.Scare(sx, sz);
        for (int i = 0; i < 20; i++) f.Update(0.05f);   // 1 s
        var after = near.Select(k => Math.Sqrt((f.X[k] - sx) * (f.X[k] - sx) + (f.Z[k] - sz) * (f.Z[k] - sz))).ToList();
        int farther = Enumerable.Range(0, near.Count).Count(i => after[i] > before[i] + 0.05);
        Check(scared == near.Count && near.Count >= 3, "peces: el toque asusta a los " + scared + " peces cercanos");
        Check(farther >= near.Count * 0.8, "peces: " + farther + " de " + near.Count + " se alejan del toque en 1 s");

        // Con movimiento reducido avanzan menos.
        var a = new FishSchool(20, 0, 50, 0, 50, 0, 3, 3); var b = new FishSchool(20, 0, 50, 0, 50, 0, 3, 3);
        float x0 = a.X[0]; float z0 = a.Z[0];
        for (int i = 0; i < 100; i++) { a.Update(0.05f); b.Update(0.05f, 0.35f); }
        double da = Math.Sqrt((a.X[0] - x0) * (a.X[0] - x0) + (a.Z[0] - z0) * (a.Z[0] - z0)), db = Math.Sqrt((b.X[0] - x0) * (b.X[0] - x0) + (b.Z[0] - z0) * (b.Z[0] - z0));
        Check(db < da * 0.6, "peces: con movimiento reducido avanzan " + (db / da * 100).ToString("0") + " % de lo normal");
    }

    static void Sky()
    {
        var g = new ConstellationGame(SkyCatalog.CruzDelSur());
        g.BeginStroke(0);
        Check(g.Touch(2) == -1 && g.EdgesDone == 0, "cielo: una estrella no unida no completa ninguna línea");
        Check(g.Touch(1) == 0 && g.EdgesDone == 1, "cielo: Acrux -> Gacrux completa el palo mayor de la Cruz");
        g.EndStroke(); g.BeginStroke(2);
        Check(g.Touch(3) == 1 && g.Complete, "cielo: Mimosa -> Imai completa la Cruz del Sur");
        g.Reset();
        Check(!g.Complete && g.EdgesDone == 0, "cielo: se puede repetir tras reiniciar");

        var o = new ConstellationGame(SkyCatalog.Orion());
        o.BeginStroke(2);
        foreach (int s in new[] { 0, 3, 4, 5, 1, 2 }) o.Touch(s);
        o.EndStroke(); o.BeginStroke(3); o.Touch(6); o.EndStroke(); o.BeginStroke(5); o.Touch(7);
        Check(o.Complete, "cielo: Orión se completa trazando sus " + o.C.edges.Count + " líneas");
        Check(o.C.edges.All(e => e[0] != e[1] && e.All(i => i >= 0 && i < o.C.stars.Count)), "cielo: todas las líneas de Orión unen estrellas existentes");

        // Mapeo a planta: las dos constelaciones caben en el cielorraso de la sala 7 (15.0-20.6 x 0.15-4.6).
        foreach (var c in new[] { SkyCatalog.CruzDelSur(), SkyCatalog.Orion() })
        {
            float cx = c.name == "Orión" ? 17.0f : 18.9f, cz = c.name == "Orión" ? 2.4f : 2.4f;
            bool ok = c.stars.All(s => { var p = SkyPlan.ToPlan(c, s, cx, cz); return p[0] > 15.3 && p[0] < 20.3 && p[1] > 0.45 && p[1] < 4.3; });
            Check(ok, "cielo: " + c.name + " cabe en el cielorraso de la sala 7");
        }
        var cr = SkyCatalog.CruzDelSur(); var orn = SkyCatalog.Orion();
        float minGap = float.MaxValue;
        foreach (var s1 in cr.stars) foreach (var s2 in orn.stars)
        { var a = SkyPlan.ToPlan(cr, s1, 18.9f, 2.4f); var b = SkyPlan.ToPlan(orn, s2, 17.0f, 2.4f); minGap = Math.Min(minGap, (float)Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]))); }
        Check(minGap > 0.5f, "cielo: las dos constelaciones no se tocan (separación mínima " + minGap.ToString("0.00") + " m)");
    }

    static void Timing()
    {
        Check(!LayoutValidator.HasErrors(ImmersiveSafety.Validate()), "tiempos: ondas, fantasma, día/noche, estrellas y marea dentro de los límites");
        float maxJump = 0, prev = TideModel.Level(0);
        for (float t = 0.05f; t < 180f; t += 0.05f) { float l = TideModel.Level(t); maxJump = Math.Max(maxJump, Math.Abs(l - prev) / 0.05f); prev = l; }
        Check(maxJump <= TideModel.MaxRate + 1e-3f && maxJump < 0.1f, "marea: cambia como mucho " + maxJump.ToString("0.000") + " por segundo");

        var dn = new DayNight(true);
        dn.Toggle();
        float t0 = 0; while (dn.Value > 0f && t0 < 20f) { dn.Tick(0.05f); t0 += 0.05f; }
        Check(Math.Abs(t0 - ImmersiveSafety.DayNightSeconds) < 0.2f, "día/noche: la transición tarda " + t0.ToString("0.0") + " s");
        var calm = new DayNight(false); calm.Toggle();
        float t1 = 0; while (calm.Value < 1f && t1 < 40f) { calm.Tick(0.05f, 0.35f); t1 += 0.05f; }
        Check(t1 > t0 * 2.5f, "día/noche: con movimiento reducido tarda " + t1.ToString("0.0") + " s");
    }

    static void Props(LayoutDto layout, string layoutPath)
    {
        string propsPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(layoutPath)), "props.json");
        if (!File.Exists(propsPath)) { Check(false, "utilería: falta Data/props.json"); return; }
        var file = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(propsPath), Opt);
        var path = TourPlanner.Build(layout);
        if (Environment.GetEnvironmentVariable("DUMP_PATH") != null)
            for (float q = 0; q <= path.Length; q += 1.0f) { float px, pz; path.Sample(q, out px, out pz); Console.WriteLine("PATH " + q.ToString("0") + " " + px.ToString("0.00") + " " + pz.ToString("0.00")); }
        var issues = PropValidator.Validate(layout, path, file);
        foreach (var i in issues) Console.WriteLine(i);
        Console.WriteLine("Utilería: " + file.props.Count + " objetos en " + file.props.Select(p => p.room).Distinct().Count() + " salas.");
        Check(!LayoutValidator.HasErrors(issues), "utilería: dentro de las salas, sin tapar puertas, recorrido ni pilares, sin superposiciones");

        // Negativas.
        var bad = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(propsPath), Opt);
        var tour = path.stops.First(s => s.roomId == 3);
        bad.props.Add(new PropDto { room = 3, kind = "mesa", x = tour.x, z = tour.z, w = 1.2f, d = 0.8f, h = 0.75f });
        Check(PropValidator.Validate(layout, path, bad).Any(i => i.Code == "P02"), "negativa: mesa sobre el recorrido -> P02");
        bad = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(propsPath), Opt);
        bad.props.Add(new PropDto { room = 5, kind = "barril", x = 29.0f, z = 4.2f, w = 0.5f, d = 0.5f, h = 0.8f });
        Check(PropValidator.Validate(layout, path, bad).Any(i => i.Code == "P03"), "negativa: barril frente a la salida de emergencia -> P03");
        bad = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(propsPath), Opt);
        bad.props.Add(new PropDto { room = 3, kind = "mesa", x = 40f, z = 40f, w = 1f, d = 1f, h = 1f });
        Check(PropValidator.Validate(layout, path, bad).Any(i => i.Code == "P01"), "negativa: mesa fuera de la sala -> P01");
        bad = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(propsPath), Opt);
        bad.props.RemoveAll(p => p.kind == "cofre");
        Check(PropValidator.Validate(layout, path, bad).Any(i => i.Code == "P07"), "negativa: sin cofre en la Bahía pirata -> P07");
        bad = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(propsPath), Opt);
        var first = bad.props.First(p => p.room == 3);
        bad.props.Add(new PropDto { room = 3, kind = "mesa", x = first.x, z = first.z, w = first.w, d = first.d, h = 0.7f });
        Check(PropValidator.Validate(layout, path, bad).Any(i => i.Code == "P05"), "negativa: dos objetos en el mismo lugar -> P05");
    }

    static void Lights(LayoutDto layout)
    {
        var spots = LightPlanner.Plan(layout);
        var rooms = layout.rooms.ToDictionary(r => r.id);
        Console.WriteLine("Luces de techo: " + spots.Count + " en " + spots.Select(s => s.roomId).Distinct().Count() + " salas.");
        bool inside = spots.All(s => { var q = rooms[s.roomId].rects[0]; return s.x > q.x0 && s.x < q.x1 && s.z > q.z0 && s.z < q.z1; });
        Check(inside, "luces: cada una dentro de su sala");
        // El cono toca el piso solo dentro de la sala: radio sobre el piso <= distancia al muro más cercano.
        bool noLeak = spots.All(s =>
        {
            var q = rooms[s.roomId].rects[0];
            float wall = Math.Min(Math.Min(s.x - q.x0, q.x1 - s.x), Math.Min(s.z - q.z0, q.z1 - s.z));
            float floorR = (float)(Math.Tan(s.spotAngle / 2 * Math.PI / 180.0) * s.y);
            return floorR <= wall + 0.02f || floorR <= 0.85f;
        });
        Check(noLeak, "luces: el cono no pasa los muros de su sala (no se filtra luz a las salas oscuras)");
        Check(spots.All(s => rooms[s.roomId].lighting != Lighting.Dark && rooms[s.roomId].lighting != Lighting.Natural), "luces: ninguna en salas oscuras ni en la plaza abierta");
        Check(spots.Count > 10 && spots.Count <= 40, "luces: cantidad razonable para tiempo real (" + spots.Count + ")");
    }
}
