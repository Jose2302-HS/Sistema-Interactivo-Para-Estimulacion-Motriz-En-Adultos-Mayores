using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EstimulacionMotriz.UI
{
    public class SelectorDesplegable
    {
        public const int OpcionesPorPagina = 5;
        const float AltoFila = 0.075f, Hueco = 0.005f;

        readonly Action<SelectorDesplegable> _alAbrir;
        readonly Action _alCambiar;
        readonly TMP_Text _textoPrincipal;
        readonly RectTransform _bloqueo, _lista;
        readonly Image[] _fondoOpcion = new Image[OpcionesPorPagina];
        readonly TMP_Text[] _textoOpcion = new TMP_Text[OpcionesPorPagina];
        readonly GameObject[] _filaOpcion = new GameObject[OpcionesPorPagina];
        readonly GameObject _btnAnterior, _btnSiguiente;
        readonly TMP_Text _textoCerrar;

        readonly List<string> _opciones = new List<string>();
        int _indice = -1;
        int _pagina;

        public bool Abierta { get; private set; }
        public int Indice { get { return _indice; } }
        public int Cantidad { get { return _opciones.Count; } }

        /// <param name="alAbrir">Se avisa antes de abrir, para que quien lo administra cierre las otras listas.</param>
        /// <param name="alCambiar">Se avisa cuando la persona elige una opción DISTINTA de la actual.</param>
        public SelectorDesplegable(Transform raiz, string etiqueta, float xMin, float xMax, float yMin, float yMax,
                                   Action<SelectorDesplegable> alAbrir, Action alCambiar)
        {
            _alAbrir = alAbrir;
            _alCambiar = alCambiar;

            var rotulo = UIFactory.CrearTexto(raiz, etiqueta, 34, TextAlignmentOptions.Left, xMin, yMax + 0.005f, xMax, yMax + 0.06f);
            rotulo.color = new Color(1f, 1f, 1f, 0.75f);

            var principal = UIFactory.CrearBoton(raiz, "", 40, UIFactory.ColorBoton, xMin, yMin, xMax, yMax, Abrir);
            _textoPrincipal = principal.GetComponentInChildren<TMP_Text>();

            var go = new GameObject("BloqueoLista", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(raiz, false);
            _bloqueo = (RectTransform)go.transform;
            UIFactory.Anclar(_bloqueo, 0f, 0f, 1f, 1f);
            var imgBloqueo = go.GetComponent<Image>();
            imgBloqueo.color = new Color(0f, 0f, 0f, 0.45f);
            var btnBloqueo = go.GetComponent<Button>();
            btnBloqueo.targetGraphic = imgBloqueo;
            btnBloqueo.transition = Selectable.Transition.None;
            btnBloqueo.onClick.AddListener(Cerrar);
            go.SetActive(false);

            var contenedor = new GameObject("ListaOpciones", typeof(RectTransform));
            contenedor.transform.SetParent(raiz, false);
            _lista = (RectTransform)contenedor.transform;
            UIFactory.Anclar(_lista, 0f, 0f, 1f, 1f);

            for (int i = 0; i < OpcionesPorPagina; i++)
            {
                int fila = i;
                float arriba = yMin - Hueco - i * AltoFila;
                var boton = UIFactory.CrearBoton(_lista, "", 38, UIFactory.ColorBotonSecundario, xMin, arriba - AltoFila + Hueco, xMax, arriba,
                                                 () => ElegirFila(fila));
                _filaOpcion[i] = boton.gameObject;
                _fondoOpcion[i] = boton.GetComponent<Image>();
                _textoOpcion[i] = boton.GetComponentInChildren<TMP_Text>();
            }

            float arribaControl = yMin - Hueco - OpcionesPorPagina * AltoFila;
            float abajoControl = arribaControl - AltoFila + Hueco;
            float ancho = xMax - xMin;
            var anterior = UIFactory.CrearBoton(_lista, "Anterior", 30, UIFactory.ColorBotonSecundario,
                                                xMin, abajoControl, xMin + 0.32f * ancho, arribaControl, () => CambiarPagina(-1));
            var cerrar = UIFactory.CrearBoton(_lista, "Cerrar", 30, UIFactory.ColorBoton,
                                              xMin + 0.34f * ancho, abajoControl, xMin + 0.66f * ancho, arribaControl, Cerrar);
            var siguiente = UIFactory.CrearBoton(_lista, "Siguiente", 30, UIFactory.ColorBotonSecundario,
                                                 xMin + 0.68f * ancho, abajoControl, xMax, arribaControl, () => CambiarPagina(+1));
            _btnAnterior = anterior.gameObject;
            _btnSiguiente = siguiente.gameObject;
            _textoCerrar = cerrar.GetComponentInChildren<TMP_Text>();

            _lista.gameObject.SetActive(false);
            RefrescarPrincipal();
        }

        public void PonerOpciones(IList<string> opciones, int seleccionada)
        {
            _opciones.Clear();
            if (opciones != null) _opciones.AddRange(opciones);
            _indice = (seleccionada >= 0 && seleccionada < _opciones.Count) ? seleccionada : -1;
            _pagina = _indice >= 0 ? _indice / OpcionesPorPagina : 0;
            RefrescarPrincipal();
            Cerrar();
        }

        public void Cerrar()
        {
            Abierta = false;
            _bloqueo.gameObject.SetActive(false);
            _lista.gameObject.SetActive(false);
        }

        void Abrir()
        {
            if (_opciones.Count == 0) return;
            if (_alAbrir != null) _alAbrir(this);

            Abierta = true;
            _bloqueo.gameObject.SetActive(true);
            _lista.gameObject.SetActive(true);
            _bloqueo.SetAsLastSibling();   
            _lista.SetAsLastSibling();   
            RefrescarLista();
        }

        void ElegirFila(int fila)
        {
            int indice = _pagina * OpcionesPorPagina + fila;
            if (indice < 0 || indice >= _opciones.Count) return;

            bool cambio = indice != _indice;
            _indice = indice;
            RefrescarPrincipal();
            Cerrar();
            if (cambio && _alCambiar != null) _alCambiar();
        }

        void CambiarPagina(int delta)
        {
            _pagina = Mathf.Clamp(_pagina + delta, 0, Paginas() - 1);
            RefrescarLista();
        }

        int Paginas() { return Mathf.Max(1, Mathf.CeilToInt(_opciones.Count / (float)OpcionesPorPagina)); }

        void RefrescarPrincipal()
        {
            string elegida = _indice >= 0 && _indice < _opciones.Count ? _opciones[_indice] : "(ninguno)";
            _textoPrincipal.text = "<b>" + elegida + "</b>\n<size=55%>toca para cambiar</size>";
        }

        void RefrescarLista()
        {
            for (int i = 0; i < OpcionesPorPagina; i++)
            {
                int indice = _pagina * OpcionesPorPagina + i;
                bool hay = indice < _opciones.Count;
                _filaOpcion[i].SetActive(hay);
                if (!hay) continue;
                _textoOpcion[i].text = _opciones[indice];
                _fondoOpcion[i].color = indice == _indice ? UIFactory.ColorBotonOk : UIFactory.ColorBotonSecundario;
            }

            int paginas = Paginas();
            _btnAnterior.SetActive(_pagina > 0);
            _btnSiguiente.SetActive(_pagina < paginas - 1);
            _textoCerrar.text = paginas > 1 ? "Cerrar  " + (_pagina + 1) + "/" + paginas : "Cerrar";
        }
    }
}
