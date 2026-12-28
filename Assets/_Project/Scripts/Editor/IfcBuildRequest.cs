using System;
using System.IO;
using UnityEditor;

namespace CentroInnovacion.Editor
{
    [InitializeOnLoad]
    public static class IfcBuildRequest
    {
        static IfcBuildRequest(){EditorApplication.delayCall+=Check;}
        static void Check()
        {
            const string request="Temp/IFC/build.request";
            if(!File.Exists(request))return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Check;return;}
            File.Delete(request);
            try{IfcCentreBuilder.Build();File.WriteAllText("Temp/IFC/build-result.txt","OK");}
            catch(Exception e){File.WriteAllText("Temp/IFC/build-result.txt",e.ToString());UnityEngine.Debug.LogException(e);}
        }
    }
}
