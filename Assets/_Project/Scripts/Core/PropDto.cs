using System;
using System.Collections.Generic;

namespace CentroInnovacion.Core
{
    /// <summary>Un objeto de utilería (mueble, estación, accesorio) en una sala. Se lee de Data/props.json.</summary>
    [Serializable]
    public class PropDto
    {
        public int room;
        public string kind;
        public float x, z;       // centro, en planta
        public float w, d, h;    // tamaño: w a lo largo de X y d a lo largo de Z (antes de girar), alto en Y
        public float rot;        // giro en grados sobre la vertical
        public float y;          // altura de la base (0 = en el piso; sobre una mesa, la altura de la cubierta; lámparas colgantes)
        public string prefab;    // modelo realista de Poly Haven (Assets/Prefabs/PropsRealistas/<prefab>.prefab) en vez del de Blender
        public string note;
    }

    [Serializable]
    public class PropsFile
    {
        public List<PropDto> props = new List<PropDto>();
    }

    /// <summary>Un punto de luz de techo con su panel emisivo.</summary>
    public class LightSpot
    {
        public int roomId;
        public float x, z, y, range, intensity, spotAngle, floorRadius;
        public float panelW, panelD;
        public string lighting;
        public float temperature = 4000f;
    }
}
