using System;
using UnityEngine;
using EstimulacionMotriz.Core;

namespace EstimulacionMotriz.Minigames
{
    [Serializable]
    public class AjusteLuces
    {
        [Min(1)]
        [Tooltip("Cuántas luces hay que tocar para completar el ejercicio.")]
        public int luces = 7;

        [Min(0f)]
        [Tooltip("Espera mínima (con las dos manos abajo) antes de encender la siguiente luz. La espera real es al azar entre mínima y máxima.")]
        public float esperaMinSeg = 2.5f;

        [Min(0f)]
        [Tooltip("Espera máxima antes de encender la siguiente luz.")]
        public float esperaMaxSeg = 4f;

        [Min(0f)]
        [Tooltip("Segundos que se muestra el acierto antes de empezar a esperar la siguiente luz.")]
        public float pausaAciertoSeg = 1.5f;

        [Range(0f, 1f)]
        [Tooltip("Fracción de las luces que serán DOBLES (hay que levantar las dos manos). 0 = ninguna. Con 12 luces, 0.33 son 4 dobles. Nunca salen en las 2 primeras ni dos seguidas.")]
        public float proporcionDosManos = 0f;

        public static AjusteLuces PorDefecto(Dificultad d)
        {
            switch (d)
            {
                case Dificultad.Normal:
                    return new AjusteLuces { luces = 10, esperaMinSeg = 1.8f, esperaMaxSeg = 3.2f, pausaAciertoSeg = 1.2f, proporcionDosManos = 0f };
                case Dificultad.Dificil:
                    return new AjusteLuces { luces = 12, esperaMinSeg = 1.2f, esperaMaxSeg = 2.4f, pausaAciertoSeg = 1.0f, proporcionDosManos = 0.33f };
                default:
                    return new AjusteLuces { luces = 7, esperaMinSeg = 2.5f, esperaMaxSeg = 4.0f, pausaAciertoSeg = 1.5f, proporcionDosManos = 0f };
            }
        }

        public float EsperaMediaSeg { get { return (esperaMinSeg + Mathf.Max(esperaMinSeg, esperaMaxSeg)) * 0.5f; } }
    }
}
