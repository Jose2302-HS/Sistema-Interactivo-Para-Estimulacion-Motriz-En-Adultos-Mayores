using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Flujo
{
    public class PanelSeleccionUsuario
    {
        const int PorPagina = 6;

        readonly GameManager _juego;
        readonly Action _alTerminar, _alIrAlFormulario, _alVolverALaLista;
        readonly RectTransform _raizLista, _raizFormulario;

        // lista
        readonly GameObject[] _botonesUsuario = new GameObject[PorPagina];
        readonly TMP_Text[] _textosUsuario = new TMP_Text[PorPagina];
        readonly GameObject _btnAnterior, _btnSiguiente;
        readonly TMP_Text _textoPagina, _textoVacio;
        readonly List<Usuario> _usuarios = new List<Usuario>();
        int _pagina;

        // formulario
        readonly CampoTexto _campo;
        readonly Image[] _imagenRango = new Image[ReglasParticipante.Rangos.Length];
        readonly TMP_Text _mensaje;
        int _rangoElegido = -1;

        public RectTransform RaizLista { get { return _raizLista; } }
        public RectTransform RaizFormulario { get { return _raizFormulario; } }

        public PanelSeleccionUsuario(Transform padre, GameManager juego, Action alIrAlFormulario, Action alVolverALaLista,
                                     Action alTerminar, Func<bool> interfazBloqueada)
        {
            _juego = juego;
            _alIrAlFormulario = alIrAlFormulario;
            _alVolverALaLista = alVolverALaLista;
            _alTerminar = alTerminar;

            _raizLista = UIFactory.CrearPanel(padre, "PanelElegirUsuario", UIFactory.ColorFondo, true);
            UIFactory.CrearTexto(_raizLista, "¿Quién va a jugar?", 84, TextAlignmentOptions.Center, 0.05f, 0.85f, 0.95f, 0.98f);
            var sub = UIFactory.CrearTexto(_raizLista, "Toca tu nombre para empezar", 40, TextAlignmentOptions.Center, 0.05f, 0.78f, 0.95f, 0.85f);
            sub.color = new Color(1f, 1f, 1f, 0.75f);

            const float margen = 0.05f, hueco = 0.03f;
            float ancho = (1f - 2f * margen - hueco) / 2f;
            for (int i = 0; i < PorPagina; i++)
            {
                int casilla = i;
                float x0 = margen + (i % 2) * (ancho + hueco);
                float arriba = 0.76f - (i / 2) * 0.16f;
                var boton = UIFactory.CrearBoton(_raizLista, "", 46, UIFactory.ColorBoton, x0, arriba - 0.14f, x0 + ancho, arriba,
                                                 () => ElegirDeLaLista(casilla));
                _botonesUsuario[i] = boton.gameObject;
                _textosUsuario[i] = boton.GetComponentInChildren<TMP_Text>();
            }

            _textoVacio = UIFactory.CrearTexto(_raizLista, "", 46, TextAlignmentOptions.Center, 0.10f, 0.42f, 0.90f, 0.72f);
            _textoPagina = UIFactory.CrearTexto(_raizLista, "", 30, TextAlignmentOptions.Center, 0.30f, 0.225f, 0.70f, 0.285f);
            _textoPagina.color = new Color(1f, 1f, 1f, 0.65f);

            _btnAnterior = UIFactory.CrearBoton(_raizLista, "Anterior", 36, UIFactory.ColorBotonSecundario,
                                                0.05f, 0.06f, 0.25f, 0.20f, () => CambiarPagina(-1)).gameObject;
            _btnSiguiente = UIFactory.CrearBoton(_raizLista, "Siguiente", 36, UIFactory.ColorBotonSecundario,
                                                 0.75f, 0.06f, 0.95f, 0.20f, () => CambiarPagina(+1)).gameObject;
            UIFactory.CrearBoton(_raizLista, "<b>Nuevo participante</b>\n<size=55%>Si es tu primera vez</size>", 56, UIFactory.ColorBotonOk,
                                 0.30f, 0.06f, 0.70f, 0.22f, () => _alIrAlFormulario());

            _raizFormulario = UIFactory.CrearPanel(padre, "PanelNuevoUsuario", UIFactory.ColorFondo, true);
            UIFactory.CrearTexto(_raizFormulario, "Nuevo participante", 84, TextAlignmentOptions.Center, 0.05f, 0.85f, 0.95f, 0.98f);
            var nota = UIFactory.CrearTexto(_raizFormulario, "Usa un alias, no el nombre completo", 40, TextAlignmentOptions.Center, 0.05f, 0.78f, 0.95f, 0.85f);
            nota.color = new Color(1f, 1f, 1f, 0.75f);

            var etiquetaAlias = UIFactory.CrearTexto(_raizFormulario, "Alias", 38, TextAlignmentOptions.Left, 0.10f, 0.69f, 0.90f, 0.75f);
            etiquetaAlias.color = new Color(1f, 1f, 1f, 0.85f);
            _campo = CampoTexto.Crear(_raizFormulario, "Escribe un alias", 54, 0.10f, 0.57f, 0.90f, 0.68f);
            _campo.bloqueado = interfazBloqueada;
            _campo.alConfirmar = Guardar;

            var etiquetaRango = UIFactory.CrearTexto(_raizFormulario, "Rango de edad", 38, TextAlignmentOptions.Left, 0.10f, 0.49f, 0.90f, 0.55f);
            etiquetaRango.color = new Color(1f, 1f, 1f, 0.85f);
            const float huecoRango = 0.01f;
            float anchoRango = (0.90f - huecoRango * (ReglasParticipante.Rangos.Length - 1)) / ReglasParticipante.Rangos.Length;
            for (int i = 0; i < ReglasParticipante.Rangos.Length; i++)
            {
                int indice = i;
                float x0 = 0.05f + i * (anchoRango + huecoRango);
                string texto = ReglasParticipante.Rangos[i] == "n/d" ? "No indicar" : ReglasParticipante.Rangos[i];
                var boton = UIFactory.CrearBoton(_raizFormulario, texto, 40, UIFactory.ColorBotonSecundario,
                                                 x0, 0.36f, x0 + anchoRango, 0.47f, () => ElegirRango(indice));
                _imagenRango[i] = boton.GetComponent<Image>();
            }

            _mensaje = UIFactory.CrearTexto(_raizFormulario, "", 38, TextAlignmentOptions.Center, 0.10f, 0.26f, 0.90f, 0.34f);
            _mensaje.color = new Color(1f, 0.92f, 0.5f, 1f);

            UIFactory.CrearBoton(_raizFormulario, "Atrás", 36, UIFactory.ColorBotonSecundario, 0.05f, 0.05f, 0.25f, 0.20f, () => _alVolverALaLista());
            UIFactory.CrearBoton(_raizFormulario, "<b>Guardar</b>", 60, UIFactory.ColorBotonOk, 0.35f, 0.05f, 0.65f, 0.22f, Guardar);
        }

        // lista

        public void PrepararLista()
        {
            _usuarios.Clear();
            foreach (var u in _juego.Repositorio.Usuarios) _usuarios.Add(u);
            ReglasParticipante.Ordenar(_usuarios);
            _pagina = 0;
            RefrescarLista();
        }

        void RefrescarLista()
        {
            int paginas = ReglasParticipante.Paginas(_usuarios.Count, PorPagina);
            _pagina = Mathf.Clamp(_pagina, 0, paginas - 1);

            for (int i = 0; i < PorPagina; i++)
            {
                int indice = _pagina * PorPagina + i;
                bool hay = indice < _usuarios.Count;
                _botonesUsuario[i].SetActive(hay);
                if (!hay) continue;

                string rango = ReglasParticipante.TextoRango(_usuarios[indice].rangoEdad);
                _textosUsuario[i].text = "<b>" + _usuarios[indice].alias + "</b>" + (rango.Length > 0 ? "\n<size=60%>" + rango + "</size>" : "");
            }

            _textoVacio.text = _usuarios.Count == 0 ? "Todavía no hay participantes registrados.\nCrea el primero con el botón verde." : "";
            _btnAnterior.SetActive(_pagina > 0);
            _btnSiguiente.SetActive(_pagina < paginas - 1);
            _textoPagina.text = paginas > 1 ? "Página " + (_pagina + 1) + " de " + paginas : "";
        }

        void CambiarPagina(int delta)
        {
            _pagina += delta;
            RefrescarLista();
        }

        void ElegirDeLaLista(int casilla)
        {
            int indice = _pagina * PorPagina + casilla;
            if (indice < 0 || indice >= _usuarios.Count) return;
            Elegir(_usuarios[indice]);
        }

        // formulario

        public void PrepararFormulario()
        {
            _campo.Vaciar();
            _rangoElegido = -1;
            _mensaje.text = "";
            PintarRangos();
        }

        void ElegirRango(int indice)
        {
            _rangoElegido = indice;
            PintarRangos();
        }

        void PintarRangos()
        {
            for (int i = 0; i < _imagenRango.Length; i++)
                _imagenRango[i].color = i == _rangoElegido ? UIFactory.ColorBotonOk : UIFactory.ColorBotonSecundario;
        }

        void Guardar()
        {
            string alias = ReglasParticipante.Limpiar(_campo.Valor);
            var repo = _juego.Repositorio;

            string aviso = ReglasParticipante.Validar(alias, _rangoElegido, alias.Length > 0 && repo.ExisteAlias(alias));
            if (aviso != null) { _mensaje.text = aviso; return; }

            var usuario = repo.CrearUsuario(alias, ReglasParticipante.Rangos[_rangoElegido]);
            if (usuario == null) { _mensaje.text = "No se pudo crear el participante."; return; }
            Elegir(usuario);
        }

        // común
        void Elegir(Usuario usuario)
        {
            _juego.Sesion.SeleccionarUsuario(usuario);
            _juego.Escala.Reiniciar();
            _alTerminar();
        }
    }
}
