using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sala 6, "Maqueta viva de la bahía". Una maqueta blanca con marea que sube y baja (un ciclo por minuto), botes que
    /// navegan y luces de ciudad. Al tocar la maqueta pasa de día a noche (transición de 4 s, más lenta con movimiento reducido).
    /// </summary>
    public class MaquetaViva : RoomInteraction
    {
        public Renderer water;             // plano de agua sobre la bahía
        public float waterBaseY = 0.78f;
        public float tideAmplitude = 0.012f;   // metros: ±1,2 cm
        public Light lamp;                 // foco sobre la maqueta
        public Color dayColor = new Color(1f, 0.97f, 0.9f), nightColor = new Color(0.35f, 0.45f, 0.85f);
        public float dayIntensity = 3.2f, nightIntensity = 1.1f;
        public Transform[] boats;
        public Vector3 boatCenter;         // mundo
        public Vector2 boatRadius = new Vector2(0.6f, 0.35f);
        public Transform[] cityLights;     // discos luminosos que se encienden de noche
        public Material glow;

        DayNight dn = new DayNight(true);
        float time;
        Renderer[] lightRenderers;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock mpb;

        public override void Begin(Camera camera)
        {
            base.Begin(camera);
            mpb = new MaterialPropertyBlock();
            lightRenderers = new Renderer[cityLights.Length];
            for (int i = 0; i < cityLights.Length; i++)
            {
                var q = GlowQuads.Create("Luz de ciudad", cityLights[i], glow, GlowQuads.Disc);
                q.transform.localPosition = Vector3.zero;
                q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = Vector3.one * 0.07f;
                lightRenderers[i] = q;
            }
        }

        public override bool OnTap(Ray ray)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 40f, ColisionRA.Recorrido)) return false;
            var tag = hit.collider.GetComponentInParent<PropTag>();
            if (tag == null || tag.kind != "maqueta") return false;
            // Con una transición en curso el toque no hace nada: así nunca hay más de un cambio cada 4 s.
            if (dn.Value > 0.001f && dn.Value < 0.999f) return true;
            dn.Toggle();
            if (Say != null) Say(dn.NightTarget ? "Cae la noche en la bahía" : "Amanece en la bahía");
            return true;
        }

        public override void Tick(float dt, float calm, bool active)
        {
            time += dt * calm;
            dn.Tick(dt, calm);

            float tide = TideModel.Level(time);
            if (water != null)
            {
                var p = water.transform.position; p.y = waterBaseY + (tide - 0.5f) * 2f * tideAmplitude; water.transform.position = p;
                float v = dn.Value;
                mpb.SetColor(BaseColor, Color.Lerp(new Color(0.55f, 0.78f, 0.95f, 0.8f), new Color(0.06f, 0.12f, 0.3f, 0.9f), v));
                water.SetPropertyBlock(mpb);
            }
            if (lamp != null)
            {
                lamp.color = Color.Lerp(dayColor, nightColor, dn.Value);
                lamp.intensity = Mathf.Lerp(dayIntensity, nightIntensity, dn.Value);
            }
            for (int i = 0; i < boats.Length; i++)
            {
                float a = time * (0.10f + 0.03f * i) + i * 2.1f;
                var pos = boatCenter + new Vector3(Mathf.Cos(a) * boatRadius.x * (1f - 0.2f * i), 0f, Mathf.Sin(a) * boatRadius.y * (1f - 0.2f * i));
                pos.y = water != null ? water.transform.position.y + 0.012f : boatCenter.y;
                boats[i].position = pos;
                var tangent = new Vector3(-Mathf.Sin(a) * boatRadius.x, 0f, Mathf.Cos(a) * boatRadius.y);
                if (tangent.sqrMagnitude > 1e-4f) boats[i].rotation = Quaternion.LookRotation(tangent);
            }
            for (int i = 0; i < lightRenderers.Length; i++)
            {
                float flick = 0.9f + 0.1f * Mathf.Sin(time * 0.9f + i * 1.7f);   // titileo lento (< 0,2 Hz)
                GlowQuads.Set(lightRenderers[i], new Color(1f, 0.8f, 0.45f, dn.Value), 2.4f * flick, 0f, GlowQuads.Disc);
            }
        }
    }
}
