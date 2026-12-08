namespace EstimulacionMotriz.Captura
{
    public interface IPoseSource
    {
        string Nombre { get; }

        bool TryGetFrame(out PoseFrame frame);
    }
}
