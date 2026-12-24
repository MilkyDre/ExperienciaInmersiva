using System;
using CentroInnovacion.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CentroInnovacion
{
    /// <summary>
    /// Interfaz táctil del recorrido (UI Toolkit, creada por código para no depender de assets enlazados).
    /// Panel con referencia 4K: botones de 120 px o más y texto de 32 px o más.
    /// </summary>
    public class TourUI : MonoBehaviour
    {
        public event Action StartGuidedClicked, ExploreClicked, NextClicked, PreviousClicked, ExitClicked;
        public event Action<bool> ReduceMotionChanged, CalmChanged;
        public event Action<int> MiniMapStopTapped;
        public event Action HelmGrabbed, HelmReleased;
        public event Action<float> HelmDragged;

        UIDocument doc;
        VisualElement attract, banner, fade, free;
        Label bannerText, freeRoom;
        MiniMap miniMap;
        RoomInfoPanel panel;
        Button motionButton, calmButton, mapToggle;
        bool mapMinimized;
        VisualElement floorRow;
        readonly System.Collections.Generic.List<Button> floorButtons = new System.Collections.Generic.List<Button>();
        VisualElement cursorRing;
        Vector2 lastMouse;
        float lastMouseMove = -100f;

        /// <summary>Segundos sin mover el mouse tras los que se oculta el círculo (en pantalla táctil no aparece).</summary>
        public float cursorHideSeconds = 10f;
        bool reduceMotion, calmOn;
        VisualElement helm;
        Label toast;
        IVisualElementScheduledItem toastTimer;
        HelmWheel helmWheel;

        public const string FuenteUIResource = "FuenteUI";

        public void Build(LayoutDto layout, TourPath path)
        {
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(3840, 2160);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.themeStyleSheet = Resources.Load<ThemeStyleSheet>("TourTheme");
            ps.sortingOrder = 10;

            var go = new GameObject("TourUIDocument");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            go.SetActive(true);

            var root = doc.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("TourUI"));
            // Atlas fijo (FuentesBuilder): la UI no comparte el atlas dinámico de las pantallas 3D, que se rehace y borraba letras.
            var fuente = Resources.Load<UnityEngine.TextCore.Text.FontAsset>(FuenteUIResource);
            if (fuente != null) root.style.unityFontDefinition = FontDefinition.FromSDFFont(fuente);
            else Debug.LogWarning("[Centro Innovación] Falta Resources/" + FuenteUIResource + ": la UI usa la fuente dinámica.");
            root.AddToClassList("tour-root");
            root.pickingMode = PickingMode.Ignore;

            // Nombre de la sala (modo atracción).
            banner = new VisualElement(); banner.AddToClassList("banner"); banner.pickingMode = PickingMode.Ignore;
            bannerText = new Label(); bannerText.AddToClassList("banner-text"); bannerText.pickingMode = PickingMode.Ignore;
            banner.Add(bannerText); root.Add(banner);

            // Pantalla de inicio (modo atracción).
            attract = new VisualElement(); attract.AddToClassList("attract"); attract.pickingMode = PickingMode.Ignore;
            var top = new VisualElement(); top.AddToClassList("attract-top"); top.pickingMode = PickingMode.Ignore;
            var title = new Label("Centro de Innovación"); title.AddToClassList("attract-title");
            var sub = new Label("Espacio municipal y gratuito de tecnología para jóvenes de 12 a 25 años · Recorre el centro antes de que exista"); sub.AddToClassList("attract-sub");
            top.Add(title); top.Add(sub); attract.Add(top);
            var bottom = new VisualElement(); bottom.AddToClassList("attract-bottom"); bottom.pickingMode = PickingMode.Ignore;
            var hint = new Label("Elige cómo quieres recorrer el centro"); hint.AddToClassList("attract-hint"); hint.pickingMode = PickingMode.Ignore;
            var buttons = new VisualElement(); buttons.AddToClassList("attract-buttons"); buttons.pickingMode = PickingMode.Ignore;
            var start = new Button(() => StartGuidedClicked?.Invoke()) { text = "Comenzar recorrido" };
            start.AddToClassList("btn"); start.AddToClassList("btn-big");
            var explore = new Button(() => ExploreClicked?.Invoke()) { text = "Explorar libremente" };
            explore.AddToClassList("btn"); explore.AddToClassList("btn-big"); explore.AddToClassList("btn-big-alt");
            buttons.Add(start); buttons.Add(explore);
            bottom.Add(hint); bottom.Add(buttons); attract.Add(bottom);
            root.Add(attract);

            // Ficha de sala (recorrido guiado).
            panel = new RoomInfoPanel();
            panel.Previous.clicked += () => PreviousClicked?.Invoke();
            panel.Next.clicked += () => NextClicked?.Invoke();
            panel.Exit.clicked += () => ExitClicked?.Invoke();
            panel.style.display = DisplayStyle.None;
            root.Add(panel);

            // Exploración libre: ayuda, salida y minimapa.
            free = new VisualElement(); free.AddToClassList("free"); free.pickingMode = PickingMode.Ignore;
            var freeHint = new Label("Toca el piso para caminar · Arrastra para mirar · Pellizca para acercar");
            freeHint.AddToClassList("free-hint"); freeHint.pickingMode = PickingMode.Ignore;
            var freeExit = new Button(() => ExitClicked?.Invoke()) { text = "Volver al inicio" };
            freeExit.AddToClassList("btn"); freeExit.AddToClassList("btn-secondary"); freeExit.AddToClassList("free-exit");
            var freeBottom = new VisualElement(); freeBottom.AddToClassList("free-bottom"); freeBottom.pickingMode = PickingMode.Ignore;
            var card = new VisualElement(); card.AddToClassList("minimap-card");
            var cardHeader = new VisualElement(); cardHeader.AddToClassList("minimap-header");
            freeRoom = new Label("Toca una sala del plano para ir hasta ahí"); freeRoom.AddToClassList("minimap-room");
            mapToggle = new Button(() => SetMapMinimized(!mapMinimized));
            mapToggle.AddToClassList("btn"); mapToggle.AddToClassList("btn-small"); mapToggle.AddToClassList("btn-toggle");
            cardHeader.Add(freeRoom); cardHeader.Add(mapToggle);
            miniMap = new MiniMap(layout, path, 1300f, 363f);   // esquina inferior derecha
            miniMap.StopTapped += i => MiniMapStopTapped?.Invoke(i);
            card.Add(cardHeader);
            // Centro de varios pisos: un botón por piso; el mapa sigue al visitante y se puede hojear el otro piso para saltar a él.
            if (layout.MultiFloor)
            {
                floorRow = new VisualElement(); floorRow.AddToClassList("minimap-floors");
                foreach (var f in layout.floors)
                {
                    int id = f.id;
                    var b = new Button(() => { miniMap.ShowFloor(id); RefreshFloorButtons(); }) { text = f.name, userData = id };
                    b.AddToClassList("btn"); b.AddToClassList("btn-small"); b.AddToClassList("btn-floor");
                    floorButtons.Add(b); floorRow.Add(b);
                }
                card.Add(floorRow);
            }
            card.Add(miniMap); freeBottom.Add(card);
            SetMapMinimized(false);
            free.Add(freeHint); free.Add(freeExit); free.Add(freeBottom);
            free.style.display = DisplayStyle.None;
            root.Add(free);

            // Timón táctil (sala del barco): rueda grande para arrastrar con un dedo.
            helm = new VisualElement(); helm.AddToClassList("helm"); helm.pickingMode = PickingMode.Position;
            var helmCaption = new Label("Toma el timón y gira"); helmCaption.AddToClassList("helm-caption"); helmCaption.pickingMode = PickingMode.Ignore;
            helmWheel = new HelmWheel(620f);
            helmWheel.Grabbed += () => HelmGrabbed?.Invoke();
            helmWheel.Released += () => HelmReleased?.Invoke();
            helmWheel.Dragged += d => HelmDragged?.Invoke(d);
            helm.Add(helmCaption); helm.Add(helmWheel);
            helm.style.display = DisplayStyle.None;
            root.Add(helm);

            // Aviso breve (pista al entrar a una sala inmersiva).
            toast = new Label(); toast.AddToClassList("toast"); toast.pickingMode = PickingMode.Ignore;
            toast.style.display = DisplayStyle.None;
            root.Add(toast);

            // Accesibilidad.
            var access = new VisualElement(); access.AddToClassList("access"); access.pickingMode = PickingMode.Ignore;
            motionButton = new Button(ToggleMotion);
            motionButton.AddToClassList("btn"); motionButton.AddToClassList("btn-small");
            RefreshMotionLabel();
            calmButton = new Button(ToggleCalm);
            calmButton.AddToClassList("btn"); calmButton.AddToClassList("btn-small"); calmButton.AddToClassList("btn-calm");
            RefreshCalmLabel();
            access.Add(calmButton); access.Add(motionButton); root.Add(access);

            // Fundido a negro (siempre encima de todo).
            fade = new VisualElement(); fade.AddToClassList("fade"); fade.pickingMode = PickingMode.Ignore;
            root.Add(fade);

            // Círculo que sigue al mouse (encima del fundido): en un PC la flecha se pierde en la escena.
            cursorRing = new VisualElement(); cursorRing.AddToClassList("cursor-ring"); cursorRing.pickingMode = PickingMode.Ignore;
            var dot = new VisualElement(); dot.AddToClassList("cursor-ring-dot"); dot.pickingMode = PickingMode.Ignore;
            cursorRing.Add(dot);
            cursorRing.style.display = DisplayStyle.None;
            root.Add(cursorRing);

            ShowBanner(null);
        }

        void Update()
        {
            if (cursorRing == null || doc == null) return;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var panel = doc.rootVisualElement.panel;
            bool touching = UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.isPressed;
            if (mouse == null || panel == null || touching) { cursorRing.style.display = DisplayStyle.None; lastMouseMove = -100f; return; }

            Vector2 mp = mouse.position.ReadValue();
            bool pressed = mouse.leftButton.isPressed;
            if ((mp - lastMouse).sqrMagnitude > 1f || pressed) lastMouseMove = Time.unscaledTime;
            lastMouse = mp;
            bool inside = mp.x >= 0 && mp.y >= 0 && mp.x <= Screen.width && mp.y <= Screen.height;
            bool show = inside && Time.unscaledTime - lastMouseMove < cursorHideSeconds;
            cursorRing.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;

            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(mp.x, Screen.height - mp.y));
            cursorRing.style.left = p.x; cursorRing.style.top = p.y;
            cursorRing.EnableInClassList("cursor-ring-press", pressed);
            cursorRing.EnableInClassList("cursor-ring-ui", IsOverUI(mp));   // blanco sobre botones, ámbar sobre la escena
        }

        public void ShowAttract(bool visible)
        {
            attract.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            // Cada visitante parte con la ficha y el mapa abiertos.
            if (visible) { panel.Minimized = false; SetMapMinimized(false); }
        }

        /// <summary>Mapa reducido a una pastilla con la sala actual y el botón para abrirlo de nuevo.</summary>
        void SetMapMinimized(bool value)
        {
            mapMinimized = value;
            miniMap.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
            if (floorRow != null) floorRow.style.display = miniMap.style.display;
            mapToggle.text = value ? "Ver mapa" : "Ocultar mapa";
        }

        /// <summary>Rueda del timón: a la izquierda de la ficha (recorrido guiado) o abajo a la derecha (exploración libre).</summary>
        public void ShowHelm(bool visible, bool rightSide, float wheelAngle)
        {
            helm.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            helm.EnableInClassList("helm-right", rightSide);
            helm.EnableInClassList("helm-left", !rightSide);
            helmWheel.SetAngle(wheelAngle);
        }

        public void ShowFree(bool visible)
        {
            free.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void RefreshFloorButtons()
        {
            foreach (var b in floorButtons) b.EnableInClassList("btn-active", (int)b.userData == miniMap.Floor);
        }

        public void SetFreeState(float planX, float planZ, float yawDegrees, int roomId, string roomName, int floor = 0)
        {
            miniMap.SetPlayer(planX, planZ, yawDegrees, roomId, floor);
            RefreshFloorButtons();
            freeRoom.text = string.IsNullOrEmpty(roomName) ? "Toca una sala del plano para ir hasta ahí" : "Estás en: " + roomName;
        }

        /// <summary>true si la posición de pantalla (origen abajo a la izquierda) está sobre un botón o el minimapa.</summary>
        public bool IsOverUI(Vector2 screenPos)
        {
            var panel = doc.rootVisualElement.panel;
            if (panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPos.x, Screen.height - screenPos.y));
            var e = panel.Pick(p);
            return e != null && e != panel.visualTree && e != doc.rootVisualElement && e.pickingMode == PickingMode.Position;
        }

        public void ShowBanner(string text)
        {
            bool has = !string.IsNullOrEmpty(text);
            banner.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
            if (has) bannerText.text = text;
        }

        public void ShowInfo(RoomInfoDto info, int index, int total, bool isLast, bool canPrevious)
        {
            panel.Show(info, index, total, isLast, canPrevious);
            panel.style.display = DisplayStyle.Flex;
        }

        public void HideInfo() { panel.style.display = DisplayStyle.None; }

        /// <summary>Muestra un aviso breve arriba al centro y lo oculta solo.</summary>
        public void ShowToast(string text, float seconds = 7f)
        {
            if (string.IsNullOrEmpty(text)) return;
            toast.text = text;
            toast.style.display = DisplayStyle.Flex;
            if (toastTimer != null) toastTimer.Pause();
            toastTimer = toast.schedule.Execute(() => toast.style.display = DisplayStyle.None);
            toastTimer.ExecuteLater((long)(seconds * 1000f));
        }

        public void HideToast() { if (toastTimer != null) toastTimer.Pause(); toast.style.display = DisplayStyle.None; }

        public void SetFade(float alpha) { fade.style.opacity = alpha; }

        void ToggleMotion()
        {
            reduceMotion = !reduceMotion;
            RefreshMotionLabel();
            ReduceMotionChanged?.Invoke(reduceMotion);
        }

        void ToggleCalm()
        {
            calmOn = !calmOn;
            RefreshCalmLabel();
            CalmChanged?.Invoke(calmOn);
        }

        /// <summary>Apaga el modo calma desde fuera (al volver al modo atracción) sin avisar a nadie.</summary>
        public void ResetCalm()
        {
            if (!calmOn) return;
            calmOn = false; RefreshCalmLabel();
        }

        void RefreshCalmLabel()
        {
            calmButton.text = "Modo calma: " + (calmOn ? "sí" : "no");
            calmButton.EnableInClassList("btn-active", calmOn);
        }

        void RefreshMotionLabel()
        {
            motionButton.text = "Reducir movimiento: " + (reduceMotion ? "sí" : "no");
        }
    }
}
