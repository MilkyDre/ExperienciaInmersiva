using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    /// <summary>
    /// Una pantalla pegada a un muro. (x, z) es el centro sobre la cara del muro, en planta; (nx, nz) es la normal unitaria
    /// que apunta hacia adentro de la sala. y es la altura del centro. Se lee de Data/screens.json.
    /// </summary>
    [Serializable]
    public class ScreenDto
    {
        public string id;
        public int room;
        public float x, z;
        public float nx, nz;
        public float w, h, y;
        public string content;   // clave de ScreenCatalog
    }

    [Serializable]
    public class ScreensFile
    {
        public List<ScreenDto> screens = new List<ScreenDto>();
    }

    /// <summary>Una diapositiva de cartelería digital. accent es un índice de color acordado con el Runtime.</summary>
    public class ScreenSlide
    {
        public string title, line;
        public int accent;
    }

    /// <summary>
    /// Textos de las pantallas. Solo dicen lo que ya se sabe del centro (talleres, edades, Plan Campeones);
    /// no prometen fechas ni cupos. Cada diapositiva dura al menos <see cref="HoldSeconds"/> y se mezcla con la siguiente
    /// en <see cref="FadeSeconds"/>: nada parpadea (el cambio más rápido es una atenuación suave de 1,5 s).
    /// </summary>
    public static class ScreenCatalog
    {
        public const float HoldSeconds = 9f;
        public const float FadeSeconds = 1.5f;
        public const int AccentCount = 5;
        /// <summary>Contenido especial: en vez de diapositivas, la pantalla muestra lo que ve una cámara dentro del taller.</summary>
        public const string LiveTaller = "taller_en_vivo";

        static readonly Dictionary<string, ScreenSlide[]> Slides = new Dictionary<string, ScreenSlide[]>
        {
            { "bienvenida", new[] {
                S("CREA Coquimbo", "Centro municipal, gratuito y de tecnología e innovación", 0),
                S("Para jóvenes de 12 a 25 años", "Talleres gratuitos y abiertos a la comunidad", 1),
                S("Plan Campeones", "Cultura · Deporte · Oportunidades · Innovación", 2) } },
            { "talleres", new[] {
                S("Programación", "Aprende a crear tus propios programas", 0),
                S("Inteligencia artificial", "Entiende cómo funciona y úsala con criterio", 1),
                S("Robótica", "Arma y programa robots", 2),
                S("Impresión 3D", "Diseña y fabrica tus ideas", 3),
                S("Videojuegos", "Crea y comparte tu propio juego", 4),
                S("Diseño audiovisual", "Cuenta historias con video y diseño", 1),
                S("Emprendimiento", "Convierte tu idea en proyecto", 2) } },
            { "agenda", new[] {
                S("Agenda del centro", "Talleres, charlas y puertas abiertas", 0),
                S("Inscríbete", "Cupos gratuitos para jóvenes de 12 a 25 años", 3) } },
            { "mapa", new[] {
                S("Recorre el centro", "Explora, crea y exhibe: sigue la ruta de salas", 1),
                S("Pregunta a un monitor", "Siempre hay alguien para ayudarte", 2) } },
            { "hologramas", new[] {
                S("Galería holográfica", "Toca un pedestal y aparece la historia", 1),
                S("Coquimbo en 3D", "Piratas, barcos y la bahía", 4) } },
            { "videojuegos", new[] {
                S("Crea tu juego", "De la idea al primer nivel", 4),
                S("Juega en equipo", "Cooperar también es ganar", 0) } },
            { "ra_rv", new[] {
                S("Realidad aumentada y virtual", "Explora mundos nuevos con tablets y visores", 1),
                S("Uso responsable", "Sesiones cortas y con pausas", 2) } },
            { "taller", new[] {
                S("Taller de creación", "Impresión 3D, electrónica y prototipos", 3),
                S("Seguridad primero", "Siempre con monitor y protección", 2) } },
            { "proyectos", new[] {
                S("Muelle de exhibición", "Aquí llegan los proyectos del centro", 1),
                S("Presenta tu idea", "Practica cómo contar un proyecto", 0) } },
            // Pantalla del pasillo (sala 9): muestra el taller en vivo con una cámara. El texto es solo la leyenda fija.
            { "taller_en_vivo", new[] {
                S("En vivo", "Taller de creación: así se trabaja ahora", 3) } },
            { "conversatorio", new[] {
                S("Conversatorio", "Charlas y diálogos abiertos con la comunidad", 0),
                S("Tecnología y jóvenes", "Ideas, experiencias y preguntas", 1),
                S("Plaza Melgarejo", "Un espacio para conversar y compartir", 2) } },
        };

        static ScreenSlide S(string title, string line, int accent)
        {
            return new ScreenSlide { title = title, line = line, accent = accent };
        }

        public static IEnumerable<string> Keys { get { return Slides.Keys; } }
        public static bool Has(string key) { return key != null && Slides.ContainsKey(key); }
        public static ScreenSlide[] Get(string key) { return Slides[key]; }
    }

    /// <summary>
    /// Reglas de las pantallas de pared (W01 a W09): pegadas a un muro de verdad, dentro de su sala, lejos de puertas, pilares
    /// y objetos altos, sin salas oscuras (ahí ya hay proyección) y con tamaño y altura razonables.
    /// </summary>
    public static class WallScreenValidator
    {
        public const float MinWidth = 0.9f, MaxWidth = 4.0f;
        public const float MinBottom = 0.7f, TopMargin = 0.25f;
        public const float DoorMargin = 0.4f, EmergencyMargin = 1.0f;
        public const float Depth = 0.12f;            // cuánto sobresale la pantalla del muro
        public const float PropReach = 0.6f;         // objetos altos frente a la pantalla
        public const float PillarMargin = 0.25f;
        public const int MaxPerRoom = 4;

        public static List<ValidationIssue> Validate(LayoutDto d, PropsFile props, ScreensFile file)
        {
            var issues = new List<ValidationIssue>();
            Action<string, string> err = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Error, Code = c, Message = m });
            var rooms = d.rooms.ToDictionary(r => r.id);
            var walls = WallPlanner.Plan(d).Where(b => b.kind != "glass").ToList();   // una pantalla no se cuelga de un vidrio
            float t = d.shell.wallThickness;
            var seen = new HashSet<string>();

            foreach (var s in file.screens)
            {
                string name = "Pantalla " + s.id + " (sala " + s.room + ")";
                if (string.IsNullOrEmpty(s.id) || !seen.Add(s.id)) err("W09", name + ": el id falta o está repetido.");
                if (!ScreenCatalog.Has(s.content)) err("W09", name + ": el contenido '" + s.content + "' no existe en el catálogo.");
                RoomDto room;
                if (!rooms.TryGetValue(s.room, out room)) { err("W02", name + ": la sala no existe."); continue; }

                // La normal debe ser unitaria y alineada con un eje.
                bool alongZ = Math.Abs(s.nx) < 0.001f;   // normal en Z → muro paralelo a X
                if (!((Math.Abs(Math.Abs(s.nx) - 1f) < 0.001f && Math.Abs(s.nz) < 0.001f) || (Math.Abs(Math.Abs(s.nz) - 1f) < 0.001f && Math.Abs(s.nx) < 0.001f)))
                { err("W02", name + ": la normal debe ser (±1; 0) o (0; ±1)."); continue; }

                // W07: tamaño y altura.
                if (s.w < MinWidth || s.w > MaxWidth) err("W07", name + " mide " + s.w.ToString("0.0") + " m de ancho (entre " + MinWidth + " y " + MaxWidth + ").");
                if (Math.Abs(s.w / s.h - 16f / 9f) > 0.09f) err("W07", name + " no es 16:9.");
                float bottom = s.y - s.h / 2, top = s.y + s.h / 2;
                if (bottom < MinBottom) err("W07", name + " queda a " + bottom.ToString("0.00") + " m del piso (mínimo " + MinBottom + ").");
                if (top > d.shell.clearHeight - TopMargin) err("W07", name + " llega a " + top.ToString("0.00") + " m y casi toca el techo.");

                // W03: salas oscuras ya tienen proyección en los muros.
                if (room.IsDark) err("W03", name + ": la sala es oscura (la proyección ocupa los muros).");

                // Eje a lo largo del muro y hacia adentro.
                float ux = alongZ ? 1f : 0f, uz = alongZ ? 0f : 1f;     // dirección a lo largo del muro
                // W02: el frente de la pantalla cae dentro de su sala.
                float fx = s.x + s.nx * 0.3f, fz = s.z + s.nz * 0.3f;
                if (!room.rects.Any(q => fx >= q.x0 && fx <= q.x1 && fz >= q.z0 && fz <= q.z1)) err("W02", name + ": no mira hacia el interior de su sala.");

                // W01: toda la cara posterior está sobre muro (sin puertas ni huecos).
                for (int i = 0; i <= 8; i++)
                    foreach (float yy in new[] { bottom + 0.01f, s.y, top - 0.01f })
                    {
                        float a = (i / 8f - 0.5f) * s.w;
                        float px = s.x - s.nx * (t / 2 + 0.01f) + ux * a, pz = s.z - s.nz * (t / 2 + 0.01f) + uz * a;
                        bool onWall = walls.Any(b => px >= b.x0 && px <= b.x1 && pz >= b.z0 && pz <= b.z1 && yy >= b.y0 && yy <= b.y1);
                        if (!onWall) { err("W01", name + " no queda sobre un muro entero (hay un hueco o puerta en x=" + px.ToString("0.0") + ", z=" + pz.ToString("0.0") + ")."); i = 9; break; }
                    }

                // Huella de la pantalla en planta: a lo largo ±w/2, hacia adentro 0..Depth+holgura.
                Func<float, float, float, float, bool> overlapsBox = (bx0, bx1, bz0, bz1) =>
                {
                    float x0 = Math.Min(s.x - ux * s.w / 2, s.x - ux * -s.w / 2), x1 = Math.Max(s.x - ux * s.w / 2, s.x + ux * s.w / 2);
                    float z0 = Math.Min(s.z - uz * s.w / 2, s.z + uz * s.w / 2), z1 = Math.Max(s.z - uz * s.w / 2, s.z + uz * s.w / 2);
                    // extender hacia adentro
                    float ex = s.x + s.nx * PropReach, ez = s.z + s.nz * PropReach;
                    x0 = Math.Min(x0, ex); x1 = Math.Max(x1, ex); z0 = Math.Min(z0, ez); z1 = Math.Max(z1, ez);
                    return bx1 > x0 && bx0 < x1 && bz1 > z0 && bz0 < z1;
                };

                // W04: pilares.
                foreach (var pl in d.pillars)
                {
                    float h2 = d.pillarSize / 2 + PillarMargin;
                    float ex0 = s.x - ux * s.w / 2, ex1 = s.x + ux * s.w / 2, ez0 = s.z - uz * s.w / 2, ez1 = s.z + uz * s.w / 2;
                    float x0 = Math.Min(ex0, ex1), x1 = Math.Max(ex0, ex1), z0 = Math.Min(ez0, ez1), z1 = Math.Max(ez0, ez1);
                    float inx = s.nx * 0.4f, inz = s.nz * 0.4f;
                    x0 = Math.Min(x0, s.x + inx); x1 = Math.Max(x1, s.x + inx); z0 = Math.Min(z0, s.z + inz); z1 = Math.Max(z1, s.z + inz);
                    if (pl.x + h2 > x0 && pl.x - h2 < x1 && pl.z + h2 > z0 && pl.z - h2 < z1)
                    { err("W04", name + " choca con el pilar (" + pl.x.ToString("0.0") + "; " + pl.z.ToString("0.0") + ")."); break; }
                }

                // W05/W06: puertas (las de emergencia, más lejos) y objetos altos frente a la pantalla.
                foreach (var door in d.doors)
                {
                    if (door.a != s.room && door.b != s.room) continue;
                    float margin = door.emergency ? EmergencyMargin : DoorMargin;
                    bool doorOnXAxisWall = door.axis == "Z";   // puerta en un muro paralelo a X
                    if (doorOnXAxisWall != alongZ) continue;
                    float wallAt = alongZ ? s.z : s.x, along = alongZ ? s.x : s.z;
                    if (Math.Abs(door.at - wallAt) > t + 0.3f) continue;
                    if (Math.Abs(door.center - along) < door.width / 2 + s.w / 2 + margin)
                        err("W05", name + " queda a menos de " + margin.ToString("0.0") + " m de la puerta " + door.id + ".");
                }
                foreach (var p in props.props)
                {
                    if (p.room != s.room || p.h <= bottom - 0.1f) continue;
                    if (overlapsBox(p.x - p.w / 2, p.x + p.w / 2, p.z - p.d / 2, p.z + p.d / 2))
                        err("W06", name + " queda detrás de '" + p.kind + "' (" + p.x.ToString("0.0") + "; " + p.z.ToString("0.0") + ").");
                }
            }

            foreach (var g in file.screens.GroupBy(s => s.room))
                if (g.Count() > MaxPerRoom) err("W08", "La sala " + g.Key + " tiene " + g.Count() + " pantallas (máximo " + MaxPerRoom + ").");
            return issues;
        }
    }
}
