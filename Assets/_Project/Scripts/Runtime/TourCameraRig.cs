using CentroInnovacion.Core;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace CentroInnovacion
{
    /// <summary>
    /// Cámara del recorrido guiado: Cinemachine 3 con Spline Dolly sobre la trayectoria calculada en Core.
    /// La distancia sobre la trayectoria la decide TourFlow; aquí solo se aplica (con un suavizado corto).
    /// Si useCinemachine = false, mueve la cámara directamente con la misma trayectoria (plan B).
    /// </summary>
    public class TourCameraRig : MonoBehaviour
    {
        public Camera cam;
        public float eyeHeight = 1.55f;
        public float lookAhead = 3f;
        public bool useCinemachine = true;

        TourPath path;
        Transform lookTarget;
        CinemachineCamera vcam;
        CinemachineSplineDolly dolly;
        CinemachineBrain brain;
        float shown, vel;

        public SplineContainer Container { get; private set; }

        public void Setup(TourPath tourPath)
        {
            path = tourPath;
            lookTarget = new GameObject("TourLookTarget").transform;
            lookTarget.SetParent(transform, false);

            // Spline en el mundo (Z invertido, ver LayoutSpace). Tangentes lineales: la curva suave ya viene de Core.
            var go = new GameObject("TourSpline");
            go.transform.SetParent(transform, false);
            Container = go.AddComponent<SplineContainer>();
            var spline = new Spline();
            for (int i = 0; i < path.xs.Length; i++)
            {
                Vector3 w = LayoutSpace.ToWorld(path.xs[i], path.zs[i]);
                spline.Add(new BezierKnot(new float3(w.x, w.y, w.z)), TangentMode.Linear);
            }
            Container.Spline = spline;

            if (useCinemachine)
            {
                var vgo = new GameObject("TourVCam");
                vgo.transform.SetParent(transform, false);
                vcam = vgo.AddComponent<CinemachineCamera>();
                var lens = vcam.Lens; lens.FieldOfView = 65f; lens.NearClipPlane = 0.1f; vcam.Lens = lens;
                dolly = vgo.AddComponent<CinemachineSplineDolly>();
                dolly.Spline = Container;
                dolly.PositionUnits = PathIndexUnit.Distance;
                dolly.SplineOffset = new Vector3(0f, eyeHeight, 0f);
                var composer = vgo.AddComponent<CinemachineRotationComposer>();
                composer.Damping = new Vector2(0.6f, 0.6f);
                vcam.Target = new CameraTarget { LookAtTarget = lookTarget };
                brain = cam.GetComponent<CinemachineBrain>();
                if (brain == null) brain = cam.gameObject.AddComponent<CinemachineBrain>();
            }
        }

        /// <summary>Entrega o recupera el control de la cámara principal (la exploración libre la maneja a mano).</summary>
        public void SetActive(bool active)
        {
            if (brain != null) brain.enabled = active;
            if (vcam != null) vcam.enabled = active;
            if (active) shown = float.MaxValue;   // fuerza un corte limpio en el próximo Apply
        }

        public void Apply(TourFlow flow)
        {
            float d = flow.Distance;
            bool cut = Mathf.Abs(d - shown) > 2.5f;   // salto bajo fundido: sin suavizado
            shown = cut ? d : Mathf.SmoothDamp(shown, d, ref vel, 0.12f);
            if (cut) vel = 0f;

            float lookD = Mathf.Clamp(shown + flow.Direction * lookAhead, 0f, path.Length);
            float lx, lz;
            path.Sample(lookD, out lx, out lz);
            lookTarget.position = LayoutSpace.ToWorld(lx, lz, eyeHeight - 0.05f);

            if (useCinemachine)
            {
                dolly.CameraPosition = shown;
                if (cut) vcam.PreviousStateIsValid = false;   // la cámara no "gira" desde la sala anterior
            }
            else
            {
                float px, pz;
                path.Sample(shown, out px, out pz);
                var pos = LayoutSpace.ToWorld(px, pz, eyeHeight);
                var rot = Quaternion.LookRotation(lookTarget.position - pos, Vector3.up);
                cam.transform.position = pos;
                cam.transform.rotation = cut ? rot : Quaternion.Slerp(cam.transform.rotation, rot, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
        }
    }
}
