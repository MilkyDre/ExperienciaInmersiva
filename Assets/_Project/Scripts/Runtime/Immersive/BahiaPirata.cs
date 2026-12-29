using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sala 5, "Bahía pirata". Tocar las paredes lanza ondas de luz; tocar un barril suelta una ráfaga de monedas;
    /// tocar el cofre hace aparecer un fantasma holográfico (efecto Pepper's ghost) que se desvanece solo.
    /// Límites (ImmersiveSafety): una onda cada 0,4 s como máximo, 40 monedas vivas, el fantasma entra y sale en 1,5 s.
    /// </summary>
    public class BahiaPirata : RoomInteraction
    {
        public Material glow;          // Inmersivo/Brillo
        public Material coinMaterial;  // Unlit dorado
        public Material ghostMaterial; // Inmersivo/Brillo (modo fantasma)
        public Transform chest;        // el cofre (para ubicar el fantasma)
        public Mesh ghostMesh;         // figura de Blender (holo_drake); sin ella queda el fantasma simple de cápsulas
        [TextArea] public string ghostCaption;
        public float floorY = 0f;

        class Ripple { public Renderer r; public float t = -1f; }
        class Coin { public Transform t; public Vector3 v; public float life = -1f; }

        readonly Ripple[] ripples = new Ripple[6];
        Coin[] coins;
        Transform ghost; Renderer[] ghostParts; Renderer ghostPool;
        HoloFigure drake;
        float lastRipple = -10f, ghostT = -1f, sway;
        int nextRipple, nextCoin;

        public override void Begin(Camera camera)
        {
            base.Begin(camera);
            for (int i = 0; i < ripples.Length; i++)
            {
                var q = GlowQuads.Create("Onda", transform, glow, GlowQuads.Ring);
                q.gameObject.SetActive(false);
                ripples[i] = new Ripple { r = q };
            }
            coins = new Coin[ImmersiveSafety.MaxCoins];
            for (int i = 0; i < coins.Length; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                c.name = "Moneda";
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(transform, false);
                c.transform.localScale = new Vector3(0.07f, 0.008f, 0.07f);
                c.GetComponent<Renderer>().sharedMaterial = coinMaterial;
                c.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                c.SetActive(false);
                coins[i] = new Coin { t = c.transform };
            }
            BuildGhost();
        }

        void BuildGhost()
        {
            if (ghostMesh != null)
            {
                drake = HoloFigure.Create("Holograma Drake", transform, ghostMesh, ghostMaterial, 0.85f, new Color(0.45f, 0.95f, 1f, 0.8f), false);
                return;
            }
            var g = new GameObject("Fantasma"); g.transform.SetParent(transform, false);
            ghost = g.transform;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule); body.name = "Cuerpo";
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere); head.name = "Cabeza";
            var skirt = GameObject.CreatePrimitive(PrimitiveType.Cylinder); skirt.name = "Manto";
            body.transform.SetParent(ghost, false); head.transform.SetParent(ghost, false); skirt.transform.SetParent(ghost, false);
            body.transform.localPosition = new Vector3(0f, 0.25f, 0f); body.transform.localScale = new Vector3(0.34f, 0.3f, 0.3f);
            head.transform.localPosition = new Vector3(0f, 0.62f, 0f); head.transform.localScale = Vector3.one * 0.26f;
            skirt.transform.localPosition = new Vector3(0f, 0.0f, 0f); skirt.transform.localScale = new Vector3(0.46f, 0.12f, 0.46f);
            var parts = new System.Collections.Generic.List<Renderer>();
            foreach (var go in new[] { body, head, skirt })
            {
                Destroy(go.GetComponent<Collider>());
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = ghostMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                parts.Add(r);
            }
            // Ojos: dos puntos luminosos que siempre miran al visitante.
            foreach (float s in new[] { -1f, 1f })
            {
                var eye = GlowQuads.Create("Ojo", ghost, glow, GlowQuads.Disc);
                eye.transform.localPosition = new Vector3(s * 0.05f, 0.64f, 0f);
                eye.transform.localScale = Vector3.one * 0.06f;
                GlowQuads.Set(eye, new Color(0.7f, 1f, 1f, 1f), 3f, 0f, GlowQuads.Disc);
            }
            ghostParts = parts.ToArray();
            ghost.gameObject.SetActive(false);
        }

        public override bool OnTap(Ray ray)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 40f, ColisionRA.Recorrido)) return false;
            var tag = hit.collider.GetComponentInParent<PropTag>();
            if (tag != null && tag.kind == "barril") { Burst(hit.collider.bounds.center + Vector3.up * hit.collider.bounds.extents.y); return true; }
            if (tag != null && tag.kind == "cofre") { WakeGhost(); return true; }
            if (!InsideRoom(hit.point)) return false;
            if (Mathf.Abs(hit.normal.y) < 0.6f) { LaunchRipple(hit.point, hit.normal); return true; }   // pared
            return false;                                                                          // piso: que camine
        }

        /// <summary>Despierta al capitán del cofre (también lo usan las pruebas).</summary>
        public void WakeGhost()
        {
            if (drake != null && chest != null)
            {
                drake.Show(chest.position + Vector3.up * (chest.lossyScale.y * 0.5f + 0.05f));
                if (Say != null && !string.IsNullOrEmpty(ghostCaption)) Say(ghostCaption);
            }
            else ghostT = 0f;
        }

        void LaunchRipple(Vector3 point, Vector3 normal)
        {
            if (Time.time - lastRipple < ImmersiveSafety.MinSecondsBetweenRipples) return;
            lastRipple = Time.time;
            var rp = ripples[nextRipple]; nextRipple = (nextRipple + 1) % ripples.Length;
            rp.t = 0f;
            rp.r.gameObject.SetActive(true);
            rp.r.transform.position = point + normal * 0.02f;
            rp.r.transform.rotation = Quaternion.LookRotation(normal);
            rp.r.transform.localScale = Vector3.one * 2.4f;
        }

        void Burst(Vector3 from)
        {
            for (int i = 0; i < ImmersiveSafety.CoinsPerBurst; i++)
            {
                var c = coins[nextCoin]; nextCoin = (nextCoin + 1) % coins.Length;
                c.life = 0f;
                c.t.gameObject.SetActive(true);
                c.t.position = from + Random.insideUnitSphere * 0.08f;
                c.t.localScale = new Vector3(0.07f, 0.008f, 0.07f);
                var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * 0.6f + 0.5f;
                c.v = dir * Random.Range(1.0f, 1.9f);
            }
        }

        public override void Tick(float dt, float calm, bool active)
        {
            if (glow == null) return;
            foreach (var rp in ripples)
            {
                if (rp.t < 0f) continue;
                rp.t += dt * calm;
                float k = rp.t / ImmersiveSafety.RippleSeconds;
                if (k >= 1f) { rp.t = -1f; rp.r.gameObject.SetActive(false); continue; }
                GlowQuads.Set(rp.r, new Color(0.4f, 0.85f, 1f, 1f), 2.2f, k, GlowQuads.Ring);
            }

            foreach (var c in coins)
            {
                if (c.life < 0f) continue;
                c.life += dt;
                c.v += Vector3.down * 4.5f * dt;
                c.t.position += c.v * dt;
                if (c.t.position.y < floorY + 0.01f && c.v.y < 0f)
                {
                    var pos = c.t.position; pos.y = floorY + 0.01f; c.t.position = pos;
                    c.v = new Vector3(c.v.x * 0.4f, -c.v.y * 0.3f, c.v.z * 0.4f);
                    if (c.v.y < 0.2f) c.v = Vector3.zero;
                }
                c.t.Rotate(c.v.sqrMagnitude > 0.01f ? 360f * dt * calm : 0f, 0f, 0f);
                float left = ImmersiveSafety.CoinLifeSeconds - c.life;
                if (left < 1f) c.t.localScale = new Vector3(0.07f, 0.008f, 0.07f) * Mathf.Max(0f, left);
                if (left <= 0f) { c.life = -1f; c.t.gameObject.SetActive(false); }
            }

            if (drake != null) drake.Tick(dt, calm, cam);
            if (ghostT >= 0f && chest != null && ghost != null)
            {
                ghostT += dt;
                float fade = ImmersiveSafety.HologramFadeSeconds, stay = ImmersiveSafety.HologramStaySeconds;
                float a = Mathf.Clamp01(ghostT / fade) * Mathf.Clamp01((fade + stay + fade - ghostT) / fade);
                if (ghostT >= fade + stay + fade) { ghostT = -1f; ghost.gameObject.SetActive(false); return; }
                ghost.gameObject.SetActive(true);
                sway += dt * calm;
                Vector3 basePos = chest.position + Vector3.up * (0.55f + 0.04f * Mathf.Sin(sway * 1.3f));
                ghost.position = basePos;
                if (cam != null) { var look = cam.transform.position - ghost.position; look.y = 0f; if (look.sqrMagnitude > 0.01f) ghost.rotation = Quaternion.LookRotation(look); }
                foreach (var r in ghostParts) GlowQuads.Set(r, new Color(0.45f, 0.95f, 1f, a * 0.8f), 1.6f, 0f, GlowQuads.Ghost);
            }
        }
    }
}
