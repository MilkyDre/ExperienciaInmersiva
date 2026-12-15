using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Personas del coworking del 3er nivel (Hito 11), vistas desde el ágora por el patio de luz. Usan el mismo PersonRig
    /// que la gente del recorrido, pero quietas en su puesto y un piso más arriba. Quien está en la baranda saluda a quienes
    /// miran desde abajo cuando la cámara del recorrido está cerca, sin moverse de su lugar.
    /// </summary>
    public class CoworkingGente : MonoBehaviour
    {
        public Material baseMaterial;
        public float floorY = 3.5f;
        public Vector4[] spots;              // x, z de planta, rumbo (grados, como PersonPose) y actividad (int de Activity)
        public Vector2 railing;              // punto de planta de la baranda: si la cámara está cerca, quien está ahí saluda
        public float waveRadius = 5f;

        PersonRig[] rigs;

        void Start()
        {
            if (spots == null) return;
            rigs = new PersonRig[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject("Persona cowork " + i);
                go.transform.SetParent(transform, false);
                var rig = go.AddComponent<PersonRig>();
                var look = new PersonLook { adult = true, height = 1.62f + 0.08f * (i % 3), skin = i * 2 + 1, hair = i + 2, hairStyle = i, shirt = i * 3 + 2, pants = i + 1 };
                rig.Build(look, baseMaterial);
                rigs[i] = rig;
            }
        }

        void Update()
        {
            if (rigs == null) return;
            var cam = Camera.main;
            bool near = cam != null && Vector2.Distance(LayoutSpace.ToPlan(cam.transform.position), railing) < waveRadius;
            for (int i = 0; i < rigs.Length; i++)
            {
                var s = spots[i];
                var act = (Activity)(int)s.w;
                if (act == Activity.Idle && near && Vector2.Distance(new Vector2(s.x, s.y), railing) < 1.2f) act = Activity.Wave;
                rigs[i].Apply(new PersonPose { visible = true, x = s.x, z = s.y, headingDeg = s.z, walk = 0f, activity = act }, Time.deltaTime, Time.time + i * 0.7f);
                rigs[i].transform.position += Vector3.up * floorY;   // PersonRig pone a la persona en el piso del recorrido
            }
        }
    }
}
