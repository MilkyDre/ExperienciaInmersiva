using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Piso 2 de Centro_Tour: cambia el mobiliario antiguo por la línea moderna (tools/blender/mobiliario_moderno.py), pone pisos de tablas,
    /// microcemento, alfombra y listones, y hornea la luz (menú 30). Las salas de innovación son estáticas: con la luz horneada tienen
    /// rebote y sombras suaves reales, y en 4K no pagan luces en tiempo real. El Piso 1 conserva sus luces e interacciones.
    /// Se puede repetir: borra lo que generó antes. Va después del menú 27 y del 28 (que regenera sus listas de visibilidad).
    /// </summary>
    public static class MobiliarioModernoBuilder
    {
        const string Models = ProjectPaths.Root + "/Art/Models/Moderno", Tex = ProjectPaths.Root + "/Art/Textures/Moderno", Mats = ProjectPaths.Root + "/Art/Materials/Moderno";
        const string MeshPath = Models + "/Terminaciones.asset", RootName = "Mobiliario_moderno";
        static Transform root; static Dictionary<string, Material> cache; static bool firstMesh;

        [MenuItem("Tools/Centro Innovación/29 Mobiliario moderno y terminaciones del Piso 2")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != CentroTourBuilder.ScenePath) throw new InvalidOperationException("Abrir Centro_Tour fuera de Play.");
            ProjectPaths.EnsureFolder(Mats); cache = new Dictionary<string, Material>(); PrepareImports();
            var old = GameObject.Find(RootName); if (old != null) Object.DestroyImmediate(old);
            root = new GameObject(RootName).transform;
            AssetDatabase.DeleteAsset(MeshPath); firstMesh = true;

            var fit = GameObject.Find("Distribucion_por_pisos").transform;
            RemoveOld(fit);
            Shell(); Finishes(); Furniture(); Luminaires(); Probes(); Statics(); LowerFloor(); Visibility();
            CentroTourBuilder.RefreshRoute();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("[Moderno] Mobiliario y terminaciones aplicados. Falta hornear la luz (menú 30).");
        }

        // ---- Retiro de lo antiguo -----------------------------------------------------------------------------------

        static void RemoveOld(Transform fit)
        {
            foreach (Transform room in fit)
            {
                if (!room.name.StartsWith("Piso 2")) continue;
                foreach (Transform t in room.Cast<Transform>().ToArray())
                {
                    if (t.name.StartsWith("Pantalla S")) continue;                                         // pantallas de muro con contenido propio
                    if (t.name.StartsWith("Sala "))
                    {
                        foreach (Transform c in t.Cast<Transform>().ToArray())
                            if (!(c.name.StartsWith("Limite estacion") || c.name.StartsWith("Plafon RV") || c.name.StartsWith("Difusor RV") || c.name == "potted_plant_02")) Object.DestroyImmediate(c.gameObject);
                        continue;
                    }
                    Object.DestroyImmediate(t.gameObject);                                                 // cowork, luces y paneles de cielo
                }
            }
            var finish = GameObject.Find("Acabados_IFC").transform;
            foreach (Transform t in finish.Cast<Transform>().ToArray())
                if (t.name == "Panel acústico cowork" || t.name == "Macetero cowork" || t.name == "Alfombra cowork") Object.DestroyImmediate(t.gameObject);
            var detail = GameObject.Find("Detalle_arquitectonico");
            if (detail != null)
                foreach (Transform t in detail.transform.Cast<Transform>().ToArray())
                    if (t.name == "Cuaderno de trabajo" || t.name == "Hojas" || t.name == "Lapiz" || t.name == "Vaso ceramica") Object.DestroyImmediate(t.gameObject);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.transform.position.y > -.3f) Object.DestroyImmediate(l.gameObject);
            var agora = fit.Find("Piso 2 · Ágora y conversatorio");
            foreach (var r in agora.GetComponentsInChildren<Renderer>(true)) if (r.name == "Respaldo") r.enabled = false;   // lo reemplazan los listones
        }

        // ---- Edificio: superficies del Piso 2 aparte, con coordenadas para la luz horneada -------------------------------

        static void Shell()
        {
            var shell = GameObject.Find("Edificio_IFC").transform;
            var done = shell.Find("Piso_superior");
            if (done == null)
            {
                // La losa del Piso 2 venía en la malla del Piso 1: se separa su cara superior. El colisionador no cambia.
                var src = shell.Find("Hormigon_solido_P1"); var mf = src.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles;
                List<int> up = new List<int>(), low = new List<int>();
                for (int i = 0; i < t.Length; i += 3) (Mathf.Min(v[t[i]].y, v[t[i + 1]].y, v[t[i + 2]].y) > -.32f ? up : low).AddRange(new[] { t[i], t[i + 1], t[i + 2] });
                string path = AssetDatabase.GetAssetPath(m);
                foreach (var part in new[] { new KeyValuePair<string, List<int>>("Piso_superior", up), new KeyValuePair<string, List<int>>("Piso_inferior", low) })
                {
                    var mesh = new Mesh { name = part.Key, indexFormat = IndexFormat.UInt32 };
                    mesh.vertices = v; mesh.normals = m.normals; mesh.tangents = m.tangents; mesh.uv = m.uv; mesh.triangles = part.Value.ToArray(); mesh.Optimize(); mesh.RecalculateBounds();
                    AssetDatabase.AddObjectToAsset(mesh, path);
                    if (part.Key == "Piso_inferior") { mf.sharedMesh = mesh; continue; }
                    var o = new GameObject(part.Key); o.transform.SetParent(shell, false); o.AddComponent<MeshFilter>().sharedMesh = mesh; o.AddComponent<MeshRenderer>();
                }
            }
            foreach (var n in new[] { "Piso_superior", "Hormigon_solido_P2" }) shell.Find(n).GetComponent<MeshRenderer>().sharedMaterial = M("Microcemento");
            shell.Find("Muros_solido_P2").GetComponent<MeshRenderer>().sharedMaterial = M("Muro_blanco");
            shell.Find("Metal_solido_P2").GetComponent<MeshRenderer>().sharedMaterial = M("Pilar_claro");
            shell.Find("Hormigon_solido_P1").GetComponent<MeshRenderer>().sharedMaterial = M("Microcemento_oscuro");   // salas inmersivas: sin baldosas
            foreach (Transform t in shell)
            {
                if ((!t.name.EndsWith("_P2") && t.name != "Piso_superior") || t.name == LowerCeiling) continue;
                if (t.name.StartsWith("Vidrio")) continue;
                if (t.name.StartsWith("Acab_Cielo")) t.GetComponent<MeshRenderer>().sharedMaterial = M("Cielo_blanco");
                var mesh = t.GetComponent<MeshFilter>().sharedMesh;
                { UnwrapParam u; UnwrapParam.SetDefaults(out u); u.packMargin = .006f; Unwrapping.GenerateSecondaryUVSet(mesh, u); EditorUtility.SetDirty(mesh); }
            }
        }

        static void Finishes()
        {
            var g = Group("Terminaciones");
            Floor(g, "Tablas cowork", 14.65f, 25.75f, -4.72f, -.32f, 0f, "Tablas"); Floor(g, "Tablas aprendizaje", 9.35f, 14.5f, -13.48f, -9.05f, 0f, "Tablas");
            Floor(g, "Alfombra videojuegos", 26.0f, 37.7f, -13.45f, -9.08f, .6f, "Alfombra"); Floor(g, "Tablas RV", 26.0f, 35.4f, -4.72f, -.35f, .6f, "Tablas");
            Floor(g, "Cubierta bahía pirata", 26.0f, 31.5f, -13.45f, -8.52f, -3.55f, "Tablas_oscuras");
            Slats(g, "Listones cowork", 17.0f, 23.6f, .10f, 2.62f, -.385f, -1);
            Slats(g, "Listones aprendizaje", 9.9f, 13.5f, .0f, 2.62f, -9.175f, -1); Slats(g, "Listones ágora", 9.9f, 13.5f, .0f, 2.62f, -9.135f, 1);
            Floor(g, "Tablas recepción", 5.0f, 9.3f, -13.47f, -9.22f, 0f, "Tablas");
            Floor(g, "Tablas exposiciones", 37.85f, 45.1f, -8.9f, -2.08f, .6f, "Tablas"); Floor(g, "Tablas exposiciones salón", 45.1f, 49.45f, -8.9f, -.32f, .6f, "Tablas");
            Hall(g);
        }

        // Nave de Melgarejo: cumbrera en x = 40,1 y caída hacia la calle.
        static float Roof(float x) { return x < 40.1f ? 7.17f - (40.1f - x) * .266f : 7.17f - (x - 40.1f) * .2645f; }

        /// <summary>Cielo oscuro bajo la techumbre, vigas a la vista y hastiales: sobre los muros laterales quedaban triángulos abiertos al exterior.</summary>
        static void Hall(Transform g)
        {
            const float x0 = 37.9f, xr = 40.1f, x1 = 49.55f, z0 = -13.5f, z1 = -.30f;
            Quad(g, "Cielo nave poniente", new Vector3(x0, Roof(x0) - .05f, z0), new Vector3(xr, Roof(xr) - .05f, z0), new Vector3(xr, Roof(xr) - .05f, z1), new Vector3(x0, Roof(x0) - .05f, z1), "Cielo_grafito");
            Quad(g, "Cielo nave oriente", new Vector3(xr, Roof(xr) - .05f, z0), new Vector3(x1, Roof(x1) - .05f, z0), new Vector3(x1, Roof(x1) - .05f, z1), new Vector3(xr, Roof(xr) - .05f, z1), "Cielo_grafito");
            foreach (float z in new[] { -.34f, -13.46f })
            {
                float a = 35.45f, y = 3.2f; bool north = z > -5f;
                foreach (var q in new[] { new Vector2(a, xr), new Vector2(xr, x1) })
                {
                    Vector3 p = new Vector3(q.x, y, z), n = new Vector3(q.y, y, z), h = new Vector3(q.y, Roof(q.y), z), k = new Vector3(q.x, Roof(q.x), z);
                    if (north) Quad(g, "Hastial", p, k, h, n, "Muro_blanco"); else Quad(g, "Hastial", n, h, k, p, "Muro_blanco");
                }
            }
            Quad(g, "Hastial poniente", new Vector3(37.92f, 3.8f, z0), new Vector3(37.92f, Roof(37.92f), z0), new Vector3(37.92f, Roof(37.92f), z1), new Vector3(37.92f, 3.8f, z1), "Muro_blanco");
            foreach (float z in new[] { -1.0f, -3.15f, -5.9f, -8.3f, -10.8f, -13.0f })
            {
                Beam(g, new Vector3(x0, Roof(x0) - .20f, z), new Vector3(xr + .03f, Roof(xr) - .20f, z)); Beam(g, new Vector3(xr - .03f, Roof(xr) - .20f, z), new Vector3(x1, Roof(x1) - .20f, z));
            }
        }

        static void Quad(Transform g, string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d, string mat)
        {
            float w = (d - a).magnitude, h = (b - a).magnitude;
            var m = new Mesh { name = name, vertices = new[] { a, b, c, d }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, uv = new[] { new Vector2(0, 0), new Vector2(0, h), new Vector2(w, h), new Vector2(w, 0) } };
            m.RecalculateNormals(); Put(g, m, M(mat));
        }

        /// <summary>Viga de 12 x 28 cm entre dos puntos del plano XY; la veta va a lo largo.</summary>
        static void Beam(Transform g, Vector3 a, Vector3 b)
        {
            Vector3 l = b - a, s = Vector3.forward * .06f, u = Vector3.Cross(Vector3.forward, l).normalized * .14f; float n = l.magnitude;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var side = new[] { s - u, -s - u, -s + u, s + u };
            for (int i = 0; i < 4; i++)
            {
                int k = v.Count; Vector3 p = side[i], q = side[(i + 1) % 4]; float w = (q - p).magnitude; v.AddRange(new[] { a + p, a + q, b + q, b + p }); uv.AddRange(new[] { new Vector2(i * .37f, 0), new Vector2(i * .37f + w, 0), new Vector2(i * .37f + w, n), new Vector2(i * .37f, n) });
                bool flip = Vector3.Dot(Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]), p + q) < 0; t.AddRange(flip ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            var m = new Mesh { name = "Viga" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); Put(g, m, M("Roble_oscuro_veta"));
        }

        static void Block(Transform g, string name, Vector3 c, Vector3 size, string mat)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = name; o.transform.SetParent(g, false); o.transform.position = c; o.transform.localScale = size; o.GetComponent<MeshRenderer>().sharedMaterial = M(mat);
        }

        static void Floor(Transform g, string name, float x0, float x1, float z0, float z1, float y, string mat)
        {
            y += .006f;
            var m = new Mesh { name = name, vertices = new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, uv = new[] { new Vector2(x0, z0), new Vector2(x0, z1), new Vector2(x1, z1), new Vector2(x1, z0) } };
            m.RecalculateNormals(); Put(g, m, M(mat));
        }

        /// <summary>Muro de listones de roble de 40 mm sobre fieltro oscuro. dir: hacia qué lado de Z mira.</summary>
        static void Slats(Transform g, string name, float x0, float x1, float y0, float y1, float z, int dir)
        {
            List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>(); List<Vector2> uv = new List<Vector2>();
            Action<Vector3, Vector3, Vector3, Vector2> quad = (o, a, b, u) =>
            {
                int k = v.Count; v.AddRange(new[] { o, o + a, o + a + b, o + b }); uv.AddRange(new[] { u, u + new Vector2(0, a.magnitude), u + new Vector2(b.magnitude, a.magnitude), u + new Vector2(b.magnitude, 0) }); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            };
            const float w = .040f, step = .060f, d = .024f; int n = Mathf.FloorToInt((x1 - x0) / step);
            Vector3 up = Vector3.up * (y1 - y0), f = Vector3.forward * dir;
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * step; var u = new Vector2(Mathf.Repeat(Mathf.Sin(i * 12.99f) * 437.6f, 1.8f), Mathf.Repeat(Mathf.Sin(i * 78.23f) * 915.3f, 1.8f));
                Vector3 l = new Vector3(dir < 0 ? x : x + w, y0, z), r = Vector3.right * -dir;
                quad(l + f * d, up, r * w, u); quad(l, up, f * d, u); quad(l + r * w + f * d, up, -f * d, u + Vector2.right * w);
            }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); Put(g, m, M("Roble_liston"));
            v.Clear(); t.Clear(); uv.Clear(); quad(new Vector3(dir < 0 ? x0 : x1, y0, z), up, Vector3.right * -dir * (x1 - x0), Vector2.zero);
            m = new Mesh { name = name + " fondo" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); Put(g, m, M("Fieltro_oscuro"));
        }

        static void Put(Transform g, Mesh m, Material mat)
        {
            m.RecalculateBounds(); m.RecalculateTangents(); Unwrapping.GenerateSecondaryUVSet(m);
            if (firstMesh) { AssetDatabase.CreateAsset(m, MeshPath); firstMesh = false; } else AssetDatabase.AddObjectToAsset(m, MeshPath);
            var o = new GameObject(m.name); o.transform.SetParent(g, false); o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ---- Muebles: x, z, giro (0 = mira hacia +Z) --------------------------------------------------------------------

        static void Furniture()
        {
            Transform g = Group("Cowork"); float y = 0f;
            Item(g, "mesa_equipo", 18.1f, y, -1.93f, 0); Item(g, "mesa_equipo_b", 21.5f, y, -1.93f, 0);
            foreach (float c in new[] { 18.1f, 21.5f }) foreach (float dx in new[] { -.7f, .7f }) { Chair(g, "silla_trabajo", c + dx, y, -2.93f, 0); Chair(g, "silla_trabajo", c + dx, y, -.93f, 180); }
            Item(g, "butaca", 25.0f, y, -1.25f, 215);

            g = Group("Aprendizaje");
            foreach (float c in new[] { 10.75f, 12.55f }) { Item(g, "puesto_aula", c, y, -9.63f, 180); foreach (float dx in new[] { -.4f, .4f }) Chair(g, "silla_trabajo_b", c + dx, y, -10.32f, 0); }
            Item(g, "mesa_robotica", 11.3f, y, -12.15f, 200); Item(g, "pantalla_movil", 9.86f, y, -11.55f, 90);
            foreach (float a in new[] { 20f, 110f, 200f, 290f }) Item(g, "taburete", 11.3f + .86f * Mathf.Cos(a * Mathf.Deg2Rad), y, -12.15f + .86f * Mathf.Sin(a * Mathf.Deg2Rad), a);

            g = Group("Ágora");
            Item(g, "gradas", 11.75f, y, -6.60f, 180); Item(g, "gradas_b", 15.15f, y, -6.60f, 180);
            Item(g, "jardinera", 12.3f, y, -8.72f, 0); int k = 0;
            foreach (float x in new[] { 11.62f, 12.08f, 12.52f, 12.98f }) Plant(g, "pachira_aquatica_01_" + "abcd"[k], x, .42f, -8.72f, .52f + .12f * (k % 2), 70 * k++);
            Item(g, "butaca", 9.0f, y, -8.35f, 262); Item(g, "butaca", 6.95f, y, -8.45f, 95); Item(g, "mesa_centro", 7.95f, y, -8.42f, 15);

            g = Group("Videojuegos"); y = .6f;
            for (int i = 0; i < 4; i++) { float x = 28.6f + 1.9f * i; Item(g, i % 2 == 0 ? "puesto_gamer" : "puesto_gamer_b", x, y, -9.62f, 180); Chair(g, "silla_gamer", x + .05f, y, -10.50f, 0); }
            Item(g, "sofa_modular", 26.78f, y, -12.12f, 90); Item(g, "puff", 28.25f, y, -12.75f, 20); Item(g, "puff_b", 28.95f, y, -12.98f, -15);

            g = Group("Realidad virtual");
            foreach (float x in new[] { 28.2f, 31.0f, 33.8f }) Item(g, "soporte_vr", x, y, -1.35f, 180);
            Item(g, "biombo", 29.6f, y, -2.4f, 90); Item(g, "biombo", 32.4f, y, -2.4f, 90);
            Item(g, "estante_visores", 29.25f, y, -5.84f, 0); Item(g, "mesa_tablets", 32.6f, y, -5.70f, 0);

            g = Group("Taller");
            Item(g, "banco_maker", 41.4f, y, -9.58f, 180); Item(g, "banco_maker_b", 44.45f, y, -9.58f, 180); Item(g, "carro", 42.93f, y, -9.72f, 180);
            Item(g, "impresora", 46.35f, y, -9.52f, 180); Item(g, "impresora", 47.15f, y, -9.52f, 180);
            Item(g, "cortadora", 40.75f, y, -12.92f, 0); Item(g, "impresora", 43.2f, y, -13.08f, 0); Item(g, "impresora", 43.95f, y, -13.08f, 0); Item(g, "gabinete", 45.3f, y, -13.15f, 0); Item(g, "gabinete", 46.6f, y, -13.15f, 0);
            foreach (float x in new[] { 41.0f, 41.9f, 44.1f, 45.0f }) Item(g, "taburete_alto", x, y, -10.42f, x * 40f);
            Reception(); Exhibition();
        }

        /// <summary>Acceso de Aldunate: mesón con tramo bajo accesible, directorio y estar de espera junto a los ventanales.</summary>
        static void Reception()
        {
            var g = Group("Recepción"); const float y = 0f;
            Item(g, "panel_recepcion", 9.15f, y, -12.0f, 270); Item(g, "meson_recepcion", 7.95f, y, -12.0f, 270); Person(g, "recepcion", 8.56f, y, -12.6f, 268);
            Item(g, "totem_directorio", 6.35f, y, -13.15f, 345); Plant(g, "potted_plant_02", 8.95f, y, -10.35f, 1.0f, 40);
            foreach (float z in new[] { -10.9f, -11.7f, -12.5f }) Item(g, "foco_cilindro", 7.75f, 3.38f, z, 0, false);
            Item(g, "sofa_modular", .95f, y, -4.5f, 90); Item(g, "alfombra_redonda", 2.55f, y + .008f, -4.5f, 0, false); Item(g, "mesa_centro", 2.4f, y, -4.5f, 10);
            Item(g, "butaca", 3.85f, y, -3.55f, 235); Item(g, "butaca", 3.85f, y, -5.45f, 305); Item(g, "puff", 2.3f, y, -6.35f, 0);
            Plant(g, "potted_plant_02", .75f, y, -2.75f, 1.25f, 0); Plant(g, "potted_plant_02", .75f, y, -7.6f, 1.1f, 120);
        }

        /// <summary>Remate del Piso 2: escenario con charla, público, muestra de proyectos, mesas y estar bajo la nave de Melgarejo.</summary>
        static void Exhibition()
        {
            var g = Group("Sala de exposiciones"); const float y = .6f, top = 1.055f;
            Item(g, "escenario", 47.78f, y, -5.4f, 270); Item(g, "panel_escenario", 48.86f, top - .01f, -5.4f, 270); int k = 0;
            foreach (float z in new[] { -3.95f, -4.85f, -5.95f, -6.85f }) { float a = 270f + (z + 5.4f) * 9f; Item(g, "sillon_charla", 47.75f, top, z, a, false); Person(g, "panel" + ++k, 47.75f, top + .02f, z, a); }
            Item(g, "mesa_auxiliar", 47.4f, top, -5.4f, 0, false); Item(g, "atril", 46.95f, top, -7.45f, 285, false);
            Item(g, "panel_pantalla", 42.0f, 2.95f, -.345f, 180, false);
            Block(g, "Muro de roble", new Vector3(47.1f, 2.1f, -8.88f), new Vector3(3.5f, 3.0f, .06f), "Roble"); Item(g, "panel_pantalla_b", 47.1f, 2.4f, -8.85f, 0, false);
            // Público: dos bloques con pasillo central; algunas sillas quedan libres.
            var free = new HashSet<int> { 1, 6, 10, 15, 19 }; int n = 0, who = 0;
            foreach (float x in new[] { 41.75f, 42.65f, 43.55f, 44.45f })
                foreach (float z in new[] { -3.05f, -3.65f, -4.25f, -5.95f, -6.5f, -7.05f })
                {
                    if (x > 44f && z == -4.25f) continue;   // pilar
                    float j = Mathf.Sin(x * 12.9f + z * 78.2f); Item(g, "silla_visita_b", x + .03f * j, y, z, 90f + 7f * j);
                    if (!free.Contains(n++)) Person(g, "publico" + (1 + who++ * 5 % 6), x + .03f * j, y, z, 90f + 7f * j + 5f * Mathf.Cos(n * 2.3f));
                }
            // Mesas con sillas de colores.
            var chairs = new[] { "silla_visita", "silla_visita_b", "silla_visita_d", "silla_visita_c" }; k = 0;
            foreach (var t in new[] { new Vector2(38.7f, -3.45f), new Vector2(40.45f, -3.35f), new Vector2(38.55f, -5.45f) })
            {
                Item(g, k % 2 == 0 ? "mesa_cafe" : "mesa_cafe_b", t.x, y, t.y, 40 * k); int from = k;
                for (int i = 0; i < 3; i++) { float a = (from * 50f + 120f * i) * Mathf.Deg2Rad; float cx = t.x + .68f * Mathf.Sin(a), cz = t.y + .68f * Mathf.Cos(a), yaw = a * Mathf.Rad2Deg + 180f; Item(g, chairs[(i + from) % 4], cx, y, cz, yaw); if (i == 1) Person(g, from == 1 ? "laptop2" : from == 0 ? "laptop1" : "publico5", cx, y, cz, yaw); }
                Item(g, "foco_colgante", t.x, 3.15f, t.y, 0, false); k++;
            }
            // Muestra de proyectos.
            Item(g, "exhibidor", 41.2f, y, -8.5f, 0); Item(g, "exhibidor_b", 42.75f, y, -8.5f, 0); Item(g, "exhibidor_c", 44.3f, y, -8.5f, 0); Person(g, "visita1", 45.15f, y, -7.85f, 95); Person(g, "visita2", 45.3f, y, -8.45f, 80); Person(g, "guia", 46.15f, y, -8.2f, 285);
            // Estar.
            Item(g, "alfombra_redonda", 47.15f, y + .008f, -1.75f, 0, false); Item(g, "sofa_modular", 47.3f, y, -.88f, 180); Item(g, "mesa_centro", 47.1f, y, -1.85f, 0); Item(g, "puff", 46.0f, y, -2.2f, 0); Item(g, "puff_b", 48.35f, y, -2.25f, 0); Person(g, "publico3", 46.85f, y, -.95f, 185);
            Plant(g, "potted_plant_02", 45.55f, y, -.75f, 1.25f, 0); Plant(g, "potted_plant_02", 49.05f, y, -2.55f, 1.15f, 90); Plant(g, "potted_plant_02", 49.05f, y, -8.3f, 1.3f, 200);
            // Estructura e instalaciones a la vista.
            Item(g, "pilar_madera", 40.1f, y, -4.6f, 0); Item(g, "pilar_madera_b", 44.8f, y, -4.6f, 90);
            Item(g, "cercha", 41.6f, 4.95f, -4.7f, 270, false); Item(g, "cercha", 45.3f, 4.80f, -4.7f, 270, false); Item(g, "ducto", 43.4f, 4.45f, -8.0f, 0, false);
            Item(g, "macetero_colgante", 39.5f, 4.75f, -4.1f, 0, false); Item(g, "macetero_colgante_b", 43.2f, 4.7f, -2.6f, 60, false); Item(g, "macetero_colgante", 46.2f, 4.45f, -2.6f, 200, false); Item(g, "macetero_colgante_b", 42.0f, 4.35f, -8.65f, 300, false);
            foreach (var p in new[] { new Vector2(46.4f, -1.7f), new Vector2(48.0f, -1.7f), new Vector2(41.2f, -8.4f), new Vector2(42.75f, -8.4f), new Vector2(44.3f, -8.4f) }) Item(g, "foco_colgante", p.x, 3.55f, p.y, 0, false);
        }

        static void Person(Transform g, string who, float x, float y, float z, float yaw) { Item(g, "persona_" + who, x, y, z, yaw, false); }

        static GameObject Item(Transform g, string model, float x, float y, float z, float yaw, bool collide = true)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/" + model + ".fbx"); if (asset == null) throw new FileNotFoundException("Falta el modelo " + model);
            var o = (GameObject)PrefabUtility.InstantiatePrefab(asset); o.transform.SetParent(g, false);
            var r = o.GetComponentInChildren<MeshRenderer>(); var b = r.bounds;
            r.sharedMaterials = r.sharedMaterials.Select(m => M(m.name)).ToArray();
            if (collide) { var c = o.AddComponent<BoxCollider>(); c.center = o.transform.InverseTransformPoint(b.center); c.size = Abs(o.transform.InverseTransformVector(b.size)); }
            o.transform.position = new Vector3(x, y, z); o.transform.rotation = Quaternion.Euler(0, yaw, 0) * o.transform.rotation;
            return o;
        }
        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        static void Chair(Transform g, string model, float x, float y, float z, float yaw)
        {
            // Giro y corrimiento leves y fijos, para que no se vean clonadas.
            float a = Mathf.Sin(x * 12.9f + z * 78.2f); Item(g, model, x + .03f * a, y, z + .03f * Mathf.Cos(x * 7f), yaw + 13f * a);
        }

        static void Plant(Transform g, string prefab, float x, float y, float z, float height, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropsRealistasBuilder.PrefabsDir + "/" + prefab + ".prefab"); if (asset == null) return;
            var o = (GameObject)PrefabUtility.InstantiatePrefab(asset); o.transform.SetParent(g, false);
            var rs = o.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            o.transform.localScale *= height / Mathf.Max(.05f, b.size.y); o.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
            foreach (var c in o.GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        // ---- Luz: solo horneada ------------------------------------------------------------------------------------------

        static void Luminaires()
        {
            var g = Group("Iluminación horneada");
            foreach (var p in new[] { new Vector3(20.6f, 3.2f, -6.9f), new Vector3(11.7f, 3.2f, -10.15f), new Vector3(24.0f, 3.2f, -6.9f), new Vector3(41.6f, 3.82f, -11.3f), new Vector3(45.4f, 3.82f, -11.3f), new Vector3(35.9f, 3.82f, -11.6f), new Vector3(6.6f, 3.36f, -11.4f), new Vector3(2.6f, 3.36f, -5.2f) }) Item(g, "luminaria", p.x, p.y, p.z, 0, false);
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.transform.position.y > 1.5f && (r.name == "Difusor opal" || r.name == "Difusor RV" || r.name.StartsWith("luminaria"))).ToArray())
            {
                bool own = r.name.StartsWith("luminaria"), rv = r.name == "Difusor RV"; var b = r.bounds; var c = new Vector3(b.center.x, b.min.y - .02f, b.center.z);
                Area(g, c, true, rv ? .9f : 2.1f, rv ? .5f : .30f, rv ? 11f : 27f);
                if (!rv) Area(g, new Vector3(c.x, own ? b.min.y + .14f : c.y + .14f, c.z), false, 2.1f, .20f, 9f);   // baño indirecto hacia el cielo
            }
            // Sala de exposiciones y recepción: focos.
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("foco_")).ToArray()) Area(g, new Vector3(r.bounds.center.x, r.bounds.min.y - .02f, r.bounds.center.z), true, .35f, .35f, r.name.StartsWith("foco_cil") ? 16f : 30f);
            foreach (float z in new[] { -2.6f, -4.7f, -6.8f }) { Beamer(g, new Vector3(41.4f, 4.3f, z), new Vector3(44.6f, 1.1f, z), .8f, 24f); Beamer(g, new Vector3(45.1f, 4.15f, z), new Vector3(48.0f, 1.5f, z * .6f - 2.1f), .8f, 31f); Beamer(g, new Vector3(41.4f, 4.3f, z), new Vector3(39.0f, 1.0f, z), .8f, 17f); }
            Beamer(g, new Vector3(43.4f, 3.9f, -5.0f), new Vector3(43.4f, 7f, -5.0f), 2.5f, 7f);   // baño suave hacia la techumbre
            var sun = new GameObject("Sol de la tarde (horneado)").AddComponent<Light>(); sun.transform.SetParent(g, false); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(27f, 74f, 0f);
            sun.color = new Color(1f, .86f, .68f); sun.intensity = 2.6f; sun.shadows = LightShadows.Soft; sun.shadowAngle = 1.2f; sun.lightmapBakeType = LightmapBakeType.Baked;
            foreach (var l in Object.FindObjectsByType<IfcLighting>(FindObjectsInactive.Include)) l.lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Where(x => x.transform.position.y < -.3f).ToArray();
        }

        static void Area(Transform g, Vector3 at, bool down, float w, float d, float intensity)
        {
            var l = new GameObject(down ? "Luz de área" : "Luz indirecta").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.SetPositionAndRotation(at, Quaternion.LookRotation(down ? Vector3.down : Vector3.up, Vector3.forward));
            l.type = LightType.Rectangle; l.areaSize = new Vector2(w, d); l.intensity = intensity; l.range = 14f; l.color = new Color(1f, .968f, .925f); l.shadows = LightShadows.Soft; l.lightmapBakeType = LightmapBakeType.Baked;
        }

        static void Beamer(Transform g, Vector3 from, Vector3 to, float size, float intensity) { Area(g, from, true, size, size, intensity); g.GetChild(g.childCount - 1).rotation = Quaternion.LookRotation(to - from, Vector3.forward); }

        static void Probes()
        {
            var g = Group("Sondas");
            var probes = new GameObject("Sondas de luz").AddComponent<LightProbeGroup>(); probes.transform.SetParent(g, false); var at = new List<Vector3>();
            for (float x = 1.2f; x < 49f; x += 1.2f) for (float z = -13f; z < -.4f; z += 1.2f) for (int k = 0; k < 3; k++)
            {
                var p = new Vector3(x, (x > 25.9f ? .6f : 0f) + new[] { .35f, 1.25f, 2.5f }[k], z); if (!Physics.CheckSphere(p, .12f)) at.Add(p);
            }
            for (float x = 38.4f; x < 49f; x += 2f) for (float z = -12.8f; z < -.5f; z += 2f) at.Add(new Vector3(x, 4.3f, z));
            probes.probePositions = at.ToArray();
            // Reflejos por sala (x0, x1, z0, z1, piso, alto).
            foreach (var q in new[] { new[] { 14.6f, 25.9f, -4.8f, -.3f, 0f, 3.2f }, new[] { 4.5f, 17.5f, -9.1f, -6f, 0f, 3.2f }, new[] { 9.3f, 14.6f, -13.5f, -9.1f, 0f, 3.2f }, new[] { 17.5f, 26f, -9.1f, -4.8f, 0f, 3.2f }, new[] { 25.9f, 37.8f, -13.5f, -9f, .6f, 3.2f }, new[] { 25.9f, 37.8f, -9f, -4.8f, .6f, 3.2f }, new[] { 25.9f, 37.8f, -4.8f, -.3f, .6f, 3.2f }, new[] { 37.8f, 49.6f, -13.5f, -.3f, .6f, 3.3f }, new[] { .2f, 4.9f, -9.2f, -2.1f, 0f, 3.4f }, new[] { 4.9f, 9.3f, -13.5f, -9.2f, 0f, 3.4f }, new[] { .2f, 4.9f, -13.5f, -9.2f, 0f, 3.4f } })
            {
                var r = new GameObject("Reflejo").AddComponent<ReflectionProbe>(); r.transform.SetParent(g, false); r.transform.position = new Vector3((q[0] + q[1]) / 2, q[4] + 1.75f, (q[2] + q[3]) / 2);
                r.center = new Vector3(0, q[4] + q[5] / 2 - r.transform.position.y, 0); r.size = new Vector3(q[1] - q[0], q[5], q[3] - q[2]); r.boxProjection = true; r.resolution = 256; r.mode = ReflectionProbeMode.Baked; r.nearClipPlane = .1f; r.farClipPlane = 60f; r.blendDistance = .3f;
            }
        }

        static readonly string[] ProbeLit = { "silla", "taburete", "soporte_vr", "luminaria", "carro", "biombo", "persona", "sillon", "macetero", "cercha", "foco", "ducto", "mesa_aux", "mesa_cafe", "atril", "totem", "exhibidor", "pilar_madera" };
        static void Statics()
        {
            var shell = GameObject.Find("Edificio_IFC").transform;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var go = r.gameObject; var flags = GameObjectUtility.GetStaticEditorFlags(go) & ~StaticEditorFlags.ContributeGI; bool gi = false, map = false; float scale = 1f;
                if (r.bounds.max.y < -.33f) { }   // Piso 1: luces en tiempo real, no se hornea
                else if (r.transform.IsChildOf(root))
                {
                    bool plant = go.name.StartsWith("pachira") || (go.transform.parent != null && go.transform.parent.name.StartsWith("pachira"));
                    gi = !plant; map = gi && !ProbeLit.Any(go.name.StartsWith); scale = go.name.StartsWith("Listones") ? .6f : go.name.StartsWith("Tablas") || go.name.StartsWith("Alfombra") ? 1.6f : 1.4f;
                }
                else if (r.transform.IsChildOf(shell)) { bool up = (go.name.EndsWith("_P2") || go.name == "Piso_superior") && !go.name.StartsWith("Vidrio"); gi = map = up; scale = go.name.StartsWith("Puertas") || go.name.StartsWith("Metal_visual") ? .35f : go.name.StartsWith("Piso") || go.name.StartsWith("Muros") || go.name.StartsWith("Metal_solido") ? 1.3f : .8f; }
                else if (r.bounds.min.y > -.2f && r.GetComponent<TextMesh>() == null) gi = r.bounds.size.magnitude > .4f && !r.name.Contains("plant");   // detalles pequeños: proyectan, se iluminan con sondas
                GameObjectUtility.SetStaticEditorFlags(go, gi ? flags | StaticEditorFlags.ContributeGI : flags);
                if (gi) { r.receiveGI = map ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = scale; }
                if (gi && !map && r.transform.IsChildOf(root) && !go.name.StartsWith("luminaria"))
                {
                    // La sonda se toma a la altura del pecho: a ras de piso queda bajo las mesas y el mueble se ve negro.
                    var a = new GameObject("Ancla de luz").transform; a.position = new Vector3(r.bounds.center.x, r.bounds.min.y > 2f ? 2.6f : r.bounds.min.y + 1.25f, r.bounds.center.z); a.SetParent(root.Find("Sondas"), true); r.probeAnchor = a;
                }
                if (r.bounds.min.y > -.2f) { r.lightProbeUsage = LightProbeUsage.BlendProbes; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; r.shadowCastingMode = r.sharedMaterials.Any(m => m != null && m.name.StartsWith("Vidrio")) && !r.transform.IsChildOf(root) ? ShadowCastingMode.Off : ShadowCastingMode.On; }
            }
        }

        // Pese al sufijo _P2, es el cielo oscuro que se ve desde las salas inmersivas.
        const string LowerCeiling = "Acab_Cielo_oscuro_solido_P2";

        /// <summary>El Piso 1 no usa nada de lo horneado: ambiente plano y luces en tiempo real, como fue diseñado.</summary>
        internal static void LowerFloor()
        {
            var c = GameObject.Find("Edificio_IFC").transform.Find(LowerCeiling).GetComponent<MeshRenderer>();
            c.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials + "/Acab_Cielo_oscuro.mat");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r != c && r.bounds.min.y > -.33f) continue;
                if (r.name.EndsWith("_P2") && r != c) continue;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject) & ~StaticEditorFlags.ContributeGI);
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.lightmapIndex = -1; EditorUtility.SetDirty(r);
            }
        }

        /// <summary>Repone Piso 1 y listas de visibilidad sin tocar los muebles ni la luz ya horneada.</summary>
        internal static void Repair() { LowerFloor(); Visibility(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); }

        static void Visibility()
        {
            var cam = Object.FindAnyObjectByType<TourCameraRig>().cam; var v = cam.GetComponent<CentreFloorVisibility>(); if (v == null) v = cam.gameObject.AddComponent<CentreFloorVisibility>(); v.view = cam;
            var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            v.lower = all.Where(r => r.bounds.max.y < -.30f).ToArray(); v.upper = all.Where(r => r.bounds.min.y > .02f).ToArray(); EditorUtility.SetDirty(v);
            var kiosk = Object.FindAnyObjectByType<KioskManager>(); var q = kiosk.GetComponent<CalidadAdaptativa>(); if (q == null) q = kiosk.gameObject.AddComponent<CalidadAdaptativa>(); q.tour = kiosk.tour;
            cam.clearFlags = CameraClearFlags.Skybox; RenderSettings.skybox = Sky();
        }

        static Material Sky()
        {
            string p = Mats + "/Cielo_exterior.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(m, p); }
            m.SetFloat("_SunDisk", 0); m.SetFloat("_AtmosphereThickness", .55f); m.SetColor("_SkyTint", new Color(.62f, .56f, .50f)); m.SetColor("_GroundColor", new Color(.52f, .50f, .47f)); m.SetFloat("_Exposure", 1.9f); EditorUtility.SetDirty(m); return m;
        }

        [MenuItem("Tools/Centro Innovación/30 Hornear luz del Piso 2 (borrador)")] public static void BakeDraft() { Bake(8, 64, 1024); }
        [MenuItem("Tools/Centro Innovación/31 Hornear luz del Piso 2 (final)")] public static void BakeFinal() { Bake(18, 256, 2048); }
        /// <summary>Igual que el menú 31, pero espera a que termine (compilación por línea de comandos).</summary>
        internal static void BakeNow() { Bake(18, 256, 2048, true); }

        static void Bake(float texels, int samples, int size, bool wait = false)
        {
            string abierta = SceneManager.GetActiveScene().path; if (abierta != CentroTourBuilder.ScenePath && abierta != CentroTourBuilder.PlanosScenePath) throw new InvalidOperationException("Abrir Centro_Planos o Centro_Tour.");
            string p = ProjectPaths.Root + "/Data/URP/Luz_Piso2.lighting"; var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(p);
            if (s == null) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, p); }
            s.bakedGI = true; s.realtimeGI = false; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU; s.directionalityMode = LightmapsMode.NonDirectional;
            s.lightmapResolution = texels; s.lightmapMaxSize = size; s.lightmapPadding = 3; s.directSampleCount = Mathf.Max(16, samples / 8); s.indirectSampleCount = samples; s.environmentSampleCount = samples / 2; s.maxBounces = 3; s.lightmapCompression = LightmapCompression.HighQuality;
            s.filteringMode = LightingSettings.FilterMode.Auto; s.ao = true; s.aoMaxDistance = .5f; s.aoExponentIndirect = .8f; s.aoExponentDirect = 0f; EditorUtility.SetDirty(s); Lightmapping.lightingSettings = s;
            RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1.1f; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            foreach (var g in Object.FindObjectsByType<IfcLighting>(FindObjectsInactive.Include)) foreach (var l in g.lights) if (l != null) l.lightmapBakeType = LightmapBakeType.Realtime;
            Lightmapping.bakeCompleted -= Done;
            if (wait) { if (!Lightmapping.Bake()) throw new InvalidOperationException("No se pudo hornear la luz."); Done(); return; }
            Lightmapping.bakeCompleted += Done; Lightmapping.BakeAsync();
        }

        static void Done()
        {
            Lightmapping.bakeCompleted -= Done;
            // El Piso 1 sigue con ambiente plano (IfcLighting lo ajusta por piso) y sin reflejo de cielo.
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.21f, .23f, .26f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = null;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
            Debug.Log("[Moderno] Luz horneada: " + LightmapSettings.lightmaps.Length + " mapas.");
        }

        // ---- Materiales -----------------------------------------------------------------------------------------------------

        static Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); return t; }

        // nombre: color sRGB, suavidad, metal, textura base, metros por repetición, relieve, emisión
        static readonly Dictionary<string, object[]> Table = new Dictionary<string, object[]>
        {
            { "Roble", new object[] { "FFFFFF", .38f, 0f, "oak", 1.83f, .5f, 0f } }, { "Roble_liston", new object[] { "F4EBDD", .30f, 0f, "oak", 1.83f, .5f, 0f } }, { "Roble_oscuro", new object[] { "7A5638", .35f, 0f, "", 1f, 0f, 0f } }, { "Abedul", new object[] { "FFFFFF", .34f, 0f, "oak", 1.4f, .3f, 0f } },
            { "Tablas", new object[] { "FFFFFF", .42f, 0f, "Tablas", 2.4f, .5f, 0f } }, { "Microcemento", new object[] { "F2EFEA", .46f, 0f, "Microcemento", 3.2f, .35f, 0f } }, { "Tablas_oscuras", new object[] { "9A7A5E", .36f, 0f, "Tablas", 2.4f, .8f, 0f } }, { "Microcemento_oscuro", new object[] { "8F9094", .58f, 0f, "Microcemento", 3.2f, .45f, 0f } }, { "Alfombra", new object[] { "C2CBD0", .06f, 0f, "Alfombra", 2f, .8f, 0f } },
            { "Muro_blanco", new object[] { "F1F0EC", .12f, 0f, "", 1f, 0f, 0f } }, { "Pilar_claro", new object[] { "D9D5CC", .22f, 0f, "", 1f, 0f, 0f } }, { "Cielo_blanco", new object[] { "F0EEE9", .08f, 0f, "", 1f, 0f, 0f } },
            { "Blanco", new object[] { "E9E8E4", .48f, 0f, "", 1f, 0f, 0f } }, { "Blanco_mesa", new object[] { "EBEAE6", .55f, 0f, "", 1f, 0f, 0f } }, { "Tecla", new object[] { "CFCFCC", .3f, 0f, "", 1f, 0f, 0f } }, { "Papel", new object[] { "EDE9DF", .1f, 0f, "", 1f, 0f, 0f } },
            { "Grafito", new object[] { "3A3D41", .45f, .35f, "", 1f, 0f, 0f } }, { "Negro", new object[] { "1C1D1F", .42f, 0f, "", 1f, 0f, 0f } }, { "Negro_mate", new object[] { "26282B", .28f, 0f, "", 1f, 0f, 0f } }, { "Hueco", new object[] { "8D8D89", .1f, 0f, "", 1f, 0f, 0f } }, { "Aluminio", new object[] { "C9CBCD", .62f, .85f, "", 1f, 0f, 0f } },
            { "Tela_salvia", new object[] { "8CA596", .08f, 0f, "Tela", .11f, .9f, 0f } }, { "Tela_grafito", new object[] { "555B62", .08f, 0f, "Tela", .11f, .9f, 0f } }, { "Tela_arena", new object[] { "D8CBB6", .06f, 0f, "Tela", .13f, .9f, 0f } }, { "Malla_gris", new object[] { "8E9499", .15f, 0f, "Tela", .05f, 1f, 0f } },
            { "Fieltro_salvia", new object[] { "93AB9B", .05f, 0f, "", 1f, 0f, 0f } }, { "Fieltro_terracota", new object[] { "C5704C", .05f, 0f, "Tela", .13f, .7f, 0f } }, { "Fieltro_oscuro", new object[] { "2B2C2E", .04f, 0f, "", 1f, 0f, 0f } },
            { "Ceramica", new object[] { "EDE8DC", .6f, 0f, "", 1f, 0f, 0f } }, { "Ceramica_terracota", new object[] { "C16B49", .5f, 0f, "", 1f, 0f, 0f } }, { "Hoja", new object[] { "6C9A62", .35f, 0f, "", 1f, 0f, 0f } }, { "Tierra", new object[] { "4A3B2F", .05f, 0f, "", 1f, 0f, 0f } },
            { "Tapete", new object[] { "2F4F58", .08f, 0f, "", 1f, 0f, 0f } }, { "Tapete_verde", new object[] { "3F7F6C", .15f, 0f, "", 1f, 0f, 0f } }, { "Naranja", new object[] { "E8743B", .45f, 0f, "", 1f, 0f, 0f } }, { "Cian", new object[] { "3E9FB0", .45f, 0f, "", 1f, 0f, 0f } }, { "Amarillo", new object[] { "E9B440", .45f, 0f, "", 1f, 0f, 0f } }, { "Rojo", new object[] { "C8322B", .5f, 0f, "", 1f, 0f, 0f } },
            { "Cielo_grafito", new object[] { "4A4B4E", .06f, 0f, "", 1f, 0f, 0f } }, { "Roble_oscuro_veta", new object[] { "A9835F", .25f, 0f, "oak", 1.83f, .7f, 0f } }, { "Roble_viejo", new object[] { "A68666", .2f, 0f, "oak", 1.1f, 1f, 0f } }, { "Roble_viejo_b", new object[] { "CBAA86", .2f, 0f, "oak", 1.1f, 1f, 0f } }, { "Roble_viejo_c", new object[] { "7D6450", .2f, 0f, "oak", 1.1f, 1f, 0f } },
            { "Plastico_terracota", new object[] { "C4623E", .4f, 0f, "", 1f, 0f, 0f } }, { "Plastico_blanco", new object[] { "C6C5C0", .4f, 0f, "", 1f, 0f, 0f } }, { "Plastico_azul", new object[] { "3F6E93", .4f, 0f, "", 1f, 0f, 0f } }, { "Plastico_mostaza", new object[] { "D9A441", .4f, 0f, "", 1f, 0f, 0f } }, { "Hoja_oscura", new object[] { "4B7748", .3f, 0f, "", 1f, 0f, 0f } },
            { "Piel_a", new object[] { "D2A285", .32f, 0f, "", 1f, 0f, 0f } }, { "Piel_b", new object[] { "BC8C6F", .32f, 0f, "", 1f, 0f, 0f } }, { "Piel_c", new object[] { "DDB59C", .32f, 0f, "", 1f, 0f, 0f } }, { "Piel_d", new object[] { "A97E64", .32f, 0f, "", 1f, 0f, 0f } }, { "Pelo_a", new object[] { "2A221E", .42f, 0f, "", 1f, 0f, 0f } }, { "Pelo_b", new object[] { "3C2A21", .42f, 0f, "", 1f, 0f, 0f } }, { "Pelo_c", new object[] { "5C4230", .42f, 0f, "", 1f, 0f, 0f } }, { "Ojo_blanco", new object[] { "E6E6E2", .7f, 0f, "", 1f, 0f, 0f } }, { "Labio", new object[] { "A8645C", .35f, 0f, "", 1f, 0f, 0f } }, { "Zapato", new object[] { "3D3A37", .35f, 0f, "", 1f, 0f, 0f } },
            { "Tela_jean", new object[] { "50678A", .06f, 0f, "Tela", .06f, .6f, 0f } }, { "Ropa_grafito", new object[] { "4C5058", .06f, 0f, "Tela", .08f, .6f, 0f } }, { "Ropa_noche", new object[] { "2F3A50", .06f, 0f, "Tela", .08f, .6f, 0f } }, { "Ropa_burdeo", new object[] { "8E3B43", .06f, 0f, "Tela", .08f, .6f, 0f } }, { "Ropa_gris", new object[] { "A4A7AB", .06f, 0f, "Tela", .08f, .6f, 0f } }, { "Ropa_bosque", new object[] { "476E59", .06f, 0f, "Tela", .08f, .6f, 0f } }, { "Ropa_ocre", new object[] { "C9974A", .06f, 0f, "Tela", .08f, .6f, 0f } }, { "Ropa_turquesa", new object[] { "2F8E96", .06f, 0f, "Tela", .08f, .6f, 0f } },
            { "Vidrio", new object[] { "BFD2D8", .9f, 0f, "", 1f, .18f, -1f } }, { "Vidrio_oscuro", new object[] { "1A2028", .92f, 0f, "", 1f, .55f, -1f } }, { "Vidrio_ambar", new object[] { "D98B3A", .9f, 0f, "", 1f, .55f, -1f } },
            { "Led", new object[] { "FFF1DC", .3f, 0f, "", 1f, 0f, 2.2f } }, { "Led_violeta", new object[] { "9A6BFF", .3f, 0f, "", 1f, 0f, 2.4f } }, { "Led_cian", new object[] { "3FD5E8", .3f, 0f, "", 1f, 0f, 2.2f } },
        };

        internal static Material M(string name)
        {
            Material m; if (cache.TryGetValue(name, out m)) return m;
            string path = Mats + "/Mod_" + name + ".mat"; m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            if (name.StartsWith("Pantalla_"))
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "/" + name + ".png"); if (t == null) throw new FileNotFoundException("Falta la imagen " + name);
                m.SetColor("_BaseColor", new Color(.02f, .02f, .02f)); m.SetFloat("_Smoothness", .72f); m.SetTexture("_EmissionMap", t); Emit(m, Color.white * 1.05f);
            }
            else
            {
                object[] d; if (!Table.TryGetValue(name, out d)) throw new KeyNotFoundException("Material sin definir: " + name);
                Color c; ColorUtility.TryParseHtmlString("#" + d[0], out c); m.SetFloat("_Smoothness", (float)d[1]); m.SetFloat("_Metallic", (float)d[2]);
                string tex = (string)d[3]; float bump = (float)d[5], glow = (float)d[6];
                if (glow < 0f)
                {
                    c.a = bump; m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
                }
                m.SetColor("_BaseColor", c);
                if (tex != "")
                {
                    string col = tex == "oak" ? Tex + "/Roble_color.jpg" : Tex + "/" + tex + "_color.jpg", nor = tex == "oak" ? PropsBuilder.PolyHavenDir + "/oak_veneer_01_nor_gl_1k.jpg" : Tex + "/" + tex + "_normal.png";
                    m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(col)); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor)); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one / (float)d[4]);
                }
                if (glow > 0f) Emit(m, c.linear * glow);
            }
            EditorUtility.SetDirty(m); cache[name] = m; return m;
        }

        static void Emit(Material m, Color c) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission | MaterialGlobalIlluminationFlags.BakedEmission; }

        static void PrepareImports()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Models }))
                {
                    var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as ModelImporter; if (imp == null || imp.generateSecondaryUV) continue;
                    imp.generateSecondaryUV = true; imp.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate; imp.secondaryUVMinLightmapResolution = 24; imp.secondaryUVMinObjectScale = 1;
                    imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.importCameras = false; imp.importLights = false; imp.meshCompression = ModelImporterMeshCompression.Off; imp.SaveAndReimport();
                }
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Tex }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g); var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (imp == null || imp.anisoLevel == 4) continue;
                    imp.anisoLevel = 4; if (p.EndsWith("_normal.png")) imp.textureType = TextureImporterType.NormalMap; if (p.Contains("/Pantalla_")) imp.wrapMode = TextureWrapMode.Clamp;
                    imp.maxTextureSize = 2048; imp.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }
    }
}
