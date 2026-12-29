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
        public Material fishMaterial;   // Unlit: cada especie hace una copia con su textura
        public int fishCount = 36;
        public int seed = 8;
        public float floorY;

        FishSchool school;
        Transform[] fish, tails;
        float[] phase, freq;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public override void Begin(Camera camera)
        {
            base.Begin(camera);
            // El volumen donde nadan: la sala menos 0,6 m de cada muro; entre 0,3 y 2,4 m de altura.
            school = new FishSchool(fishCount, bounds.x + 0.6f, bounds.y - 0.6f, bounds.z + 0.6f, bounds.w - 0.6f, 0.3f, 2.4f, seed);
            fish = new Transform[fishCount]; tails = new Transform[fishCount];
            phase = new float[fishCount]; freq = new float[fishCount];
            var rnd = new System.Random(seed);

            // Una malla y un material por especie (cuerpo con aletas + cola aparte que se mueve al nadar).
            int n = FishMesh.Todas.Length;
            var bodies = new Mesh[n]; var tailMeshes = new Mesh[n]; var mats = new Material[n];
            for (int k = 0; k < n; k++)
            {
                var e = FishMesh.Todas[k];
                bodies[k] = FishMesh.Body(e); tailMeshes[k] = FishMesh.Tail(e);
                mats[k] = new Material(fishMaterial) { name = "Pez_" + e };
                mats[k].SetTexture(BaseMap, FishMesh.Texture(e));
                mats[k].SetColor(BaseColor, Color.white);
            }
            // Cardúmenes: varias del mismo tipo juntas se ven más naturales que una mezcla al azar.
            float[] largo = { 0.3f, 0.2f, 0.32f, 0.2f, 0.12f };   // metros, por especie
            for (int i = 0; i < fishCount; i++)
            {
                int k = (i * n) / fishCount;
                var go = new GameObject("Pez_" + FishMesh.Todas[k]);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = bodies[k];
                Setup(go.AddComponent<MeshRenderer>(), mats[k]);
                float s = largo[k] * (0.85f + 0.3f * (float)rnd.NextDouble());
                go.transform.localScale = Vector3.one * s;

                var tail = new GameObject("Cola");
                tail.transform.SetParent(go.transform, false);
                tail.transform.localPosition = new Vector3(0f, 0f, -0.5f);
                tail.AddComponent<MeshFilter>().sharedMesh = tailMeshes[k];
                Setup(tail.AddComponent<MeshRenderer>(), mats[k]);

                fish[i] = go.transform; tails[i] = tail.transform;
                phase[i] = (float)rnd.NextDouble() * Mathf.PI * 2f;
                freq[i] = 2.2f + 1.2f * (float)rnd.NextDouble() + (k == 4 ? 1.5f : 0f);   // los chicos aletean más rápido
            }
            Place(0f, 0f);
        }

        static void Setup(MeshRenderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public override bool OnTap(Ray ray)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 40f, ColisionRA.Recorrido)) return false;
            if (!InsideRoom(hit.point)) return false;
            Vector2 p = LayoutSpace.ToPlan(hit.point);
            // Tocar el piso o una pantalla asusta a los peces cercanos a ese punto. Si no hay ninguno cerca, el toque sigue su curso (caminar).
            return school.Scare(p.x, p.y) > 0;
        }

        public override void Tick(float dt, float calm, bool active)
        {
            if (school == null) return;
            school.Update(dt, calm);
            Place(dt, calm);
        }

        void Place(float dt, float calm)
        {
            // Aleteo: la cola oscila y el cuerpo responde un poco al revés (más lento en modo calma).
            float slow = 1f - 0.5f * Mathf.Clamp01(calm);
            for (int i = 0; i < fish.Length; i++)
            {
                phase[i] += dt * freq[i] * slow * Mathf.PI * 2f;
                fish[i].position = LayoutSpace.ToWorld(school.X[i], school.Z[i], floorY + school.Y[i]);
                float h = school.Heading[i] * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h));   // planta -> mundo: Z invertida
                fish[i].rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, -5f * Mathf.Sin(phase[i] - 0.7f), 0f);
                tails[i].localRotation = Quaternion.Euler(0f, 26f * Mathf.Sin(phase[i]), 0f);
            }
        }
    }
}
