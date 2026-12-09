using System.Collections.Generic;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEngine;

namespace CentroInnovacion.Editor
{
    /// <summary>Valida que las salas formen una ruta única Aldunate -> Melgarejo (reglas en Core/LayoutValidator).</summary>
    public static class RouteValidator
    {
        [MenuItem("Tools/Centro Innovación/3 Validar ruta (assets)")]
        public static void ValidateAsset()
        {
            var route = AssetDatabase.LoadAssetAtPath<RouteData>(ProjectPaths.RouteAsset);
            if (route == null)
            {
                Debug.LogError("[Centro Innovación] Falta " + ProjectPaths.RouteAsset + ". Ejecuta primero '1 Importar datos'.");
                return;
            }
            Report(LayoutValidator.Validate(route.ToLayoutDto()));
        }

        [MenuItem("Tools/Centro Innovación/3b Validar ruta (layout.json)")]
        public static void ValidateJson()
        {
            var dto = LayoutImporter.LoadJson();
            if (dto != null) Report(LayoutValidator.Validate(dto));
        }

        public static bool Report(List<ValidationIssue> issues)
        {
            int errors = 0, warnings = 0;
            foreach (var i in issues)
            {
                string msg = "[Ruta " + i.Code + "] " + i.Message;
                if (i.Severity == Severity.Error) { Debug.LogError(msg); errors++; }
                else if (i.Severity == Severity.Warning) { Debug.LogWarning(msg); warnings++; }
                else Debug.Log(msg);
            }
            if (errors == 0)
                Debug.Log("<color=#3c3>[Centro Innovación] RUTA VÁLIDA</color>: una sola ruta Aldunate -> Melgarejo, sin atajos ni callejones. Advertencias: " + warnings);
            else
                Debug.LogError("[Centro Innovación] RUTA CON " + errors + " ERROR(ES).");
            return errors == 0;
        }
    }
}
