using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sala 1, "Galería holográfica". Cada pedestal guarda un holograma: al tocarlo aparece la figura (el corsario Drake,
    /// una guía del centro, el galeón de Drake) con un texto breve. Sin visitante, los pedestales se encienden solos de
    /// vez en cuando para llamar la atención (modo atracción).
    /// </summary>
    public class GaleriaHolografica : RoomInteraction
    {
        public Material ghostMaterial;     // Inmersivo/Brillo (modo fantasma)
        public Material glow;              // Inmersivo/Brillo (disco bajo la figura)
        public Transform[] pedestals;      // en el mismo orden que figures y captions
        public Mesh[] figures;
        public float[] scales;
        public bool[] spins;
        [TextArea] public string[] captions;
        public float idleSeconds = 14f;    // sin visitante: cada cuánto se enciende un pedestal solo

        HoloFigure[] holos;
        Renderer[] discs;
        float idle, pulse;
        int nextIdle;

        static readonly Color Cyan = new Color(0.45f, 0.95f, 1f, 0.85f);

        public override void Begin(Camera camera)
        {
            base.Begin(camera);
            int n = pedestals != null ? pedestals.Length : 0;
            holos = new HoloFigure[n];
            discs = new Renderer[n];
            for (int i = 0; i < n; i++)
            {
                if (pedestals[i] == null || figures == null || i >= figures.Length || figures[i] == null) continue;
                float s = scales != null && i < scales.Length ? scales[i] : 1f;
                bool sp = spins != null && i < spins.Length && spins[i];
                holos[i] = HoloFigure.Create("Holograma " + figures[i].name, transform, figures[i], ghostMaterial, s, Cyan, sp);
                var d = GlowQuads.Create("Luz del pedestal", transform, glow, GlowQuads.Disc);
                d.transform.position = Top(i) + Vector3.up * 0.004f;
                d.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                d.transform.localScale = Vector3.one * 0.5f;
                discs[i] = d;
            }
        }

        Vector3 Top(int i)
        {
            var p = pedestals[i];
            return p.position + Vector3.up * (p.lossyScale.y * 0.5f);   // el objeto raíz de la utilería está a media altura
        }

        public override void Tick(float dt, float calm, bool active)
        {
            if (holos == null) return;
            pulse += dt * calm;
            bool any = false;
            for (int i = 0; i < holos.Length; i++)
            {
                if (holos[i] == null) continue;
                if (active) holos[i].Present(Top(i));
                holos[i].Tick(dt, calm, cam);
                any |= holos[i].Visible;
                float glowA = holos[i].Visible ? 0.9f : 0.35f + 0.15f * Mathf.Sin(pulse * 1.2f + i);
                GlowQuads.Set(discs[i], new Color(0.45f, 0.95f, 1f, glowA), 1.4f, 0f, GlowQuads.Disc);
            }

            if (active || any) { idle = 0f; return; }
            idle += dt;
            if (idle < idleSeconds) return;
            idle = 0f;
            for (int k = 0; k < holos.Length; k++)
            {
                int i = (nextIdle + k) % holos.Length;
                if (holos[i] == null) continue;
                holos[i].Show(Top(i));
                nextIdle = i + 1;
                break;
            }
        }

        public override bool OnTap(Ray ray)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 40f, ColisionRA.Recorrido)) return false;
            var tag = hit.collider.GetComponentInParent<PropTag>();
            if (tag == null || tag.kind != "pedestal_holo") return false;
            int i = System.Array.IndexOf(pedestals, tag.transform);
            if (i < 0 || holos[i] == null) return false;
            Show(i);
            return true;
        }

        /// <summary>Enciende el holograma del pedestal i y muestra su texto (también lo usan las pruebas).</summary>
        public void Show(int i)
        {
            if (holos == null || i < 0 || i >= holos.Length || holos[i] == null) return;
            holos[i].Show(Top(i));
            if (Say != null && captions != null && i < captions.Length && !string.IsNullOrEmpty(captions[i])) Say(captions[i]);
        }
    }
}
