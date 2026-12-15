using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CentroInnovacion.Runtime
{
    /// <summary>
    /// Material compartido para todos los TextMesh del recorrido (Resources/Texto3D.mat, shader CentroInnovacion/Texto3D).
    /// A diferencia de font.material, respeta la profundidad: los muros tapan el texto y no se lee al revés.
    /// La fuente es dinámica: cuando Unity rehace su atlas, se vuelve a asignar la textura nueva al material.
    /// </summary>
    [NoAutoStaticsCleanup] // Init() la reinicia al cargar; el material es un asset compartido
    public static class Texto3D
    {
        public const string MaterialResource = "Texto3D";
        static Material material;

        public static Font Fuente => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>Material para TextMesh con la fuente del recorrido (null si falta el asset: se usa font.material).</summary>
        public static Material Material
        {
            get
            {
                if (material == null)
                {
                    material = Resources.Load<Material>(MaterialResource);
                    if (material != null) Sync(Fuente);
                }
                return material;
            }
        }

        /// <summary>Configura un TextMesh nuevo con la fuente y el material del recorrido.</summary>
        public static void Aplicar(TextMesh tm)
        {
            var font = Fuente;
            tm.font = font;
            var r = tm.GetComponent<MeshRenderer>();
            r.sharedMaterial = Material != null ? Material : font.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Font.textureRebuilt -= Sync;
            Font.textureRebuilt += Sync;
            material = null;
            _ = Material;
        }

        static void Sync(Font f)
        {
            if (material == null || f == null || f != Fuente) return;
            material.mainTexture = f.material.mainTexture;
        }
    }
}
