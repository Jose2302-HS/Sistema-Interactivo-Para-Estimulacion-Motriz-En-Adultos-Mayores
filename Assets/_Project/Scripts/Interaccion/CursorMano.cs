using UnityEngine;
using UnityEngine.UI;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Interaccion
{
    public class CursorMano : MonoBehaviour
    {
        [Header("Selección por permanencia")]
        [Tooltip("Segundos que hay que mantener el cursor sobre un botón para pulsarlo. Muy corto = pulsaciones accidentales; muy largo = cansa.")]
        [SerializeField] float tiempoPermanenciaSeg = 2f;
        [Tooltip("Pausa tras pulsar un botón, para no activar uno que aparezca justo debajo en la pantalla siguiente.")]
        [SerializeField] float enfriamientoTrasPulsarSeg = 1f;

        [Header("Alcance (en anchos de hombro, relativos al hombro de la mano activa)")]
        [Tooltip("Posición neutral: cuánto hacia el lado del brazo, respecto al hombro.")]
        [SerializeField] float centroHaciaFuera = 0.6f;
        [Tooltip("Posición neutral: cuánto por encima del hombro.")]
        [SerializeField] float centroArriba = 0.2f;
        [Tooltip("Mitad del recorrido horizontal que cubre toda la pantalla. Menor = más sensible (y más tembloroso).")]
        [SerializeField] float mitadRangoX = 0.9f;
        [Tooltip("Mitad del recorrido vertical que cubre toda la pantalla.")]
        [SerializeField] float mitadRangoY = 0.55f;
        [Tooltip("Suavizado extra del cursor (segundos). Mayor = más estable pero con más retraso.")]
        [SerializeField] float suavizadoSeg = 0.12f;

        const float TamanoCursor = 72f;
        const float VisibilidadMinima = 0.5f;

        const string ClavePrefs = "cursor_mano_habilitado";

        bool _habilitado;

        public bool Habilitado
        {
            get { return _habilitado; }
            set
            {
                if (_habilitado == value) return;
                _habilitado = value;
                PlayerPrefs.SetInt(ClavePrefs, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public bool Activo { get; set; }
        public bool Bloqueado { get; set; }

        GameManager _juego;
        RectTransform _cursor;
        Image _progreso;

        Vector2 _pos;
        bool _tienePos;
        DwellButton _bajo;
        float _tPermanencia;
        float _libreHasta;

        void Awake()
        {
            _habilitado = PlayerPrefs.GetInt(ClavePrefs, 0) == 1;
        }

        void Start()
        {
            _juego = GameManager.ObtenerOCrear();
            ConstruirVisual();
        }

        void ConstruirVisual()
        {
            var canvas = UIFactory.CrearCanvas("CursorCanvas", 100);
            canvas.transform.SetParent(transform, false);

            var go = new GameObject("Cursor", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            _cursor = (RectTransform)go.transform;
            _cursor.sizeDelta = new Vector2(TamanoCursor, TamanoCursor);

            var baseImg = go.GetComponent<Image>();
            baseImg.sprite = UIFactory.SpriteCirculo();
            baseImg.color = new Color(1f, 1f, 1f, 0.55f);
            baseImg.raycastTarget = false;

            var anillo = new GameObject("Progreso", typeof(RectTransform), typeof(Image));
            anillo.transform.SetParent(_cursor, false);
            UIFactory.Anclar((RectTransform)anillo.transform, 0f, 0f, 1f, 1f);
            _progreso = anillo.GetComponent<Image>();
            _progreso.sprite = UIFactory.SpriteCirculo();
            _progreso.color = new Color(0.30f, 0.85f, 0.45f, 0.95f);
            _progreso.type = Image.Type.Filled;
            _progreso.fillMethod = Image.FillMethod.Radial360;
            _progreso.fillOrigin = (int)Image.Origin360.Top;
            _progreso.fillClockwise = true;
            _progreso.fillAmount = 0f;
            _progreso.raycastTarget = false;

            go.SetActive(false);
        }

        void Update()
        {
            if (_juego == null || _cursor == null) return;

            bool habilitado = _habilitado && Activo && !Bloqueado && PoseBridge.UsarCamara;
            if (!habilitado || !_juego.TryGetFrame(out PoseFrame f)) { Ocultar(); return; }

            Mano mano = _juego.Sesion.ManoActiva;
            Mano otra = mano == Mano.Derecha ? Mano.Izquierda : Mano.Derecha;
            if (f.VisMuneca(mano) < VisibilidadMinima
                || f.VisHombroIzq < VisibilidadMinima || f.VisHombroDer < VisibilidadMinima) { Ocultar(); return; }

            float w = _juego.Escala.EstaCalibrado ? _juego.Escala.AnchoHombros : Vector2.Distance(f.HombroIzq, f.HombroDer);
            if (w < 0.05f) { Ocultar(); return; }

            Vector2 destino = MapeoCursor.Mapear(f.Muneca(mano), f.Hombro(mano), f.Hombro(otra), w,
                                                 centroHaciaFuera, centroArriba, mitadRangoX, mitadRangoY);
            destino.x = Mathf.Clamp(destino.x, 0.02f, 0.98f);
            destino.y = Mathf.Clamp(destino.y, 0.02f, 0.98f);

            float a = suavizadoSeg <= 0f ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime / suavizadoSeg);
            _pos = _tienePos ? Vector2.Lerp(_pos, destino, a) : destino;
            _tienePos = true;

            Colocar(_pos);
            ActualizarPermanencia();
        }

        void Colocar(Vector2 posNormalizada)
        {
            if (!_cursor.gameObject.activeSelf) _cursor.gameObject.SetActive(true);
            _cursor.anchorMin = posNormalizada;
            _cursor.anchorMax = posNormalizada;
            _cursor.anchoredPosition = Vector2.zero;
        }

        void ActualizarPermanencia()
        {
            Vector2 px = new Vector2(_pos.x * Screen.width, _pos.y * Screen.height);

            DwellButton bajo = null;
            if (Time.unscaledTime >= _libreHasta)
            {
                foreach (var b in DwellButton.Todos)
                {
                    if (b.Disponible && RectTransformUtility.RectangleContainsScreenPoint(b.Rect, px, null))
                    {
                        bajo = b;
                        break;
                    }
                }
            }

            if (bajo != _bajo)
            {
                if (_bajo != null) _bajo.PonerProgreso(0f);
                _bajo = bajo;
                _tPermanencia = 0f;
            }

            if (_bajo == null) { _progreso.fillAmount = 0f; return; }

            _tPermanencia += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(_tPermanencia / Mathf.Max(0.1f, tiempoPermanenciaSeg));
            _bajo.PonerProgreso(p);
            _progreso.fillAmount = p;

            if (p >= 1f)
            {
                var pulsado = _bajo;
                pulsado.PonerProgreso(0f);
                _bajo = null;
                _tPermanencia = 0f;
                _progreso.fillAmount = 0f;
                _libreHasta = Time.unscaledTime + enfriamientoTrasPulsarSeg;
                pulsado.Activar();   
            }
        }

        void Ocultar()
        {
            if (_cursor != null && _cursor.gameObject.activeSelf) _cursor.gameObject.SetActive(false);
            if (_bajo != null) { _bajo.PonerProgreso(0f); _bajo = null; }
            if (_progreso != null) _progreso.fillAmount = 0f;
            _tPermanencia = 0f;
            _tienePos = false;
        }
    }
}
