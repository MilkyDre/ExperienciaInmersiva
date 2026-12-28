using UnityEngine;

namespace CentroInnovacion.Runtime
{
    /// <summary>
    /// Pantalla "en vivo" del pasillo (sala 9): una cámara fija dentro del taller de creación dibuja en una textura que se
    /// muestra en la pantalla. Es la versión posible de "ver el laboratorio desde la circulación" (estudio de casos: paños
    /// vidriados hacia la circulación), porque el pasillo no colinda con el taller.
    /// Para no gastar en vano, la cámara solo dibuja cuando la cámara del recorrido está cerca de la pantalla.
    /// La imagen no parpadea: es la sala tal cual, con la misma luz; el modo calma la atenúa con todo lo demás.
    /// </summary>
    public class VentanaEnVivo : MonoBehaviour
    {
        public Camera feed;              // cámara dentro del taller (desactivada; esta clase la prende)
        public Renderer screen;          // quad del fondo de la pantalla
        public int width = 640, height = 360;
        public float activeRadius = 16f; // metros desde la pantalla

        RenderTexture rt;

        void OnEnable()
        {
            if (feed == null || screen == null) { enabled = false; return; }
            rt = new RenderTexture(width, height, 16) { name = "TallerEnVivo" };
            rt.Create();
            feed.targetTexture = rt;
            feed.enabled = false;
            var block = new MaterialPropertyBlock();
            screen.GetPropertyBlock(block);
            block.SetTexture("_BaseMap", rt);
            screen.SetPropertyBlock(block);
        }

        void LateUpdate()
        {
            var main = Camera.main;
            bool near = main != null && (main.transform.position - transform.position).sqrMagnitude < activeRadius * activeRadius;
            if (feed.enabled != near) feed.enabled = near;
        }

        void OnDisable()
        {
            if (feed != null) { feed.enabled = false; feed.targetTexture = null; }
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
        }
    }
}
