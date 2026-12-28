using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Marca una puerta entre dos salas (centro de la abertura a nivel del piso).</summary>
    public class DoorMarker : MonoBehaviour
    {
        public string doorId;
        public int roomA;
        public int roomB;
        public float width;
        public bool emergency;
    }
}
