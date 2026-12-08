using UnityEngine;
using UnityEngine.UI;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Evaluation;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Minigames
{
    public class MinigameTrayectoria : MinigameBase
    {
        const float CentroHaciaFuera = 0.6f;   
        const float CentroArriba = 0.5f;       
        const float AltoVisibleEnAnchos = 2.6f;
        const float DiametroManoEnAnchos = 0.3f;

        [Header("Dificultad (reemplaza la velocidad, el tiempo y la pérdida de barra del Config)")]
        [SerializeField] AjusteTrayectoria facil = AjusteTrayectoria.PorDefecto(Dificultad.Facil);
        [SerializeField] AjusteTrayectoria normal = AjusteTrayectoria.PorDefecto(Dificultad.Normal);
        [SerializeField] AjusteTrayectoria dificil = AjusteTrayectoria.PorDefecto(Dificultad.Dificil);

        [SerializeField, Min(0f), Tooltip("Segundos que el círculo terminado queda quieto y en verde antes de que salga el siguiente.")]
        float pausaEntreCirculosSeg = 1.5f;

        static readonly Color ColorFondoVista = new Color(0.04f, 0.08f, 0.16f, 1f);
        static readonly Color ColorObjetivo = new Color(1f, 0.78f, 0.15f, 0.95f);
        static readonly Color ColorObjetivoAcierto = new Color(0.30f, 0.85f, 0.45f, 0.95f);
        static readonly Color ColorMano = new Color(0.35f, 0.75f, 1f, 1f);
        static readonly Color ColorPuntoPendiente = new Color(1f, 1f, 1f, 0.25f);

        EvaluadorTrayectoria _evaluadorTray;
        float _periodoSeg = 14f;
        float _tTrayectoria;
        int _indiceVisto;
        RectTransform _fondo, _objetivo, _mano;
        Image _objetivoImg;
        Image[] _puntos;

        protected override string NombreMinijuego { get { return "Trayectoria"; } }

        protected override EvaluadorBase CrearEvaluador(ParametrosEvaluacion p)
        {
            AjusteTrayectoria a = AjustePara(DificultadActual);
            _periodoSeg = Mathf.Max(2f, a.periodoSeg);
            _evaluadorTray = new EvaluadorTrayectoria(p)
            {
                TotalCirculos = Mathf.Max(1, a.circulos),
                SegundosPorCirculo = Mathf.Max(1f, a.segundosPorCirculo),
                PerdidaPorSegundo = Mathf.Max(0f, a.perdidaPct) / 100f,
                PausaEntreCirculosSeg = pausaEntreCirculosSeg
            };
            return _evaluadorTray;
        }

        // dificultad

        public override bool SoportaDificultad { get { return true; } }

        AjusteTrayectoria AjustePara(Dificultad d)
        {
            switch (d)
            {
                case Dificultad.Normal: return normal;
                case Dificultad.Dificil: return dificil;
                default: return facil;
            }
        }

        public override string InstruccionDificultad(Dificultad d)
        {
            AjusteTrayectoria a = AjustePara(d);
            string cuantos = a.circulos + (a.circulos == 1 ? " círculo" : " círculos");
            string velocidad = d == Dificultad.Facil ? "" : d == Dificultad.Normal ? ", un poco más rápidos" : ", más rápidos";
            string perdida = a.perdidaPct > 0f ? " Si te alejas del círculo, la barra baja." : " No pierdes progreso si te alejas.";
            return "Modo " + TextoDificultad.Nombre(d) + ": " + cuantos + velocidad
                 + ", uno tras otro y cada uno en una dirección distinta." + perdida;
        }

        // vista

        public override void PrepararVista(RectTransform contenedor)
        {
            _tTrayectoria = 0f;
            _indiceVisto = 0;
            _fondo = UIFactory.CrearPanel(contenedor, "VistaTrayectoria", ColorFondoVista, false);

            _objetivo = UIFactory.CrearCirculo(_fondo, ColorObjetivo, out _objetivoImg);
            Image imgMano;
            _mano = UIFactory.CrearCirculo(_fondo, ColorMano, out imgMano);

            _objetivo.gameObject.SetActive(false);
            _mano.gameObject.SetActive(false);

            int total = Mathf.Max(1, AjustePara(DificultadDeLaSesion()).circulos);
            _puntos = new Image[total];
            for (int i = 0; i < total; i++)
            {
                Image img;
                RectTransform punto = UIFactory.CrearCirculo(_fondo, ColorPuntoPendiente, out img);
                punto.anchorMin = new Vector2(0.5f, 0.06f);
                punto.anchorMax = new Vector2(0.5f, 0.06f);
                punto.pivot = new Vector2(0.5f, 0.5f);
                punto.sizeDelta = new Vector2(44f, 44f);
                punto.anchoredPosition = new Vector2((i - (total - 1) * 0.5f) * 72f, 0f);
                _puntos[i] = img;
            }
        }

        public override void LimpiarVista()
        {
            if (_fondo != null) Destroy(_fondo.gameObject);
            _fondo = null;
            _puntos = null;
        }

        protected override void AntesDeEvaluar(float dt, bool hayCuerpo, PoseFrame frame)
        {
            if (_fondo == null || _evaluadorTray == null) return;

            ActualizarPuntos();

            int indice = _evaluadorTray.Circulo;
            if (indice != _indiceVisto) { _indiceVisto = indice; _tTrayectoria = 0f; }
            bool enPausa = _evaluadorTray.Fase == FaseTrayectoria.Transicion || _evaluadorTray.Terminado;
            if (!enPausa) _tTrayectoria += dt;

            if (!hayCuerpo || !Juego.Escala.EstaCalibrado)
            {
                _mano.gameObject.SetActive(false);
                _objetivo.gameObject.SetActive(false);
                return;
            }
            _mano.gameObject.SetActive(!_evaluadorTray.ManoFueraDeVista);   
            _objetivo.gameObject.SetActive(true);

            Mano mano = _evaluadorTray.ManoActiva;
            Mano otra = mano == Mano.Derecha ? Mano.Izquierda : Mano.Derecha;
            Vector2 hombro = frame.Hombro(mano);
            float w = Juego.Escala.AnchoHombros;

            float lado = Mathf.Sign(hombro.x - frame.Hombro(otra).x);

            Vector2 centro = hombro + new Vector2(lado * CentroHaciaFuera * w, -CentroArriba * w);
            PatronTrayectoria patron = PatronesTrayectoria.Para(indice);
            float angulo = patron.anguloInicial + patron.sentido * 2f * Mathf.PI * _tTrayectoria / _periodoSeg;
            Vector2 objetivo = centro + new Vector2(patron.radioX * Mathf.Cos(angulo) * w, patron.radioY * Mathf.Sin(angulo) * w);
            _evaluadorTray.PosicionObjetivo = objetivo;

            Vector2 muneca = frame.Muneca(mano);
            float radioExito = config.evaluacion.umbralPrincipal;
            bool enRango = Vector2.Distance(muneca, objetivo) / w <= radioExito;

            float altoVisible = AltoVisibleEnAnchos;
            float anchoVisible = altoVisible * ((float)Screen.width / Screen.height);
            Colocar(_objetivo, (objetivo - centro) / w, 2f * radioExito, anchoVisible, altoVisible);
            Colocar(_mano, (muneca - centro) / w, DiametroManoEnAnchos, anchoVisible, altoVisible);
            _objetivoImg.color = (enPausa || enRango) ? ColorObjetivoAcierto : ColorObjetivo;
        }

        void ActualizarPuntos()
        {
            if (_puntos == null) return;
            for (int i = 0; i < _puntos.Length; i++)
            {
                Color c = ColorPuntoPendiente;
                if (i < _evaluadorTray.Completados) c = ColorObjetivoAcierto;
                else if (i == _evaluadorTray.Circulo) c = ColorObjetivo;
                _puntos[i].color = c;
            }
        }

        static void Colocar(RectTransform rt, Vector2 relativa, float diametro, float anchoVisible, float altoVisible)
        {
            float cx = Mathf.Clamp(0.5f + relativa.x / anchoVisible, 0.03f, 0.97f);
            float cy = Mathf.Clamp(0.5f - relativa.y / altoVisible, 0.03f, 0.97f);
            float mitadAncho = diametro / anchoVisible * 0.5f;
            float mitadAlto = diametro / altoVisible * 0.5f;
            UIFactory.Anclar(rt, cx - mitadAncho, cy - mitadAlto, cx + mitadAncho, cy + mitadAlto);
        }
    }
}
