using System;
using System.Collections.Generic;
using UnityEngine;

namespace EstimulacionMotriz.Data
{
    [Serializable]
    public class Usuario
    {
        public int id;
        public string alias;
        public string rangoEdad;
    }

    public class ResultadoMinijuego
    {
        public string Minijuego;
        public string Dificultad;
        public bool Completado;
        public float DuracionSeg;
        public float ProgresoFinal;   
        public int Interrupciones;
        public float MejorRachaSeg;
        public float UmbralPrincipal;
        public float TiempoObjetivoSeg;
        public int Repeticiones;
        public int RepeticionesObjetivo;
        public float TiempoReaccionMedioSeg;
        public int Errores;
    }

    public class ResultadoGuardado
    {
        public int Id;
        public int IdSesion;
        public string Minijuego;
        public string Dificultad;   
        public bool Completado;
        public float DuracionSeg;
        public float ProgresoFinal;
        public int Interrupciones;
        public float MejorRachaSeg;
        public int Repeticiones;
        public int RepeticionesObjetivo;
        public float TiempoReaccionMedioSeg;
        public int Errores;
        public string FechaHora;
    }

    public interface IRepositorio
    {
        IReadOnlyList<Usuario> Usuarios { get; }
        bool ExisteAlias(string alias);
        Usuario CrearUsuario(string alias, string rangoEdad);
        int CrearSesion(int idUsuario, string manoActiva);
        void GuardarResultado(int idSesion, ResultadoMinijuego resultado);
        IReadOnlyList<ResultadoGuardado> ObtenerResultados(int idUsuario);
        string RutaDatos { get; }
        string ExportarCsv();
    }

    public class RepositorioEnMemoria : IRepositorio
    {
        readonly List<Usuario> _usuarios = new List<Usuario>();
        int _sigUsuario = 1, _sigSesion = 1, _sigResultado = 1;
        readonly Dictionary<int, int> _usuarioDeSesion = new Dictionary<int, int>();
        readonly List<KeyValuePair<int, ResultadoGuardado>> _resultados = new List<KeyValuePair<int, ResultadoGuardado>>();

        public IReadOnlyList<Usuario> Usuarios => _usuarios;
        public string RutaDatos => "(memoria: no se guarda en disco)";

        public bool ExisteAlias(string alias) =>
            _usuarios.Exists(u => string.Equals(u.alias, (alias ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

        public Usuario CrearUsuario(string alias, string rangoEdad)
        {
            alias = (alias ?? "").Trim();
            if (alias.Length == 0 || ExisteAlias(alias)) return null;
            var u = new Usuario { id = _sigUsuario++, alias = alias, rangoEdad = rangoEdad };
            _usuarios.Add(u);
            return u;
        }

        public int CrearSesion(int idUsuario, string manoActiva)
        {
            int id = _sigSesion++;
            _usuarioDeSesion[id] = idUsuario;
            return id;
        }

        public void GuardarResultado(int idSesion, ResultadoMinijuego r)
        {
            Debug.Log("[Resultado en memoria] sesion=" + idSesion + " " + r.Minijuego + " completado=" + r.Completado);

            int idUsuario;
            if (!_usuarioDeSesion.TryGetValue(idSesion, out idUsuario)) return;
            _resultados.Add(new KeyValuePair<int, ResultadoGuardado>(idUsuario, new ResultadoGuardado
            {
                Id = _sigResultado++, IdSesion = idSesion, Minijuego = r.Minijuego, Dificultad = r.Dificultad,
                Completado = r.Completado, DuracionSeg = r.DuracionSeg, ProgresoFinal = r.ProgresoFinal,
                Interrupciones = r.Interrupciones, MejorRachaSeg = r.MejorRachaSeg, Repeticiones = r.Repeticiones,
                RepeticionesObjetivo = r.RepeticionesObjetivo, TiempoReaccionMedioSeg = r.TiempoReaccionMedioSeg,
                Errores = r.Errores, FechaHora = DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ss")
            }));
        }

        public IReadOnlyList<ResultadoGuardado> ObtenerResultados(int idUsuario)
        {
            var lista = new List<ResultadoGuardado>();
            foreach (var par in _resultados) if (par.Key == idUsuario) lista.Add(par.Value);
            return lista;
        }

        public string ExportarCsv() { return null; }
    }
}
