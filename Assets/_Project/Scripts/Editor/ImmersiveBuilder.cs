using System.Collections.Generic;
using System.Linq;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Construye las salas 5 a 8 (Bahía pirata, Maqueta viva, Cielo de Elqui, Bajo el mar): materiales, luces tenues, la maqueta
    /// con su relieve y las experiencias táctiles (componentes RoomInteraction). Requiere la utilería (PropsBuilder) en la escena.
    /// </summary>
    public static class ImmersiveBuilder
    {
        [MenuItem("Tools/Centro Innovación/7 Regenerar utilería y salas inmersivas (escena abierta)")]
        public static void BuildInOpenScene()
        {
            var dto = GreyboxBuilder.LoadValidated();
            if (dto == null) return;
            PropsBuilder.Build(dto);
            var mgr = Build(dto);
            var tour = Object.FindAnyObjectByType<TourController>();
            if (tour != null && mgr != null) { tour.interactions = mgr; EditorUtility.SetDirty(tour); }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Centro Innovación] Salas inmersivas regeneradas" + (tour == null ? " (no hay TourController: usa '4 Generar escena')." : "."));
        }

        public static InteractionManager Build(LayoutDto dto)
        {
            var old = GameObject.Find("SalasInmersivas"); if (old != null) Object.DestroyImmediate(old);
            ProjectPaths.EnsureFolder(ProjectPaths.Materials);
            ProjectPaths.EnsureFolder(ProjectPaths.Root + "/Art/Meshes");

            var glow = BarcoBuilder.ShaderMat("Inmersivo_Brillo", "CentroInnovacion/Inmersivo/Brillo");
            var ghost = BarcoBuilder.ShaderMat("Inmersivo_Fantasma", "CentroInnovacion/Inmersivo/Brillo");
            var coin = UnlitMat("Moneda_Oro", new Color32(0xF2, 0xC2, 0x3A, 255));
            var fish = UnlitMat("Pez", Color.white);
            var rooms = dto.rooms.ToDictionary(r => r.id);

            var root = new GameObject("SalasInmersivas");
            var mgr = root.AddComponent<InteractionManager>();
            var drake = HoloMesh("holo_drake");

            // ---- Sala 1: Galería holográfica (hologramas de Blender sobre los pedestales) ----
            var r1 = rooms[1];
            var galeria = Child<GaleriaHolografica>(root, "Galería holográfica", r1, "Toca un pedestal para despertar su holograma.");
            galeria.ghostMaterial = ghost; galeria.glow = glow;
            galeria.pedestals = Object.FindObjectsByType<PropTag>().Where(t => t.kind == "pedestal_holo")
                                      .OrderBy(t => t.transform.position.x).Select(t => t.transform).ToArray();
            galeria.figures = new[] { drake, HoloMesh("holo_guia"), HoloMesh("holo_galeon") };
            galeria.scales = new[] { 0.9f, 0.9f, 0.7f };
            galeria.spins = new[] { false, false, true };
            galeria.captions = new[]
            {
                "Francis Drake, corsario inglés, pasó por esta costa en 1578. La leyenda dice que escondió un tesoro en La Herradura.",
                "¡Hola! Soy una guía holográfica. Aquí puedes programar, crear con inteligencia artificial e imprimir tus ideas en 3D.",
                "La nave de Drake, el Golden Hind, dio la vuelta al mundo entre 1577 y 1580.",
            };
            if (galeria.pedestals.Length < 3) Debug.LogWarning("[Inmersivo] La galería tiene " + galeria.pedestals.Length + " pedestales (se esperan 3).");

            // ---- Sala 5: Bahía pirata ----
            var r5 = rooms[5];
            var pirata = Child<BahiaPirata>(root, "Bahía pirata", r5, "Toca las paredes para lanzar ondas, los barriles para soltar monedas y el cofre para despertar al corsario Drake.");
            pirata.glow = glow; pirata.coinMaterial = coin; pirata.ghostMaterial = ghost;
            var chest = Object.FindObjectsByType<PropTag>().FirstOrDefault(t => t.kind == "cofre");
            pirata.chest = chest != null ? chest.transform : null;
            pirata.ghostMesh = drake;
            pirata.ghostCaption = "¡Soy Francis Drake! Navegué por esta bahía en 1578. ¿Será cierto lo del tesoro?";
            foreach (var pos in new[] { new Vector2(28.4f, 2.6f), new Vector2(27.0f, 4.0f) })
                Lantern(pirata.transform, LayoutSpace.ToWorld(pos.x, pos.y, 2.3f), new Color32(0xFF, 0x9A, 0x4A, 255), 1.5f, 4.2f);

            // ---- Sala 6: Maqueta viva ----
            var r6 = rooms[6];
            var maquetaComp = Child<MaquetaViva>(root, "Maqueta viva", r6, "Toca la maqueta para que caiga la noche o amanezca. Mira cómo sube y baja la marea.");
            maquetaComp.glow = glow;
            var table = Object.FindObjectsByType<PropTag>().FirstOrDefault(t => t.kind == "maqueta");
            if (table != null) BuildMaqueta(maquetaComp, table.transform, dto);
            else Debug.LogWarning("[Inmersivo] No hay un objeto 'maqueta' en la sala 6 (revisa props.json).");

            // ---- Sala 7: Cielo de Elqui ----
            var r7 = rooms[7];
            var cielo = Child<CieloElqui>(root, "Cielo de Elqui", r7, "Apoya el dedo en una estrella y arrástralo hasta otra para dibujar la Cruz del Sur y Orión.");
            cielo.glow = glow; cielo.ceilingY = dto.shell.clearHeight - 0.05f;
            Lantern(cielo.transform, LayoutSpace.ToWorld(17.9f, 2.4f, 0.5f), new Color32(0x5A, 0x6E, 0xB0, 255), 0.5f, 3.5f);   // un resplandor azul muy tenue para ubicarse

            // ---- Sala 8: Bajo el mar ----
            var r8 = rooms[8];
            var mar = Child<BajoElMar>(root, "Bajo el mar", r8, "Toca el piso: los peces se asustan y se alejan.");
            mar.fishMaterial = fish;
            BuildSeabed(mar.transform, r8, glow);
            foreach (var pos in new[] { new Vector2(10.8f, 2.4f), new Vector2(13.4f, 2.4f) })
                Lantern(mar.transform, LayoutSpace.ToWorld(pos.x, pos.y, 2.6f), new Color32(0x2E, 0x9C, 0xD8, 255), 1.1f, 4.0f);

            // ---- Sala 14: muro de ideas del rincón de mentoría (estudio de casos: sala de lluvia de ideas) ----
            var r14 = rooms[14];
            var muro = Child<MuroDeIdeas>(root, "Muro de ideas", r14, "Toca el muro de ideas para pegar una idea en una nota.");
            var board = Object.FindObjectsByType<PropTag>().FirstOrDefault(t => t.kind == "muro_ideas");
            muro.board = board != null ? board.transform : null;
            muro.noteMaterial = TransparentMat("Nota_Adhesiva", Color.white);
            muro.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            muro.ideas = new[]
            {
                "Un robot que limpie la playa", "App para saber cuándo pasa la micro", "Videojuego de la bahía de Coquimbo",
                "Mapa del reciclaje del barrio", "Huerto que se riega solo", "Audioguía del faro",
                "Juguetes impresos en 3D para el jardín infantil", "Sensor de calidad del aire", "Feria de proyectos en la plaza",
                "Taller de música electrónica", "Señalética en braille impresa en 3D", "Ruta pirata con realidad aumentada",
            };
            if (muro.board != null)   // el muro norte de la plaza queda a contraluz: una luz cálida suave sobre la pizarra
            {
                Vector2 b = LayoutSpace.ToPlan(muro.board.position), c = new Vector2((r14.rects[0].x0 + r14.rects[0].x1) * 0.5f, (r14.rects[0].z0 + r14.rects[0].z1) * 0.5f);
                Vector2 hacia = b + (c - b).normalized * 1.1f;   // 1,1 m hacia el centro de la plaza
                Lantern(muro.transform, LayoutSpace.ToWorld(hacia.x, hacia.y, 2.2f), new Color32(0xFF, 0xF1, 0xDC, 255), 0.9f, 3.2f);
            }
            if (muro.board == null) Debug.LogWarning("[Inmersivo] No hay un objeto 'muro_ideas' en la sala 14 (revisa props.json).");

            AssetDatabase.SaveAssets();
            return mgr;
        }

        /// <summary>Malla de un holograma hecho con tools/blender/hologramas.py (null si falta: queda el respaldo simple).</summary>
        static Mesh HoloMesh(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(ProjectPaths.Root + "/Art/Models/Hologramas/" + name + ".fbx");
            if (m == null) Debug.LogWarning("[Inmersivo] Falta el holograma " + name + ".fbx (ver docs/BLENDER.md).");
            return m;
        }

        static T Child<T>(GameObject parent, string name, RoomDto room, string hint) where T : RoomInteraction
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var c = go.AddComponent<T>();
            c.roomId = room.id; c.hint = hint;
            var q = room.rects[0];
            c.bounds = new Vector4(q.x0, q.x1, q.z0, q.z1);
            return c;
        }

        static void Lantern(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject("Luz tenue").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = pos;
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        }

        // ---- Sala 8: fondo marino (piso azul profundo + cáusticas animadas) ----

        static void BuildSeabed(Transform parent, RoomDto room, Material glow)
        {
            var q = room.rects[0];
            float m = 0.15f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Fondo marino";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(parent, false);
            floor.transform.position = LayoutSpace.ToWorld((q.x0 + q.x1) / 2f, (q.z0 + q.z1) / 2f, 0.012f);
            floor.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            floor.transform.localScale = new Vector3(q.x1 - q.x0 - 2f * m, q.z1 - q.z0 - 2f * m, 1f);
            floor.GetComponent<Renderer>().sharedMaterial = BarcoBuilder.LitMat("Fondo_Marino", new Color32(0x0B, 0x2A, 0x4A, 255), 0.1f, 0f);

            var caustics = GlowQuads.Create("Cáusticas", parent, glow, GlowQuads.Caustics);
            caustics.transform.position = LayoutSpace.ToWorld((q.x0 + q.x1) / 2f, (q.z0 + q.z1) / 2f, 0.02f);
            caustics.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            caustics.transform.localScale = floor.transform.localScale;
            GlowQuads.Set(caustics, new Color(0.35f, 0.85f, 1f, 1f), 1.1f, 0f, GlowQuads.Caustics);
        }

        // ---- Sala 6: relieve de la bahía, agua, botes y luces ----

        static void BuildMaqueta(MaquetaViva comp, Transform table, LayoutDto dto)
        {
            var box = table.GetComponent<BoxCollider>();
            Vector3 size = table.localScale;
            float w = size.x, d = size.z, top = table.position.y + size.y / 2f;
            Vector3 c = table.position;

            const int nu = 48, nv = 30;
            var verts = new Vector3[(nu + 1) * (nv + 1)];
            var tris = new List<int>();
            float[,] hgt = new float[nu + 1, nv + 1];
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    float h = Terrain(u, v);
                    hgt[i, j] = h;
                    // u va de poniente a oriente (X), v de norte a sur (Z de planta crece hacia el sur = -Z de mundo).
                    verts[j * (nu + 1) + i] = new Vector3(c.x + (u - 0.5f) * (w - 0.1f), top + h, c.z + (0.5f - v) * (d - 0.1f));
                }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a = j * (nu + 1) + i, b = a + 1, e = a + nu + 1, f = e + 1;
                    tris.Add(a); tris.Add(b); tris.Add(e);
                    tris.Add(b); tris.Add(f); tris.Add(e);
                }
            var mesh = new Mesh { name = "Maqueta_Relieve" };
            mesh.vertices = verts; mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh = BarcoBuilder.SaveMesh("Maqueta_Relieve", mesh);

            var terrain = new GameObject("Relieve");
            terrain.transform.SetParent(comp.transform, true);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = BarcoBuilder.LitMat("Maqueta_Blanca", new Color32(0xF2, 0xF0, 0xEA, 255), 0.15f, 0f);

            // Agua: plano translúcido que sube y baja con la marea.
            float waterY = top + 0.05f;
            var water = GameObject.CreatePrimitive(PrimitiveType.Quad);
            water.name = "Agua";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(comp.transform, true);
            water.transform.position = new Vector3(c.x, waterY, c.z);
            water.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            water.transform.localScale = new Vector3(w - 0.1f, d - 0.1f, 1f);
            var wr = water.GetComponent<Renderer>();
            wr.sharedMaterial = TransparentMat("Maqueta_Agua", new Color(0.55f, 0.78f, 0.95f, 0.8f));
            wr.shadowCastingMode = ShadowCastingMode.Off;

            comp.water = wr; comp.waterBaseY = waterY;
            comp.boatCenter = new Vector3(c.x - w * 0.2f, waterY, c.z + d * 0.05f);
            comp.boatRadius = new Vector2(w * 0.22f, d * 0.25f);

            // Botes: casco blanco con una vela.
            var hull = BarcoBuilder.LitMat("Maqueta_Bote", new Color32(0xC9, 0x3C, 0x3C, 255), 0.3f, 0f);
            var boats = new List<Transform>();
            for (int k = 0; k < 3; k++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = "Bote " + (k + 1);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.transform.SetParent(comp.transform, true);
                b.transform.localScale = new Vector3(0.035f, 0.02f, 0.09f);
                b.GetComponent<Renderer>().sharedMaterial = hull;
                var sail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sail.name = "Vela";
                Object.DestroyImmediate(sail.GetComponent<Collider>());
                sail.transform.SetParent(b.transform, false);
                sail.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                sail.transform.localScale = new Vector3(0.1f, 2f, 0.55f);
                sail.GetComponent<Renderer>().sharedMaterial = BarcoBuilder.LitMat("Maqueta_Vela", Color.white, 0.2f, 0f);
                boats.Add(b.transform);
            }
            comp.boats = boats.ToArray();

            // Luces de ciudad: puntos sobre la costa (donde el relieve cruza la línea de agua) hacia el sur y el oriente.
            var lights = new List<Transform>();
            for (int j = 8; j <= nv - 2; j += 3)
                for (int i = 4; i < nu; i++)
                {
                    float hh = hgt[i, j];
                    if (hh > 0.075f && hh < 0.10f)
                    {
                        var t = new GameObject("Luz " + lights.Count).transform;
                        t.SetParent(comp.transform, true);
                        t.position = new Vector3(verts[j * (nu + 1) + i].x, top + hh + 0.004f, verts[j * (nu + 1) + i].z);
                        lights.Add(t);
                        break;
                    }
                }
            comp.cityLights = lights.ToArray();

            // Foco sobre la maqueta.
            var lampGo = new GameObject("Foco maqueta");
            lampGo.transform.SetParent(comp.transform, false);
            lampGo.transform.position = new Vector3(c.x, 2.7f, c.z);
            lampGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Spot; lamp.spotAngle = 70f; lamp.innerSpotAngle = 40f; lamp.range = 4f; lamp.shadows = LightShadows.None;
            lamp.intensity = comp.dayIntensity;
            comp.lamp = lamp;
            if (box == null) Debug.LogWarning("[Inmersivo] La maqueta no tiene collider.");
        }

        /// <summary>Altura (m) del relieve en (u, v): costa que avanza hacia el poniente al sur, con una península y colinas suaves.</summary>
        static float Terrain(float u, float v)
        {
            float coast = 0.62f + 0.07f * Mathf.Sin(v * 5.5f) - 0.28f * v * v;
            float land = Mathf.Clamp01((u - coast) / 0.14f);
            land = land * land * (3f - 2f * land);
            float pen = Mathf.Exp(-((u - 0.30f) * (u - 0.30f) / 0.012f + (v - 0.86f) * (v - 0.86f) / 0.010f));
            float hills = 0.5f + 0.5f * Mathf.Sin(u * 17f) * Mathf.Sin(v * 13f + 1f);
            float seabed = 0.012f + 0.012f * Mathf.Sin(u * 9f + v * 7f);
            return seabed + (land + pen) * (0.06f + 0.05f * hills) + (land + pen) * 0.03f;
        }

        static Material UnlitMat(string name, Color color)
        {
            string path = ProjectPaths.Materials + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material TransparentMat(string name, Color color)
        {
            var m = UnlitMat(name, color);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
