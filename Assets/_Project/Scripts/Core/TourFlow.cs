using System;

namespace CentroInnovacion.Core
{
    public enum TourMode { Attract, Guided }

    [Serializable]
    public class TourSettings
    {
        public float flySpeed = 1.6f;      // m/s en modo atracción
        public float guidedSpeed = 3.2f;   // m/s al pasar de sala con Siguiente/Anterior
        public float dwellSeconds = 5f;    // detención en cada sala (modo atracción)
        public float fadeSeconds = 0.6f;   // fundido a negro (ida o vuelta)
        public float idleSeconds = 60f;    // sin uso -> modo atracción
        public float endPauseSeconds = 1.5f;
    }

    /// <summary>
    /// Máquina de estados del recorrido: modo atracción en bucle y recorrido guiado con Siguiente/Anterior.
    /// No depende de Unity: la cámara solo lee Distance, FadeAlpha y Direction.
    /// </summary>
    public class TourFlow
    {
        enum Phase { Traveling, Dwelling, FadeOut, FadeIn, Pause }
        enum After { Dwell, Advance, Pause }

        readonly TourPath path;
        readonly TourSettings s;
        Phase phase;
        float timer, idle;
        float target; int targetStop; After targetAfter;
        float pendingDistance; int pendingStop; After pendingAfter;
        int cursor = -1;

        public TourMode Mode { get; private set; }
        public float Distance { get; private set; }
        public int StopIndex { get; private set; }        // parada actual o de destino; -1 = ninguna
        public float FadeAlpha { get; private set; }       // 0 = imagen, 1 = negro
        public int Direction { get; private set; }         // +1 avanza, -1 retrocede
        public bool ReduceMotion { get; set; }
        public int StopCount { get { return path.stops.Count; } }

        public bool AtStop { get { return phase == Phase.Dwelling && StopIndex >= 0; } }
        public bool Fading { get { return phase == Phase.FadeOut || phase == Phase.FadeIn; } }
        public bool Moving { get { return phase == Phase.Traveling; } }
        public bool InfoVisible { get { return Mode == TourMode.Guided && AtStop; } }
        public bool IsLastStop { get { return StopIndex == StopCount - 1; } }
        public float IdleSeconds { get { return idle; } }
        public int CurrentRoomId { get { return AtStop ? path.stops[StopIndex].roomId : -1; } }

        public TourFlow(TourPath path, TourSettings settings)
        {
            this.path = path; s = settings ?? new TourSettings();
            Mode = TourMode.Attract; StopIndex = -1; Direction = 1;
            phase = Phase.Pause; timer = s.endPauseSeconds; // arranca de inmediato
        }

        // ---- Comandos ------------------------------------------------------------------

        public void UserActivity() { idle = 0; }

        public void StartGuided()
        {
            Mode = TourMode.Guided; idle = 0;
            FadeJump(path.stops[0].distance, 0, After.Dwell);
        }

        public void Next()
        {
            if (Mode != TourMode.Guided || Fading || StopIndex < 0) return;
            idle = 0;
            if (StopIndex >= StopCount - 1) { ExitToAttract(); return; }
            MoveTo(path.stops[StopIndex + 1].distance, StopIndex + 1, After.Dwell);
        }

        public void Previous()
        {
            if (Mode != TourMode.Guided || Fading || StopIndex <= 0) return;
            idle = 0;
            MoveTo(path.stops[StopIndex - 1].distance, StopIndex - 1, After.Dwell);
        }

        public void ExitToAttract()
        {
            Mode = TourMode.Attract; idle = 0; cursor = -1;
            FadeJump(0f, -1, After.Advance);
        }

        // ---- Avance del tiempo -----------------------------------------------------------

        public void Tick(float dt)
        {
            idle += dt;
            if (Mode == TourMode.Guided && idle >= s.idleSeconds) ExitToAttract();

            switch (phase)
            {
                case Phase.Traveling:
                {
                    float speed = Mode == TourMode.Guided ? s.guidedSpeed : s.flySpeed;
                    float step = speed * dt, diff = target - Distance;
                    Direction = diff >= 0 ? 1 : -1;
                    if (Math.Abs(diff) <= step) { Distance = target; StopIndex = targetStop; Finish(targetAfter); }
                    else Distance += Direction * step;
                    break;
                }
                case Phase.Dwelling:
                    timer += dt;
                    if (Mode == TourMode.Attract && timer >= s.dwellSeconds) AdvanceAttract();
                    break;
                case Phase.Pause:
                    timer += dt;
                    if (timer >= s.endPauseSeconds) AdvanceAttract();
                    break;
                case Phase.FadeOut:
                    FadeAlpha = Math.Min(1f, FadeAlpha + dt / Math.Max(0.01f, s.fadeSeconds));
                    if (FadeAlpha >= 1f)
                    {
                        Direction = pendingDistance >= Distance ? 1 : -1;
                        Distance = pendingDistance; StopIndex = pendingStop;
                        phase = Phase.FadeIn;
                    }
                    break;
                case Phase.FadeIn:
                    FadeAlpha = Math.Max(0f, FadeAlpha - dt / Math.Max(0.01f, s.fadeSeconds));
                    if (FadeAlpha <= 0f) Finish(pendingAfter);
                    break;
            }
        }

        // ---- Internos ---------------------------------------------------------------------

        void AdvanceAttract()
        {
            cursor++;
            if (cursor < StopCount) MoveTo(path.stops[cursor].distance, cursor, After.Dwell);
            else if (cursor == StopCount) MoveTo(path.Length, -1, After.Pause);   // últimos metros hacia la salida
            else { cursor = -1; FadeJump(0f, -1, After.Advance); }                // vuelve a empezar
        }

        void MoveTo(float distance, int stop, After after)
        {
            if (ReduceMotion) { FadeJump(distance, stop, after); return; }
            phase = Phase.Traveling; target = distance; targetStop = stop; targetAfter = after;
            StopIndex = stop;
        }

        void FadeJump(float distance, int stop, After after)
        {
            phase = Phase.FadeOut; pendingDistance = distance; pendingStop = stop; pendingAfter = after;
        }

        void Finish(After after)
        {
            timer = 0;
            switch (after)
            {
                case After.Dwell: phase = Phase.Dwelling; break;
                case After.Pause: phase = Phase.Pause; break;
                default: AdvanceAttract(); break;
            }
        }
    }
}
