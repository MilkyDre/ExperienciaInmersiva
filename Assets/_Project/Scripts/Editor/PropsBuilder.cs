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
        // Modelos low-poly hechos en Blender con tools/blender/utileria.py. Si falta alguno, ese objeto queda como caja.
        public const string ModelsDir = ProjectPaths.Root + "/Art/Models/Utileria";
        const string ModelsManifest = ModelsDir + "/utileria.json";

        [System.Serializable] class ModelEntry { public int index; public string kind; public float x, z; public string model; public float yaw; }
        [System.Serializable] class PaletteEntry { public string name; public float r, g, b; }
        [System.Serializable] class ModelFile { public List<ModelEntry> props = new List<ModelEntry>(); public List<PaletteEntry> palette = new List<PaletteEntry>(); }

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
            { "atril", new Color32(0x8C, 0x62, 0x3A, 255) }, { "silla_panel", new Color32(0x3E, 0x56, 0x7A, 255) },
            { "vitrina", new Color32(0xF0, 0xF0, 0xEE, 255) }, { "muro_curvo", new Color32(0x4C, 0x6F, 0x8F, 255) },
            { "muro_ideas", new Color32(0xF4, 0xF4, 0xF0, 255) }, { "mesa_mentoria", new Color32(0xC8, 0xA0, 0x6E, 255) }, { "muestrario", new Color32(0xC8, 0xA0, 0x6E, 255) },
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
            Dictionary<string, Color> palette;
            var models = LoadModels(file, out palette);
            int withModel = 0, withPrefab = 0;

            for (int i = 0; i < file.props.Count; i++)
            {
                var p = file.props[i];
                Transform g;
                if (!groups.TryGetValue(p.room, out g)) { g = new GameObject("Sala " + p.room).transform; g.SetParent(root, false); groups[p.room] = g; }
                if (!string.IsNullOrEmpty(p.prefab) && MakePrefab(p, g)) { withPrefab++; continue; }
                Material m;
                if (!mats.TryGetValue(p.kind, out m))
                {
                    Color c; if (!Colors.TryGetValue(p.kind, out c)) c = new Color(0.7f, 0.7f, 0.7f);
                    m = BarcoBuilder.LitMat("Prop_" + p.kind, c, 0.25f, 0f);
                    mats[p.kind] = m;
                }
                ModelEntry e;
                GameObject model = null;
                if (models.TryGetValue(i, out e)) model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/" + e.model + ".fbx");
                if (model != null) { MakeModel(p, g, model, e.yaw, mats, palette); withModel++; }
                else Make(p, g, m);
            }

            BuildLights(dto);
            BuildAccentLights(dto, file);
            AssetDatabase.SaveAssets();
            Debug.Log("[Centro Innovación] Utilería: " + file.props.Count + " objetos en " + groups.Count + " salas (" + withModel + " con modelo de Blender, "
                      + withPrefab + " realistas de Poly Haven, " + (file.props.Count - withModel - withPrefab) + " como caja).");
        }

        /// <summary>Colores sRGB de la paleta de Blender (utileria.json), para dar material a otros modelos (coworking).</summary>
        internal static Dictionary<string, Color> LoadPalette()
        {
            var palette = new Dictionary<string, Color>();
            if (!File.Exists(ModelsManifest)) return palette;
            foreach (var c in JsonUtility.FromJson<ModelFile>(File.ReadAllText(ModelsManifest)).palette) palette[c.name] = new Color(c.r, c.g, c.b);
            return palette;
        }

        /// <summary>utileria.json, comprobando que cada entrada siga correspondiendo al mismo objeto de props.json.</summary>
        static Dictionary<int, ModelEntry> LoadModels(PropsFile file, out Dictionary<string, Color> palette)
        {
            var map = new Dictionary<int, ModelEntry>();
            palette = new Dictionary<string, Color>();
            if (!File.Exists(ModelsManifest)) return map;
            var mf = JsonUtility.FromJson<ModelFile>(File.ReadAllText(ModelsManifest));
            foreach (var c in mf.palette) palette[c.name] = new Color(c.r, c.g, c.b);
            int stale = 0;
            foreach (var e in mf.props)
            {
                bool same = e.index >= 0 && e.index < file.props.Count && file.props[e.index].kind == e.kind
                            && Mathf.Abs(file.props[e.index].x - e.x) < 0.01f && Mathf.Abs(file.props[e.index].z - e.z) < 0.01f;
                if (same) map[e.index] = e; else stale++;
            }
            if (stale > 0)
                Debug.LogWarning("[Utilería] props.json cambió desde que se generaron los modelos (" + stale + " sin modelo). "
                                 + "Vuelve a ejecutar tools/blender/utileria.py (ver docs/BLENDER.md).");
            return map;
        }

        /// <summary>
        /// Igual que la caja (mismo objeto raíz, escala w×h×d y BoxCollider, de lo que dependen la maqueta, el cofre y los
        /// toques), pero se ve el modelo: un hijo deshace la escala y otro lo gira para que mire de espaldas al muro.
        /// </summary>
        static void MakeModel(PropDto p, Transform parent, GameObject model, float yaw, Dictionary<string, Material> mats, Dictionary<string, Color> palette)
        {
            var go = new GameObject(p.kind);
            go.transform.SetParent(parent, false);
            go.transform.position = LayoutSpace.ToWorld(p.x, p.z, p.y + p.h / 2f);
            go.transform.rotation = Quaternion.Euler(0f, -p.rot, 0f);
            go.transform.localScale = new Vector3(p.w, p.h, p.d);
            go.AddComponent<BoxCollider>();
            go.AddComponent<PropTag>().kind = p.kind;

            var unscale = new GameObject("Modelo").transform;
            unscale.SetParent(go.transform, false);
            unscale.localPosition = new Vector3(0f, -0.5f, 0f);
            unscale.localScale = new Vector3(1f / p.w, 1f / p.h, 1f / p.d);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(unscale, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one;

            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int k = 0; k < src.Length; k++) dst[k] = PropMaterial(src[k], mats, palette);
                r.sharedMaterials = dst;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI);
            }
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        /// <summary>
        /// Modelo realista de Poly Haven (prefab de PropsRealistasBuilder, pivote en el piso y escala real) en (x, z) a la altura y.
        /// La raíz lleva el BoxCollider de w×h×d y el PropTag, igual que los otros objetos. Sin el prefab, el objeto sigue con Blender o caja.
        /// </summary>
        static bool MakePrefab(PropDto p, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropsRealistasBuilder.PrefabsDir + "/" + p.prefab + ".prefab");
            if (asset == null)
            {
                Debug.LogWarning("[Utilería] Falta el prefab '" + p.prefab + "' (menú 20 Preparar props realistas); '" + p.kind + "' queda con el modelo de Blender o como caja.");
                return false;
            }
            var go = new GameObject(p.kind);
            go.transform.SetParent(parent, false);
            go.transform.position = LayoutSpace.ToWorld(p.x, p.z, p.y);
            go.transform.rotation = Quaternion.Euler(0f, -p.rot, 0f);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, p.h / 2f, 0f);
            col.size = new Vector3(p.w, p.h, p.d);
            go.AddComponent<PropTag>().kind = p.kind;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = p.prefab;
            inst.transform.SetParent(go.transform, false);
            foreach (var c in inst.GetComponentsInChildren<Collider>()) c.enabled = false;   // el de la raíz es el que vale
            return true;
        }

        /// <summary>Material URP del proyecto con el nombre y color que trae el FBX (Madera_clara, Metal, Pantalla...).</summary>
        internal static Material PropMaterial(Material imported, Dictionary<string, Material> cache, Dictionary<string, Color> palette)
        {
            string name = imported != null ? imported.name : "Gris";
            if (name.StartsWith("Vidrio")) return GreyboxBuilder.GlassMat();   // vitrinas: vidrio de verdad, no un color opaco
            Material m;
            if (cache.TryGetValue("fbx:" + name, out m)) return m;
            Color c;
            if (!palette.TryGetValue(name, out c)) c = imported != null && imported.HasProperty("_BaseColor") ? imported.GetColor("_BaseColor") : new Color(0.6f, 0.6f, 0.6f);
            c.a = 1f;
            bool metal = name.StartsWith("Metal") || name.StartsWith("Laton");
            float smooth = metal ? 0.6f : name.StartsWith("Pantalla") ? 0.8f : 0.25f;
            m = BarcoBuilder.LitMat("Util_" + name, c, smooth, metal ? 0.7f : 0f);
            ApplyPolyHaven(m, name);
            cache["fbx:" + name] = m;
            return m;
        }

        // Texturas PBR de Poly Haven (CC0, ver Art/Textures/PolyHaven/CREDITOS.md): material -> (textura, tamaño real en m, usar color).
        // Sin color (solo relieve) cuando el color de la textura no sirve, como el polar beige bajo el fieltro azul.
        public const string PolyHavenDir = ProjectPaths.Root + "/Art/Textures/PolyHaven";
        static readonly Dictionary<string, (string id, float size, bool diffuse)> PolyHaven = new Dictionary<string, (string, float, bool)>
        {
            { "Madera_clara", ("oak_veneer_01", 1.83f, true) },
            { "Madera_oscura", ("dark_wood", 2.0f, true) },
            { "Tela_azul", ("polar_fleece", 0.27f, false) },
        };

        static void ApplyPolyHaven(Material m, string name)
        {
            (string id, float size, bool diffuse) t;
            if (!PolyHaven.TryGetValue(name, out t)) return;
            float tiling = 1f / t.size;   // los modelos traen UV en metros
            var nor = NormalMap(PolyHavenDir + "/" + t.id + "_nor_gl_1k.jpg");
            if (nor != null)
            {
                m.SetTexture("_BumpMap", nor);
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            if (t.diffuse)
            {
                var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyHavenDir + "/" + t.id + "_diff_1k.jpg");
                if (diff != null) { m.SetTexture("_BaseMap", diff); m.SetColor("_BaseColor", Color.white); }
            }
            m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));   // URP usa la escala de _BaseMap también para el relieve
            EditorUtility.SetDirty(m);
        }

        static Texture2D NormalMap(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Make(PropDto p, Transform parent, Material mat)
        {
            PrimitiveType type = PrimitiveType.Cube;
            if (p.kind == "barril" || p.kind == "pedestal_holo" || p.kind == "plinto" || p.kind == "cojin") type = PrimitiveType.Cylinder;
            else if (p.kind == "coral" || p.kind == "roca") type = PrimitiveType.Sphere;

            var go = GameObject.CreatePrimitive(type);
            go.name = p.kind;
            go.transform.SetParent(parent, false);
            go.transform.position = LayoutSpace.ToWorld(p.x, p.z, p.y + p.h / 2f);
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
                panel.transform.rotation = Quaternion.identity;
                panel.transform.localScale = new Vector3(s.panelW, 0.03f, s.panelD);
                var r = panel.GetComponent<Renderer>();
                r.sharedMaterial = panelMat; r.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(panel, StaticEditorFlags.ContributeGI);
            }
        }

        static void BuildAccentLights(LayoutDto dto, PropsFile file)
        {
            var old = GameObject.Find("IluminacionDeTrabajo");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("IluminacionDeTrabajo").transform;
            var lens = BarcoBuilder.EmissiveMat("Foco_Lente", new Color(1f, 0.91f, 0.77f), 1.2f);
            foreach (var s in LightPlanner.Accents(dto, file))
            {
                var go = new GameObject("Luz de trabajo sala " + s.roomId);
                go.transform.SetParent(root, false);
                go.transform.position = LayoutSpace.ToWorld(s.x, s.z, s.y);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                light.spotAngle = s.spotAngle;
                light.innerSpotAngle = s.spotAngle * 0.55f;
                light.range = s.range; light.intensity = s.intensity;
                light.color = Color.white; light.useColorTemperature = true; light.colorTemperature = s.temperature;
                light.shadows = LightShadows.Soft;
                light.shadowBias = 0.025f; light.shadowNormalBias = 0.12f;
                light.shadowResolution = LightShadowResolution.Medium;
                light.lightmapBakeType = LightmapBakeType.Realtime;
                if (s.panelW <= 0f) continue; // las colgantes ya tienen su modelo
                var fixture = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fixture.name = "Foco empotrado";
                Object.DestroyImmediate(fixture.GetComponent<Collider>());
                fixture.transform.SetParent(root, false);
                fixture.transform.position = LayoutSpace.ToWorld(s.x, s.z, dto.shell.clearHeight - 0.025f);
                fixture.transform.localScale = new Vector3(0.12f, 0.03f, 0.12f);
                fixture.GetComponent<Renderer>().sharedMaterial = lens;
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
