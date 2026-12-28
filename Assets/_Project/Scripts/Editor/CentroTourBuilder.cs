using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Genera Scenes/Centro_Tour.unity: el centro IFC de dos pisos con la misma interfaz y controles del kiosco.
    /// Parte de una COPIA de Centro_IFC (que no se modifica) y corrige:
    ///  - la orientación: el IFC es de mano derecha y Unity de mano izquierda; se importó con Z = -(Y+6,52) y el edificio quedó
    ///    espejado. Aquí Z' = -13,8 - Z. Los muebles se cambian de lado conservando su forma (textos y equipos no se invierten);
    ///  - gradas del ágora metidas en el muro y coworking sobre la rampa y la mampara;
    ///  - luces, vidrio y puntos de vista despejados de pilares.
    /// "p" es la coordenada transversal del IFC (0 a 13,8 m), igual que en tools/blender/video_centro/tomas.py.
    /// </summary>
    public static class CentroTourBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Centro_Tour.unity";
        /// <summary>Distribución según los planos 2026; la genera tools/planos/distribucion.py.</summary>
        public const string PlanosScenePath = "Assets/_Project/Scenes/Centro_Planos.unity";
        const string Dir = "Assets/_Project/Art/Models/CentroIFC";
        const string LayoutPath = ProjectPaths.Root + "/Data/centro_layout.json";
        const string InfoPath = ProjectPaths.Root + "/Data/centro_info.json";
        const float W = 13.8f, Y1 = -3.55f;

        class Sala
        {
            public int id, floor; public string name, light; public float y, x0, x1, p0, p1, sx, sp, lx, lp, lh; public RectDto extra;
            public Sala(int id, int floor, string name, string light, float y, float x0, float x1, float p0, float p1, float sx, float sp, float lx, float lp, float lh)
            { this.id = id; this.floor = floor; this.name = name; this.light = light; this.y = y; this.x0 = x0; this.x1 = x1; this.p0 = p0; this.p1 = p1; this.sx = sx; this.sp = sp; this.lx = lx; this.lp = lp; this.lh = lh; }
        }

        // Orden del recorrido: recepción (acceso Aldunate), experiencias inmersivas (Piso 1), innovación (Piso 2) y cierre en la sala de exposiciones.
        static readonly Sala[] Salas =
        {
            new Sala(0, 2, "Recepción", Lighting.Natural, 0f, 5.0f, 9.3f, .3f, 4.6f, 5.7f, 3.75f, 8.5f, 1.7f, 1.25f) { extra = new RectDto(.3f, 4.9f, 2.3f, 9.1f) },
            new Sala(1, 1, "Galería holográfica", Lighting.Semidark, Y1, 9.8f, 18.4f, 4.9f, 9.2f, 10.9f, 5.6f, 13.0f, 7.9f, 1.3f),
            new Sala(8, 1, "Bajo el mar", Lighting.Dark, Y1, 9.8f, 15.0f, .3f, 4.8f, 12.7f, 3.7f, 10.9f, 1.2f, 1.15f),
            new Sala(7, 1, "Cielo de Elqui", Lighting.Dark, Y1, 15.0f, 20.7f, .3f, 4.9f, 19.6f, 4.2f, 17.0f, 1.0f, 1.9f),
            new Sala(6, 1, "Maqueta viva de la bahía", Lighting.Dark, Y1, 16.8f, 22.5f, 9.2f, 13.4f, 21.6f, 12.4f, 20.0f, 10.3f, .95f),
            new Sala(5, 1, "Bahía pirata", Lighting.Dark, Y1, 26.0f, 31.5f, .3f, 5.3f, 30.1f, 3.7f, 27.0f, 2.3f, 1.1f),
            new Sala(4, 1, "Navega en barco", Lighting.Dark, Y1, 33.4f, 39.2f, .3f, 9.2f, 35.3f, 3.85f, 38.4f, 3.5f, 1.45f),
            new Sala(2, 2, "Ágora y conversatorio", Lighting.Lit, 0f, 5.0f, 17.4f, 4.7f, 7.76f, 15.7f, 5.8f, 11.4f, 6.25f, 1.0f),
            new Sala(3, 2, "Innovación y aprendizaje", Lighting.Lit, 0f, 9.4f, 14.3f, .3f, 4.6f, 13.7f, 1.0f, 10.6f, 2.9f, .95f),
            new Sala(15, 2, "Cowork", Lighting.Natural, 0f, 14.6f, 25.8f, 9.1f, 13.5f, 24.3f, 10.0f, 19.4f, 11.4f, .85f),
            new Sala(11, 2, "Laboratorio de realidad virtual", Lighting.Semidark, .6f, 26.0f, 35.4f, 7.2f, 13.4f, 27.1f, 9.8f, 32.0f, 10.9f, .85f),
            new Sala(10, 2, "Sala de videojuegos", Lighting.Semidark, .6f, 26.0f, 37.8f, .3f, 4.8f, 34.2f, 1.35f, 29.2f, 3.0f, .85f),
            new Sala(12, 2, "Taller de fabricación", Lighting.Lit, .6f, 38.6f, 49.4f, .3f, 4.9f, 40.1f, 1.95f, 45.5f, 3.0f, .85f),
            new Sala(13, 2, "Sala de exposiciones", Lighting.Lit, .6f, 37.9f, 49.4f, 4.9f, 13.5f, 39.4f, 6.3f, 47.0f, 9.0f, 1.6f),
        };

        // Paños de vidrio que se dejan abiertos como paso (x central, p). El IFC no trae puertas en las mamparas del Piso 2.
        static readonly Vector2[] Pasos = { new Vector2(15.3f, 9.0f), new Vector2(16.75f, 4.8f), new Vector2(26.7f, 9.0f), new Vector2(34.4f, 9.0f), new Vector2(26.7f, 4.8f) };

        [MenuItem("Tools/Centro Innovación/27 Pasar el centro nuevo al recorrido (Centro_Tour)")]
        public static void Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Salir de Play antes de construir.");
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Hay cambios sin guardar en la escena abierta; guárdalos antes.");
            var source = EditorSceneManager.OpenScene(IfcCentreBuilder.ScenePath);
            EditorSceneManager.SaveScene(source, ScenePath, true);   // copia: Centro_IFC queda intacta
            var scene = EditorSceneManager.OpenScene(ScenePath);

            var fit = GameObject.Find("Distribucion_por_pisos").transform;
            var finish = GameObject.Find("Acabados_IFC").transform;
            Furniture(fit, finish);
            var rooms = new GameObject("Tabiques_y_luces").transform;
            Rooms(rooms, fit);
            Turn(fit); Turn(finish); Turn(rooms);
            Experiences(fit);
            var shell = Shell(GameObject.Find("Edificio_IFC_original"));
            Lights(fit);
            Bay(fit.Find("Piso 1 · Bahía pirata"));

            Kiosk(fit, scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            // El kiosco compila esta escena; Tour.unity queda en la lista, detrás.
            var list = EditorBuildSettings.scenes.Where(b => b.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Centro] Escena del recorrido en dos pisos generada en " + ScenePath);
        }

        // ---- Muebles (todavía en coordenadas de Centro_IFC: z = -p) --------------------------------------------

        static void Furniture(Transform fit, Transform finish)
        {
            // Ágora: las gradas estaban dentro del muro de p = 7,76.
            foreach (var t in fit.Find("Piso 2 · Ágora y conversatorio").GetComponentsInChildren<Transform>().ToArray())
            {
                if (t.name == "gradas" || (t.name.StartsWith("Luz indirecta") && t.GetComponent<Renderer>() != null)) t.position += Vector3.forward * 1.30f;
                else if (t.name == "modern_arm_chair_01" && t.parent.name.StartsWith("Sala")) t.position += Vector3.left * 5.3f;
                else if (t.name == "modern_coffee_table_01" && t.parent.name.StartsWith("Sala")) t.position += Vector3.left * 6.0f;
                else if (t.name == "jardinera") t.position += Vector3.forward * .30f;
                else if (t.name == "potted_plant_02" && t.parent.name.StartsWith("Sala")) t.position = new Vector3(17.55f, 0f, -8.65f);   // tapaba el acceso al coworking
            }
            // Videojuegos: los puestos estaban pegados a la mampara y el último la atravesaba; se corren y queda libre la entrada.
            var games = fit.Find("Piso 2 · Videojuegos");
            var desks = games.GetComponentsInChildren<PropTag>().Where(t => t.kind == "puesto_juego").OrderBy(t => t.transform.position.x).ToArray();
            for (int i = 0; i < desks.Length; i++) { var q = desks[i].transform.position; q.x = 28.6f + 1.9f * i; desks[i].transform.position = q; }
            foreach (var t in games.GetComponentsInChildren<PropTag>().Where(t => t.kind == "sofa")) t.transform.position = new Vector3(26.7f, t.transform.position.y, -1.0f);
            // Maqueta: el panel cruzaba el muro de x = 22,6. Barco: su panel quedaba detrás de la pantalla.
            var map = fit.Find("Piso 1 · Maqueta interactiva/Panel de exposición");
            map.position = new Vector3(20.4f, map.position.y, map.position.z); map.localScale = new Vector3(4.0f, map.localScale.y, map.localScale.z);
            Object.DestroyImmediate(fit.Find("Piso 1 · Navegación inmersiva/Panel de exposición").gameObject);
            // Coworking: fuera de la rampa y de la mampara (p = 9,0).
            foreach (Transform t in fit.Find("Piso 2 · Cowork"))
            {
                bool plant = t.name.StartsWith("pachira");
                t.position += Vector3.back * (plant ? 2.1f : 3.35f);
                if (plant || t.GetComponent<Light>() != null) continue;
                float over = -t.GetComponentsInChildren<Renderer>().Select(r => r.bounds.min.z).DefaultIfEmpty(0f).Min() - 13.4f;
                if (over > 0f) t.position += Vector3.forward * over;
            }
            foreach (Transform t in finish.Cast<Transform>().ToArray())
            {
                if (t.name == "Madera cowork" || t.name == "Alfombra cowork" || t.name.StartsWith("COWORK")) Object.DestroyImmediate(t.gameObject);
                else if (t.name == "Macetero cowork") t.position += Vector3.back * 2.1f;
                else if (t.name == "Panel acústico cowork" || t.name == "Luz indirecta cowork")
                {
                    t.position += Vector3.back * 8.22f;
                    if (t.name[0] == 'P') t.GetComponent<Renderer>().sharedMaterial = Mat("Acab_Listones");
                }
            }
            Box(finish, "Alfombra cowork", 16.6f, 22.9f, 9.45f, 13.3f, 0f, .014f, Mat("Acab_Acustico"), false);
            Label(finish, "COWORK · IDEAS EN COMÚN", new Vector3(20.3f, 2.2f, -13.34f), Vector3.back, .034f);
        }

        // ---- Tabiques de exposición: cierran las salas oscuras y dejan un acceso ---------------------------------

        static void Rooms(Transform root, Transform fit)
        {
            var dark = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/Panel_oscuro.mat");
            Material sea = Mat("Ref_Oceano"), sky = Mat("Ref_Constelaciones");
            const float top = -.35f;
            // El panel de la galería tapaba el acceso a las dos salas de atrás: se parte en dos.
            var gallery = fit.Find("Piso 1 · Galería holográfica");
            Object.DestroyImmediate(gallery.Find("Panel de exposición").gameObject);
            Object.DestroyImmediate(gallery.Find("Nombre de sala").gameObject);
            Wall(root, 9.80f, 10.8f, 4.76f, 4.88f, top, dark); Wall(root, 12.6f, 17.0f, 4.76f, 4.88f, top, dark); Wall(root, 18.7f, 20.72f, 4.76f, 4.88f, top, dark);
            Lintel(root, 10.8f, 12.6f, 4.76f, 4.88f, dark); Lintel(root, 17.0f, 18.7f, 4.76f, 4.88f, dark);
            Label(root, "BAJO EL MAR", new Vector3(11.7f, -.87f, -4.90f), Vector3.forward, .030f);
            Label(root, "CIELO DE ELQUI", new Vector3(17.85f, -.87f, -4.90f), Vector3.forward, .030f);
            // Océano y astronomía.
            Wall(root, 14.96f, 15.06f, .3f, 4.76f, top, dark); Wall(root, 20.62f, 20.72f, .3f, 4.76f, top, dark);
            Skin(root, 9.83f, 9.86f, .5f, 4.7f, sea); Skin(root, 14.92f, 14.95f, .5f, 4.7f, sea);
            Skin(root, 15.07f, 15.10f, .5f, 4.7f, sky); Skin(root, 20.58f, 20.61f, .5f, 4.7f, sky);
            // Bahía pirata: el muro del IFC de x = 22,6 no tiene vano; esta sala se entra por el pasillo sur.
            Wall(root, 25.9f, 26.0f, .3f, 5.3f, top, dark); Wall(root, 31.5f, 31.6f, .3f, 5.3f, top, dark);
            Wall(root, 25.9f, 28.4f, 5.3f, 5.4f, top, dark); Wall(root, 30.1f, 31.6f, 5.3f, 5.4f, top, dark); Lintel(root, 28.4f, 30.1f, 5.3f, 5.4f, dark);
            Label(root, "BAHÍA PIRATA", new Vector3(29.25f, -.87f, -5.42f), Vector3.forward, .030f);

            // Luz de acento por sala: x, p, altura, alcance, intensidad, color.
            Glow(root, "océano", 12.4f, 2.4f, -.7f, 5f, 2.6f, new Color(.35f, .8f, 1f));
            Glow(root, "astronomía", 17.8f, 2.6f, -.7f, 5f, 1.7f, new Color(.5f, .6f, 1f));
            Glow(root, "bahía", 28.6f, 2.8f, -.7f, 5.5f, 2.0f, new Color(.45f, .65f, 1f));
            Glow(root, "bahía cálida", 27.3f, 3.3f, -2.2f, 3.2f, 1.5f, new Color(1f, .62f, .25f));
            foreach (float x in new[] { 11.5f, 16f }) Glow(root, "galería", x, 6.6f, -.7f, 6.5f, 3.4f, new Color(.86f, .91f, 1f));
            Glow(root, "maqueta", 20.4f, 12.0f, -.7f, 6f, 3.6f, new Color(1f, .88f, .7f));
            Glow(root, "barco", 36.3f, 4.6f, -.7f, 6f, 1.6f, new Color(.5f, .65f, 1f));
            foreach (float x in new[] { 7.5f, 28.5f, 36f, 43f }) Glow(root, "pasillo sur", x, 9.8f, -.7f, 7f, 1.6f, new Color(.95f, .93f, .9f));
            var white = new Color(1f, .95f, .87f);
            foreach (float x in new[] { 8f, 12f, 16f }) Glow(root, "ágora", x, 6.2f, 2.9f, 6.5f, 3.2f, white);
            foreach (float x in new[] { 10.8f, 13.2f }) Glow(root, "aprendizaje", x, 2.4f, 2.9f, 5.5f, 3.0f, white);
            foreach (float x in new[] { 17f, 20.5f, 24f }) Glow(root, "cowork", x, 11.3f, 2.9f, 6.5f, 3.2f, white);
            foreach (float x in new[] { 20f, 24f }) Glow(root, "rampa", x, 6.9f, 3.0f, 6f, 2.4f, white);
            foreach (float x in new[] { 28f, 31.5f, 35f }) Glow(root, "videojuegos", x, 2.5f, 3.3f, 6f, 2.6f, new Color(.85f, .84f, 1f));
            foreach (float x in new[] { 28f, 31.5f, 35f }) Glow(root, "RV", x, 10.4f, 3.3f, 6.5f, 3.0f, white);
            foreach (float x in new[] { 40.5f, 43.8f, 47f }) Glow(root, "taller", x, 2.8f, 3.6f, 6.5f, 3.2f, white);
            foreach (float x in new[] { 38f, 45f }) Glow(root, "paso taller", x, 8f, 3.6f, 8f, 2.6f, white);
        }

        static void Wall(Transform root, float x0, float x1, float p0, float p1, float top, Material m) { Box(root, "Tabique", x0, x1, p0, p1, Y1, top, m, true); }
        static void Lintel(Transform root, float x0, float x1, float p0, float p1, Material m) { Box(root, "Dintel", x0, x1, p0, p1, -1.15f, -.35f, m, true); }
        static void Skin(Transform root, float x0, float x1, float p0, float p1, Material m) { Box(root, "Proyección", x0, x1, p0, p1, -3.5f, -.75f, m, false); }

        static void Box(Transform root, string name, float x0, float x1, float p0, float p1, float y0, float y1, Material m, bool solid)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = name; o.transform.SetParent(root, false);
            o.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, -(p0 + p1) / 2f);
            o.transform.localScale = new Vector3(x1 - x0, y1 - y0, p1 - p0);
            o.GetComponent<Renderer>().sharedMaterial = m;
            if (!solid) Object.DestroyImmediate(o.GetComponent<Collider>());
        }

        /// <summary>forward: hacia dónde mira quien lo lee.</summary>
        static void Label(Transform root, string text, Vector3 at, Vector3 forward, float size)
        {
            var o = new GameObject(text); o.transform.SetParent(root, false); o.transform.position = at; o.transform.rotation = Quaternion.LookRotation(forward);
            var tm = o.AddComponent<TextMesh>(); tm.text = text; tm.fontSize = 64; tm.characterSize = size; tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(.87f, .87f, .79f); CentroInnovacion.Runtime.Texto3D.Aplicar(tm);
        }

        static void Glow(Transform root, string name, float x, float p, float y, float range, float intensity, Color c)
        {
            var l = new GameObject("Luz " + name).AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = new Vector3(x, y, -p);
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = c; l.shadows = LightShadows.None;
        }

        static Material Mat(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials + "/" + name + ".mat");
            if (m == null) throw new FileNotFoundException("Falta el material " + name);
            return m;
        }

        // ---- Cambio de lado: Z' = -13,8 - Z -------------------------------------------------------------------------

        static float Flip(float z) { return -W - z; }
        static Vector3 Flip(Vector3 v) { return new Vector3(v.x, v.y, Flip(v.z)); }
        static Vector3 FlipDir(Vector3 v) { return new Vector3(v.x, v.y, -v.z); }

        static bool IsPiece(Transform t)
        {
            return t.GetComponent<Renderer>() != null || t.GetComponent<Light>() != null || t.GetComponent<Collider>() != null ||
                   t.GetComponent<PropTag>() != null || PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
        }

        static void Turn(Transform root)
        {
            var pieces = new List<Transform>(); var poses = new List<Pose>();
            Collect(root, pieces, poses);
            for (int i = 0; i < pieces.Count; i++) pieces[i].SetPositionAndRotation(poses[i].position, poses[i].rotation);
        }

        static void Collect(Transform t, List<Transform> pieces, List<Pose> poses)
        {
            // Barco y maqueta: conjuntos simétricos o mapas reales; se trasladan enteros, sin girar.
            string group = t.parent != null ? t.parent.name : "";
            if ((group.EndsWith("Navegación inmersiva") && (t.name == "Sala 4" || t.name == "Barco")) ||
                (group.EndsWith("Maqueta interactiva") && (t.name == "Sala 6" || t.name == "Maqueta viva")))
            {
                float centre = group.EndsWith("inmersiva") ? -4.5f : -10.4f;
                pieces.Add(t); poses.Add(new Pose(t.position + Vector3.forward * (Flip(centre) - centre), t.rotation));
                return;
            }
            if (!IsPiece(t)) { foreach (Transform c in t) Collect(c, pieces, poses); return; }
            var mf = t.GetComponent<MeshFilter>(); var r = t.GetComponent<Renderer>();
            pieces.Add(t);
            if (mf != null && mf.sharedMesh != null && r != null && (r.bounds.center - t.position).sqrMagnitude > 4f)
            {
                // Malla con la geometría en coordenadas de mundo (anillos y pisos simétricos): solo se traslada.
                float z = r.bounds.center.z;
                poses.Add(new Pose(t.position + Vector3.forward * (Flip(z) - z), t.rotation));
            }
            else poses.Add(new Pose(Flip(t.position), Quaternion.LookRotation(FlipDir(t.forward), FlipDir(t.up))));
        }

        static void Experiences(Transform fit)
        {
            foreach (var r in fit.GetComponentsInChildren<RoomInteraction>(true))
            {
                r.enabled = true;
                var s = Salas.First(x => x.id == r.roomId);
                r.bounds = new Vector4(s.x0, s.x1, W - s.p1, W - s.p0);
                if (r is CieloElqui sky)
                {
                    sky.orionCenter.y = W - sky.orionCenter.y; sky.cruzCenter.y = W - sky.cruzCenter.y;
                    sky.ceilingY = -.42f;
                }
                if (r is MaquetaViva model) model.boatCenter += Vector3.forward * (Flip(-10.4f) + 10.4f);
            }
            var ship = fit.GetComponentInChildren<BarcoExperience>(true);
            foreach (var mb in ship.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = true;
            // La cubierta quedó en las coordenadas del recorrido antiguo: +2 m en X (igual que el barco) y al lado correcto.
            ship.deck = new Vector4(ship.deck.x + 2f, Flip(ship.deck.y), ship.deck.z, ship.deck.w);
            if (fit.GetComponent<InteractionManager>() == null) fit.gameObject.AddComponent<InteractionManager>();
        }

        // ---- Edificio: pocas mallas por material, ya orientadas -------------------------------------------------------

        class Bucket { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>(); }

        static Transform Shell(GameObject old)
        {
            var glassPath = Dir + "/Materials/Vidrio_transparente.mat";
            var glass = AssetDatabase.LoadAssetAtPath<Material>(glassPath);
            if (glass == null) { AssetDatabase.CopyAsset(ProjectPaths.Materials + "/Vidrio.mat", glassPath); glass = AssetDatabase.LoadAssetAtPath<Material>(glassPath); }

            var buckets = new Dictionary<string, Bucket>(); var mats = new Dictionary<string, Material>();
            var glassWalls = new List<Bounds>(); int open = 0;
            foreach (var mf in old.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh; var r = mf.GetComponent<MeshRenderer>(); var b = r.bounds; string type = mf.name.Split(' ')[0];
                bool plate = type == "IfcPlate" && b.min.y > -.2f && b.min.y < 1f;
                if (plate)
                {
                    // Paño abierto como paso.
                    if (Pasos.Any(q => Mathf.Abs(b.center.x - q.x) < .76f && Mathf.Abs(-b.center.z - q.y) < .3f)) { open++; continue; }
                    glassWalls.Add(b);
                }
                bool solid = mf.GetComponent<Collider>() != null;
                var vs = mesh.vertices; var ns = mesh.normals; var uvs = mesh.uv; var shared = r.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var m = shared[Mathf.Min(sub, shared.Length - 1)];
                    if (type == "IfcPlate" || type == "IfcWindow") m = glass;
                    string key = m.name + (solid ? "_solido" : "_visual") + (b.center.y < -.3f ? "_P1" : "_P2");
                    Bucket k; if (!buckets.TryGetValue(key, out k)) { buckets[key] = k = new Bucket(); mats[key] = m; }
                    var map = new Dictionary<int, int>(); var tri = mesh.GetTriangles(sub);
                    for (int i = 0; i < tri.Length; i += 3)
                        foreach (int j in new[] { i, i + 2, i + 1 })   // al cambiar de lado se invierte el giro del triángulo
                        {
                            int q = tri[j], w;
                            if (!map.TryGetValue(q, out w)) { w = k.v.Count; map[q] = w; k.v.Add(Flip(vs[q])); k.n.Add(FlipDir(ns[q])); k.uv.Add(uvs[q]); }
                            k.t.Add(w);
                        }
                }
            }
            string path = Dir + "/Centro_orientado.asset";
            AssetDatabase.DeleteAsset(path);
            Mesh main = null;
            var root = new GameObject("Edificio_IFC").transform;
            foreach (var kv in buckets.OrderBy(x => x.Key))
            {
                var mesh = new Mesh { name = kv.Key, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(kv.Value.v); mesh.SetNormals(kv.Value.n); mesh.SetUVs(0, kv.Value.uv); mesh.SetTriangles(kv.Value.t, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents();
                if (main == null) { main = mesh; AssetDatabase.CreateAsset(mesh, path); } else AssetDatabase.AddObjectToAsset(mesh, path);
                var o = new GameObject(kv.Key); o.transform.SetParent(root, false); o.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mats[kv.Key];
                if (mats[kv.Key] == glass) r.shadowCastingMode = ShadowCastingMode.Off;
                if (kv.Key.Contains("_solido")) o.AddComponent<MeshCollider>().sharedMesh = mesh;
                o.isStatic = true;
            }
            // Las mamparas detienen al visitante pero no a los toques (capa Ignore Raycast).
            var screens = new GameObject("Mamparas (colisión)").transform; screens.SetParent(root, false);
            foreach (var b in glassWalls)
            {
                var o = new GameObject("Mampara") { layer = 2 }; o.transform.SetParent(screens, false); o.transform.position = Flip(b.center);
                o.AddComponent<BoxCollider>().size = new Vector3(Mathf.Max(.08f, b.size.x), b.size.y, Mathf.Max(.08f, b.size.z));
            }
            if (open != Pasos.Length) Debug.LogWarning("[Centro] Se esperaban " + Pasos.Length + " pasos en las mamparas y se abrieron " + open + ".");
            Object.DestroyImmediate(old);
            return root;
        }

        static void Lights(Transform fit)
        {
            // Los rellenos genéricos se reemplazan por las luces de Tabiques_y_luces.
            foreach (var l in fit.GetComponentsInChildren<Light>(true).Where(l => l.name == "Luz de ambiente de sala" || l.name == "Luz cowork").ToArray()) Object.DestroyImmediate(l.gameObject);
            foreach (var tm in fit.GetComponentsInChildren<TextMesh>().Where(t => t.name == "Nombre de sala").ToArray()) Object.DestroyImmediate(tm.gameObject);
        }

        /// <summary>Horizonte nocturno envolvente de la bahía (dos muros en un solo mar continuo) y cielo de estrellas.</summary>
        static void Bay(Transform room)
        {
            string matPath = Dir + "/Materials/Bahia_Horizonte.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { AssetDatabase.CopyAsset(ProjectPaths.Materials + "/Barco_Horizonte.mat", matPath); m = AssetDatabase.LoadAssetAtPath<Material>(matPath); }
            m.SetFloat("_Heading", 330f); m.SetFloat("_VDeg", 42f); m.SetFloat("_Horizon", .42f); EditorUtility.SetDirty(m);
            const float y0 = -3.53f, y1 = -.52f, xa = 31.48f, xb = 26.03f, back = -W + .56f, front = -W + 5.28f;
            // uv.x en grados, creciendo hacia la derecha de quien mira: muro del fondo (0 a 90) y muro lateral (90 a 168).
            var mesh = new Mesh { name = "Bahia_Horizonte" };
            mesh.vertices = new[] { new Vector3(xa, y0, back), new Vector3(xa, y1, back), new Vector3(xb, y0, back), new Vector3(xb, y1, back), new Vector3(xb, y0, front), new Vector3(xb, y1, front) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(90, 0), new Vector2(90, 1), new Vector2(168, 0), new Vector2(168, 1) };
            mesh.triangles = new[] { 0, 1, 2, 2, 1, 3, 2, 3, 4, 4, 3, 5 }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, Dir + "/Centro_orientado.asset");
            var o = new GameObject("Horizonte de la bahía"); o.transform.SetParent(room, false); o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            Box(room, "Cielo de la bahía", 26.0f, 31.5f, W - 5.3f, W - .5f, -.44f, -.42f, Mat("Ref_Constelaciones"), false);
        }

        // ---- Kiosco --------------------------------------------------------------------------------------------------

        static void Kiosk(Transform fit, UnityEngine.SceneManagement.Scene scene)
        {
            Object.DestroyImmediate(GameObject.Find("Visita_IFC"));
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.21f, .23f, .26f);

            var layout = Layout();
            Route(layout);
            File.WriteAllText(LayoutPath, JsonUtility.ToJson(layout, true));
            WriteInfo();
            AssetDatabase.ImportAsset(LayoutPath); AssetDatabase.ImportAsset(InfoPath);
            var layoutAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath); var infoAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(InfoPath);
            var dto = JsonUtility.FromJson<LayoutDto>(layoutAsset.text);
            foreach (var issue in TourValidator.Validate(dto, TourPlanner.Build(dto), JsonUtility.FromJson<RoomInfoFile>(infoAsset.text)))
                Debug.LogError("[Centro " + issue.Code + "] " + issue.Message);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x9F, 0xB8, 0xCC, 255);
            cam.nearClipPlane = .06f; cam.farClipPlane = 120f; cam.fieldOfView = 65f; camGo.AddComponent<AudioListener>();
            var rig = new GameObject("TourRig").AddComponent<TourCameraRig>(); rig.cam = cam; rig.useCinemachine = false;
            var free = new GameObject("FreeExplore").AddComponent<FreeExploreController>();
            var router = new GameObject("TouchInputRouter").AddComponent<TouchInputRouter>();
            var ui = new GameObject("TourUI").AddComponent<TourUI>();
            var tour = new GameObject("TourController").AddComponent<TourController>();
            tour.layoutJson = layoutAsset; tour.roomInfoJson = infoAsset; tour.rig = rig; tour.ui = ui; tour.free = free; tour.input = router;
            tour.barco = fit.GetComponentInChildren<BarcoExperience>(); tour.interactions = fit.GetComponent<InteractionManager>();
            tour.polish = PolishBuilder.Build();
            new GameObject("KioskManager").AddComponent<KioskManager>().tour = tour;
            var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();

            var lighting = rig.gameObject.AddComponent<IfcLighting>(); lighting.view = cam;
            lighting.lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).ToArray();
        }

        static LayoutDto Layout()
        {
            var d = new LayoutDto
            {
                notes = "Generado por CentroTourBuilder desde el modelo IFC. Metros. X: 0 = Aldunate, 49,8 = Melgarejo. Z: distancia a la medianera norte (13,8 menos la coordenada transversal del IFC). No editar a mano: usar el menú 27.",
                shell = new ShellDto { lengthX = 49.8f, widthZ = W, clearHeight = 3.25f }
            };
            d.floors.Add(new FloorDto { id = 1, name = "Piso 1", y = Y1 }); d.floors.Add(new FloorDto { id = 2, name = "Piso 2", y = 0f });
            foreach (var s in Salas)
            {
                d.rooms.Add(new RoomDto
                {
                    id = s.id, name = s.name, kind = RoomKind.Route, lighting = s.light, floor = s.floor,
                    rects = new List<RectDto> { new RectDto(s.x0, s.x1, W - s.p1, W - s.p0) },
                    hasAnchor = true, anchorX = s.sx, anchorZ = W - s.sp, hasLook = true, lookX = s.lx, lookZ = W - s.lp, lookY = s.lh
                });
                if (s.extra != null) d.rooms[d.rooms.Count - 1].rects.Add(s.extra);
                d.route.Add(s.id);
            }
            return d;
        }

        /// <summary>Vuelve a calcular el camino guiado con los muebles que hay ahora en la escena (lo usa el menú 29).</summary>
        internal static void RefreshRoute()
        {
            var layout = Layout(); Route(layout);
            File.WriteAllText(LayoutPath, JsonUtility.ToJson(layout, true)); AssetDatabase.ImportAsset(LayoutPath);
            WriteInfo(); AssetDatabase.ImportAsset(InfoPath);
        }

        /// <summary>Camino real entre paradas, calculado con NavMesh; donde no hay paso (otro piso, muro sin vano) empieza otro tramo.</summary>
        static void Route(LayoutDto d)
        {
            Physics.SyncTransforms();   // sin esto NavMesh ve los tabiques donde estaban antes de Turn y la cámara los atraviesa
            var settings = NavMesh.CreateSettings(); settings.agentRadius = .34f; settings.agentHeight = 1.7f; settings.agentClimb = .3f; settings.agentSlope = 30f;
            var sources = new List<NavMeshBuildSource>(); var world = new Bounds(new Vector3(25, 0, -7), new Vector3(48.5f, 20, 14));
            NavMeshBuilder.CollectSources(world, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            var instance = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings, sources, world, Vector3.zero, Quaternion.identity));
            var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
            try
            {
                Vector3 prev = Vector3.zero; int leg = 0; Sala before = null;
                foreach (var s in Salas)
                {
                    NavMeshHit hit; var want = LayoutSpace.ToWorld(s.sx, W - s.sp, s.y);
                    if (!NavMesh.SamplePosition(want, out hit, .8f, filter)) { Debug.LogError("[Centro] La parada de " + s.name + " no cae en piso caminable."); hit.position = want; }
                    if (new Vector2(hit.position.x - want.x, hit.position.z - want.z).magnitude > .15f) Debug.LogWarning("[Centro] La parada de " + s.name + " se corrió a " + hit.position);
                    if (before != null)
                    {
                        var path = new NavMeshPath();
                        bool walk = before.floor == s.floor && NavMesh.CalculatePath(prev, hit.position, filter, path) && path.status == NavMeshPathStatus.PathComplete;
                        if (walk)
                        {
                            var c = Dense(path.corners);
                            for (int i = 1; i + 1 < c.Count; i++) { NavMeshHit g; if (NavMesh.SamplePosition(c[i], out g, 1f, filter)) c[i] = new Vector3(c[i].x, g.position.y, c[i].z); d.path.Add(Point(c[i], s.floor, leg, -1)); }
                        }
                        else { leg++; Debug.Log("[Centro] " + before.name + " → " + s.name + ": sin paso caminable; la cámara corta con un fundido."); }
                    }
                    d.path.Add(Point(hit.position, s.floor, leg, s.id));
                    prev = hit.position; before = s;
                }
            }
            finally { NavMesh.RemoveNavMeshData(instance); NavMesh.RemoveSettings(settings.agentTypeID); }
            CheckRoute(d);
        }

        /// <summary>La cámara guiada no debe tocar nada sólido a la altura de los ojos (los cortes entre tramos van con fundido y no cuentan).</summary>
        static void CheckRoute(LayoutDto d)
        {
            var seen = new HashSet<string>();
            for (int i = 1; i < d.path.Count; i++)
            {
                var a = d.path[i - 1]; var b = d.path[i]; if (a.leg != b.leg) continue;
                for (float t = 0f; t < 1f; t += .1f)
                {
                    var w = LayoutSpace.ToWorld(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.z, b.z, t), Mathf.Lerp(a.y, b.y, t) + 1.55f);
                    foreach (var c in Physics.OverlapSphere(w, .12f, ~0, QueryTriggerInteraction.Ignore))
                        if (seen.Add(c.name + a.leg)) Debug.LogError("[Centro] La ruta guiada toca " + c.name + " en " + w.ToString("F2"));
                }
            }
        }

        static PathPointDto Point(Vector3 w, int floor, int leg, int stop) { return new PathPointDto { x = w.x, z = -w.z, y = w.y, floor = floor, leg = leg, stop = stop }; }

        /// <summary>Esquinas redondeadas (0,35 m) y puntos cada 0,5 m para que la cámara suba la rampa sin saltos.</summary>
        static List<Vector3> Dense(Vector3[] c)
        {
            var round = new List<Vector3> { c[0] };
            for (int i = 1; i + 1 < c.Length; i++)
            {
                float r = Mathf.Min(.35f, Vector3.Distance(c[i - 1], c[i]) * .45f, Vector3.Distance(c[i], c[i + 1]) * .45f);
                Vector3 a = Vector3.MoveTowards(c[i], c[i - 1], r), b = Vector3.MoveTowards(c[i], c[i + 1], r);
                for (int k = 0; k <= 4; k++) { float t = k / 4f; round.Add(Vector3.Lerp(Vector3.Lerp(a, c[i], t), Vector3.Lerp(c[i], b, t), t)); }
            }
            round.Add(c[c.Length - 1]);
            var o = new List<Vector3> { round[0] };
            for (int i = 1; i < round.Count; i++)
            {
                float len = Vector3.Distance(round[i - 1], round[i]); if (len < .02f) continue;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / .5f));
                for (int k = 1; k <= n; k++) o.Add(Vector3.Lerp(round[i - 1], round[i], k / (float)n));
            }
            return o;
        }

        /// <summary>Fichas: las mismas del recorrido, más la del coworking y sin referencias a la distribución antigua.</summary>
        static void WriteInfo()
        {
            var info = JsonUtility.FromJson<RoomInfoFile>(File.ReadAllText(ProjectPaths.Root + "/Data/room_info.json"));
            info.salas = Salas.Select(s => info.Find(s.id) ?? new RoomInfoDto { id = s.id }).ToList();
            var agora = info.Find(2);
            agora.titulo = "Ágora y conversatorio";
            agora.queSeHace = "Espacio abierto con gradas para conversatorios, charlas y encuentros con familias, mentores y otros municipios.";
            agora.tecnologia = "Pantalla, audio y micrófonos inalámbricos.";
            agora.resguardos = new List<string> { "Gradas con contrahuella cerrada, nariz antideslizante y pasamanos", "Peldaños de altura cómoda" };
            var cowork = info.Find(15);
            cowork.titulo = "Cowork";
            cowork.queSeHace = "Mesas compartidas para equipos y emprendimientos jóvenes: trabajar, reunirse y avanzar proyectos con apoyo de mentores.";
            cowork.tecnologia = "Puestos con computador portátil, conexión a internet y panel acústico.";
            cowork.resguardos = new List<string> { "Mobiliario estable y sin cantos vivos", "Circulación despejada hacia la rampa", "Panel acústico para bajar el ruido" };
            cowork.edad = info.Find(3).edad;
            var hall = info.Find(0);
            hall.titulo = "Recepción"; hall.edad = cowork.edad;
            hall.queSeHace = "Punto de bienvenida: aquí te orientan, revisas el directorio de los dos pisos y esperas con comodidad antes de comenzar.";
            hall.tecnologia = "Directorio digital y puesto de atención con computador.";
            hall.resguardos = new List<string> { "Mesón con tramo bajo para silla de ruedas y niños", "Paso despejado hacia las salas" };
            var expo = info.Find(13);
            expo.titulo = "Sala de exposiciones"; expo.edad = cowork.edad;
            expo.queSeHace = "Cierre del recorrido: charlas en el escenario, muestra de proyectos creados en el centro y mesas para conversar con sus autores.";
            expo.tecnologia = "Pantalla de escenario, focos en cercha, audio y vitrinas iluminadas.";
            expo.resguardos = new List<string> { "Pasillo central despejado", "Peldaños del escenario iluminados", "Baranda en el vacío de la escalera" };
            File.WriteAllText(InfoPath, JsonUtility.ToJson(info, true));
        }
    }
}
