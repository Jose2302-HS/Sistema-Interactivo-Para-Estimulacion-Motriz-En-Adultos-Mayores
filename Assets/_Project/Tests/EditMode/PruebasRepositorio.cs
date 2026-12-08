using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using EstimulacionMotriz.Data;

namespace EstimulacionMotriz.Tests
{
    /// <summary>Pruebas del guardado en JSON, sin escena ni cámara. Usan una carpeta temporal.</summary>
    public class PruebasRepositorio
    {
        string _dir;

        [SetUp]
        public void Preparar()
        {
            _dir = Path.Combine(Path.GetTempPath(), "em_test_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void Limpiar()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        static ResultadoMinijuego Resultado(string minijuego = "PosturaSostenida") => new ResultadoMinijuego
        {
            Minijuego = minijuego, Completado = true, DuracionSeg = 12.5f, ProgresoFinal = 1f,
            Interrupciones = 2, MejorRachaSeg = 4.25f, UmbralPrincipal = 0.5f, TiempoObjetivoSeg = 5f
        };

        [Test]
        public void Usuario_SePersisteYSobreviveAUnReinicio()
        {
            var r1 = new RepositorioJson(_dir);
            Assert.NotNull(r1.CrearUsuario("Ana", "65-69"));

            var r2 = new RepositorioJson(_dir);   // simula cerrar y volver a abrir la aplicación
            Assert.AreEqual(1, r2.Usuarios.Count);
            Assert.AreEqual("Ana", r2.Usuarios[0].alias);
            Assert.AreEqual("65-69", r2.Usuarios[0].rangoEdad);
        }

        [Test]
        public void AliasDuplicado_SeRechazaSinImportarMayusculasNiEspacios()
        {
            var r = new RepositorioJson(_dir);
            Assert.NotNull(r.CrearUsuario("Ana", "65-69"));
            Assert.IsNull(r.CrearUsuario("  ana ", "70-74"));
            Assert.IsNull(r.CrearUsuario("   ", "70-74"));
            Assert.AreEqual(1, r.Usuarios.Count);
        }

        [Test]
        public void Ids_NoSeReutilizanTrasReiniciar()
        {
            var r1 = new RepositorioJson(_dir);
            int id1 = r1.CrearUsuario("Ana", "65-69").id;

            var r2 = new RepositorioJson(_dir);
            int id2 = r2.CrearUsuario("Luis", "70-74").id;
            Assert.AreNotEqual(id1, id2);
        }

        [Test]
        public void Resultado_AparecEnElCsvConSuParticipante()
        {
            var r = new RepositorioJson(_dir);
            var u = r.CrearUsuario("Ana", "65-69");
            int sesion = r.CrearSesion(u.id, "Derecha");
            r.GuardarResultado(sesion, Resultado());

            string csv = r.ExportarCsv();
            Assert.NotNull(csv);

            string[] lineas = File.ReadAllLines(csv);
            Assert.AreEqual(2, lineas.Length, "encabezado + 1 resultado");
            StringAssert.Contains("alias", lineas[0]);
            StringAssert.Contains("Ana", lineas[1]);
            StringAssert.Contains("PosturaSostenida", lineas[1]);
            StringAssert.Contains("Derecha", lineas[1]);
        }

        [Test]
        public void Csv_EscapaComasYComillasDelAlias()
        {
            var r = new RepositorioJson(_dir);
            var u = r.CrearUsuario("Perez, \"Tito\"", "n/d");
            r.GuardarResultado(r.CrearSesion(u.id, "Izquierda"), Resultado("Simetria"));

            string[] lineas = File.ReadAllLines(r.ExportarCsv());
            StringAssert.Contains("\"Perez, \"\"Tito\"\"\"", lineas[1]);
        }

        [Test]
        public void ArchivoCorrupto_SeRespaldaYArrancaVacio()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, "datos.json"), "esto no es json {{{");

            LogAssert.Expect(LogType.Error, new Regex("No se pudo leer"));
            var r = new RepositorioJson(_dir);

            Assert.AreEqual(0, r.Usuarios.Count);
            Assert.AreEqual(1, Directory.GetFiles(_dir, "datos.json.corrupto-*").Length, "debe quedar una copia de respaldo");
        }
    }
}
