using System;
using System.Linq;

namespace CentroInnovacion.Core
{
    /// <summary>Transformación planta (metros) a píxeles del minimapa. Norte arriba, Aldunate a la izquierda.</summary>
    public class MiniMapView
    {
        public float Scale, OffsetX, OffsetY, WidthPx, HeightPx;

        public static MiniMapView Fit(float planX, float planZ, float widthPx, float heightPx, float marginPx)
        {
            float s = Math.Min((widthPx - 2 * marginPx) / planX, (heightPx - 2 * marginPx) / planZ);
            return new MiniMapView
            {
                Scale = s, WidthPx = widthPx, HeightPx = heightPx,
                OffsetX = (widthPx - planX * s) / 2f, OffsetY = (heightPx - planZ * s) / 2f
            };
        }

        public float PxX(float x) { return OffsetX + x * Scale; }
        public float PxY(float z) { return OffsetY + z * Scale; }
        public float PlanX(float px) { return (px - OffsetX) / Scale; }
        public float PlanZ(float py) { return (py - OffsetY) / Scale; }

        /// <summary>Índice de parada de la sala tocada, o -1 si cae fuera de las salas del recorrido.</summary>
        public int StopAt(LayoutDto d, TourPath path, float px, float py, int floor = 0)
        {
            return RoomLocator.StopIndexAt(d, path, PlanX(px), PlanZ(py), floor);
        }
    }

    public static class RoomLocator
    {
        /// <summary>Sala que contiene el punto; si hay varias (hall compartido), la de menor superficie. floor = 0: no distingue pisos.</summary>
        public static RoomDto RoomAt(LayoutDto d, float x, float z, int floor = 0)
        {
            RoomDto best = null; float bestArea = float.MaxValue;
            foreach (var r in d.rooms)
            {
                if (floor != 0 && r.floor != 0 && r.floor != floor) continue;
                foreach (var q in r.rects)
                    if (x >= q.x0 && x <= q.x1 && z >= q.z0 && z <= q.z1 && q.Area < bestArea) { best = r; bestArea = q.Area; }
            }
            return best;
        }

        public static int StopIndexAt(LayoutDto d, TourPath path, float x, float z, int floor = 0)
        {
            var r = RoomAt(d, x, z, floor);
            if (r == null || r.kind != RoomKind.Route) return -1;
            return path.stops.FindIndex(s => s.roomId == r.id);
        }
    }
}
