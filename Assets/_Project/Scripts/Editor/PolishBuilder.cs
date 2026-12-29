using System.IO;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CentroInnovacion.Editor
{
    /// <summary>Hito 7: post-proceso suave (ACES + bloom discreto), sonido ambiente, modo calma y compilación del kiosco de Windows.</summary>
    public static class PolishBuilder
    {
        const string ProfilePath = ProjectPaths.Root + "/Data/URP/Centro_PostFx.asset";
        const string BuildDir = "Builds/CentroInnovacion";

        [MenuItem("Tools/Centro Innovación/12 Regenerar pulido: post-proceso, sonido y modo calma (escena abierta)")]
        public static void BuildInOpenScene()
        {
            var polish = Build();
            var tour = Object.FindAnyObjectByType<TourController>();
            if (tour != null) { tour.polish = polish; EditorUtility.SetDirty(tour); }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        public static PolishManager Build()
        {
            foreach (var i in PolishLimits.Validate()) Debug.LogError("[Pulido " + i.Code + "] " + i.Message);
            var old = GameObject.Find("Pulido"); if (old != null) Object.DestroyImmediate(old);
            var oldVol = GameObject.Find("PostProceso"); if (oldVol != null) Object.DestroyImmediate(oldVol);

            var volGo = new GameObject("PostProceso");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 0; vol.weight = 1f;
            vol.sharedProfile = Profile();

            var go = new GameObject("Pulido");
            var polish = go.AddComponent<PolishManager>();
            polish.postFx = vol;
            var audioGo = new GameObject("AmbienteSonoro"); audioGo.transform.SetParent(go.transform, false);
            polish.audioBeds = audioGo.AddComponent<AmbientAudio>();
            go.AddComponent<PerfProbe>();

            var cam = Camera.main;
            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                // SMAA: antialiasing de un solo frame (sin el temblor de TAA/STP), barato frente a MSAA en 4K.
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            Debug.Log("[Centro Innovación] Pulido listo: ACES + bloom suave, ambiente sonoro por sala, modo calma. F3 muestra fps en Play.");
            return polish;
        }

        static VolumeProfile Profile()
        {
            ProjectPaths.EnsureFolder(ProjectPaths.UrpDir);
            // Se reutiliza el asset (borrarlo dejaba al volumen de la escena apuntando a efectos destruidos) y cada efecto
            // se guarda como sub-asset: sin AddObjectToAsset el perfil quedaba con components = {fileID: 0} y el
            // ejecutable no tenía tonemapping, bloom ni el oscurecimiento del modo calma.
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, ProfilePath); }
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ProfilePath))
                if (sub is VolumeComponent) Object.DestroyImmediate(sub, true);
            p.components.Clear();

            var tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(PolishLimits.BloomIntensity);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(false);

            var color = p.Add<ColorAdjustments>(true);
            color.postExposure.Override(0f);

            foreach (var c in p.components)
            {
                c.name = c.GetType().Name;
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, p);
            }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        [MenuItem("Tools/Centro Innovación/13 Compilar kiosco (Windows 4K)")]
        public static void BuildKiosk() { Compile(); }

        /// <summary>Para tools/kiosk/compilar_ejecutable.bat (Unity -batchmode): hornea la luz si falta, compila y sale con 0 o 1.</summary>
        public static void BuildFromCommandLine()
        {
            bool ok = false;
            try
            {
                if (File.Exists(CentroTourBuilder.PlanosScenePath))
                {
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(CentroTourBuilder.PlanosScenePath);
                    if (LightmapSettings.lightmaps.Length == 0) MobiliarioModernoBuilder.BakeNow();
                }
                ok = Compile();
            }
            catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Compile()
        {
            // El kiosco muestra la distribución de los planos; si esa escena no existe, el centro anterior o el primer recorrido.
            string scene = File.Exists(CentroTourBuilder.PlanosScenePath) ? CentroTourBuilder.PlanosScenePath : File.Exists(CentroTourBuilder.ScenePath) ? CentroTourBuilder.ScenePath : TourSceneBuilder.TourScene;
            if (!File.Exists(scene))
            {
                Debug.LogError("[Centro Innovación] Falta " + TourSceneBuilder.TourScene + ". Ejecuta primero '4 Generar escena del recorrido (Tour)'.");
                return false;
            }
            PlayerSettings.companyName = "Municipalidad de Coquimbo";
            PlayerSettings.productName = "Centro de Innovación";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 3840;
            PlayerSettings.defaultScreenHeight = 2160;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.forceSingleInstance = true;      // si el kiosco se vuelve a lanzar, no abre una segunda copia
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            Directory.CreateDirectory(BuildDir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = BuildDir + "/CentroInnovacion.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log("<color=#3c3>[Centro Innovación] KIOSCO COMPILADO</color> en " + BuildDir + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB). Ver docs/HITO7.md para instalarlo en el mini PC.");
            else
                Debug.LogError("[Centro Innovación] La compilación falló: " + report.summary.result + " (" + report.summary.totalErrors + " errores). Revisa la Consola.");
            return report.summary.result == BuildResult.Succeeded;
        }
    }
}
