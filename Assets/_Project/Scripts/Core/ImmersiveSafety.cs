using System;
using System.Collections.Generic;

namespace CentroInnovacion.Core
{
    /// <summary>Límites y tiempos de las salas inmersivas (Hito 5). Una sola fuente de verdad, validada con pruebas.</summary>
    public static class ImmersiveSafety
    {
        public const float TidePeriodSeconds = 60f;          // un ciclo de marea por minuto
        public const float DayNightSeconds = 4f;             // pasar de día a noche tarda 4 s
        public const float HologramFadeSeconds = 1.5f;       // el fantasma aparece y se va en 1,5 s
        public const float HologramStaySeconds = 8f;
        public const float RippleSeconds = 2.5f;             // una onda en la pared dura 2,5 s
        public const float MinSecondsBetweenRipples = 0.4f;  // como mucho 2,5 ondas por segundo
        public const int MaxCoins = 40;
        public const int CoinsPerBurst = 8;
        public const float CoinLifeSeconds = 6f;
        public const float ConstellationResetSeconds = 25f; // la constelación completa se apaga sola y se puede repetir
        public const float StarPulseHz = 0.3f;               // las estrellas-guía respiran despacio

        // Las comprobaciones comparan constantes (CS0162): se dejan como guardia por si alguien cambia un valor.
#pragma warning disable CS0162
        public static List<ValidationIssue> Validate()
        {
            var l = new List<ValidationIssue>();
            Action<string> err = m => l.Add(new ValidationIssue { Severity = Severity.Error, Code = "H09", Message = m });
            float max = BarcoSafety.MaxFlashHz;
            if (1f / MinSecondsBetweenRipples > max) err("Las ondas de la pared pueden repetirse más de " + max + " veces por segundo.");
            if (1f / DayNightSeconds > max) err("El cambio de día a noche es demasiado rápido.");
            if (1f / HologramFadeSeconds > max) err("El fantasma aparece demasiado rápido.");
            if (StarPulseHz > max) err("Las estrellas-guía pulsan demasiado rápido.");
            if (TidePeriodSeconds < 30f) err("La marea es demasiado rápida (mínimo 30 s por ciclo).");
            if (CoinsPerBurst > MaxCoins) err("Una ráfaga de monedas excede el máximo de monedas vivas.");
            return l;
        }
#pragma warning restore CS0162
    }

    /// <summary>Marea de la maqueta: nivel 0..1 que sube y baja suavemente.</summary>
    public static class TideModel
    {
        public static float Level(float seconds)
        {
            return 0.5f + 0.5f * (float)Math.Sin(2.0 * Math.PI * seconds / ImmersiveSafety.TidePeriodSeconds);
        }

        /// <summary>Cambio máximo del nivel por segundo (derivada máxima).</summary>
        public static float MaxRate { get { return (float)(Math.PI / ImmersiveSafety.TidePeriodSeconds); } }
    }

    /// <summary>Día/noche de la maqueta: 0 = día, 1 = noche. Al tocar la maqueta se invierte con una transición suave.</summary>
    public class DayNight
    {
        public float Value { get; private set; }
        public bool NightTarget { get; private set; }

        public DayNight(bool startAtNight = true) { NightTarget = startAtNight; Value = startAtNight ? 1f : 0f; }

        public void Toggle() { NightTarget = !NightTarget; }

        public void Tick(float dt, float calm = 1f)
        {
            float target = NightTarget ? 1f : 0f;
            float step = dt * calm / ImmersiveSafety.DayNightSeconds;
            if (Value < target) Value = Math.Min(target, Value + step);
            else Value = Math.Max(target, Value - step);
        }
    }
}
