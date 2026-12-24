using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sala 7, "Cielo de Elqui". En el cielorraso aparecen la Cruz del Sur y Orión como estrellas guía que respiran despacio.
    /// El visitante apoya el dedo en una estrella y arrastra hasta otra unida por una línea: la línea se enciende.
    /// Al completar la constelación se muestra su nombre; tras unos segundos se apaga sola y se puede repetir.
    /// </summary>
    public class CieloElqui : RoomInteraction
    {
        public Material glow;
        public float ceilingY = 3.2f;
        public Vector2 orionCenter = new Vector2(17.0f, 2.4f), cruzCenter = new Vector2(18.9f, 2.4f);   // planta
        public float touchRadius = 0.4f;

        class Sky
        {
            public ConstellationGame game;
            public Vector2 center;
            public Renderer[] stars, edges;
            public Vector3[] pos;
            public float completeT = -1f;
        }
        readonly List<Sky> skies = new List<Sky>();
        Sky current;
        bool stroking;
        Renderer preview;
        Vector3 pointer;
        float time;

        public override bool LocksLook { get { return stroking; } }

        public override void Begin(Camera camera)
        {
            base.Begin(camera);
            AddSky(SkyCatalog.CruzDelSur(), cruzCenter);
            AddSky(SkyCatalog.Orion(), orionCenter);

            preview = GlowQuads.Create("Trazo", transform, glow, GlowQuads.Line);
            preview.gameObject.SetActive(false);

            // Fondo: estrellitas fijas y tenues repartidas en el cielorraso (sin titileo, para no cansar la vista).
            var rnd = new System.Random(77);
            for (int i = 0; i < 150; i++)
            {
                float x = Mathf.Lerp(bounds.x + 0.3f, bounds.y - 0.3f, (float)rnd.NextDouble());
                float z = Mathf.Lerp(bounds.z + 0.3f, bounds.w - 0.3f, (float)rnd.NextDouble());
                var q = GlowQuads.Create("Estrella de fondo", transform, glow, GlowQuads.Disc);
                q.transform.position = LayoutSpace.ToWorld(x, z, ceilingY - 0.005f);
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = Vector3.one * Mathf.Lerp(0.03f, 0.09f, (float)rnd.NextDouble());
                GlowQuads.Set(q, new Color(0.8f, 0.9f, 1f, 1f), Mathf.Lerp(0.3f, 0.9f, (float)rnd.NextDouble()), 0f, GlowQuads.Disc);
            }
        }

        void AddSky(Constellation c, Vector2 center)
        {
            var s = new Sky { game = new ConstellationGame(c), center = center };
            s.pos = new Vector3[c.stars.Count];
            s.stars = new Renderer[c.stars.Count];
            for (int i = 0; i < c.stars.Count; i++)
            {
                var p = SkyPlan.ToPlan(c, c.stars[i], center.x, center.y);
                s.pos[i] = LayoutSpace.ToWorld(p[0], p[1], ceilingY - 0.01f);
                var q = GlowQuads.Create(c.stars[i].name, transform, glow, GlowQuads.Disc);
                q.transform.position = s.pos[i];
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = Vector3.one * 0.32f;
                s.stars[i] = q;
            }
            s.edges = new Renderer[c.edges.Count];
            for (int e = 0; e < c.edges.Count; e++)
            {
                var q = GlowQuads.Create("Linea", transform, glow, GlowQuads.Line);
                GlowQuads.Stretch(q.transform, s.pos[c.edges[e][0]], s.pos[c.edges[e][1]], 0.05f, Vector3.down);
                s.edges[e] = q;
            }
            skies.Add(s);
        }

        float[] ToPlan(Sky s, SkyStar star) { return SkyPlan.ToPlan(s.game.C, star, s.center.x, s.center.y); }

        bool CeilingPoint(Ray ray, out Vector3 point)
        {
            var plane = new Plane(Vector3.up, new Vector3(0f, ceilingY, 0f));
            float enter;
            point = Vector3.zero;
            if (!plane.Raycast(ray, out enter) || enter > 60f) return false;
            point = ray.GetPoint(enter);
            return true;
        }

        bool Nearest(Vector3 world, out Sky sky, out int star)
        {
            sky = null; star = -1;
            Vector2 p = LayoutSpace.ToPlan(world);
            float best = touchRadius;
            foreach (var s in skies)
            {
                int i = s.game.NearestStar(p.x, p.y, touchRadius, st => ToPlan(s, st));
                if (i < 0) continue;
                var sp = LayoutSpace.ToPlan(s.pos[i]);
                float d = Vector2.Distance(sp, p);
                if (d <= best) { best = d; sky = s; star = i; }
            }
            return star >= 0;
        }

        public override bool OnPointer(Ray ray, bool began, bool held, bool ended)
        {
            Vector3 pt;
            bool hasPoint = CeilingPoint(ray, out pt);
            if (hasPoint) pointer = pt;

            if (began && hasPoint)
            {
                Sky s; int i;
                if (Nearest(pt, out s, out i) && s.completeT < 0f) { current = s; s.game.BeginStroke(i); stroking = true; }
            }
            else if (stroking && held && hasPoint)
            {
                Sky s; int i;
                if (Nearest(pt, out s, out i) && s == current)
                {
                    int edge = current.game.Touch(i);
                    if (edge >= 0 && current.game.Complete)
                    {
                        current.completeT = 0f;
                        if (Say != null) Say(current.game.C.name + ": " + current.game.C.note);
                    }
                }
            }
            if (ended && stroking) { if (current != null) current.game.EndStroke(); stroking = false; current = null; }
            return stroking;
        }

        public override void Tick(float dt, float calm, bool active)
        {
            time += dt * calm;
            float pulse = 1f + 0.25f * Mathf.Sin(2f * Mathf.PI * ImmersiveSafety.StarPulseHz * time);
            foreach (var s in skies)
            {
                float done = 0f;
                if (s.completeT >= 0f)
                {
                    s.completeT += dt;
                    done = Mathf.Clamp01(s.completeT / 1.5f);
                    if (s.completeT >= ImmersiveSafety.ConstellationResetSeconds) { s.game.Reset(); s.completeT = -1f; done = 0f; }
                }
                for (int i = 0; i < s.stars.Length; i++)
                {
                    bool touched = s.game.LastStar == i;
                    float k = (touched ? 2.6f : 1.2f + done * 1.2f) * (0.85f + 0.15f * pulse);
                    GlowQuads.Set(s.stars[i], new Color(1f, 0.93f, 0.7f, 1f), k, 0f, GlowQuads.Disc);
                }
                for (int e = 0; e < s.edges.Length; e++)
                {
                    bool on = s.game.IsEdgeDone(e);
                    GlowQuads.Set(s.edges[e], new Color(0.7f, 0.9f, 1f, on ? 0.95f : 0.12f), on ? 1.8f + done : 0.9f, 0f, GlowQuads.Line);
                }
            }

            if (stroking && current != null && current.game.LastStar >= 0)
            {
                preview.gameObject.SetActive(true);
                var a = current.pos[current.game.LastStar];
                var b = new Vector3(pointer.x, ceilingY - 0.012f, pointer.z);
                GlowQuads.Stretch(preview.transform, a, b, 0.04f, Vector3.down);
                GlowQuads.Set(preview, new Color(1f, 0.95f, 0.75f, 0.8f), 1.4f, 0f, GlowQuads.Line);
            }
            else preview.gameObject.SetActive(false);
        }
    }
}
