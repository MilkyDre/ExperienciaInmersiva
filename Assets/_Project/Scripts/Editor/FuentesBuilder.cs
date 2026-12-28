using System.Text;
using CentroInnovacion.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;
using AtlasPopulationMode = UnityEngine.TextCore.Text.AtlasPopulationMode;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Fuentes estables para el kiosco:
    /// - Resources/Texto3D.mat: material de los TextMesh que respeta la profundidad (shader CentroInnovacion/Texto3D).
    /// - Resources/FuenteUI.asset (+ _Bold): atlas SDF propio de la interfaz, en Roboto, con todos los caracteres del recorrido.
    ///   La UI ya no comparte el atlas dinámico de LegacyRuntime con las pantallas, que se rehacía y le borraba letras.
    /// </summary>
    public static class FuentesBuilder
    {
        public const string ResourcesDir = ProjectPaths.Root + "/Resources";
        public const string MaterialPath = ResourcesDir + "/" + Texto3D.MaterialResource + ".mat";
        public const string FuenteUIPath = ResourcesDir + "/" + TourUI.FuenteUIResource + ".asset";

        [MenuItem("Tools/Centro Innovación/21 Preparar fuentes (UI y textos 3D)")]
        public static void Run()
        {
            EnsureMaterial();
            BuildFuenteUI();
            AssetDatabase.SaveAssets();
        }

        public static Material EnsureMaterial()
        {
            var sh = Shader.Find("CentroInnovacion/Texto3D");
            if (sh == null) { Debug.LogError("[Centro Innovación] Falta el shader CentroInnovacion/Texto3D."); return null; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                ProjectPaths.EnsureFolder(ResourcesDir);
                m = new Material(sh) { name = Texto3D.MaterialResource };
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.shader = sh;
            m.mainTexture = null;   // el atlas dinámico lo asigna Texto3D en tiempo de ejecución
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>ASCII imprimible, Latin-1 (tildes, ñ, ¿, ¡, °, ·) y la tipografía que usan los textos.</summary>
        public static string Caracteres()
        {
            var sb = new StringBuilder();
            for (int c = 32; c <= 126; c++) sb.Append((char)c);
            for (int c = 0xA0; c <= 0xFF; c++) sb.Append((char)c);
            sb.Append("–—‘’“”•…€−≈≤≥");
            return sb.ToString();
        }

        public const string FontsDir = ProjectPaths.Root + "/Fonts";
        public const string FuenteUIBoldPath = ResourcesDir + "/" + TourUI.FuenteUIResource + "_Bold.asset";

        /// <summary>
        /// Roboto (Apache 2.0, Fonts/CREDITOS.md) como atlas SDF dinámico propio de la UI, con su negrita real.
        /// Dinámico porque el generador de texto avanzado de UI Toolkit no acepta atlas estáticos;
        /// igual se precargan todos los caracteres del recorrido para que no tenga que crecer en el kiosco.
        /// </summary>
        public static FontAsset BuildFuenteUI()
        {
            var bold = Crear(FontsDir + "/Roboto-Bold.ttf", TourUI.FuenteUIResource + "_Bold", FuenteUIBoldPath);
            var fa = Crear(FontsDir + "/Roboto-Regular.ttf", TourUI.FuenteUIResource, FuenteUIPath);
            if (fa == null || bold == null) return null;
            var weights = fa.fontWeightTable;
            weights[7].regularTypeface = bold;   // 700 = negrita (-unity-font-style: bold); la tabla es el arreglo del asset
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Centro Innovación] FuenteUI (Roboto): {fa.characterTable.Count} caracteres, negrita {bold.characterTable.Count}.");
            return fa;
        }

        static FontAsset Crear(string fontPath, string name, string assetPath)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null) { Debug.LogError("[Centro Innovación] Falta la fuente " + fontPath); return null; }
            var fa = FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (fa == null) { Debug.LogError("[Centro Innovación] No se pudo crear el atlas desde " + fontPath); return null; }
            fa.name = name;
            ProjectPaths.EnsureFolder(ResourcesDir);
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(fa, assetPath);
            if (!fa.TryAddCharacters(Caracteres(), out string missing) && !string.IsNullOrEmpty(missing))
                Debug.LogWarning($"[Centro Innovación] {name} no tiene: " + Escape(missing));
            foreach (var t in fa.atlasTextures) { if (t != null && !AssetDatabase.Contains(t)) { t.name = name + " Atlas"; AssetDatabase.AddObjectToAsset(t, fa); } }
            if (fa.material != null && !AssetDatabase.Contains(fa.material)) { fa.material.name = name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        static string Escape(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append($"U+{(int)c:X4} ");
            return sb.ToString();
        }
    }
}
