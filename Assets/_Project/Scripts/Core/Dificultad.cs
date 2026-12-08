namespace EstimulacionMotriz.Core
{
    public enum Dificultad { Facil, Normal, Dificil }

    public static class TextoDificultad
    {
        public static string Nombre(Dificultad d)
        {
            switch (d)
            {
                case Dificultad.Normal: return "Normal";
                case Dificultad.Dificil: return "Difícil";
                default: return "Fácil";
            }
        }
    }
}
