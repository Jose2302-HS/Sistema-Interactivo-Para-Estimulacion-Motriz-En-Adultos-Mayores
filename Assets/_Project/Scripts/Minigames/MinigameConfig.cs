using UnityEngine;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Minigames
{
    [CreateAssetMenu(menuName = "Estimulacion Motriz/Config de minijuego", fileName = "Config_")]
    public class MinigameConfig : ScriptableObject
    {
        [Header("Textos que ve el usuario")]
        public string nombreVisible = "Minijuego";
        [TextArea(2, 3)] public string descripcionCorta = "";
        [TextArea(3, 6)] public string instruccion = "";

        [Header("Menú")]
        [Tooltip("Posición en el menú (menor = más a la izquierda).")]
        public int orden = 0;
        [Tooltip("Si es true, la pantalla de instrucciones muestra qué mano está activa.")]
        public bool usaUnaMano = true;
        [Tooltip("Si es true, la actividad forma parte de la sesión guiada (en el mismo orden del menú).")]
        public bool incluirEnSesionGuiada = true;

        [Header("Evaluación")]
        public ParametrosEvaluacion evaluacion = new ParametrosEvaluacion();

        [Tooltip("Tope de duración para que el minijuego siempre termine. 0 = sin límite.")]
        public float tiempoMaximoSeg = 120f;

        [Tooltip("Segundos que se muestra el final (p. ej. el bote llegando a la isla) antes de pasar a la pantalla siguiente. 0 = inmediato.")]
        public float retrasoFinalSeg = 0f;

        [Header("Instrucciones visuales (videos en bucle del botón \"Ver cómo se hace\")")]
        [Tooltip("Videos para Fácil. También se usan en Normal y Difícil si esas no tienen los suyos. Sin videos, el botón no aparece.")]
        public VideosInstruccion videosFacil = new VideosInstruccion();
        [Tooltip("Solo si el ejercicio se ve distinto en Normal. Si se deja vacío, se usan los de Fácil.")]
        public VideosInstruccion videosNormal = new VideosInstruccion();
        [Tooltip("Solo si el ejercicio se ve distinto en Difícil (p. ej. Rema el bote con las dos manos). Si se deja vacío, se usan los de Fácil.")]
        public VideosInstruccion videosDificil = new VideosInstruccion();

        public VideosInstruccion VideosPara(Dificultad dificultad)
        {
            switch (ReglasVideos.ConjuntoUsado(Hay(videosFacil), Hay(videosNormal), Hay(videosDificil), dificultad))
            {
                case 0: return videosFacil;
                case 1: return videosNormal;
                case 2: return videosDificil;
                default: return null;
            }
        }

        public bool TieneVideos(Dificultad dificultad) { return VideosPara(dificultad) != null; }

        static bool Hay(VideosInstruccion v) { return v != null && v.TieneAlguno; }
    }
}
