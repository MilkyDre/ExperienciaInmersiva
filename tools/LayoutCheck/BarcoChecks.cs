using System;
using System.Linq;
using System.Text.Json;
using CentroInnovacion.Core;

// Pruebas del Hito 4: geometría de la sala del barco, timón y límites de seguridad.
static class BarcoChecks
{
    static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
    static int failures;
    static void Check(bool cond, string name)
    {
        Console.WriteLine((cond ? "OK     " : "FALLA  ") + name);
        if (!cond) failures++;
    }
    static LayoutDto Clone(LayoutDto d) { return JsonSerializer.Deserialize<LayoutDto>(JsonSerializer.Serialize(d, Opt), Opt); }

    public static int Run(LayoutDto layout)
    {
        failures = 0;
        Console.WriteLine("\n--- Sala del barco (Hito 4) ---");
        Geometry(layout);
        Helm();
        Camera(layout);
        return failures;
    }

    static void Geometry(LayoutDto layout)
    {
        var plan = BarcoPlanner.Plan(layout);
        var issues = BarcoValidator.Validate(layout, plan);
        foreach (var i in issues) Console.WriteLine(i);
        Check(!LayoutValidator.HasErrors(issues), "barco: geometría válida (cubierta, pasillos, pilares, salida de emergencia, timón)");
        Console.WriteLine(string.Format("Barco: centro ({0:0.00}; {1:0.00}), cubierta X {2:0.0}-{3:0.0}, palo mayor {4}, timón ({5:0.0}; {6:0.0}), radio medio {7:0.00} m, {8} muestras de pantalla, huecos: {9}",
            plan.viewerX, plan.viewerZ, plan.deckX0, plan.deckX1, plan.hasMast ? "(" + plan.mastX + "; " + plan.mastZ + ")" : "no", plan.helmX, plan.helmZ,
            plan.AverageRadius, plan.screen.Count, string.Join(", ", plan.notches.Select(n => n.a.ToString("0") + ".." + n.b.ToString("0")))));

        Check(plan.hasMast && Math.Abs(plan.mastX - 35.4f) < 0.01f, "barco: el pilar (35,4; 4,5) es el palo mayor");
        Check(plan.DeckContains(plan.mastX, plan.mastZ, 0.2f), "barco: el palo mayor queda dentro de la cubierta");
        Check(plan.notches.Count == 1, "barco: un hueco en la pantalla para la salida E04");
        Check(plan.Coverage >= 200f && plan.ThetaMax - plan.ThetaMin > 225f, "barco: pantalla de más de 225 grados de arco");
        Check(plan.screen.All(s => s.x >= plan.innerX0 - 0.01f && s.x <= plan.innerX1 + 0.01f && s.z >= plan.innerZ0 - 0.01f && s.z <= plan.innerZ1 + 0.01f),
            "barco: ningún punto de la pantalla sale del rectángulo interior");

        // Negativas.
        var p2 = BarcoPlanner.Plan(layout); p2.deckHeight = 0.30f;
        Check(BarcoValidator.Validate(layout, p2).Any(i => i.Code == "B02"), "negativa: cubierta de 30 cm -> B02");
        var p3 = BarcoPlanner.Plan(layout); p3.deckX0 = 31.9f;
        Check(BarcoValidator.Validate(layout, p3).Any(i => i.Code == "B03"), "negativa: popa pegada al muro de entrada -> B03");
        var l4 = Clone(layout); l4.pillars.Add(new PointDto(35.4f, 7.6f));
        Check(BarcoValidator.Validate(l4, BarcoPlanner.Plan(l4)).Any(i => i.Code == "B04"), "negativa: pilar suelto delante de la pantalla -> B04");
        var p5 = BarcoPlanner.Plan(layout); p5.notches.Clear();
        Check(BarcoValidator.Validate(layout, p5).Any(i => i.Code == "B05"), "negativa: salida de emergencia tapada -> B05");
        var p8 = BarcoPlanner.Plan(layout); p8.helmX = 31.9f;
        Check(BarcoValidator.Validate(layout, p8).Any(i => i.Code == "B08"), "negativa: timón fuera de la cubierta -> B08");
        var p7 = BarcoPlanner.Plan(layout); var end = p7.screen[p7.screen.Count - 1]; end.x = 31.8f; end.z = 7.9f;
        Check(BarcoValidator.Validate(layout, p7).Any(i => i.Code == "B07"), "negativa: extremo de la pantalla pegado a la puerta P04 -> B07");
        Check(!LayoutValidator.HasErrors(BarcoSafety.Validate()), "seguridad: faro, estrellas y giro dentro de los límites");
    }

    static void Helm()
    {
        var h = new HelmModel();
        h.Drag(40f);
        Check(h.Wheel == 0f, "timón: sin agarrarlo, el arrastre no hace nada");

        h.Grab(); h.Drag(100f);
        Check(h.Wheel <= 90f + 1e-3f, "timón: un salto brusco se limita a 90 grados por evento");
        for (int i = 0; i < 20; i++) h.Drag(60f);
        Check(Math.Abs(h.Wheel - 270f) < 1e-3f, "timón: tope a 270 grados (3/4 de vuelta)");
        h.Drag(-1000f); h.Drag(-1000f); h.Drag(-1000f); h.Drag(-1000f);
        Check(h.Wheel >= -270f - 1e-3f, "timón: tope también a babor");

        // Giro del horizonte.
        h = new HelmModel(); h.Grab(); h.Drag(90f); h.Drag(90f); h.Drag(90f);   // 270
        float h0 = h.Heading;
        for (int i = 0; i < 20; i++) h.Tick(0.05f);   // 1 s
        float turned = HelmModel.Normalize(h.Heading - h0);
        Check(Math.Abs(turned - BarcoSafety.MaxTurnRateDegPerSec) < 0.2f, "timón: a tope gira " + turned.ToString("0.0") + " grados por segundo (máx. " + BarcoSafety.MaxTurnRateDegPerSec + ")");
        Check(Math.Abs(h.TurnRate) <= BarcoSafety.MaxTurnRateDegPerSec + 1e-3f, "timón: nunca supera el giro máximo");

        // Al soltar, la rueda vuelve al centro y el giro se apaga suavemente.
        h.Release();
        float prev = Math.Abs(h.TurnRate); bool decreasing = true;
        for (int i = 0; i < 120; i++) { h.Tick(0.05f); float r = Math.Abs(h.TurnRate); if (r > prev + 1e-4f) decreasing = false; prev = r; }
        Check(h.Wheel == 0f && decreasing, "timón: al soltar vuelve al centro sin sacudidas (en menos de 6 s)");

        // Movimiento reducido.
        var c = new HelmModel { Calm = BarcoSafety.CalmFactor }; c.Grab(); c.Drag(90f); c.Drag(90f); c.Drag(90f);
        Check(Math.Abs(c.TurnRate) <= 3f, "timón: con movimiento reducido el giro máximo es " + Math.Abs(c.TurnRate).ToString("0.0") + " grados por segundo (<= 3)");

        // Deriva y piloto automático.
        var d = new HelmModel(); float d0 = d.Heading;
        for (int i = 0; i < 20; i++) d.Tick(0.05f);
        Check(Math.Abs(d.Heading - d0 - BarcoSafety.IdleDriftDegPerSec) < 0.05f, "timón: sin manos deriva despacio (" + BarcoSafety.IdleDriftDegPerSec + " grados por segundo)");
        var a = new HelmModel(); for (int i = 0; i < 20; i++) a.Tick(0.05f, 3f);
        Check(Math.Abs(a.Heading - 3f) < 0.05f, "timón: el piloto automático del modo atracción gira 3 grados por segundo");

        // Envolvente de 0..360.
        var w = new HelmModel(); w.Grab(); w.Drag(90f); w.Drag(90f); w.Drag(90f);
        bool inRange = true; for (int i = 0; i < 4000; i++) { w.Tick(0.05f); if (w.Heading < 0f || w.Heading >= 360f) inRange = false; }
        Check(inRange, "timón: el rumbo se mantiene entre 0 y 360 al dar vueltas");
        Check(Math.Abs(HelmModel.Normalize(350f) + 10f) < 1e-4f && Math.Abs(HelmModel.Normalize(-190f) - 170f) < 1e-4f, "timón: diferencia de ángulos por el camino corto");
    }

    static void Camera(LayoutDto layout)
    {
        var path = TourPlanner.Build(layout);
        var stop = path.stops.First(s => s.roomId == 4);
        Check(stop.hasLook && Math.Abs(stop.lookX - 36.2f) < 0.01f, "cámara: la parada del barco mira hacia la proa/pantalla");
        Check(Math.Abs(stop.x - 32.9f) < 0.01f && Math.Abs(stop.z - 4.5f) < 0.01f, "cámara: la parada del barco está detrás del timón (32,9; 4,5)");
        Check(path.stops.Where(s => s.roomId != 4).All(s => !s.hasLook), "cámara: las demás paradas siguen la trayectoria");
    }
}
