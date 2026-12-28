using System;
using System.Linq;
using CentroInnovacion.Core;

// Pruebas del Hito 7: modo calma, límites de volumen y ambientes sonoros.
static class Hito7Checks
{
    static int failures;
    static void Check(bool cond, string name)
    {
        Console.WriteLine((cond ? "OK     " : "FALLA  ") + name);
        if (!cond) failures++;
    }

    public static int Run(LayoutDto layout)
    {
        failures = 0;
        Console.WriteLine("\n--- Pulido final (Hito 7) ---");
        Check(!PolishLimits.Validate().Any(i => i.Severity == Severity.Error), "límites: calma, volumen, fundidos y ambientes dentro de lo permitido (H10)");

        var c = new CalmState();
        Check(c.Light == 1f && c.Volume == 1f && c.Motion == 1f, "calma: apagada no cambia nada");
        c.Set(true);
        float prevLight = 1f, maxStep = 0f; int ticks = 0;
        while (c.Level < 1f && ticks < 1000) { c.Tick(0.05f); maxStep = Math.Max(maxStep, prevLight - c.Light); prevLight = c.Light; ticks++; }
        Check(Math.Abs(ticks * 0.05f - PolishLimits.CalmTransitionSeconds) < 0.1f, "calma: la transición tarda " + (ticks * 0.05f).ToString("0.0") + " s");
        Check(Math.Abs(c.Light - PolishLimits.CalmLightFactor) < 1e-4f && Math.Abs(c.Volume - PolishLimits.CalmVolumeFactor) < 1e-4f && Math.Abs(c.Motion - BarcoSafety.CalmFactor) < 1e-4f, "calma: luz, sonido y movimiento bajan a sus valores");
        Check(maxStep < 0.02f, "calma: la luz baja como mucho " + (maxStep * 20).ToString("0.000") + " por segundo (sin saltos)");
        Check(c.ExposureStops < -0.5f && c.ExposureStops > -1f, "calma: compensación de exposición " + c.ExposureStops.ToString("0.00") + " EV");
        Check(c.Master < PolishLimits.MasterVolume && c.Master > 0f, "calma: volumen general " + c.Master.ToString("0.00") + " (< " + PolishLimits.MasterVolume + ")");
        c.Set(false);
        for (int i = 0; i < 100; i++) c.Tick(0.05f);
        Check(c.Level == 0f && c.Light == 1f, "calma: al apagarla todo vuelve a la normalidad");

        // Ambientes.
        var ids = layout.rooms.Select(r => r.id).ToList();
        Check(ids.Where(id => id != 200 && id != 201 && id != 202).All(id => AmbientCatalog.All().Any(b => b.roomId == id)), "sonido: cada sala de la ruta tiene su ambiente");
        Check(AmbientCatalog.ForRoom(999).roomId == 0, "sonido: una sala desconocida usa el ambiente de la recepción");
        float g = 0f; int n = 0;
        while (g < 1f && n < 1000) { g = AmbientCatalog.NextGain(g, true, 0.05f); n++; }
        Check(Math.Abs(n * 0.05f - PolishLimits.AmbientFadeSeconds) < 0.1f, "sonido: el fundido entre salas tarda " + (n * 0.05f).ToString("0.0") + " s");
        Check(AmbientCatalog.All().Max(b => b.gain) * 3 * PolishLimits.MasterVolume < 0.5f, "sonido: el peor caso (3 tonos) queda bajo el máximo de volumen");
        return failures;
    }
}
