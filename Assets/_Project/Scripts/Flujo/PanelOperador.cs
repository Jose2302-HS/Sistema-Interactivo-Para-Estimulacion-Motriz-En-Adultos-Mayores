using System;
using UnityEngine;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.Interaccion;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Flujo
{
    public class PanelOperador : MonoBehaviour
    {
        enum Seccion { Principal, Participantes, Nuevo, Accesibilidad, Datos }

        static readonly string[] Rangos = { "<60", "60-64", "65-69", "70-74", "75-79", "80+", "n/d" };
        static readonly string[] Manos = { "Izquierda", "Derecha" };

        const float TamanoIcono = 64f;   
        const float Separacion = 12f;    

        FlujoJuego _flujo;
        GameManager _juego;
        CursorMano _cursor;

        bool _abierto;
        bool _confirmandoSalida;
        Seccion _seccion = Seccion.Principal;
        Action _pendiente;
        Vector2 _scroll;        
        Vector2 _scrollPanel;   
        string _alias = "";
        int _rango = 2;
        string _mensaje = "";

        GUIStyle _titulo, _etiqueta, _etiquetaCampo, _aviso, _boton, _botonGrande, _botonCerrar, _campo;
        Texture2D _fondo;

        void Start()
        {
            _flujo = GetComponent<FlujoJuego>();
            _cursor = GetComponent<CursorMano>();
            _juego = GameManager.ObtenerOCrear();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) Alternar();
            if (_confirmandoSalida && Input.GetKeyDown(KeyCode.Escape)) CancelarSalida();  

            if (_pendiente != null)
            {
                var accion = _pendiente;
                _pendiente = null;
                accion();
            }
        }

        public void Alternar()
        {
            if (_confirmandoSalida) return;   
            _abierto = !_abierto;
            if (_abierto) IrASeccion(Seccion.Principal);
            if (_flujo != null) _flujo.BloquearInterfaz(_abierto);
        }

        public void PedirConfirmacionSalida()
        {
            if (_confirmandoSalida) return;
            _abierto = false;
            _confirmandoSalida = true;
            if (_flujo != null) _flujo.BloquearInterfaz(true);   
        }

        void CancelarSalida()
        {
            _confirmandoSalida = false;
            if (_flujo != null) _flujo.BloquearInterfaz(false);
        }

        void Salir()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Diferir(Action accion) { _pendiente = accion; }

        void IrASeccion(Seccion s)
        {
            _seccion = s;
            _mensaje = "";
            _scrollPanel = Vector2.zero;
        }

        // estilos

        void CrearEstilos()
        {
            if (_titulo != null) return;

            _fondo = new Texture2D(1, 1);
            _fondo.SetPixel(0, 0, new Color(0.08f, 0.10f, 0.15f, 0.98f));
            _fondo.Apply();

            _titulo = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, fixedHeight = 52
            };
            _titulo.normal.textColor = Color.white;
            _etiqueta = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true };
            _etiqueta.normal.textColor = Color.white;
            _etiquetaCampo = new GUIStyle(_etiqueta) { alignment = TextAnchor.MiddleLeft, fixedHeight = 48 };
            _aviso = new GUIStyle(_etiqueta);
            _aviso.normal.textColor = new Color(1f, 0.75f, 0.3f);
            _boton = new GUIStyle(GUI.skin.button) { fontSize = 22, fixedHeight = 52 };
            _botonGrande = new GUIStyle(GUI.skin.button) { fontSize = 22, fixedHeight = 64 };
            _botonCerrar = new GUIStyle(GUI.skin.button) { fontSize = 22, fixedHeight = 56 };
            _campo = new GUIStyle(GUI.skin.textField) { fontSize = 22, fixedHeight = 48 };
        }

        // dibujo

        void OnGUI()
        {
            if (_juego == null) return;
            if (_confirmandoSalida) { CrearEstilos(); DibujarConfirmacionSalida(); return; }
            if (!_abierto) return;
            CrearEstilos();

            float ancho = Mathf.Min(Screen.width - 40f, 1000f);
            float alto = Mathf.Min(Screen.height - 40f, 760f);
            var area = new Rect((Screen.width - ancho) / 2f, (Screen.height - alto) / 2f, ancho, alto);
            GUI.DrawTexture(area, _fondo);

            GUILayout.BeginArea(new Rect(area.x + 16f, area.y + 12f, area.width - 32f, area.height - 24f));
            _scrollPanel = GUILayout.BeginScrollView(_scrollPanel, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none);

            switch (_seccion)
            {
                case Seccion.Principal: DibujarPrincipal(); break;
                case Seccion.Participantes: DibujarParticipantes(); break;
                case Seccion.Nuevo: DibujarNuevo(); break;
                case Seccion.Accesibilidad: DibujarAccesibilidad(); break;
                case Seccion.Datos: DibujarDatos(); break;
            }

            GUI.enabled = true;
            if (!string.IsNullOrEmpty(_mensaje))
            {
                GUILayout.Space(Separacion);
                GUILayout.Label(_mensaje, _aviso);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DibujarConfirmacionSalida()
        {
            float ancho = Mathf.Min(Screen.width - 40f, 760f);
            float alto = 250f;
            var area = new Rect((Screen.width - ancho) / 2f, (Screen.height - alto) / 2f, ancho, alto);
            GUI.DrawTexture(area, _fondo);

            GUILayout.BeginArea(new Rect(area.x + 24f, area.y + 20f, area.width - 48f, area.height - 40f));
            GUILayout.Label("Salir del juego", _titulo);
            GUILayout.Space(Separacion);
            GUILayout.Label("¿Estás seguro de que quieres salir del juego?", _etiqueta);
            GUILayout.Space(Separacion * 2f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sí", _boton)) Diferir(Salir);
            GUILayout.Space(Separacion);
            if (GUILayout.Button("No", _boton)) Diferir(CancelarSalida);
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        void DibujarPrincipal()
        {
            GUILayout.Label("PANEL DE OPERADOR   (F1 para cerrar)", _titulo);
            GUILayout.Space(4f);
            GUILayout.Label(ResumenSesion(), _etiqueta);
            GUILayout.Space(12f);

            FilaPrincipal(IconosPanelOperador.Participantes(), "Panel de participantes", Seccion.Participantes);
            FilaPrincipal(IconosPanelOperador.Nuevo(), "Nuevo participante", Seccion.Nuevo);
            FilaPrincipal(IconosPanelOperador.Accesibilidad(), "Accesibilidad", Seccion.Accesibilidad);
            FilaPrincipal(IconosPanelOperador.Datos(), "Datos", Seccion.Datos);

            GUILayout.Space(8f);
            if (GUILayout.Button("Cerrar panel", _botonCerrar)) Diferir(Alternar);
        }

        void FilaPrincipal(Texture2D icono, string texto, Seccion destino)
        {
            GUILayout.BeginHorizontal();
            Rect r = GUILayoutUtility.GetRect(TamanoIcono, TamanoIcono, GUILayout.Width(TamanoIcono), GUILayout.Height(TamanoIcono));
            if (Event.current.type == EventType.Repaint && icono != null)
                GUI.DrawTexture(r, icono, ScaleMode.ScaleToFit, true);
            GUILayout.Space(8f);
            if (GUILayout.Button(texto, _botonGrande)) Diferir(() => IrASeccion(destino));
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
        }

        void DibujarParticipantes()
        {
            Encabezado("Panel de participantes");
            AvisoYBloqueo();

            GUILayout.Label("Participante actual: " + TextoParticipante(), _etiqueta);

            GUILayout.Space(Separacion);
            GUILayout.Label("Participantes registrados (clic para seleccionar):", _etiqueta);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(Mathf.Max(220f, Screen.height * 0.40f)));
            var lista = _juego.Repositorio.Usuarios;
            if (lista.Count == 0) GUILayout.Label("(todavía no hay participantes)", _etiqueta);
            for (int i = 0; i < lista.Count; i++)
            {
                var p = lista[i];
                if (GUILayout.Button(p.alias + "   (" + p.rangoEdad + ")   ·   id " + p.id, _boton))
                {
                    Diferir(() =>
                    {
                        Seleccionar(p);
                        _mensaje = "Participante seleccionado: " + p.alias + ". Se recalibrará al empezar.";
                    });
                }
            }
            GUILayout.EndScrollView();
        }

        void DibujarNuevo()
        {
            Encabezado("Nuevo participante");
            AvisoYBloqueo();

            GUILayout.Label("Nuevo participante (usa un código o apodo, no el nombre completo):", _etiqueta);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Alias:", _etiquetaCampo, GUILayout.Width(100f));
            _alias = GUILayout.TextField(_alias, 24, _campo);
            GUILayout.EndHorizontal();
            GUILayout.Space(Separacion);
            GUILayout.Label("Rango de edad:", _etiqueta);
            _rango = GUILayout.Toolbar(_rango, Rangos, _boton);
            GUILayout.Space(Separacion);
            if (GUILayout.Button("Crear y seleccionar", _boton)) Diferir(CrearParticipante);
        }

        void DibujarAccesibilidad()
        {
            Encabezado("Accesibilidad");
            AvisoYBloqueo();

            var sesion = _juego.Sesion;

            GUILayout.Label("Mano activa (para los minijuegos de una mano):", _etiqueta);
            int actual = sesion.ManoActiva == Mano.Izquierda ? 0 : 1;
            int elegida = GUILayout.Toolbar(actual, Manos, _boton);
            if (elegida != actual)
            {
                Diferir(() =>
                {
                    sesion.CambiarMano(elegida == 0 ? Mano.Izquierda : Mano.Derecha);
                    _mensaje = "Mano activa: " + Manos[elegida] + " (cuenta como una sesión nueva).";
                });
            }

            GUILayout.Space(Separacion);
            string estadoCal = _juego.Escala.EstaCalibrado
                ? "calibrada (ancho de hombros " + _juego.Escala.AnchoHombros.ToString("F2") + ")"
                : "sin calibrar (se calibra al empezar una actividad)";
            GUILayout.Label("Escala corporal: " + estadoCal, _etiqueta);
            if (GUILayout.Button("Recalibrar", _boton))
            {
                Diferir(() =>
                {
                    _juego.Escala.Reiniciar();
                    _mensaje = "Calibración reiniciada: se repetirá al empezar la próxima actividad.";
                });
            }

            if (_cursor != null)
            {
                GUILayout.Space(Separacion);
                GUILayout.Label("Cursor de brazo para que el participante navegue el menú (opcional)", _etiqueta);

                bool activo = _cursor.Habilitado;
                Color colorPrevio = GUI.backgroundColor;
                if (activo) GUI.backgroundColor = new Color(0.45f, 0.85f, 0.55f, 1f);
                bool quiere = GUILayout.Toggle(activo, activo ? "ACTIVADO" : "Desactivado", _boton);
                GUI.backgroundColor = colorPrevio;

                if (quiere != activo)
                {
                    Diferir(() =>
                    {
                        _cursor.Habilitado = quiere;
                        _mensaje = quiere ? "Cursor de brazo ACTIVADO." : "Cursor de brazo desactivado.";
                    });
                }
            }
        }

        void DibujarDatos()
        {
            Encabezado("Datos");   

            GUILayout.Label("Archivo de datos:", _etiqueta);
            GUILayout.TextField(_juego.Repositorio.RutaDatos, _campo);   
            GUILayout.Space(Separacion);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Abrir carpeta de datos", _boton)) Diferir(AbrirCarpetaDatos);
            if (GUILayout.Button("Exportar CSV", _boton)) Diferir(ExportarCsv);
            GUILayout.EndHorizontal();
        }

        // piezas comunes

        void Encabezado(string titulo)
        {
            GUI.enabled = true;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< Volver", _boton, GUILayout.Width(180f))) Diferir(() => IrASeccion(Seccion.Principal));
            GUILayout.Space(Separacion);
            GUILayout.Label(titulo, _titulo);
            GUILayout.EndHorizontal();
            GUILayout.Space(Separacion);
        }

        void AvisoYBloqueo()
        {
            bool bloqueado = _flujo != null && _flujo.EnActividad;
            if (bloqueado)
                GUILayout.Label("Hay una actividad en curso. Termínala (Esc) para cambiar estos ajustes.", _aviso);
            GUI.enabled = !bloqueado;
        }

        string TextoParticipante()
        {
            var u = _juego.Sesion.UsuarioActual;
            return u == null
                ? "(ninguno: los datos irán a 'Pruebas')"
                : u.alias + "  ·  " + u.rangoEdad + "  ·  id " + u.id;
        }

        string ResumenSesion()
        {
            string mano = _juego.Sesion.ManoActiva == Mano.Derecha ? "derecha" : "izquierda";
            return "Participante actual: " + TextoParticipante() + "     Mano activa: " + mano;
        }

        // acciones

        void CrearParticipante()
        {
            string alias = (_alias ?? "").Trim();
            if (alias.Length == 0) { _mensaje = "Escribe un alias."; return; }

            var repo = _juego.Repositorio;
            if (repo.ExisteAlias(alias))
            {
                _mensaje = "Ese alias ya existe. Elige otro o selecciónalo en el Panel de participantes.";
                return;
            }

            var u = repo.CrearUsuario(alias, Rangos[_rango]);
            if (u == null) { _mensaje = "No se pudo crear el participante."; return; }

            Seleccionar(u);
            _alias = "";
            _mensaje = "Creado y seleccionado: " + u.alias + " (id " + u.id + ").";
        }

        void Seleccionar(Usuario u)
        {
            _juego.Sesion.SeleccionarUsuario(u);
            _juego.Escala.Reiniciar();
        }

        void AbrirCarpetaDatos()
        {
            string carpeta = System.IO.Path.GetDirectoryName(_juego.Repositorio.RutaDatos);
            if (!string.IsNullOrEmpty(carpeta)) Application.OpenURL(carpeta);
        }

        void ExportarCsv()
        {
            string ruta = _juego.Repositorio.ExportarCsv();
            _mensaje = ruta != null ? "CSV creado: " + ruta : "No se pudo exportar el CSV (revisa la Console).";
        }
    }
}
