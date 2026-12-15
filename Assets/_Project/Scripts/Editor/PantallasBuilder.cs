using System.Collections.Generic;
using System.IO;
using CentroInnovacion.Core;
using CentroInnovacion.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Pantallas de pared (Data/screens.json) con su respaldo de listones o paneles acústicos y una línea de luz.
    /// Los datos se validan con las reglas W01-W09 (las mismas de las pruebas de .NET). Cada pantalla es un marco, un fondo
    /// y dos textos que cambian con un fundido suave (PantallaMural). En el vestíbulo suma el nombre del centro sobre la pantalla.
    /// </summary>
    public static class PantallasBuilder
    {
        public const string ScreensJson = ProjectPaths.Root + "/Data/screens.json";
        const float FrameDepth = 0.06f, BackdropDepth = 0.03f;

        static readonly Color[] AccentColors =
        {
            new Color(0.20f, 0.82f, 0.86f), new Color(0.35f, 0.62f, 1.00f), new Color(0.40f, 0.85f, 0.55f),
            new Color(1.00f, 0.72f, 0.28f), new Color(0.72f, 0.52f, 1.00f),
        };

        /// <summary>Lee y valida screens.json. Devuelve null si hay errores.</summary>
        public static ScreensFile LoadValidated(LayoutDto dto, PropsFile props)
        {
            if (!File.Exists(ScreensJson)) { Debug.LogError("[Pantallas] Falta " + ScreensJson); return null; }
            var file = JsonUtility.FromJson<ScreensFile>(File.ReadAllText(ScreensJson));
            bool ok = true;
            foreach (var i in WallScreenValidator.Validate(dto, props, file))
            {
                if (i.Severity == Severity.Error) { Debug.LogError("[Pantallas " + i.Code + "] " + i.Message); ok = false; }
                else Debug.LogWarning("[Pantallas " + i.Code + "] " + i.Message);
            }
            if (!ok) { Debug.LogError("[Centro Innovación] Las pantallas tienen errores; no se construyen."); return null; }
            return file;
        }

        public static void Build(LayoutDto dto)
        {
            var props = PropsBuilder.LoadValidated(dto);
            if (props == null) return;
            var file = LoadValidated(dto, props);
            if (file == null) return;
            ProjectPaths.EnsureFolder(ProjectPaths.Materials);

            var old = GameObject.Find("Pantallas"); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Pantallas").transform;

            var frameMat = BarcoBuilder.LitMat("Pantalla_Marco", new Color(0.04f, 0.045f, 0.05f), 0.5f, 0.4f);
            var bgMat = BarcoBuilder.ShaderMat("Pantalla_Fondo", "Universal Render Pipeline/Unlit");
            bgMat.SetTexture("_BaseMap", AcabadosBuilder.ScreenBackgroundTex());
            bgMat.SetColor("_BaseColor", new Color(0.9f, 0.95f, 1f));
            var barMat = BarcoBuilder.ShaderMat("Pantalla_Acento", "Universal Render Pipeline/Unlit");
            barMat.SetColor("_BaseColor", AccentColors[0]);
            EditorUtility.SetDirty(bgMat); EditorUtility.SetDirty(barMat);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            int index = 0;
            foreach (var s in file.screens)
            {
                var group = new GameObject("Pantalla " + s.id + " (sala " + s.room + ")").transform;
                group.SetParent(root, false);

                // Orientación: el Quad y el TextMesh se ven desde su lado -Z, así que el eje +Z mira hacia la pared.
                Vector3 n = new Vector3(s.nx, 0f, -s.nz);                 // normal hacia la sala, en el mundo
                Quaternion rot = Quaternion.LookRotation(-n, Vector3.up);
                Vector3 face = LayoutSpace.ToWorld(s.x, s.z, s.y);        // centro de la pantalla sobre el muro

                // Respaldo (listones de madera o panel acústico según la sala) y línea de luz bajo él.
                bool wood = s.room == 0 || s.room == 2 || s.room == 13 || s.room == 14;
                var backdrop = Box("Respaldo", group, face + n * (BackdropDepth / 2f), rot, new Vector3(s.w + 0.6f, s.h + 0.6f, BackdropDepth),
                                   wood ? AcabadosBuilder.WoodSlatsMat() : AcabadosBuilder.AcousticMat(), true);
                var slides = ScreenCatalog.Get(s.content);
                int accent = Mathf.Clamp(slides[0].accent, 0, AccentColors.Length - 1);
                Box("Linea_de_luz", group, face + n * 0.025f - new Vector3(0f, (s.h + 0.6f) / 2f + 0.013f, 0f), rot, new Vector3(s.w + 0.6f, 0.025f, 0.05f),
                    BarcoBuilder.EmissiveMat("Pantalla_Led_" + accent, AccentColors[accent], 1.1f), true);

                // Marco, fondo y textos.
                var frame = Box("Marco", group, face + n * (BackdropDepth + FrameDepth / 2f), rot, new Vector3(s.w + 0.08f, s.h + 0.08f, FrameDepth), frameMat, true);
                var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
                panel.name = "Fondo";
                Object.DestroyImmediate(panel.GetComponent<Collider>());
                panel.transform.SetParent(frame.transform, false);
                // El marco está escalado: en su espacio local el fondo mide w/(w+0,08) x h/(h+0,08) y sobresale 2 mm de su cara frontal.
                panel.transform.localScale = new Vector3(s.w / (s.w + 0.08f), s.h / (s.h + 0.08f), 1f);
                panel.transform.localPosition = new Vector3(0f, 0f, -(0.5f + 0.002f / FrameDepth));
                panel.GetComponent<Renderer>().sharedMaterial = bgMat;
                SetNoShadows(panel);

                // Los textos y la barra de acento cuelgan de un hijo sin escala para trabajar en metros.
                var content = new GameObject("Contenido").transform;
                content.SetParent(group, false);
                content.position = face + n * (BackdropDepth + FrameDepth + 0.004f);
                content.rotation = rot;

                if (s.content == ScreenCatalog.LiveTaller)
                {
                    EnVivo(dto, group, content, panel.GetComponent<Renderer>(), s, font);
                    continue;
                }

                var title = Text("Titulo", content, new Vector3(0f, s.h * 0.12f, 0f), font);
                var line = Text("Texto", content, new Vector3(0f, -s.h * 0.10f, 0f), font);
                var bar = GameObject.CreatePrimitive(PrimitiveType.Quad);
                bar.name = "Acento";
                Object.DestroyImmediate(bar.GetComponent<Collider>());
                bar.transform.SetParent(content, false);
                bar.transform.localPosition = new Vector3(0f, -s.h * 0.30f, -0.001f);
                bar.transform.localScale = new Vector3(s.w * 0.5f, s.h * 0.02f, 1f);
                bar.GetComponent<Renderer>().sharedMaterial = barMat;
                SetNoShadows(bar);

                var mural = group.gameObject.AddComponent<PantallaMural>();
                mural.content = s.content; mural.width = s.w; mural.height = s.h;
                mural.phase = index * 3.7f;   // desfase para que no cambien todas a la vez
                mural.title = title; mural.line = line; mural.accentBar = bar.GetComponent<Renderer>();
                index++;

                // Marca del centro sobre la pantalla de bienvenida.
                if (s.content == "bienvenida")
                {
                    var brand = Text("Marca", content, new Vector3(0f, s.h / 2f + 0.3f + 0.24f, 0f), font);
                    brand.text = "CREA COQUIMBO";
                    brand.fontSize = 64; brand.characterSize = 0.26f / 6.4f;
                    brand.color = AccentColors[0];
                }
            }
            Debug.Log("[Centro Innovación] Pantallas: " + file.screens.Count + " (valida con el menú 14 o las pruebas de .NET).");
        }

        /// <summary>
        /// Pantalla del pasillo que muestra el taller en vivo: una cámara fija en la esquina del taller mira hacia los bancos y las
        /// impresoras (y, al fondo, el ventanal a la plaza). Abajo, una leyenda fija "EN VIVO" con un punto rojo que no parpadea.
        /// </summary>
        static void EnVivo(LayoutDto dto, Transform group, Transform content, Renderer panel, ScreenDto s, Font font)
        {
            var liveMat = BarcoBuilder.ShaderMat("Pantalla_EnVivo", "Universal Render Pipeline/Unlit");
            liveMat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(liveMat);
            panel.sharedMaterial = liveMat;

            var taller = dto.rooms.Find(r => r.id == 12).rects[0];
            var camGo = new GameObject("Camara_Taller_EnVivo");
            camGo.transform.SetParent(group, false);
            camGo.transform.position = LayoutSpace.ToWorld(taller.x0 + 0.45f, taller.z0 + 0.45f, 2.7f);
            camGo.transform.rotation = Quaternion.LookRotation(LayoutSpace.ToWorld(taller.x1 - 2.6f, taller.z1 - 1.0f, 0.7f) - camGo.transform.position, Vector3.up);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 40f;
            cam.enabled = false;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; data.renderShadows = false;
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;

            var slide = ScreenCatalog.Get(s.content)[0];
            float bx = -s.w / 2 + 0.08f, by = -s.h / 2 + 0.09f;
            var strip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            strip.name = "Franja";
            Object.DestroyImmediate(strip.GetComponent<Collider>());
            strip.transform.SetParent(content, false);
            strip.transform.localPosition = new Vector3(0f, by, -0.001f);
            strip.transform.localScale = new Vector3(s.w, 0.15f, 1f);
            strip.GetComponent<Renderer>().sharedMaterial = BarcoBuilder.LitMat("Pantalla_Franja", new Color(0.02f, 0.03f, 0.04f), 0.2f, 0f);
            SetNoShadows(strip);
            var dot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            dot.name = "Punto";
            Object.DestroyImmediate(dot.GetComponent<Collider>());
            dot.transform.SetParent(content, false);
            dot.transform.localPosition = new Vector3(bx + 0.03f, by, -0.002f);
            dot.transform.localScale = new Vector3(0.045f, 0.045f, 1f);
            dot.GetComponent<Renderer>().sharedMaterial = BarcoBuilder.EmissiveMat("Pantalla_EnVivo_Punto", new Color(0.95f, 0.22f, 0.20f), 1.2f);
            SetNoShadows(dot);
            var label = Text("EnVivo", content, new Vector3(bx + 0.08f, by, -0.002f), font);
            label.anchor = TextAnchor.MiddleLeft; label.alignment = TextAlignment.Left;
            label.text = slide.title.ToUpperInvariant() + "  ·  " + slide.line;
            label.characterSize = 0.055f / 6.4f;
            label.color = new Color(0.95f, 0.97f, 1f);

            var vivo = group.gameObject.AddComponent<VentanaEnVivo>();
            vivo.feed = cam; vivo.screen = panel;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Quaternion rot, Vector3 size, Material mat, bool noShadows)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (noShadows) SetNoShadows(go);
            return go;
        }

        static void SetNoShadows(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static TextMesh Text(string name, Transform parent, Vector3 local, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var tm = go.AddComponent<TextMesh>();
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.font = font;
            tm.fontSize = 64; tm.characterSize = 0.02f;
            tm.text = " ";
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            SetNoShadows(go);
            return tm;
        }
    }
}
