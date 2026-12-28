using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Marca un GameObject como sala. Lo usarán TourController, MiniMap y NPCGroupSpawner.</summary>
    public class RoomMarker : MonoBehaviour
    {
        public int roomId;
        public string displayName;
        public string kind;
        public string lighting;
        public Bounds[] bounds;

        public Vector3 Center
        {
            get
            {
                if (bounds == null || bounds.Length == 0) return transform.position;
                var b = bounds[0];
                for (int i = 1; i < bounds.Length; i++) b.Encapsulate(bounds[i]);
                return b.center;
            }
        }
    }
}
