using UnityEngine;
using UnityEngine.SceneManagement;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        IPoseSource _fuenteMouse;
        IPoseSource _fuenteCamara;
        IPoseSource _fuenteAnterior;

        public IPoseSource FuentePose => PoseBridge.UsarCamara ? _fuenteCamara : _fuenteMouse;
        public BodyScaleCalibrator Escala { get; } = new BodyScaleCalibrator();
        public SessionManager Sesion { get; private set; }
        public IRepositorio Repositorio => Sesion.Repositorio;

        readonly SuavizadorPose _suavizador = new SuavizadorPose();

        public static GameManager ObtenerOCrear()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("GameManager");
            return go.AddComponent<GameManager>(); 
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _fuenteMouse = new MousePoseSource();
            _fuenteCamara = new MediaPipePoseSource();

            IRepositorio repo;
            try { repo = new RepositorioJson(); }
            catch (System.Exception e)
            {
                Debug.LogError("No se pudo abrir el archivo de datos; se usará memoria y NO se guardará nada. " + e.Message);
                repo = new RepositorioEnMemoria();
            }
            Sesion = new SessionManager(repo);
            Debug.Log("[Datos] " + repo.RutaDatos);
        }

        public bool TryGetFrame(out PoseFrame frame)
        {
            var fuente = FuentePose;
            if (fuente != _fuenteAnterior)
            {
                _suavizador.Reiniciar();
                _fuenteAnterior = fuente;
            }

            if (!fuente.TryGetFrame(out PoseFrame crudo))
            {
                _suavizador.Reiniciar();
                frame = default(PoseFrame);
                return false;
            }
            frame = _suavizador.Suavizar(crudo, Time.deltaTime);
            return true;
        }

        public void VolverAlMenu()
        {
            if (Application.CanStreamedLevelBeLoaded(Escenas.Menu)) SceneManager.LoadScene(Escenas.Menu);
            else Debug.LogWarning("La escena '" + Escenas.Menu + "' aún no existe en Build Settings.");
        }
    }
}
