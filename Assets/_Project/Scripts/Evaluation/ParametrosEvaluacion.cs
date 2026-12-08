using System;
using UnityEngine;

namespace EstimulacionMotriz.Evaluation
{
    [Serializable]
    public class ParametrosEvaluacion
    {
        public ParametrosEvaluacion Clonar() { return (ParametrosEvaluacion)MemberwiseClone(); }

        [Tooltip("Segundos acumulados cumpliendo la condición para completar el minijuego.")]
        public float tiempoObjetivoSeg = 5f;

        [Tooltip("Postura sostenida: muñeca sobre hombro. Simetría: diferencia máx. de altura entre muñecas. Trayectoria: radio de éxito. Remo: altura que debe alcanzar la muñeca para contar 'arriba'.")]
        public float umbralPrincipal = 0.15f;

        [Tooltip("Simetría: altura mínima de cada muñeca respecto a su hombro (negativo = puede estar algo por debajo). Evita que 'brazos caídos' cuente como éxito. Remo: altura a la que debe volver la muñeca para contar 'abajo' (debe ser menor que el umbral principal).")]
        public float umbralSecundario = -0.3f;

        [Min(0f)]
        [Tooltip("Cuánto retrocede el progreso al incumplir. 0 = no retrocede, 1 = retrocede a la misma velocidad que avanza, valores altos = casi reinicio.")]
        public float factorPerdidaProgreso = 1f;

        [Min(0f)]
        [Tooltip("Segundos de incumplimiento que se ignoran (absorbe el jitter del tracking).")]
        public float toleranciaPerdidaSeg = 0.25f;

        [Range(0f, 1f)]
        [Tooltip("Confianza mínima de un landmark para usarlo.")]
        public float visibilidadMinima = 0.5f;

        [Header("Manos fuera de la imagen (jugar con medio cuerpo en cámara)")]
        [Tooltip("Si está marcado, una muñeca que la cámara NO ve (p. ej. con las manos sobre las piernas, abajo del cuadro) cuenta como 'mano abajo' en vez de 'no te veo'. Siempre se exige que el hombro se vea. Desmárcalo para volver a exigir que la muñeca se vea.")]
        public bool permitirManoFueraDeVista = true;

        [Tooltip("Una muñeca que no se ve se considera 'abajo' solo si el modelo la estima por debajo de esta altura sobre el hombro (en anchos de hombro). 0 = por debajo del hombro. Si en el diagnóstico (F3) la ALTURA de una mano fuera de cuadro sale positiva aunque esté abajo, súbelo (p. ej. a 10) para ignorar por completo la posición estimada de una muñeca que no se ve.")]
        public float alturaMaximaManoFueraDeVista = 0f;

        [Header("Solo para ejercicios por repeticiones (Rema el bote)")]
        [Min(1)]
        [Tooltip("Remadas necesarias para completar el ejercicio.")]
        public int repeticionesObjetivo = 10;

        [Min(0f)]
        [Tooltip("Segundos sin remar, ya empezado el ejercicio, que cuentan como una interrupción. 0 = no se mide.")]
        public float pausaMaximaSeg = 6f;

        [Header("Solo para Toca la luz")]
        [Min(0f)]
        [Tooltip("Espera mínima, con las dos manos abajo, antes de encender la siguiente luz.")]
        public float retardoMinSeg = 1.5f;

        [Min(0f)]
        [Tooltip("Espera máxima antes de encender la siguiente luz (la espera real es al azar entre mínima y máxima).")]
        public float retardoMaxSeg = 3f;

        [Min(0f)]
        [Tooltip("Segundos que hay que mantener la mano levantada para que cuente. Evita falsos aciertos por temblor.")]
        public float tiempoConfirmacionSeg = 0.4f;

        [Min(0f)]
        [Tooltip("Segundos que se muestra el acierto antes de pasar a la siguiente luz.")]
        public float pausaAciertoSeg = 1f;
    }
}
