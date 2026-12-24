using System;
using System.Collections.Generic;

namespace CentroInnovacion.Core
{
    // Modelo de datos del centro. Son clases simples (sin UnityEngine) para que
    // JsonUtility las lea en el Editor y el validador se pueda probar fuera de Unity.
    //
    // Coordenadas en metros:
    //   X: 0 = fachada Aldunate  ->  49,8 = fachada Melgarejo
    //   Z: 0 = medianera norte   ->  13,8 = medianera sur

    [Serializable]
    public class RectDto
    {
        public float x0, x1, z0, z1;

        public RectDto() { }
        public RectDto(float x0, float x1, float z0, float z1)
        {
            this.x0 = x0; this.x1 = x1; this.z0 = z0; this.z1 = z1;
        }

        public float SizeX { get { return x1 - x0; } }
        public float SizeZ { get { return z1 - z0; } }
        public float CenterX { get { return (x0 + x1) * 0.5f; } }
        public float CenterZ { get { return (z0 + z1) * 0.5f; } }
        public float Area { get { return SizeX * SizeZ; } }
    }

    [Serializable]
    public class ZoneDto
    {
        public string name;
        public RectDto rect;
    }

    [Serializable]
    public class PointDto
    {
        public float x, z;
        public PointDto() { }
        public PointDto(float x, float z) { this.x = x; this.z = z; }
    }

    public static class RoomKind
    {
        public const string Route = "route";       // sala del recorrido (0..14)
        public const string Entry = "entry";       // núcleo de la escalera de entrada (Aldunate)
        public const string Exit = "exit";         // núcleo de salida (Melgarejo)
        public const string Service = "service";   // fuera del recorrido (colación, enfermería)
        public const string Existing = "existing"; // núcleos existentes sin uso
    }

    public static class Lighting
    {
        public const string Lit = "iluminada";
        public const string Semidark = "semioscura";
        public const string Dark = "oscura";
        public const string Natural = "natural";
        public const string Passage = "pasillo";
    }

    [Serializable]
    public class RoomDto
    {
        public int id;
        public string name;
        public string kind;
        public string lighting;
        public List<RectDto> rects = new List<RectDto>();
        public List<ZoneDto> zones = new List<ZoneDto>();
        // Ids de salas con las que este recinto puede compartir espacio (el hall).
        public List<int> hallOverlaps = new List<int>();
        public string note;
        // Punto de parada de la cámara en el recorrido (si no se indica, el centro del primer rectángulo).
        public bool hasAnchor;
        public float anchorX, anchorZ;
        // Hacia dónde mira la cámara guiada mientras se detiene en esta sala (si no se indica, sigue la trayectoria).
        public bool hasLook;
        public float lookX, lookZ;
        public float lookY;   // altura del punto de mira en metros sobre el piso de la sala; 0 = a la altura de los ojos
        public int floor;     // piso (ver LayoutDto.floors); 0 = centro de un solo piso

        public bool IsDark { get { return lighting == Lighting.Dark; } }
        public bool InRoute
        {
            get { return kind == RoomKind.Route || kind == RoomKind.Entry || kind == RoomKind.Exit; }
        }
    }

    [Serializable]
    public class DoorDto
    {
        public string id;
        public int a, b;
        // "X": muro a X constante (corre a lo largo de Z). "Z": muro a Z constante (corre a lo largo de X).
        public string axis;
        public float at;      // coordenada constante del muro
        public float center;  // centro de la abertura sobre el otro eje
        public float width;
        public bool emergency;
        public string note;
    }

    /// <summary>
    /// Ventanal fijo entre dos salas: el muro queda entero hasta el antepecho (sill) y sobre el dintel (head), y en medio hay
    /// vidrio. Para caminar y para la cámara sigue siendo muro (el antepecho ocupa toda la planta); solo deja ver de un lado al otro.
    /// </summary>
    [Serializable]
    public class WindowDto
    {
        public string id;
        public int a, b;
        public string axis;   // igual que en DoorDto
        public float at, center, width;
        public float sill = 0.9f, head = 2.4f;
        public string note;
    }

    [Serializable]
    public class ShellDto
    {
        public float lengthX = 49.8f;
        public float widthZ = 13.8f;
        public float wallThickness = 0.15f;
        public float clearHeight = 3.25f;   // PROVISORIO: 3,50 entre losas - 0,25 de losa; falta confirmar capiteles
        public float slabThickness = 0.25f;
        public float doorHeight = 2.1f;
    }

    /// <summary>Un piso del centro: y es la altura de su nivel principal en metros.</summary>
    [Serializable]
    public class FloorDto
    {
        public int id;
        public string name;
        public float y;
    }

    /// <summary>Punto de una trayectoria ya calculada (centros de varios pisos). stop: id de la sala si el punto es su parada, o -1.</summary>
    [Serializable]
    public class PathPointDto
    {
        public float x, z, y;
        public int floor;
        public int stop = -1;
        public int leg;          // tramo: entre tramos distintos no se puede caminar (otro piso o un muro sin puerta)
    }

    [Serializable]
    public class LayoutDto
    {
        public int version = 1;
        public string notes;
        public ShellDto shell = new ShellDto();
        public List<RoomDto> rooms = new List<RoomDto>();
        public List<DoorDto> doors = new List<DoorDto>();
        public List<WindowDto> windows = new List<WindowDto>();
        public List<int> route = new List<int>();
        public List<PointDto> pillars = new List<PointDto>();
        public float pillarSize = 0.35f;
        public string pillarSource;
        // Solo en centros de varios pisos: los niveles y la trayectoria calculada sobre el edificio.
        public List<FloorDto> floors = new List<FloorDto>();
        public List<PathPointDto> path = new List<PathPointDto>();

        public bool MultiFloor { get { return floors != null && floors.Count > 1; } }

        /// <summary>Piso que corresponde a una altura del mundo (los pies del visitante); 0 si el centro tiene un solo piso.</summary>
        public int FloorAt(float y)
        {
            if (!MultiFloor) return 0;
            FloorDto best = floors[0];
            foreach (var f in floors) if (Math.Abs(f.y - y) < Math.Abs(best.y - y)) best = f;
            return best.id;
        }
    }
}
