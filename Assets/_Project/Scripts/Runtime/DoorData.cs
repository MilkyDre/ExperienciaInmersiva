using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Una puerta entre dos salas: posición, ancho, sala A y sala B.</summary>
    [CreateAssetMenu(menuName = "Centro Innovación/Puerta (DoorData)", fileName = "Puerta")]
    public class DoorData : ScriptableObject
    {
        public DoorDto data = new DoorDto();
    }
}
