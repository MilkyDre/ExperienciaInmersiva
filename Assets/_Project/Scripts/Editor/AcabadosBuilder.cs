using System;
using System.Collections.Generic;
using System.IO;
using CentroInnovacion.Core;
using CentroInnovacion.Runtime;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Acabados del edificio: texturas generadas por código (sin imágenes externas), pisos, muros y pilares con textura a escala
    /// real (1 textura = 1 a 3 m, continua entre piezas), zócalos, cielo raso con líneas de luz y respaldos con listones
    /// o paneles acústicos detrás de las pantallas. Todo se regenera con el menú 14 sin tocar los datos.
    /// </summary>
    [NoAutoStaticsCleanup] // solo tablas constantes
    public static class AcabadosBuilder
    {
        const string TexDir = ProjectPaths.Root + "/Art/Textures/Acabados";
        const string Ver = "_v1";   // súbela para regenerar las texturas

        // ---- Menú ---------------------------------------------------------------------------------------------

        [MenuItem("Tools/Centro Innovación/14 Regenerar acabados y pantallas")]
        public static void RebuildInOpenScene()
        {
            var dto = GreyboxBuilder.LoadValidated();
            if (dto == null) return;
            if (GameObject.Find("Greybox") == null) { Debug.LogError("[Acabados] Abre primero la escena Tour (menú 4 la genera)."); return; }
            Build(dto);
            PantallasBuilder.Build(dto);
            CoworkingBuilder.Build(dto);
            EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("[Centro Innovación] Acabados y pantallas regenerados. Guarda la escena (Ctrl+S).");
        }

        // ---- Construcción -------------------------------------------------------------------------------------

        public static void Build(LayoutDto dto)
        {
            ProjectPaths.EnsureFolder(ProjectPaths.Materials);
            ProjectPaths.EnsureFolder(TexDir);
            var greybox = GameObject.Find("Greybox");
            if (greybox == null) return;

            var old = GameObject.Find("Acabados"); if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject("Acabados").transform;

            // Pisos: material según la iluminación de la sala.
            foreach (var m in UnityEngine.Object.FindObjectsByType<RoomMarker>(FindObjectsSortMode.None))
            {
                string key = m.kind == RoomKind.Service || m.kind == RoomKind.Existing ? "servicio"
                           : (m.kind == RoomKind.Entry || m.kind == RoomKind.Exit) ? "nucleo" : m.lighting;
                Material mat = FloorMat(key, out float tile);
                foreach (Transform c in m.transform)
                    if (c.name == "Piso") Restyle(c.gameObject, mat, tile);
            }

            // Muros, dinteles y pilares.
            var muros = greybox.transform.Find("Muros");
            if (muros != null) foreach (Transform c in muros) Restyle(c.gameObject, WallMat(), 3f);
            var pilares = greybox.transform.Find("Pilares");
            if (pilares != null) foreach (Transform c in pilares) Restyle(c.gameObject, PillarMat(), 3f);

            float h = dto.shell.clearHeight, L = dto.shell.lengthX, W = dto.shell.widthZ, t = dto.shell.wallThickness;

            // Zócalos a lo largo de cada muro (las puertas quedan libres porque ahí no hay muro).
            var skirt = new MB();
            foreach (var b in WallPlanner.Plan(dto))
            {
                if (b.kind != "wall") continue;
                if (b.x1 - b.x0 >= b.z1 - b.z0)
                {
                    AddPlanBox(skirt, b.x0, b.x1, b.z0 - 0.02f, b.z0, 0f, 0.11f);
                    AddPlanBox(skirt, b.x0, b.x1, b.z1, b.z1 + 0.02f, 0f, 0.11f);
                }
                else
                {
                    AddPlanBox(skirt, b.x0 - 0.02f, b.x0, b.z0, b.z1, 0f, 0.11f);
                    AddPlanBox(skirt, b.x1, b.x1 + 0.02f, b.z0, b.z1, 0f, 0.11f);
                }
            }
            Spawn(root, "Zocalos", skirt.ToMesh("Acab_Zocalos"), BarcoBuilder.LitMat("Acab_Zocalo", new Color(0.16f, 0.18f, 0.20f), 0.3f, 0f), false);

            // Cielo raso por sala (las salas al aire libre quedan abiertas) y líneas de luz en las salas claras.
            var lit = new MB(); var semi = new MB(); var dark = new MB(); var led = new MB();
            var cw = CoworkingBuilder.Load();   // Hito 11: el ágora tiene un vacío (patio de luz) hacia el coworking del 3er nivel
            foreach (var r in dto.rooms)
            {
                if (r.lighting == Lighting.Natural) continue;
                bool overlapped = false;
                foreach (var o in dto.rooms) if (o.hallOverlaps.Contains(r.id)) overlapped = true;
                float drop = overlapped ? 0.008f : 0f;
                foreach (var q in r.rects)
                {
                    float x0 = Mathf.Max(q.x0, t), x1 = Mathf.Min(q.x1, L - t), z0 = Mathf.Max(q.z0, t), z1 = Mathf.Min(q.z1, W - t);
                    var target = r.lighting == Lighting.Dark ? dark : (r.lighting == Lighting.Semidark ? semi : lit);
                    if (cw != null && cw.room == r.id)
                    {
                        var v = cw.vacio;   // cielo alrededor del vacío; sin líneas de luz (cruzarían el vacío)
                        AddPlanBox(target, x0, x1, z0, v.z0, h - drop, h + 0.08f - drop, 1.2f);
                        AddPlanBox(target, x0, x1, v.z1, z1, h - drop, h + 0.08f - drop, 1.2f);
                        AddPlanBox(target, x0, v.x0, v.z0, v.z1, h - drop, h + 0.08f - drop, 1.2f);
                        AddPlanBox(target, v.x1, x1, v.z0, v.z1, h - drop, h + 0.08f - drop, 1.2f);
                        continue;
                    }
                    AddPlanBox(target, x0, x1, z0, z1, h - drop, h + 0.08f - drop, 1.2f);
                    if (r.lighting == Lighting.Dark || r.lighting == Lighting.Semidark || r.kind == RoomKind.Service || r.kind == RoomKind.Existing) continue;
                    float lx = x1 - x0, lz = z1 - z0;
                    if (Mathf.Min(lx, lz) < 3f || Mathf.Max(lx, lz) < 4f) continue;
                    for (int i = 1; i <= 2; i++)
                    {
                        float f = i / 3f;
                        if (lx >= lz) AddPlanBox(led, x0 + 0.6f, x1 - 0.6f, z0 + lz * f - 0.025f, z0 + lz * f + 0.025f, h - 0.012f, h - 0.002f);
                        else AddPlanBox(led, x0 + lx * f - 0.025f, x0 + lx * f + 0.025f, z0 + 0.6f, z1 - 0.6f, h - 0.012f, h - 0.002f);
                    }
                }
            }
            Spawn(root, "Cielo_claro", lit.ToMesh("Acab_Cielo_claro"), CeilingMat("Acab_Cielo", 0.92f), true);
            Spawn(root, "Cielo_semioscuro", semi.ToMesh("Acab_Cielo_semi"), CeilingMat("Acab_Cielo_semi", 0.45f), true);
            Spawn(root, "Cielo_oscuro", dark.ToMesh("Acab_Cielo_oscuro"), CeilingMat("Acab_Cielo_oscuro", 0.05f), true);
            Spawn(root, "Lineas_de_luz", led.ToMesh("Acab_Lineas_luz"), BarcoBuilder.EmissiveMat("Acab_Led_techo", new Color(0.85f, 0.94f, 1f), 0.9f), true);
        }

        static void Spawn(Transform parent, string name, Mesh mesh, Material mat, bool noShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            // El cielo raso no proyecta sombra: la luz de la escena queda igual que antes y solo se ve el techo.
            if (noShadows) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // Cambia la malla de una caja del greybox por otra con UV en metros, para que la textura tenga escala real.
        static void Restyle(GameObject go, Material mat, float tile)
        {
            var mf = go.GetComponent<MeshFilter>();
            var rend = go.GetComponent<Renderer>();
            if (mf == null || rend == null) return;
            rend.sharedMaterial = mat;
            if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("AcabadoBox")) return;   // ya restaurada
            Vector3 size = go.transform.lossyScale, c = go.transform.position;
            var mb = new MB();
            mb.tile = tile;
            mb.AddBox(c - size / 2f, c + size / 2f, c);
            mf.sharedMesh = mb.ToMesh("AcabadoBox");
            go.transform.localScale = Vector3.one;
            var bc = go.GetComponent<BoxCollider>();
            if (bc != null) { bc.size = size; bc.center = Vector3.zero; }
        }

        static void AddPlanBox(MB mb, float x0, float x1, float z0, float z1, float y0, float y1, float tile = 1f)
        {
            mb.tile = tile;
            // planta (X, Z) -> mundo (X, -Z)
            mb.AddBox(new Vector3(x0, y0, -z1), new Vector3(x1, y1, -z0), Vector3.zero);
        }

        // ---- Materiales ---------------------------------------------------------------------------------------

        static Material WallMat() { return BarcoBuilder.LitMat("Acab_Pared", new Color(0.96f, 0.95f, 0.93f), 0.1f, 0f, WallTex()); }
        static Material PillarMat() { return Architectural("concrete_panels") ?? BarcoBuilder.LitMat("Acab_Pilar", new Color(0.62f, 0.64f, 0.66f), 0.12f, 0f, WallTex()); }
        static Material Architectural(string set)
        {
            return AssetDatabase.LoadAssetAtPath<Material>("Assets/Textures/CentroCoquimbo/" + set + "/Mat_" + set + ".mat");
        }
        static Material CeilingMat(string name, float v) { return BarcoBuilder.LitMat(name, new Color(v, v, v), 0.1f, 0f, CeilingTex()); }
        internal static Material WoodSlatsMat() { return BarcoBuilder.LitMat("Acab_Listones", Color.white, 0.25f, 0f, SlatsTex()); }
        internal static Material AcousticMat() { return BarcoBuilder.LitMat("Acab_Acustico", Color.white, 0.05f, 0f, AcousticTex()); }

        static Material FloorMat(string key, out float tile)
        {
            tile = 1.2f;
            switch (key)
            {
                case Lighting.Semidark: tile = 1f; return BarcoBuilder.LitMat("Acab_Piso_semi", new Color(0.62f, 0.67f, 0.70f), 0.2f, 0f, RubberTex());
                case Lighting.Dark: tile = 1f; return BarcoBuilder.LitMat("Acab_Piso_oscuro", new Color(0.24f, 0.27f, 0.31f), 0.2f, 0f, RubberTex());
                case Lighting.Natural: tile = 1f; return BarcoBuilder.LitMat("Acab_Piso_natural", new Color(1f, 0.94f, 0.86f), 0.2f, 0f, DeckTex());
                case Lighting.Passage: return BarcoBuilder.LitMat("Acab_Piso_pasillo", new Color(0.78f, 0.90f, 0.80f), 0.35f, 0f, TileTex());
                case "servicio": return BarcoBuilder.LitMat("Acab_Piso_servicio", new Color(0.86f, 0.79f, 0.66f), 0.3f, 0f, TileTex());
                case "nucleo": return BarcoBuilder.LitMat("Acab_Piso_nucleo", new Color(0.89f, 0.83f, 0.69f), 0.3f, 0f, TileTex());
                default: return Architectural("large_grey_tiles") ?? BarcoBuilder.LitMat("Acab_Piso_claro", new Color(0.92f, 0.94f, 0.96f), 0.4f, 0f, TileTex());
            }
        }

        // ---- Texturas generadas por código ----------------------------------------------------------------------

        static Texture2D WallTex() { return MakeTex("Pared", 256, (u, v) => { float g = 0.95f + (Fbm(u, v, 8, 1) - 0.5f) * 0.06f; return new Color(g, g, g); }); }

        static Texture2D TileTex()
        {
            return MakeTex("Baldosa", 512, (u, v) =>
            {
                int cx = (int)Mathf.Floor(u * 2f), cy = (int)Mathf.Floor(v * 2f);
                float fu = u * 2f - cx, fv = v * 2f - cy;
                float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
                float g = 0.90f + (Hash(cx, cy, 5) - 0.5f) * 0.05f + (Fbm(u, v, 12, 2) - 0.5f) * 0.05f;
                if (edge < 0.012f) g *= 0.62f;
                return new Color(g, g, g);
            });
        }

        static Texture2D DeckTex()
        {
            return MakeTex("Deck", 512, (u, v) =>
            {
                const int rows = 7;
                int row = (int)Mathf.Floor(v * rows);
                float fr = v * rows - row;
                float tone = 0.62f + Hash(row, 3, 9) * 0.22f;
                float grain = Mathf.Sin(v * Mathf.PI * 2f * 28f + Fbm(u, v, 6, 4) * 5f) * 0.04f;
                float g = tone + grain + (Fbm(u, v, 10, 6) - 0.5f) * 0.08f;
                if (fr < 0.05f) g *= 0.55f;
                return new Color(g * 1.0f, g * 0.86f, g * 0.7f);
            });
        }

        static Texture2D RubberTex()
        {
            return MakeTex("Caucho", 256, (u, v) =>
            {
                int px = (int)(u * 256f), py = (int)(v * 256f);
                float g = 0.62f + (Hash(px, py, 11) - 0.5f) * 0.16f + (Fbm(u, v, 6, 7) - 0.5f) * 0.10f;
                return new Color(g, g, g);
            });
        }

        static Texture2D SlatsTex()
        {
            return MakeTex("Listones", 512, (u, v) =>
            {
                const int n = 16;
                int i = (int)Mathf.Floor(u * n);
                float fu = u * n - i;
                float tone = 0.80f + Hash(i, 1, 21) * 0.30f;
                float grain = Mathf.Sin(v * Mathf.PI * 2f * 3f + Hash(i, 2, 22) * 6f) * 0.04f + (Fbm(u, v, 8, 23) - 0.5f) * 0.08f;
                float g = tone + grain;
                if (fu < 0.10f || fu > 0.90f) g = 0.10f;
                return new Color(0.72f * g, 0.50f * g, 0.30f * g);
            });
        }

        static Texture2D AcousticTex()
        {
            return MakeTex("Acustico", 512, (u, v) =>
            {
                int px = (int)(u * 512f), py = (int)(v * 512f);
                float n = (Hash(px, py, 31) - 0.5f) * 0.10f + (Fbm(u, v, 16, 32) - 0.5f) * 0.10f;
                float fu = u * 2f - Mathf.Floor(u * 2f), fv = v * 2f - Mathf.Floor(v * 2f);
                float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
                float k = edge < 0.008f ? 0.45f : 1f;
                return new Color((0.17f + n) * k, (0.30f + n) * k, (0.34f + n) * k);
            });
        }

        static Texture2D CeilingTex()
        {
            return MakeTex("Cielo", 512, (u, v) =>
            {
                int cx = (int)Mathf.Floor(u * 2f), cy = (int)Mathf.Floor(v * 2f);
                float fu = u * 2f - cx, fv = v * 2f - cy;
                float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
                float g = 0.95f + (Fbm(u, v, 10, 41) - 0.5f) * 0.05f;
                if (edge < 0.010f) g *= 0.70f;
                float dx = Mathf.Abs(Mathf.Repeat(fu * 8f, 1f) - 0.5f), dy = Mathf.Abs(Mathf.Repeat(fv * 8f, 1f) - 0.5f);
                if (edge > 0.05f && dx * dx + dy * dy < 0.012f) g *= 0.82f;
                return new Color(g, g, g);
            });
        }

        internal static Texture2D ScreenBackgroundTex()
        {
            return MakeTex("PantallaFondo", 128, (u, v) =>
            {
                float g = Mathf.Lerp(0.05f, 0.11f, v);
                float scan = (Mathf.Repeat(v * 128f, 6f) < 1f) ? 0.012f : 0f;
                return new Color(0.02f + scan, g * 0.9f + scan, g * 1.25f + scan);
            }, false);
        }

        static Texture2D MakeTex(string name, int size, Func<float, float, Color> f, bool tile = true)
        {
            string path = TexDir + "/" + name + Ver + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            ProjectPaths.EnsureFolder(TexDir);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color c = f((x + 0.5f) / size, (y + 0.5f) / size);
                    px[y * size + x] = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), 255);
                }
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 8;
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Ruido de valor que se repite sin costuras (periodo entero) y su suma por octavas.
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        static float VNoise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = (int)Mathf.Floor(x), y0 = (int)Mathf.Floor(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % period) + period) % period, xb = (xa + 1) % period;
            int ya = ((y0 % period) + period) % period, yb = (ya + 1) % period;
            float a = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx);
            float b = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx);
            return Mathf.Lerp(a, b, fy);
        }

        static float Fbm(float u, float v, int basePeriod, int seed)
        {
            float sum = 0f, amp = 0.5f, total = 0f;
            for (int i = 0; i < 4; i++) { sum += amp * VNoise(u, v, basePeriod << i, seed + i); total += amp; amp *= 0.5f; }
            return sum / total;
        }

        // ---- Mallas con UV en metros ----------------------------------------------------------------------------

        sealed class MB
        {
            public float tile = 1f;
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            // Caja entre dos esquinas del mundo; los vértices se guardan relativos a origin y la textura sigue el mundo.
            public void AddBox(Vector3 a, Vector3 b, Vector3 origin)
            {
                Quad(new Vector3(b.x, a.y, a.z), new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, b.y, a.z), Vector3.right, 0, origin);
                Quad(new Vector3(a.x, a.y, b.z), new Vector3(a.x, a.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(a.x, b.y, b.z), Vector3.left, 0, origin);
                Quad(new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), Vector3.up, 1, origin);
                Quad(new Vector3(a.x, a.y, b.z), new Vector3(b.x, a.y, b.z), new Vector3(b.x, a.y, a.z), new Vector3(a.x, a.y, a.z), Vector3.down, 1, origin);
                Quad(new Vector3(b.x, a.y, b.z), new Vector3(a.x, a.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(b.x, b.y, b.z), Vector3.forward, 2, origin);
                Quad(new Vector3(a.x, a.y, a.z), new Vector3(b.x, a.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(a.x, b.y, a.z), Vector3.back, 2, origin);
            }

            void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, int axis, Vector3 origin)
            {
                int i = v.Count;
                Vector3[] ps = { p0, p1, p2, p3 };
                foreach (var p in ps)
                {
                    v.Add(p - origin); n.Add(normal);
                    uv.Add(axis == 0 ? new Vector2(p.z, p.y) / tile : axis == 1 ? new Vector2(p.x, p.z) / tile : new Vector2(p.x, p.y) / tile);
                }
                // Unity: la cara frontal es la que se ve con el producto cruz (p1-p0) x (p2-p0) alineado con la normal.
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), normal) > 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 60000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                m.RecalculateTangents();
                return m;
            }
        }
    }
}
