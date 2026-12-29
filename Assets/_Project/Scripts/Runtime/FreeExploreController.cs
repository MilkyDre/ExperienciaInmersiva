using CentroInnovacion.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace CentroInnovacion
{
    /// <summary>
    /// Exploración libre: tocar el piso para caminar (NavMesh), arrastrar para mirar y pellizcar para acercar.
    /// El NavMesh se hornea al iniciar con los colliders del greybox. El agente es más angosto que el
    /// humanoide por defecto (radio 0,25 m) para pasar por puertas de 0,9 m.
    /// </summary>
    public class FreeExploreController : MonoBehaviour
    {
        public float eyeHeight = 1.55f;
        public float walkSpeed = 1.8f;
        public float lookSensitivity = 0.045f;   // grados por píxel
        public float defaultFov = 65f, minFov = 30f, maxFov = 75f;

        Camera cam;
        TourPath path;
        NavMeshAgent agent;
        NavMeshQueryFilter filter;
        Transform marker, hover;
        float yaw, pitch, fov;
        bool active;

        public bool Active { get { return active; } }
        public float YawDegrees { get { return yaw; } }
        public Vector2 PlanPosition { get { return LayoutSpace.ToPlan(agent.transform.position); } }
        /// <summary>Altura de los pies del visitante (para saber en qué piso está).</summary>
        public float GroundY { get { return agent.transform.position.y; } }

        public void Setup(Camera camera, TourPath tourPath)
        {
            cam = camera; path = tourPath; fov = defaultFov;

            var settings = NavMesh.CreateSettings();
            settings.agentRadius = 0.25f;
            settings.agentHeight = 1.7f;
            settings.agentClimb = 0.3f;
            settings.agentSlope = 30f;
            filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };

            // Se hornea con NavMeshBuilder y ESTE struct de ajustes. NavMeshSurface vuelve a leer los ajustes
            // por agentTypeID y recibía los de fábrica (radio 0,5 m, alto 2 m): con eso los vanos de 1,8 m bajo
            // dinteles a 2,1 m quedaban cerrados y no se podía salir de la sala caminando.
            var sources = new System.Collections.Generic.List<NavMeshBuildSource>();
            var worldBounds = new Bounds(Vector3.zero, new Vector3(1000f, 200f, 1000f));
            NavMeshBuilder.CollectSources(worldBounds, ~ColisionRA.Mascara, NavMeshCollectGeometry.PhysicsColliders, 0,
                new System.Collections.Generic.List<NavMeshBuildMarkup>(), sources);
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, worldBounds, Vector3.zero, Quaternion.identity);
            if (data != null) NavMesh.AddNavMeshData(data);
            else Debug.LogError("[Centro Innovación] No se pudo hornear el NavMesh de la exploración libre.");

            var player = new GameObject("Jugador");
            player.transform.SetParent(transform, false);
            agent = player.AddComponent<NavMeshAgent>();
            agent.enabled = false;   // se activa al colocarlo sobre el NavMesh
            agent.agentTypeID = settings.agentTypeID;
            agent.radius = 0.25f; agent.height = 1.7f;
            agent.speed = walkSpeed; agent.acceleration = 8f;
            agent.angularSpeed = 0f; agent.updateRotation = false;
            agent.stoppingDistance = 0.05f;

            var m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            m.name = "MarcadorDestino";
            Destroy(m.GetComponent<Collider>());   // no debe interceptar los toques
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var c = new Color(1f, 0.78f, 0.2f);
            mat.SetColor("_BaseColor", c); mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", c * 2f);
            m.GetComponent<Renderer>().sharedMaterial = mat;
            m.transform.SetParent(transform, false);
            marker = m.transform;
            marker.gameObject.SetActive(false);

            // Vista previa con el mouse: un disco tenue en el piso donde caminaría el clic.
            var h = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            h.name = "MarcadorHover";
            Destroy(h.GetComponent<Collider>());
            // Lit transparente (la misma variante que usa el vidrio, así que existe en el kiosco).
            var hm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            hm.SetColor("_BaseColor", new Color(1f, 0.85f, 0.4f, 0.5f));
            hm.EnableKeyword("_EMISSION"); hm.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.2f) * 0.8f);
            hm.SetFloat("_Surface", 1f); hm.SetFloat("_Blend", 0f);
            hm.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            hm.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            hm.SetInt("_ZWrite", 0);
            hm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            hm.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var hr = h.GetComponent<Renderer>(); hr.sharedMaterial = hm; hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            h.transform.SetParent(transform, false);
            h.transform.localScale = new Vector3(0.38f, 0.004f, 0.38f);
            hover = h.transform;
            hover.gameObject.SetActive(false);
        }

        public void SetActive(bool value)
        {
            active = value;
            if (!value) { if (agent.enabled) agent.ResetPath(); agent.enabled = false; marker.gameObject.SetActive(false); hover.gameObject.SetActive(false); }
        }

        /// <summary>Coloca al visitante en la parada de una sala, mirando en el sentido del recorrido.</summary>
        public void PlaceAtStop(int stopIndex)
        {
            var stop = path.stops[stopIndex];
            Vector3 want = LayoutSpace.ToWorld(stop.x, stop.z, stop.y);
            NavMeshHit hit;
            Vector3 pos = NavMesh.SamplePosition(want, out hit, 2f, filter) ? hit.position : want;

            agent.enabled = false;
            agent.transform.position = pos;
            agent.enabled = true;
            agent.Warp(pos);
            marker.gameObject.SetActive(false);

            float ax, az, bx, bz;
            path.Sample(stop.distance, out ax, out az);
            path.Sample(Mathf.Min(path.Length, stop.distance + 1.5f), out bx, out bz);
            Vector3 dir = LayoutSpace.ToWorld(bx - ax, bz - az);
            if (stop.hasLook) dir = LayoutSpace.ToWorld(stop.lookX - stop.x, stop.lookZ - stop.z);   // mira hacia el punto de la sala
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = 0f; fov = defaultFov;
            if (stop.hasLook && stop.lookY > 0f)
            {
                float dist = Mathf.Max(0.5f, Mathf.Sqrt((stop.lookX - stop.x) * (stop.lookX - stop.x) + (stop.lookZ - stop.z) * (stop.lookZ - stop.z)));
                pitch = Mathf.Clamp(-Mathf.Atan2(stop.lookY - eyeHeight, dist) * Mathf.Rad2Deg, -50f, 60f);   // negativo = mirar hacia arriba
            }
            active = true;
            ApplyCamera(true);
        }

        /// <summary>tapConsumed: una sala inmersiva usó el toque (no caminar). lockLook: el dedo está trazando (no girar la cámara).</summary>
        public void Tick(TouchInputRouter input, bool tapConsumed = false, bool lockLook = false)
        {
            if (!active || !agent.enabled) return;

            if (!lockLook)
            {
                yaw -= input.Drag.x * lookSensitivity;                     // arrastrar = tomar el mundo
                pitch = Mathf.Clamp(pitch + input.Drag.y * lookSensitivity, -50f, 60f);
            }
            fov = Mathf.Clamp(fov / input.Pinch, minFov, maxFov);

            if (input.Tap && !tapConsumed) WalkTo(input.TapPosition);

            Vector3 dest = Vector3.zero;
            bool showHover = input.HoverValid && !lockLook && Destination(input.HoverPosition, out dest);
            if (showHover) hover.position = dest + Vector3.up * 0.008f;
            hover.gameObject.SetActive(showHover);

            if (marker.gameObject.activeSelf)
            {
                float s = 0.5f + 0.08f * Mathf.Sin(Time.time * 6f);
                marker.localScale = new Vector3(s, 0.005f, s);
                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f) marker.gameObject.SetActive(false);
            }
        }

        void LateUpdate()
        {
            if (active && agent.enabled) ApplyCamera(false);
        }

        void WalkTo(Vector2 screenPos)
        {
            Vector3 dest = Vector3.zero;
            if (!Destination(screenPos, out dest)) return;
            if (agent.SetDestination(dest))
            {
                marker.position = dest + Vector3.up * 0.01f;
                marker.gameObject.SetActive(true);
            }
        }

        /// <summary>Punto del NavMesh al que llevaría un toque en esa posición de pantalla.</summary>
        bool Destination(Vector2 screenPos, out Vector3 dest)
        {
            dest = Vector3.zero;
            RaycastHit rh;
            // Sin triggers: los volúmenes de sala no deben frenar el rayo. Sin la capa 2 (Ignore Raycast): las mamparas de vidrio
            // detienen al visitante, pero se puede tocar el piso que se ve a través de ellas.
            if (!Physics.Raycast(cam.ScreenPointToRay(screenPos), out rh, 80f, ColisionRA.Recorrido, QueryTriggerInteraction.Ignore)) return false;
            NavMeshHit nh;
            // Si se toca un muro, camina hasta el piso más cercano frente a él.
            if (!NavMesh.SamplePosition(rh.point, out nh, 1.5f, filter)) return false;
            dest = nh.position;
            return true;
        }

        void ApplyCamera(bool snap)
        {
            cam.transform.SetPositionAndRotation(agent.transform.position + Vector3.up * eyeHeight, Quaternion.Euler(pitch, yaw, 0f));
            cam.fieldOfView = snap ? fov : Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
    }
}
