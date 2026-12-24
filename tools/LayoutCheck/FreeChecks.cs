using System;
using System.Collections.Generic;
using System.Linq;
using CentroInnovacion.Core;

// Pruebas del Hito 3: gestos táctiles, minimapa, ubicación de salas y exploración libre en TourFlow.
static class FreeChecks
{
    static int failures;
    static void Check(bool cond, string name)
    {
        Console.WriteLine((cond ? "OK     " : "FALLA  ") + name);
        if (!cond) failures++;
    }
    static TouchSample[] S(params TouchSample[] t) { return t; }

    public static int Run(LayoutDto layout)
    {
        failures = 0;
        Console.WriteLine("\n--- Exploración libre (Hito 3) ---");
        Gestures();
        MiniMap(layout);
        FreeFlow(layout);
        return failures;
    }

    static void Gestures()
    {
        // Toque corto.
        var g = new GestureRecognizer();
        g.Process(0.00f, S(new TouchSample(1, 100, 100, true, false)));
        g.Process(0.10f, S(new TouchSample(1, 102, 101, false, true)));
        Check(g.Tapped && Math.Abs(g.TapX - 102) < 0.01f, "gestos: toque corto = Tap en la posición del dedo");

        // Pulsación larga: no es toque.
        g = new GestureRecognizer();
        g.Process(0.0f, S(new TouchSample(1, 100, 100, true, false)));
        g.Process(0.6f, S(new TouchSample(1, 100, 100, false, true)));
        Check(!g.Tapped, "gestos: pulsación larga no cuenta como toque");

        // Arrastre de un dedo.
        g = new GestureRecognizer();
        float total = 0; bool tappedEver = false, dragged = false; float t = 0;
        g.Process(t, S(new TouchSample(1, 100, 100, true, false)));
        for (int i = 1; i <= 10; i++)
        {
            t += 0.03f; g.Process(t, S(new TouchSample(1, 100, 100 + 20 * i, false, false)));
            total += g.DragDy; dragged |= g.Dragging; tappedEver |= g.Tapped;
        }
        t += 0.03f; g.Process(t, S(new TouchSample(1, 100, 300, false, true))); tappedEver |= g.Tapped;
        Check(dragged && total > 140 && total < 200 && !tappedEver, "gestos: arrastre entrega el desplazamiento (sin saltos) y no genera toque (" + total.ToString("0") + " px)");

        // Pellizco: separar y juntar.
        g = new GestureRecognizer();
        g.Process(0, S(new TouchSample(1, 100, 500, true, false), new TouchSample(2, 300, 500, true, false)));
        float ratio = 1f; bool dragInPinch = false, tapInPinch = false;
        for (int i = 1; i <= 5; i++)
        {
            g.Process(i * 0.03f, S(new TouchSample(1, 100 - 10 * i, 500, false, false), new TouchSample(2, 300 + 10 * i, 500, false, false)));
            ratio *= g.PinchRatio; dragInPinch |= g.Dragging; tapInPinch |= g.Tapped;
        }
        Check(Math.Abs(ratio - 300f / 200f) < 0.02f && !dragInPinch, "gestos: pellizco hacia afuera acumula razón " + ratio.ToString("0.00") + " (esperada 1,50) sin arrastre");
        g.Process(0.2f, S(new TouchSample(1, 50, 500, false, true), new TouchSample(2, 350, 500, false, false)));
        tapInPinch |= g.Tapped;
        // El dedo que queda no debe arrastrar ni tocar.
        bool dragAfter = false, tapAfter = false;
        for (int i = 1; i <= 8; i++)
        {
            g.Process(0.2f + i * 0.03f, S(new TouchSample(2, 350, 500 + 25 * i, false, false)));
            dragAfter |= g.Dragging;
        }
        g.Process(0.6f, S(new TouchSample(2, 350, 700, false, true))); tapAfter = g.Tapped;
        Check(!tapInPinch && !dragAfter && !tapAfter, "gestos: tras un pellizco, el dedo restante no arrastra ni toca");

        g = new GestureRecognizer();
        g.Process(0, S(new TouchSample(1, 100, 500, true, false), new TouchSample(2, 400, 500, true, false)));
        ratio = 1f;
        for (int i = 1; i <= 5; i++) { g.Process(i * 0.03f, S(new TouchSample(1, 100 + 20 * i, 500, false, false), new TouchSample(2, 400 - 20 * i, 500, false, false))); ratio *= g.PinchRatio; }
        Check(ratio < 0.7f, "gestos: pellizco hacia adentro da razón < 1 (" + ratio.ToString("0.00") + ")");
    }

    static void MiniMap(LayoutDto layout)
    {
        var path = TourPlanner.Build(layout);
        var view = MiniMapView.Fit(layout.shell.lengthX, layout.shell.widthZ, 1900, 500, 20);

        bool allStops = true;
        for (int i = 0; i < path.stops.Count; i++)
        {
            var s = path.stops[i];
            int hit = view.StopAt(layout, path, view.PxX(s.x), view.PxY(s.z));
            if (hit != i) { allStops = false; Console.WriteLine("  parada " + i + " (sala " + s.roomId + ") devolvió " + hit); }
        }
        Check(allStops, "minimapa: tocar el punto de cada sala devuelve su parada (15 de 15)");

        Check(Math.Abs(view.PlanX(view.PxX(12.3f)) - 12.3f) < 1e-3f && Math.Abs(view.PlanZ(view.PxY(7.7f)) - 7.7f) < 1e-3f, "minimapa: conversión pantalla <-> planta es reversible");
        Check(view.StopAt(layout, path, view.PxX(6.0f), view.PxY(11.5f)) == -1, "minimapa: tocar un servicio (colación) no salta a ninguna sala");
        Check(view.StopAt(layout, path, view.PxX(43.1f), view.PxY(1.0f)) == -1, "minimapa: tocar el núcleo de salida no salta a ninguna sala");
        Check(view.StopAt(layout, path, view.PxX(0), view.PxY(0)) == -1, "minimapa: tocar fuera del edificio no hace nada");

        var r9 = layout.rooms.First(r => r.id == 9).rects[0];
        float minTouch = Math.Min(r9.SizeX, r9.SizeZ) * view.Scale;
        Check(minTouch >= 70f, "minimapa: la sala más angosta (9) mide " + minTouch.ToString("0") + " px de ancho (mínimo 70)");
    }

    static void FreeFlow(LayoutDto layout)
    {
        var path = TourPlanner.Build(layout);
        var st = new TourSettings();
        const float dt = 0.05f;

        // Cambio a libre con fundido: el modo cambia recién con la pantalla en negro.
        var f = new TourFlow(path, st);
        var events = new List<(TourMode m, int stop)>();
        f.Blackout += (m, s) => events.Add((m, s));
        float t = 0; for (; t < 40; t += dt) f.Tick(dt);
        int expectedStop = f.NearestStop(f.Distance);
        f.StartFree();
        f.Tick(0.1f);
        Check(f.Mode == TourMode.Attract && events.Count == 0, "libre: el modo no cambia hasta que la pantalla esté en negro");
        for (t = 0; t < 3; t += dt) f.Tick(dt);
        Check(f.Mode == TourMode.Free && !f.Fading && f.FadeAlpha == 0f, "libre: tras el fundido queda en exploración libre y con imagen");
        Check(events.Count == 1 && events[0].m == TourMode.Free && events[0].stop == expectedStop, "libre: aviso único de pantalla negra con la parada más cercana (" + expectedStop + ")");

        // Se queda mientras haya uso; 60 s sin uso vuelve a la atracción.
        for (t = 0; t < 100; t += dt) { f.Tick(dt); if (t % 20 < dt) f.UserActivity(); }
        Check(f.Mode == TourMode.Free, "libre: con toques cada 20 s se queda en exploración libre");
        for (t = 0; t < 70; t += dt) f.Tick(dt);
        Check(f.Mode == TourMode.Attract && events.Last().m == TourMode.Attract, "libre: 60 s sin uso vuelve al modo atracción (con aviso de pantalla negra)");

        // Salto desde el minimapa.
        var f2 = new TourFlow(path, st);
        var ev2 = new List<(TourMode m, int stop)>();
        f2.Blackout += (m, s) => ev2.Add((m, s));
        f2.TeleportFree(5);
        for (t = 0; t < 3; t += dt) f2.Tick(dt);
        Check(ev2.Count == 0, "libre: pedir un salto fuera de la exploración libre se ignora");
        f2.StartFree(); for (t = 0; t < 3; t += dt) f2.Tick(dt);
        ev2.Clear();
        f2.TeleportFree(7);
        for (t = 0; t < 3; t += dt) f2.Tick(dt);
        Check(f2.Mode == TourMode.Free && ev2.Count == 1 && ev2[0].m == TourMode.Free && ev2[0].stop == 7 && f2.StopIndex == 7, "libre: el minimapa salta a la sala 7 con fundido y sigue en libre");
        f2.TeleportFree(99); f2.TeleportFree(-1);
        for (t = 0; t < 3; t += dt) f2.Tick(dt);
        Check(ev2.Count == 1, "libre: saltos a salas inexistentes se ignoran");

        // Libre -> guiado y de vuelta a atracción.
        f2.StartGuided(); for (t = 0; t < 4; t += dt) f2.Tick(dt);
        Check(f2.Mode == TourMode.Guided && f2.InfoVisible && f2.StopIndex == 0, "libre: 'Comenzar recorrido' desde la exploración libre abre la ficha de la sala 0");
    }
}
