using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Sala 8, "Bajo el mar". Un cardumen nada por la sala (el piso es el fondo marino); al tocar el piso o las pantallas
    /// los peces cercanos se alejan nadando. La lógica (FishSchool) está en Core y se prueba con .NET.
    /// </summary>
    public class BajoElMar : RoomInteraction
    {
        public Material fishMaterial;   // Unlit
        public int fishCount = 36;
        public int seed = 8;

        FishSchool school;
        Transform[] fish;
        MaterialPropertyBlock mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public override void Begin(Camera camera)
        {
            base.Begin(camera);
            // El volumen donde nadan: la sala menos 0,6 m de cada muro; entre 0,3 y 2,4 m de altura.
            school = new FishSchool(fishCount, bounds.x + 0.6f, bounds.y - 0.6f, bounds.z + 0.6f, bounds.w - 0.6f, 0.3f, 2.4f, seed);
            fish = new Transform[fishCount];
            mpb = new MaterialPropertyBlock();
            var rnd = new System.Random(seed);
            Color[] palette = { new Color(1f, 0.55f, 0.15f), new Color(0.35f, 0.8f, 1f), new Color(1f, 0.85f, 0.25f), new Color(0.9f, 0.4f, 0.7f), new Color(0.5f, 1f, 0.7f) };
            for (int i = 0; i < fishCount; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Pez";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                float s = 0.8f + 0.5f * (float)rnd.NextDouble();
                go.transform.localScale = new Vector3(0.05f, 0.09f, 0.22f) * s;
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = fishMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mpb.SetColor(BaseColor, palette[rnd.Next(palette.Length)]);
                r.SetPropertyBlock(mpb);
                fish[i] = go.transform;
            }
            Place();
        }

        public override bool OnTap(Ray ray)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 40f)) return false;
            if (!InsideRoom(hit.point)) return false;
            Vector2 p = LayoutSpace.ToPlan(hit.point);
            // Tocar el piso o una pantalla asusta a los peces cercanos a ese punto. Si no hay ninguno cerca, el toque sigue su curso (caminar).
            return school.Scare(p.x, p.y) > 0;
        }

        public override void Tick(float dt, float calm, bool active)
        {
            if (school == null) return;
            school.Update(dt, calm);
            Place();
        }

        void Place()
        {
            for (int i = 0; i < fish.Length; i++)
            {
                fish[i].position = LayoutSpace.ToWorld(school.X[i], school.Z[i], school.Y[i]);
                float h = school.Heading[i] * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h));   // planta -> mundo: Z invertida
                fish[i].rotation = Quaternion.LookRotation(dir);
            }
        }
    }
}
