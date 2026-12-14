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
        string svg = Environment.GetEnvironmentVariable("BARCO_SVG");
        if (!string.IsNullOrEmpty(svg)) { System.IO.File.WriteAllText(svg, Svg(layout), System.Text.Encoding.UTF8); Console.WriteLine("SVG escrito en " + svg); }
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
        Check(path.stops.Where(s => s.hasLook).Select(s => s.roomId).OrderBy(i => i).SequenceEqual(new[] { 1, 4, 5, 6, 7, 8 }), "cámara: solo la galería (1) y las salas inmersivas 4 a 8 tienen punto de mira; las demás siguen la trayectoria");
    }

    // Dibujo de la sala (planta, norte arriba, Aldunate a la izquierda) para revisar el diseño sin abrir Unity.
    static string Svg(LayoutDto layout)
    {
        var p = BarcoPlanner.Plan(layout);
        var path = TourPlanner.Build(layout);
        const float S = 110f, M = 60f;
        Func<float, float> X = x => M + (x - p.roomX0) * S;
        Func<float, float> Z = z => M + (z - p.roomZ0) * S;
        float W = (p.roomX1 - p.roomX0) * S + 2 * M, H = (p.roomZ1 - p.roomZ0) * S + 2 * M + 70;
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        Func<float, string> F = v => v.ToString("0.#", ci);
        var sb = new System.Text.StringBuilder();
        sb.Append("<svg xmlns='http://www.w3.org/2000/svg' width='" + F(W) + "' height='" + F(H) + "' font-family='sans-serif'>");
        sb.Append("<rect width='100%' height='100%' fill='#0f1a22'/>");
        sb.Append("<rect x='" + F(X(p.roomX0)) + "' y='" + F(Z(p.roomZ0)) + "' width='" + F((p.roomX1 - p.roomX0) * S) + "' height='" + F((p.roomZ1 - p.roomZ0) * S) + "' fill='#12303f' stroke='#e6edf0' stroke-width='6'/>");
        // Pantalla (arco continuo con hueco).
        var pts = new System.Collections.Generic.List<string>(); string seg = "";
        for (int i = 0; i < p.screen.Count; i++)
        {
            var q = p.screen[i];
            bool inNotch = p.notches.Any(n => n.Contains(q.theta));
            if (inNotch) { if (seg != "") { pts.Add(seg); seg = ""; } continue; }
            seg += (seg == "" ? "M" : "L") + F(X(q.x)) + " " + F(Z(q.z)) + " ";
        }
        if (seg != "") pts.Add(seg);
        foreach (var d in pts) sb.Append("<path d='" + d + "' fill='none' stroke='#4aa3ff' stroke-width='9' stroke-linecap='round'/>");
        // Cubierta.
        var deck = new System.Text.StringBuilder("M");
        for (int i = 0; i <= 40; i++) { float x = p.deckX0 + (p.deckX1 - p.deckX0) * i / 40f; deck.Append(F(X(x)) + " " + F(Z(p.deckZ - p.DeckHalfWidthAt(x))) + " L"); }
        for (int i = 40; i >= 0; i--) { float x = p.deckX0 + (p.deckX1 - p.deckX0) * i / 40f; deck.Append(F(X(x)) + " " + F(Z(p.deckZ + p.DeckHalfWidthAt(x))) + (i > 0 ? " L" : " Z")); }
        sb.Append("<path d='" + deck + "' fill='#a06a36' stroke='#5b3a1a' stroke-width='4'/>");
        // Pilares, palo mayor, timón.
        foreach (var c in layout.pillars.Where(c => c.x > p.roomX0 && c.x < p.roomX1 && c.z > p.roomZ0 && c.z < p.roomZ1))
            sb.Append("<rect x='" + F(X(c.x - layout.pillarSize / 2)) + "' y='" + F(Z(c.z - layout.pillarSize / 2)) + "' width='" + F(layout.pillarSize * S) + "' height='" + F(layout.pillarSize * S) + "' fill='#8c9498'/>");
        if (p.hasMast) sb.Append("<circle cx='" + F(X(p.mastX)) + "' cy='" + F(Z(p.mastZ)) + "' r='" + F(0.27f * S) + "' fill='#4a2e18' stroke='#c99a3c' stroke-width='3'/>");
        sb.Append("<circle cx='" + F(X(p.helmX)) + "' cy='" + F(Z(p.helmZ)) + "' r='" + F(0.2f * S) + "' fill='none' stroke='#c99a3c' stroke-width='6'/>");
        // Puertas.
        foreach (var d in layout.doors.Where(d => d.a == p.roomId || d.b == p.roomId))
        {
            float px = d.axis == "X" ? d.at : d.center, pz = d.axis == "X" ? d.center : d.at, h = d.width / 2f;
            float x0 = d.axis == "X" ? px : px - h, x1 = d.axis == "X" ? px : px + h, z0 = d.axis == "X" ? pz - h : pz, z1 = d.axis == "X" ? pz + h : pz;
            sb.Append("<line x1='" + F(X(x0)) + "' y1='" + F(Z(z0)) + "' x2='" + F(X(x1)) + "' y2='" + F(Z(z1)) + "' stroke='" + (d.emergency ? "#1fc06a" : "#e0a81c") + "' stroke-width='12'/>");
            sb.Append("<text x='" + F(X(px) + (d.axis == "X" ? -50 : 8)) + "' y='" + F(Z(pz) + (d.axis == "X" ? 0 : -14)) + "' font-size='22' fill='#e6edf0'>" + d.id + "</text>");
        }
        // Recorrido de la cámara dentro de la sala y mirada.
        var route = new System.Text.StringBuilder(); bool first = true;
        for (int i = 0; i < path.xs.Length; i++)
            if (path.xs[i] > p.roomX0 && path.xs[i] < p.roomX1 && path.zs[i] > p.roomZ0 && path.zs[i] < p.roomZ1)
            { route.Append((first ? "M" : "L") + F(X(path.xs[i])) + " " + F(Z(path.zs[i])) + " "); first = false; }
        sb.Append("<path d='" + route + "' fill='none' stroke='#ff7a3d' stroke-width='5' stroke-dasharray='12 8'/>");
        var stop = path.stops.First(q => q.roomId == p.roomId);
        sb.Append("<circle cx='" + F(X(stop.x)) + "' cy='" + F(Z(stop.z)) + "' r='10' fill='#ff7a3d'/>");
        if (stop.hasLook) sb.Append("<line x1='" + F(X(stop.x)) + "' y1='" + F(Z(stop.z)) + "' x2='" + F(X(stop.lookX)) + "' y2='" + F(Z(stop.lookZ)) + "' stroke='#ff7a3d' stroke-width='3' marker-end='url(#a)'/>");
        sb.Append("<circle cx='" + F(X(p.viewerX)) + "' cy='" + F(Z(p.viewerZ)) + "' r='6' fill='#ffffff'/>");
        float ty = H - 40;
        sb.Append("<text x='" + F(M) + "' y='" + F(ty) + "' font-size='22' fill='#e6edf0'>Sala 4 Navega en barco - azul: pantalla (" + F(p.ThetaMax - p.ThetaMin) + " grados de arco, hueco E04) - madera: cubierta - naranja: recorrido de la cámara</text>");
        sb.Append("<text x='" + F(M) + "' y='" + F(ty + 28) + "' font-size='22' fill='#9fb3bd'>Norte arriba, Aldunate a la izquierda. Punto blanco: centro de la pantalla. Verde: salida de emergencia. Amarillo: puertas del recorrido.</text>");
        sb.Append("</svg>");
        return sb.ToString();
    }
}

