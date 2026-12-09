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
        public event Action StartGuidedClicked, NextClicked, PreviousClicked, ExitClicked;
        public event Action<bool> ReduceMotionChanged;

        UIDocument doc;
        VisualElement attract, banner, fade;
        Label bannerText;
        RoomInfoPanel panel;
        Button motionButton;
        bool reduceMotion;

        public void Build()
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
            root.AddToClassList("tour-root");
            root.pickingMode = PickingMode.Ignore;

            // Nombre de la sala (modo atracción).
            banner = new VisualElement(); banner.AddToClassList("banner"); banner.pickingMode = PickingMode.Ignore;
            bannerText = new Label(); bannerText.AddToClassList("banner-text"); bannerText.pickingMode = PickingMode.Ignore;
            banner.Add(bannerText); root.Add(banner);

            // Pantalla de inicio (modo atracción).
            attract = new VisualElement(); attract.AddToClassList("attract"); attract.pickingMode = PickingMode.Ignore;
            var top = new VisualElement(); top.AddToClassList("attract-top"); top.pickingMode = PickingMode.Ignore;
            var title = new Label("Centro de Innovación Coquimbo"); title.AddToClassList("attract-title");
            var sub = new Label("Recorre el centro antes de que exista"); sub.AddToClassList("attract-sub");
            top.Add(title); top.Add(sub); attract.Add(top);
            var bottom = new VisualElement(); bottom.AddToClassList("attract-bottom"); bottom.pickingMode = PickingMode.Ignore;
            var hint = new Label("Toca el botón para empezar"); hint.AddToClassList("attract-hint"); hint.pickingMode = PickingMode.Ignore;
            var start = new Button(() => StartGuidedClicked?.Invoke()) { text = "Comenzar recorrido" };
            start.AddToClassList("btn"); start.AddToClassList("btn-big");
            bottom.Add(hint); bottom.Add(start); attract.Add(bottom);
            root.Add(attract);

            // Ficha de sala (recorrido guiado).
            panel = new RoomInfoPanel();
            panel.Previous.clicked += () => PreviousClicked?.Invoke();
            panel.Next.clicked += () => NextClicked?.Invoke();
            panel.Exit.clicked += () => ExitClicked?.Invoke();
            panel.style.display = DisplayStyle.None;
            root.Add(panel);

            // Accesibilidad.
            var access = new VisualElement(); access.AddToClassList("access"); access.pickingMode = PickingMode.Ignore;
            motionButton = new Button(ToggleMotion);
            motionButton.AddToClassList("btn"); motionButton.AddToClassList("btn-small");
            RefreshMotionLabel();
            access.Add(motionButton); root.Add(access);

            // Fundido a negro (siempre encima de todo).
            fade = new VisualElement(); fade.AddToClassList("fade"); fade.pickingMode = PickingMode.Ignore;
            root.Add(fade);

            ShowBanner(null);
        }

        public void ShowAttract(bool visible)
        {
            attract.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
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

        public void SetFade(float alpha) { fade.style.opacity = alpha; }

        void ToggleMotion()
        {
            reduceMotion = !reduceMotion;
            RefreshMotionLabel();
            ReduceMotionChanged?.Invoke(reduceMotion);
        }

        void RefreshMotionLabel()
        {
            motionButton.text = "Reducir movimiento: " + (reduceMotion ? "sí" : "no");
        }
    }
}
