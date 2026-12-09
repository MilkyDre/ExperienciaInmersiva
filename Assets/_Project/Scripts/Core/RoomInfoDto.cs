using System;
using System.Collections.Generic;

namespace CentroInnovacion.Core
{
    /// <summary>Ficha de una sala (textos en español chileno). Archivo: Data/room_info.json.</summary>
    [Serializable]
    public class RoomInfoDto
    {
        public int id;
        public string titulo;
        public string queSeHace;
        public string tecnologia;
        public List<string> resguardos = new List<string>();
        public string edad;
    }

    [Serializable]
    public class RoomInfoFile
    {
        public string nota;
        public List<RoomInfoDto> salas = new List<RoomInfoDto>();

        public RoomInfoDto Find(int id)
        {
            foreach (var s in salas) if (s.id == id) return s;
            return null;
        }
    }
}
