using System;
using UnityEngine;
using EstimulacionMotriz.Core;

namespace EstimulacionMotriz.Minigames
{
    [Serializable]
    public class AjusteTrayectoria
    {
        [Min(1)]
        [Tooltip("Cuántos círculos hay que seguir, uno tras otro (máximo 5 recorridos distintos; si hay más, se repiten).")]
        public int circulos = 2;

        [Min(2f)]
        [Tooltip("Segundos que tarda el círculo en dar una vuelta completa. Menos segundos = más rápido.")]
        public float periodoSeg = 14f;

        [Min(1f)]
        [Tooltip("Segundos acertando (no hace falta que sean seguidos) para llenar la barra de cada círculo.")]
        public float segundosPorCirculo = 8f;

        [Range(0f, 100f)]
        [Tooltip("Porcentaje de la barra (0 a 100) que se pierde por segundo mientras la mano está lejos del círculo. 0 = no se pierde.")]
        public float perdidaPct = 0f;

        public static AjusteTrayectoria PorDefecto(Dificultad d)
        {
            switch (d)
            {
                case Dificultad.Normal:
                    return new AjusteTrayectoria { circulos = 3, periodoSeg = 11f, segundosPorCirculo = 8f, perdidaPct = 5f };
                case Dificultad.Dificil:
                    return new AjusteTrayectoria { circulos = 5, periodoSeg = 9f, segundosPorCirculo = 8f, perdidaPct = 8f };
                default:
                    return new AjusteTrayectoria { circulos = 2, periodoSeg = 14f, segundosPorCirculo = 8f, perdidaPct = 0f };
            }
        }
    }
}
