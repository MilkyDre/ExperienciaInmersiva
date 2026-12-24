using System;
using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Reparte los toques a la experiencia de la sala donde está el visitante y lleva la fase de animación compartida
    /// (_SalaPhase), más lenta con "reducir movimiento". Las salas siguen animándose solas en modo atracción.
    /// </summary>
    public class InteractionManager : MonoBehaviour
    {
        public event Action<string> Toast;
        public event Action RoomLeft;   // cambió la sala: el aviso anterior ya no corresponde

        RoomInteraction[] rooms;
        Camera cam;
        float phase;
        int lastRoom = -2;
        RoomInteraction active;
        static readonly int PhaseId = Shader.PropertyToID("_SalaPhase");

        public bool TapConsumed { get; private set; }
        public bool LockLook { get; private set; }

        public void Setup(Camera camera)
        {
            cam = camera;
            rooms = GetComponentsInChildren<RoomInteraction>(true);
            foreach (var r in rooms) { r.Say = t => { if (Toast != null) Toast(t); }; r.Begin(cam); }
        }

        /// <summary>activeRoom: sala del visitante o -1; interactive: false en modo atracción o durante un fundido.</summary>
        public void Process(TouchInputRouter input, float dt, bool reduceMotion, int activeRoom, bool interactive)
        {
            TapConsumed = false; LockLook = false;
            if (rooms == null) return;
            float calm = reduceMotion ? BarcoSafety.CalmFactor : 1f;
            phase += dt * calm;
            Shader.SetGlobalFloat(PhaseId, phase);

            int roomNow = interactive ? activeRoom : -1;
            if (roomNow != lastRoom)
            {
                lastRoom = roomNow;
                if (RoomLeft != null) RoomLeft();
                active = null;
                foreach (var r in rooms) if (r.roomId == roomNow) active = r;
                if (active != null && !string.IsNullOrEmpty(active.hint) && Toast != null) Toast(active.hint);
            }

            foreach (var r in rooms) r.Tick(dt, calm, r == active);
            if (active == null || input == null) return;

            Ray ray;
            if (input.PointerBegan || input.PointerHeld || input.PointerEnded)
            {
                ray = cam.ScreenPointToRay(input.PointerPosition);
                active.OnPointer(ray, input.PointerBegan, input.PointerHeld, input.PointerEnded);
                LockLook = active.LocksLook;
                if (LockLook) TapConsumed = true;
            }
            if (input.Tap)
            {
                ray = cam.ScreenPointToRay(input.TapPosition);
                if (active.OnTap(ray)) TapConsumed = true;
            }
        }
    }
}
