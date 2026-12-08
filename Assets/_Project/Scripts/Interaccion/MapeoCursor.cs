using UnityEngine;

namespace EstimulacionMotriz.Interaccion
{
    public static class MapeoCursor
    {
        public static Vector2 Mapear(Vector2 muneca, Vector2 hombro, Vector2 otroHombro, float anchoHombros,
                                     float centroHaciaFuera, float centroArriba, float mitadRangoX, float mitadRangoY)
        {
            float lado = Mathf.Sign(hombro.x - otroHombro.x);
            Vector2 rel = (muneca - hombro) / anchoHombros;      
            float nx = 0.5f + (rel.x - lado * centroHaciaFuera) / (2f * mitadRangoX);
            float ny = 0.5f - (rel.y + centroArriba) / (2f * mitadRangoY);
            return new Vector2(nx, ny);
        }
    }
}
