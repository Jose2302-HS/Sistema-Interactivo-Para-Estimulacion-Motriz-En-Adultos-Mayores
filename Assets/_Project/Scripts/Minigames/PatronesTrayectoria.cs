using UnityEngine;

namespace EstimulacionMotriz.Minigames
{
    public struct PatronTrayectoria
    {
        public float radioX, radioY;
        public int sentido;
        public float anguloInicial;
    }

    public static class PatronesTrayectoria
    {
        const float Pi = Mathf.PI;

        static readonly PatronTrayectoria[] Lista =
        {
            new PatronTrayectoria { radioX = 0.55f, radioY = 0.45f, sentido = +1, anguloInicial = 0f },            
            new PatronTrayectoria { radioX = 0.55f, radioY = 0.45f, sentido = -1, anguloInicial = Pi },            
            new PatronTrayectoria { radioX = 0.40f, radioY = 0.45f, sentido = +1, anguloInicial = 0.5f * Pi },     
            new PatronTrayectoria { radioX = 0.55f, radioY = 0.32f, sentido = -1, anguloInicial = 1.5f * Pi },     
            new PatronTrayectoria { radioX = 0.40f, radioY = 0.45f, sentido = -1, anguloInicial = Pi },            
        };

        public static int Cantidad { get { return Lista.Length; } }

        public static PatronTrayectoria Para(int indice)
        {
            int n = Lista.Length;
            return Lista[((indice % n) + n) % n];
        }
    }
}
