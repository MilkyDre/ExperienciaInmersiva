using System;
using System.Linq;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEngine;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Prepara la luz horneada con Adaptive Probe Volumes (APV) en las salas iluminadas. La API de APV cambia entre versiones de
    /// Unity 6, así que se usa reflexión: si algo no existe, el menú lo dice y deja los pasos manuales en la Consola.
    /// </summary>
    public static class ApvSetup
    {
        [MenuItem("Tools/Centro Innovación/9 Preparar luz horneada (APV)")]
        public static void Prepare()
        {
            var dto = GreyboxBuilder.LoadValidated();
            if (dto == null) return;
            var type = Type.GetType("UnityEngine.Rendering.ProbeVolume, Unity.RenderPipelines.Core.Runtime");
            if (type == null)
            {
                Debug.LogWarning("[APV] No se encontró UnityEngine.Rendering.ProbeVolume. Hazlo a mano: GameObject > Light > Probe Volume sobre cada sala iluminada y activa Light Probe System = Probe Volumes en el asset de URP.");
                return;
            }
            var old = GameObject.Find("VolumenesDeSonda"); if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject("VolumenesDeSonda").transform;
            int n = 0;
            foreach (var r in dto.rooms.Where(x => x.lighting == Lighting.Lit || x.lighting == Lighting.Semidark))
            {
                var q = r.rects[0];
                var go = new GameObject("Probe Volume sala " + r.id);
                go.transform.SetParent(root, false);
                go.transform.position = LayoutSpace.ToWorld((q.x0 + q.x1) / 2f, (q.z0 + q.z1) / 2f, dto.shell.clearHeight / 2f);
                var pv = go.AddComponent(type);
                var size = new Vector3(q.x1 - q.x0, dto.shell.clearHeight, q.z1 - q.z0);
                SetMember(type, pv, "size", size);
                n++;
            }
            Debug.Log("[APV] " + n + " volúmenes creados. Siguiente: en el asset de URP activa 'Light Probe System: Probe Volumes'; en Window > Rendering > Lighting > Adaptive Probe Volumes pulsa 'Generate Lighting'. " +
                      "Las luces de techo ya están en modo Mixed y los muebles/greybox contribuyen a la iluminación global.");
        }

        static void SetMember(Type t, object o, string name, object value)
        {
            var f = t.GetField(name); if (f != null) { f.SetValue(o, value); return; }
            var p = t.GetProperty(name); if (p != null && p.CanWrite) p.SetValue(o, value);
            else Debug.LogWarning("[APV] No se pudo asignar '" + name + "'; ajusta el tamaño del volumen a mano.");
        }
    }
}
