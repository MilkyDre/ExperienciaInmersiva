#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CentroInnovacion
{
    public class IfcPlayReview:MonoBehaviour
    {
        const string Dir="Logs/IFC/Play4K";
        [MenuItem("Tools/Centro Innovación/24 Revisar IFC en Play 4K")]
        static void Run()
        {
            if(!Application.isPlaying||Screen.width!=3840||Screen.height!=2160){Debug.LogError("Inicia Play a 3840x2160 para revisar el IFC.");return;}
            if(FindAnyObjectByType<IfcVisit>()==null)return;
            if(FindAnyObjectByType<IfcPlayReview>()==null)new GameObject("Revision_IFC_4K").AddComponent<IfcPlayReview>();
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir+"/estado.txt","EN CURSO");
            var visit=FindAnyObjectByType<IfcVisit>();
            var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float scale=urp==null?1:urp.renderScale;
            bool background=Application.runInBackground;Application.runInBackground=true;
            if(urp!=null)urp.renderScale=1;
            File.WriteAllText(Dir+"/equipo.txt",SystemInfo.graphicsDeviceName+"\nUnity "+Application.unityVersion+"\n3840x2160 renderScale=1\n");
            var rows=new List<string>{"destino,piso,fps,ms_p95,camera_x,camera_y,camera_z,caida_m"};
            try{
                visit.showInterface=false;
                for(int i=0;i<visit.destinations.Length;i++)
                {
                    visit.Go(i);yield return new WaitForSecondsRealtime(3);
                    var times=new List<float>();float end=Time.realtimeSinceStartup+5;
                    while(Time.realtimeSinceStartup<end){times.Add(Time.unscaledDeltaTime);yield return null;}
                    var at=visit.view.transform.position;var d=visit.destinations[i];
                    times.Sort();float p95=times[Mathf.Min(times.Count-1,(int)(times.Count*.95f))]*1000;
                    rows.Add(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2:F2},{3:F2},{4:F3},{5:F3},{6:F3},{7:F3}",d.label,d.floor,1/times.Average(),p95,at.x,at.y,at.z,d.position.y-at.y));
                    yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Dir+"/"+i.ToString("00")+".png");yield return null;
                    File.WriteAllLines(Dir+"/mediciones.csv",rows);
                }
                File.WriteAllText(Dir+"/completado.txt","12 destinos revisados en Play. Consultar capturas y mediciones; no implica validación arquitectónica.");
                File.WriteAllText(Dir+"/estado.txt","COMPLETADO");
            }
            finally{visit.showInterface=true;if(urp!=null)urp.renderScale=scale;Application.runInBackground=background;}
            visit.Go(0);Destroy(gameObject);
        }
    }
}
#endif
