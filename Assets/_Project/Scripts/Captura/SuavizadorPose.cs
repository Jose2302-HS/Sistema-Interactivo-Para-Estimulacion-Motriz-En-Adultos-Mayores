using UnityEngine;

namespace EstimulacionMotriz.Captura
{
    public class SuavizadorPose
    {
        readonly float _tau;
        bool _inicializado;
        PoseFrame _previo;

        public SuavizadorPose(float tauSeg = 0.08f) { _tau = tauSeg; }

        public void Reiniciar() { _inicializado = false; }

        public PoseFrame Suavizar(PoseFrame crudo, float dt)
        {
            if (!_inicializado) { _previo = crudo; _inicializado = true; return crudo; }

            float a = _tau <= 0f ? 1f : 1f - Mathf.Exp(-dt / _tau);
            PoseFrame r = crudo; // visibilidades pasan sin suavizar
            r.HombroIzq = Vector2.Lerp(_previo.HombroIzq, crudo.HombroIzq, a);
            r.HombroDer = Vector2.Lerp(_previo.HombroDer, crudo.HombroDer, a);
            r.MunecaIzq = Vector2.Lerp(_previo.MunecaIzq, crudo.MunecaIzq, a);
            r.MunecaDer = Vector2.Lerp(_previo.MunecaDer, crudo.MunecaDer, a);
            _previo = r;
            return r;
        }
    }
}
