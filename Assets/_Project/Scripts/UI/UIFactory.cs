using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using EstimulacionMotriz.Interaccion;

namespace EstimulacionMotriz.UI
{
    public static class UIFactory
    {
        public static readonly Color ColorFondo = new Color(0.05f, 0.10f, 0.20f, 0.97f);
        public static readonly Color ColorBanda = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color ColorBoton = new Color(0.12f, 0.42f, 0.78f, 1f);
        public static readonly Color ColorBotonOk = new Color(0.10f, 0.60f, 0.30f, 1f);
        public static readonly Color ColorBotonSecundario = new Color(0.30f, 0.30f, 0.36f, 1f);
        public static readonly Color ColorBarraFondo = new Color(1f, 1f, 1f, 0.25f);
        public static readonly Color ColorBarraRelleno = new Color(0.30f, 0.85f, 0.45f, 1f);

        public static Canvas CrearCanvas(string nombre, int orden)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = orden;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform CrearPanel(Transform padre, string nombre, Color color, bool bloqueaClics)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            Anclar(rt, 0f, 0f, 1f, 1f);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = bloqueaClics;
            return rt;
        }

        public static void Anclar(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static TMP_Text CrearTexto(Transform padre, string texto, float tamano, TextAlignmentOptions alineacion,
                                          float xMin, float yMin, float xMax, float yMax)
        {
            var go = new GameObject("Texto", typeof(RectTransform));
            go.transform.SetParent(padre, false);
            Anclar((RectTransform)go.transform, xMin, yMin, xMax, yMax);

            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = texto;
            t.fontSize = tamano;
            t.alignment = alineacion;
            t.color = Color.white;
            t.enableWordWrapping = true;
            t.raycastTarget = false;
            return t;
        }

        public static Button CrearBoton(Transform padre, string texto, float tamanoTexto, Color color,
                                        float xMin, float yMin, float xMax, float yMax, UnityAction alHacerClic)
        {
            var go = new GameObject("Boton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            Anclar((RectTransform)go.transform, xMin, yMin, xMax, yMax);

            var img = go.GetComponent<Image>();
            img.color = color;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colores = btn.colors;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(0.88f, 0.94f, 1f, 1f);
            colores.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
            btn.colors = colores;
            btn.onClick.AddListener(alHacerClic);

            var relleno = new GameObject("RellenoPermanencia", typeof(RectTransform), typeof(Image));
            relleno.transform.SetParent(go.transform, false);
            var imgRelleno = relleno.GetComponent<Image>();
            imgRelleno.color = new Color(1f, 1f, 1f, 0.30f);
            imgRelleno.raycastTarget = false;
            var rtRelleno = (RectTransform)relleno.transform;
            PonerBarra(rtRelleno, 0f);
            go.AddComponent<DwellButton>().AsignarRelleno(rtRelleno);

            CrearTexto(go.transform, texto, tamanoTexto, TextAlignmentOptions.Center, 0.03f, 0.03f, 0.97f, 0.97f);
            return btn;
        }

        public static Button CrearBotonIcono(Transform padre, Sprite icono, Color color, float tamano, float margen,
                                             UnityAction alHacerClic)
        {
            return CrearBotonIcono(padre, icono, color, tamano, margen, margen, alHacerClic);
        }

        public static Button CrearBotonIcono(Transform padre, Sprite icono, Color color, float tamano,
                                             float margenDerecho, float margenSuperior, UnityAction alHacerClic)
        {
            var go = new GameObject("BotonIcono", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(tamano, tamano);
            rt.anchoredPosition = new Vector2(-margenDerecho, -margenSuperior);

            var img = go.GetComponent<Image>();
            img.color = color;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colores = btn.colors;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(0.88f, 0.94f, 1f, 1f);
            colores.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
            btn.colors = colores;
            btn.onClick.AddListener(alHacerClic);

            var iconoGo = new GameObject("Icono", typeof(RectTransform), typeof(Image));
            iconoGo.transform.SetParent(go.transform, false);
            Anclar((RectTransform)iconoGo.transform, 0.15f, 0.15f, 0.85f, 0.85f);
            var imgIcono = iconoGo.GetComponent<Image>();
            imgIcono.sprite = icono;
            imgIcono.preserveAspect = true;
            imgIcono.raycastTarget = false;

            return btn;
        }

        public static RectTransform CrearBarra(Transform padre, float xMin, float yMin, float xMax, float yMax)
        {
            var contenedor = CrearPanel(padre, "Barra", ColorBarraFondo, false);
            Anclar(contenedor, xMin, yMin, xMax, yMax);

            var go = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(contenedor, false);
            var img = go.GetComponent<Image>();
            img.color = ColorBarraRelleno;
            img.raycastTarget = false;

            var relleno = (RectTransform)go.transform;
            PonerBarra(relleno, 0f);
            return relleno;
        }

        public static void PonerBarra(RectTransform relleno, float progreso)
        {
            relleno.anchorMin = Vector2.zero;
            relleno.anchorMax = new Vector2(Mathf.Clamp01(progreso), 1f);
            relleno.offsetMin = Vector2.zero;
            relleno.offsetMax = Vector2.zero;
        }

        static Sprite _circulo;

        public static Sprite SpriteCirculo()
        {
            if (_circulo != null) return _circulo;

            const int res = 128;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float centro = (res - 1) * 0.5f;
            float radio = res * 0.5f - 1f;
            var pixeles = new Color32[res * res];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float dx = x - centro, dy = y - centro;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radio - d + 0.5f);  
                    pixeles[y * res + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixeles);
            tex.Apply();

            _circulo = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), 100f);
            return _circulo;
        }

        public static RectTransform CrearCirculo(Transform padre, Color color, out Image imagen)
        {
            var go = new GameObject("Circulo", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            imagen = go.GetComponent<Image>();
            imagen.sprite = SpriteCirculo();
            imagen.color = color;
            imagen.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
