using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Grupos de 4 o 5 niños con una guía que recorren la ruta del centro y se detienen a hacer algo en cada sala.
    /// El calendario y las posiciones salen de Core (PeoplePlanner/PeopleSim, probado con .NET); aquí solo se dibujan.
    /// Con "reducir movimiento" el tiempo de la gente corre al 35 %. Quien queda a menos de 0,7 m de la cámara se oculta.
    /// </summary>
    public class PeopleManager : MonoBehaviour
    {
        public TextAsset propsJson;
        public Material baseMaterial;           // URP/Lit; el color de cada parte va en un MaterialPropertyBlock
        public int groups = 3;
        public float startOffsetSeconds = 70f;  // al iniciar ya hay gente en las primeras salas
        public float hideNearCamera = 0.7f;

        PeoplePlan plan;
        TourPath path;
        Camera cam;
        float time;
        readonly List<PersonRig> rigs = new List<PersonRig>();
        readonly List<int[]> ids = new List<int[]>();

        public PeoplePlan Plan { get { return plan; } }

        public void Setup(LayoutDto layout, TourPath tourPath, Camera camera)
        {
            foreach (var rig in rigs) if (rig != null) Destroy(rig.gameObject);
            rigs.Clear(); ids.Clear();
            path = tourPath; cam = camera;
            var props = JsonUtility.FromJson<PropsFile>(propsJson.text);
            plan = PeoplePlanner.Plan(layout, path, props, groups);
            time = PeopleSim.OccupiedStartTime(plan, path, startOffsetSeconds);
            foreach (var i in PeopleValidator.Validate(layout, path, props, plan))
                if (i.Severity == Severity.Error) Debug.LogError("[Personas] " + i);

            foreach (var g in plan.groups)
                for (int m = 0; m < g.members.Count; m++)
                {
                    var go = new GameObject("Persona g" + g.id + " " + (g.members[m].look.adult ? "guía" : "niño " + m));
                    go.transform.SetParent(transform, false);
                    var rig = go.AddComponent<PersonRig>();
                    rig.Build(g.members[m].look, baseMaterial);
                    go.SetActive(false);
                    rigs.Add(rig); ids.Add(new[] { g.id, m });
                }
            Tick(0f, false);
        }

        public void Tick(float dt, bool reduceMotion)
        {
            if (plan == null) return;
            float calm = reduceMotion ? BarcoSafety.CalmFactor : 1f;
            float sdt = dt * calm;
            time += sdt;
            Vector3 cp = cam != null ? cam.transform.position : Vector3.zero;
            for (int i = 0; i < rigs.Count; i++)
            {
                var pose = PeopleSim.Pose(plan, path, ids[i][0], ids[i][1], time);
                bool show = pose.visible;
                if (show)
                {
                    var p = LayoutSpace.ToWorld(pose.x, pose.z);
                    if ((new Vector2(p.x, p.z) - new Vector2(cp.x, cp.z)).magnitude < hideNearCamera) show = false;
                }
                if (rigs[i].gameObject.activeSelf != show) rigs[i].gameObject.SetActive(show);
                if (show) rigs[i].Apply(pose, sdt, time + ids[i][0] * 1.7f + ids[i][1] * 0.63f);
            }
        }
    }
}
