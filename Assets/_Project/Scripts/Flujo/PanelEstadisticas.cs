using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.Minigames;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Flujo
{
    public class PanelEstadisticas
    {
        const int FilasMaximas = 6;

        readonly GameManager _juego;
        readonly IReadOnlyList<MinigameBase> _minijuegos;
        readonly RectTransform _raiz;
        readonly SelectorDesplegable _selUsuario, _selMinijuego, _selDificultad;
        readonly TMP_Text[] _etiquetas = new TMP_Text[FilasMaximas];
        readonly TMP_Text[] _valores = new TMP_Text[FilasMaximas];
        readonly TMP_Text _mensaje, _nota;
        readonly List<Usuario> _usuarios = new List<Usuario>();

        public RectTransform Raiz { get { return _raiz; } }

        public PanelEstadisticas(Transform padre, GameManager juego, IReadOnlyList<MinigameBase> minijuegos, Action alVolver)
        {
            _juego = juego;
            _minijuegos = minijuegos;

            _raiz = UIFactory.CrearPanel(padre, "PanelEstadisticas", UIFactory.ColorFondo, true);
            UIFactory.CrearTexto(_raiz, "Estadísticas", 72, TextAlignmentOptions.Center, 0.05f, 0.88f, 0.95f, 0.98f);

            var tarjeta = UIFactory.CrearPanel(_raiz, "Tarjeta", new Color(1f, 1f, 1f, 0.06f), false);
            UIFactory.Anclar(tarjeta, 0.04f, 0.15f, 0.96f, 0.665f);

            for (int i = 0; i < FilasMaximas; i++)
            {
                float arriba = 0.645f - i * 0.085f, abajo = arriba - 0.075f;
                _etiquetas[i] = UIFactory.CrearTexto(_raiz, "", 36, TextAlignmentOptions.Left, 0.06f, abajo, 0.40f, arriba);
                _etiquetas[i].color = new Color(1f, 1f, 1f, 0.80f);
                _valores[i] = UIFactory.CrearTexto(_raiz, "", 34, TextAlignmentOptions.Left, 0.42f, abajo, 0.94f, arriba);
            }
            _mensaje = UIFactory.CrearTexto(_raiz, "", 42, TextAlignmentOptions.Center, 0.08f, 0.30f, 0.92f, 0.60f);
            _nota = UIFactory.CrearTexto(_raiz, "", 28, TextAlignmentOptions.Left, 0.30f, 0.04f, 0.96f, 0.14f);
            _nota.color = new Color(1f, 1f, 1f, 0.65f);

            const float margen = 0.04f, hueco = 0.02f;
            float ancho = (1f - 2f * margen - 2f * hueco) / 3f;
            _selUsuario = new SelectorDesplegable(_raiz, "Participante", margen, margen + ancho, 0.69f, 0.795f, AlAbrirLista, Refrescar);
            _selMinijuego = new SelectorDesplegable(_raiz, "Minijuego", margen + ancho + hueco, margen + 2f * ancho + hueco, 0.69f, 0.795f, AlAbrirLista, Refrescar);
            _selDificultad = new SelectorDesplegable(_raiz, "Dificultad", margen + 2f * (ancho + hueco), margen + 3f * ancho + 2f * hueco, 0.69f, 0.795f, AlAbrirLista, Refrescar);

            UIFactory.CrearBoton(_raiz, "Atrás", 36, UIFactory.ColorBotonSecundario, 0.04f, 0.04f, 0.26f, 0.13f, () => alVolver());
        }

        public void Preparar()
        {
            _usuarios.Clear();
            var alias = new List<string>();
            foreach (var u in _juego.Repositorio.Usuarios) { _usuarios.Add(u); alias.Add(u.alias); }

            int inicial = _usuarios.Count > 0 ? 0 : -1;
            var actual = _juego.Sesion.UsuarioActual;
            if (actual != null)
                for (int i = 0; i < _usuarios.Count; i++)
                    if (_usuarios[i].id == actual.id) inicial = i;
            _selUsuario.PonerOpciones(alias, inicial);

            var nombres = new List<string>();
            foreach (var m in _minijuegos) nombres.Add(m.Config.nombreVisible);
            _selMinijuego.PonerOpciones(nombres, nombres.Count > 0 ? 0 : -1);

            var dificultades = new List<string>
            {
                TextoDificultad.Nombre(Dificultad.Facil), TextoDificultad.Nombre(Dificultad.Normal), TextoDificultad.Nombre(Dificultad.Dificil)
            };
            _selDificultad.PonerOpciones(dificultades, (int)_juego.Sesion.Dificultad);

            Refrescar();
        }

        void AlAbrirLista(SelectorDesplegable abierta)
        {
            if (abierta != _selUsuario) _selUsuario.Cerrar();
            if (abierta != _selMinijuego) _selMinijuego.Cerrar();
            if (abierta != _selDificultad) _selDificultad.Cerrar();
        }

        void Refrescar()
        {
            for (int i = 0; i < FilasMaximas; i++) { _etiquetas[i].text = ""; _valores[i].text = ""; }
            _mensaje.text = "";
            _nota.text = "";

            if (_usuarios.Count == 0)
            {
                _mensaje.text = "Todavía no hay participantes registrados.\nCréalos con F1 > Nuevo participante.";
                return;
            }
            if (_minijuegos.Count == 0 || _selUsuario.Indice < 0 || _selMinijuego.Indice < 0)
            {
                _mensaje.text = "No hay datos para mostrar.";
                return;
            }

            Usuario usuario = _usuarios[_selUsuario.Indice];
            MinigameBase minijuego = _minijuegos[_selMinijuego.Indice];
            var dificultad = (Dificultad)_selDificultad.Indice;

            var intentos = CalculadorEstadisticas.Filtrar(_juego.Repositorio.ObtenerResultados(usuario.id), minijuego.NombreEnDatos, dificultad.ToString());
            if (intentos.Count == 0)
            {
                _mensaje.text = usuario.alias + " todavía no tiene intentos de \"" + minijuego.Config.nombreVisible
                              + "\" en dificultad " + TextoDificultad.Nombre(dificultad) + ".";
                return;
            }

            var filas = CalculadorEstadisticas.Filas(minijuego.NombreEnDatos, intentos);
            for (int i = 0; i < filas.Count && i < FilasMaximas; i++)
            {
                _etiquetas[i].text = filas[i].Etiqueta;
                _valores[i].text = filas[i].Valor;
            }

            if (minijuego.NombreEnDatos == "Luces")
                _nota.text = "El tiempo de reacción incluye el retraso de la cámara: sirve para comparar a la misma persona a lo largo del tiempo.";
        }
    }
}
