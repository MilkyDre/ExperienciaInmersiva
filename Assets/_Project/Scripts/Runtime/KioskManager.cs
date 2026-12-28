using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace CentroInnovacion
{
    /// <summary>
    /// Modo kiosco: pantalla completa, 60 fps, cursor oculto y detección de uso (toque, mouse o teclado).
    /// El regreso al modo atracción tras 60 s sin uso lo decide TourFlow (settings.idleSeconds).
    /// </summary>
    public class KioskManager : MonoBehaviour
    {
        public TourController tour;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            EnhancedTouchSupport.Enable();
            if (!Application.isEditor)
            {
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;   // sin barra de título
                Cursor.visible = false;
            }
        }

        void Update()
        {
            if (tour != null && AnyActivity()) tour.NotifyActivity();
        }

        static bool AnyActivity()
        {
            if (Touch.activeTouches.Count > 0) return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.delta.ReadValue().sqrMagnitude > 0f || mouse.scroll.ReadValue().sqrMagnitude > 0f)) return true;
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.anyKey.isPressed;
        }
    }
}
