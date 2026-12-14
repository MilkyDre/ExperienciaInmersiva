using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion.Runtime
{
    /// <summary>
    /// Cartelería digital de una pantalla de pared: pasa por las diapositivas de ScreenCatalog con un fundido suave.
    /// Nada parpadea: cada diapositiva dura ScreenCatalog.HoldSeconds y el texto entra y sale en ScreenCatalog.FadeSeconds
    /// (el cambio más rápido de brillo es 1 / 1,5 s ≈ 0,67 Hz, muy por debajo del límite de 3 por segundo).
    /// El modo calma baja la exposición de toda la imagen, así que estas pantallas se atenúan solas.
    /// </summary>
    public class PantallaMural : MonoBehaviour
    {
        public string content;
        public float phase;            // desfase en segundos para que no cambien todas a la vez
        public float width = 2f, height = 1.125f;
        public TextMesh title, line;
        public Renderer accentBar;

        // Mismos índices que ScreenSlide.accent (ScreenCatalog.AccentCount = 5): turquesa, azul, verde, ámbar, violeta.
        static readonly Color[] Accents =
        {
            new Color(0.20f, 0.82f, 0.86f), new Color(0.35f, 0.62f, 1.00f), new Color(0.40f, 0.85f, 0.55f),
            new Color(1.00f, 0.72f, 0.28f), new Color(0.72f, 0.52f, 1.00f),
        };

        ScreenSlide[] slides;
        float clock;
        int shown = -1;
        MaterialPropertyBlock block;

        void Start()
        {
            slides = ScreenCatalog.Has(content) ? ScreenCatalog.Get(content) : null;
            clock = phase;
            block = new MaterialPropertyBlock();
            if (slides == null) enabled = false;
        }

        void Update()
        {
            if (slides == null) return;
            float fade = ScreenCatalog.FadeSeconds, cycle = ScreenCatalog.HoldSeconds + fade;
            clock += Time.deltaTime;
            float c = Mathf.Repeat(clock, cycle * slides.Length);
            int i = Mathf.Clamp((int)(c / cycle), 0, slides.Length - 1);
            float local = c - i * cycle;

            if (i != shown) { Show(slides[i]); shown = i; }

            // Entra en los primeros "fade" segundos y sale en los últimos; en medio queda fija.
            float a = Mathf.Min(Mathf.SmoothStep(0f, 1f, local / fade), Mathf.SmoothStep(0f, 1f, (cycle - local) / fade));
            SetAlpha(title, a);
            SetAlpha(line, a * 0.85f);
            if (accentBar != null)
            {
                Color ac = Accents[Mathf.Clamp(slides[i].accent, 0, Accents.Length - 1)];
                block.SetColor("_BaseColor", Color.Lerp(new Color(0.05f, 0.08f, 0.12f), ac, a));
                accentBar.SetPropertyBlock(block);
            }
        }

        void Show(ScreenSlide s)
        {
            Color ac = Accents[Mathf.Clamp(s.accent, 0, Accents.Length - 1)];
            Fit(title, s.title, height * 0.115f, width * 0.88f);
            Fit(line, s.line, height * 0.062f, width * 0.88f);
            title.color = new Color(1f, 1f, 1f, 0f);
            line.color = new Color(ac.r * 0.4f + 0.6f, ac.g * 0.4f + 0.6f, ac.b * 0.4f + 0.6f, 0f);
        }

        // Tamaño del texto según el alto de la pantalla; si el texto no cabe a lo ancho, se reduce.
        static void Fit(TextMesh tm, string text, float letterHeight, float maxWidth)
        {
            tm.text = text;
            tm.fontSize = 64;
            const float averageAdvance = 0.52f;   // ancho medio de una letra respecto de su alto
            float estimated = text.Length * letterHeight * averageAdvance;
            float h = estimated > maxWidth ? letterHeight * maxWidth / estimated : letterHeight;
            tm.characterSize = h / 6.4f;          // con fontSize 64, characterSize * 6,4 ≈ alto de letra en metros
        }

        static void SetAlpha(TextMesh tm, float a)
        {
            var col = tm.color; col.a = a; tm.color = col;
        }
    }
}
