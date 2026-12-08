using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Minigames
{
    public class MinigamePosturaSostenida : MinigameBase
    {
        protected override string NombreMinijuego => "PosturaSostenida";

        protected override EvaluadorBase CrearEvaluador(ParametrosEvaluacion p) =>
            new EvaluadorPosturaSostenida(p);
    }
}
