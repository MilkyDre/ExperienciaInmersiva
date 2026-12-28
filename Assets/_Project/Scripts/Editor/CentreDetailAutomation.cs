using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CentroInnovacion.Editor
{
    // Explicit, file-triggered local validation for the current scene, including when the editor is minimized.
    [InitializeOnLoad]
    public static class CentreDetailAutomation
    {
        const string Request="Logs/CentreDetail/aplicar-y-revisar.request";
        const string Pending="Logs/CentreDetail/revisar.pending";
        static double next;
        static CentreDetailAutomation(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(EditorApplication.timeSinceStartup<next||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            next=EditorApplication.timeSinceStartup+2;
            try
            {
                if(File.Exists(Request)&&!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    File.Delete(Request);
                    var scene=SceneManager.GetActiveScene();
                    if(scene.name!="Centro_Tour"||scene.isDirty)throw new InvalidOperationException("Se requiere Centro_Tour guardado, sin cambios pendientes.");
                    CentreDetailPass.Apply();
                    File.WriteAllText(Pending,"Esperando Play");
                    EditorApplication.EnterPlaymode();
                }
                if(File.Exists(Pending)&&EditorApplication.isPlaying)
                {
                    var tour=UnityEngine.Object.FindAnyObjectByType<TourController>();
                    if(tour==null||tour.Flow==null)return;
                    File.Delete(Pending);
                    if(Screen.width!=3840||Screen.height!=2160)throw new InvalidOperationException("Game no está en 3840x2160.");
                    EditorApplication.ExecuteMenuItem("Tools/Centro Innovación/21 Revisar salas en Play (4K)");
                }
            }
            catch(Exception e){File.WriteAllText("Logs/CentreDetail/error.txt",e.ToString());Debug.LogException(e);}
        }
    }
}
