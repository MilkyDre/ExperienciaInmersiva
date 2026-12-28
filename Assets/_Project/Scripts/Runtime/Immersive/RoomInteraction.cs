using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Base de las experiencias táctiles de las salas inmersivas (Hito 5). Cada sala tiene un componente que hereda de aquí.
    /// El InteractionManager decide cuál está activa (el visitante está en su sala) y le reenvía los toques.
    /// </summary>
    public abstract class RoomInteraction : MonoBehaviour
    {
        public int roomId;
        [TextArea] public string hint;           // texto breve que aparece al entrar a la sala
        public Vector4 bounds;                   // planta de la sala: minX, maxX, minZ, maxZ (lo escribe el builder)

        public System.Action<string> Say;        // aviso breve en pantalla (lo conecta InteractionManager)

        protected Camera cam;

        public virtual void Begin(Camera camera) { cam = camera; }

        /// <summary>Se llama siempre (también sin visitante): animaciones ambientales. calm: 1 normal, menor con movimiento reducido.</summary>
        public abstract void Tick(float dt, float calm, bool active);

        /// <summary>Toque corto. Devuelve true si la sala lo usó (así la exploración libre no camina hacia ahí).</summary>
        public virtual bool OnTap(Ray ray) { return false; }

        /// <summary>Dedo apoyado (para trazar). Devuelve true mientras la sala lo está usando.</summary>
        public virtual bool OnPointer(Ray ray, bool began, bool held, bool ended) { return false; }

        /// <summary>true mientras el dedo traza: la cámara libre no debe girar.</summary>
        public virtual bool LocksLook { get { return false; } }

        protected bool InsideRoom(Vector3 world, float margin = 0.3f)
        {
            Vector2 p = LayoutSpace.ToPlan(world);
            return p.x > bounds.x - margin && p.x < bounds.y + margin && p.y > bounds.z - margin && p.y < bounds.w + margin;
        }
    }
}
