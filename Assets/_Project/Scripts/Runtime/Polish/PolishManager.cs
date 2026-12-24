using CentroInnovacion.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CentroInnovacion
{
    /// <summary>
    /// Pulido final: modo calma (baja luz, sonido y movimiento con una transición de 2,5 s), post-proceso suave (ACES + bloom discreto)
    /// y ambiente sonoro por sala. El estado y los límites están en Core (CalmState, PolishLimits), probados con .NET.
    /// </summary>
    public class PolishManager : MonoBehaviour
    {
        public Volume postFx;           // volumen global creado por PostFxBuilder
        public AmbientAudio audioBeds;
        public bool ambientEnabled = true;

        readonly CalmState calm = new CalmState();
        ColorAdjustments color;
        Bloom bloom;

        public bool CalmOn { get { return calm.On; } }
        /// <summary>Factor de movimiento (1 normal, 0,35 en calma): lo usa TourController junto con "Reducir movimiento".</summary>
        public float Motion { get { return calm.Motion; } }

        public void Setup()
        {
            var taskLights = GameObject.Find("IluminacionDeTrabajo");
            if (taskLights != null)
                foreach (var light in taskLights.GetComponentsInChildren<Light>())
                    light.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier =
                        UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            if (postFx != null && postFx.profile != null)
            {
                postFx.profile.TryGet(out color);
                postFx.profile.TryGet(out bloom);
            }
            if (audioBeds != null && ambientEnabled) audioBeds.Setup();
        }

        public void SetCalm(bool on) { calm.Set(on); }

        public void Tick(float dt, int roomId)
        {
            calm.Tick(dt);
            if (color != null) color.postExposure.Override(calm.ExposureStops);
            if (bloom != null) bloom.intensity.Override(Mathf.Lerp(PolishLimits.BloomIntensity, PolishLimits.BloomIntensityCalm, calm.Level));
            if (audioBeds != null && ambientEnabled) audioBeds.Tick(dt, roomId, calm.Master);
        }
    }
}
