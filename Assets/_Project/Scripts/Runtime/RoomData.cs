using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Una sala del centro. Se genera desde layout.json con Tools/Centro Innovación/1 Importar datos.</summary>
    [CreateAssetMenu(menuName = "Centro Innovación/Sala (RoomData)", fileName = "Sala")]
    public class RoomData : ScriptableObject
    {
        public RoomDto data = new RoomDto();
    }
}
