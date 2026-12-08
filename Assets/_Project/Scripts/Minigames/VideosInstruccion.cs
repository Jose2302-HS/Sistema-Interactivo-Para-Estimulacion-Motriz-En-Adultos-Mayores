using System;
using UnityEngine;
using UnityEngine.Video;
using EstimulacionMotriz.Core;

namespace EstimulacionMotriz.Minigames
{
    [Serializable]
    public class VideosInstruccion
    {
        [Tooltip("Primer video (a la izquierda). Por ejemplo, la animación del avatar que muestra qué movimiento hacer.")]
        public VideoClip videoUno;

        [Tooltip("Segundo video (a la derecha). Por ejemplo, la grabación del juego mostrando qué pasa.")]
        public VideoClip videoDos;

        public bool TieneAlguno { get { return videoUno != null || videoDos != null; } }
    }

    public static class ReglasVideos
    {
        public static int ConjuntoUsado(bool tieneFacil, bool tieneNormal, bool tieneDificil, Dificultad dificultad)
        {
            bool propio = dificultad == Dificultad.Dificil ? tieneDificil
                        : dificultad == Dificultad.Normal ? tieneNormal
                        : tieneFacil;
            if (propio) return (int)dificultad;
            return tieneFacil ? 0 : -1;
        }
    }
}
