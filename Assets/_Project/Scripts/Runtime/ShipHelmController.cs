using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Timón del barco. La lógica (ángulo de la rueda y rumbo) está en Core/HelmModel; aquí solo se mueve
    /// la rueda 3D de la cubierta. La rueda táctil de la pantalla (HelmWheel) y esta rueda giran juntas.
    /// </summary>
    public class ShipHelmController : MonoBehaviour
    {
        public Transform wheel;       // rueda 3D: gira sobre su eje X local (hacia la proa)
        public float visualSign = -1f; // si el timón gira al revés visto desde la popa, cambiar a +1

        public HelmModel Model { get; private set; }
        Quaternion baseRotation = Quaternion.identity;

        void Awake()
        {
            Model = new HelmModel();
            if (wheel != null) baseRotation = wheel.localRotation;
        }

        /// <summary>calm: 1 normal, BarcoSafety.CalmFactor con movimiento reducido. autoTurn: grados/s del piloto automático.</summary>
        public void Tick(float dt, float calm, float autoTurn)
        {
            Model.Calm = calm;
            Model.Tick(dt, autoTurn);
            if (wheel != null) wheel.localRotation = baseRotation * Quaternion.AngleAxis(visualSign * Model.Wheel, Vector3.right);
        }
    }
}
