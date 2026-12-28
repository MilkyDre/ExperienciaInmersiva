using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Identifica un objeto de utilería (barril, cofre, maqueta…) para que las salas sepan qué se tocó.</summary>
    public class PropTag : MonoBehaviour
    {
        public string kind;
    }
}
