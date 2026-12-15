using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Raíz de los datos: salas, puertas, orden del recorrido y pilares.</summary>
    [CreateAssetMenu(menuName = "Centro Innovación/Recorrido (RouteData)", fileName = "Route")]
    public class RouteData : ScriptableObject
    {
        [TextArea(2, 6)] public string notes;
        public ShellDto shell = new ShellDto();
        public List<RoomData> rooms = new List<RoomData>();
        public List<DoorData> doors = new List<DoorData>();
        public List<WindowDto> windows = new List<WindowDto>();   // ventanales (vidrio sobre antepecho)
        public List<int> route = new List<int>();
        public List<PointDto> pillars = new List<PointDto>();
        public float pillarSize = 0.35f;
        [TextArea(2, 6)] public string pillarSource;

        public LayoutDto ToLayoutDto()
        {
            var d = new LayoutDto
            {
                notes = notes,
                shell = shell,
                route = new List<int>(route),
                pillars = new List<PointDto>(pillars),
                pillarSize = pillarSize,
                pillarSource = pillarSource
            };
            foreach (var r in rooms) if (r != null) d.rooms.Add(r.data);
            foreach (var p in doors) if (p != null) d.doors.Add(p.data);
            if (windows != null) d.windows.AddRange(windows);
            return d;
        }

        public RoomData FindRoom(int id)
        {
            return rooms.Find(r => r != null && r.data.id == id);
        }
    }
}
