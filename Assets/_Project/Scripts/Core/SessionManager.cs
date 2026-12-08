using System;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Data;

namespace EstimulacionMotriz.Core
{
    public class SessionManager
    {
        public const string AliasPruebas = "Pruebas";

        readonly IRepositorio _repo;

        public event Action Cambio;

        public Usuario UsuarioActual { get; private set; }
        public int IdSesion { get; private set; } = -1;
        public Mano ManoActiva { get; private set; } = Mano.Derecha;

        public Dificultad Dificultad { get; private set; } = default(Dificultad);
        public IRepositorio Repositorio => _repo;

        public SessionManager(IRepositorio repo) { _repo = repo; }

        public void SeleccionarUsuario(Usuario u)
        {
            UsuarioActual = u;
            IdSesion = -1;
            Notificar();
        }

        public void CambiarMano(Mano mano)
        {
            if (mano == ManoActiva) return;
            ManoActiva = mano;
            IdSesion = -1;  
            Notificar();
        }

        public void CambiarDificultad(Dificultad d)
        {
            if (d == Dificultad) return;
            Dificultad = d;
            Notificar();
        }

        public void Registrar(ResultadoMinijuego resultado)
        {
            if (UsuarioActual == null)
            {
                UsuarioActual = ObtenerOCrearPruebas();
                Notificar();
            }
            if (IdSesion < 0) IdSesion = _repo.CrearSesion(UsuarioActual.id, ManoActiva.ToString());
            _repo.GuardarResultado(IdSesion, resultado);
        }

        Usuario ObtenerOCrearPruebas()
        {
            foreach (var u in _repo.Usuarios)
                if (string.Equals(u.alias, AliasPruebas, StringComparison.OrdinalIgnoreCase)) return u;
            return _repo.CrearUsuario(AliasPruebas, "n/d");
        }

        void Notificar()
        {
            var c = Cambio;
            if (c != null) c();
        }
    }
}
