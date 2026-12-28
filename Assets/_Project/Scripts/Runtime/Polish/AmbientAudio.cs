using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sonido ambiente por sala, generado por código (acordes suaves de senos + ruido filtrado + modulación lenta): no hace falta
    /// ningún archivo de audio. Cada ambiente es un bucle de 8 s sin cortes (las frecuencias caen en múltiplos de 1/8 Hz).
    /// Al cambiar de sala se hace un fundido de 3 s; el volumen general está limitado y baja con el modo calma.
    /// </summary>
    public class AmbientAudio : MonoBehaviour
    {
        const int Rate = 22050;
        const float LoopSeconds = 8f;

        class Voice { public AmbientBed bed; public AudioSource src; public float level; }
        readonly List<Voice> voices = new List<Voice>();
        int currentRoom = int.MinValue;

        public void Setup()
        {
            foreach (var bed in AmbientCatalog.All())
            {
                var go = new GameObject("Ambiente " + bed.mood);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.clip = MakeClip(bed);
                src.loop = true; src.spatialBlend = 0f; src.volume = 0f; src.playOnAwake = false;
                src.Play();
                voices.Add(new Voice { bed = bed, src = src });
            }
        }

        /// <summary>roomId: sala donde está el visitante (-1 si no hay); master: volumen general ya con la calma aplicada.</summary>
        public void Tick(float dt, int roomId, float master)
        {
            currentRoom = AmbientCatalog.ForRoom(roomId).roomId;
            AudioListener.volume = Mathf.Min(master, PolishLimits.MaxMasterVolume);
            foreach (var v in voices)
            {
                v.level = AmbientCatalog.NextGain(v.level, v.bed.roomId == currentRoom, dt);
                float smooth = v.level * v.level * (3f - 2f * v.level);
                v.src.volume = smooth * v.bed.gain / PolishLimits.MaxBedGain;   // 0..1 relativo al ambiente más fuerte
            }
        }

        static AudioClip MakeClip(AmbientBed bed)
        {
            int n = (int)(Rate * LoopSeconds);
            var data = new float[n];
            var rnd = new System.Random(bed.roomId * 13 + 5);

            // Ruido filtrado (paso bajo) con empalme al final para que el bucle no se note.
            var noise = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++) { lp += 0.02f * (((float)rnd.NextDouble() * 2f - 1f) - lp); noise[i] = lp * 6f; }
            int fade = Rate / 2;
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                noise[i] = noise[i] * t + noise[n - fade + i] * (1f - t);
            }

            float lfoHz = Mathf.Round(bed.lfoHz * LoopSeconds) / LoopSeconds;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float s = 0f;
                for (int k = 0; k < bed.freqs.Length; k++)
                {
                    float f = Mathf.Round(bed.freqs[k] * LoopSeconds) / LoopSeconds;
                    s += Mathf.Sin(2f * Mathf.PI * f * t + k * 1.3f) / bed.freqs.Length;
                }
                float lfo = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * lfoHz * t);   // respira despacio (≤ 0,15 Hz)
                data[i] = (s * lfo + noise[i] * bed.noise * 4f) * 0.7f;
            }
            var clip = AudioClip.Create("Ambiente_" + bed.roomId, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
