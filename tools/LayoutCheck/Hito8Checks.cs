using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using CentroInnovacion.Core;

// Pruebas del Hito 8: pantallas de pared, cartelería digital y conversatorio de la plaza Melgarejo.
static class Hito8Checks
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
        Console.WriteLine("\n--- Pantallas de pared y conversatorio (Hito 8) ---");
        string dir = Path.GetDirectoryName(layoutPath);
        var props = JsonSerializer.Deserialize<PropsFile>(File.ReadAllText(Path.Combine(dir, "props.json")), Opt);
        var screens = JsonSerializer.Deserialize<ScreensFile>(File.ReadAllText(Path.Combine(dir, "screens.json")), Opt);

        var issues = WallScreenValidator.Validate(layout, props, screens);
        foreach (var i in issues) Console.WriteLine(i);
        Console.WriteLine("Pantallas: " + screens.screens.Count + " en " + screens.screens.Select(s => s.room).Distinct().Count() + " salas.");
        Check(!LayoutValidator.HasErrors(issues), "pantallas: sobre muros enteros, dentro de su sala, lejos de puertas, pilares y objetos altos");
        Check(screens.screens.Count >= 10, "pantallas: al menos 10 en el centro");
        Check(screens.screens.All(s => !layout.rooms.First(r => r.id == s.room).IsDark), "pantallas: ninguna en las salas oscuras con proyección");

        // Catálogo: cada diapositiva tiene texto y las transiciones son suaves.
        bool texts = ScreenCatalog.Keys.All(k => ScreenCatalog.Get(k).All(sl => !string.IsNullOrWhiteSpace(sl.title) && !string.IsNullOrWhiteSpace(sl.line) && sl.accent >= 0 && sl.accent < ScreenCatalog.AccentCount));
        Check(texts, "catálogo: todas las diapositivas tienen título, texto y color válido");
        Check(screens.screens.All(s => ScreenCatalog.Has(s.content)), "catálogo: toda pantalla usa contenido existente");
        Check(ScreenCatalog.HoldSeconds >= 8f && ScreenCatalog.FadeSeconds >= 1f, "seguridad: cada diapositiva dura ≥ 8 s y se mezcla en ≥ 1 s (nada parpadea)");
        Check(ScreenCatalog.Keys.All(k => ScreenCatalog.Get(k).All(sl => !(sl.title + " " + sl.line).ToLowerInvariant().Contains("primer centro") && !(sl.title + " " + sl.line).ToLowerInvariant().Contains("pionero"))), "mensaje: ninguna pantalla afirma 'primer centro' ni 'pionero'");

        // Conversatorio: gradas, atril y sillas en la plaza (sala 14), frente a la pantalla grande del muro de Melgarejo.
        var plaza = props.props.Where(p => p.room == 14).ToList();
        Check(plaza.Count(p => p.kind == "gradas") >= 3 && plaza.Any(p => p.kind == "atril") && plaza.Count(p => p.kind == "silla_panel") >= 2, "conversatorio: 3 filas de gradas, atril y 2 sillas de panelistas en la plaza");
        var big = screens.screens.First(s => s.room == 14 && s.content == "conversatorio");
        Check(big.w >= 3f && Math.Abs(big.x - 49.65f) < 0.01f, "conversatorio: pantalla grande (≥ 3 m) en el muro de Melgarejo");
        var rows = plaza.Where(p => p.kind == "gradas").OrderBy(p => p.x).ToList();
        Check(rows.Zip(rows.Skip(1), (a, b) => a.h > b.h).All(x => x), "conversatorio: las filas bajan hacia la pantalla (las de atrás son más altas)");

        // Negativas.
        var bad = JsonSerializer.Deserialize<ScreensFile>(File.ReadAllText(Path.Combine(dir, "screens.json")), Opt);
        bad.screens[0].z = 8.8f;   // la bienvenida corrida hacia la puerta/otro lado del muro
        bad.screens[0].x = 0.15f;
        var tmp = JsonSerializer.Deserialize<ScreensFile>(File.ReadAllText(Path.Combine(dir, "screens.json")), Opt);
        var inDoor = tmp.screens.First(s => s.id == "S02"); inDoor.x = 1.0f;   // sobre la abertura P00
        Check(WallScreenValidator.Validate(layout, props, tmp).Any(i => i.Code == "W01" || i.Code == "W05"), "negativa: pantalla sobre la abertura de la puerta P00 -> W01/W05");
        tmp = JsonSerializer.Deserialize<ScreensFile>(File.ReadAllText(Path.Combine(dir, "screens.json")), Opt);
        tmp.screens.First(s => s.id == "S04").room = 4;
        Check(WallScreenValidator.Validate(layout, props, tmp).Any(i => i.Code == "W03"), "negativa: pantalla en la sala oscura del barco -> W03");
        tmp = JsonSerializer.Deserialize<ScreensFile>(File.ReadAllText(Path.Combine(dir, "screens.json")), Opt);
        tmp.screens.First(s => s.id == "S06").y = 0.5f;
        Check(WallScreenValidator.Validate(layout, props, tmp).Any(i => i.Code == "W07"), "negativa: pantalla a ras de piso -> W07");
        tmp = JsonSerializer.Deserialize<ScreensFile>(File.ReadAllText(Path.Combine(dir, "screens.json")), Opt);
        tmp.screens.First(s => s.id == "S01").content = "inexistente";
        Check(WallScreenValidator.Validate(layout, props, tmp).Any(i => i.Code == "W09"), "negativa: contenido que no existe -> W09");
        tmp = JsonSerializer.Deserialize<ScreensFile>(File.ReadAllText(Path.Combine(dir, "screens.json")), Opt);
        tmp.screens.First(s => s.id == "S11").x = 48.0f;   // despegada del muro
        Check(WallScreenValidator.Validate(layout, props, tmp).Any(i => i.Code == "W01"), "negativa: pantalla despegada del muro -> W01");
        return failures;
    }
}
