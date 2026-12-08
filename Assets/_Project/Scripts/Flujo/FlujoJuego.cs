using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.Interaccion;
using EstimulacionMotriz.Minigames;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Flujo
{
    public class FlujoJuego : MonoBehaviour
    {
        enum Estado { Menu, Dificultad, Estadisticas, Instrucciones, Videos, Calibrando, Jugando, Descanso, Resultados, ElegirUsuario, NuevoUsuario }

        class ResultadoSesion
        {
            public string nombre;
            public ResultadoMinijuego resultado;
        }

        [Header("Sesión guiada (valores provisionales)")]
        [Tooltip("Segundos que se muestran las instrucciones antes de que la actividad empiece sola.")]
        [SerializeField] float segundosLectura = 8f;
        [Tooltip("Segundos de descanso entre una actividad y la siguiente.")]
        [SerializeField] float segundosDescanso = 10f;

        [Header("Inicio")]
        [Tooltip("Al abrir el juego, pedir elegir un participante (o crear uno) antes de mostrar el menú. Desmárcalo para ir directo al menú, p. ej. mientras desarrollas.")]
        [SerializeField] bool pedirParticipanteAlIniciar = true;

        const string TextoBotonVideos = "Ver cómo se hace";

        const string TextoBotonCambiarUsuario = "<b>Cambiar usuario</b>";
        static readonly Color ColorBotonVideos = new Color(0.42f, 0.30f, 0.72f, 1f);
        static readonly Color ColorCambiarMano = new Color(0.85f, 0.52f, 0.10f, 1f);
        static readonly Color ColorBotonAjustes = new Color(0.20f, 0.27f, 0.40f, 1f);
        const float TamanoBotonAjustes = 120f;   
        const float MargenBotonAjustes = 24f;
        const float AnchoBotonCursor = 440f;     
        static readonly Color[] ColorDificultad =
        {
            new Color(0.10f, 0.60f, 0.30f, 1f),
            new Color(0.12f, 0.42f, 0.78f, 1f),
            new Color(0.80f, 0.42f, 0.10f, 1f)
        };
        static readonly Color ColorBotonSalir = new Color(0.10f, 0.12f, 0.18f, 1f);   
        const float SeparacionBotonesIcono = 16f;
        static readonly Color ColorBotonEstadisticas = new Color(0.10f, 0.12f, 0.18f, 1f);   

        GameManager _juego;
        readonly List<MinigameBase> _minijuegos = new List<MinigameBase>();
        readonly List<MinigameBase> _plan = new List<MinigameBase>();
        readonly List<ResultadoSesion> _resultados = new List<ResultadoSesion>();
        MinigameBase _actual;
        CursorMano _cursor;
        PanelOperador _panelOperador;
        Estado _estado;

        bool _guiada;
        int _indicePlan;
        float _cuenta;
        int _segundoMostrado = -1;
        bool _bloqueada;

        RectTransform _pMenu, _pDificultad, _pInstrucciones, _pCalibracion, _pHud, _pDescanso, _pResultados;
        TMP_Text _tParticipante;
        TMP_Text _tInstPaso, _tInstTitulo, _tInstCuerpo, _tInstMano, _tInstCuenta;
        TMP_Text _tCalibracion, _tHud, _tDescTitulo, _tDescCuerpo, _tDescCuenta, _tResTitulo, _tResDetalle;
        RectTransform _barraCalibracion, _barraHud, _contenedorVista, _bloqueador;
        GameObject _btnCambiarMano;
        PanelEstadisticas _panelEstadisticas;
        PanelVideosInstruccion _panelVideos;
        PanelSeleccionUsuario _panelUsuarios;
        BotonCursorMano _botonCursor;        
        BotonCursorMano _botonCursorMenu;    
        GameObject _btnVerVideos;
        bool _cuentaCancelada;   
        GameObject _filaDificultad;
        Image[] _imgDificultad;
        float _progresoHud, _progresoHudObjetivo;
        const float VelocidadBarraHud = 0.4f;   

        void Start()
        {
            _juego = GameManager.ObtenerOCrear();
            AsegurarEventSystem();
            DescubrirMinijuegos();
            ConstruirUI();
            _juego.Sesion.Cambio += RefrescarSesion;
            _panelOperador = GetComponent<PanelOperador>();
            if (_panelOperador == null) _panelOperador = gameObject.AddComponent<PanelOperador>();
            _cursor = GetComponent<CursorMano>();
            if (_cursor == null) _cursor = gameObject.AddComponent<CursorMano>();

            if (pedirParticipanteAlIniciar) MostrarListaDeUsuarios();
            else IrA(Estado.Menu);
        }

        void OnDestroy()
        {
            Desuscribir();
            if (_juego != null && _juego.Sesion != null) _juego.Sesion.Cambio -= RefrescarSesion;
        }

        public bool EnActividad =>
            _estado == Estado.Calibrando || _estado == Estado.Jugando
            || (_guiada && (_estado == Estado.Instrucciones || _estado == Estado.Descanso));

        public void BloquearInterfaz(bool bloquear)
        {
            _bloqueada = bloquear;
            if (_bloqueador != null) _bloqueador.gameObject.SetActive(bloquear);
            if (_cursor != null) _cursor.Bloqueado = bloquear;
        }

        // descubrimiento

        void DescubrirMinijuegos()
        {
            _minijuegos.Clear();
            foreach (var m in FindObjectsOfType<MinigameBase>())   
            {
                if (m.Config != null) _minijuegos.Add(m);
                else Debug.LogWarning("FlujoJuego: '" + m.name + "' no tiene Config asignado y se omite.");
            }
            _minijuegos.Sort((a, b) => a.Config.orden.CompareTo(b.Config.orden));
            if (_minijuegos.Count == 0)
                Debug.LogWarning("FlujoJuego: no se encontró ningún minijuego con Config asignado.");
        }

        static void AsegurarEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        // interfaz

        void ConstruirUI()
        {
            var canvas = UIFactory.CrearCanvas("FlujoCanvas", 20);
            canvas.transform.SetParent(transform, false);
            var raiz = canvas.transform;

            _pMenu = UIFactory.CrearPanel(raiz, "PanelMenu", UIFactory.ColorFondo, true);
            UIFactory.CrearTexto(_pMenu, "Estimulación motriz", 84, TextAlignmentOptions.Center, 0.05f, 0.85f, 0.95f, 0.98f);
            _tParticipante = UIFactory.CrearTexto(_pMenu, "", 40, TextAlignmentOptions.Center, 0.05f, 0.78f, 0.95f, 0.85f);
            _tParticipante.color = new Color(1f, 0.92f, 0.5f, 1f);

            UIFactory.CrearBoton(_pMenu, "<b>Sesión guiada</b>\n<size=60%>Todas las actividades, una tras otra</size>",
                                 72, UIFactory.ColorBotonOk, 0.15f, 0.51f, 0.85f, 0.72f, IniciarGuiada);

            var o = UIFactory.CrearTexto(_pMenu, "O elige una sola actividad", 40, TextAlignmentOptions.Center, 0.05f, 0.42f, 0.95f, 0.49f);
            o.color = new Color(1f, 1f, 1f, 0.75f);

            int n = Mathf.Max(1, _minijuegos.Count);
            const float margen = 0.05f, hueco = 0.03f;
            float ancho = (1f - 2f * margen - hueco * (n - 1)) / n;
            for (int i = 0; i < _minijuegos.Count; i++)
            {
                var m = _minijuegos[i];
                var c = m.Config;
                float x0 = margen + i * (ancho + hueco);
                string texto = "<b>" + c.nombreVisible + "</b>\n\n<size=70%>" + c.descripcionCorta + "</size>";
                UIFactory.CrearBoton(_pMenu, texto, 46, UIFactory.ColorBoton, x0, 0.14f, x0 + ancho, 0.40f, () => Seleccionar(m));
            }

            // Botón de ajustes 
            UIFactory.CrearBotonIcono(_pMenu, IconoAjustes.Obtener(), ColorBotonAjustes,
                                      TamanoBotonAjustes, MargenBotonAjustes, AbrirPanelOperador);

            // Botón de estadísticas
            UIFactory.CrearBotonIcono(_pMenu, IconoEstadisticas.Obtener(), ColorBotonEstadisticas, TamanoBotonAjustes,
                                      MargenBotonAjustes + TamanoBotonAjustes + SeparacionBotonesIcono,
                                      MargenBotonAjustes, AbrirEstadisticas);

            // Botón de salir
            UIFactory.CrearBotonIcono(_pMenu, IconoCerrar.Obtener(), ColorBotonSalir, TamanoBotonAjustes,
                                      MargenBotonAjustes + 2f * (TamanoBotonAjustes + SeparacionBotonesIcono),
                                      MargenBotonAjustes, PedirSalir);

            // Arriba a la izquierda
            _botonCursorMenu = new BotonCursorMano(_pMenu, IconoGestoMano.Obtener(), AnchoBotonCursor,
                                                   TamanoBotonAjustes, MargenBotonAjustes, AlternarCursorDeMano);

            // Debajo del cursor de mano
            BotonIconoTexto.CrearArribaIzquierda(_pMenu, IconoCambiarUsuario.Obtener(), TextoBotonCambiarUsuario, ColorCambiarMano,
                                                 AnchoBotonCursor, TamanoBotonAjustes, MargenBotonAjustes,
                                                 MargenBotonAjustes + TamanoBotonAjustes + SeparacionBotonesIcono,
                                                 MostrarListaDeUsuarios, true);

            _panelEstadisticas = new PanelEstadisticas(raiz, _juego, _minijuegos, Cancelar);

            // Pantallas de participante
            _panelUsuarios = new PanelSeleccionUsuario(raiz, _juego, MostrarFormularioDeUsuario, MostrarListaDeUsuarios,
                                                       TerminarEleccionDeUsuario, () => _bloqueada);

            // Arriba a la izquierda: activa o desactiva el cursor de mano. Solo se pulsa con el mouse
            _botonCursor = new BotonCursorMano(_panelUsuarios.RaizLista, IconoGestoMano.Obtener(), AnchoBotonCursor,
                                               TamanoBotonAjustes, MargenBotonAjustes, AlternarCursorDeMano);

            // Arriba a la derecha: salir del juego.
            UIFactory.CrearBotonIcono(_panelUsuarios.RaizLista, IconoCerrar.Obtener(), ColorBotonSalir, TamanoBotonAjustes,
                                      MargenBotonAjustes, PedirSalir);

            // Elegir la dificultad
            _pDificultad = UIFactory.CrearPanel(raiz, "PanelDificultad", UIFactory.ColorFondo, true);
            UIFactory.CrearTexto(_pDificultad, "Elige la dificultad que tendrán los minijuegos", 64,
                                 TextAlignmentOptions.Center, 0.05f, 0.76f, 0.95f, 0.95f);
            var subDif = UIFactory.CrearTexto(_pDificultad, "Será la misma en todas las actividades de la sesión", 38,
                                              TextAlignmentOptions.Center, 0.05f, 0.68f, 0.95f, 0.76f);
            subDif.color = new Color(1f, 1f, 1f, 0.75f);

            const float margenDif = 0.05f, huecoDif = 0.03f;
            float anchoDif = (1f - 2f * margenDif - 2f * huecoDif) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var dif = (Dificultad)i;
                float x0 = margenDif + i * (anchoDif + huecoDif);
                string textoDif = "<b>" + TextoDificultad.Nombre(dif) + "</b>\n\n<size=55%>" + DescripcionDificultad(dif) + "</size>";
                UIFactory.CrearBoton(_pDificultad, textoDif, 62, ColorDificultad[i], x0, 0.22f, x0 + anchoDif, 0.62f,
                                     () => ElegirDificultadGuiada(dif));
            }
            UIFactory.CrearBoton(_pDificultad, "Atrás", 36, UIFactory.ColorBotonSecundario, 0.04f, 0.04f, 0.26f, 0.17f, Cancelar);

            // Instrucciones
            _pInstrucciones = UIFactory.CrearPanel(raiz, "PanelInstrucciones", UIFactory.ColorFondo, true);
            _tInstPaso = UIFactory.CrearTexto(_pInstrucciones, "", 36, TextAlignmentOptions.Center, 0.05f, 0.92f, 0.95f, 0.99f);
            _tInstPaso.color = new Color(1f, 1f, 1f, 0.7f);
            _tInstTitulo = UIFactory.CrearTexto(_pInstrucciones, "", 72, TextAlignmentOptions.Center, 0.05f, 0.78f, 0.95f, 0.92f);
            _tInstCuerpo = UIFactory.CrearTexto(_pInstrucciones, "", 46, TextAlignmentOptions.Top, 0.10f, 0.45f, 0.90f, 0.77f);
            _tInstMano = UIFactory.CrearTexto(_pInstrucciones, "", 36, TextAlignmentOptions.Center, 0.10f, 0.39f, 0.90f, 0.45f);
            _tInstMano.color = new Color(1f, 0.92f, 0.5f, 1f);
            _tInstCuenta = UIFactory.CrearTexto(_pInstrucciones, "", 34, TextAlignmentOptions.Center, 0.10f, 0.245f, 0.90f, 0.29f);
            _tInstCuenta.color = new Color(0.55f, 0.95f, 0.65f, 1f);
            UIFactory.CrearBoton(_pInstrucciones, "Comenzar", 60, UIFactory.ColorBotonOk, 0.30f, 0.08f, 0.70f, 0.24f, Comenzar);
            UIFactory.CrearBoton(_pInstrucciones, "Atrás", 36, UIFactory.ColorBotonSecundario, 0.04f, 0.04f, 0.26f, 0.17f, Cancelar);
            _btnCambiarMano = UIFactory.CrearBoton(_pInstrucciones, "Cambiar mano", 36, ColorCambiarMano,
                                                   0.74f, 0.04f, 0.96f, 0.17f, CambiarMano).gameObject;

            // Selector de dificultad
            var fila = new GameObject("FilaDificultad", typeof(RectTransform));
            fila.transform.SetParent(_pInstrucciones, false);
            UIFactory.Anclar((RectTransform)fila.transform, 0.25f, 0.295f, 0.75f, 0.385f);
            _filaDificultad = fila;
            _imgDificultad = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var d = (Dificultad)i;
                var boton = UIFactory.CrearBoton((RectTransform)fila.transform, TextoDificultad.Nombre(d), 34, UIFactory.ColorBotonSecundario,
                                                 i / 3f + 0.01f, 0f, (i + 1) / 3f - 0.01f, 1f, () => _juego.Sesion.CambiarDificultad(d));
                _imgDificultad[i] = boton.GetComponent<Image>();
            }
            _filaDificultad.SetActive(false);

            // Botón que abre los videos en bucle
            _btnVerVideos = UIFactory.CrearBoton(_pInstrucciones, TextoBotonVideos, 34, ColorBotonVideos,
                                                 0.78f, 0.295f, 0.96f, 0.385f, AbrirVideos).gameObject;
            _btnVerVideos.SetActive(false);
            _panelVideos = new PanelVideosInstruccion(raiz, CerrarVideos);

            // Calibración
            _pCalibracion = UIFactory.CrearPanel(raiz, "PanelCalibracion", new Color(0f, 0f, 0f, 0.55f), true);
            _tCalibracion = UIFactory.CrearTexto(_pCalibracion, "", 60, TextAlignmentOptions.Center, 0.10f, 0.52f, 0.90f, 0.72f);
            _barraCalibracion = UIFactory.CrearBarra(_pCalibracion, 0.20f, 0.42f, 0.80f, 0.48f);
            UIFactory.CrearBoton(_pCalibracion, "Atrás", 36, UIFactory.ColorBotonSecundario, 0.04f, 0.04f, 0.26f, 0.17f, Cancelar);

            // HUD durante el juego 
            _pHud = UIFactory.CrearPanel(raiz, "PanelHud", new Color(0f, 0f, 0f, 0f), false);
            _contenedorVista = UIFactory.CrearPanel(_pHud, "ContenedorVista", new Color(0f, 0f, 0f, 0f), false);
            var banda = UIFactory.CrearPanel(_pHud, "Banda", UIFactory.ColorBanda, false);
            UIFactory.Anclar(banda, 0f, 0.82f, 1f, 1f);
            _tHud = UIFactory.CrearTexto(banda, "", 56, TextAlignmentOptions.Center, 0.02f, 0.30f, 0.98f, 0.98f);
            _barraHud = UIFactory.CrearBarra(banda, 0.10f, 0.08f, 0.90f, 0.24f);
            UIFactory.CrearBoton(_pHud, "Terminar", 32, UIFactory.ColorBotonSecundario, 0.82f, 0.03f, 0.98f, 0.10f, Cancelar);

            // Descanso (solo en la sesión guiada)
            _pDescanso = UIFactory.CrearPanel(raiz, "PanelDescanso", UIFactory.ColorFondo, true);
            _tDescTitulo = UIFactory.CrearTexto(_pDescanso, "", 84, TextAlignmentOptions.Center, 0.05f, 0.70f, 0.95f, 0.90f);
            _tDescCuerpo = UIFactory.CrearTexto(_pDescanso, "", 52, TextAlignmentOptions.Top, 0.10f, 0.40f, 0.90f, 0.68f);
            _tDescCuenta = UIFactory.CrearTexto(_pDescanso, "", 48, TextAlignmentOptions.Center, 0.10f, 0.28f, 0.90f, 0.38f);
            _tDescCuenta.color = new Color(0.55f, 0.95f, 0.65f, 1f);
            UIFactory.CrearBoton(_pDescanso, "Continuar ahora", 56, UIFactory.ColorBotonOk, 0.30f, 0.08f, 0.70f, 0.24f, AvanzarGuiada);
            UIFactory.CrearBoton(_pDescanso, "Terminar sesión", 36, UIFactory.ColorBotonSecundario, 0.04f, 0.04f, 0.26f, 0.17f, Cancelar);

            // Resultados
            _pResultados = UIFactory.CrearPanel(raiz, "PanelResultados", UIFactory.ColorFondo, true);
            _tResTitulo = UIFactory.CrearTexto(_pResultados, "", 84, TextAlignmentOptions.Center, 0.05f, 0.70f, 0.95f, 0.90f);
            _tResDetalle = UIFactory.CrearTexto(_pResultados, "", 48, TextAlignmentOptions.Top, 0.10f, 0.30f, 0.90f, 0.68f);
            UIFactory.CrearBoton(_pResultados, "Volver al menú", 56, UIFactory.ColorBoton, 0.30f, 0.10f, 0.70f, 0.24f, () => IrA(Estado.Menu));

            // Bloqueador (encima de todo): oscurece y absorbe clics mientras el panel de operador está abierto
            _bloqueador = UIFactory.CrearPanel(raiz, "Bloqueador", new Color(0f, 0f, 0f, 0.35f), true);
            _bloqueador.gameObject.SetActive(false);
        }

        void IrA(Estado e)
        {
            _estado = e;
            _segundoMostrado = -1;
            if (_cursor != null)
                _cursor.Activo = e == Estado.Menu || e == Estado.Dificultad || e == Estado.Estadisticas || e == Estado.Instrucciones || e == Estado.Videos || e == Estado.Descanso || e == Estado.Resultados
                    || e == Estado.ElegirUsuario || e == Estado.NuevoUsuario;
            _pMenu.gameObject.SetActive(e == Estado.Menu);
            _panelUsuarios.RaizLista.gameObject.SetActive(e == Estado.ElegirUsuario);
            _panelUsuarios.RaizFormulario.gameObject.SetActive(e == Estado.NuevoUsuario);
            _pDificultad.gameObject.SetActive(e == Estado.Dificultad);
            _panelEstadisticas.Raiz.gameObject.SetActive(e == Estado.Estadisticas);
            _pInstrucciones.gameObject.SetActive(e == Estado.Instrucciones);
            _panelVideos.Raiz.gameObject.SetActive(e == Estado.Videos);
            if (e != Estado.Videos) _panelVideos.Detener();
            _pCalibracion.gameObject.SetActive(e == Estado.Calibrando);
            _pHud.gameObject.SetActive(e == Estado.Jugando);
            _pDescanso.gameObject.SetActive(e == Estado.Descanso);
            _pResultados.gameObject.SetActive(e == Estado.Resultados);
            RefrescarSesion();
            ActualizarBotonCursor();
        }

        void RefrescarSesion()
        {
            var sesion = _juego.Sesion;
            string mano = sesion.ManoActiva == Mano.Derecha ? "derecha" : "izquierda";
            _tParticipante.text = sesion.UsuarioActual == null ? "" : "Participante: " + sesion.UsuarioActual.alias;
            var dif = sesion.Dificultad;
            bool unaMano = _actual != null && _actual.UsaUnaMano(dif);
            _tInstMano.text = unaMano ? "Mano que se usa: " + mano : "";
            if (_actual != null)
            {
                string extra = _actual.SoportaDificultad ? _actual.InstruccionDificultad(dif) : "";
                _tInstCuerpo.text = _actual.Config.instruccion + (string.IsNullOrEmpty(extra) ? "" : "\n\n" + extra);
                _btnCambiarMano.SetActive(unaMano);
                _filaDificultad.SetActive(_actual.SoportaDificultad);
                _btnVerVideos.SetActive(_actual.Config.TieneVideos(dif));
                for (int i = 0; i < _imgDificultad.Length; i++)
                    _imgDificultad[i].color = i == (int)dif ? UIFactory.ColorBotonOk : UIFactory.ColorBotonSecundario;
            }
        }

        // transiciones

        void MostrarListaDeUsuarios()
        {
            _panelUsuarios.PrepararLista();
            ActualizarBotonCursor();
            IrA(Estado.ElegirUsuario);
        }

        void AlternarCursorDeMano()
        {
            if (_cursor == null) return;
            _cursor.Habilitado = !_cursor.Habilitado;
            ActualizarBotonCursor();
        }

        void ActualizarBotonCursor()
        {
            if (_cursor == null) return;
            bool activado = _cursor.Habilitado;
            if (_botonCursor != null) _botonCursor.Actualizar(activado);
            if (_botonCursorMenu != null) _botonCursorMenu.Actualizar(activado);
        }

        void MostrarFormularioDeUsuario()
        {
            _panelUsuarios.PrepararFormulario();
            IrA(Estado.NuevoUsuario);
        }

        void TerminarEleccionDeUsuario()
        {
            IrA(Estado.Menu);
        }

        void AbrirVideos()
        {
            if (_actual == null) return;
            var videos = _actual.Config.VideosPara(_juego.Sesion.Dificultad);
            if (videos == null) return;

            _cuentaCancelada = true;
            IrA(Estado.Videos);                                  
            _panelVideos.Mostrar(videos.videoUno, videos.videoDos);  
        }

        void CerrarVideos()
        {
            IrA(Estado.Instrucciones);
        }

        void AbrirEstadisticas()
        {
            _panelEstadisticas.Preparar();
            IrA(Estado.Estadisticas);
        }

        void IniciarGuiada()
        {
            bool hayActividades = false;
            foreach (var m in _minijuegos)
                if (m.Config.incluirEnSesionGuiada) { hayActividades = true; break; }

            if (!hayActividades)
            {
                Debug.LogWarning("FlujoJuego: ninguna actividad está marcada para la sesión guiada.");
                return;
            }
            IrA(Estado.Dificultad);
        }

        void ElegirDificultadGuiada(Dificultad dificultad)
        {
            _juego.Sesion.CambiarDificultad(dificultad);
            ComenzarGuiada();
        }

        static string DescripcionDificultad(Dificultad d)
        {
            switch (d)
            {
                case Dificultad.Normal:
                    return "Más repeticiones y algo más rápido. Si te detienes, se pierde un poco de progreso.";
                case Dificultad.Dificil:
                    return "El más exigente: más repeticiones, más rápido, se pierde más progreso y a veces se usan las dos manos.";
                default:
                    return "Ritmo tranquilo. No se pierde progreso.";
            }
        }

        void ComenzarGuiada()
        {
            _plan.Clear();
            foreach (var m in _minijuegos)
                if (m.Config.incluirEnSesionGuiada) _plan.Add(m);

            if (_plan.Count == 0)
            {
                Debug.LogWarning("FlujoJuego: ninguna actividad está marcada para la sesión guiada.");
                return;
            }

            _guiada = true;
            _indicePlan = 0;
            _resultados.Clear();
            MostrarInstrucciones(_plan[0]);
        }

        void Seleccionar(MinigameBase m)
        {
            _guiada = false;
            _resultados.Clear();
            MostrarInstrucciones(m);
        }

        void MostrarInstrucciones(MinigameBase m)
        {
            _actual = m;
            _tInstPaso.text = _guiada ? "Actividad " + (_indicePlan + 1) + " de " + _plan.Count : "";
            _tInstTitulo.text = m.Config.nombreVisible;
            _tInstCuerpo.text = m.Config.instruccion;
            _tInstCuenta.text = "";
            _btnCambiarMano.SetActive(m.UsaUnaMano(_juego.Sesion.Dificultad));
            _cuenta = _guiada ? segundosLectura : -1f;
            _cuentaCancelada = false;
            IrA(Estado.Instrucciones);
        }

        void AbrirPanelOperador()
        {
            if (_panelOperador != null) _panelOperador.Alternar();
        }

        void PedirSalir()
        {
            if (_panelOperador != null) _panelOperador.PedirConfirmacionSalida();
        }

        void CambiarMano()
        {
            var sesion = _juego.Sesion;
            sesion.CambiarMano(sesion.ManoActiva == Mano.Derecha ? Mano.Izquierda : Mano.Derecha);
        }

        void Comenzar()
        {
            if (_actual == null) return;
            if (_juego.Escala.EstaCalibrado)
            {
                EmpezarJuego();
            }
            else
            {
                UIFactory.PonerBarra(_barraCalibracion, 0f);
                IrA(Estado.Calibrando);
            }
        }

        void EmpezarJuego()
        {
            _actual.Actualizado += AlActualizar;
            _actual.Terminado += AlTerminar;
            _tHud.text = "";
            UIFactory.PonerBarra(_barraHud, 0f);
            _progresoHud = 0f;
            _progresoHudObjetivo = 0f;
            IrA(Estado.Jugando);
            _actual.PrepararVista(_contenedorVista);
            _actual.Iniciar(_juego);
        }

        void Cancelar()
        {
            if (_actual != null) { _actual.Cancelar(); _actual.LimpiarVista(); Desuscribir(); }
            _guiada = false;
            IrA(Estado.Menu);
        }

        void Desuscribir()
        {
            if (_actual == null) return;
            _actual.Actualizado -= AlActualizar;
            _actual.Terminado -= AlTerminar;
        }

        void AlActualizar(string mensaje, float progreso)
        {
            _tHud.text = mensaje;
            if (progreso < _progresoHudObjetivo - 0.5f) _progresoHud = progreso;
            _progresoHudObjetivo = progreso;
        }

        void AlTerminar(ResultadoMinijuego r)
        {
            _actual.LimpiarVista();
            Desuscribir();
            _resultados.Add(new ResultadoSesion { nombre = _actual.Config.nombreVisible, resultado = r });

            if (_guiada && _indicePlan < _plan.Count - 1)
            {
                var siguiente = _plan[_indicePlan + 1];
                _tDescTitulo.text = r.Completado ? "¡Muy bien!" : "¡Buen intento!";
                _tDescCuerpo.text = "Descansa un momento.\n\nSigue: " + siguiente.Config.nombreVisible;
                _tDescCuenta.text = "";
                _cuenta = segundosDescanso;
                IrA(Estado.Descanso);
                return;
            }

            MostrarResultadosFinales();
        }

        void AvanzarGuiada()
        {
            if (!_guiada || _indicePlan >= _plan.Count - 1) return;
            _indicePlan++;
            MostrarInstrucciones(_plan[_indicePlan]);
        }

        void MostrarResultadosFinales()
        {
            if (_guiada)
            {
                int logradas = 0;
                var sb = new StringBuilder();
                foreach (var x in _resultados)
                {
                    if (x.resultado.Completado) logradas++;
                    sb.Append(x.nombre).Append(": ")
                      .Append(x.resultado.Completado ? "lograda" : "buen intento")
                      .Append(" (").Append(x.resultado.DuracionSeg.ToString("F0")).Append(" s)\n");
                }
                _tResTitulo.text = "¡Sesión terminada!";
                _tResDetalle.text = "Actividades logradas: " + logradas + " de " + _resultados.Count + "\n\n" + sb;
            }
            else
            {
                var r = _resultados[_resultados.Count - 1];
                _tResTitulo.text = r.resultado.Completado ? "¡Muy bien hecho!" : "¡Buen intento!";
                _tResDetalle.text = r.nombre
                    + "\n\nTiempo: " + r.resultado.DuracionSeg.ToString("F0") + " s"
                    + "\nMejor momento seguido: " + r.resultado.MejorRachaSeg.ToString("F1") + " s"
                    + "\nInterrupciones: " + r.resultado.Interrupciones;
            }

            _guiada = false;   
            IrA(Estado.Resultados);
        }

        // bucle

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && _estado != Estado.Menu)
            {
                if (_estado == Estado.Videos) CerrarVideos();                   
                else if (_estado == Estado.NuevoUsuario) MostrarListaDeUsuarios();   
                else if (_estado == Estado.ElegirUsuario) { }                    
                else Cancelar();
            }

            if (_estado == Estado.Jugando)
            {
                _progresoHud = Mathf.MoveTowards(_progresoHud, _progresoHudObjetivo, VelocidadBarraHud * Time.unscaledDeltaTime);
                UIFactory.PonerBarra(_barraHud, _progresoHud);
            }

            if (_estado == Estado.ElegirUsuario || _estado == Estado.Menu) ActualizarBotonCursor();   
            if (_estado == Estado.Calibrando) ActualizarCalibracion();
            else if (_estado == Estado.Instrucciones && _guiada) ActualizarCuentaInstrucciones();
            else if (_estado == Estado.Descanso) ActualizarCuentaDescanso();
        }

        void ActualizarCuentaInstrucciones()
        {
            if (_cuentaCancelada)
            {
                if (_segundoMostrado != -2) { _segundoMostrado = -2; _tInstCuenta.text = "Pulsa Comenzar cuando estés listo"; }
                return;
            }
            if (!_bloqueada) _cuenta -= Time.unscaledDeltaTime;
            int s = Mathf.CeilToInt(Mathf.Max(0f, _cuenta));
            if (s != _segundoMostrado)
            {
                _segundoMostrado = s;
                _tInstCuenta.text = "Empieza solo en " + s + " s";
            }
            if (_cuenta <= 0f) Comenzar();
        }

        void ActualizarCuentaDescanso()
        {
            if (!_bloqueada) _cuenta -= Time.unscaledDeltaTime;
            int s = Mathf.CeilToInt(Mathf.Max(0f, _cuenta));
            if (s != _segundoMostrado)
            {
                _segundoMostrado = s;
                _tDescCuenta.text = "Continuamos en " + s + " s";
            }
            if (_cuenta <= 0f) AvanzarGuiada();
        }

        void ActualizarCalibracion()
        {
            bool hayCuerpo = _juego.TryGetFrame(out var frame);
            if (hayCuerpo) _juego.Escala.AcumularMuestra(frame);

            _tCalibracion.text = hayCuerpo
                ? "Colócate de frente y quédate quieto…"
                : "No te veo. Colócate frente a la cámara.";
            UIFactory.PonerBarra(_barraCalibracion, _juego.Escala.Progreso);

            if (_juego.Escala.EstaCalibrado) EmpezarJuego();
        }
    }
}
