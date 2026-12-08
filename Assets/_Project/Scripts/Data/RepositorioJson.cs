using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace EstimulacionMotriz.Data
{
    public class RepositorioJson : IRepositorio
    {
        [Serializable] public class SesionRegistro
        {
            public int id;
            public int idUsuario;
            public string fecha;        
            public string manoActiva;
        }

        [Serializable] public class ResultadoRegistro
        {
            public int id;
            public int idSesion;
            public string minijuego;
            public string dificultad;
            public int completado;      
            public float duracionSeg;
            public float progresoFinal;
            public int interrupciones;
            public float mejorRachaSeg;
            public float umbralPrincipal;
            public float tiempoObjetivoSeg;
            public int repeticiones;
            public int repeticionesObjetivo;
            public float tiempoReaccionMedioSeg;
            public int errores;
            public string fechaHora;
        }

        [Serializable] public class BaseDatos
        {
            public int version = 1;
            public int siguienteIdUsuario = 1;
            public int siguienteIdSesion = 1;
            public int siguienteIdResultado = 1;
            public List<Usuario> usuarios = new List<Usuario>();
            public List<SesionRegistro> sesiones = new List<SesionRegistro>();
            public List<ResultadoRegistro> resultados = new List<ResultadoRegistro>();
        }

        const string FormatoFecha = "yyyy-MM-dd'T'HH:mm:sszzz";

        readonly string _ruta;
        BaseDatos _db;

        public string RutaDatos => _ruta;
        public IReadOnlyList<Usuario> Usuarios => _db.usuarios;

    /// <param name="carpeta">null = Application.persistentDataPath (solo desde el hilo principal).</param>
    public RepositorioJson(string carpeta = null)
        {
            string dir = string.IsNullOrEmpty(carpeta) ? Application.persistentDataPath : carpeta;
            Directory.CreateDirectory(dir);
            _ruta = Path.Combine(dir, "datos.json");
            Cargar();
        }

        // lectura / escritura

        void Cargar()
        {
            _db = new BaseDatos();
            if (!File.Exists(_ruta)) return;

            try
            {
                string texto = File.ReadAllText(_ruta, Encoding.UTF8);
                var leido = JsonUtility.FromJson<BaseDatos>(texto);
                if (leido == null) throw new InvalidDataException("El archivo no contiene datos válidos.");
                _db = leido;
                if (_db.usuarios == null) _db.usuarios = new List<Usuario>();
                if (_db.sesiones == null) _db.sesiones = new List<SesionRegistro>();
                if (_db.resultados == null) _db.resultados = new List<ResultadoRegistro>();
                RecalcularIds();
            }
            catch (Exception e)
            {
                string respaldo = _ruta + ".corrupto-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                try { File.Copy(_ruta, respaldo, true); } catch (Exception) { /* sin respaldo posible */ }
                Debug.LogError("No se pudo leer " + _ruta + ". Se guardó una copia en " + respaldo +
                               " y se empieza con datos vacíos. Detalle: " + e.Message);
                _db = new BaseDatos();
            }
        }

        void RecalcularIds()
        {
            foreach (var u in _db.usuarios) if (u.id >= _db.siguienteIdUsuario) _db.siguienteIdUsuario = u.id + 1;
            foreach (var s in _db.sesiones) if (s.id >= _db.siguienteIdSesion) _db.siguienteIdSesion = s.id + 1;
            foreach (var r in _db.resultados) if (r.id >= _db.siguienteIdResultado) _db.siguienteIdResultado = r.id + 1;
        }

        void Guardar()
        {
            try
            {
                string json = JsonUtility.ToJson(_db, true);
                string temporal = _ruta + ".tmp";
                File.WriteAllText(temporal, json, new UTF8Encoding(false));
                if (File.Exists(_ruta)) File.Replace(temporal, _ruta, null);
                else File.Move(temporal, _ruta);
            }
            catch (Exception e)
            {
                Debug.LogError("No se pudieron guardar los datos en " + _ruta + ": " + e.Message);
            }
        }

        // IRepositorio

        public bool ExisteAlias(string alias)
        {
            string a = (alias ?? "").Trim();
            return _db.usuarios.Exists(u => string.Equals(u.alias, a, StringComparison.OrdinalIgnoreCase));
        }

        public Usuario CrearUsuario(string alias, string rangoEdad)
        {
            alias = (alias ?? "").Trim();
            if (alias.Length == 0 || ExisteAlias(alias)) return null;

            var u = new Usuario { id = _db.siguienteIdUsuario++, alias = alias, rangoEdad = rangoEdad };
            _db.usuarios.Add(u);
            Guardar();
            return u;
        }

        public int CrearSesion(int idUsuario, string manoActiva)
        {
            var s = new SesionRegistro
            {
                id = _db.siguienteIdSesion++,
                idUsuario = idUsuario,
                fecha = DateTime.Now.ToString(FormatoFecha, CultureInfo.InvariantCulture),
                manoActiva = manoActiva
            };
            _db.sesiones.Add(s);
            Guardar();
            return s.id;
        }

        public void GuardarResultado(int idSesion, ResultadoMinijuego r)
        {
            if (!_db.sesiones.Exists(s => s.id == idSesion))
            {
                Debug.LogError("GuardarResultado: la sesión " + idSesion + " no existe. No se guardó el resultado.");
                return;
            }

            _db.resultados.Add(new ResultadoRegistro
            {
                id = _db.siguienteIdResultado++,
                idSesion = idSesion,
                minijuego = r.Minijuego,
                dificultad = r.Dificultad,
                completado = r.Completado ? 1 : 0,
                duracionSeg = r.DuracionSeg,
                progresoFinal = r.ProgresoFinal,
                interrupciones = r.Interrupciones,
                mejorRachaSeg = r.MejorRachaSeg,
                umbralPrincipal = r.UmbralPrincipal,
                tiempoObjetivoSeg = r.TiempoObjetivoSeg,
                repeticiones = r.Repeticiones,
                repeticionesObjetivo = r.RepeticionesObjetivo,
                tiempoReaccionMedioSeg = r.TiempoReaccionMedioSeg,
                errores = r.Errores,
                fechaHora = DateTime.Now.ToString(FormatoFecha, CultureInfo.InvariantCulture)
            });
            Guardar();
        }

        public IReadOnlyList<ResultadoGuardado> ObtenerResultados(int idUsuario)
        {
            var lista = new List<ResultadoGuardado>();
            foreach (var r in _db.resultados)
            {
                var s = _db.sesiones.Find(x => x.id == r.idSesion);
                if (s == null || s.idUsuario != idUsuario) continue;

                lista.Add(new ResultadoGuardado
                {
                    Id = r.id, IdSesion = r.idSesion, Minijuego = r.minijuego, Dificultad = r.dificultad,
                    Completado = r.completado != 0, DuracionSeg = r.duracionSeg, ProgresoFinal = r.progresoFinal,
                    Interrupciones = r.interrupciones, MejorRachaSeg = r.mejorRachaSeg, Repeticiones = r.repeticiones,
                    RepeticionesObjetivo = r.repeticionesObjetivo, TiempoReaccionMedioSeg = r.tiempoReaccionMedioSeg,
                    Errores = r.errores, FechaHora = r.fechaHora
                });
            }
            lista.Sort((a, b) => a.Id.CompareTo(b.Id));
            return lista;
        }

        //CSV

        public string ExportarCsv()
        {
            try
            {
                string carpeta = Path.GetDirectoryName(_ruta);
                string nombre = "resultados_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".csv";
                string ruta = Path.Combine(carpeta, nombre);

                var sb = new StringBuilder();
                sb.AppendLine("id_resultado,id_sesion,id_usuario,alias,rango_edad,fecha_sesion,mano_activa,minijuego,dificultad," +
                              "completado,duracion_seg,progreso_final,interrupciones,mejor_racha_seg," +
                              "umbral_principal,tiempo_objetivo_seg,repeticiones,repeticiones_objetivo,tiempo_reaccion_medio_seg,errores,fecha_hora");

                foreach (var r in _db.resultados)
                {
                    var s = _db.sesiones.Find(x => x.id == r.idSesion);
                    var u = s == null ? null : _db.usuarios.Find(x => x.id == s.idUsuario);

                    sb.Append(r.id).Append(',')
                      .Append(r.idSesion).Append(',')
                      .Append(s == null ? 0 : s.idUsuario).Append(',')
                      .Append(Csv(u == null ? "" : u.alias)).Append(',')
                      .Append(Csv(u == null ? "" : u.rangoEdad)).Append(',')
                      .Append(Csv(s == null ? "" : s.fecha)).Append(',')
                      .Append(Csv(s == null ? "" : s.manoActiva)).Append(',')
                      .Append(Csv(r.minijuego)).Append(',')
                      .Append(Csv(r.dificultad)).Append(',')
                      .Append(r.completado).Append(',')
                      .Append(Num(r.duracionSeg)).Append(',')
                      .Append(Num(r.progresoFinal)).Append(',')
                      .Append(r.interrupciones).Append(',')
                      .Append(Num(r.mejorRachaSeg)).Append(',')
                      .Append(Num(r.umbralPrincipal)).Append(',')
                      .Append(Num(r.tiempoObjetivoSeg)).Append(',')
                      .Append(r.repeticiones).Append(',')
                      .Append(r.repeticionesObjetivo).Append(',')
                      .Append(Num(r.tiempoReaccionMedioSeg)).Append(',')
                      .Append(r.errores).Append(',')
                      .Append(Csv(r.fechaHora)).AppendLine();
                }

                File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(true)); 
                return ruta;
            }
            catch (Exception e)
            {
                Debug.LogError("No se pudo exportar el CSV: " + e.Message);
                return null;
            }
        }

        static string Num(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        static string Csv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if ("=+-@".IndexOf(s[0]) >= 0) s = "'" + s;
            bool requiereComillas = s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            s = s.Replace("\"", "\"\"");
            return requiereComillas ? "\"" + s + "\"" : s;
        }
    }
}
