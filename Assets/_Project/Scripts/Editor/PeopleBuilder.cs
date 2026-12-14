using System.IO;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CentroInnovacion.Editor
{
    /// <summary>Crea el objeto "Personas" (grupos de niños con guía). El calendario se valida con las reglas PE01-PE07 antes de construir.</summary>
    public static class PeopleBuilder
    {
        [MenuItem("Tools/Centro Innovación/10 Regenerar personas (escena abierta)")]
        public static void BuildInOpenScene()
        {
            var dto = GreyboxBuilder.LoadValidated();
            if (dto == null) return;
            var mgr = Build(dto);
            var tour = Object.FindAnyObjectByType<TourController>();
            if (tour != null && mgr != null) { tour.people = mgr; EditorUtility.SetDirty(tour); }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        public static PeopleManager Build(LayoutDto dto)
        {
            if (!ValidateAll(dto)) { Debug.LogError("[Centro Innovación] El plan de personas tiene errores; no se construye."); return null; }
            var old = GameObject.Find("Personas"); if (old != null) Object.DestroyImmediate(old);
            ProjectPaths.EnsureFolder(ProjectPaths.Materials);
            var go = new GameObject("Personas");
            var mgr = go.AddComponent<PeopleManager>();
            mgr.propsJson = AssetDatabase.LoadAssetAtPath<TextAsset>(PropsBuilder.PropsJson);
            mgr.baseMaterial = BarcoBuilder.LitMat("Persona_Base", Color.white, 0.2f, 0f);
            Debug.Log("[Centro Innovación] Personas listas: " + mgr.groups + " grupos de niños con guía.");
            return mgr;
        }

        [MenuItem("Tools/Centro Innovación/11 Validar personas")]
        public static void Validate()
        {
            var dto = LayoutImporter.LoadJson();
            if (dto != null && ValidateAll(dto)) Debug.Log("<color=#3c3>[Centro Innovación] PERSONAS VÁLIDAS</color>: grupos completos, variados y sin atravesar muros ni utilería.");
        }

        static bool ValidateAll(LayoutDto dto)
        {
            var file = PropsBuilder.LoadValidated(dto);
            if (file == null) return false;
            var path = TourPlanner.Build(dto);
            var plan = PeoplePlanner.Plan(dto, path, file);
            bool ok = true;
            foreach (var i in PeopleValidator.Validate(dto, path, file, plan))
                if (i.Severity == Severity.Error) { Debug.LogError("[Personas " + i.Code + "] " + i.Message); ok = false; }
            return ok;
        }
    }
}
