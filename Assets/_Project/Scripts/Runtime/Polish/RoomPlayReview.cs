#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace CentroInnovacion
{
    /// <summary>Auditoría manual desde Tools: usa Play real, la navegación normal y capturas a resolución de Game.</summary>
    public class RoomPlayReview : MonoBehaviour
    {
        const string DirectoryPath = "Temp/RoomReview4K";
        readonly List<string> rows = new List<string>();
        TourController tour;
        bool background;
        UIDocument document;
        StyleFloat originalOpacity;
        bool opacityChanged;

        [MenuItem("Tools/Centro Innovación/21 Revisar salas en Play (4K)")]
        static void Run()
        {
            if (!Application.isPlaying || Screen.width != 3840 || Screen.height != 2160)
            {
                Debug.LogError("[Revision4K] Inicia Play con Game en 4K UHD (3840x2160).");
                return;
            }
            if (FindAnyObjectByType<RoomPlayReview>() != null) return;
            new GameObject("Revision4K_temporal").AddComponent<RoomPlayReview>();
        }

        IEnumerator Start()
        {
            background = Application.runInBackground;
            Application.runInBackground = true;
            tour = FindAnyObjectByType<TourController>();
            if (tour == null || tour.Flow == null) { Destroy(gameObject); yield break; }
            Directory.CreateDirectory(DirectoryPath);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            File.WriteAllText(DirectoryPath + "/equipo.txt",
                DateTime.Now.ToString("s") + "\nUnity " + Application.unityVersion + "\n" + SystemInfo.operatingSystem +
                "\nCPU " + SystemInfo.processorType + "\nGPU " + SystemInfo.graphicsDeviceName +
                "\nAPI " + SystemInfo.graphicsDeviceType + "\nRAM MB " + SystemInfo.systemMemorySize +
                "\nGame " + Screen.width + "x" + Screen.height + "\nRender scale " + (urp != null ? urp.renderScale : 1f) +
                "\nEditor Play; 4 segundos de estabilizacion + 15 segundos de muestra por sala; UI y animacion activas.\n");
            rows.Add("sala,ancho,alto,frames,segundos,fps_promedio,fps_1pct,ms_p95,ms_max");
            tour.Flow.StartFree();
            while (tour.Flow.Fading || tour.Flow.Mode != TourMode.Free) yield return null;
            // Puntos de interés reales, vistos desde las paradas del recorrido.
            int[] rooms = { 0, 1, 3, 4, 11, 12, 13, 14 };
            Vector3[] targets = {
                new Vector3(4.2f,1.1f,-7.9f), new Vector3(12.5f,1.2f,-8.5f),
                new Vector3(28.4f,1.0f,-8.47f), new Vector3(36.2f,1.55f,-4.5f),
                new Vector3(27.6f,1.0f,-9.8f), new Vector3(35.3f,1.15f,-13f),
                new Vector3(39.15f,0.7f,-2.65f), new Vector3(46.6f,1.1f,-6.7f)
            };
            for (int i = 0; i < rooms.Length; i++)
            {
                int stop = tour.Path.stops.FindIndex(s => s.roomId == rooms[i]);
                tour.Flow.TeleportFree(stop);
                while (tour.Flow.Fading) yield return null;
                Vector3 delta = targets[i] - tour.rig.cam.transform.position;
                // Solo la herramienta de editor accede a la orientación privada; conserva el controlador normal.
                typeof(FreeExploreController).GetField("yaw", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(tour.free, Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
                typeof(FreeExploreController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(tour.free, -Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg);
                float warm = 0f;
                while (warm < 4f) { tour.Flow.UserActivity(); yield return null; warm += Time.unscaledDeltaTime; }
                var samples = new List<float>();
                float elapsed = 0f;
                while (elapsed < 15f)
                {
                    tour.Flow.UserActivity();
                    yield return null;
                    samples.Add(Time.unscaledDeltaTime);
                    elapsed += Time.unscaledDeltaTime;
                }
                samples.Sort();
                int n = Mathf.Max(1, samples.Count / 100);
                float tail = samples.Skip(samples.Count - n).Sum();
                rows.Add(string.Join(",", new[] { (float)rooms[i], Screen.width, Screen.height, samples.Count, elapsed,
                    samples.Count / elapsed, n / tail, samples[Mathf.Min(samples.Count-1,(int)(samples.Count*0.95f))]*1000f,
                    samples[samples.Count-1]*1000f }.Select(v => v.ToString("0.00", CultureInfo.InvariantCulture))));
                File.WriteAllLines(DirectoryPath + "/mediciones.csv", rows);
                Debug.Log("[Revision4K] Sala " + rooms[i] + ": " + (samples.Count / elapsed).ToString("0.0") + " fps; 1% " + (n/tail).ToString("0.0"));
                document = FindAnyObjectByType<UIDocument>();
                if (document != null) { originalOpacity = document.rootVisualElement.style.opacity; document.rootVisualElement.style.opacity = 0f; opacityChanged = true; }
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(DirectoryPath + "/sala-" + rooms[i] + ".png");
                yield return null;
                yield return new WaitForEndOfFrame();
                RestoreOpacity();
            }
            File.WriteAllText(DirectoryPath + "/completado.txt", DateTime.Now.ToString("s"));
            Debug.Log("[Revision4K] TERMINADO: " + Path.GetFullPath(DirectoryPath));
            Destroy(gameObject);
        }

        void RestoreOpacity()
        {
            if (opacityChanged && document != null) document.rootVisualElement.style.opacity = originalOpacity;
            opacityChanged = false;
        }

        void OnDestroy() { RestoreOpacity(); Application.runInBackground = background; }
    }
}
#endif
