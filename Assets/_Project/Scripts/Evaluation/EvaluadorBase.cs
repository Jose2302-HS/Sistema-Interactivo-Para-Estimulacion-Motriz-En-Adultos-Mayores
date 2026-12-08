using UnityEngine;
using EstimulacionMotriz.Captura;

namespace EstimulacionMotriz.Evaluation
{
    public struct ResultadoEvaluacion
    {
        public bool Completado;
        public float Progreso;      
        public string Feedback;
        public bool TrackingOk;
    }

    public abstract class EvaluadorBase
    {
        protected readonly ParametrosEvaluacion P;
        readonly RachaTracker _racha = new RachaTracker();
        float _progresoSeg;
        float _tiempoIncumpliendo;

        public Mano ManoActiva { get; set; } = Mano.Derecha;
        public virtual MetricasEvaluacion Metricas => _racha.Snapshot();

        protected EvaluadorBase(ParametrosEvaluacion parametros) { P = parametros; }

        protected abstract string MensajeCumple { get; }
        protected abstract string MensajeNoCumple { get; }
        protected abstract bool TrackingValido(PoseFrame f);
        protected abstract bool CumpleCondicion(PoseFrame f, BodyScaleCalibrator escala);

        public virtual void Reiniciar()
        {
            _racha.Reiniciar();
            _progresoSeg = 0f;
            _tiempoIncumpliendo = 0f;
        }

        public virtual ResultadoEvaluacion Evaluar(PoseFrame frame, float dt, BodyScaleCalibrator escala)
        {
            if (!TrackingValido(frame)) return EvaluarSinTracking();

            bool crudo = CumpleCondicion(frame, escala);
            _tiempoIncumpliendo = crudo ? 0f : _tiempoIncumpliendo + dt;
            bool cumple = crudo || _tiempoIncumpliendo < P.toleranciaPerdidaSeg;

            _racha.Registrar(cumple, dt);
            if (cumple) _progresoSeg += dt;
            else _progresoSeg = Mathf.Max(0f, _progresoSeg - dt * P.factorPerdidaProgreso);

            float progreso = Mathf.Clamp01(_progresoSeg / P.tiempoObjetivoSeg);
            return new ResultadoEvaluacion
            {
                Completado = progreso >= 1f,
                Progreso = progreso,
                Feedback = cumple ? MensajeCumple : MensajeNoCumple,
                TrackingOk = true
            };
        }

        public virtual ResultadoEvaluacion EvaluarSinTracking()
        {
            _racha.PausarPorTracking();
            return new ResultadoEvaluacion
            {
                Completado = false,
                Progreso = Mathf.Clamp01(_progresoSeg / P.tiempoObjetivoSeg),
                Feedback = "No te veo bien. Colócate frente a la cámara.",
                TrackingOk = false
            };
        }
    }
}
