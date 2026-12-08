using UnityEngine;
using EstimulacionMotriz.Captura;

namespace EstimulacionMotriz.Evaluation
{
    public class EvaluadorPosturaSostenida : EvaluadorBase
    {
        public EvaluadorPosturaSostenida(ParametrosEvaluacion p) : base(p) { }

        protected override string MensajeCumple => "¡Muy bien! Mantén el brazo arriba";
        protected override string MensajeNoCumple => "Levanta el brazo";

        protected override bool TrackingValido(PoseFrame f) =>
            f.TieneCuerpo
            && f.VisHombro(ManoActiva) >= P.visibilidadMinima
            && f.VisMuneca(ManoActiva) >= P.visibilidadMinima;

        protected override bool CumpleCondicion(PoseFrame f, BodyScaleCalibrator escala) =>
            escala.Normalizar(f.Hombro(ManoActiva).y - f.Muneca(ManoActiva).y) >= P.umbralPrincipal;
    }

    public class EvaluadorSimetria : EvaluadorBase
    {
        public EvaluadorSimetria(ParametrosEvaluacion p) : base(p) { }

        protected override string MensajeCumple => "¡Bien equilibrado!";
        protected override string MensajeNoCumple => "Levanta y nivela ambos brazos";

        protected override bool TrackingValido(PoseFrame f) =>
            f.TieneCuerpo
            && f.VisHombroIzq >= P.visibilidadMinima && f.VisHombroDer >= P.visibilidadMinima
            && f.VisMunecaIzq >= P.visibilidadMinima && f.VisMunecaDer >= P.visibilidadMinima;

        protected override bool CumpleCondicion(PoseFrame f, BodyScaleCalibrator escala)
        {
            float dif = escala.Normalizar(Mathf.Abs(f.MunecaIzq.y - f.MunecaDer.y));
            float altIzq = escala.Normalizar(f.HombroIzq.y - f.MunecaIzq.y);
            float altDer = escala.Normalizar(f.HombroDer.y - f.MunecaDer.y);
            return dif <= P.umbralPrincipal
                && altIzq >= P.umbralSecundario
                && altDer >= P.umbralSecundario;
        }
    }
}
