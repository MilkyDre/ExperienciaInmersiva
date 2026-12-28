using System;
using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CentroInnovacion
{
    /// <summary>
    /// Convierte toques (y mouse/rueda para probar en el Editor) en gestos del mundo 3D:
    /// toque, arrastre de un dedo y pellizco. Ignora los dedos que empiezan sobre la interfaz.
    /// El reconocimiento está en Core/GestureRecognizer (probado con .NET).
    /// </summary>
    public class TouchInputRouter : MonoBehaviour
    {
        /// <summary>Devuelve true si la posición de pantalla está sobre un botón o el minimapa.</summary>
        public Func<Vector2, bool> IsOverUi;

        public bool Tap { get; private set; }
        public Vector2 TapPosition { get; private set; }
        public Vector2 Drag { get; private set; }      // píxeles, Y positivo hacia arriba
        public float Pinch { get; private set; } = 1f; // > 1: acercar

        // Primer dedo (o mouse) que empezó fuera de la interfaz: sirve para trazar (constelaciones). Origen abajo a la izquierda.
        public bool PointerBegan { get; private set; }
        public bool PointerHeld { get; private set; }
        public bool PointerEnded { get; private set; }
        public Vector2 PointerPosition { get; private set; }

        // Mouse sobre la escena (no sobre la interfaz) y sin botón apretado: para la vista previa de destino en el piso.
        public bool HoverValid { get; private set; }
        public Vector2 HoverPosition { get; private set; }

        // 0,6 s: un clic de mouse sin apuro también cuenta como toque (antes 0,35 s y muchos clics no caminaban).
        readonly GestureRecognizer recognizer = new GestureRecognizer { SlopPixels = 40f, TapMaxSeconds = 0.6f };
        readonly List<TouchSample> samples = new List<TouchSample>();
        readonly HashSet<int> blocked = new HashSet<int>();
        bool mouseBlocked;
        float lastTouchTime = -10f;

        void OnEnable() { EnhancedTouchSupport.Enable(); }

        void Update()
        {
            samples.Clear();

            foreach (var t in Touch.activeTouches)
            {
                lastTouchTime = Time.unscaledTime;
                int id = t.touchId;
                bool began = t.phase == TouchPhase.Began;
                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                Vector2 pos = t.screenPosition;
                if (began && IsOverUi != null && IsOverUi(pos)) blocked.Add(id);
                if (blocked.Contains(id)) { if (ended) blocked.Remove(id); continue; }
                samples.Add(new TouchSample(id, pos.x, pos.y, began, ended));
            }

            // Mouse: solo si no hubo toques hace poco (algunas pantallas táctiles también emulan mouse).
            var mouse = Mouse.current;
            bool mouseUsable = mouse != null && Time.unscaledTime - lastTouchTime > 0.5f;
            float wheel = 0f;
            HoverValid = false;
            if (mouseUsable)
            {
                Vector2 mp = mouse.position.ReadValue();
                HoverPosition = mp;
                HoverValid = !mouse.leftButton.isPressed && mp.x >= 0 && mp.y >= 0 && mp.x <= Screen.width && mp.y <= Screen.height
                             && !(IsOverUi != null && IsOverUi(mp));
                bool down = mouse.leftButton.wasPressedThisFrame, up = mouse.leftButton.wasReleasedThisFrame, held = mouse.leftButton.isPressed;
                if (down && IsOverUi != null && IsOverUi(mp)) mouseBlocked = true;
                if (!mouseBlocked && (down || held || up)) samples.Add(new TouchSample(-1, mp.x, mp.y, down, up));
                if (up) mouseBlocked = false;
                if (!(IsOverUi != null && IsOverUi(mp))) wheel = mouse.scroll.ReadValue().y;
            }

            PointerBegan = PointerHeld = PointerEnded = false;
            if (samples.Count > 0)
            {
                var s0 = samples[0];
                PointerPosition = new Vector2(s0.x, s0.y);
                PointerBegan = s0.began; PointerEnded = s0.ended; PointerHeld = !s0.ended;
            }

            recognizer.Process(Time.unscaledTime, samples);
            Tap = recognizer.Tapped;
            TapPosition = new Vector2(recognizer.TapX, recognizer.TapY);
            Drag = new Vector2(recognizer.DragDx, recognizer.DragDy);
            Pinch = recognizer.PinchRatio * Mathf.Exp(wheel * 0.0012f);
        }
    }
}
