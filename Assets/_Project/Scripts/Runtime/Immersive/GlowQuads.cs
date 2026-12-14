using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Ayudas para crear y mover cuadrados luminosos (ondas, estrellas, líneas) con el shader Inmersivo/Brillo.</summary>
    [NoAutoStaticsCleanup] // ids de shader y un bloque reutilizable: válidos entre sesiones de Play
    public static class GlowQuads
    {
        public const int Disc = 0, Ring = 1, Solid = 2, Line = 3, Ghost = 4, Caustics = 5;
        static readonly int ColorId = Shader.PropertyToID("_Color"), IntensityId = Shader.PropertyToID("_Intensity"),
                            ProgressId = Shader.PropertyToID("_Progress"), ModeId = Shader.PropertyToID("_Mode");
        static MaterialPropertyBlock block;

        public static Renderer Create(string name, Transform parent, Material mat, int mode)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) { if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col); }   // también se usa desde los generadores del Editor
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Set(r, Color.white, 1f, 0f, mode);
            return r;
        }

        public static void Set(Renderer r, Color color, float intensity, float progress, int mode)
        {
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, color);
            block.SetFloat(IntensityId, intensity);
            block.SetFloat(ProgressId, progress);
            block.SetFloat(ModeId, mode);
            r.SetPropertyBlock(block);
        }

        /// <summary>Estira un cuadrado entre dos puntos del mundo (líneas de constelación). El eje Y local va a lo largo de la línea.</summary>
        public static void Stretch(Transform t, Vector3 a, Vector3 b, float width, Vector3 faceNormal)
        {
            Vector3 d = b - a;
            float len = Mathf.Max(0.001f, d.magnitude);
            t.position = (a + b) * 0.5f;
            t.rotation = Quaternion.LookRotation(faceNormal, d / len);
            t.localScale = new Vector3(width, len, 1f);
        }
    }
}
