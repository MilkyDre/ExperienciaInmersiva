using System;

namespace CentroInnovacion.Core
{
    /// <summary>
    /// Límites de seguridad de la sala del barco (nada parpadea más de 3 veces por segundo, giros lentos).
    /// Los shaders reciben estos mismos valores, así que hay una sola fuente de verdad.
    /// </summary>
    public static class BarcoSafety
    {
        public const float MaxFlashHz = 3f;                // regla del proyecto
        public const float LighthousePeriodSeconds = 6f;   // un pulso suave del faro cada 6 s (0,17 por segundo)
        public const float LighthouseRiseSeconds = 0.5f;   // el pulso sube en medio segundo y baja en más de un segundo
        public const float StarTwinkleHz = 0.35f;          // titileo lento de estrellas
        public const float MaxTurnRateDegPerSec = 8f;      // giro del horizonte con el timón a tope
        public const float CalmFactor = 0.35f;             // "Reducir movimiento" / modo calma: todo al 35 %
        public const float IdleDriftDegPerSec = 0.8f;      // deriva suave cuando nadie toca el timón

        // Las condiciones comparan constantes, así que el compilador sabe hoy que no se cumplen (CS0162).
        // Se mantienen como guardia: si alguien cambia un límite, Validate (y BarcoTests) lo detectan.
#pragma warning disable CS0162
        public static System.Collections.Generic.List<ValidationIssue> Validate()
        {
            var l = new System.Collections.Generic.List<ValidationIssue>();
            Action<string> err = m => l.Add(new ValidationIssue { Severity = Severity.Error, Code = "B09", Message = m });
            if (1f / LighthousePeriodSeconds > MaxFlashHz) err("El faro pulsa más de " + MaxFlashHz + " veces por segundo.");
            if (StarTwinkleHz > MaxFlashHz) err("Las estrellas titilan más de " + MaxFlashHz + " veces por segundo.");
            if (LighthouseRiseSeconds < 0.3f) err("El pulso del faro sube demasiado rápido (debe ser suave).");
            if (MaxTurnRateDegPerSec > 10f) err("El horizonte gira demasiado rápido (máx. 10 grados por segundo).");
            if (MaxTurnRateDegPerSec * CalmFactor > 3f) err("Con movimiento reducido el horizonte aún gira más de 3 grados por segundo.");
            return l;
        }
#pragma warning restore CS0162
    }

    /// <summary>
    /// Modelo del timón: la rueda gira por arrastre (hasta 3/4 de vuelta a cada lado) y su ángulo fija la
    /// velocidad de giro del horizonte (rumbo). Al soltar, la rueda vuelve despacio al centro y el barco endereza.
    /// Sin UnityEngine: se prueba con .NET igual que el resto de Core.
    /// </summary>
    public class HelmModel
    {
        public float MaxWheelDegrees = 270f;
        public float MaxTurnRate = BarcoSafety.MaxTurnRateDegPerSec;
        public float ReturnSpeed = 60f;            // grados por segundo al soltar
        public float IdleDrift = BarcoSafety.IdleDriftDegPerSec;
        public float Calm = 1f;                    // 1 normal; BarcoSafety.CalmFactor con movimiento reducido

        public float Wheel { get; private set; }   // grados, positivo = a estribor (horario visto desde la popa)
        public float Heading { get; private set; } // 0..360
        public bool Held { get; private set; }

        /// <summary>Velocidad de giro actual del horizonte, en grados por segundo (con signo).</summary>
        public float TurnRate
        {
            get { return Wheel / MaxWheelDegrees * MaxTurnRate * Calm; }
        }

        /// <summary>Giro normalizado -1..1 (sirve para inclinar la estela del agua).</summary>
        public float Turn { get { return Wheel / MaxWheelDegrees; } }

        public void Grab() { Held = true; }
        public void Release() { Held = false; }

        /// <summary>Gira la rueda por un arrastre; delta en grados, se normaliza a -180..180 y se limita el salto.</summary>
        public void Drag(float deltaDegrees)
        {
            if (!Held) return;
            deltaDegrees = Normalize(deltaDegrees);
            if (deltaDegrees > 90f) deltaDegrees = 90f;
            if (deltaDegrees < -90f) deltaDegrees = -90f;
            Wheel = Math.Max(-MaxWheelDegrees, Math.Min(MaxWheelDegrees, Wheel + deltaDegrees));
        }

        /// <summary>autoTurn: grados por segundo cuando nadie maneja (modo atracción: el barco navega solo).</summary>
        public void Tick(float dt, float autoTurn = 0f)
        {
            if (!Held && Math.Abs(Wheel) > 0f)
            {
                float step = ReturnSpeed * dt;
                Wheel = Math.Abs(Wheel) <= step ? 0f : Wheel - Math.Sign(Wheel) * step;
            }
            float rate = Held || Math.Abs(Wheel) > 0f ? TurnRate : (autoTurn != 0f ? autoTurn : IdleDrift) * Calm;
            Heading = Wrap360(Heading + rate * dt);
        }

        public static float Normalize(float deg)
        {
            deg %= 360f;
            if (deg > 180f) deg -= 360f;
            if (deg < -180f) deg += 360f;
            return deg;
        }

        public static float Wrap360(float deg)
        {
            deg %= 360f;
            return deg < 0f ? deg + 360f : deg;
        }
    }
}
