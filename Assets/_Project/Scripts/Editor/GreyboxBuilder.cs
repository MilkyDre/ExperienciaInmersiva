using System.Collections.Generic;
using System.Linq;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Genera la escena Greybox desde los datos (nunca a mano). Se puede regenerar cuantas veces haga falta.
    /// Coordenadas: ver LayoutSpace (Z_mundo = -Z_planta).
    /// </summary>
    [NoAutoStaticsCleanup] // FloorColors es una tabla constante: no hay estado que limpiar entre recargas
    public static class GreyboxBuilder
    {
        static readonly Dictionary<string, Color> FloorColors = new Dictionary<string, Color>
        {
            { Lighting.Lit,      new Color32(0xD9, 0xDE, 0xE0, 255) },
            { Lighting.Semidark, new Color32(0x8E, 0x99, 0xA0, 255) },
            { Lighting.Dark,     new Color32(0x2B, 0x36, 0x40, 255) },
            { Lighting.Natural,  new Color32(0xE8, 0xE1, 0xC8, 255) },
            { Lighting.Passage,  new Color32(0xB8, 0xC9, 0x9A, 255) },
        };

        [MenuItem("Tools/Centro Innovación/2 Generar greybox")]
        public static void Build()
        {
            var dto = LoadValidated();
            if (dto == null) return;

            ProjectPaths.EnsureFolder(ProjectPaths.Scenes);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Populate(dto, true);
            EditorSceneManager.SaveScene(scene, ProjectPaths.GreyboxScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Centro Innovación] Greybox generado en " + ProjectPaths.GreyboxScene + ": " + dto.rooms.Count + " salas, " + dto.doors.Count + " puertas, " + dto.pillars.Count + " pilares.");
        }

        /// <summary>Lee Route.asset (importándolo si falta) y valida la ruta. Devuelve null si hay errores.</summary>
        public static LayoutDto LoadValidated()
        {
            var route = AssetDatabase.LoadAssetAtPath<RouteData>(ProjectPaths.RouteAsset);
            if (route == null) { LayoutImporter.Import(); route = AssetDatabase.LoadAssetAtPath<RouteData>(ProjectPaths.RouteAsset); }
            if (route == null) return null;

            var dto = route.ToLayoutDto();
            if (!RouteValidator.Report(LayoutValidator.Validate(dto)))
            {
                EditorUtility.DisplayDialog("Greybox", "La ruta tiene errores; corrígelos en layout.json (ver Consola) antes de generar.", "OK");
                return null;
            }
            return dto;
        }

        /// <summary>Construye el edificio en la escena abierta. plantaCamera: agrega luz y cámara cenital.</summary>
        public static void Populate(LayoutDto dto, bool plantaCamera)
        {
            ProjectPaths.EnsureFolder(ProjectPaths.Materials);

            var root = new GameObject("Greybox").transform;
            var pisos = Group(root, "Pisos"); var muros = Group(root, "Muros"); var pilares = Group(root, "Pilares");
            var puertas = Group(root, "Puertas"); var salas = Group(root, "Salas");

            float h = dto.shell.clearHeight, L = dto.shell.lengthX, W = dto.shell.widthZ, t = dto.shell.wallThickness;
            var matWall = Mat("Muro", new Color32(0xF1, 0xF3, 0xF4, 255));
            var matPillar = Mat("Pilar", new Color32(0x8C, 0x94, 0x98, 255));
            var matSlab = Mat("Losa", new Color32(0x6F, 0x78, 0x7C, 255));
            var matEmerg = Mat("Emergencia", new Color32(0x1F, 0xC0, 0x6A, 255), true);

            // Losa del piso 2.
            Cube("Losa", root, 0, L, 0, W, -dto.shell.slabThickness - 0.05f, -0.05f, matSlab);

            // Salas: pisos por rectángulo + marcador + etiqueta.
            foreach (var r in dto.rooms)
            {
                var go = new GameObject("Sala_" + r.id.ToString("000") + "_" + r.name);
                go.transform.SetParent(salas, false);
                var marker = go.AddComponent<RoomMarker>();
                marker.roomId = r.id; marker.displayName = r.name; marker.kind = r.kind; marker.lighting = r.lighting;

                string lit = r.kind == RoomKind.Service || r.kind == RoomKind.Existing ? "servicio"
                           : (r.kind == RoomKind.Entry || r.kind == RoomKind.Exit) ? "nucleo" : r.lighting;
                Color c = lit == "servicio" ? (Color)new Color32(0xBF, 0xA9, 0x8A, 255)
                        : lit == "nucleo" ? (Color)new Color32(0xD9, 0xC9, 0xA6, 255)
                        : FloorColors[r.lighting];
                var floorMat = Mat("Piso_" + lit, c);

                // La sala que comparte espacio con otra (hall) se sube 3 mm para evitar z-fighting.
                bool raise = dto.rooms.Any(o => o.hallOverlaps.Contains(r.id));
                float y1 = raise ? 0.003f : 0f;

                var bounds = new List<Bounds>();
                foreach (var q in r.rects)
                {
                    float x0 = Mathf.Max(q.x0, t), x1 = Mathf.Min(q.x1, L - t), z0 = Mathf.Max(q.z0, t), z1 = Mathf.Min(q.z1, W - t);
                    var f = Cube("Piso", go.transform, x0, x1, z0, z1, y1 - 0.05f, y1, floorMat);
                    f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    bounds.Add(new Bounds(LayoutSpace.ToWorld((x0 + x1) / 2, (z0 + z1) / 2, h / 2), new Vector3(x1 - x0, h, z1 - z0)));
                }
                marker.bounds = bounds.ToArray();

                var q0 = r.rects[0];
                Label(go.transform, r.id < 100 ? r.id + "  " + r.name : r.name, LayoutSpace.ToWorld(Mathf.Clamp(q0.CenterX, t, L - t), Mathf.Clamp(q0.CenterZ, t, W - t), 0.02f));
            }

            // Muros y dinteles (calculados en Core/WallPlanner).
            // Los vidrios de los ventanales van aparte: Acabados repinta todo lo que cuelga de "Muros".
            Transform ventanales = null;
            foreach (var b in WallPlanner.Plan(dto))
            {
                if (b.kind == "glass")
                {
                    if (ventanales == null) ventanales = Group(root, "Ventanales");
                    Ventanal(ventanales, b);
                    continue;
                }
                Cube(b.kind == "lintel" ? "Dintel" : "Muro", muros, b.x0, b.x1, b.z0, b.z1, b.y0, b.y1, matWall);
            }

            // Pilares existentes.
            float ps = dto.pillarSize;
            foreach (var p in dto.pillars)
                Cube("Pilar", pilares, p.x - ps / 2, p.x + ps / 2, p.z - ps / 2, p.z + ps / 2, 0, h, matPillar);

            // Marcadores de puertas (+ cartel verde en las de emergencia).
            foreach (var d in dto.doors)
            {
                var go = new GameObject("Puerta_" + d.id + (d.emergency ? "_emergencia" : ""));
                go.transform.SetParent(puertas, false);
                float px = d.axis == "X" ? d.at : d.center, pz = d.axis == "X" ? d.center : d.at;
                go.transform.position = LayoutSpace.ToWorld(px, pz, 0f);
                var m = go.AddComponent<DoorMarker>();
                m.doorId = d.id; m.roomA = d.a; m.roomB = d.b; m.width = d.width; m.emergency = d.emergency;
                if (d.emergency)
                {
                    var sign = Cube("Cartel", go.transform, px - 0.3f, px + 0.3f, pz - 0.3f, pz + 0.3f, dto.shell.doorHeight + 0.05f, dto.shell.doorHeight + 0.2f, matEmerg);
                    sign.transform.localScale = new Vector3(d.axis == "Z" ? 0.6f : 0.08f, 0.15f, d.axis == "Z" ? 0.08f : 0.6f);
                    sign.transform.position = LayoutSpace.ToWorld(px, pz, dto.shell.doorHeight + 0.12f);
                }
            }

            // Luz y cámara de planta (norte arriba, Aldunate a la izquierda).
            var sun = new GameObject("Luz direccional").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            if (plantaCamera)
            {
                var camGo = new GameObject("Cámara planta"); camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 15f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x1A, 0x22, 0x28, 255);
                camGo.transform.position = LayoutSpace.ToWorld(L / 2, W / 2, 40f);
                camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        // ---- utilidades ----------------------------------------------------------------

        /// <summary>Vidrio templado con marco de aluminio oscuro: travesaños arriba y abajo y un parante cada ~1,2 m.</summary>
        static void Ventanal(Transform parent, WallBox b)
        {
            var go = new GameObject("Ventanal").transform;
            go.SetParent(parent, false);
            var frame = Mat("Ventanal_Marco", new Color32(0x2A, 0x2E, 0x33, 255));
            bool alongX = b.x1 - b.x0 >= b.z1 - b.z0;
            float lo = alongX ? b.x0 : b.z0, hi = alongX ? b.x1 : b.z1;
            float c0 = alongX ? (b.z0 + b.z1) / 2 : (b.x0 + b.x1) / 2;
            const float pane = 0.024f, bar = 0.05f, deep = 0.09f;
            System.Func<float, float, float, float, float, Material, GameObject> part = (a0, a1, half, y0, y1, m) =>
                alongX ? Cube("Pieza", go, a0, a1, c0 - half, c0 + half, y0, y1, m) : Cube("Pieza", go, c0 - half, c0 + half, a0, a1, y0, y1, m);
            var glass = part(lo, hi, pane / 2, b.y0, b.y1, GlassMat());
            glass.name = "Vidrio";
            var gr = glass.GetComponent<Renderer>();
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(glass, 0);   // transparente: fuera del GI y del batching estático
            part(lo, hi, deep / 2, b.y0, b.y0 + bar, frame).name = "Travesano";
            part(lo, hi, deep / 2, b.y1 - bar, b.y1, frame).name = "Travesano";
            int n = Mathf.Max(1, Mathf.RoundToInt((hi - lo) / 1.2f));
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(lo + bar / 2, hi - bar / 2, i / (float)n);
                part(a - bar / 2, a + bar / 2, deep / 2, b.y0, b.y1, frame).name = "Parante";
            }
        }

        /// <summary>Vidrio claro (URP Lit transparente, muy liso). Lo usan los ventanales y las vitrinas de la utilería.</summary>
        public static Material GlassMat()
        {
            string path = ProjectPaths.Materials + "/Vidrio.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            var c = new Color(0.80f, 0.90f, 0.94f, 0.16f);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.92f); m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Group(Transform parent, string name)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); return g;
        }

        /// <summary>Caja alineada a los ejes, definida en coordenadas de planta (X, Z) y alturas (Y).</summary>
        static GameObject Cube(string name, Transform parent, float x0, float x1, float z0, float z1, float y0, float y1, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = LayoutSpace.ToWorld((x0 + x1) / 2, (z0 + z1) / 2, (y0 + y1) / 2);
            go.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return go;
        }

        static void Label(Transform parent, string text, Vector3 worldPos)
        {
            var go = new GameObject("Etiqueta");
            go.tag = "EditorOnly";   // guía de planificación: se ve en el editor, no en el kiosco
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // legible desde arriba
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.characterSize = 0.12f; tm.fontSize = 48;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = new Color32(0x10, 0x20, 0x28, 255);
            // Un TextMesh creado por script necesita fuente y su material (si no, no se dibuja).
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }

        static Material Mat(string name, Color color, bool emissive = false)
        {
            string path = ProjectPaths.Materials + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * 1.5f);
                // sin RealtimeDirectEmission, URP 17.7 apaga _EMISSION al guardar (ver BarcoBuilder.EmissiveMat)
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission | MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
