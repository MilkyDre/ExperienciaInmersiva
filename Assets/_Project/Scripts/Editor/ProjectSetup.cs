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
            // FSR 1 es espacial: no desplaza la imagen entre frames. STP (temporal) hacía temblar todos los bordes
            // aun con la cámara quieta, así que se quita de la lista. El antialiasing lo pone SMAA en la cámara (PolishBuilder).
            RemoveUpscaler(urp, STPIUpscaler.registeredId);
            SetUpscaler(urp, Fsr1Id, Fsr1Name);
            urp.supportsHDR = true;
            urp.msaaSampleCount = 1;                          // con SMAA no hace falta MSAA (y cuesta mucho en 4K)
            urp.shadowDistance = 30f;
            var lighting = new SerializedObject(urp);
            lighting.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            lighting.FindProperty("m_SoftShadowsSupported").boolValue = true;
            lighting.ApplyModifiedPropertiesWithoutUndo();   // el techo general sigue sin sombras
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
            Debug.Log("[Centro Innovación] Proyecto configurado: URP '" + urp.name + "', render scale 0,75, FSR 1, espacio de color lineal.\n" +
                      "Siguiente: Tools/Centro Innovación/1 Importar datos (layout.json).");
        }

        /// <summary>
        /// Desde Unity 6000.7 el upscaler vive en una lista de prioridad sin API pública:
        /// se deja el pedido primero (conservando el resto como respaldo) y se activa el modo Upscaling.
        /// </summary>
        // Ids de URP 17.7 (UniversalRenderPipeline.k_UpscalerId_FSR1 / k_UpscalerName_FSR1 son internos).
        const string Fsr1Id = "amd.fsr1", Fsr1Name = "FidelityFX Super Resolution 1.0";

        static void RemoveUpscaler(UniversalRenderPipelineAsset urp, string upscalerId)
        {
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_UpscalerPriority");
            if (list == null) return;
            for (int i = list.arraySize - 1; i >= 0; i--)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("upscalerId").stringValue == upscalerId)
                    list.DeleteArrayElementAtIndex(i);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetUpscaler(UniversalRenderPipelineAsset urp, string upscalerId, string upscalerName)
        {
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_UpscalerPriority");
            var mode = so.FindProperty("m_ScalingMode");
            if (list == null || mode == null)
            {
                Debug.LogWarning("ProjectSetup: esta versión de URP no tiene m_UpscalerPriority; configura el upscaler a mano en el asset de URP.");
                return;
            }

            for (int i = list.arraySize - 1; i >= 0; i--)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("upscalerId").stringValue == upscalerId)
                    list.DeleteArrayElementAtIndex(i);

            list.InsertArrayElementAtIndex(0);
            var entry = list.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("upscalerId").stringValue = upscalerId;
            entry.FindPropertyRelative("upscalerName").stringValue = upscalerName;

            mode.enumValueIndex = 1; // ScalingMode.Upscaling
            so.ApplyModifiedPropertiesWithoutUndo();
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
