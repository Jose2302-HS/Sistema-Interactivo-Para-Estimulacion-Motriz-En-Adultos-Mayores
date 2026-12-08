using UnityEngine;
using EstimulacionMotriz.Captura;

namespace EstimulacionMotriz.Evaluation
{
    public enum FaseTrayectoria { Siguiendo, Transicion }

    public class EvaluadorTrayectoria : EvaluadorBase
    {
        readonly RachaTracker _rachaTray = new RachaTracker();
        int _circulo, _completados;
        float _progreso, _tIncumpliendo, _tTransicion;
        bool _veniaSiguiendo;
        FaseTrayectoria _fase = FaseTrayectoria.Siguiendo;

        public EvaluadorTrayectoria(ParametrosEvaluacion p) : base(p) { }

        public int TotalCirculos { get; set; }
        public float SegundosPorCirculo { get; set; }
        public float PerdidaPorSegundo { get; set; }
        public float PausaEntreCirculosSeg { get; set; }

        public Vector2 PosicionObjetivo { get; set; }

        public int Circulo { get { return _circulo; } }
        public int Completados { get { return _completados; } }
        public float Progreso { get { return _progreso; } }
        public FaseTrayectoria Fase { get { return _fase; } }
        public bool ManoFueraDeVista { get; private set; }
        public bool Terminado { get { return _completados >= Total; } }

        int Total { get { return Mathf.Max(1, TotalCirculos); } }
        float SegundosPorCirculoSeguro { get { return Mathf.Max(0.1f, SegundosPorCirculo <= 0f ? 8f : SegundosPorCirculo); } }

        protected override string MensajeCumple { get { return "¡Bien! Sigue así"; } }
        protected override string MensajeNoCumple { get { return "Acerca la mano al círculo amarillo"; } }

        protected override bool TrackingValido(PoseFrame f)
        {
            return f.TieneCuerpo
                && f.VisHombroIzq >= P.visibilidadMinima && f.VisHombroDer >= P.visibilidadMinima;
        }

        protected override bool CumpleCondicion(PoseFrame f, BodyScaleCalibrator escala)
        {
            return escala.Normalizar(Vector2.Distance(f.Muneca(ManoActiva), PosicionObjetivo)) <= P.umbralPrincipal;
        }

        public override void Reiniciar()
        {
            base.Reiniciar();
            _rachaTray.Reiniciar();
            _circulo = 0; _completados = 0; _progreso = 0f; _tIncumpliendo = 0f; _tTransicion = 0f;
            _veniaSiguiendo = false;
            _fase = FaseTrayectoria.Siguiendo;
        }

        public override MetricasEvaluacion Metricas
        {
            get
            {
                MetricasEvaluacion m = _rachaTray.Snapshot();
                m.Repeticiones = _completados;
                m.RepeticionesObjetivo = Total;
                return m;
            }
        }

        public override ResultadoEvaluacion Evaluar(PoseFrame frame, float dt, BodyScaleCalibrator escala)
        {
            if (Terminado) return Resultado(true, "¡Terminaste! Muy bien.");

            if (!TrackingValido(frame)) return EvaluarSinTracking();

            float alturaMuneca;
            EstadoMuneca estadoMuneca = LecturaMuneca.Leer(frame, ManoActiva, escala, P, 0f, out alturaMuneca);
            if (estadoMuneca == EstadoMuneca.NoFiable) return EvaluarSinTracking();
            ManoFueraDeVista = estadoMuneca == EstadoMuneca.FueraDeVista;

            if (_fase == FaseTrayectoria.Transicion)
            {
                _tTransicion += dt;
                if (_tTransicion < PausaEntreCirculosSeg)
                    return Resultado(false, "¡Muy bien! Círculo " + (_circulo + 1) + " de " + Total + " completado.");
                EmpezarSiguiente();
                return Resultado(false, MensajeSiguiendo(false));
            }

            bool crudo = !ManoFueraDeVista && CumpleCondicion(frame, escala);
            _tIncumpliendo = crudo ? 0f : _tIncumpliendo + dt;
            bool cumple = crudo || (_veniaSiguiendo && _tIncumpliendo < P.toleranciaPerdidaSeg);
            _veniaSiguiendo = cumple;

            _rachaTray.Registrar(cumple, dt);
            if (cumple) _progreso += dt / SegundosPorCirculoSeguro;
            else _progreso = Mathf.Max(0f, _progreso - PerdidaPorSegundo * dt);

            if (_progreso >= 1f)
            {
                _progreso = 1f;
                _completados++;
                if (_completados >= Total) return Resultado(true, "¡Terminaste! Muy bien.");
                _fase = FaseTrayectoria.Transicion;
                _tTransicion = 0f;
                return Resultado(false, "¡Muy bien! Círculo " + (_circulo + 1) + " de " + Total + " completado.");
            }

            return Resultado(false, MensajeSiguiendo(cumple));
        }

        public override ResultadoEvaluacion EvaluarSinTracking()
        {
            ManoFueraDeVista = false;
            _rachaTray.PausarPorTracking();
            _tIncumpliendo = 0f;
            _veniaSiguiendo = false;
            if (Terminado) return Resultado(true, "¡Terminaste! Muy bien.", false);   
            return Resultado(false, "No te veo bien. Colócate frente a la cámara.", false);
        }

        // internos

        void EmpezarSiguiente()
        {
            _circulo++;
            _progreso = 0f;
            _tIncumpliendo = 0f;
            _veniaSiguiendo = false;
            _fase = FaseTrayectoria.Siguiendo;
        }

        ResultadoEvaluacion Resultado(bool completado, string feedback, bool trackingOk = true)
        {
            return new ResultadoEvaluacion { Completado = completado, Progreso = _progreso, Feedback = feedback, TrackingOk = trackingOk };
        }

        string MensajeSiguiendo(bool cumple)
        {
            string cual = Total > 1 ? " (círculo " + (_circulo + 1) + " de " + Total + ")" : "";
            if (cumple) return "¡Bien! Sigue así" + cual;
            if (PerdidaPorSegundo > 0f && _progreso > 0f) return "El círculo se escapa: acerca la mano" + cual;
            return "Acerca la mano al círculo amarillo" + cual;
        }
    }
}
