using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Minigames
{
    public class MinigameSimetria : MinigameBase
    {
        protected override string NombreMinijuego => "Simetria";

        protected override EvaluadorBase CrearEvaluador(ParametrosEvaluacion p) =>
            new EvaluadorSimetria(p);
    }
}
