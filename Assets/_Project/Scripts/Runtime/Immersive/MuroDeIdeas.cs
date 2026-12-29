using System.Collections.Generic;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sala 14, rincón de mentoría: un muro de ideas (estudio de casos, "sala de creatividad / lluvia de ideas").
    /// Al tocar la pizarra se pega una nota adhesiva con una idea de proyecto. Sin visitante, cada tanto aparece una nota sola.
    /// Las notas entran con una escala suave (sin destellos) y, pasado el máximo, la más antigua se desvanece.
    /// </summary>
    public class MuroDeIdeas : RoomInteraction
    {
        public Transform board;            // objeto raíz de la utilería "muro_ideas" (escalado w x h x d, con BoxCollider)
        public Material noteMaterial;      // Unlit blanco; el color va por MaterialPropertyBlock
        public Font font;
        public int maxNotes = 12;
        public float idleSeconds = 11f;
        [TextArea] public string[] ideas;

        static readonly Color[] Colors =
        {
            new Color(1.00f, 0.90f, 0.45f), new Color(0.62f, 0.90f, 1.00f), new Color(1.00f, 0.70f, 0.62f),
            new Color(0.70f, 0.95f, 0.66f), new Color(0.88f, 0.76f, 1.00f),
        };

        class Note { public Transform t; public Renderer r; public TextMesh text; public float age, fade = -1f; public Color c; }
        readonly List<Note> notes = new List<Note>();
        MaterialPropertyBlock block;
        float idle;
        int nextIdea, nextColor;
        System.Random rnd = new System.Random(7);

        public override void Begin(Camera camera)
        {
            base.Begin(camera);
            block = new MaterialPropertyBlock();
            // Arranca con algunas notas puestas, para que se entienda qué es.
            if (board != null) for (int i = 0; i < 4; i++) AddAtLocal(new Vector2((float)rnd.NextDouble() * 0.8f - 0.4f, (float)rnd.NextDouble() * 0.5f - 0.15f), true);
        }

        public override void Tick(float dt, float calm, bool active)
        {
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                var n = notes[i];
                n.age += dt;
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(n.age / 0.4f));
                float a = 1f;
                if (n.fade >= 0f)
                {
                    n.fade += dt;
                    a = 1f - Mathf.Clamp01(n.fade / 1.2f);
                    if (a <= 0f) { Kill(n.t.gameObject); notes.RemoveAt(i); continue; }
                }
                n.t.localScale = Vector3.one * Mathf.Max(0.001f, grow);
                block.SetColor("_BaseColor", new Color(n.c.r, n.c.g, n.c.b, a));
                n.r.SetPropertyBlock(block);
                var tc = n.text.color; tc.a = a; n.text.color = tc;
            }
            if (active) { idle = 0f; return; }
            idle += dt * Mathf.Max(0.3f, calm);
            if (idle < idleSeconds || board == null) return;
            idle = 0f;
            AddAtLocal(new Vector2((float)rnd.NextDouble() * 0.8f - 0.4f, (float)rnd.NextDouble() * 0.55f - 0.2f), false);
        }

        public override bool OnTap(Ray ray)
        {
            RaycastHit hit;
            if (board == null || !Physics.Raycast(ray, out hit, 30f, ColisionRA.Recorrido)) return false;
            var tag = hit.collider.GetComponentInParent<PropTag>();
            if (tag == null || tag.transform != board) return false;
            Vector3 local = board.InverseTransformPoint(hit.point);
            AddAtLocal(new Vector2(local.x, local.y), false);
            return true;
        }

        /// <summary>Pega una nota en (x, y) del espacio local de la pizarra (−0,5..0,5). También lo usan las pruebas.</summary>
        public void AddAtLocal(Vector2 p, bool settled)
        {
            if (board == null || ideas == null || ideas.Length == 0) return;
            float x = Mathf.Clamp(p.x, -0.36f, 0.36f), y = Mathf.Clamp(p.y, -0.19f, 0.32f);
            // Cara frontal: la del lado de la sala (-Z local del modelo mira al recorrido; se elige la cara hacia la cámara de la sala).
            Vector3 center = new Vector3(bounds.x + bounds.y, 0f, bounds.z + bounds.w) * 0.5f;
            Vector3 roomCenter = LayoutSpace.ToWorld(center.x, center.z, 1.2f);
            Vector3 fwd = board.forward; if (Vector3.Dot(roomCenter - board.position, fwd) < 0f) fwd = -fwd;
            Vector3 surface = board.TransformPoint(new Vector3(x, y, 0f)) + fwd * (0.035f + notes.Count * 0.0004f);   // la superficie del modelo está en su plano central

            var go = new GameObject("Nota");
            go.transform.SetParent(transform, false);
            go.transform.position = surface;
            go.transform.rotation = Quaternion.LookRotation(-fwd, Vector3.up) * Quaternion.Euler(0f, 0f, (float)rnd.NextDouble() * 8f - 4f);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Kill(quad.GetComponent<Collider>());
            quad.transform.SetParent(go.transform, false);
            quad.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = noteMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var tgo = new GameObject("Texto");
            tgo.transform.SetParent(go.transform, false);
            tgo.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            var tm = tgo.AddComponent<TextMesh>();
            tm.font = font; tm.fontSize = 64; tm.characterSize = 0.026f / 6.4f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.12f, 0.13f, 0.16f, 1f);
            tm.text = Wrap(ideas[nextIdea % ideas.Length], 12);
            var tr = tgo.GetComponent<MeshRenderer>(); tr.sortingOrder = 1;
            if (font != null) tr.sharedMaterial = CentroInnovacion.Runtime.Texto3D.Material != null ? CentroInnovacion.Runtime.Texto3D.Material : font.material;
            nextIdea++;

            var n = new Note { t = go.transform, r = r, text = tm, c = Colors[nextColor++ % Colors.Length], age = settled ? 1f : 0f };
            notes.Add(n);
            int alive = 0;
            foreach (var o in notes) if (o.fade < 0f) alive++;
            for (int i = 0; i < notes.Count && alive > maxNotes; i++)
                if (notes[i].fade < 0f) { notes[i].fade = 0f; alive--; }
        }

        public int NoteCount { get { int c = 0; foreach (var n in notes) if (n.fade < 0f) c++; return c; } }

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }   // también corre en las pruebas de editor

        static string Wrap(string s, int width)
        {
            var words = s.Split(' ');
            var sb = new System.Text.StringBuilder();
            int line = 0;
            foreach (var w in words)
            {
                if (line > 0 && line + 1 + w.Length > width) { sb.Append('\n'); line = 0; }
                else if (line > 0) { sb.Append(' '); line++; }
                sb.Append(w); line += w.Length;
            }
            return sb.ToString();
        }
    }
}
