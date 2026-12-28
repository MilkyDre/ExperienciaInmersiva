using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Convierte entre coordenadas de planta (X: Aldunate->Melgarejo, Z: medianera norte->sur, en metros)
    /// y el mundo de Unity.
    ///
    /// Unity es de mano izquierda: si usáramos Z de planta tal cual, una vista cenital con Aldunate a la
    /// izquierda mostraría el norte ABAJO (plano espejado). Por eso el mundo usa  Z_mundo = -Z_planta.
    /// Así la vista desde arriba coincide con el plano en papel (norte arriba, Aldunate a la izquierda).
    /// Todo el proyecto (spline, NavMesh, minimapa) debe pasar por esta clase.
    /// </summary>
    public static class LayoutSpace
    {
        public static Vector3 ToWorld(float x, float z, float y = 0f)
        {
            return new Vector3(x, y, -z);
        }

        public static Vector2 ToPlan(Vector3 world)
        {
            return new Vector2(world.x, -world.z);
        }
    }
}
