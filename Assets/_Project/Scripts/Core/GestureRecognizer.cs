using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    public struct TouchSample
    {
        public int id;
        public float x, y;        // píxeles de pantalla
        public bool began, ended;
        public TouchSample(int id, float x, float y, bool began, bool ended)
        {
            this.id = id; this.x = x; this.y = y; this.began = began; this.ended = ended;
        }
    }

    /// <summary>
    /// Convierte toques en gestos: toque corto (Tapped), arrastre de un dedo (DragDx/Dy) y pellizco (PinchRatio).
    /// Un dedo que participó de un pellizco no vuelve a producir toques ni arrastres hasta levantarse.
    /// Sin dependencias de Unity: se prueba con .NET.
    /// </summary>
    public class GestureRecognizer
    {
        public float TapMaxSeconds = 0.35f;
        public float SlopPixels = 36f;

        public bool Tapped;
        public float TapX, TapY;
        public float DragDx, DragDy;
        public float PinchRatio = 1f;   // > 1: los dedos se separan (acercar)
        public bool Dragging, Pinching;

        class Track
        {
            public float sx, sy, x, y, px, py, start;
            public bool moved, multi;
        }

        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();
        float prevDist;

        public void Process(float time, IList<TouchSample> touches)
        {
            Tapped = false; DragDx = DragDy = 0; PinchRatio = 1f; Dragging = false; Pinching = false;

            foreach (var t in touches)
            {
                Track tr;
                if (t.began || !tracks.TryGetValue(t.id, out tr))
                    tracks[t.id] = new Track { sx = t.x, sy = t.y, x = t.x, y = t.y, px = t.x, py = t.y, start = time };
                else { tr.px = tr.x; tr.py = tr.y; tr.x = t.x; tr.y = t.y; }
            }
            var endedIds = new HashSet<int>(touches.Where(t => t.ended).Select(t => t.id));

            if (tracks.Count >= 2)
            {
                foreach (var tr in tracks.Values) tr.multi = true;
                var two = tracks.OrderBy(kv => kv.Key).Take(2).Select(kv => kv.Value).ToList();
                bool live = !endedIds.Contains(tracks.OrderBy(kv => kv.Key).First().Key) &&
                            !endedIds.Contains(tracks.OrderBy(kv => kv.Key).Skip(1).First().Key);
                float dx = two[0].x - two[1].x, dy = two[0].y - two[1].y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (live && prevDist > 1f) PinchRatio = dist / prevDist;
                prevDist = live ? dist : 0f;
                Pinching = live;
            }
            else prevDist = 0f;

            foreach (var kv in tracks)
            {
                var tr = kv.Value;
                if (tr.multi) continue;
                if (!tr.moved)
                {
                    float mx = tr.x - tr.sx, my = tr.y - tr.sy;
                    if (mx * mx + my * my > SlopPixels * SlopPixels) { tr.moved = true; Dragging = true; }
                }
                else { Dragging = true; DragDx += tr.x - tr.px; DragDy += tr.y - tr.py; }
            }

            foreach (int id in endedIds)
            {
                Track tr;
                if (!tracks.TryGetValue(id, out tr)) continue;
                if (!tr.multi && !tr.moved && time - tr.start <= TapMaxSeconds) { Tapped = true; TapX = tr.x; TapY = tr.y; }
                tracks.Remove(id);
            }
            if (tracks.Count < 2) prevDist = 0f;
        }
    }
}
