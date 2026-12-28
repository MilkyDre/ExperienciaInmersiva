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
        float lookBlend;   // 0 = mira por la trayectoria, 1 = mira hacia el punto de la sala (p. ej. la pantalla del barco)

        public SplineContainer Container { get; private set; }

        public void Setup(TourPath tourPath)
        {
            path = tourPath;
            if (path.floors != null) useCinemachine = false;   // varios pisos: el dolly mediría el salto entre losas como camino
            lookTarget = new GameObject("TourLookTarget").transform;
            lookTarget.SetParent(transform, false);

            // Spline en el mundo (Z invertido, ver LayoutSpace). Tangentes lineales: la curva suave ya viene de Core.
            var go = new GameObject("TourSpline");
            go.transform.SetParent(transform, false);
            Container = go.AddComponent<SplineContainer>();
            var spline = new Spline();
            for (int i = 0; i < path.xs.Length; i++)
            {
                Vector3 w = LayoutSpace.ToWorld(path.xs[i], path.zs[i], path.ys != null ? path.ys[i] : 0f);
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
                // En Cinemachine 3 LookAtTarget solo se usa con CustomLookAtTarget = true; sin eso la cámara no gira nunca.
                vcam.Target = new CameraTarget { LookAtTarget = lookTarget, CustomLookAtTarget = true };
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
            // No mirar hacia un tramo al que no se camina (otro piso): se queda en el último punto de este.
            while (!path.SameLeg(shown, lookD) && Mathf.Abs(lookD - shown) > 0.05f) lookD = Mathf.MoveTowards(lookD, shown, 0.1f);
            float lx, lz;
            path.Sample(lookD, out lx, out lz);
            Vector3 pathLook = LayoutSpace.ToWorld(lx, lz, path.SampleY(lookD) + eyeHeight - 0.05f);
            Vector3 ahead = pathLook - cam.transform.position;
            if (path.floors != null && ahead.x * ahead.x + ahead.z * ahead.z < 0.6f) pathLook = cam.transform.position + cam.transform.forward * lookAhead;

            // En salas con punto de mira (hasLook) la cámara gira hacia él al detenerse y vuelve a la trayectoria al partir.
            var stop = flow.AtStop && flow.StopIndex >= 0 ? path.stops[flow.StopIndex] : null;
            float want = stop != null && stop.hasLook && !flow.Fading ? 1f : 0f;
            lookBlend = flow.ReduceMotion || cut ? want : Mathf.MoveTowards(lookBlend, want, Time.deltaTime / 1.4f);
            if (stop != null && stop.hasLook && lookBlend > 0f)
            {
                float k = lookBlend * lookBlend * (3f - 2f * lookBlend);
                lookTarget.position = Vector3.Lerp(pathLook, LayoutSpace.ToWorld(stop.lookX, stop.lookZ, stop.y + (stop.lookY > 0f ? stop.lookY : eyeHeight - 0.05f)), k);
            }
            else lookTarget.position = pathLook;

            if (useCinemachine)
            {
                dolly.CameraPosition = shown;
                if (cut) vcam.PreviousStateIsValid = false;   // la cámara no "gira" desde la sala anterior
            }
            else
            {
                float px, pz;
                path.Sample(shown, out px, out pz);
                var pos = LayoutSpace.ToWorld(px, pz, path.SampleY(shown) + eyeHeight);
                var rot = Quaternion.LookRotation(lookTarget.position - pos, Vector3.up);
                cam.transform.position = pos;
                cam.fieldOfView = 65f;
                cam.transform.rotation = cut ? rot : Quaternion.Slerp(cam.transform.rotation, rot, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
        }
    }
}
