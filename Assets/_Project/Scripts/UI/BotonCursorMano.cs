using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EstimulacionMotriz.UI
{
    public class BotonCursorMano
    {
        static readonly Color ColorDesactivado = new Color(0.20f, 0.27f, 0.40f, 1f);

        readonly Image _fondo;
        readonly TMP_Text _texto;
        bool _tieneEstado, _ultimo;

        public BotonCursorMano(Transform padre, Sprite icono, float ancho, float alto, float margen, UnityAction alHacerClic)
        {
            var go = new GameObject("BotonCursorMano", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(ancho, alto);
            rt.anchoredPosition = new Vector2(margen, -margen);

            _fondo = go.GetComponent<Image>();
            _fondo.color = ColorDesactivado;

            var boton = go.GetComponent<Button>();
            boton.targetGraphic = _fondo;
            var colores = boton.colors;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(0.88f, 0.94f, 1f, 1f);
            colores.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
            boton.colors = colores;
            boton.onClick.AddListener(alHacerClic);

            float lado = alto * 0.70f;
            float margenIcono = (alto - lado) * 0.5f;
            float iconoXMin = margenIcono / ancho;
            float iconoXMax = (margenIcono + lado) / ancho;

            var iconoGo = new GameObject("Icono", typeof(RectTransform), typeof(Image));
            iconoGo.transform.SetParent(go.transform, false);
            UIFactory.Anclar((RectTransform)iconoGo.transform, iconoXMin, 0.15f, iconoXMax, 0.85f);
            var imagenIcono = iconoGo.GetComponent<Image>();
            imagenIcono.sprite = icono;
            imagenIcono.preserveAspect = true;
            imagenIcono.raycastTarget = false;

            _texto = UIFactory.CrearTexto(go.transform, "<b>Cursor de mano</b>", 38, TextAlignmentOptions.Left,
                                          iconoXMax + 0.02f, 0.05f, 0.97f, 0.95f);
        }

        public void Actualizar(bool activado)
        {
            if (_tieneEstado && _ultimo == activado) return;
            _tieneEstado = true;
            _ultimo = activado;

            _fondo.color = activado ? UIFactory.ColorBotonOk : ColorDesactivado;
            _texto.text = "<b>Cursor de mano</b>\n<size=75%>" + (activado ? "Activado" : "Desactivado") + "</size>";
        }
    }
}
