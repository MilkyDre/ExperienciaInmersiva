namespace CentroInnovacion
{
    /// <summary>
    /// Capa de los volúmenes de realidad aumentada (Centro_RA.unity, tools/planos/colliders_ra.py). La exploración con mouse, el NavMesh y las
    /// salas inmersivas la ignoran; para consultarla: Physics.Raycast(rayo, out hit, distancia, ColisionRA.Mascara).
    /// </summary>
    public static class ColisionRA
    {
        public const int Capa = 8;
        public const int Mascara = 1 << Capa;
        /// <summary>Lo que ve el recorrido normal: todo menos Ignore Raycast y los volúmenes de RA.</summary>
        public const int Recorrido = ~((1 << 2) | Mascara);
    }
}
