using System.IO;
using UnityEditor;

namespace CentroInnovacion.Editor
{
    public static class ProjectPaths
    {
        public const string Root = "Assets/_Project";
        public const string LayoutJson = Root + "/Data/layout.json";
        public const string RoomsDir = Root + "/Data/Rooms";
        public const string DoorsDir = Root + "/Data/Doors";
        public const string RouteAsset = Root + "/Data/Route.asset";
        public const string UrpDir = Root + "/Data/URP";
        public const string Scenes = Root + "/Scenes";
        public const string GreyboxScene = Scenes + "/Greybox.unity";
        public const string Materials = Root + "/Art/Materials";

        /// <summary>Crea la carpeta (y las que falten arriba) en el AssetDatabase.</summary>
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
