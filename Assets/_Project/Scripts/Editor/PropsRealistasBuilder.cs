using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Props realistas de Poly Haven (CC0): prepara los FBX de Assets/Models/CentroCoquimbo y las texturas de
    /// Assets/Textures/CentroCoquimbo para URP y crea un prefab por modelo en Assets/Prefabs/PropsRealistas.
    ///  1. Texturas: normales como Normal Map, mapas de datos (ARM, rugosidad, alfa) en espacio lineal.
    ///  2. Mapas para URP Lit: ARM (R oclusión, G rugosidad, B metal) se convierte en _MetallicGlossMap (R metal, A suavidad)
    ///     y _OcclusionMap (el mismo mapa: oclusión en G); las hojas con mapa alfa se combinan con su color para recortar (alpha clip).
    ///  3. Materiales URP Lit por cada material del FBX (mismo nombre que sus texturas) y remapeo en el importador.
    ///  4. Prefab con el pivote en el piso, centrado, y la escala comprobada contra las medidas reales (medidas.json).
    /// No toca la escena.
    /// </summary>
    [NoAutoStaticsCleanup] // tabla constante de variantes
    public static class PropsRealistasBuilder
    {
        public const string ModelsDir = "Assets/Models/CentroCoquimbo";
        public const string TexturesDir = "Assets/Textures/CentroCoquimbo";
        public const string PrefabsDir = "Assets/Prefabs/PropsRealistas";
        // Tamaño importado de las texturas (los archivos son 2K): 1K basta a la distancia del recorrido y deja el kiosco ~4 veces más liviano.
        public const int MaxTexture = 1024;

        [System.Serializable] class Medida { public string id, grupo, nombre; public float[] mm; }
        [System.Serializable] class Medidas { public List<Medida> modelos = new List<Medida>(); }

        // Algunos FBX de Poly Haven traen varias variantes una al lado de la otra: se arma un prefab por variante con sus piezas.
        static readonly Dictionary<string, (string sufijo, string[] piezas)[]> Variantes = new Dictionary<string, (string, string[])[]>
        {
            { "pachira_aquatica_01", new[] {
                ("a", new[] { "pachira_aquatica_01_bark_a", "pachira_aquatica_01_leaves_a" }),
                ("b", new[] { "pachira_aquatica_01_bark_b", "pachira_aquatica_01_leaves_b" }),
                ("c", new[] { "pachira_aquatica_01_bark_c", "pachira_aquatica_01_leaves_c" }),
                ("d", new[] { "pachira_aquatica_01_bark_d", "pachira_aquatica_01_leaves_d" }) } },
            { "metal_trash_can", new[] {
                ("", new[] { "metal_trash_can", "metal_trash_can_handle_left", "metal_trash_can_handle_right" }) } },   // sin la tapa (viene suelta) ni la versión oxidada
            { "office_notepads", new[] {
                ("a4", new[] { "office_notepads_a4_stack" }),
                ("bloc_amarillo", new[] { "office_notepads_yellow_pad" }),
                ("notas_adhesivas", new[] { "office_notepads_sticky_stack" }) } },
            { "binder_notebook", new[] {
                ("abierta", new[] { "binder_notebook" }),
                ("cerrada", new[] { "binder_notebook_closed" }) } },
        };

        [MenuItem("Tools/Centro Innovación/20 Preparar props realistas (Poly Haven)")]
        public static void Menu() { Debug.Log(Run()); }

        public static string Run()
        {
            var report = new StringBuilder();
            var medidas = JsonUtility.FromJson<Medidas>(File.ReadAllText(ModelsDir + "/medidas.json"));
            PrepareTextures(ModelsDir);
            PrepareTextures(TexturesDir);

            // Texturas arquitectónicas: un material URP Lit por set.
            foreach (var dir in Directory.GetDirectories(TexturesDir))
            {
                string set = Path.GetFileName(dir);
                var m = BuildMaterial(dir.Replace('\\', '/'), set, "Mat_" + set, tiling: 1f);
                report.AppendLine("Textura " + set + ": " + (m != null ? m.name : "SIN MAPAS"));
            }

            ProjectPaths.EnsureFolder("Assets/Prefabs");
            ProjectPaths.EnsureFolder(PrefabsDir);
            report.AppendLine("Modelo | grupo | medida prefab (an × al × fo, m) | real Poly Haven | escala aplicada | materiales");
            foreach (var med in medidas.modelos)
            {
                string dir = ModelsDir + "/" + med.id, fbx = dir + "/" + med.id + ".fbx";
                var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
                if (importer == null) { report.AppendLine(med.id + " | FALTA EL FBX"); continue; }

                // Materiales: uno por material del FBX, con las texturas que comparten su nombre.
                var srcMats = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().Select(x => x.name)
                              .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)).Distinct().ToList();
                var bases = Directory.GetFiles(dir + "/textures", "*_diff_2k.*").Where(f => !f.EndsWith(".meta")).Select(f => Path.GetFileName(f)).Select(f => f.Substring(0, f.IndexOf("_diff_2k"))).Distinct().ToList();
                int mapped = 0; var missing = new List<string>();
                foreach (var sm in srcMats)
                {
                    if (med.id == "classic_laptop" && sm == "classic_laptop_screen")
                    {
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), sm), LaptopScreen());
                        mapped++; continue;
                    }
                    string b = MatchBase(sm, bases, med.id);
                    if (b == null) { missing.Add(sm); continue; }
                    var mat = BuildMaterial(dir + "/textures", b, b, 1f);
                    if (mat == null) { missing.Add(sm); continue; }
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), sm), mat);
                    mapped++;
                }
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
                importer.SaveAndReimport();

                // Prefab (o uno por variante) con pivote en el piso y escala real.
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                (string sufijo, string[] piezas)[] vars;
                if (!Variantes.TryGetValue(med.id, out vars)) vars = new[] { ("", (string[])null) };
                foreach (var va in vars)
                {
                    string name = va.sufijo.Length > 0 ? med.id + "_" + va.sufijo : med.id;
                    var root = new GameObject(name);
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    inst.transform.SetParent(root.transform, false);
                    if (va.piezas != null)
                    {
                        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                        foreach (var t in inst.transform.Cast<Transform>().ToList())
                            if (!va.piezas.Contains(t.name)) Object.DestroyImmediate(t.gameObject);
                    }
                    // Piezas sin material en el FBX (Unity les pone el "Lit" por defecto): el material principal del modelo.
                    var principal = AssetDatabase.FindAssets("t:Material", new[] { dir + "/textures" }).Select(AssetDatabase.GUIDToAssetPath)
                                    .OrderBy(x => Path.GetFileNameWithoutExtension(x) == med.id ? 0 : 1).ThenBy(x => x.Length).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault();
                    foreach (var r in inst.GetComponentsInChildren<Renderer>())
                    {
                        var ms = r.sharedMaterials; bool changed = false;
                        for (int k = 0; k < ms.Length; k++)
                            if (principal != null && (ms[k] == null || !AssetDatabase.GetAssetPath(ms[k]).StartsWith(dir))) { ms[k] = principal; changed = true; }
                        if (changed) r.sharedMaterials = ms;
                    }
                    var b0 = Bounds(inst);
                    float scale = 1f;
                    if (va.piezas == null && med.mm != null && med.mm.Length == 3)
                    {
                        float real = med.mm[2] / 1000f;   // alto real (Poly Haven: ancho, fondo, alto)
                        if (b0.size.y > 1e-4f && Mathf.Abs(real / b0.size.y - 1f) > 0.08f) scale = real / b0.size.y;
                    }
                    inst.transform.localScale *= scale;
                    var b1 = Bounds(inst);
                    inst.transform.localPosition -= new Vector3(b1.center.x, b1.min.y, b1.center.z);
                    var b2 = Bounds(inst);
                    var col = root.AddComponent<BoxCollider>();
                    col.center = b2.center; col.size = Vector3.Max(b2.size, Vector3.one * 0.01f);
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/" + name + ".prefab");
                    Object.DestroyImmediate(root);
                    string real3 = va.piezas == null && med.mm != null && med.mm.Length == 3 ? (med.mm[0] / 1000f).ToString("0.00") + " × " + (med.mm[2] / 1000f).ToString("0.00") + " × " + (med.mm[1] / 1000f).ToString("0.00") : "(variante)";
                    report.AppendLine(name + " | " + med.grupo + " | " + b2.size.x.ToString("0.00") + " × " + b2.size.y.ToString("0.00") + " × " + b2.size.z.ToString("0.00")
                                      + " | " + real3 + " | " + scale.ToString("0.###") + " | " + mapped + "/" + srcMats.Count + (missing.Count > 0 ? " (sin texturas: " + string.Join(", ", missing) + ")" : ""));
                }
            }
            SetReadable(ModelsDir, false); SetReadable(TexturesDir, false);   // en el build no hace falta la copia en CPU
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public static Material LaptopScreen()
        {
            const string path = ModelsDir + "/classic_laptop/textures/classic_laptop_screen.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Acabados/PantallaFondo_v1.png");
            mat.SetTexture("_BaseMap", texture); mat.SetColor("_BaseColor", new Color(.2f,.45f,.65f));
            mat.SetTexture("_EmissionMap", texture); mat.SetColor("_EmissionColor", new Color(.12f,.35f,.55f));
            mat.EnableKeyword("_EMISSION"); mat.SetFloat("_Smoothness", .3f);
            EditorUtility.SetDirty(mat); return mat;
        }

        static string MatchBase(string mat, List<string> bases, string id)
        {
            if (bases.Contains(mat)) return mat;
            var hit = bases.Where(b => mat.StartsWith(b) || b.StartsWith(mat) || mat.EndsWith(b.Replace(id + "_", ""))).OrderByDescending(b => b.Length).FirstOrDefault();
            if (hit != null) return hit;
            // Material sin texturas propias (p. ej. los cables de la lámpara, "Lit"): usa el material principal del modelo.
            return bases.Contains(id) ? id : bases.OrderBy(b => b.Length).FirstOrDefault();
        }

        static void PrepareTextures(string dir)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")))
                {
                    var p = f.Replace('\\', '/');
                    var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (ti == null) continue;
                    string n = Path.GetFileNameWithoutExtension(p);
                    bool normal = n.Contains("_nor_gl_"), color = n.Contains("_diff_") || n.Contains("_diffa_") || n.Contains("_emissive_");
                    var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    bool srgb = color, readable = !normal && !n.Contains("_ms_") && !n.Contains("_diffa_");
                    if (ti.textureType == type && ti.sRGBTexture == srgb && ti.isReadable == readable && ti.maxTextureSize == MaxTexture) continue;
                    ti.textureType = type; ti.sRGBTexture = srgb; ti.isReadable = readable; ti.maxTextureSize = MaxTexture;
                    ti.mipmapEnabled = true;
                    ti.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        static void SetReadable(string dir, bool on)
        {
            foreach (var f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")))
            {
                var ti = AssetImporter.GetAtPath(f.Replace('\\', '/')) as TextureImporter;
                if (ti != null && ti.isReadable != on) { ti.isReadable = on; ti.SaveAndReimport(); }
            }
        }

        static Texture2D Tex(string dir, string b, string kind)
        {
            foreach (var ext in new[] { ".jpg", ".png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + b + "_" + kind + "_2k" + ext);
                if (t != null) return t;
            }
            return null;
        }

        // Escribe un PNG generado (lineal o sRGB) y lo devuelve importado.
        static Texture2D WritePng(string path, Color32[] px, int w, int h, bool srgb, bool alpha)
        {
            var t = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false, !srgb);
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.sRGBTexture = srgb; ti.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = alpha && srgb; ti.maxTextureSize = MaxTexture; ti.isReadable = false;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color32[] Read(Texture2D t, int w, int h)
        {
            if (t.width == w && t.height == h) return t.GetPixels32();
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(t, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var c = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            c.ReadPixels(new Rect(0, 0, w, h), 0, 0); c.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = c.GetPixels32(); Object.DestroyImmediate(c);
            return px;
        }

        static Material BuildMaterial(string dir, string b, string matName, float tiling)
        {
            var diff = Tex(dir, b, "diff");
            if (diff == null) return null;
            var nor = Tex(dir, b, "nor_gl");
            var arm = Tex(dir, b, "arm");
            var rough = Tex(dir, b, "rough");
            var alphaMap = Tex(dir, b, "alpha") ?? Tex(dir, b, "opacity");
            var emis = Tex(dir, b, "emissive");

            // Un solo mapa para metal (R), oclusión (G, la que lee URP) y suavidad (A = 1 - rugosidad): sirve de _MetallicGlossMap
            // y de _OcclusionMap, así no hay un PNG aparte para la oclusión.
            string msPath = dir + "/" + b + "_ms_2k.png", daPath = dir + "/" + b + "_diffa_2k.png";
            Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>(msPath);
            var src = arm ?? rough;
            if (src != null && ms == null)
            {
                int w = src.width, h = src.height;
                var px = src.GetPixels32();
                var m = new Color32[px.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    byte r = arm != null ? px[i].g : px[i].r, metal = arm != null ? px[i].b : (byte)0, occ = arm != null ? px[i].r : (byte)255;
                    m[i] = new Color32(metal, occ, 0, (byte)(255 - r));
                }
                ms = WritePng(msPath, m, w, h, false, true);
            }
            var ao = arm != null ? ms : null;
            Texture2D baseMap = diff;
            if (alphaMap != null)
            {
                var da = AssetDatabase.LoadAssetAtPath<Texture2D>(daPath);
                if (da == null)
                {
                    int w = diff.width, h = diff.height;
                    var c = diff.GetPixels32(); var a = Read(alphaMap, w, h);
                    for (int i = 0; i < c.Length; i++) c[i].a = a[i].r;
                    da = WritePng(daPath, c, w, h, true, true);
                }
                baseMap = da;
            }

            string matPath = dir + "/" + matName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", baseMap); mat.SetColor("_BaseColor", Color.white);
            mat.SetTextureScale("_BaseMap", Vector2.one * tiling);
            if (nor != null) { mat.SetTexture("_BumpMap", nor); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
            if (ms != null) { mat.SetTexture("_MetallicGlossMap", ms); mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_Metallic", 1f); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            else { mat.SetFloat("_Smoothness", 0.3f); mat.SetFloat("_Metallic", 0f); }
            if (ao != null) { mat.SetTexture("_OcclusionMap", ao); mat.SetFloat("_OcclusionStrength", 1f); mat.EnableKeyword("_OCCLUSIONMAP"); }
            if (emis != null) { mat.SetTexture("_EmissionMap", emis); mat.SetColor("_EmissionColor", Color.white * 2f); mat.EnableKeyword("_EMISSION"); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
            if (alphaMap != null)
            {
                mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetFloat("_Cull", (float)CullMode.Off); mat.doubleSidedGI = true;
                mat.renderQueue = (int)RenderQueue.AlphaTest; mat.SetOverrideTag("RenderType", "TransparentCutout");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
