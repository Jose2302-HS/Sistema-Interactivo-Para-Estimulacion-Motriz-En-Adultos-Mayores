using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using EstimulacionMotriz.Data;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de las estadísticas: el cálculo de cada cifra (con datos inventados a mano) y la lectura de resultados guardados.
    /// </summary>
    public class PruebasEstadisticas
    {
        static ResultadoGuardado R(int id, string minijuego, string dificultad, bool completado = false, float duracion = 0f,
                                   int interrupciones = 0, float racha = 0f, int reps = 0, int objetivo = 0, float reaccion = 0f, int errores = 0)
        {
            return new ResultadoGuardado
            {
                Id = id, Minijuego = minijuego, Dificultad = dificultad, Completado = completado, DuracionSeg = duracion,
                Interrupciones = interrupciones, MejorRachaSeg = racha, Repeticiones = reps, RepeticionesObjetivo = objetivo,
                TiempoReaccionMedioSeg = reaccion, Errores = errores
            };
        }

        static string Valor(List<FilaEstadistica> filas, string etiqueta)
        {
            foreach (var f in filas) if (f.Etiqueta == etiqueta) return f.Valor;
            Assert.Fail("no hay una fila llamada '" + etiqueta + "'");
            return null;
        }

        // ------------------------------------------------------------------ filtrar

        [Test]
        public void Filtrar_DejaSoloEseMinijuegoYDificultad_DelMasAntiguoAlMasReciente()
        {
            var todos = new List<ResultadoGuardado>
            {
                R(5, "Remo", "Normal"), R(2, "Remo", "Facil"), R(9, "Luces", "Facil"),
                R(1, "Remo", "Facil"), R(7, "Remo", ""), R(3, "Remo", "n/a"), R(4, "Remo", "Facil")
            };
            var f = CalculadorEstadisticas.Filtrar(todos, "Remo", "Facil");
            Assert.AreEqual(new[] { 1, 2, 4 }, new[] { f[0].Id, f[1].Id, f[2].Id });
            Assert.AreEqual(3, f.Count, "los datos sin dificultad ('', 'n/a') no deben entrar");
        }

        [Test]
        public void SinIntentos_NoHayFilas()
        {
            Assert.AreEqual(0, CalculadorEstadisticas.Filas("Remo", new List<ResultadoGuardado>()).Count);
            Assert.AreEqual(0, CalculadorEstadisticas.Filas("Remo", null).Count);
        }

        // ------------------------------------------------------------------ Rema el bote

        [Test]
        public void Remo_CalculaCadaCifra()
        {
            var a = new List<ResultadoGuardado>
            {
                R(1, "Remo", "Facil", false, 40f, 2, 8f, 6, 10),
                R(2, "Remo", "Facil", true, 30f, 1, 12f, 10, 10),
                R(3, "Remo", "Facil", true, 33f, 0, 10f, 10, 10)
            };
            var f = CalculadorEstadisticas.Filas("Remo", a);

            Assert.AreEqual(5, f.Count);
            Assert.AreEqual("3 · 67 % completados", Valor(f, "Intentos y % completados"));
            Assert.AreEqual("último 33.0 s · mejor 30.0 s", Valor(f, "Tiempo al completar"));   // último y mejor entre los completados
            Assert.AreEqual("último 18.2 · mejor 20.0", Valor(f, "Remadas por minuto"));
            Assert.AreEqual("último 0 · promedio 1.0 por intento", Valor(f, "Pausas largas"));
            Assert.AreEqual("12.0 s (último intento: 10.0 s)", Valor(f, "Mejor racha remando"));
        }

        [Test]
        public void Remo_SinNingunCompletado_LoDice()
        {
            var a = new List<ResultadoGuardado> { R(1, "Remo", "Facil", false, 50f, 3, 4f, 5, 10) };
            var f = CalculadorEstadisticas.Filas("Remo", a);
            Assert.AreEqual("aún no ha completado", Valor(f, "Tiempo al completar"));
            Assert.AreEqual("1 · 0 % completados", Valor(f, "Intentos y % completados"));
        }

        [Test]
        public void Remo_ElOrdenDeLaListaNoImporta_ElUltimoEsElDeMayorId()
        {
            var a = new List<ResultadoGuardado>
            {
                R(3, "Remo", "Facil", true, 33f, 0, 10f, 10, 10),
                R(1, "Remo", "Facil", true, 40f, 2, 8f, 10, 10),
                R(2, "Remo", "Facil", true, 30f, 1, 12f, 10, 10)
            };
            Assert.AreEqual("último 33.0 s · mejor 30.0 s", Valor(CalculadorEstadisticas.Filas("Remo", a), "Tiempo al completar"));
        }

        // ------------------------------------------------------------------ Toca la luz

        static List<ResultadoGuardado> IntentosDeLuces()
        {
            return new List<ResultadoGuardado>
            {
                R(1, "Luces", "Facil", true, 60f, 0, 0f, 7, 7, 1.80f, 2),
                R(2, "Luces", "Facil", true, 70f, 0, 0f, 10, 10, 1.40f, 0),
                R(3, "Luces", "Facil", false, 80f, 0, 0f, 5, 10, 1.00f, 1),
                R(4, "Luces", "Facil", true, 75f, 0, 0f, 10, 10, 1.30f, 0)
            };
        }

        [Test]
        public void Luces_CalculaCadaCifra()
        {
            var f = CalculadorEstadisticas.Filas("Luces", IntentosDeLuces());

            Assert.AreEqual(4, f.Count);
            Assert.AreEqual("4", Valor(f, "Intentos"));
            Assert.AreEqual("último 10 de 10 · total 32", Valor(f, "Luces acertadas"));
            Assert.AreEqual("último 1.30 s · mejor 1.00 s · últimos 3: 1.23 s", Valor(f, "Tiempo de reacción"));
            Assert.AreEqual("último 0.00 · general 0.09", Valor(f, "Errores por luz"));
        }

        [Test]
        public void Luces_ConMenosDeTresIntentos_NoMuestraElPromedioDeLosUltimosTres()
        {
            var a = IntentosDeLuces().GetRange(0, 2);
            string v = Valor(CalculadorEstadisticas.Filas("Luces", a), "Tiempo de reacción");
            Assert.AreEqual("último 1.40 s · mejor 1.40 s", v);
            StringAssert.DoesNotContain("últimos 3", v);
        }

        [Test]
        public void Luces_SinAciertos_NoInventaCifras()
        {
            var a = new List<ResultadoGuardado> { R(1, "Luces", "Facil", false, 20f, 0, 0f, 0, 7, 0f, 1) };
            var f = CalculadorEstadisticas.Filas("Luces", a);
            Assert.AreEqual("-", Valor(f, "Tiempo de reacción"));
            Assert.AreEqual("-", Valor(f, "Errores por luz"));
        }

        // ------------------------------------------------------------------ Sigue el círculo

        [Test]
        public void Trayectoria_CalculaCadaCifra()
        {
            var a = new List<ResultadoGuardado>
            {
                R(1, "Trayectoria", "Normal", false, 90f, 4, 6.5f, 2, 5),
                R(2, "Trayectoria", "Normal", true, 100f, 3, 9.2f, 5, 5),
                R(3, "Trayectoria", "Normal", true, 105f, 1, 7.0f, 5, 5)
            };
            var f = CalculadorEstadisticas.Filas("Trayectoria", a);

            Assert.AreEqual(5, f.Count);
            Assert.AreEqual("3", Valor(f, "Intentos"));
            Assert.AreEqual("último 5 de 5 · total 12", Valor(f, "Círculos completados"));
            Assert.AreEqual("9.2 s (último intento: 7.0 s)", Valor(f, "Mejor racha siguiendo"));
            Assert.AreEqual("último 1 · promedio 2.7 por intento", Valor(f, "Veces que perdió el círculo"));
            Assert.AreEqual("último 105.0 s · mejor 100.0 s", Valor(f, "Tiempo total"));
        }

        [Test]
        public void Trayectoria_SinNingunCompletado_NoPoneMejorTiempo()
        {
            var a = new List<ResultadoGuardado> { R(1, "Trayectoria", "Facil", false, 120f, 6, 3f, 1, 2) };
            Assert.AreEqual("último 120.0 s", Valor(CalculadorEstadisticas.Filas("Trayectoria", a), "Tiempo total"));
        }

        // ------------------------------------------------------------------ lectura de lo guardado

        static ResultadoMinijuego Guardable(string minijuego, string dificultad, int reps)
        {
            return new ResultadoMinijuego { Minijuego = minijuego, Dificultad = dificultad, Completado = true, DuracionSeg = 20f, Repeticiones = reps, RepeticionesObjetivo = 10 };
        }

        [Test]
        public void RepositorioJson_ObtenerResultados_DevuelveSoloLosDeEseParticipante_EnOrden()
        {
            string dir = Path.Combine(Path.GetTempPath(), "em_est_" + Guid.NewGuid().ToString("N"));
            try
            {
                var repo = new RepositorioJson(dir);
                var ana = repo.CrearUsuario("Ana", "65-69");
                var luis = repo.CrearUsuario("Luis", "70-74");
                int sAna = repo.CrearSesion(ana.id, "Derecha");
                int sLuis = repo.CrearSesion(luis.id, "Izquierda");

                repo.GuardarResultado(sAna, Guardable("Remo", "Facil", 10));
                repo.GuardarResultado(sLuis, Guardable("Luces", "Normal", 8));
                repo.GuardarResultado(sAna, Guardable("Luces", "Facil", 7));

                var deAna = repo.ObtenerResultados(ana.id);
                Assert.AreEqual(2, deAna.Count);
                Assert.AreEqual("Remo", deAna[0].Minijuego);
                Assert.AreEqual("Luces", deAna[1].Minijuego);
                Assert.Less(deAna[0].Id, deAna[1].Id);
                Assert.AreEqual(10, deAna[0].Repeticiones);
                Assert.AreEqual("Facil", deAna[1].Dificultad);
                Assert.IsTrue(deAna[0].Completado);

                var deLuis = repo.ObtenerResultados(luis.id);
                Assert.AreEqual(1, deLuis.Count);
                Assert.AreEqual("Normal", deLuis[0].Dificultad);

                Assert.AreEqual(0, repo.ObtenerResultados(999).Count);

                // lo leído son copias: tocarlas no cambia lo guardado
                deAna[0].Repeticiones = 99;
                Assert.AreEqual(10, repo.ObtenerResultados(ana.id)[0].Repeticiones);

                // y sigue ahí si se vuelve a abrir el archivo
                var otra = new RepositorioJson(dir);
                Assert.AreEqual(2, otra.ObtenerResultados(ana.id).Count);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void RepositorioEnMemoria_ObtenerResultados_TambienFunciona()
        {
            var repo = new RepositorioEnMemoria();
            var ana = repo.CrearUsuario("Ana", "65-69");
            var luis = repo.CrearUsuario("Luis", "70-74");
            int sAna = repo.CrearSesion(ana.id, "Derecha");
            int sLuis = repo.CrearSesion(luis.id, "Derecha");
            repo.GuardarResultado(sAna, Guardable("Remo", "Facil", 10));
            repo.GuardarResultado(sLuis, Guardable("Remo", "Facil", 4));

            Assert.AreEqual(1, repo.ObtenerResultados(ana.id).Count);
            Assert.AreEqual(10, repo.ObtenerResultados(ana.id)[0].Repeticiones);
            Assert.AreEqual(4, repo.ObtenerResultados(luis.id)[0].Repeticiones);
        }
    }
}
