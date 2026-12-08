using UnityEngine;

namespace EstimulacionMotriz.Captura
{
    public static class PoseBridge
    {
        static readonly object _lock = new object();

        static PoseFrame _ultimo;
        static bool _hayCuerpo;
        static long _ultimoTick;
        static bool _huboPublicacion;
        static float _relacionAspecto = 1f;

        static int _conteoVentana;
        static long _inicioVentana;
        static float _tasa;

        public static bool UsarCamara;

        public static bool InvertirIzqDer;

        public const float CaducidadSeg = 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstado()
        {
            lock (_lock)
            {
                _ultimo = default(PoseFrame);
                _hayCuerpo = false;
                _huboPublicacion = false;
                _conteoVentana = 0;
                _tasa = 0f;
                _relacionAspecto = 1f;
            }
            UsarCamara = false;
            InvertirIzqDer = false;
        }

        public static void EstablecerRelacionAspecto(int ancho, int alto)
        {
            if (ancho <= 0 || alto <= 0) return;
            lock (_lock) { _relacionAspecto = (float)ancho / alto; }
        }

        public static void Publicar(
            float hiX, float hiY, float hiVis,
            float hdX, float hdY, float hdVis,
            float miX, float miY, float miVis,
            float mdX, float mdY, float mdVis)
        {
            lock (_lock)
            {
                float a = _relacionAspecto;
                var f = new PoseFrame { TieneCuerpo = true };

                if (!InvertirIzqDer)
                {
                    f.HombroIzq = new Vector2(hiX * a, hiY); f.VisHombroIzq = hiVis;
                    f.HombroDer = new Vector2(hdX * a, hdY); f.VisHombroDer = hdVis;
                    f.MunecaIzq = new Vector2(miX * a, miY); f.VisMunecaIzq = miVis;
                    f.MunecaDer = new Vector2(mdX * a, mdY); f.VisMunecaDer = mdVis;
                }
                else
                {
                    f.HombroIzq = new Vector2(hdX * a, hdY); f.VisHombroIzq = hdVis;
                    f.HombroDer = new Vector2(hiX * a, hiY); f.VisHombroDer = hiVis;
                    f.MunecaIzq = new Vector2(mdX * a, mdY); f.VisMunecaIzq = mdVis;
                    f.MunecaDer = new Vector2(miX * a, miY); f.VisMunecaDer = miVis;
                }

                _ultimo = f;
                _hayCuerpo = true;
                RegistrarPublicacion();
            }
        }

        public static void PublicarSinCuerpo()
        {
            lock (_lock)
            {
                _hayCuerpo = false;
                RegistrarPublicacion();
            }
        }

        static void RegistrarPublicacion()
        {
            long ahora = System.Diagnostics.Stopwatch.GetTimestamp();
            _ultimoTick = ahora;
            _huboPublicacion = true;

            if (_inicioVentana == 0) _inicioVentana = ahora;
            _conteoVentana++;
            double seg = (ahora - _inicioVentana) / (double)System.Diagnostics.Stopwatch.Frequency;
            if (seg >= 1.0)
            {
                _tasa = (float)(_conteoVentana / seg);
                _conteoVentana = 0;
                _inicioVentana = ahora;
            }
        }

        public static bool TryObtener(out PoseFrame frame)
        {
            lock (_lock)
            {
                bool vigente = _huboPublicacion && SegundosDesde(_ultimoTick) <= CaducidadSeg;
                if (_hayCuerpo && vigente) { frame = _ultimo; return true; }
                frame = default(PoseFrame);
                return false;
            }
        }

        public static float DeteccionesPorSegundo { get { lock (_lock) return _tasa; } }

        public static float SegundosDesdeUltimaPublicacion
        {
            get { lock (_lock) return _huboPublicacion ? SegundosDesde(_ultimoTick) : -1f; }
        }

        static float SegundosDesde(long tick) =>
            (float)((System.Diagnostics.Stopwatch.GetTimestamp() - tick) / (double)System.Diagnostics.Stopwatch.Frequency);
    }
}
