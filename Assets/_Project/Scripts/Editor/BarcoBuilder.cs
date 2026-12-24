using System.Collections.Generic;
using System.IO;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Construye la sala 4 "Navega en barco" desde el plano calculado en Core (BarcoPlanner): cubierta de madera fija,
    /// palo mayor sobre el pilar, timón, pantalla envolvente con el horizonte nocturno, piso de agua con espuma y cielo estrellado.
    /// Se puede regenerar cuantas veces haga falta (borra y rehace el objeto "Barco").
    /// </summary>
    public static class BarcoBuilder
    {
        const string MeshDir = ProjectPaths.Root + "/Art/Meshes";
        const string TexDir = ProjectPaths.Root + "/Art/Textures";
        const string ShaderPrefix = "CentroInnovacion/Barco/";

        [MenuItem("Tools/Centro Innovación/6 Regenerar sala del barco (escena abierta)")]
        public static void BuildInOpenScene()
        {
            var dto = GreyboxBuilder.LoadValidated();
            if (dto == null) return;
            var barco = Build(dto);
            if (barco == null) return;
            var tour = Object.FindAnyObjectByType<TourController>();
            if (tour != null) { tour.barco = barco; EditorUtility.SetDirty(tour); }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Centro Innovación] Sala del barco regenerada" + (tour == null ? " (no hay TourController en la escena: enlázalo a mano o usa '4 Generar escena')." : "."));
        }

        /// <summary>Construye la sala en la escena abierta. Devuelve null si el plano no pasa las reglas B01-B09.</summary>
        public static BarcoExperience Build(LayoutDto dto)
        {
            var plan = BarcoPlanner.Plan(dto);
            if (!Report(BarcoValidator.Validate(dto, plan)))
            {
                Debug.LogError("[Centro Innovación] La sala del barco tiene errores de geometría; no se construye.");
                return null;
            }

            var old = GameObject.Find("Barco");
            if (old != null) Object.DestroyImmediate(old);
            ProjectPaths.EnsureFolder(ProjectPaths.Materials);
            ProjectPaths.EnsureFolder(MeshDir);

            var root = new GameObject("Barco").transform;
            float h = dto.shell.clearHeight;
            float deckH = plan.deckHeight;

            // ---- Materiales ----
            var matHorizon = ShaderMat("Barco_Horizonte", ShaderPrefix + "Horizonte");
            var matWater = ShaderMat("Barco_Agua", ShaderPrefix + "Agua");
            var matStars = ShaderMat("Barco_Estrellas", ShaderPrefix + "Estrellas");
            var matDeck = LitMat("Barco_Cubierta", Color.white, 0.22f, 0f, WoodTexture());
            var matWood = LitMat("Barco_MaderaOscura", new Color32(0x4A, 0x2E, 0x18, 255), 0.3f, 0f);
            var matBrass = LitMat("Barco_Laton", new Color32(0xC9, 0x9A, 0x3C, 255), 0.55f, 0.6f);
            var matRope = LitMat("Barco_Cuerda", new Color32(0xB9, 0xA2, 0x78, 255), 0.1f, 0f);
            var matLamp = EmissiveMat("Barco_Farol", new Color32(0xFF, 0xB8, 0x5C, 255), 2.2f);

            // ---- Cubierta (fija) con collider: el NavMesh la ve como piso caminable (escalón de 8 cm) ----
            var deck = Obj("Cubierta", root, SaveMesh("Barco_Cubierta", DeckMesh(plan)), matDeck, false);
            deck.AddComponent<MeshCollider>();

            // ---- Piso de agua, pantalla y cielorraso ----
            var water = Obj("PisoAgua", root, SaveMesh("Barco_Agua", WaterMesh(plan, dto)), matWater, true);
            var screen = Obj("PantallaHorizonte", root, SaveMesh("Barco_Pantalla", ScreenMesh(plan)), matHorizon, true);
            screen.AddComponent<MeshCollider>();   // los toques en la pantalla no mandan al visitante detrás de ella
            var ceiling = Obj("CieloEstrellado", root, SaveMesh("Barco_Cielo", CeilingMesh(plan, h)), matStars, true);

            // Cielorraso que solo proyecta sombra: evita que la luz del sol del greybox entre a la sala oscura.
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "TechoSombra";
            Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.transform.SetParent(root, false);
            roof.transform.position = LayoutSpace.ToWorld((plan.roomX0 + plan.roomX1) / 2f, (plan.roomZ0 + plan.roomZ1) / 2f, h + 0.05f);
            roof.transform.localScale = new Vector3(plan.roomX1 - plan.roomX0, 0.1f, plan.roomZ1 - plan.roomZ0);
            roof.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;

            // ---- Barandas (la popa queda abierta: es la entrada desde las puertas) ----
            var rails = new GameObject("Barandas").transform; rails.SetParent(root, false);
            var north = new List<Vector3>(); var south = new List<Vector3>();
            float xEnd = plan.deckX1 - 0.6f;
            for (float x = plan.deckX0 + 0.35f; x <= xEnd + 0.01f; x += 0.55f)
            {
                float w = plan.DeckHalfWidthAt(x) - 0.10f;
                north.Add(P(x, plan.deckZ - w, deckH)); south.Add(P(x, plan.deckZ + w, deckH));
            }
            foreach (var side in new[] { north, south })
            {
                foreach (var b in side)
                    Seg(rails, "Poste", b, b + Vector3.up * 0.9f, 0.025f, matWood);
                for (int i = 0; i + 1 < side.Count; i++)
                {
                    Seg(rails, "Baranda", side[i] + Vector3.up * 0.9f, side[i + 1] + Vector3.up * 0.9f, 0.02f, matWood);
                    Seg(rails, "Baranda baja", side[i] + Vector3.up * 0.45f, side[i + 1] + Vector3.up * 0.45f, 0.015f, matWood);
                }
            }
            if (north.Count > 0)
            {
                Seg(rails, "Baranda proa", north[north.Count - 1] + Vector3.up * 0.9f, south[south.Count - 1] + Vector3.up * 0.9f, 0.02f, matWood);
                Seg(rails, "Baranda proa baja", north[north.Count - 1] + Vector3.up * 0.45f, south[south.Count - 1] + Vector3.up * 0.45f, 0.015f, matWood);
            }

            // ---- Palo mayor: forra el pilar existente (0,35 m de lado) con un mástil de madera ----
            if (plan.hasMast)
            {
                var mast = new GameObject("PaloMayor").transform; mast.SetParent(root, false);
                Seg(mast, "Mastil", P(plan.mastX, plan.mastZ, deckH), P(plan.mastX, plan.mastZ, h - 0.02f), 0.27f, matWood);
                Seg(mast, "Verga", P(plan.mastX, plan.mastZ - 0.95f, 2.35f), P(plan.mastX, plan.mastZ + 0.95f, 2.35f), 0.035f, matWood);
                foreach (float s in new[] { -1f, 1f })
                {
                    float x = plan.mastX - 0.15f;
                    float w = plan.DeckHalfWidthAt(x) - 0.10f;
                    Seg(mast, "Obenque", P(plan.mastX, plan.mastZ + s * 0.9f, 2.3f), P(x, plan.deckZ + s * w, deckH + 0.9f), 0.008f, matRope);
                }
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lamp.name = "Farol";
                Object.DestroyImmediate(lamp.GetComponent<Collider>());
                lamp.transform.SetParent(mast, false);
                lamp.transform.position = P(plan.mastX - 0.34f, plan.mastZ, 2.0f);
                lamp.transform.localScale = Vector3.one * 0.14f;
                lamp.GetComponent<Renderer>().sharedMaterial = matLamp;
                var l = new GameObject("Luz del farol").AddComponent<Light>();
                l.transform.SetParent(mast, false); l.transform.position = lamp.transform.position + Vector3.up * 0.05f;
                l.type = LightType.Point; l.color = new Color32(0xFF, 0xB0, 0x60, 255); l.intensity = 1.6f; l.range = 3.6f; l.shadows = LightShadows.None;
            }

            // ---- Timón: columna de madera y rueda de 8 rayos que gira sobre el eje de la proa ----
            var helmRoot = new GameObject("Timon").transform; helmRoot.SetParent(root, false);
            Seg(helmRoot, "Columna", P(plan.helmX, plan.helmZ, deckH), P(plan.helmX, plan.helmZ, deckH + 0.9f), 0.12f, matWood);
            Seg(helmRoot, "Tapa", P(plan.helmX, plan.helmZ, deckH + 0.9f), P(plan.helmX, plan.helmZ, deckH + 0.94f), 0.15f, matBrass);
            var wheel = new GameObject("Rueda").transform; wheel.SetParent(helmRoot, false);
            Vector3 hub = P(plan.helmX - 0.16f, plan.helmZ, deckH + 1.02f);
            wheel.position = hub;
            var ring = Obj("Aro", wheel, SaveMesh("Barco_AroTimon", TorusMesh(0.2f, 0.018f, 40, 8)), matWood, false);
            ring.transform.position = hub;
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                var spoke = Seg(wheel, "Rayo", hub + dir * 0.03f, hub + dir * 0.26f, 0.012f, matWood);
                spoke.transform.SetParent(wheel, true);
            }
            var hubGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hubGo.name = "Eje"; Object.DestroyImmediate(hubGo.GetComponent<Collider>());
            hubGo.transform.SetParent(wheel, false); hubGo.transform.position = hub; hubGo.transform.localScale = Vector3.one * 0.09f;
            hubGo.GetComponent<Renderer>().sharedMaterial = matBrass;
            var helm = helmRoot.gameObject.AddComponent<ShipHelmController>();
            helm.wheel = wheel;

            // ---- Luz de luna sobre la cubierta (fría, suave, sin sombras) ----
            var moon = new GameObject("Luz de luna").AddComponent<Light>();
            moon.transform.SetParent(root, false);
            moon.transform.position = P(plan.viewerX, plan.viewerZ, h - 0.25f);
            moon.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            moon.type = LightType.Spot; moon.spotAngle = 85f; moon.range = 6f; moon.intensity = 1.1f;
            moon.color = new Color32(0x8C, 0xA6, 0xE6, 255); moon.shadows = LightShadows.None;

            // ---- Experiencia: enlaza materiales y rueda ----
            var exp = root.gameObject.AddComponent<BarcoExperience>();
            exp.helm = helm;
            exp.screenRenderer = screen.GetComponent<Renderer>();
            exp.waterRenderer = water.GetComponent<Renderer>();
            exp.ceilingRenderer = ceiling.GetComponent<Renderer>();
            float radius = plan.AverageRadius;
            float up = Mathf.Atan((plan.screenTop - plan.eyeHeight) / radius) * Mathf.Rad2Deg;
            float down = Mathf.Atan((plan.eyeHeight - plan.screenBottom) / radius) * Mathf.Rad2Deg;
            exp.verticalDegrees = up + down;
            exp.horizonV = down / (up + down);
            exp.deck = new Vector4((plan.deckX0 + plan.deckX1) / 2f, -plan.deckZ, (plan.deckX1 - plan.deckX0) / 2f, plan.deckHalfBeam);

            AssetDatabase.SaveAssets();
            return exp;
        }

        static bool Report(List<ValidationIssue> issues)
        {
            int errors = 0;
            foreach (var i in issues)
            {
                string msg = "[Barco " + i.Code + "] " + i.Message;
                if (i.Severity == Severity.Error) { Debug.LogError(msg); errors++; }
                else if (i.Severity == Severity.Warning) Debug.LogWarning(msg);
                else Debug.Log(msg);
            }
            return errors == 0;
        }

        static Vector3 P(float planX, float planZ, float y) { return LayoutSpace.ToWorld(planX, planZ, y); }

        // ---- Mallas ------------------------------------------------------------------------------------------

        class MeshBuilder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            public int V(Vector3 p, Vector2 u) { v.Add(p); uv.Add(u); return v.Count - 1; }

            /// <summary>Triángulo orientado para que su cara frontal mire hacia 'facing' (Unity: horario = frente).</summary>
            public void Tri(int a, int b, int c, Vector3 facing)
            {
                var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, facing) < 0f) { int s = b; b = c; c = s; }
                t.Add(a); t.Add(b); t.Add(c);
            }

            public void Quad(int a, int b, int c, int d, Vector3 facing) { Tri(a, b, c, facing); Tri(a, c, d, facing); }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
        }

        static Mesh DeckMesh(BarcoPlan p)
        {
            var b = new MeshBuilder();
            const int n = 28;
            float h = p.deckHeight;
            var xs = new float[n + 1]; var zN = new float[n + 1]; var zS = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                xs[i] = Mathf.Lerp(p.deckX0, p.deckX1, i / (float)n);
                float w = p.DeckHalfWidthAt(xs[i]);
                zN[i] = p.deckZ - w; zS[i] = p.deckZ + w;
            }
            // Superficie: las tablas corren a lo largo del barco (eje X).
            var tn = new int[n + 1]; var ts = new int[n + 1];
            for (int i = 0; i <= n; i++)
            {
                tn[i] = b.V(P(xs[i], zN[i], h), new Vector2(xs[i] / 1.2f, zN[i] / 0.9f));
                ts[i] = b.V(P(xs[i], zS[i], h), new Vector2(xs[i] / 1.2f, zS[i] / 0.9f));
            }
            for (int i = 0; i < n; i++) b.Quad(tn[i], ts[i], ts[i + 1], tn[i + 1], Vector3.up);
            // Costados (norte en planta = +Z en el mundo) y popa recta.
            for (int i = 0; i < n; i++)
            {
                int a0 = b.V(P(xs[i], zN[i], 0f), new Vector2(xs[i] / 1.2f, 0f)), a1 = b.V(P(xs[i + 1], zN[i + 1], 0f), new Vector2(xs[i + 1] / 1.2f, 0f));
                int a2 = b.V(P(xs[i + 1], zN[i + 1], h), new Vector2(xs[i + 1] / 1.2f, h)), a3 = b.V(P(xs[i], zN[i], h), new Vector2(xs[i] / 1.2f, h));
                b.Quad(a0, a1, a2, a3, Vector3.forward);
                int c0 = b.V(P(xs[i], zS[i], 0f), new Vector2(xs[i] / 1.2f, 0f)), c1 = b.V(P(xs[i + 1], zS[i + 1], 0f), new Vector2(xs[i + 1] / 1.2f, 0f));
                int c2 = b.V(P(xs[i + 1], zS[i + 1], h), new Vector2(xs[i + 1] / 1.2f, h)), c3 = b.V(P(xs[i], zS[i], h), new Vector2(xs[i] / 1.2f, h));
                b.Quad(c0, c1, c2, c3, Vector3.back);
            }
            int s0 = b.V(P(xs[0], zN[0], 0f), Vector2.zero), s1 = b.V(P(xs[0], zS[0], 0f), Vector2.right);
            int s2 = b.V(P(xs[0], zS[0], h), Vector2.one), s3 = b.V(P(xs[0], zN[0], h), Vector2.up);
            b.Quad(s0, s1, s2, s3, Vector3.left);
            return b.ToMesh("Barco_Cubierta");
        }

        static Mesh WaterMesh(BarcoPlan p, LayoutDto d)
        {
            var b = new MeshBuilder();
            float t = d.shell.wallThickness / 2f;
            float x0 = p.roomX0 + t, x1 = p.roomX1 - t, z0 = Mathf.Max(p.roomZ0, d.shell.wallThickness), z1 = p.roomZ1 - t;
            const float y = 0.012f;
            int a = b.V(P(x0, z0, y), Vector2.zero), c = b.V(P(x1, z0, y), Vector2.right), e = b.V(P(x1, z1, y), Vector2.one), f = b.V(P(x0, z1, y), Vector2.up);
            b.Quad(a, c, e, f, Vector3.up);
            return b.ToMesh("Barco_Agua");
        }

        static Mesh CeilingMesh(BarcoPlan p, float clearHeight)
        {
            var b = new MeshBuilder();
            float y = clearHeight - 0.02f;
            int a = b.V(P(p.roomX0 + 0.1f, p.roomZ0 + 0.1f, y), Vector2.zero), c = b.V(P(p.roomX1 - 0.1f, p.roomZ0 + 0.1f, y), Vector2.right);
            int e = b.V(P(p.roomX1 - 0.1f, p.roomZ1 - 0.1f, y), Vector2.one), f = b.V(P(p.roomX0 + 0.1f, p.roomZ1 - 0.1f, y), Vector2.up);
            b.Quad(a, c, e, f, Vector3.down);
            return b.ToMesh("Barco_Cielo");
        }

        // Pantalla en U: una tira vertical por muestra de ángulo; uv.x = grados desde la proa, uv.y = 0..1.
        static Mesh ScreenMesh(BarcoPlan p)
        {
            var b = new MeshBuilder();
            int n = p.screen.Count;
            var lo = new int[n]; var hi = new int[n];
            for (int i = 0; i < n; i++)
            {
                var s = p.screen[i];
                lo[i] = b.V(P(s.x, s.z, p.screenBottom), new Vector2(s.theta, 0f));
                hi[i] = b.V(P(s.x, s.z, p.screenTop), new Vector2(s.theta, 1f));
            }
            for (int i = 0; i + 1 < n; i++)
            {
                float mid = (p.screen[i].theta + p.screen[i + 1].theta) / 2f;
                if (p.notches.Exists(x => x.Contains(mid))) continue;   // hueco de la salida de emergencia
                var s = p.screen[i];
                Vector3 toViewer = (P(p.viewerX, p.viewerZ, 0f) - P(s.x, s.z, 0f)).normalized;
                b.Quad(lo[i], lo[i + 1], hi[i + 1], hi[i], toViewer);
            }
            return b.ToMesh("Barco_Pantalla");
        }

        // Toro con eje en X: el aro del timón queda en el plano YZ (vertical, mirando a popa).
        static Mesh TorusMesh(float major, float minor, int segs, int sides)
        {
            var b = new MeshBuilder();
            var idx = new int[segs + 1, sides + 1];
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                Vector3 radial = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                for (int j = 0; j <= sides; j++)
                {
                    float c = j / (float)sides * Mathf.PI * 2f;
                    Vector3 n = radial * Mathf.Cos(c) + Vector3.right * Mathf.Sin(c);
                    idx[i, j] = b.V(radial * major + n * minor, new Vector2(i / (float)segs, j / (float)sides));
                }
            }
            for (int i = 0; i < segs; i++)
                for (int j = 0; j < sides; j++)
                {
                    float a = (i + 0.5f) / segs * Mathf.PI * 2f, c = (j + 0.5f) / sides * Mathf.PI * 2f;
                    Vector3 radial = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                    Vector3 facing = radial * Mathf.Cos(c) + Vector3.right * Mathf.Sin(c);
                    b.Quad(idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], idx[i, j + 1], facing);
                }
            return b.ToMesh("Barco_AroTimon");
        }

        internal static Mesh SaveMesh(string name, Mesh mesh)
        {
            string path = MeshDir + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        // ---- Objetos y materiales -----------------------------------------------------------------------------

        static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, bool noShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (noShadows) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            return go;
        }

        // Cilindro entre dos puntos del mundo (el cilindro de Unity mide 2 de alto y 1 de diámetro).
        static GameObject Seg(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            Vector3 d = b - a;
            go.transform.position = (a + b) / 2f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            go.transform.localScale = new Vector3(radius * 2f, d.magnitude / 2f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        internal static Material ShaderMat(string name, string shaderName)
        {
            string path = ProjectPaths.Materials + "/" + name + ".mat";
            var sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogError("[Barco] No se encontró el shader '" + shaderName + "'. Revisa la Consola: probablemente hay un error de compilación en Assets/_Project/Shaders.");
                sh = Shader.Find("Universal Render Pipeline/Unlit");
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != sh) m.shader = sh;
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Material LitMat(string name, Color color, float smoothness, float metallic, Texture2D tex = null)
        {
            string path = ProjectPaths.Materials + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Material EmissiveMat(string name, Color color, float intensity)
        {
            var m = LitMat(name, color, 0.4f, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            // URP 17.7 solo deja _EMISSION encendido si está RealtimeDirectEmission: sin esa marca, al guardar el material
            // URP apaga la emisión y el objeto se ve negro (pasó con el farol).
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission | MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Tablas de cubierta (6 filas de 15 cm en 90 cm, 1,2 m de largo), generadas por código y repetibles sin costuras.</summary>
        static Texture2D WoodTexture()
        {
            string path = TexDir + "/CubiertaMadera.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            ProjectPaths.EnsureFolder(TexDir);

            const int W = 512, H = 512, rows = 6;
            var rnd = new System.Random(4);
            var tone = new float[rows]; var ph1 = new float[rows]; var ph2 = new float[rows]; var joint = new float[rows];
            for (int r = 0; r < rows; r++) { tone[r] = 0.35f + 0.45f * (float)rnd.NextDouble(); ph1[r] = (float)rnd.NextDouble(); ph2[r] = (float)rnd.NextDouble(); joint[r] = (float)rnd.NextDouble(); }
            var dark = new Color(0.27f, 0.16f, 0.08f); var light = new Color(0.62f, 0.42f, 0.24f);
            var px = new Color32[W * H];
            int rowH = H / rows;
            for (int y = 0; y < H; y++)
            {
                int row = Mathf.Min(rows - 1, y / rowH);
                float ly = (y % rowH) / (float)rowH;
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W;
                    // Veta: senos con frecuencia entera en u, así la textura se repite sin cortes.
                    float g = 0.5f + 0.16f * Mathf.Sin(Mathf.PI * 2f * (2f * u + ph1[row] + 0.25f * Mathf.Sin(Mathf.PI * 2f * (ly * 3f + ph2[row]))))
                                   + 0.08f * Mathf.Sin(Mathf.PI * 2f * (9f * u + ph2[row]))
                                   + ((float)rnd.NextDouble() - 0.5f) * 0.06f;
                    Color c = Color.Lerp(dark, light, Mathf.Clamp01(tone[row] * 0.55f + g * 0.55f));
                    if (ly < 0.035f || ly > 0.965f) c *= 0.45f;                                  // junta entre tablas
                    float dj = Mathf.Abs(u - joint[row]); if (dj > 0.5f) dj = 1f - dj;
                    if (dj < 0.004f) c *= 0.5f;                                                  // empalme de tabla
                    px[y * W + x] = c;
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null) { imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 8; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
