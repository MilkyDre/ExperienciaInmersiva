using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CentroInnovacion.Editor
{
    /// <summary>
    /// Deja el proyecto listo para 4K a 60 fps: URP, espacio de color lineal, render scale 0,75 con STP.
    /// Si el proyecto ya tiene un asset de URP (plantilla "Universal 3D"), lo reutiliza.
    /// </summary>
    public static class ProjectSetup
    {
        [MenuItem("Tools/Centro Innovación/0 Configurar proyecto (URP 4K)")]
        public static void Setup()
        {
            foreach (var dir in new[] { "Data", "Scenes", "Scripts", "Shaders", "Prefabs", "Art", "Audio", "Art/Materials" })
                ProjectPaths.EnsureFolder(ProjectPaths.Root + "/" + dir);

            PlayerSettings.colorSpace = ColorSpace.Linear;

            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) urp = CreateUrpAsset();

            urp.renderScale = 0.75f;                          // 4K -> 2880 x 1620 internos
            urp.upscalingFilter = UpscalingFilterSelection.STP; // si FSR da mejor imagen, cambiar a FSR
            urp.supportsHDR = true;
            urp.msaaSampleCount = 1;                          // STP/TAA no se combinan con MSAA
            urp.shadowDistance = 30f;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[Centro Innovación] Proyecto configurado: URP '" + urp.name + "', render scale 0,75, STP, espacio de color lineal.\n" +
                      "Siguiente: Tools/Centro Innovación/1 Importar datos (layout.json).");
        }

        static UniversalRenderPipelineAsset CreateUrpAsset()
        {
            ProjectPaths.EnsureFolder(ProjectPaths.UrpDir);
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, ProjectPaths.UrpDir + "/URP_Renderer.asset");
            var asset = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(asset, ProjectPaths.UrpDir + "/URP_Asset.asset");
            return asset;
        }
    }
}
