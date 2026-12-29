using UnityEngine;
using UnityEngine.InputSystem;

namespace CentroInnovacion
{
    /// <summary>
    /// Maqueta del centro para poner sobre una mesa (Centro_Maqueta.unity). En el editor: arrastrar gira, la rueda cambia el tamaño y la barra
    /// espaciadora cambia de piso. En el visor se llama a <see cref="CambiarPiso"/> desde el control y se mueve este mismo objeto.
    /// </summary>
    public class MaquetaDeMesa : MonoBehaviour
    {
        [Tooltip("0: Piso 1. 1: Piso -1.")] public GameObject[] pisos;
        public float escalaMinima = .01f, escalaMaxima = .08f;
        public int Piso { get; private set; }

        void Start() { Mostrar(0); }

        public void CambiarPiso() { if (pisos != null && pisos.Length > 0) Mostrar((Piso + 1) % pisos.Length); }

        public void Mostrar(int piso)
        {
            Piso = piso;
            for (int i = 0; i < pisos.Length; i++) if (pisos[i] != null) pisos[i].SetActive(i == piso);
        }

        void Update()
        {
            var k = Keyboard.current; if (k != null && k.spaceKey.wasPressedThisFrame) CambiarPiso();
            var m = Mouse.current; if (m == null) return;
            if (m.leftButton.isPressed) transform.Rotate(0f, -m.delta.ReadValue().x * .25f, 0f, Space.World);
            float rueda = m.scroll.ReadValue().y;
            if (Mathf.Abs(rueda) > .01f) transform.localScale = Vector3.one * Mathf.Clamp(transform.localScale.x * (rueda > 0f ? 1.08f : 1f / 1.08f), escalaMinima, escalaMaxima);
        }
    }
}
