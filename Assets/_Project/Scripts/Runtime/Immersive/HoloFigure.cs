using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Una figura holográfica (malla hecha en Blender, tools/blender/hologramas.py) con el shader Inmersivo/Brillo en modo
    /// fantasma: sube desde su base mientras aparece, flota, mira al visitante (o gira despacio) y se desvanece sola.
    /// Tiempos de ImmersiveSafety: aparece y se va en HologramFadeSeconds y se queda HologramStaySeconds.
    /// </summary>
    public class HoloFigure
    {
        public readonly Transform root;
        readonly Renderer renderer;
        readonly Color color;
        readonly bool spin;
        float t = -1f, sway, yaw;
        Vector3 basePos;

        public bool Visible { get { return t >= 0f; } }

        HoloFigure(Transform root, Renderer renderer, Color color, bool spin)
        {
            this.root = root; this.renderer = renderer; this.color = color; this.spin = spin;
        }

        public static HoloFigure Create(string name, Transform parent, Mesh mesh, Material ghost, float scale, Color color, bool spin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = ghost;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return new HoloFigure(go.transform, r, color, spin);
        }

        /// <summary>Empieza a aparecer sobre basePos (punto del mundo donde quedan los pies). Si ya estaba, vuelve a empezar.</summary>
        public void Show(Vector3 basePos)
        {
            this.basePos = basePos;
            if (t < 0f || t > ImmersiveSafety.HologramFadeSeconds) t = 0f;
            root.gameObject.SetActive(true);
        }

        public void Hide() { t = -1f; root.gameObject.SetActive(false); }

        // Keep the exhibit visible while a visitor is in its room, without restarting its fade every frame.
        public void Present(Vector3 position)
        {
            basePos = position;
            if (!Visible) Show(position);
            if (t > ImmersiveSafety.HologramFadeSeconds) t = ImmersiveSafety.HologramFadeSeconds;
        }

        public void Tick(float dt, float calm, Camera cam)
        {
            if (t < 0f) return;
            t += dt;
            float fade = ImmersiveSafety.HologramFadeSeconds, stay = ImmersiveSafety.HologramStaySeconds;
            if (t >= fade + stay + fade) { Hide(); return; }
            float a = Mathf.Clamp01(t / fade) * Mathf.Clamp01((fade + stay + fade - t) / fade);
            sway += dt * calm;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fade));
            root.position = basePos + Vector3.up * (0.12f * (rise - 1f) + 0.03f * Mathf.Sin(sway * 1.3f));

            if (spin)
            {
                yaw += dt * calm * 20f;                                    // 20°/s: se ve por todos lados, sin marear
                root.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else if (cam != null)
            {
                var look = cam.transform.position - root.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-3f * dt));
            }
            GlowQuads.Set(renderer, new Color(color.r, color.g, color.b, a * color.a), 1.6f, 0f, GlowQuads.Ghost);
        }
    }
}
