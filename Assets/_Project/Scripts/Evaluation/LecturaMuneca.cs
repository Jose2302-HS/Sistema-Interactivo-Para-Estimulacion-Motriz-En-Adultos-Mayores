using UnityEngine;
using EstimulacionMotriz.Captura;

namespace EstimulacionMotriz.Evaluation
{
    public enum EstadoMuneca
    {
        Visible,
        FueraDeVista,
        NoFiable
    }

    public static class LecturaMuneca
    {
        /// <param name="alturaSiFuera">Altura que se asigna a una muñeca fuera de vista (en anchos de hombro; negativa = bajo el hombro).
        /// Se usa el menor entre esta y la estimada, así nunca queda "más arriba" de lo asumido.</param>
        /// <param name="altura">Altura de la muñeca sobre su hombro, en anchos de hombro (positivo = arriba).</param>
        public static EstadoMuneca Leer(PoseFrame f, Mano mano, BodyScaleCalibrator escala, ParametrosEvaluacion p,
                                        float alturaSiFuera, out float altura)
        {
            float estimada = escala.Normalizar(f.Hombro(mano).y - f.Muneca(mano).y);
            altura = estimada;

            if (f.VisHombro(mano) < p.visibilidadMinima) return EstadoMuneca.NoFiable;
            if (f.VisMuneca(mano) >= p.visibilidadMinima) return EstadoMuneca.Visible;

            if (p.permitirManoFueraDeVista && estimada < p.alturaMaximaManoFueraDeVista)
            {
                altura = Mathf.Min(estimada, alturaSiFuera);
                return EstadoMuneca.FueraDeVista;
            }
            return EstadoMuneca.NoFiable;
        }
    }
}
