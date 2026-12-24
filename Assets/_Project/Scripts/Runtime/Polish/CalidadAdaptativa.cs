using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CentroInnovacion
{
    /// <summary>
    /// Mantiene fluido el recorrido en 4K: si el cuadro típico no llega a la meta, baja la resolución interna de a un paso (FSR la lleva a la de
    /// la pantalla; la interfaz no cambia). Usa la mediana de 2 s, así un tirón aislado no la baja. Al volver al inicio recupera el máximo.
    /// </summary>
    public class CalidadAdaptativa : MonoBehaviour
    {
        public TourController tour;
        public float max = .75f, min = .50f, step = .05f, targetFps = 55f;
        public float Scale { get { return urp != null ? urp.renderScale : 1f; } }

        UniversalRenderPipelineAsset urp;
        readonly float[] samples = new float[240];
        int n; float since, wait = 3f, original, mine;
        bool started;

        void OnEnable()
        {
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (urp == null) { enabled = false; return; }
            original = urp.renderScale; mine = urp.renderScale = max;
        }

        void OnDisable() { if (urp != null) urp.renderScale = original; }   // en el Editor el asset no debe quedar cambiado

        void Update()
        {
            if (Mathf.Abs(urp.renderScale - mine) > .001f) return;            // otra herramienta (revisión 4K) fijó la escala: no intervenir
            bool attract = tour != null && tour.Flow != null && tour.Flow.Mode == Core.TourMode.Attract;
            if (attract) { if (started) { started = false; Set(max); } return; }
            started = true;
            float dt = Time.unscaledDeltaTime;
            if (wait > 0f) { wait -= dt; return; }
            if (n < samples.Length) samples[n++] = dt;
            since += dt; if (since < 2f) return;
            Array.Sort(samples, 0, n); float median = samples[n / 2]; since = 0f; n = 0;
            if (median > 1f / targetFps && mine > min + .001f) Set(Mathf.Max(min, mine - step));
        }

        void Set(float v) { mine = urp.renderScale = v; wait = .5f; since = 0f; n = 0; }
    }
}
