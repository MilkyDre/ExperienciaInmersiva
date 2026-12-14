using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    /// <summary>Límites del pulido final (Hito 7): modo calma, volumen y sonido ambiente. Una sola fuente de verdad, validada con pruebas.</summary>
    public static class PolishLimits
    {
        public const float CalmLightFactor = 0.6f;          // modo calma: la luz baja al 60 %
        public const float CalmVolumeFactor = 0.5f;         // y el sonido a la mitad
        public const float MasterVolume = 0.5f;             // volumen general (0..1): limitado, nunca fuerte
        public const float MaxMasterVolume = 0.6f;
        public const float CalmTransitionSeconds = 2.5f;    // pasar a modo calma (o salir) tarda 2,5 s: nada cambia de golpe
        public const float AmbientFadeSeconds = 3f;         // fundido entre ambientes de sala
        public const float MaxBedGain = 0.22f;
        public const float MaxLfoHz = 0.15f;                // modulación del ambiente: siempre lenta
        public const float BloomIntensity = 0.22f;          // bloom suave
        public const float BloomIntensityCalm = 0.1f;

        // Las comprobaciones comparan constantes (CS0162): se dejan como guardia por si alguien cambia un valor.
#pragma warning disable CS0162
        public static List<ValidationIssue> Validate()
        {
            var l = new List<ValidationIssue>();
            Action<string> err = m => l.Add(new ValidationIssue { Severity = Severity.Error, Code = "H10", Message = m });
            if (CalmLightFactor >= 1f || CalmLightFactor < 0.3f) err("El modo calma debe bajar la luz entre 30 % y 100 %.");
            if (CalmVolumeFactor >= 1f) err("El modo calma debe bajar el sonido.");
            if (MasterVolume > MaxMasterVolume) err("El volumen general supera el máximo permitido.");
            if (1f / CalmTransitionSeconds > BarcoSafety.MaxFlashHz) err("La transición a modo calma es demasiado rápida.");
            if (1f / AmbientFadeSeconds > BarcoSafety.MaxFlashHz) err("El fundido del ambiente es demasiado rápido.");
            if (CalmLightFactor * BarcoSafety.CalmFactor <= 0f) err("Valores de calma inválidos.");
            foreach (var b in AmbientCatalog.All())
            {
                if (b.gain > MaxBedGain) err("El ambiente de la sala " + b.roomId + " es demasiado fuerte (" + b.gain + ").");
                if (b.lfoHz > MaxLfoHz) err("El ambiente de la sala " + b.roomId + " se modula demasiado rápido (" + b.lfoHz + " Hz).");
                if (b.freqs.Any(f => f < 40f || f > 1200f)) err("El ambiente de la sala " + b.roomId + " usa tonos fuera de 40-1200 Hz.");
                if (b.noise < 0f || b.noise > 0.12f) err("El ruido del ambiente de la sala " + b.roomId + " está fuera de rango.");
            }
            return l;
        }
#pragma warning restore CS0162
    }

    /// <summary>Estado del modo calma: nivel 0..1 que sube y baja suavemente. Derivados: luz, volumen y movimiento.</summary>
    public class CalmState
    {
        public bool On { get; private set; }
        public float Level { get; private set; }

        public void Set(bool on) { On = on; }

        public void Tick(float dt)
        {
            float step = dt / PolishLimits.CalmTransitionSeconds;
            Level = On ? Math.Min(1f, Level + step) : Math.Max(0f, Level - step);
        }

        public float Light { get { return 1f + (PolishLimits.CalmLightFactor - 1f) * Level; } }
        public float Volume { get { return 1f + (PolishLimits.CalmVolumeFactor - 1f) * Level; } }
        public float Motion { get { return 1f + (BarcoSafety.CalmFactor - 1f) * Level; } }
        /// <summary>Compensación de exposición en pasos (EV) equivalente a bajar la luz.</summary>
        public float ExposureStops { get { return (float)(Math.Log(Light) / Math.Log(2.0)); } }
        public float Master { get { return PolishLimits.MasterVolume * Volume; } }
    }

    /// <summary>Ambiente sonoro de una sala: acorde suave (senos), un poco de ruido filtrado y una modulación lenta.</summary>
    public class AmbientBed
    {
        public int roomId;
        public string mood;
        public float[] freqs;
        public float gain;       // volumen del ambiente (0..MaxBedGain)
        public float noise;      // mezcla de ruido filtrado (oleaje, viento)
        public float lfoHz;
    }

    // Core también se compila con .NET (sin atributos de Unity); la tabla es constante y se lee en cada frame, así que se
    // queda como static readonly y se silencia el aviso de limpieza de estáticos.
#pragma warning disable UAL0010, UAL0013
    public static class AmbientCatalog
    {
        static AmbientBed Bed(int room, string mood, float gain, float noise, float lfo, params float[] f)
        {
            return new AmbientBed { roomId = room, mood = mood, freqs = f, gain = gain, noise = noise, lfoHz = lfo };
        }

        static readonly List<AmbientBed> beds = new List<AmbientBed>
        {
            Bed(100, "escalera", 0.10f, 0.01f, 0.08f, 110f, 165f, 220f),
            Bed(0, "recepción", 0.12f, 0.01f, 0.08f, 130.8f, 196f, 261.6f),
            Bed(1, "galería holográfica", 0.12f, 0.02f, 0.10f, 98f, 146.8f, 293.7f),
            Bed(2, "ágora", 0.12f, 0.01f, 0.08f, 110f, 165f, 220f, 277.2f),
            Bed(3, "club de aprendizaje", 0.11f, 0.01f, 0.08f, 130.8f, 164.8f, 196f),
            Bed(4, "navegación", 0.14f, 0.09f, 0.10f, 49f, 73.4f, 98f),
            Bed(5, "bahía pirata", 0.14f, 0.05f, 0.10f, 73.4f, 110f, 123.5f),
            Bed(6, "maqueta de la bahía", 0.12f, 0.04f, 0.12f, 98f, 196f, 293.7f),
            Bed(7, "cielo nocturno", 0.09f, 0.02f, 0.06f, 261.6f, 392f, 523.3f),
            Bed(8, "bajo el mar", 0.14f, 0.08f, 0.12f, 55f, 82.4f, 164.8f),
            Bed(9, "paso por el hall", 0.08f, 0.01f, 0.06f, 110f, 165f),
            Bed(10, "videojuegos", 0.12f, 0.01f, 0.10f, 146.8f, 220f, 293.7f),
            Bed(11, "realidad aumentada y virtual", 0.11f, 0.02f, 0.10f, 130.8f, 196f, 329.6f),
            Bed(12, "taller", 0.11f, 0.01f, 0.08f, 110f, 164.8f, 220f),
            Bed(13, "muelle de exhibición", 0.10f, 0.02f, 0.08f, 98f, 146.8f, 196f),
            Bed(14, "plaza y rincón de calma", 0.09f, 0.06f, 0.06f, 110f, 220f, 329.6f),
            Bed(101, "salida", 0.08f, 0.04f, 0.06f, 110f, 165f),
        };

        public static IList<AmbientBed> All() { return beds; }

        /// <summary>Ambiente de la sala; si no hay uno propio, el de la recepción.</summary>
        public static AmbientBed ForRoom(int roomId)
        {
            return beds.FirstOrDefault(b => b.roomId == roomId) ?? beds.First(b => b.roomId == 0);
        }

        /// <summary>Volumen de cada ambiente en un instante: el de la sala actual sube y los demás bajan, sin sumarse más de un ambiente.</summary>
        public static float NextGain(float current, bool active, float dt)
        {
            float step = dt / PolishLimits.AmbientFadeSeconds;
            return active ? Math.Min(1f, current + step) : Math.Max(0f, current - step);
        }
    }
#pragma warning restore UAL0010, UAL0013
}
