using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Une la máquina de estados (TourFlow), las cámaras (guiada y libre) y la interfaz (TourUI).
    /// Lee los datos desde layout.json y room_info.json (TextAsset enlazados por TourSceneBuilder).
    /// </summary>
    public class TourController : MonoBehaviour
    {
        public TextAsset layoutJson;
        public TextAsset roomInfoJson;
        public TourSettings settings = new TourSettings();
        public TourCameraRig rig;
        public FreeExploreController free;
        public TouchInputRouter input;
        public TourUI ui;
        public BarcoExperience barco;   // sala 4; opcional (si falta, el recorrido funciona igual)
        public PolishManager polish;                // modo calma, post-proceso y sonido (Hito 7); opcional
        public PeopleManager people;                // grupos de niños con guía (Hito 6); opcional
        public InteractionManager interactions;   // salas 5 a 8 (Hito 5); opcional

        TourFlow flow;
        TourPath path;
        LayoutDto layout;
        RoomInfoFile info;
        readonly Dictionary<int, string> names = new Dictionary<int, string>();
        int shownStop = -1;
        int freeRoomId = -1;
        bool userReduce, calmOn;
        TourMode lastMode = TourMode.Attract;

        public TourFlow Flow { get { return flow; } }
        public TourPath Path { get { return path; } }

        void Start()
        {
#if UNITY_EDITOR
            // EditorOnly se elimina del build, pero Unity lo sigue dibujando en Play.
            foreach (var guide in GameObject.FindGameObjectsWithTag("EditorOnly")) guide.SetActive(false);
#endif
            layout = JsonUtility.FromJson<LayoutDto>(layoutJson.text);
            info = JsonUtility.FromJson<RoomInfoFile>(roomInfoJson.text);
            foreach (var r in layout.rooms) names[r.id] = r.name;

            path = TourPlanner.Build(layout);
            foreach (var i in TourValidator.Validate(layout, path, info))
                if (i.Severity == Severity.Error) Debug.LogError("[Recorrido] " + i);

            flow = new TourFlow(path, settings);
            rig.Setup(path);
            free.Setup(rig.cam, path);
            ui.Build(layout, path);
            input.IsOverUi = ui.IsOverUI;

            flow.Blackout += OnBlackout;
            ui.StartGuidedClicked += () => { flow.UserActivity(); flow.StartGuided(); };
            ui.ExploreClicked += () => { flow.UserActivity(); flow.StartFree(); };
            ui.NextClicked += () => { flow.UserActivity(); flow.Next(); };
            ui.PreviousClicked += () => { flow.UserActivity(); flow.Previous(); };
            ui.ExitClicked += () => { flow.UserActivity(); flow.ExitToAttract(); };
            ui.MiniMapStopTapped += stop => { flow.UserActivity(); flow.TeleportFree(stop); };
            ui.ReduceMotionChanged += on => { flow.UserActivity(); userReduce = on; flow.ReduceMotion = userReduce || calmOn; };
            ui.CalmChanged += on =>
            {
                flow.UserActivity(); calmOn = on;
                if (polish != null) polish.SetCalm(on);
                flow.ReduceMotion = userReduce || calmOn;   // calma incluye menos movimiento de cámara (fundidos en vez de vuelos)
            };

            if (polish != null) polish.Setup();
            if (people != null) people.Setup(layout, path, rig.cam);

            if (interactions != null)
            {
                interactions.Setup(rig.cam);
                interactions.Toast += t => ui.ShowToast(t);
                interactions.RoomLeft += ui.HideToast;
            }

            if (barco != null)
            {
                barco.Setup();
                ui.HelmGrabbed += () => { flow.UserActivity(); barco.Grab(); };
                ui.HelmReleased += () => barco.Release();
                ui.HelmDragged += d => { flow.UserActivity(); barco.Drag(d); };
            }
        }

        // Con la pantalla en negro: cambiar de cámara y colocar al visitante sin que se note.
        void OnBlackout(TourMode mode, int stop)
        {
            bool isFree = mode == TourMode.Free;
            rig.SetActive(!isFree);
            free.SetActive(isFree);
            if (isFree && stop >= 0) free.PlaceAtStop(stop);
            ui.HideInfo();
            shownStop = -1;
        }

        void Update()
        {
            if (flow == null) return;
            flow.Tick(Time.deltaTime);
            ui.SetFade(flow.FadeAlpha);

            switch (flow.Mode)
            {
                case TourMode.Free: UpdateFree(); break;
                case TourMode.Attract: UpdateAttract(); break;
                default: UpdateGuided(); break;
            }
            if (flow.Mode != TourMode.Free) RunInteractions(-1);
            if (people != null) people.Tick(Time.deltaTime, flow.ReduceMotion);
            UpdatePolish();
            UpdateBarco();
        }

        // Pulido: el modo calma se apaga al volver al modo atracción (el siguiente visitante empieza con lo normal);
        // el ambiente sonoro sigue la sala donde está la cámara.
        void UpdatePolish()
        {
            if (flow.Mode == TourMode.Attract && lastMode != TourMode.Attract && calmOn)
            {
                calmOn = false; ui.ResetCalm();
                if (polish != null) polish.SetCalm(false);
                flow.ReduceMotion = userReduce;
            }
            lastMode = flow.Mode;
            if (polish == null) return;
            Vector2 p = LayoutSpace.ToPlan(rig.cam.transform.position);
            var room = RoomLocator.RoomAt(layout, p.x, p.y, layout.FloorAt(rig.cam.transform.position.y - rig.eyeHeight));
            polish.Tick(Time.deltaTime, room != null ? room.id : -1);
        }

        // Salas inmersivas 5 a 8: en guiado, la sala activa es la de la parada; en libre, la sala donde está el visitante.
        void RunInteractions(int freeRoom)
        {
            if (interactions == null) return;
            bool free_ = flow.Mode == TourMode.Free;
            int room = free_ ? (free.Active ? freeRoom : -1) : (flow.AtStop ? flow.CurrentRoomId : -1);
            bool interactive = room >= 0 && flow.Mode != TourMode.Attract && !flow.Fading;
            interactions.Process(input, Time.deltaTime, flow.ReduceMotion, room, interactive);
            if (interactions.TapConsumed || interactions.LockLook) flow.UserActivity();
        }

        // Sala 4: la pantalla del barco siempre se anima; el timón táctil aparece solo cuando el visitante está en la sala
        // (guiado o libre) y no durante un fundido. En modo atracción el barco navega solo.
        void UpdateBarco()
        {
            if (barco == null) return;
            bool inBarco = flow.Mode == TourMode.Free
                ? free.Active && freeRoomId == BarcoPlanner.BarcoRoomId
                : flow.AtStop && flow.CurrentRoomId == BarcoPlanner.BarcoRoomId;
            bool interactive = inBarco && flow.Mode != TourMode.Attract && !flow.Fading;
            if (!interactive && barco.Held) barco.Release();

            barco.Tick(Time.deltaTime, flow.ReduceMotion, flow.Mode == TourMode.Attract);
            ui.ShowHelm(interactive, flow.Mode == TourMode.Free, barco.Wheel);
        }

        void UpdateAttract()
        {
            rig.Apply(flow);
            ui.ShowAttract(true);
            ui.ShowFree(false);
            ui.ShowBanner(flow.AtStop ? RoomName(flow.CurrentRoomId) : null);
            if (shownStop != -1) { ui.HideInfo(); shownStop = -1; }
        }

        void UpdateGuided()
        {
            rig.Apply(flow);
            ui.ShowAttract(false);
            ui.ShowFree(false);
            ui.ShowBanner(null);

            // El contenido de la ficha cambia al llegar a cada sala.
            if (flow.InfoVisible && flow.StopIndex != shownStop)
            {
                var f = info.Find(path.stops[flow.StopIndex].roomId);
                if (f != null)
                {
                    ui.ShowInfo(f, flow.StopIndex, flow.StopCount, flow.IsLastStop, flow.StopIndex > 0);
                    shownStop = flow.StopIndex;
                }
            }
        }

        void UpdateFree()
        {
            ui.ShowAttract(false);
            ui.ShowBanner(null);
            ui.ShowFree(true);
            if (!free.Active) return;

            Vector2 p = free.PlanPosition;
            int floor = layout.FloorAt(free.GroundY);
            var room = RoomLocator.RoomAt(layout, p.x, p.y, floor);
            freeRoomId = room != null ? room.id : -1;
            RunInteractions(freeRoomId);
            free.Tick(input, interactions != null && interactions.TapConsumed, interactions != null && interactions.LockLook);
            ui.SetFreeState(p.x, p.y, free.YawDegrees, room != null ? room.id : -1, room != null ? room.name : null, floor);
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
