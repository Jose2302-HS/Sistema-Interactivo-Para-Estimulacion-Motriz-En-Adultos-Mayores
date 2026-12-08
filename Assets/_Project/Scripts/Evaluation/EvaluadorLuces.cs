using System;
using System.Collections.Generic;
using UnityEngine;
using EstimulacionMotriz.Captura;

namespace EstimulacionMotriz.Evaluation
{
    public enum FaseLuces { Esperando, LuzEncendida, Acierto }

    public enum ObjetivoLuz { Izquierda, Derecha, Ambas }

    public class EvaluadorLuces : EvaluadorBase
    {
        readonly System.Random _azar;
        readonly float _proporcionDosManos;
        ObjetivoLuz[] _secuencia;

        FaseLuces _fase = FaseLuces.Esperando;
        float _retardoRestante;

        float _tLuz;                 
        float _tCruce = -1f;         
        float _tConfirmacion;
        float _tAcierto;
        bool _errorMarcado;

        int _rondas, _errores;
        float _sumaReaccion;
        float _t;                    

        public EvaluadorLuces(ParametrosEvaluacion p) : this(p, Environment.TickCount, 0f) { }
        public EvaluadorLuces(ParametrosEvaluacion p, int semilla) : this(p, semilla, 0f) { }

        /// <param name="proporcionDosManos">Fracción de las luces que serán dobles (0 = ninguna).</param>
        public EvaluadorLuces(ParametrosEvaluacion p, int semilla, float proporcionDosManos) : base(p)
        {
            _azar = new System.Random(semilla);
            _proporcionDosManos = Mathf.Clamp01(proporcionDosManos);
            _secuencia = GenerarSecuencia();
            ElegirSiguiente();
        }

        public FaseLuces Fase { get { return _fase; } }
        public ObjetivoLuz ObjetivoActual { get; private set; }
        public IReadOnlyList<ObjetivoLuz> Secuencia { get { return _secuencia; } }
        public int Rondas { get { return _rondas; } }
        public int Objetivo { get { return Mathf.Max(1, P.repeticionesObjetivo); } }

        public bool EsObjetivo(Mano lado)
        {
            return ObjetivoActual == ObjetivoLuz.Ambas
                || (lado == Mano.Izquierda ? ObjetivoActual == ObjetivoLuz.Izquierda : ObjetivoActual == ObjetivoLuz.Derecha);
        }

        public float AlturaIzq { get; private set; }
        public float AlturaDer { get; private set; }
        public bool TieneAltura { get; private set; }

        protected override string MensajeCumple { get { return "¡Muy bien!"; } }
        protected override string MensajeNoCumple { get { return "Mira las luces"; } }

        protected override bool TrackingValido(PoseFrame f)
        {
            
            return f.TieneCuerpo
                && f.VisHombroIzq >= P.visibilidadMinima && f.VisHombroDer >= P.visibilidadMinima;
        }

        protected override bool CumpleCondicion(PoseFrame f, BodyScaleCalibrator escala) { return false; }

        public override void Reiniciar()
        {
            base.Reiniciar();
            _fase = FaseLuces.Esperando; _tLuz = 0f; _tCruce = -1f; _tConfirmacion = 0f;
            _tAcierto = 0f; _errorMarcado = false; _rondas = 0; _errores = 0; _sumaReaccion = 0f; _t = 0f;
            AlturaIzq = 0f; AlturaDer = 0f; TieneAltura = false;
            _secuencia = GenerarSecuencia();
            ElegirSiguiente();
        }

        public override MetricasEvaluacion Metricas
        {
            get
            {
                return new MetricasEvaluacion
                {
                    TiempoTotalSeg = _t,
                    TiempoCumpliendoSeg = _t,
                    MejorRachaSeg = 0f,
                    Interrupciones = 0,
                    Repeticiones = _rondas,
                    RepeticionesObjetivo = Objetivo,
                    TiempoReaccionMedioSeg = _rondas > 0 ? _sumaReaccion / _rondas : 0f,
                    Errores = _errores
                };
            }
        }

        public override ResultadoEvaluacion Evaluar(PoseFrame frame, float dt, BodyScaleCalibrator escala)
        {
            if (!TrackingValido(frame)) return EvaluarSinTracking();

            float alturaFuera = P.umbralSecundario - 0.5f;
            float altIzq, altDer;
            if (LecturaMuneca.Leer(frame, Mano.Izquierda, escala, P, alturaFuera, out altIzq) == EstadoMuneca.NoFiable) return EvaluarSinTracking();
            if (LecturaMuneca.Leer(frame, Mano.Derecha, escala, P, alturaFuera, out altDer) == EstadoMuneca.NoFiable) return EvaluarSinTracking();

            _t += dt;
            AlturaIzq = altIzq; AlturaDer = altDer; TieneAltura = true;

            bool izqArriba = altIzq >= P.umbralPrincipal, derArriba = altDer >= P.umbralPrincipal;
            bool izqAbajo = altIzq <= P.umbralSecundario, derAbajo = altDer <= P.umbralSecundario;
            string mensaje;

            switch (_fase)
            {
                case FaseLuces.Esperando:
                    if (izqAbajo && derAbajo)
                    {
                        _retardoRestante -= dt;
                        mensaje = _rondas > 0 ? "Muy bien. Espera la siguiente luz."
                                : _proporcionDosManos > 0f ? "Mira las luces. Si se enciende una, levanta la mano de ese lado; si se encienden las dos, levanta las dos."
                                : "Mira las luces. Cuando una se encienda, levanta la mano de ese lado.";
                        if (_retardoRestante <= 0f)
                        {
                            EncenderLuz();
                            mensaje = MensajeLuz();
                        }
                    }
                    else
                    {
                        mensaje = "Baja las manos y espera la luz";
                    }
                    break;

                case FaseLuces.LuzEncendida:
                    _tLuz += dt;
                    bool cumple, esError = false;
                    string aviso = null;

                    if (ObjetivoActual == ObjetivoLuz.Ambas)
                    {
                        cumple = izqArriba && derArriba;
                        if (!cumple && (izqArriba || derArriba)) aviso = "Levanta también la otra mano";
                    }
                    else
                    {
                        bool objetivoArriba = ObjetivoActual == ObjetivoLuz.Izquierda ? izqArriba : derArriba;
                        bool otraArriba = ObjetivoActual == ObjetivoLuz.Izquierda ? derArriba : izqArriba;
                        cumple = objetivoArriba && !otraArriba;
                        if (objetivoArriba && otraArriba) aviso = "Levanta solo la mano del lado de la luz";
                        else if (otraArriba) esError = true;
                    }

                    if (cumple)
                    {
                        _errorMarcado = false;
                        if (_tCruce < 0f) _tCruce = _tLuz;
                        _tConfirmacion += dt;
                        mensaje = ObjetivoActual == ObjetivoLuz.Ambas ? "¡Eso es! Mantén las dos manos un momento"
                                                                     : "¡Eso es! Mantén la mano un momento";
                        if (_tConfirmacion >= P.tiempoConfirmacionSeg)
                        {
                            Acertar();
                            mensaje = _rondas >= Objetivo ? "¡Terminaste! Muy bien." : "¡Muy bien!";
                        }
                    }
                    else
                    {
                        _tConfirmacion = 0f;
                        _tCruce = -1f;   
                        if (esError)
                        {
                            if (!_errorMarcado) { _errores++; _errorMarcado = true; }
                            mensaje = "Esa es la otra mano. Levanta la del lado de la luz";
                        }
                        else if (aviso != null)
                        {
                            mensaje = aviso;
                        }
                        else
                        {
                            _errorMarcado = false;
                            mensaje = MensajeLuz();
                        }
                    }
                    break;

                default: // Acierto
                    _tAcierto += dt;
                    mensaje = _rondas >= Objetivo ? "¡Terminaste! Muy bien." : "¡Muy bien!";
                    if (_tAcierto >= P.pausaAciertoSeg && _rondas < Objetivo) ElegirSiguiente();
                    break;
            }

            int objetivo = Objetivo;
            return new ResultadoEvaluacion
            {
                Completado = _rondas >= objetivo,
                Progreso = Mathf.Clamp01(_rondas / (float)objetivo),
                Feedback = mensaje,
                TrackingOk = true
            };
        }

        public override ResultadoEvaluacion EvaluarSinTracking()
        {
            TieneAltura = false;
            _tConfirmacion = 0f;   
            return new ResultadoEvaluacion
            {
                Completado = false,
                Progreso = Mathf.Clamp01(_rondas / (float)Objetivo),
                Feedback = "No te veo bien. Colócate frente a la cámara.",
                TrackingOk = false
            };
        }

        // transiciones

        void EncenderLuz()
        {
            _fase = FaseLuces.LuzEncendida;
            _tLuz = 0f; _tCruce = -1f; _tConfirmacion = 0f; _errorMarcado = false;
        }

        void Acertar()
        {
            _rondas++;
            _sumaReaccion += _tCruce >= 0f ? _tCruce : _tLuz;
            _fase = FaseLuces.Acierto;
            _tAcierto = 0f;
        }

        void ElegirSiguiente()
        {
            ObjetivoActual = _secuencia[Mathf.Min(_rondas, _secuencia.Length - 1)];
            _retardoRestante = Mathf.Lerp(P.retardoMinSeg, P.retardoMaxSeg, (float)_azar.NextDouble());
            _fase = FaseLuces.Esperando;
        }

        // secuencia

        ObjetivoLuz[] GenerarSecuencia()
        {
            int n = Objetivo;
            var secuencia = new ObjetivoLuz[n];
            int k = Mathf.Clamp(Mathf.RoundToInt(n * _proporcionDosManos), 0, n);

            var dobles = new HashSet<int>();
            for (int intento = 0; intento < 30 && dobles.Count < k; intento++)
            {
                dobles.Clear();
                var candidatas = new List<int>();
                for (int i = 2; i < n; i++) candidatas.Add(i);
                for (int i = candidatas.Count - 1; i > 0; i--)   
                {
                    int j = _azar.Next(i + 1);
                    int tmp = candidatas[i]; candidatas[i] = candidatas[j]; candidatas[j] = tmp;
                }
                foreach (int i in candidatas)
                {
                    if (dobles.Count >= k) break;
                    if (dobles.Contains(i - 1) || dobles.Contains(i + 1)) continue;
                    dobles.Add(i);
                }
            }

            ObjetivoLuz anterior = ObjetivoLuz.Ambas;
            int seguidas = 0;
            for (int i = 0; i < n; i++)
            {
                if (dobles.Contains(i))
                {
                    secuencia[i] = ObjetivoLuz.Ambas;
                    anterior = ObjetivoLuz.Ambas;
                    seguidas = 0;
                    continue;
                }

                ObjetivoLuz lado = _azar.Next(2) == 0 ? ObjetivoLuz.Izquierda : ObjetivoLuz.Derecha;
                if (seguidas >= 2 && lado == anterior)
                    lado = lado == ObjetivoLuz.Izquierda ? ObjetivoLuz.Derecha : ObjetivoLuz.Izquierda;

                seguidas = lado == anterior ? seguidas + 1 : 1;
                anterior = lado;
                secuencia[i] = lado;
            }
            return secuencia;
        }

        string MensajeLuz()
        {
            switch (ObjetivoActual)
            {
                case ObjetivoLuz.Izquierda: return "Luz a la izquierda: levanta la mano izquierda";
                case ObjetivoLuz.Derecha: return "Luz a la derecha: levanta la mano derecha";
                default: return "Se encendieron las dos luces: levanta las dos manos";
            }
        }
    }
}
