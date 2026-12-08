using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Evaluation;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Minigames
{
    public class MinigameLuces : MinigameBase
    {
        static readonly Color ColorFondo = new Color(0.05f, 0.08f, 0.16f, 1f);
        static readonly Color ColorBorde = new Color(0.10f, 0.12f, 0.19f, 1f);
        static readonly Color ColorApagada = new Color(0.22f, 0.26f, 0.35f, 1f);
        static readonly Color ColorEncendida = new Color(1f, 0.86f, 0.25f, 1f);
        static readonly Color ColorHaloEncendida = new Color(1f, 0.90f, 0.40f, 0.55f);
        static readonly Color ColorAcierto = new Color(0.30f, 0.85f, 0.45f, 1f);
        static readonly Color ColorHaloAcierto = new Color(0.40f, 0.95f, 0.55f, 0.55f);
        static readonly Color ColorMedidor = new Color(0.45f, 0.65f, 0.95f, 1f);
        static readonly Color SinColor = new Color(0f, 0f, 0f, 0f);

        [Header("Luces")]
        [SerializeField, Tooltip("Diámetro de cada luz en píxeles de referencia (1920x1080).")]
        float tamanoLuz = 300f;
        [SerializeField, Tooltip("Distancia de cada luz al centro de la pantalla, como fracción del ancho.")]
        float separacionLuces = 0.24f;
        [SerializeField, Tooltip("Altura de las luces: 0 = abajo de la pantalla, 1 = arriba.")]
        float alturaLuces = 0.56f;

        [Header("Dificultad (reemplaza el número de luces y las esperas del Config)")]
        [SerializeField] AjusteLuces facil = AjusteLuces.PorDefecto(Dificultad.Facil);
        [SerializeField] AjusteLuces normal = AjusteLuces.PorDefecto(Dificultad.Normal);
        [SerializeField] AjusteLuces dificil = AjusteLuces.PorDefecto(Dificultad.Dificil);

        class VistaLuz
        {
            public RectTransform halo, borde, nucleo, medidor;
            public Image imgHalo, imgBorde, imgNucleo, imgMedidor;
        }

        EvaluadorLuces _ev;
        RectTransform _fondo;
        VistaLuz _izq, _der;
        Sprite _spriteApagada, _spriteEncendida, _spriteAcierto;

        protected override string NombreMinijuego { get { return "Luces"; } }

        protected override EvaluadorBase CrearEvaluador(ParametrosEvaluacion p)
        {
            AjusteLuces a = AjustePara(DificultadActual);
            ParametrosEvaluacion copia = p.Clonar();
            copia.repeticionesObjetivo = Mathf.Max(1, a.luces);
            copia.retardoMinSeg = a.esperaMinSeg;
            copia.retardoMaxSeg = Mathf.Max(a.esperaMinSeg, a.esperaMaxSeg);
            copia.pausaAciertoSeg = a.pausaAciertoSeg;

            _ev = new EvaluadorLuces(copia, Environment.TickCount, a.proporcionDosManos);
            return _ev;
        }

        // dificultad

        public override bool SoportaDificultad { get { return true; } }

        AjusteLuces AjustePara(Dificultad d)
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
            AjusteLuces a = AjustePara(d);
            switch (d)
            {
                case Dificultad.Normal:
                    return "Modo Normal: " + a.luces + " luces, un poco más seguidas.";
                case Dificultad.Dificil:
                    return "Modo Difícil: " + a.luces + " luces, más seguidas."
                         + (a.proporcionDosManos > 0f ? " A veces se encienden las dos luces: entonces levanta las dos manos." : "");
                default:
                    return "Modo Fácil: " + a.luces + " luces, con tiempo de sobra entre una y otra.";
            }
        }

        // construcción

        public override void PrepararVista(RectTransform contenedor)
        {
            _spriteApagada = CargadorIconos.ObtenerSpriteOpcional("luz_apagada");
            _spriteEncendida = CargadorIconos.ObtenerSpriteOpcional("luz_encendida");
            _spriteAcierto = CargadorIconos.ObtenerSpriteOpcional("luz_acierto");
            Sprite fondoPropio = CargadorIconos.ObtenerSpriteOpcional("luz_fondo");

            _fondo = UIFactory.CrearPanel(contenedor, "VistaLuces", fondoPropio != null ? Color.black : ColorFondo, false);
            if (fondoPropio != null) CrearFondoPropio(fondoPropio);

            _izq = CrearLuz(0.5f - separacionLuces, "Mano izquierda", 0.06f);
            _der = CrearLuz(0.5f + separacionLuces, "Mano derecha", 0.915f);
        }

        public override void LimpiarVista()
        {
            if (_fondo != null) Destroy(_fondo.gameObject);
            _fondo = null;
        }

        VistaLuz CrearLuz(float cx, string etiqueta, float xMedidor)
        {
            var v = new VistaLuz();

            v.halo = UIFactory.CrearCirculo(_fondo, SinColor, out v.imgHalo);
            Colocar(v.halo, cx, alturaLuces, tamanoLuz * 1.55f, tamanoLuz * 1.55f);

            v.borde = UIFactory.CrearCirculo(_fondo, ColorBorde, out v.imgBorde);
            Colocar(v.borde, cx, alturaLuces, tamanoLuz * 1.08f, tamanoLuz * 1.08f);

            v.nucleo = UIFactory.CrearCirculo(_fondo, ColorApagada, out v.imgNucleo);
            Colocar(v.nucleo, cx, alturaLuces, tamanoLuz, tamanoLuz);

            UIFactory.CrearTexto(_fondo, etiqueta, 44f, TextAlignmentOptions.Center, cx - 0.16f, 0.20f, cx + 0.16f, 0.29f);

            // Medidor vertical: sube con la altura de la muñeca y se pone verde al llegar al umbral.
            var fondoMedidor = UIFactory.CrearPanel(_fondo, "Medidor", new Color(1f, 1f, 1f, 0.15f), false);
            UIFactory.Anclar(fondoMedidor, xMedidor, 0.25f, xMedidor + 0.025f, 0.80f);
            v.medidor = UIFactory.CrearPanel(fondoMedidor, "Relleno", ColorMedidor, false);
            v.imgMedidor = v.medidor.GetComponent<Image>();
            UIFactory.Anclar(v.medidor, 0f, 0f, 1f, 0f);
            return v;
        }

        // actualización (solo colores)

        protected override void AntesDeEvaluar(float dt, bool hayCuerpo, PoseFrame frame)
        {
            if (_fondo == null || _ev == null) return;

            PintarLuz(_izq, Mano.Izquierda);
            PintarLuz(_der, Mano.Derecha);

            var p = config.evaluacion;
            bool hayAltura = hayCuerpo && _ev.TieneAltura;
            PintarMedidor(_izq, hayAltura ? _ev.AlturaIzq : float.NegativeInfinity, p);
            PintarMedidor(_der, hayAltura ? _ev.AlturaDer : float.NegativeInfinity, p);
        }

        void PintarLuz(VistaLuz v, Mano lado)
        {
            bool esObjetivo = _ev.Fase != FaseLuces.Esperando && _ev.EsObjetivo(lado);

            Sprite sprite = _spriteApagada;
            Color color = ColorApagada, halo = SinColor;
            if (esObjetivo && _ev.Fase == FaseLuces.LuzEncendida) { sprite = _spriteEncendida; color = ColorEncendida; halo = ColorHaloEncendida; }
            else if (esObjetivo && _ev.Fase == FaseLuces.Acierto) { sprite = _spriteAcierto; color = ColorAcierto; halo = ColorHaloAcierto; }

            if (sprite != null)
            {
                v.imgNucleo.sprite = sprite;
                v.imgNucleo.color = Color.white;
                v.imgHalo.color = SinColor;
                v.imgBorde.color = SinColor;
            }
            else
            {
                v.imgNucleo.sprite = UIFactory.SpriteCirculo();
                v.imgNucleo.color = color;
                v.imgHalo.color = halo;
                v.imgBorde.color = ColorBorde;
            }
        }

        static void PintarMedidor(VistaLuz v, float altura, ParametrosEvaluacion p)
        {
            float t = float.IsNegativeInfinity(altura) ? 0f : Mathf.InverseLerp(p.umbralSecundario, p.umbralPrincipal, altura);
            UIFactory.Anclar(v.medidor, 0f, 0f, 1f, t);
            v.imgMedidor.color = t >= 1f ? ColorAcierto : ColorMedidor;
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
