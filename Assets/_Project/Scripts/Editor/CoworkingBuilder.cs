using System.Collections.Generic;
using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Hito 11: coworking del 3er nivel visto desde el ágora. El kiosco no sube a ese piso; al detenerse en el ágora la
    /// cámara mira hacia arriba por el vacío (patio de luz) y ve la baranda de vidrio, las mesas compartidas y las cabinas.
    /// Construye: losa con vacío, baranda, muros y cielo del 3er nivel, lucarna con cielo, muebles de Blender y un letrero.
    /// Nada de esto proyecta sombra: la luz del ágora queda igual que antes.
    /// </summary>
    public static class CoworkingBuilder
    {
        public const string DataPath = "Assets/_Project/Data/coworking.json";
        const string ModelsDir = ProjectPaths.Root + "/Art/Models/Utileria";

        [System.Serializable] class Entry { public int index; public string kind; public string model; }
        [System.Serializable] class Manifest { public List<Entry> coworking = new List<Entry>(); }

        public static CoworkingFile Load()
        {
            return File.Exists(DataPath) ? JsonUtility.FromJson<CoworkingFile>(File.ReadAllText(DataPath)) : null;
        }

        public static void Build(LayoutDto dto)
        {
            var old = GameObject.Find("Coworking_Nivel3"); if (old != null) Object.DestroyImmediate(old);
            var c = Load();
            if (c == null) return;
            var issues = CoworkingValidator.Validate(dto, c).Where(i => i.Severity == Severity.Error).ToList();
            if (issues.Count > 0)
            {
                foreach (var i in issues) Debug.LogError("[Coworking] " + i);
                Debug.LogError("[Centro Innovación] COWORKING INVÁLIDO: no se construyó (revisa coworking.json).");
                return;
            }

            var root = new GameObject("Coworking_Nivel3").transform;
            float y0 = dto.shell.clearHeight, fy = CoworkingFile.FloorY(dto), top = fy + c.alto;
            var v = c.vacio; var n = c.nivel;

            var piso = BarcoBuilder.LitMat("Cowork_Piso", new Color(0.80f, 0.66f, 0.48f), 0.35f, 0f);
            var losa = BarcoBuilder.LitMat("Cowork_Losa", new Color(0.93f, 0.93f, 0.91f), 0.2f, 0f);
            var muro = BarcoBuilder.LitMat("Cowork_Muro", new Color(0.86f, 0.87f, 0.86f), 0.15f, 0f);
            var acento = BarcoBuilder.LitMat("Cowork_Acento", new Color32(0xE8, 0x7A, 0x2E, 255), 0.3f, 0f);
            var madera = BarcoBuilder.LitMat("Cowork_Pasamanos", new Color(0.62f, 0.45f, 0.30f), 0.4f, 0f);
            var metal = BarcoBuilder.LitMat("Cowork_Metal", new Color(0.25f, 0.27f, 0.30f), 0.6f, 0.7f);
            var led = BarcoBuilder.EmissiveMat("Cowork_Led", new Color(1f, 0.96f, 0.88f), 1.1f);
            var cielo = BarcoBuilder.EmissiveMat("Cowork_Cielo", new Color(0.66f, 0.84f, 1f), 1.25f);
            var vidrio = GreyboxBuilder.GlassMat();

            // Losa del 3er nivel (sobre el cielo del ágora) alrededor del vacío, con el canto blanco a la vista desde abajo.
            Ring(root, "Losa", n, v, y0 + 0.08f, fy - 0.03f, losa);
            Ring(root, "Piso", n, v, fy - 0.03f, fy, piso);
            Frame(root, "Canto_del_vacio", v, 0.04f, y0 - 0.06f, fy + 0.02f, losa, inside: true);

            // Baranda de vidrio con pasamanos de madera y parantes.
            Frame(root, "Baranda_vidrio", v, 0.02f, fy + 0.06f, fy + c.baranda - 0.05f, vidrio, inside: false, shadows: false);
            Frame(root, "Pasamanos", v, 0.07f, fy + c.baranda - 0.05f, fy + c.baranda, madera, inside: false);
            Frame(root, "Rodapie", v, 0.05f, fy, fy + 0.06f, metal, inside: false);
            foreach (var p in Posts(v, 1.3f)) Box(root, "Parante", p.x - 0.025f, p.x + 0.025f, p.y - 0.025f, p.y + 0.025f, fy, fy + c.baranda, metal);

            // Muros del 3er nivel (cierran la vista) y cielo con lucarna sobre el vacío.
            float t = 0.15f;
            Box(root, "Muro_N", n.x0, n.x1, n.z0, n.z0 + t, fy, top, muro);
            Box(root, "Muro_S", n.x0, n.x1, n.z1 - t, n.z1, fy, top, muro);
            Box(root, "Muro_O", n.x0, n.x0 + t, n.z0, n.z1, fy, top, muro);
            Box(root, "Muro_E", n.x1 - t, n.x1, n.z0, n.z1, fy, top, muro);
            Box(root, "Franja_E", n.x1 - t - 0.02f, n.x1 - t, v.z0 - 0.6f, v.z1 + 0.6f, fy + 1.5f, fy + 1.75f, acento);   // franja naranja del CREA
            Ring(root, "Cielo", n, v, top, top + 0.1f, losa);
            Frame(root, "Lucarna_muros", v, 0.1f, top, top + 0.6f, losa, inside: true);
            Box(root, "Lucarna_vidrio", v.x0, v.x1, v.z0, v.z1, top + 0.45f, top + 0.47f, vidrio, shadows: false);
            Box(root, "Lucarna_cielo", v.x0, v.x1, v.z0, v.z1, top + 0.6f, top + 0.62f, cielo, shadows: false);
            for (float lx = v.x1 + 1.6f; lx < n.x1 - 0.8f; lx += 2.0f)   // líneas de luz sobre las mesas
                Box(root, "Linea_de_luz", lx - 0.025f, lx + 0.025f, v.z0 - 0.4f, v.z1 + 0.4f, top - 0.012f, top - 0.002f, led, shadows: false);

            // Muebles (modelos de tools/blender/utileria.py; utileria.json trae el nombre de cada uno).
            var manifest = File.Exists(ModelsDir + "/utileria.json") ? JsonUtility.FromJson<Manifest>(File.ReadAllText(ModelsDir + "/utileria.json")) : new Manifest();
            var palette = PropsBuilder.LoadPalette();
            var cache = new Dictionary<string, Material>();
            int built = 0;
            for (int i = 0; i < c.items.Count; i++)
            {
                var it = c.items[i];
                var e = manifest.coworking.FirstOrDefault(m => m.index == i && m.kind == it.kind);
                var model = e != null ? AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/" + e.model + ".fbx") : null;
                if (model == null) { Debug.LogWarning("[Coworking] Falta el modelo de '" + it.kind + "': ejecuta tools/blender/utileria.py."); continue; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                inst.name = it.kind;
                inst.transform.SetParent(root, false);
                inst.transform.position = LayoutSpace.ToWorld(it.x, it.z, fy);
                inst.transform.rotation = Quaternion.Euler(0f, it.yaw, 0f);
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                {
                    var src = r.sharedMaterials; var dst = new Material[src.Length];
                    for (int k = 0; k < src.Length; k++) dst[k] = PropsBuilder.PropMaterial(src[k], cache, palette);
                    r.sharedMaterials = dst;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                foreach (var col in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                built++;
            }

            // Letrero en el canto del vacío del lado opuesto: se lee desde el ágora al mirar hacia arriba.
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            float zc = (v.z0 + v.z1) * 0.5f;
            Box(root, "Letrero", v.x1 - 0.05f, v.x1 - 0.04f, zc - 1.2f, zc + 1.2f, y0 - 0.06f, fy + 0.02f, acento);
            var sign = new GameObject("Letrero_texto");
            sign.transform.SetParent(root, false);
            sign.transform.position = LayoutSpace.ToWorld(v.x1 - 0.056f, zc, (y0 - 0.06f + fy + 0.02f) * 0.5f);
            sign.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);   // el TextMesh se lee desde su -Z: desde el oeste
            var tm = sign.AddComponent<TextMesh>();
            tm.font = font; tm.fontSize = 64; tm.characterSize = 0.026f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            tm.text = "COWORKING · NIVEL 3";
            var sr = sign.GetComponent<MeshRenderer>(); sr.sharedMaterial = font.material; sr.shadowCastingMode = ShadowCastingMode.Off;

            // Personas del coworking (se arman al entrar en Play, como el resto de la gente).
            if (c.personas.Count > 0)
            {
                var gente = new GameObject("Gente_cowork").AddComponent<CoworkingGente>();
                gente.transform.SetParent(root, false);
                gente.baseMaterial = BarcoBuilder.LitMat("Persona_Base", Color.white, 0.2f, 0f);
                gente.floorY = fy;
                gente.railing = new Vector2(v.x1 + 0.35f, zc);
                gente.spots = c.personas.Select(p => new Vector4(p.x, p.z, p.rumbo, (int)(Activity)System.Enum.Parse(typeof(Activity), p.actividad))).ToArray();
            }

            // El ágora tenía un panel de luz donde ahora está el vacío: se esconde el panel y la luz queda como la del cielo.
            var luces = GameObject.Find("LucesTecho");
            if (luces != null)
                foreach (Transform l in luces.transform)
                {
                    Vector2 q = LayoutSpace.ToPlan(l.position);
                    if (q.x <= v.x0 || q.x >= v.x1 || q.y <= v.z0 || q.y >= v.z1) continue;
                    foreach (var r in l.GetComponentsInChildren<Renderer>()) r.enabled = false;
                    var li = l.GetComponent<Light>(); if (li != null) li.color = new Color(0.92f, 0.96f, 1f);
                }

            // Luz del 3er nivel (cálida, sin sombras).
            foreach (var lx in new[] { (v.x0 + v.x1) * 0.5f, v.x1 + 2.6f })
            {
                var l = new GameObject("Luz_cowork").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.type = LightType.Point; l.shadows = LightShadows.None;
                l.color = new Color(1f, 0.95f, 0.88f); l.intensity = 1.4f; l.range = 7f;
                l.transform.position = LayoutSpace.ToWorld(lx, zc, top - 0.4f);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Centro Innovación] Coworking del 3er nivel: vacío de " + (v.x1 - v.x0).ToString("0.0") + " x " + (v.z1 - v.z0).ToString("0.0")
                      + " m sobre la sala " + c.room + ", " + built + " muebles de Blender.");
        }

        // Rectángulo n menos el rectángulo v (cuatro cajas).
        static void Ring(Transform root, string name, CoworkingRect n, CoworkingRect v, float y0, float y1, Material m)
        {
            Box(root, name, n.x0, n.x1, n.z0, v.z0, y0, y1, m);
            Box(root, name, n.x0, n.x1, v.z1, n.z1, y0, y1, m);
            Box(root, name, n.x0, v.x0, v.z0, v.z1, y0, y1, m);
            Box(root, name, v.x1, n.x1, v.z0, v.z1, y0, y1, m);
        }

        // Marco de espesor t sobre el borde del vacío (por dentro o por fuera del borde).
        static void Frame(Transform root, string name, CoworkingRect v, float t, float y0, float y1, Material m, bool inside, bool shadows = false)
        {
            float o = inside ? 0f : t, i = inside ? t : 0f;   // o: cuánto sale hacia la losa; i: cuánto entra al vacío
            Box(root, name, v.x0 - o, v.x1 + o, v.z0 - o, v.z0 + i, y0, y1, m, shadows);
            Box(root, name, v.x0 - o, v.x1 + o, v.z1 - i, v.z1 + o, y0, y1, m, shadows);
            Box(root, name, v.x0 - o, v.x0 + i, v.z0 + i, v.z1 - i, y0, y1, m, shadows);
            Box(root, name, v.x1 - i, v.x1 + o, v.z0 + i, v.z1 - i, y0, y1, m, shadows);
        }

        static IEnumerable<Vector2> Posts(CoworkingRect v, float step)
        {
            var pts = new List<Vector2>();
            for (int k = 0; k <= Mathf.CeilToInt((v.x1 - v.x0) / step); k++)
            {
                float x = Mathf.Min(v.x0 + k * step, v.x1);
                pts.Add(new Vector2(x, v.z0)); pts.Add(new Vector2(x, v.z1));
            }
            for (int k = 1; k < Mathf.CeilToInt((v.z1 - v.z0) / step); k++)
            {
                float z = v.z0 + k * step;
                if (z >= v.z1) break;
                pts.Add(new Vector2(v.x0, z)); pts.Add(new Vector2(v.x1, z));
            }
            return pts;
        }

        static void Box(Transform root, string name, float x0, float x1, float z0, float z1, float y0, float y1, Material m, bool shadows = false)
        {
            if (x1 - x0 < 0.001f || z1 - z0 < 0.001f || y1 - y0 < 0.001f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = LayoutSpace.ToWorld((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, (y0 + y1) * 0.5f);
            go.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            Object.DestroyImmediate(go.GetComponent<Collider>());   // no se puede tocar ni bloquea los toques del ágora
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }
    }
}
