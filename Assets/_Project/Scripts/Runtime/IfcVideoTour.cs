#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CentroInnovacion
{
    public class IfcVideoTour:MonoBehaviour
    {
        const string Dir="Deliverables/Centro";
        const int Fps=24, Width=1920, Height=1080, Seconds=7;
        readonly string[] descriptions={
            "Piso 1 · Melgarejo: experiencias inmersivas.\nLa galería introduce el recorrido con tres proyecciones holográficas.",
            "Astronomía: una sala para explorar el cielo,\nlas constelaciones y la observación del universo.",
            "Océano inmersivo: proyecciones, luz azul y fauna animada\npara acercarse al mundo submarino.",
            "Maqueta interactiva: una representación del territorio\ncon barcos y puntos de interés sobre la mesa.",
            "Bahía pirata: una experiencia temática de exploración\nvinculada al relato marítimo del centro.",
            "Navegación inmersiva: la cubierta y el timón\norganizan la experiencia de estar a bordo.",
            "Piso 2 · Innovación y encuentro.\nEl ágora reúne presentaciones, charlas y conversatorios.",
            "Innovación y aprendizaje: espacios de trabajo\npara compartir conocimientos y desarrollar proyectos.",
            "Videojuegos: un área dedicada al juego digital,\nla experimentación y el aprendizaje colaborativo.",
            "Laboratorio de realidad virtual: estaciones delimitadas\npara explorar experiencias con visores y sensores.",
            "Taller de fabricación: mesas y equipamiento\npara convertir las ideas en prototipos.",
            "Cowork: puestos compartidos para trabajar y colaborar.\nVisualización en desarrollo basada en el modelo IFC del edificio."
        };
        IfcVisit visit; MediaEncoder encoder;RenderTexture capture,output;Texture2D pixels;
        UniversalRenderPipelineAsset urp;float oldScale,oldCapture;bool oldBackground,oldUi;
        int chapter,frame;bool recording,finished;
        GUIStyle title,body,small;Texture2D panel;
        [MenuItem("Tools/Centro Innovación/27 Grabar video explicativo IFC")]
        static void Run()
        {
            if(!Application.isPlaying||Screen.width!=3840||Screen.height!=2160){Debug.LogError("Inicia Play a 3840x2160 antes de grabar.");return;}
            if(FindAnyObjectByType<IfcVideoTour>()==null)new GameObject("Video_explicativo_IFC").AddComponent<IfcVideoTour>();
        }
        IEnumerator Start()
        {
            visit=FindAnyObjectByType<IfcVisit>();if(visit==null){Destroy(gameObject);yield break;}
            Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/estado-video.txt","PREPARANDO");
            oldUi=visit.showInterface;oldCapture=Time.captureDeltaTime;oldBackground=Application.runInBackground;
            urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;oldScale=urp==null?1:urp.renderScale;
            visit.showInterface=false;visit.cinematicMode=true;Application.runInBackground=true;
            if(urp!=null)urp.renderScale=1;
            capture=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32);
            output=new RenderTexture(Width,Height,0,RenderTextureFormat.ARGB32);
            pixels=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
            encoder=new MediaEncoder(Path.GetFullPath(Dir+"/Centro_recorrido_explicativo.mp4"),new VideoTrackAttributes{frameRate=new MediaRational(Fps),width=Width,height=Height,includeAlpha=false});
            Time.captureDeltaTime=1f/Fps;
            try{
                for(chapter=0;chapter<visit.destinations.Length;chapter++)
                {
                    visit.Go(chapter);yield return null;yield return null;
                    var rotation=visit.view.transform.localRotation;recording=true;
                    for(frame=0;frame<Seconds*Fps;frame++)
                    {
                        float t=frame/(float)(Seconds*Fps-1);
                        visit.view.transform.localRotation=rotation*Quaternion.Euler(0,Mathf.Lerp(-2.5f,2.5f,Mathf.SmoothStep(0,1,t)),0);
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshotIntoRenderTexture(capture);Graphics.Blit(capture,output);
                        var previous=RenderTexture.active;RenderTexture.active=output;
                        pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);pixels.Apply(false);RenderTexture.active=previous;
                        if(!encoder.AddFrame(pixels))throw new System.InvalidOperationException("El codificador rechazó un fotograma.");
                        if(frame==Seconds*Fps/2)File.WriteAllBytes(Dir+"/vista_"+chapter.ToString("00")+".jpg",pixels.EncodeToJPG(85));
                    }
                    File.WriteAllText(Dir+"/estado-video.txt","GRABANDO "+(chapter+1)+" / "+visit.destinations.Length);
                }
                finished=true;
            }
            finally{Cleanup();}
            File.WriteAllText(Dir+"/estado-video.txt","COMPLETADO · 1920x1080 · 24 FPS · "+(visit.destinations.Length*Seconds)+" segundos · rótulos en español · sin narración");
            File.WriteAllText(Dir+"/guion.txt",string.Join("\n\n",descriptions));
            visit.Go(0);Destroy(gameObject);
        }
        void OnGUI()
        {
            if(!recording||chapter>=descriptions.Length)return;
            if(title==null){
                title=new GUIStyle(GUI.skin.label){fontSize=40,fontStyle=FontStyle.Bold};title.normal.textColor=Color.white;
                body=new GUIStyle(GUI.skin.label){fontSize=28,wordWrap=true};body.normal.textColor=new Color(.86f,.91f,.95f);
                small=new GUIStyle(GUI.skin.label){fontSize=20};small.normal.textColor=new Color(.55f,.84f,.9f);
                panel=new Texture2D(1,1);panel.SetPixel(0,0,new Color(.015f,.035f,.055f,.91f));panel.Apply();
            }
            GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1920f,Screen.height/1080f,1));
            GUI.DrawTexture(new Rect(0,846,1920,234),panel);
            GUI.Label(new Rect(58,858,1700,35),"CENTRO DE INNOVACIÓN  /  PISO "+visit.destinations[chapter].floor+"  /  "+(chapter+1).ToString("00")+"—12",small);
            GUI.Label(new Rect(58,895,1780,60),visit.destinations[chapter].label,title);
            GUI.Label(new Rect(58,959,1780,105),descriptions[chapter],body);
            GUI.Label(new Rect(58,28,1400,35),"RECORRIDO VIRTUAL · ESCENA EN DESARROLLO",small);
        }
        void Cleanup()
        {
            recording=false;encoder?.Dispose();encoder=null;
            if(visit!=null){visit.cinematicMode=false;visit.showInterface=oldUi;}
            Time.captureDeltaTime=oldCapture;Application.runInBackground=oldBackground;if(urp!=null)urp.renderScale=oldScale;
            if(capture!=null){capture.Release();Destroy(capture);capture=null;}if(output!=null){output.Release();Destroy(output);output=null;}
            if(pixels!=null){Destroy(pixels);pixels=null;}if(panel!=null){Destroy(panel);panel=null;}
        }
        void OnDestroy(){if(encoder!=null){Cleanup();if(!finished)File.WriteAllText(Dir+"/estado-video.txt","INTERRUMPIDO");}}
    }
}
#endif
