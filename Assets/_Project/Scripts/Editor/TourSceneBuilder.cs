using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CentroInnovacion.Editor
{
    /// <summary>Genera Scenes/Tour.unity: greybox + cámara guiada (Cinemachine) + interfaz + modo kiosco.</summary>
    public static class TourSceneBuilder
    {
        public const string TourScene = ProjectPaths.Scenes + "/Tour.unity";
        const string RoomInfoJson = ProjectPaths.Root + "/Data/room_info.json";

        [MenuItem("Tools/Centro Innovación/4 Generar escena del recorrido (Tour)")]
        public static void Build()
        {
            var dto = GreyboxBuilder.LoadValidated();
            if (dto == null) return;

            var layoutAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(ProjectPaths.LayoutJson);
            var infoAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(RoomInfoJson);
            if (layoutAsset == null || infoAsset == null)
            {
                Debug.LogError("[Centro Innovación] Faltan layout.json o room_info.json en Assets/_Project/Data.");
                return;
            }

            // Antes de construir, comprobar la trayectoria y las fichas con las mismas reglas que las pruebas.
            var path = TourPlanner.Build(dto);
            var info = JsonUtility.FromJson<RoomInfoFile>(infoAsset.text);
            var issues = TourValidator.Validate(dto, path, info);
            bool ok = RouteValidator.Report(issues);
            if (!ok) { Debug.LogError("[Centro Innovación] El recorrido tiene errores; no se genera la escena."); return; }

            ProjectPaths.EnsureFolder(ProjectPaths.Scenes);
            FuentesBuilder.EnsureMaterial();   // los TextMesh de greybox, pantallas y coworking usan Resources/Texto3D.mat
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GreyboxBuilder.Populate(dto, false);
            // Ambiente plano y oscuro: las salas oscuras no deben recibir luz del cielo. (Hito 7: luz horneada con APV.)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.20f);
            var barco = BarcoBuilder.Build(dto);
            PropsBuilder.Build(dto);
            AcabadosBuilder.Build(dto);      // texturas a escala real, zócalos, cielo raso y líneas de luz
            PantallasBuilder.Build(dto);     // pantallas de pared con cartelería digital y el conversatorio de la plaza
            CoworkingBuilder.Build(dto);     // coworking del 3er nivel, visto desde el ágora por el patio de luz
            var interactions = ImmersiveBuilder.Build(dto);
            ReferenceRoomsBuilder.Build(dto);
            var people = PeopleBuilder.Build(dto);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x1A, 0x22, 0x28, 255);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();

            var rigGo = new GameObject("TourRig");
            var rig = rigGo.AddComponent<TourCameraRig>();
            rig.cam = cam;

            var freeGo = new GameObject("FreeExplore");
            var free = freeGo.AddComponent<FreeExploreController>();

            var inputGo = new GameObject("TouchInputRouter");
            var router = inputGo.AddComponent<TouchInputRouter>();

            var uiGo = new GameObject("TourUI");
            var ui = uiGo.AddComponent<TourUI>();

            var tourGo = new GameObject("TourController");
            var tour = tourGo.AddComponent<TourController>();
            tour.layoutJson = layoutAsset; tour.roomInfoJson = infoAsset; tour.rig = rig; tour.ui = ui; tour.free = free; tour.input = router; tour.barco = barco; tour.interactions = interactions; tour.people = people;

            tour.polish = PolishBuilder.Build();   // después de crear la cámara: activa el post-proceso en ella

            var kioskGo = new GameObject("KioskManager");
            kioskGo.AddComponent<KioskManager>().tour = tour;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, TourScene);

            // Que la escena del recorrido sea la primera del build.
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == TourScene);
            list.Insert(0, new EditorBuildSettingsScene(TourScene, true));
            EditorBuildSettings.scenes = list.ToArray();

            Debug.Log("[Centro Innovación] Escena del recorrido generada en " + TourScene + ". Pulsa Play: arranca en modo atracción; \"Explorar libremente\" activa el NavMesh y el minimapa.");
        }

        [MenuItem("Tools/Centro Innovación/5 Validar recorrido y fichas")]
        public static void Validate()
        {
            var dto = LayoutImporter.LoadJson();
            var infoAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(RoomInfoJson);
            if (dto == null || infoAsset == null) { Debug.LogError("[Centro Innovación] Faltan layout.json o room_info.json."); return; }
            var path = TourPlanner.Build(dto);
            Debug.Log("[Centro Innovación] Trayectoria: " + path.xs.Length + " puntos, " + path.Length.ToString("0.0") + " m, " + path.stops.Count + " paradas.");
            RouteValidator.Report(TourValidator.Validate(dto, path, JsonUtility.FromJson<RoomInfoFile>(infoAsset.text)));
            foreach (var i in BarcoValidator.Validate(dto, BarcoPlanner.Plan(dto)))
                if (i.Severity == Severity.Error) Debug.LogError("[Barco " + i.Code + "] " + i.Message); else Debug.Log("[Barco " + i.Code + "] " + i.Message);
        }
    }
}
