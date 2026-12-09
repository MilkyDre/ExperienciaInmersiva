using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Une la máquina de estados (TourFlow), la cámara (TourCameraRig) y la interfaz (TourUI).
    /// Lee los datos desde layout.json y room_info.json (TextAsset enlazados por TourSceneBuilder).
    /// </summary>
    public class TourController : MonoBehaviour
    {
        public TextAsset layoutJson;
        public TextAsset roomInfoJson;
        public TourSettings settings = new TourSettings();
        public TourCameraRig rig;
        public TourUI ui;

        TourFlow flow;
        TourPath path;
        LayoutDto layout;
        RoomInfoFile info;
        readonly Dictionary<int, string> names = new Dictionary<int, string>();
        int shownStop = -1;

        public TourFlow Flow { get { return flow; } }
        public TourPath Path { get { return path; } }

        void Start()
        {
            layout = JsonUtility.FromJson<LayoutDto>(layoutJson.text);
            info = JsonUtility.FromJson<RoomInfoFile>(roomInfoJson.text);
            foreach (var r in layout.rooms) names[r.id] = r.name;

            path = TourPlanner.Build(layout);
            foreach (var i in TourValidator.Validate(layout, path, info))
                if (i.Severity == Severity.Error) Debug.LogError("[Recorrido] " + i);

            flow = new TourFlow(path, settings);
            rig.Setup(path);
            ui.Build();
            ui.StartGuidedClicked += () => { flow.UserActivity(); flow.StartGuided(); };
            ui.NextClicked += () => { flow.UserActivity(); flow.Next(); };
            ui.PreviousClicked += () => { flow.UserActivity(); flow.Previous(); };
            ui.ExitClicked += () => { flow.UserActivity(); flow.ExitToAttract(); };
            ui.ReduceMotionChanged += on => { flow.UserActivity(); flow.ReduceMotion = on; };
        }

        void Update()
        {
            if (flow == null) return;
            flow.Tick(Time.deltaTime);
            rig.Apply(flow);
            ui.SetFade(flow.FadeAlpha);

            bool attract = flow.Mode == TourMode.Attract;
            ui.ShowAttract(attract);
            ui.ShowBanner(attract && flow.AtStop ? RoomName(flow.CurrentRoomId) : null);

            if (attract) { if (shownStop != -1) { ui.HideInfo(); shownStop = -1; } return; }

            // Guiado: el contenido de la ficha cambia al llegar a cada sala.
            if (flow.InfoVisible && flow.StopIndex != shownStop)
            {
                var stop = path.stops[flow.StopIndex];
                var f = info.Find(stop.roomId);
                if (f != null)
                {
                    ui.ShowInfo(f, flow.StopIndex, flow.StopCount, flow.IsLastStop, flow.StopIndex > 0);
                    shownStop = flow.StopIndex;
                }
            }
        }

        /// <summary>Cualquier toque, clic o tecla reinicia el contador de inactividad (lo llama KioskManager).</summary>
        public void NotifyActivity()
        {
            if (flow != null) flow.UserActivity();
        }

        string RoomName(int id)
        {
            string n;
            return names.TryGetValue(id, out n) ? n : "";
        }
    }
}
