using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace EstimulacionMotriz.Data
{
    public struct FilaEstadistica
    {
        public string Etiqueta;
        public string Valor;
        public FilaEstadistica(string etiqueta, string valor) { Etiqueta = etiqueta; Valor = valor; }
    }

    public static class CalculadorEstadisticas
    {
        const string Nada = "-";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static List<ResultadoGuardado> Filtrar(IEnumerable<ResultadoGuardado> todos, string minijuego, string dificultad)
        {
            var lista = new List<ResultadoGuardado>();
            if (todos == null) return lista;
            foreach (var r in todos)
                if (r.Minijuego == minijuego && r.Dificultad == dificultad) lista.Add(r);
            lista.Sort((a, b) => a.Id.CompareTo(b.Id));
            return lista;
        }

        public static List<FilaEstadistica> Filas(string minijuego, IReadOnlyList<ResultadoGuardado> intentos)
        {
            var filas = new List<FilaEstadistica>();
            if (intentos == null || intentos.Count == 0) return filas;

            var a = intentos.OrderBy(r => r.Id).ToList();
            switch (minijuego)
            {
                case "Remo": FilasRemo(a, filas); break;
                case "Luces": FilasLuces(a, filas); break;
                case "Trayectoria": FilasTrayectoria(a, filas); break;
                default: filas.Add(new FilaEstadistica("Intentos y % completados", IntentosYCompletados(a))); break;
            }
            return filas;
        }

        // Rema el bote

        static void FilasRemo(List<ResultadoGuardado> a, List<FilaEstadistica> f)
        {
            f.Add(new FilaEstadistica("Intentos y % completados", IntentosYCompletados(a)));

            var completados = a.Where(r => r.Completado).ToList();
            f.Add(new FilaEstadistica("Tiempo al completar", completados.Count == 0
                ? "aún no ha completado"
                : "último " + Seg(completados[completados.Count - 1].DuracionSeg) + " · mejor " + Seg(completados.Min(r => r.DuracionSeg))));

            var ritmos = a.Where(r => r.DuracionSeg > 0f && r.Repeticiones > 0)
                          .Select(r => r.Repeticiones / r.DuracionSeg * 60f).ToList();
            f.Add(new FilaEstadistica("Remadas por minuto", ritmos.Count == 0
                ? Nada
                : "último " + N1(ritmos[ritmos.Count - 1]) + " · mejor " + N1(ritmos.Max())));

            var ultimo = a[a.Count - 1];
            f.Add(new FilaEstadistica("Pausas largas",
                "último " + ultimo.Interrupciones + " · promedio " + N1((float)a.Average(r => (double)r.Interrupciones)) + " por intento"));

            f.Add(new FilaEstadistica("Mejor racha remando",
                Seg(a.Max(r => r.MejorRachaSeg)) + " (último intento: " + Seg(ultimo.MejorRachaSeg) + ")"));
        }

        // Toca la luz

        static void FilasLuces(List<ResultadoGuardado> a, List<FilaEstadistica> f)
        {
            f.Add(new FilaEstadistica("Intentos", a.Count.ToString(Inv)));

            var ultimo = a[a.Count - 1];
            f.Add(new FilaEstadistica("Luces acertadas",
                "último " + ultimo.Repeticiones + " de " + ultimo.RepeticionesObjetivo + " · total " + a.Sum(r => r.Repeticiones)));

            var reacciones = a.Where(r => r.TiempoReaccionMedioSeg > 0f).Select(r => r.TiempoReaccionMedioSeg).ToList();
            if (reacciones.Count == 0)
            {
                f.Add(new FilaEstadistica("Tiempo de reacción", Nada));
            }
            else
            {
                string v = "último " + N2(reacciones[reacciones.Count - 1]) + " s · mejor " + N2(reacciones.Min()) + " s";
                if (reacciones.Count >= 3)
                    v += " · últimos 3: " + N2((float)reacciones.Skip(reacciones.Count - 3).Average()) + " s";
                f.Add(new FilaEstadistica("Tiempo de reacción", v));
            }

            var conLuces = a.Where(r => r.Repeticiones > 0).ToList();
            if (conLuces.Count == 0)
            {
                f.Add(new FilaEstadistica("Errores por luz", Nada));
            }
            else
            {
                var u = conLuces[conLuces.Count - 1];
                float general = conLuces.Sum(r => r.Errores) / (float)conLuces.Sum(r => r.Repeticiones);
                f.Add(new FilaEstadistica("Errores por luz",
                    "último " + N2(u.Errores / (float)u.Repeticiones) + " · general " + N2(general)));
            }
        }

        // Sigue el círculo

        static void FilasTrayectoria(List<ResultadoGuardado> a, List<FilaEstadistica> f)
        {
            f.Add(new FilaEstadistica("Intentos", a.Count.ToString(Inv)));

            var ultimo = a[a.Count - 1];
            f.Add(new FilaEstadistica("Círculos completados",
                "último " + ultimo.Repeticiones + " de " + ultimo.RepeticionesObjetivo + " · total " + a.Sum(r => r.Repeticiones)));

            f.Add(new FilaEstadistica("Mejor racha siguiendo",
                Seg(a.Max(r => r.MejorRachaSeg)) + " (último intento: " + Seg(ultimo.MejorRachaSeg) + ")"));

            f.Add(new FilaEstadistica("Veces que perdió el círculo",
                "último " + ultimo.Interrupciones + " · promedio " + N1((float)a.Average(r => (double)r.Interrupciones)) + " por intento"));

            var completados = a.Where(r => r.Completado).ToList();
            string total = "último " + Seg(ultimo.DuracionSeg);
            if (completados.Count > 0) total += " · mejor " + Seg(completados.Min(r => r.DuracionSeg));
            f.Add(new FilaEstadistica("Tiempo total", total));
        }

        // comunes

        static string IntentosYCompletados(List<ResultadoGuardado> a)
        {
            int completados = a.Count(r => r.Completado);
            return a.Count + " · " + Porcentaje(completados, a.Count) + " % completados";
        }

        static int Porcentaje(int parte, int total)
        {
            return total <= 0 ? 0 : (int)Math.Round(100.0 * parte / total, MidpointRounding.AwayFromZero);
        }

        static string N1(float v) { return v.ToString("0.0", Inv); }
        static string N2(float v) { return v.ToString("0.00", Inv); }
        static string Seg(float v) { return N1(v) + " s"; }
    }
}
