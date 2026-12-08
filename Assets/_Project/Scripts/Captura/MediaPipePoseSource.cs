namespace EstimulacionMotriz.Captura
{
    public class MediaPipePoseSource : IPoseSource
    {
        public string Nombre => "Cámara (MediaPipe)";

        public bool TryGetFrame(out PoseFrame frame) => PoseBridge.TryObtener(out frame);
    }
}
