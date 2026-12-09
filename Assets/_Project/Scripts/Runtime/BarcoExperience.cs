using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sala 4, "Navega en barco": reparte el rumbo y la fase de animación a los shaders del horizonte, el agua y el
    /// cielorraso. La fase se acumula aquí (no se usa el reloj del juego) para poder ir más lenta con movimiento
    /// reducido sin saltos ni tirones. Los materiales se copian al iniciar: jugar no modifica los assets.
    /// </summary>
    public class BarcoExperience : MonoBehaviour
    {
        public ShipHelmController helm;
        public Renderer screenRenderer, waterRenderer, ceilingRenderer;
        public Vector4 deck;              // mundo: cx, cz, medio largo, medio ancho (lo escribe BarcoBuilder)
        public float verticalDegrees = 42f;
        public float horizonV = 0.48f;
        public float autoTurn = 3f;       // grados/s del piloto automático en modo atracción

        Material horizon, water, stars;
        float phase;
        Vector2 flow;
        static readonly int HeadingId = Shader.PropertyToID("_Heading"), PhaseId = Shader.PropertyToID("_Phase"), FlowId = Shader.PropertyToID("_Flow");

        public float Wheel { get { return helm.Model.Wheel; } }
        public bool Held { get { return helm.Model.Held; } }

        public void Setup()
        {
            horizon = screenRenderer.material;
            water = waterRenderer.material;
            stars = ceilingRenderer.material;
            horizon.SetFloat("_VDeg", verticalDegrees);
            horizon.SetFloat("_Horizon", horizonV);
            horizon.SetFloat("_LightPeriod", BarcoSafety.LighthousePeriodSeconds);
            horizon.SetFloat("_LightRise", BarcoSafety.LighthouseRiseSeconds);
            horizon.SetFloat("_TwinkleHz", BarcoSafety.StarTwinkleHz);
            stars.SetFloat("_TwinkleHz", BarcoSafety.StarTwinkleHz);
            water.SetVector("_Deck", deck);
        }

        public void Grab() { helm.Model.Grab(); }
        public void Release() { helm.Model.Release(); }
        public void Drag(float deltaDegrees) { helm.Model.Drag(deltaDegrees); }

        /// <summary>reduceMotion: el visitante pidió menos movimiento. autopilot: modo atracción (el barco navega solo).</summary>
        public void Tick(float dt, bool reduceMotion, bool autopilot)
        {
            float calm = reduceMotion ? BarcoSafety.CalmFactor : 1f;
            helm.Tick(dt, calm, autopilot ? autoTurn : 0f);

            phase += dt * calm;
            flow.x += dt * calm * 0.6f;                            // el agua corre de proa a popa
            flow.y += dt * calm * 0.5f * helm.Model.Turn;          // y se inclina con el giro

            horizon.SetFloat(HeadingId, helm.Model.Heading);
            horizon.SetFloat(PhaseId, phase);
            water.SetFloat(PhaseId, phase);
            water.SetVector(FlowId, new Vector4(flow.x, flow.y, 0f, 0f));
            stars.SetFloat(PhaseId, phase);
        }
    }
}
