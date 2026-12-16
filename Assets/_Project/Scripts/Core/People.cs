using System;
using System.Collections.Generic;
using System.Linq;

namespace CentroInnovacion.Core
{
    public enum Activity { None, Idle, Wave, Point, Tinker, LookUp, Cheer, Hold }

    /// <summary>Apariencia de una persona: índices en las paletas que define el Runtime (piel, pelo, ropa).</summary>
    [Serializable]
    public class PersonLook
    {
        public bool adult;
        public float height;        // metros
        public int skin, hair, hairStyle, shirt, pants;
    }

    public class PersonPlan
    {
        public PersonLook look;
        public float lag;           // segundos detrás de la guía
        public float lateral;       // metros a la derecha (+) o izquierda (-) del eje del recorrido
    }

    public class GroupPlan
    {
        public int id;
        public float startTime;     // segundo de reloj en que sale de la escalera
        public List<PersonPlan> members = new List<PersonPlan>();   // el primero es la guía adulta
    }

    /// <summary>Qué hace el grupo al detenerse en una sala y dónde se para cada integrante.</summary>
    public class StopSpot
    {
        public int stopIndex, roomId;
        public float distance, arrive, depart;   // metros sobre el recorrido; segundos desde la salida del grupo
        public Activity activity;
        public float faceX, faceZ;
        public List<float[]> slots = new List<float[]>();   // un (x, z) por integrante
        public bool HasDwell { get { return depart > arrive; } }
    }

    public class PeoplePlan
    {
        public float speed = 0.9f;           // m/s caminando (niños con guía)
        public float gapSeconds = 20f;       // pausa entre el fin de una vuelta y la siguiente
        public float duration;               // segundos que tarda un grupo en recorrer todo
        public float Period { get { return duration + gapSeconds; } }
        public List<GroupPlan> groups = new List<GroupPlan>();
        public List<StopSpot> spots = new List<StopSpot>();
        public List<string> problems = new List<string>();
    }

    public struct PersonPose
    {
        public bool visible;
        public float x, z, headingDeg;   // heading: 0 = +X de planta, crece hacia +Z de planta
        public float walk;               // 0 quieto .. 1 caminando
        public Activity activity;
    }

    public static class PeopleCatalog
    {
        public const int Skins = 6, Hairs = 6, HairStyles = 4, Shirts = 8, Pants = 5;
    }

    /// <summary>Genera grupos de 4 o 5 niños con una guía adulta, con alturas, pieles, peinados y ropa variados (determinista).</summary>
    public static class PeopleGenerator
    {
        public static GroupPlan MakeGroup(int id, int seed)
        {
            var rnd = new Random(seed * 31 + id * 7 + 5);
            var g = new GroupPlan { id = id };
            int kids = id % 2 == 0 ? 5 : 4;
            int s0 = rnd.Next(PeopleCatalog.Skins), h0 = rnd.Next(PeopleCatalog.Hairs), c0 = rnd.Next(PeopleCatalog.Shirts);
            g.members.Add(new PersonPlan
            {
                lag = 0f, lateral = 0f,
                look = new PersonLook { adult = true, height = 1.62f + 0.22f * (float)rnd.NextDouble(), skin = (s0 + 1) % PeopleCatalog.Skins, hair = (h0 + 2) % PeopleCatalog.Hairs,
                                        hairStyle = rnd.Next(PeopleCatalog.HairStyles), shirt = (c0 + 1) % PeopleCatalog.Shirts, pants = rnd.Next(PeopleCatalog.Pants) }
            });
            for (int k = 0; k < kids; k++)
            {
                float t = kids == 1 ? 0f : k / (float)(kids - 1);
                g.members.Add(new PersonPlan
                {
                    lag = 0.9f * (k + 1),
                    lateral = (k % 2 == 0 ? 0.28f : -0.28f),
                    look = new PersonLook
                    {
                        adult = false,
                        height = 1.08f + 0.46f * t + 0.04f * (float)(rnd.NextDouble() - 0.5),
                        skin = (s0 + k * 2) % PeopleCatalog.Skins, hair = (h0 + k * 5 + 1) % PeopleCatalog.Hairs,
                        hairStyle = (k + rnd.Next(2)) % PeopleCatalog.HairStyles,
                        shirt = (c0 + k * 3 + 5) % PeopleCatalog.Shirts, pants = (k + rnd.Next(3)) % PeopleCatalog.Pants
                    }
                });
            }
            return g;
        }
    }

    public static class PeoplePlanner
    {
        public const float PersonRadius = 0.2f;
        const float SlotRing = 0.5f;

        static Activity ActivityFor(int roomId)
        {
            switch (roomId)
            {
                case 0: return Activity.Wave;
                case 1: return Activity.Point;
                case 2: return Activity.Idle;
                case 3: return Activity.Tinker;
                case 4: return Activity.Hold;
                case 5: return Activity.Point;
                case 6: return Activity.Point;
                case 7: return Activity.LookUp;
                case 8: return Activity.Point;
                case 10: return Activity.Cheer;
                case 11: return Activity.Cheer;
                case 12: return Activity.Tinker;
                case 13: return Activity.Idle;
                case 14: return Activity.Cheer;
                default: return Activity.Idle;
            }
        }

        public static PeoplePlan Plan(LayoutDto d, TourPath path, PropsFile props, int groups = 3, int seed = 1)
        {
            var plan = new PeoplePlan();
            var walls = WallPlanner.Plan(d).Where(w => w.kind == "wall").ToList();
            var boxes = props.props.Select(PropValidator.Aabb).ToList();
            var barco = BarcoPlanner.Plan(d);

            // Línea de tiempo del líder: salir de la escalera, caminar hasta cada parada, quedarse un rato.
            float t = 0f, s = 0f;
            foreach (var st in path.stops)
            {
                t += (st.distance - s) / plan.speed; s = st.distance;
                var room = d.rooms.First(r => r.id == st.roomId);
                float dwell = st.roomId == 9 ? 0f : (st.roomId >= 4 && st.roomId <= 8 ? 16f : 12f);
                var spot = new StopSpot { stopIndex = plan.spots.Count, roomId = st.roomId, distance = st.distance, arrive = t, depart = t + dwell, activity = ActivityFor(st.roomId) };
                t += dwell;
                float fx, fz;
                if (st.hasLook) { fx = st.lookX; fz = st.lookZ; }
                else { float bx, bz; path.Sample(Math.Min(path.Length, st.distance + 1.5f), out bx, out bz); fx = bx; fz = bz; }
                spot.faceX = fx; spot.faceZ = fz;
                if (dwell > 0f && !FindSlots(d, room, st, spot, walls, boxes, barco, 1 + 5)) plan.problems.Add("PE04 No hay lugar libre para el grupo en la sala " + st.roomId + ".");
                plan.spots.Add(spot);
            }
            t += (path.Length - s) / plan.speed;
            plan.duration = t;

            // Grupos escalonados; se prueba un desfase hasta que no se crucen en el hall.
            for (int jitter = 0; jitter < 60; jitter++)
            {
                plan.groups.Clear();
                for (int g = 0; g < groups; g++)
                {
                    var grp = PeopleGenerator.MakeGroup(g, seed);
                    grp.startTime = g * plan.Period / groups + g * jitter * 2.5f;
                    plan.groups.Add(grp);
                }
                if (MinSeparation(path, plan) >= 0.5f) break;
            }
            return plan;
        }

        static bool FindSlots(LayoutDto d, RoomDto room, TourStop st, StopSpot spot, List<WallBox> walls, List<float[]> boxes, BarcoPlan barco, int count)
        {
            var rect = room.rects[0];
            float best = float.MaxValue; List<float[]> bestSlots = null;
            for (float cx = rect.x0 + 0.5f; cx <= rect.x1 - 0.5f; cx += 0.25f)
                for (float cz = rect.z0 + 0.5f; cz <= rect.z1 - 0.5f; cz += 0.25f)
                {
                    float dc = Dist(cx, cz, st.x, st.z);
                    if (dc < (room.id == barco.roomId ? 0.8f : 1.4f) || dc > 3.6f) continue;
                    var slots = new List<float[]>();
                    bool ok = true;
                    for (int k = 0; k < count && ok; k++)
                    {
                        double a = k * 2 * Math.PI / count;
                        float ring = room.id == barco.roomId ? 0.32f : SlotRing;
                        float x = cx + ring * (float)Math.Cos(a), z = cz + ring * (float)Math.Sin(a);
                        ok = SlotFree(d, room, st, x, z, walls, boxes, barco);
                        slots.Add(new[] { x, z });
                    }
                    if (!ok) continue;
                    float score = Math.Abs(dc - 2.6f) + 0.15f * Dist(cx, cz, spot.faceX, spot.faceZ);
                    if (score < best) { best = score; bestSlots = slots; }
                }
            if (bestSlots == null) return false;
            // Orden de las posiciones: la más cercana al punto de mira es para la guía.
            bestSlots = bestSlots.OrderBy(p => Dist(p[0], p[1], spot.faceX, spot.faceZ)).ToList();
            spot.slots = bestSlots;
            return true;
        }

        static bool SlotFree(LayoutDto d, RoomDto room, TourStop st, float x, float z, List<WallBox> walls, List<float[]> boxes, BarcoPlan barco)
        {
            float r = PersonRadius;
            var q = room.rects[0];
            if (x < q.x0 + 0.35f || x > q.x1 - 0.35f || z < q.z0 + 0.35f || z > q.z1 - 0.35f) return false;
            if (Dist(x, z, st.x, st.z) < (room.id == barco.roomId ? 0.8f : 1.2f)) return false;   // no pararse sobre la cámara                       // no pararse sobre la cámara
            foreach (var b in boxes) if (PropValidator.DistToBox(x, z, b) < r + 0.25f) return false;
            foreach (var p in d.pillars) if (Dist(x, z, p.x, p.z) < 0.5f) return false;
            foreach (var door in d.doors)
            {
                float cx = door.axis == "X" ? door.at : door.center, cz = door.axis == "X" ? door.center : door.at;
                if (Dist(x, z, cx, cz) < 1.0f) return false;
            }
            if (WallHit(walls, x, z, r + 0.1f)) return false;
            if (room.id == barco.roomId)
            {
                // En el barco: sobre la cubierta, lejos del timón y del palo mayor.
                if (x < barco.deckX0 + 0.4f || x > barco.deckX1 - 0.3f) return false;
                if (Math.Abs(z - barco.deckZ) > barco.DeckHalfWidthAt(x) - 0.22f) return false;
                if (Dist(x, z, barco.helmX, barco.helmZ) < 0.3f) return false;
                if (barco.hasMast && Dist(x, z, barco.mastX, barco.mastZ) < 0.4f) return false;
            }
            return true;
        }

        public static bool WallHit(List<WallBox> walls, float x, float z, float radius)
        {
            foreach (var w in walls)
            {
                if (w.y0 > 1.0f) continue;
                float dx = Math.Max(Math.Max(w.x0 - x, x - w.x1), 0f), dz = Math.Max(Math.Max(w.z0 - z, z - w.z1), 0f);
                if (dx * dx + dz * dz < radius * radius) return true;
            }
            return false;
        }

        static float Dist(float ax, float az, float bx, float bz) { return (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz)); }

        /// <summary>Menor distancia entre personas de grupos distintos durante dos vueltas completas.</summary>
        public static float MinSeparation(TourPath path, PeoplePlan plan)
        {
            float min = float.MaxValue;
            for (float time = 0f; time < plan.Period * 2f + plan.groups.Count * plan.Period; time += 0.5f)
            {
                var pts = new List<float[]>(); var gid = new List<int>();
                foreach (var g in plan.groups)
                    for (int m = 0; m < g.members.Count; m++)
                    {
                        var p = PeopleSim.Pose(plan, path, g.id, m, time);
                        if (p.visible) { pts.Add(new[] { p.x, p.z }); gid.Add(g.id); }
                    }
                for (int i = 0; i < pts.Count; i++)
                    for (int j = i + 1; j < pts.Count; j++)
                        if (gid[i] != gid[j]) min = Math.Min(min, Dist(pts[i][0], pts[i][1], pts[j][0], pts[j][1]));
            }
            return min;
        }
    }

    /// <summary>Dónde está cada persona en cada instante. Puro y determinista: el Runtime solo lo dibuja.</summary>
    public static class PeopleSim
    {
        /// <summary>Avanza hasta una vuelta ya poblada, conservando los desfases seguros del plan.</summary>
        public static float OccupiedStartTime(PeoplePlan plan, TourPath path, float offset)
        {
            if (plan.groups.Count == 0 || plan.Period <= 0f) return 0f;
            float start = plan.groups.Max(g => g.startTime) + Math.Max(0f, offset);
            float best = start;
            int bestCount = -1;
            for (float t = start; t < start + plan.Period; t += 1f)
            {
                int count = 0;
                foreach (var g in plan.groups)
                    for (int m = 0; m < g.members.Count; m++)
                        if (Pose(plan, path, g.id, m, t).visible) count++;
                if (count > bestCount) { bestCount = count; best = t; }
                if (count == plan.groups.Sum(g => g.members.Count)) break;
            }
            return best;
        }

        static float Smooth(float k) { k = Math.Max(0f, Math.Min(1f, k)); return k * k * (3f - 2f * k); }

        public static PersonPose Pose(PeoplePlan plan, TourPath path, int group, int member, float time)
        {
            var g = plan.groups[group];
            var mp = g.members[member];
            float local = time - g.startTime;
            if (local < 0f) return new PersonPose();
            local = local % plan.Period;
            float tm = local - mp.lag;
            if (tm < 0f || tm > plan.duration + mp.lag) return new PersonPose();

            // Progreso sobre el recorrido, según el calendario del líder (desfasado por 'lag').
            float s = 0f; StopSpot dwelling = null; float prevT = 0f, prevS = 0f; bool done = false;
            foreach (var sp in plan.spots)
            {
                float walkEnd = prevT + (sp.distance - prevS) / plan.speed;
                if (tm < walkEnd) { s = prevS + plan.speed * (tm - prevT); done = true; break; }
                if (tm < sp.depart) { s = sp.distance; dwelling = sp.HasDwell ? sp : null; done = true; break; }
                prevT = sp.depart; prevS = sp.distance;
            }
            if (!done) s = prevS + plan.speed * (tm - prevT);
            if (s >= path.Length) return new PersonPose();

            float px, pz, qx, qz;
            path.Sample(s, out px, out pz);
            path.Sample(Math.Min(path.Length, s + 0.4f), out qx, out qz);
            if (s + 0.4f > path.Length) path.Sample(Math.Max(0f, s - 0.4f), out qx, out qz);
            float tx = qx - px, tz = qz - pz;
            if (s + 0.4f > path.Length) { tx = -tx; tz = -tz; }
            float tl = (float)Math.Sqrt(tx * tx + tz * tz);
            if (tl < 1e-4f) { tx = 1f; tz = 0f; tl = 1f; }
            tx /= tl; tz /= tl;
            float x = px - tz * mp.lateral, z = pz + tx * mp.lateral;   // normal a la derecha de la marcha
            float heading = (float)(Math.Atan2(tz, tx) * 180.0 / Math.PI);
            var pose = new PersonPose { visible = true, x = x, z = z, headingDeg = heading, walk = 1f, activity = Activity.None };

            if (dwelling != null && member < dwelling.slots.Count)
            {
                float b = Math.Min(Smooth((tm - dwelling.arrive) / 4.5f), Smooth((dwelling.depart - tm) / 4.5f));
                // Como la guía es la primera de la lista, ocupa la posición más cercana al punto de mira.
                var slot = dwelling.slots[member];
                pose.x = x + (slot[0] - x) * b; pose.z = z + (slot[1] - z) * b;
                float face = (float)(Math.Atan2(dwelling.faceZ - slot[1], dwelling.faceX - slot[0]) * 180.0 / Math.PI);
                float dh = ((face - heading + 540f) % 360f) - 180f;
                if (b > 0.4f) pose.headingDeg = heading + dh * Smooth((b - 0.4f) / 0.6f);
                pose.walk = 1f - b;
                if (b > 0.9f) pose.activity = dwelling.activity;
            }
            return pose;
        }
    }

    public static class PeopleValidator
    {
        public static List<ValidationIssue> Validate(LayoutDto d, TourPath path, PropsFile props, PeoplePlan plan)
        {
            var issues = new List<ValidationIssue>();
            Action<string, string> err = (c, m) => issues.Add(new ValidationIssue { Severity = Severity.Error, Code = c, Message = m });
            foreach (var p in plan.problems) err("PE04", p.Substring(5));

            foreach (var g in plan.groups)
            {
                int kids = g.members.Count(m => !m.look.adult), adults = g.members.Count(m => m.look.adult);
                if (adults != 1 || kids < 4 || kids > 5) err("PE01", "El grupo " + g.id + " debe tener 1 guía y 4 o 5 niños (tiene " + adults + " y " + kids + ").");
                var ch = g.members.Where(m => !m.look.adult).Select(m => m.look).ToList();
                if (ch.Max(l => l.height) - ch.Min(l => l.height) < 0.3f) err("PE02", "Los niños del grupo " + g.id + " son casi de la misma estatura.");
                if (g.members.Select(m => m.look.skin).Distinct().Count() < 3) err("PE02", "El grupo " + g.id + " tiene menos de 3 tonos de piel.");
                if (g.members.Select(m => m.look.hair).Distinct().Count() < 3) err("PE02", "El grupo " + g.id + " tiene menos de 3 colores de pelo.");
                if (g.members.Select(m => m.look.shirt).Distinct().Count() < Math.Min(5, g.members.Count)) err("PE02", "El grupo " + g.id + " repite demasiado los colores de polera.");
                if (g.members.Where(m => m.look.adult).Any(m => ch.Any(c => c.height >= m.look.height))) err("PE02", "La guía del grupo " + g.id + " debe ser más alta que todos los niños.");
            }
            if (plan.speed > 1.2f) err("PE06", "El grupo camina a " + plan.speed + " m/s; el máximo es 1,2 m/s.");
            foreach (var sp in plan.spots.Where(x => x.HasDwell))
                if (sp.depart - sp.arrive < 8f) err("PE06", "El grupo se queda menos de 8 s en la sala " + sp.roomId + ".");

            // PE03/PE07: nadie atraviesa muros ni utilería, y nadie se teletransporta.
            var walls = WallPlanner.Plan(d).Where(w => w.kind == "wall").ToList();
            var boxes = props.props.Select(PropValidator.Aabb).ToList();
            int bad = 0; float maxSpeed = 0f;
            var last = new Dictionary<int, PersonPose>();
            for (float t = 0f; t < plan.Period * 2f + plan.groups.Count * plan.Period && bad < 8; t += 0.25f)
                foreach (var g in plan.groups)
                    for (int m = 0; m < g.members.Count; m++)
                    {
                        var p = PeopleSim.Pose(plan, path, g.id, m, t);
                        int key = g.id * 10 + m;
                        PersonPose prev;
                        if (p.visible && last.TryGetValue(key, out prev) && prev.visible)
                            maxSpeed = Math.Max(maxSpeed, (float)Math.Sqrt((p.x - prev.x) * (p.x - prev.x) + (p.z - prev.z) * (p.z - prev.z)) / 0.25f);
                        last[key] = p;
                        if (!p.visible) continue;
                        if (PeoplePlanner.WallHit(walls, p.x, p.z, PeoplePlanner.PersonRadius))
                        { err("PE03", "Una persona del grupo " + g.id + " atraviesa un muro en (" + p.x.ToString("0.0") + "; " + p.z.ToString("0.0") + ") a los " + t.ToString("0") + " s."); bad++; }
                        else if (boxes.Any(b => PropValidator.DistToBox(p.x, p.z, b) < PeoplePlanner.PersonRadius * 0.6f))
                        { err("PE03", "Una persona del grupo " + g.id + " atraviesa la utilería en (" + p.x.ToString("0.0") + "; " + p.z.ToString("0.0") + ")."); bad++; }
                    }
            if (maxSpeed > 2.0f) err("PE07", "Alguien se mueve a " + maxSpeed.ToString("0.0") + " m/s: hay un salto en la animación (máximo 2,0; en curvas cerradas el lado exterior va más rápido).");

            float sep = PeoplePlanner.MinSeparation(path, plan);
            if (sep < 0.45f) err("PE05", "Dos personas de grupos distintos llegan a " + sep.ToString("0.00") + " m (mínimo 0,45 m).");
            return issues;
        }
    }
}
