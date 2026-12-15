using System.Collections.Generic;
using System.IO;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEngine;

namespace CentroInnovacion.Editor
{
    /// <summary>layout.json (fuente de verdad) -> assets RoomData / DoorData / RouteData. Es idempotente.</summary>
    public static class LayoutImporter
    {
        [MenuItem("Tools/Centro Innovación/1 Importar datos (layout.json)")]
        public static void Import()
        {
            var dto = LoadJson();
            if (dto == null) return;

            ProjectPaths.EnsureFolder(ProjectPaths.RoomsDir);
            ProjectPaths.EnsureFolder(ProjectPaths.DoorsDir);

            var route = LoadOrCreate<RouteData>(ProjectPaths.RouteAsset);
            route.notes = dto.notes;
            route.shell = dto.shell;
            route.route = new List<int>(dto.route);
            route.pillars = new List<PointDto>(dto.pillars);
            route.pillarSize = dto.pillarSize;
            route.pillarSource = dto.pillarSource;
            route.windows = new List<WindowDto>(dto.windows);
            route.rooms = new List<RoomData>();
            route.doors = new List<DoorData>();

            var keep = new HashSet<string>();
            foreach (var r in dto.rooms)
            {
                string path = ProjectPaths.RoomsDir + "/Sala_" + r.id.ToString("000") + ".asset";
                var so = LoadOrCreate<RoomData>(path);
                so.data = r;
                EditorUtility.SetDirty(so);
                route.rooms.Add(so);
                keep.Add(path);
            }
            foreach (var p in dto.doors)
            {
                string path = ProjectPaths.DoorsDir + "/Puerta_" + p.id + ".asset";
                var so = LoadOrCreate<DoorData>(path);
                so.data = p;
                EditorUtility.SetDirty(so);
                route.doors.Add(so);
                keep.Add(path);
            }
            DeleteStale(ProjectPaths.RoomsDir, keep);
            DeleteStale(ProjectPaths.DoorsDir, keep);

            EditorUtility.SetDirty(route);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Centro Innovación] Importados " + dto.rooms.Count + " salas y " + dto.doors.Count + " puertas.");
            RouteValidator.ValidateAsset();
        }

        public static LayoutDto LoadJson()
        {
            if (!File.Exists(ProjectPaths.LayoutJson))
            {
                Debug.LogError("[Centro Innovación] No existe " + ProjectPaths.LayoutJson);
                return null;
            }
            return JsonUtility.FromJson<LayoutDto>(File.ReadAllText(ProjectPaths.LayoutJson));
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(a, path);
            }
            return a;
        }

        static void DeleteStale(string dir, HashSet<string> keep)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.Contains(path)) AssetDatabase.DeleteAsset(path);
            }
        }
    }
}
