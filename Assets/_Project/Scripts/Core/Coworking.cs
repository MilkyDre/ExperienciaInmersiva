using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    /// <summary>
    /// Coworking del 3er nivel visto desde el ágora (Hito 11, estudio de casos: el atrio que conecta los niveles, UC y Scion).
    /// El kiosco no visita ese piso: se ve hacia arriba por un vacío (patio de luz) en el cielo del ágora.
    /// Datos en Assets/_Project/Data/coworking.json. Coordenadas de planta como el resto del proyecto (x, z en metros).
    /// </summary>
    [Serializable]
    public class CoworkingRect { public float x0, x1, z0, z1; }

    [Serializable]
    public class CoworkingItem
    {
        public string kind;          // modelo de tools/blender/utileria.py (escritorio_cowork, cabina_telefonica, sofa, jardinera)
        public float x, z, w, d, h;  // planta y medidas, como en props.json
        public float yaw;            // giro en Unity (0: el frente mira al sur del plano, como la utilería apoyada en el muro norte)
        public string note;
    }

    [Serializable]
    public class CoworkingPerson
    {
        public float x, z, rumbo;    // planta y rumbo (grados, como PersonPose: 0 = +X, crece hacia +Z)
        public string actividad;     // nombre de Activity: Idle, Tinker, LookUp...
        public string note;
    }

    [Serializable]
    public class CoworkingFile
    {
        public string nota;
        public int room = 2;                                   // sala desde la que se mira (el ágora)
        public CoworkingRect vacio = new CoworkingRect();      // abertura en el cielo del ágora
        public CoworkingRect nivel = new CoworkingRect();      // planta del 3er nivel que se construye alrededor del vacío
        public float alto = 3.0f;                              // altura libre del 3er nivel
        public float baranda = 1.1f;                           // baranda de vidrio alrededor del vacío
        public List<CoworkingItem> items = new List<CoworkingItem>();
        public List<CoworkingPerson> personas = new List<CoworkingPerson>();

        /// <summary>Nivel de piso del 3er nivel: cielo del 2º + losa.</summary>
        public static float FloorY(LayoutDto d) { return d.shell.clearHeight + d.shell.slabThickness; }
    }

    /// <summary>Reglas C01 a C05 del coworking.</summary>
    public static class CoworkingValidator
    {
        public const float VoidMargin = 0.6f;    // del vacío a los muros del ágora (la losa necesita apoyo)
        public const float ItemMargin = 0.35f;   // de los muebles al borde del vacío (detrás de la baranda)
        public const float MinVoid = 2.0f;

        public static List<ValidationIssue> Validate(LayoutDto d, CoworkingFile c)
        {
            var issues = new List<ValidationIssue>();
            Action<string, string> err = (code, m) => issues.Add(new ValidationIssue { Severity = Severity.Error, Code = code, Message = m });
            var room = d.rooms.FirstOrDefault(r => r.id == c.room);
            if (room == null) { err("C01", "El coworking mira desde la sala " + c.room + ", que no existe."); return issues; }
            var v = c.vacio;
            if (v.x1 - v.x0 < MinVoid || v.z1 - v.z0 < MinVoid)
                err("C01", "El vacío del coworking mide menos de " + MinVoid + " m por lado.");
            const float eps = 0.001f;
            if (!room.rects.Any(q => v.x0 >= q.x0 + VoidMargin - eps && v.x1 <= q.x1 - VoidMargin + eps && v.z0 >= q.z0 + VoidMargin - eps && v.z1 <= q.z1 - VoidMargin + eps))
                err("C01", "El vacío del coworking no queda dentro del cielo de la sala " + c.room + " (margen " + VoidMargin + " m a los muros).");
            if (room.lighting == Lighting.Dark || room.lighting == Lighting.Semidark)
                err("C02", "El patio de luz no puede abrirse sobre una sala oscura.");
            var n = c.nivel;
            if (!(n.x0 < v.x0 - 1f && n.x1 > v.x1 + 1f && n.z0 < v.z0 - 1f && n.z1 > v.z1 + 1f))
                err("C03", "El 3er nivel debe rodear el vacío con al menos 1 m de losa por lado.");
            if (c.baranda < 1.05f) err("C03", "La baranda del vacío debe medir al menos 1,05 m.");
            if (c.alto < 2.4f) err("C03", "El 3er nivel necesita al menos 2,4 m de altura libre.");
            for (int i = 0; i < c.items.Count; i++)
            {
                var it = c.items[i];
                float hw = it.w / 2f, hd = it.d / 2f;
                bool turned = Math.Abs(Math.Abs(it.yaw) - 90f) < 1f;
                if (turned) { float t = hw; hw = hd; hd = t; }
                if (it.x - hw < n.x0 + 0.1f || it.x + hw > n.x1 - 0.1f || it.z - hd < n.z0 + 0.1f || it.z + hd > n.z1 - 0.1f)
                    err("C04", "'" + it.kind + "' del coworking en (" + it.x + "; " + it.z + ") queda fuera del 3er nivel.");
                if (it.x + hw > v.x0 - ItemMargin && it.x - hw < v.x1 + ItemMargin && it.z + hd > v.z0 - ItemMargin && it.z - hd < v.z1 + ItemMargin)
                    err("C04", "'" + it.kind + "' del coworking en (" + it.x + "; " + it.z + ") queda sobre el vacío o pegado a la baranda.");
                if (it.h > c.alto - 0.3f)
                    err("C05", "'" + it.kind + "' del coworking es más alto que el 3er nivel.");
                for (int j = 0; j < i; j++)
                {
                    var o = c.items[j];
                    float ow = o.w / 2f, od = o.d / 2f;
                    if (Math.Abs(Math.Abs(o.yaw) - 90f) < 1f) { float t = ow; ow = od; od = t; }
                    if (Math.Abs(it.x - o.x) < hw + ow + 0.05f && Math.Abs(it.z - o.z) < hd + od + 0.05f)
                        err("C05", "'" + it.kind + "' y '" + o.kind + "' del coworking se superponen.");
                }
            }
            foreach (var p in c.personas)
            {
                if (p.x < n.x0 + 0.3f || p.x > n.x1 - 0.3f || p.z < n.z0 + 0.3f || p.z > n.z1 - 0.3f)
                    err("C06", "Una persona del coworking en (" + p.x + "; " + p.z + ") queda fuera del 3er nivel.");
                if (p.x > v.x0 - 0.25f && p.x < v.x1 + 0.25f && p.z > v.z0 - 0.25f && p.z < v.z1 + 0.25f)
                    err("C06", "Una persona del coworking en (" + p.x + "; " + p.z + ") queda sobre el vacío.");
                Activity a;
                if (!Enum.TryParse(p.actividad, out a)) err("C06", "Actividad desconocida para una persona del coworking: " + p.actividad);
            }
            return issues;
        }
    }
}
