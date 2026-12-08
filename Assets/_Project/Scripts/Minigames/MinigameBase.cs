using System;
using UnityEngine;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Minigames
{
    public abstract class MinigameBase : MonoBehaviour
    {
        [SerializeField] protected MinigameConfig config;

        public MinigameConfig Config => config;
        public bool EnCurso { get; private set; }

        public event Action<string, float> Actualizado;
        public event Action<ResultadoMinijuego> Terminado;

        protected GameManager Juego;
        protected EvaluadorBase Evaluador;
        float _tiempo;
        float _cierreRestante = -1f;
        ResultadoEvaluacion _resultadoFinal;

        protected abstract string NombreMinijuego { get; }

        public string NombreEnDatos { get { return NombreMinijuego; } }
        protected abstract EvaluadorBase CrearEvaluador(ParametrosEvaluacion parametros);

        protected virtual void AntesDeEvaluar(float dt, bool hayCuerpo, PoseFrame frame) { }

        protected Dificultad DificultadActual { get; private set; }

        public virtual bool SoportaDificultad { get { return false; } }

        public virtual bool UsaUnaMano(Dificultad d) { return config != null && config.usaUnaMano; }

        public virtual string InstruccionDificultad(Dificultad d) { return ""; }

        protected static Dificultad DificultadDeLaSesion() { return GameManager.ObtenerOCrear().Sesion.Dificultad; }

        public virtual void PrepararVista(RectTransform contenedor) { }
        public virtual void LimpiarVista() { }

        public void Iniciar(GameManager juego)
        {
            if (config == null)
            {
                Debug.LogError(name + ": falta asignar el Config.");
                return;
            }
            if (!juego.Escala.EstaCalibrado)
            {
                Debug.LogError(name + ": se intentó iniciar sin calibrar la escala corporal.");
                return;
            }

            Juego = juego;
            DificultadActual = juego.Sesion.Dificultad;
            Evaluador = CrearEvaluador(config.evaluacion);
            Evaluador.ManoActiva = juego.Sesion.ManoActiva;
            _tiempo = 0f;
            _cierreRestante = -1f;
            EnCurso = true;
        }

        public void Cancelar() { EnCurso = false; _cierreRestante = -1f; }

        void Update()
        {
            if (!EnCurso) return;

            bool hayCuerpo = Juego.TryGetFrame(out var frame);
            float dt = Time.deltaTime;

            AntesDeEvaluar(dt, hayCuerpo, frame);

            if (_cierreRestante >= 0f)
            {
                _cierreRestante -= dt;
                if (_cierreRestante <= 0f) Terminar(_resultadoFinal);
                return;
            }

            ResultadoEvaluacion r = hayCuerpo
                ? Evaluador.Evaluar(frame, dt, Juego.Escala)
                : Evaluador.EvaluarSinTracking();

            var alActualizar = Actualizado;
            if (alActualizar != null) alActualizar(r.Feedback, r.Progreso);

            _tiempo += dt;
            bool seAgotoTiempo = config.tiempoMaximoSeg > 0f && _tiempo >= config.tiempoMaximoSeg;
            if (r.Completado && config.retrasoFinalSeg > 0f)
            {
                _resultadoFinal = r;
                _cierreRestante = config.retrasoFinalSeg;
                return;
            }
            if (r.Completado || seAgotoTiempo) Terminar(r);
        }

        void Terminar(ResultadoEvaluacion r)
        {
            EnCurso = false;
            var m = Evaluador.Metricas;
            var resultado = new ResultadoMinijuego
            {
                Minijuego = NombreMinijuego,
                Dificultad = SoportaDificultad ? DificultadActual.ToString() : "n/a",
                Completado = r.Completado,
                DuracionSeg = _tiempo,
                ProgresoFinal = r.Progreso,
                Interrupciones = m.Interrupciones,
                MejorRachaSeg = m.MejorRachaSeg,
                UmbralPrincipal = config.evaluacion.umbralPrincipal,
                TiempoObjetivoSeg = m.RepeticionesObjetivo > 0 ? 0f : config.evaluacion.tiempoObjetivoSeg,
                Repeticiones = m.Repeticiones,
                RepeticionesObjetivo = m.RepeticionesObjetivo,
                TiempoReaccionMedioSeg = m.TiempoReaccionMedioSeg,
                Errores = m.Errores
            };
            Juego.Sesion.Registrar(resultado);

            var alTerminar = Terminado;
            if (alTerminar != null) alTerminar(resultado);
        }
    }
}
