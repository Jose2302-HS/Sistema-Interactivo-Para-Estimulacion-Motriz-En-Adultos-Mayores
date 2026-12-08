using UnityEngine;
using UnityEngine.UI;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Evaluation;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Minigames
{
    public class MinigameRemo : MinigameBase
    {
        const float AltoMar = 0.42f;                           
        const float BoteXInicio = 0.18f, BoteXFin = 0.66f;     
        const float VelocidadBote = 0.12f;                     

        static readonly Color ColorCielo = new Color(0.55f, 0.80f, 0.96f, 1f);
        static readonly Color ColorMar = new Color(0.09f, 0.42f, 0.70f, 1f);
        static readonly Color ColorSol = new Color(1f, 0.84f, 0.28f, 1f);

        [Header("Bote  (remo_bote.png: debe mirar hacia la derecha, hacia la isla)")]
        [SerializeField, Tooltip("Posición horizontal: 0 = izquierda de la pantalla, 1 = derecha.")]
        float boteX = 0.42f;
        [SerializeField, Tooltip("Posición vertical: 0 = abajo de la pantalla, 1 = arriba.")]
        float boteY = 0.27f;
        [SerializeField, Tooltip("Alto en píxeles de referencia (1920x1080). El ancho se calcula solo con las proporciones de tu imagen.")]
        float boteAlto = 262f;

        [Header("Remo  (remo_remo.png: mango ARRIBA, pala ABAJO)")]
        [SerializeField, Tooltip("Alto en píxeles de referencia. El ancho se calcula solo.")]
        float remoAlto = 270f;
        [SerializeField, Tooltip("Dónde está el tolete (el punto donde el remo se sujeta al bote), medido desde el CENTRO del bote en píxeles de referencia: X hacia la derecha, Y hacia arriba.")]
        Vector2 remoPosicion = new Vector2(36f, -8f);
        [SerializeField, Range(0f, 1f), Tooltip("Punto del remo sobre el que gira, de abajo (0) a arriba (1). 0.9 = cerca del mango.")]
        float remoPivoteY = 0.9f;
        [SerializeField, Tooltip("Cuánto gira el remo a cada lado, en grados.")]
        float anguloRemo = 38f;

        [Header("Isla  (remo_isla.png)")]
        [SerializeField, Tooltip("Desmárcalo si tu fondo ya trae la isla dibujada.")]
        bool mostrarIsla = true;
        [SerializeField, Tooltip("Posición horizontal: 0 = izquierda, 1 = derecha.")]
        float islaX = 0.88f;
        [SerializeField, Tooltip("Posición vertical: 0 = abajo, 1 = arriba.")]
        float islaY = 0.465f;
        [SerializeField, Tooltip("Alto en píxeles de referencia. El ancho se calcula solo.")]
        float islaAlto = 270f;

        [SerializeField, Tooltip("Solo en Difícil (dos remos): posición del tolete del remo de la mano IZQUIERDA, desde el centro del bote.")]
        Vector2 remoPosicionIzq = new Vector2(-60f, -8f);

        [Header("Movimiento")]
        [SerializeField, Tooltip("Solo en Fácil. Desmarcado (por defecto): el bote queda quieto y solo se mueve el remo. Marcado: el bote se desliza hacia la isla con cada remada. En Normal y Difícil el bote siempre se mueve con la barra.")]
        bool boteAvanza = false;

        [Header("Dificultad")]
        [SerializeField, Tooltip("Normal: porcentaje de la barra (0 a 100) que se pierde por segundo sin remar.")]
        float perdidaNormalPct = 2.5f;
        [SerializeField, Tooltip("Normal: segundos desde la última remada antes de empezar a retroceder. Con 0, quien rema despacio puede no terminar nunca.")]
        float graciaNormalSeg = 3f;
        [SerializeField, Tooltip("Difícil: porcentaje de la barra (0 a 100) que se pierde por segundo sin remar.")]
        float perdidaDificilPct = 4f;
        [SerializeField, Tooltip("Difícil: segundos desde la última remada antes de empezar a retroceder.")]
        float graciaDificilSeg = 2.5f;

        static readonly Color RemoEnEspera = new Color(1f, 1f, 1f, 0.45f);

        EvaluadorRemo _evaluadorRemo;
        RectTransform _fondo, _bote, _remo, _remoIzq;
        Image _imgRemo, _imgRemoIzq;
        bool _dosManos, _boteSeMueve;
        float _xBote, _anguloRemo, _anguloRemoIzq;

        protected override string NombreMinijuego { get { return "Remo"; } }

        protected override EvaluadorBase CrearEvaluador(ParametrosEvaluacion p)
        {
            _evaluadorRemo = new EvaluadorRemo(p);
            switch (DificultadActual)
            {
                case Dificultad.Normal:
                    _evaluadorRemo.PerdidaPorSegundo = perdidaNormalPct / 100f;
                    _evaluadorRemo.GraciaSeg = graciaNormalSeg;
                    break;
                case Dificultad.Dificil:
                    _evaluadorRemo.PerdidaPorSegundo = perdidaDificilPct / 100f;
                    _evaluadorRemo.GraciaSeg = graciaDificilSeg;
                    _evaluadorRemo.DosManosAlternas = true;
                    break;
            }
            return _evaluadorRemo;
        }

        // dificultad

        public override bool SoportaDificultad { get { return true; } }

        public override bool UsaUnaMano(Dificultad d) { return config != null && config.usaUnaMano && d != Dificultad.Dificil; }

        public override string InstruccionDificultad(Dificultad d)
        {
            switch (d)
            {
                case Dificultad.Normal:
                    return "Modo Normal: si dejas de remar, el bote retrocede poco a poco.";
                case Dificultad.Dificil:
                    return "Modo Difícil: rema con las dos manos, una y una: primero la izquierda, luego la derecha. Si dejas de remar, el bote retrocede.";
                default:
                    return "";
            }
        }

        // construcción

        public override void PrepararVista(RectTransform contenedor)
        {
            Dificultad dificultad = DificultadDeLaSesion();
            _dosManos = dificultad == Dificultad.Dificil;
            _boteSeMueve = boteAvanza || dificultad != Dificultad.Facil;
            _anguloRemo = 0f; _anguloRemoIzq = 0f;
            _xBote = _boteSeMueve ? BoteXInicio : boteX;

            Sprite fondoPropio = CargadorIconos.ObtenerSpriteOpcional("remo_fondo");
            _fondo = UIFactory.CrearPanel(contenedor, "VistaRemo", fondoPropio != null ? Color.black : ColorCielo, false);

            if (fondoPropio != null)
            {
                CrearFondoPropio(fondoPropio);
            }
            else
            {
                Image imgSol;
                var sol = UIFactory.CrearCirculo(_fondo, ColorSol, out imgSol);
                Colocar(sol, 0.11f, 0.82f, 190f, 190f);

                var mar = UIFactory.CrearPanel(_fondo, "Mar", ColorMar, false);
                UIFactory.Anclar(mar, 0f, 0f, 1f, AltoMar);
            }

            if (mostrarIsla) CrearImagenPorAlto(_fondo, "Isla", ArteRemo.Isla(), islaX, islaY, islaAlto);
            _bote = CrearImagenPorAlto(_fondo, "Bote", ArteRemo.Bote(), _xBote, boteY, boteAlto);

            _remoIzq = null; _imgRemoIzq = null;
            if (_dosManos)
            {
                _remoIzq = CrearImagenPorAlto(_bote, "RemoIzquierdo", ArteRemo.Remo(), 0.5f, 0.5f, remoAlto);
                _remoIzq.pivot = new Vector2(0.5f, remoPivoteY);
                _remoIzq.anchoredPosition = remoPosicionIzq;
                _imgRemoIzq = _remoIzq.GetComponent<Image>();
            }
            _remo = CrearImagenPorAlto(_bote, "Remo", ArteRemo.Remo(), 0.5f, 0.5f, remoAlto);
            _remo.pivot = new Vector2(0.5f, remoPivoteY);
            _remo.anchoredPosition = remoPosicion;
            _imgRemo = _remo.GetComponent<Image>();
        }

        public override void LimpiarVista()
        {
            if (_fondo != null) Destroy(_fondo.gameObject);
            _fondo = null;
        }

        // animación (solo el remo)

        protected override void AntesDeEvaluar(float dt, bool hayCuerpo, PoseFrame frame)
        {
            if (_fondo == null || _evaluadorRemo == null) return;

            if (_boteSeMueve)
            {
                float xDestino = Mathf.Lerp(BoteXInicio, BoteXFin, _evaluadorRemo.Progreso);
                _xBote = Mathf.MoveTowards(_xBote, xDestino, VelocidadBote * dt);
                _bote.anchorMin = new Vector2(_xBote, boteY);
                _bote.anchorMax = new Vector2(_xBote, boteY);
            }

            bool hayAltura = hayCuerpo && _evaluadorRemo.TieneAltura;
            float suavizado = 1f - Mathf.Exp(-dt / 0.08f);
            if (_dosManos)
            {
                _anguloRemo = Mathf.Lerp(_anguloRemo, AnguloPara(hayAltura, _evaluadorRemo.AlturaDer), suavizado);
                _anguloRemoIzq = Mathf.Lerp(_anguloRemoIzq, AnguloPara(hayAltura, _evaluadorRemo.AlturaIzq), suavizado);
                _remoIzq.localRotation = Quaternion.Euler(0f, 0f, _anguloRemoIzq);

                bool tocaIzquierda = _evaluadorRemo.ManoSiguiente == Mano.Izquierda;
                _imgRemoIzq.color = tocaIzquierda ? Color.white : RemoEnEspera;
                _imgRemo.color = tocaIzquierda ? RemoEnEspera : Color.white;
            }
            else
            {
                _anguloRemo = Mathf.Lerp(_anguloRemo, AnguloPara(hayAltura, _evaluadorRemo.AlturaRelativa), suavizado);
            }
            _remo.localRotation = Quaternion.Euler(0f, 0f, _anguloRemo);
        }

        float AnguloPara(bool hayAltura, float altura)
        {
            if (!hayAltura) return 0f;
            var p = config.evaluacion;
            float t = Mathf.InverseLerp(p.umbralSecundario, p.umbralPrincipal, altura);
            return Mathf.Lerp(-anguloRemo, anguloRemo, t);
        }

        // piezas

        void CrearFondoPropio(Sprite sprite)
        {
            var go = new GameObject("FondoPropio", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            go.transform.SetParent(_fondo, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;

            var ajuste = go.GetComponent<AspectRatioFitter>();
            ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            ajuste.aspectRatio = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
        }

        static RectTransform CrearImagenPorAlto(Transform padre, string nombre, Sprite sprite, float cx, float cy, float alto)
        {
            float proporcion = (sprite != null && sprite.rect.height > 0f) ? sprite.rect.width / sprite.rect.height : 1f;

            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;

            var rt = (RectTransform)go.transform;
            Colocar(rt, cx, cy, alto * proporcion, alto);
            return rt;
        }

        static void Colocar(RectTransform rt, float cx, float cy, float ancho, float alto)
        {
            rt.anchorMin = new Vector2(cx, cy);
            rt.anchorMax = new Vector2(cx, cy);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(ancho, alto);
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
