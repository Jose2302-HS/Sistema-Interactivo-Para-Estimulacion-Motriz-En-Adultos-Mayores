using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using EstimulacionMotriz.Interaccion;

namespace EstimulacionMotriz.UI
{
    public static class BotonIconoTexto
    {
        public static Button CrearArribaIzquierda(Transform padre, Sprite icono, string texto, Color color,
                                                  float ancho, float alto, float margenIzquierdo, float margenSuperior,
                                                  UnityAction alHacerClic, bool conPermanencia)
        {
            var go = new GameObject("BotonIconoTexto", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(ancho, alto);
            rt.anchoredPosition = new Vector2(margenIzquierdo, -margenSuperior);

            var fondo = go.GetComponent<Image>();
            fondo.color = color;

            var boton = go.GetComponent<Button>();
            boton.targetGraphic = fondo;
            var colores = boton.colors;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(0.88f, 0.94f, 1f, 1f);
            colores.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
            boton.colors = colores;
            boton.onClick.AddListener(alHacerClic);

            if (conPermanencia)
            {
                var relleno = new GameObject("RellenoPermanencia", typeof(RectTransform), typeof(Image));
                relleno.transform.SetParent(go.transform, false);
                var imagenRelleno = relleno.GetComponent<Image>();
                imagenRelleno.color = new Color(1f, 1f, 1f, 0.30f);
                imagenRelleno.raycastTarget = false;
                var rtRelleno = (RectTransform)relleno.transform;
                UIFactory.PonerBarra(rtRelleno, 0f);
                go.AddComponent<DwellButton>().AsignarRelleno(rtRelleno);
            }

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

            UIFactory.CrearTexto(go.transform, texto, 38, TextAlignmentOptions.Left, iconoXMax + 0.02f, 0.05f, 0.97f, 0.95f);
            return boton;
        }
    }
}
