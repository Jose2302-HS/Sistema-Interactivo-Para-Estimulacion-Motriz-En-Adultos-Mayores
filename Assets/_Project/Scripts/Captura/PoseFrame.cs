using UnityEngine;

namespace EstimulacionMotriz.Captura
{
    public enum Mano { Derecha, Izquierda }

    public struct PoseFrame
    {
        public bool TieneCuerpo;
        public Vector2 HombroIzq, HombroDer, MunecaIzq, MunecaDer;
        public float VisHombroIzq, VisHombroDer, VisMunecaIzq, VisMunecaDer;

        public Vector2 Hombro(Mano m) => m == Mano.Derecha ? HombroDer : HombroIzq;
        public Vector2 Muneca(Mano m) => m == Mano.Derecha ? MunecaDer : MunecaIzq;
        public float VisHombro(Mano m) => m == Mano.Derecha ? VisHombroDer : VisHombroIzq;
        public float VisMuneca(Mano m) => m == Mano.Derecha ? VisMunecaDer : VisMunecaIzq;
    }
}
