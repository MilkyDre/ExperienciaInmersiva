using CentroInnovacion.Core;
using UnityEngine.UIElements;

namespace CentroInnovacion
{
    /// <summary>Ficha de la sala (UI Toolkit): qué se hace, tecnología, resguardos y navegación.</summary>
    public class RoomInfoPanel : VisualElement
    {
        public readonly Button Previous, Next, Exit;
        readonly Label step, title, que, tec, edad;
        readonly VisualElement fill, resguardos;

        public RoomInfoPanel()
        {
            AddToClassList("panel");
            step = Make<Label>("panel-step");
            title = Make<Label>("panel-title");
            var track = new VisualElement(); track.AddToClassList("progress-track");
            fill = new VisualElement(); fill.AddToClassList("progress-fill"); track.Add(fill);
            Add(step); Add(title); Add(track);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            Add(scroll);
            scroll.Add(Caption("Qué se hace")); que = Make<Label>("panel-body"); scroll.Add(que);
            scroll.Add(Caption("Tecnología")); tec = Make<Label>("panel-body"); scroll.Add(tec);
            scroll.Add(Caption("Resguardos para niñas y niños"));
            resguardos = new VisualElement(); scroll.Add(resguardos);
            edad = Make<Label>("panel-age"); scroll.Add(edad);

            var nav = new VisualElement(); nav.AddToClassList("panel-nav");
            Previous = new Button { text = "Anterior" }; Previous.AddToClassList("btn"); Previous.AddToClassList("btn-secondary");
            Next = new Button { text = "Siguiente" }; Next.AddToClassList("btn");
            nav.Add(Previous); nav.Add(Next); Add(nav);

            var exitRow = new VisualElement(); exitRow.AddToClassList("panel-exit");
            Exit = new Button { text = "Volver al inicio" }; Exit.AddToClassList("btn"); Exit.AddToClassList("btn-secondary");
            exitRow.Add(Exit); Add(exitRow);
        }

        public void Show(RoomInfoDto info, int index, int total, bool isLast, bool canPrevious)
        {
            step.text = "Sala " + (index + 1) + " de " + total;
            fill.style.width = Length.Percent(100f * (index + 1) / total);
            title.text = info.titulo;
            que.text = info.queSeHace;
            tec.text = info.tecnologia;
            resguardos.Clear();
            foreach (var r in info.resguardos)
            {
                var l = new Label("• " + r); l.AddToClassList("panel-item"); resguardos.Add(l);
            }
            edad.text = string.IsNullOrEmpty(info.edad) ? "" : "Para: " + info.edad;
            Next.text = isLast ? "Terminar" : "Siguiente";
            Previous.SetEnabled(canPrevious);
        }

        static T Make<T>(string cls) where T : VisualElement, new()
        {
            var e = new T(); e.AddToClassList(cls); return e;
        }

        static Label Caption(string text)
        {
            var l = new Label(text); l.AddToClassList("panel-caption"); return l;
        }
    }
}
