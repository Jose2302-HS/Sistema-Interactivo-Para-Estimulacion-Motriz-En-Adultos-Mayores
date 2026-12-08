using UnityEngine;
using EstimulacionMotriz.Captura;

namespace EstimulacionMotriz.Evaluation
{
    public class EvaluadorRemo : EvaluadorBase
    {
        int _repeticiones, _errores, _interrupciones;
        float _progreso;
        bool _vistoArriba, _vistoArribaIzq, _vistoArribaDer;
        Mano _manoSiguiente = Mano.Izquierda;
        float _t, _tUltimaRemada, _tInicioRacha, _mejorRacha;
        bool _enRacha;

        public EvaluadorRemo(ParametrosEvaluacion p) : base(p) { }

        public float PerdidaPorSegundo { get; set; }
        public float GraciaSeg { get; set; }
        public bool DosManosAlternas { get; set; }

        public int Repeticiones { get { return _repeticiones; } }
        public int Objetivo { get { return Mathf.Max(1, P.repeticionesObjetivo); } }
        public float Progreso { get { return _progreso; } }
        public bool Retrocediendo { get; private set; }
        public Mano ManoSiguiente { get { return _manoSiguiente; } }
        public float AlturaRelativa { get; private set; }
        public float AlturaIzq { get; private set; }
        public float AlturaDer { get; private set; }
        public bool TieneAltura { get; private set; }

        protected override string MensajeCumple { get { return "¡Sigue remando!"; } }
        protected override string MensajeNoCumple { get { return "Sube y baja un brazo para remar"; } }

        protected override bool TrackingValido(PoseFrame f)
        {
            if (!f.TieneCuerpo) return false;
            if (DosManosAlternas)
                return f.VisHombroIzq >= P.visibilidadMinima && f.VisHombroDer >= P.visibilidadMinima;
            return f.VisHombro(ManoActiva) >= P.visibilidadMinima;
        }

        protected override bool CumpleCondicion(PoseFrame f, BodyScaleCalibrator escala) { return false; }

        public override void Reiniciar()
        {
            base.Reiniciar();
            _repeticiones = 0; _errores = 0; _interrupciones = 0; _progreso = 0f;
            _vistoArriba = false; _vistoArribaIzq = false; _vistoArribaDer = false; _manoSiguiente = Mano.Izquierda;
            _t = 0f; _tUltimaRemada = 0f; _tInicioRacha = 0f; _mejorRacha = 0f; _enRacha = false;
            Retrocediendo = false; AlturaRelativa = 0f; AlturaIzq = 0f; AlturaDer = 0f; TieneAltura = false;
        }

        public override MetricasEvaluacion Metricas
        {
            get
            {
                float mejor = _mejorRacha;
                if (_enRacha) mejor = Mathf.Max(mejor, _tUltimaRemada - _tInicioRacha);
                return new MetricasEvaluacion
                {
                    TiempoTotalSeg = _t,
                    TiempoCumpliendoSeg = _t,
                    MejorRachaSeg = mejor,
                    Interrupciones = _interrupciones,
                    Repeticiones = _repeticiones,
                    RepeticionesObjetivo = Objetivo,
                    Errores = _errores
                };
            }
        }

        public override ResultadoEvaluacion Evaluar(PoseFrame frame, float dt, BodyScaleCalibrator escala)
        {
            if (!TrackingValido(frame)) return EvaluarSinTracking();

            float alturaFuera = P.umbralSecundario - 0.5f;
            float altIzq = escala.Normalizar(frame.HombroIzq.y - frame.MunecaIzq.y);
            float altDer = escala.Normalizar(frame.HombroDer.y - frame.MunecaDer.y);
            if (DosManosAlternas)
            {
                if (LecturaMuneca.Leer(frame, Mano.Izquierda, escala, P, alturaFuera, out altIzq) == EstadoMuneca.NoFiable) return EvaluarSinTracking();
                if (LecturaMuneca.Leer(frame, Mano.Derecha, escala, P, alturaFuera, out altDer) == EstadoMuneca.NoFiable) return EvaluarSinTracking();
            }
            else
            {
                float activa;
                if (LecturaMuneca.Leer(frame, ManoActiva, escala, P, alturaFuera, out activa) == EstadoMuneca.NoFiable) return EvaluarSinTracking();
                if (ManoActiva == Mano.Izquierda) altIzq = activa; else altDer = activa;
            }

            _t += dt;
            AlturaIzq = altIzq;
            AlturaDer = altDer;
            AlturaRelativa = ManoActiva == Mano.Izquierda ? altIzq : altDer;
            TieneAltura = true;

            if (DosManosAlternas)
            {
                if (DetectarRemada(altIzq, ref _vistoArribaIzq)) RemadaAlterna(Mano.Izquierda);
                if (DetectarRemada(altDer, ref _vistoArribaDer)) RemadaAlterna(Mano.Derecha);
            }
            else if (DetectarRemada(AlturaRelativa, ref _vistoArriba))
            {
                RegistrarRemada();
            }

            if (_enRacha && P.pausaMaximaSeg > 0f && _t - _tUltimaRemada > P.pausaMaximaSeg)
            {
                _mejorRacha = Mathf.Max(_mejorRacha, _tUltimaRemada - _tInicioRacha);
                _enRacha = false;
                _interrupciones++;
            }

            Retrocediendo = PerdidaPorSegundo > 0f && _repeticiones > 0 && _progreso > 0f && _progreso < 1f
                            && _t - _tUltimaRemada > GraciaSeg;
            if (Retrocediendo) _progreso = Mathf.Max(0f, _progreso - PerdidaPorSegundo * dt);

            bool completado = _progreso >= 1f;
            return new ResultadoEvaluacion
            {
                Completado = completado,
                Progreso = _progreso,
                Feedback = Mensaje(completado),
                TrackingOk = true
            };
        }

        public override ResultadoEvaluacion EvaluarSinTracking()
        {
            TieneAltura = false;
            Retrocediendo = false;
            _vistoArriba = false; _vistoArribaIzq = false; _vistoArribaDer = false;   
            return new ResultadoEvaluacion
            {
                Completado = false,
                Progreso = _progreso,
                Feedback = "No te veo bien. Colócate frente a la cámara.",
                TrackingOk = false
            };
        }

        // remadas

        bool DetectarRemada(float alt, ref bool vistoArriba)
        {
            if (alt >= P.umbralPrincipal) { vistoArriba = true; return false; }
            if (alt <= P.umbralSecundario && vistoArriba) { vistoArriba = false; return true; }
            return false;
        }

        void RemadaAlterna(Mano mano)
        {
            if (mano == _manoSiguiente)
            {
                RegistrarRemada();
                _manoSiguiente = mano == Mano.Izquierda ? Mano.Derecha : Mano.Izquierda;
            }
            else
            {
                _errores++;   
            }
        }

        void RegistrarRemada()
        {
            _repeticiones++;
            _progreso = Mathf.Min(1f, _progreso + 1f / Objetivo);
            if (_progreso >= 0.9999f) _progreso = 1f;
            if (!_enRacha) { _enRacha = true; _tInicioRacha = _t; }
            _tUltimaRemada = _t;
        }

        string Mensaje(bool completado)
        {
            if (completado) return "¡Llegaste a la orilla! Muy bien.";

            if (DosManosAlternas)
            {
                string cual = _manoSiguiente == Mano.Izquierda ? "izquierda" : "derecha";
                bool toca = _manoSiguiente == Mano.Izquierda ? _vistoArribaIzq : _vistoArribaDer;
                bool otra = _manoSiguiente == Mano.Izquierda ? _vistoArribaDer : _vistoArribaIzq;
                if (toca) return "¡Ahora baja la mano " + cual + "!";
                if (otra) return "Esa es la otra mano. Ahora rema con la " + cual;
                if (Retrocediendo) return "¡El bote retrocede! Rema con la mano " + cual;
                return "Rema con la mano " + cual;
            }

            if (_vistoArriba) return "¡Ahora baja el brazo!";
            if (Retrocediendo) return "¡El bote retrocede! Sigue remando";
            if (_repeticiones == 0) return "Sube y baja un brazo para remar";
            if (PerdidaPorSegundo > 0f) return "¡Muy bien! Sigue remando";
            return "¡Muy bien! Sube otra vez (" + _repeticiones + " de " + Objetivo + ")";
        }
    }
}
