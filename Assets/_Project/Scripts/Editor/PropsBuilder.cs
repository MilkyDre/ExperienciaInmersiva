using System.Collections.Generic;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Utilería (Data/props.json) y luces de techo de las salas iluminadas. Los datos se validan con las mismas reglas P01-P08
    /// que las pruebas de .NET: nada tapa puertas, recorrido ni pilares. Se puede regenerar cuantas veces haga falta.
    /// </summary>
    [NoAutoStaticsCleanup] // Colors es una tabla constante
    public static class PropsBuilder
    {
        public const string PropsJson = ProjectPaths.Root + "/Data/props.json";

        static readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>
        {
            { "mostrador", new Color32(0xB9, 0x8E, 0x5E, 255) }, { "banco", new Color32(0x8C, 0x6A, 0x45, 255) },
            { "pedestal_holo", new Color32(0xD8, 0xDE, 0xE4, 255) }, { "arenero", new Color32(0xD9, 0xC1, 0x8A, 255) },
            { "gradas", new Color32(0xA8, 0xB4, 0xBC, 255) }, { "jardinera", new Color32(0x5E, 0x8F, 0x5A, 255) },
            { "mesa", new Color32(0xC7, 0xA6, 0x72, 255) }, { "estante", new Color32(0x7B, 0x8A, 0x96, 255) },
            { "barril", new Color32(0x6B, 0x45, 0x25, 255) }, { "cofre", new Color32(0x5A, 0x38, 0x1C, 255) },
            { "maqueta", new Color32(0xE8, 0xE6, 0xE0, 255) }, { "coral", new Color32(0xE8, 0x6A, 0x6A, 255) },
            { "roca", new Color32(0x6E, 0x7A, 0x80, 255) }, { "puesto_juego", new Color32(0x2F, 0x3A, 0x55, 255) },
            { "sofa", new Color32(0x45, 0x6B, 0x8C, 255) }, { "soporte_rv", new Color32(0x3A, 0x3F, 0x4A, 255) },
            { "banco_taller", new Color32(0xB0, 0x86, 0x4F, 255) }, { "impresora_3d", new Color32(0xE0, 0x7A, 0x2E, 255) },
            { "plinto", new Color32(0xF0, 0xF0, 0xEE, 255) }, { "cojin", new Color32(0xF0, 0x9A, 0x4E, 255) },
        };

        /// <summary>Lee y valida props.json. Devuelve null si hay errores.</summary>
        public static PropsFile LoadValidated(LayoutDto dto)
        {
            if (!File.Exists(PropsJson)) { Debug.LogError("[Utilería] Falta " + PropsJson); return null; }
            var file = JsonUtility.FromJson<PropsFile>(File.ReadAllText(PropsJson));
            var issues = PropValidator.Validate(dto, TourPlanner.Build(dto), file);
            bool ok = true;
            foreach (var i in issues)
            {
                if (i.Severity == Severity.Error) { Debug.LogError("[Utilería " + i.Code + "] " + i.Message); ok = false; }
                else Debug.LogWarning("[Utilería " + i.Code + "] " + i.Message);
            }
            if (!ok) { Debug.LogError("[Centro Innovación] La utilería tiene errores; no se construye."); return null; }
            return file;
        }

        public static void Build(LayoutDto dto)
        {
            var file = LoadValidated(dto);
            if (file == null) return;
            ProjectPaths.EnsureFolder(ProjectPaths.Materials);

            var old = GameObject.Find("Utileria"); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Utileria").transform;
            var groups = new Dictionary<int, Transform>();
            var mats = new Dictionary<string, Material>();

            foreach (var p in file.props)
            {
                Transform g;
                if (!groups.TryGetValue(p.room, out g)) { g = new GameObject("Sala " + p.room).transform; g.SetParent(root, false); groups[p.room] = g; }
                Material m;
                if (!mats.TryGetValue(p.kind, out m))
                {
                    Color c; if (!Colors.TryGetValue(p.kind, out c)) c = new Color(0.7f, 0.7f, 0.7f);
                    m = BarcoBuilder.LitMat("Prop_" + p.kind, c, 0.25f, 0f);
                    mats[p.kind] = m;
                }
                Make(p, g, m);
            }

            BuildLights(dto);
            AssetDatabase.SaveAssets();
            Debug.Log("[Centro Innovación] Utilería: " + file.props.Count + " objetos en " + groups.Count + " salas.");
        }

        static void Make(PropDto p, Transform parent, Material mat)
        {
            PrimitiveType type = PrimitiveType.Cube;
            if (p.kind == "barril" || p.kind == "pedestal_holo" || p.kind == "plinto" || p.kind == "cojin") type = PrimitiveType.Cylinder;
            else if (p.kind == "coral" || p.kind == "roca") type = PrimitiveType.Sphere;

            var go = GameObject.CreatePrimitive(type);
            go.name = p.kind;
            go.transform.SetParent(parent, false);
            go.transform.position = LayoutSpace.ToWorld(p.x, p.z, p.h / 2f);
            go.transform.rotation = Quaternion.Euler(0f, -p.rot, 0f);
            // El cilindro de Unity mide 2 de alto: se escala a la mitad.
            go.transform.localScale = type == PrimitiveType.Cylinder ? new Vector3(p.w, p.h / 2f, p.d) : new Vector3(p.w, p.h, p.d);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<PropTag>().kind = p.kind;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
            if (p.kind == "cofre")
            {
                // Tapa curva: un cilindro acostado sobre el cofre.
                var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lid.name = "Tapa";
                Object.DestroyImmediate(lid.GetComponent<Collider>());
                lid.transform.SetParent(go.transform, false);
                lid.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                lid.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                lid.transform.localScale = new Vector3(0.45f, 0.5f, 1f);
                lid.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        static void BuildLights(LayoutDto dto)
        {
            var old = GameObject.Find("LucesTecho"); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("LucesTecho").transform;
            var panelMat = BarcoBuilder.EmissiveMat("Panel_Luz", new Color32(0xFF, 0xF3, 0xDC, 255), 1.6f);
            float panelY = dto.shell.clearHeight - 0.03f;
            foreach (var s in LightPlanner.Plan(dto))
            {
                var go = new GameObject("Luz sala " + s.roomId);
                go.transform.SetParent(root, false);
                go.transform.position = LayoutSpace.ToWorld(s.x, s.z, s.y);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // hacia abajo
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = s.spotAngle; l.innerSpotAngle = s.spotAngle * 0.6f;
                l.range = s.range; l.intensity = s.intensity;
                l.color = new Color32(0xFF, 0xF1, 0xD8, 255);
                l.shadows = LightShadows.None;
                l.lightmapBakeType = LightmapBakeType.Mixed;

                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = "Panel";
                Object.DestroyImmediate(panel.GetComponent<Collider>());
                panel.transform.SetParent(go.transform, false);
                panel.transform.position = LayoutSpace.ToWorld(s.x, s.z, panelY);
                panel.transform.localScale = new Vector3(s.panelW, 0.03f, s.panelD);
                var r = panel.GetComponent<Renderer>();
                r.sharedMaterial = panelMat; r.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(panel, StaticEditorFlags.ContributeGI);
            }
        }

        [MenuItem("Tools/Centro Innovación/8 Validar utilería, luces y límites")]
        public static void Validate()
        {
            var dto = LayoutImporter.LoadJson();
            if (dto == null) return;
            var file = LoadValidated(dto);
            var spots = LightPlanner.Plan(dto);
            Debug.Log("[Centro Innovación] Luces de techo previstas: " + spots.Count + " en " + new HashSet<int>(spots.ConvertAll(x => x.roomId)).Count + " salas.");
            foreach (var i in ImmersiveSafety.Validate()) Debug.LogError("[Inmersivo " + i.Code + "] " + i.Message);
            if (file != null) Debug.Log("<color=#3c3>[Centro Innovación] UTILERÍA VÁLIDA</color>: " + file.props.Count + " objetos.");
        }
    }
}
