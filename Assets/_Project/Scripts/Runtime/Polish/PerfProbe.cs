using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CentroInnovacion
{
    /// <summary>
    /// Prueba de rendimiento a 4K: F3 muestra fps, tiempo de cuadro y resolución; cada 30 s deja una línea en el log
    /// (promedio, peor 1 % y mínimo). Útil para la prueba de 2 horas en el mini PC del kiosco. No hace nada si no se activa.
    /// </summary>
    public class PerfProbe : MonoBehaviour
    {
        public bool logToConsole = true;
        public float reportEvery = 30f;

        bool visible;
        readonly float[] frames = new float[4096];
        int count;
        float since, avg, worst1, minFps;
        GUIStyle style;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) visible = !visible;
            float dt = Time.unscaledDeltaTime;
            if (count < frames.Length) frames[count++] = dt;
            since += dt;
            if (since >= reportEvery) { Report(); since = 0f; count = 0; }
        }

        void Report()
        {
            if (count == 0) return;
            var copy = new float[count]; System.Array.Copy(frames, copy, count);
            System.Array.Sort(copy);
            float sum = 0f; foreach (var f in copy) sum += f;
            avg = count / sum;
            int n1 = Mathf.Max(1, count / 100);
            float s1 = 0f; for (int i = count - n1; i < count; i++) s1 += copy[i];
            worst1 = n1 / s1;                       // fps del peor 1 % de los cuadros
            minFps = 1f / copy[count - 1];
            if (logToConsole)
                Debug.Log("[Rendimiento] " + Screen.width + "x" + Screen.height + "  promedio " + avg.ToString("0") + " fps · peor 1 % " + worst1.ToString("0") + " fps · mínimo " + minFps.ToString("0") + " fps");
        }

        void OnGUI()
        {
            if (!visible) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 36, normal = { textColor = Color.white } };
            var sb = new StringBuilder();
            sb.AppendLine(Screen.width + "x" + Screen.height + "  " + (1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)).ToString("0") + " fps  " + (Time.unscaledDeltaTime * 1000f).ToString("0.0") + " ms");
            sb.AppendLine("último informe: prom " + avg.ToString("0") + " · 1 % " + worst1.ToString("0") + " · mín " + minFps.ToString("0"));
            GUI.Label(new Rect(40, Screen.height - 150, 1600, 140), sb.ToString(), style);
        }
    }
}
