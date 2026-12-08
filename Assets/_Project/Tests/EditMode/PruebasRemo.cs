using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de "Rema el bote" (conteo de remadas) y de que las repeticiones se guarden en el CSV.
    /// "alt" = altura de la muñeca derecha sobre su hombro, en anchos de hombro (negativo = por debajo).
    /// </summary>
    public class PruebasRemo
    {
        const float Dt = 1f / 30f;
        const float Ancho = 0.4f;

        static ParametrosEvaluacion Parametros(int repeticiones = 3) => new ParametrosEvaluacion
        {
            umbralPrincipal = 0.10f,      // "arriba": muñeca 0.10 anchos sobre el hombro
            umbralSecundario = -0.50f,    // "abajo": muñeca 0.50 anchos bajo el hombro
            repeticionesObjetivo = repeticiones,
            pausaMaximaSeg = 6f,
            visibilidadMinima = 0.5f
        };

        static PoseFrame Frame(float alt)
        {
            var hIzq = new Vector2(0.5f - Ancho / 2f, 0.5f);
            var hDer = new Vector2(0.5f + Ancho / 2f, 0.5f);
            return new PoseFrame
            {
                TieneCuerpo = true,
                HombroIzq = hIzq, HombroDer = hDer,
                MunecaIzq = new Vector2(hIzq.x, 0.9f),
                MunecaDer = new Vector2(hDer.x, 0.5f - alt * Ancho),
                VisHombroIzq = 1f, VisHombroDer = 1f, VisMunecaIzq = 1f, VisMunecaDer = 1f
            };
        }

        static BodyScaleCalibrator Calibrar()
        {
            var c = new BodyScaleCalibrator();
            for (int i = 0; i < BodyScaleCalibrator.MuestrasRequeridas; i++) c.AcumularMuestra(Frame(0f));
            return c;
        }

        static ResultadoEvaluacion Mantener(EvaluadorRemo e, BodyScaleCalibrator c, float alt, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            int pasos = Mathf.RoundToInt(seg / Dt);
            for (int i = 0; i < pasos; i++) r = e.Evaluar(Frame(alt), Dt, c);
            return r;
        }

        static ResultadoEvaluacion Remada(EvaluadorRemo e, BodyScaleCalibrator c)
        {
            Mantener(e, c, 0.3f, 0.5f);           // sube
            return Mantener(e, c, -0.8f, 0.5f);   // baja
        }

        [Test]
        public void SubirYBajarElBrazo_CuentaUnaRemada()
        {
            var e = new EvaluadorRemo(Parametros());
            Remada(e, Calibrar());
            Assert.AreEqual(1, e.Repeticiones);
        }

        [Test]
        public void AlLlegarALasRepeticionesObjetivo_SeCompleta()
        {
            var e = new EvaluadorRemo(Parametros(3));
            var c = Calibrar();
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0; i < 3; i++) r = Remada(e, c);
            Assert.IsTrue(r.Completado);
            Assert.AreEqual(1f, r.Progreso, 1e-4f);
        }

        [Test]
        public void SiElBrazoNoLlegaArriba_NoCuenta()
        {
            var e = new EvaluadorRemo(Parametros());
            var c = Calibrar();
            for (int i = 0; i < 5; i++) { Mantener(e, c, -0.8f, 0.5f); Mantener(e, c, 0.0f, 0.5f); }   // máximo 0.0 < 0.10
            Assert.AreEqual(0, e.Repeticiones);
        }

        [Test]
        public void SiElBrazoNoBajaDelTodo_NoCuenta()
        {
            var e = new EvaluadorRemo(Parametros());
            var c = Calibrar();
            Mantener(e, c, 0.3f, 0.5f);
            for (int i = 0; i < 5; i++) { Mantener(e, c, -0.3f, 0.5f); Mantener(e, c, 0.3f, 0.5f); }   // mínimo -0.3 > -0.5
            Assert.AreEqual(0, e.Repeticiones);
        }

        [Test]
        public void ElTemblorCercaDelUmbral_NoGeneraRemadas()
        {
            var e = new EvaluadorRemo(Parametros());
            var c = Calibrar();
            for (int i = 0; i < 90; i++) e.Evaluar(Frame(i % 2 == 0 ? 0.09f : 0.11f), Dt, c);
            Assert.AreEqual(0, e.Repeticiones);
        }

        [Test]
        public void PerderElTracking_NoCuentaUnaRemadaQueNadieVio()
        {
            var e = new EvaluadorRemo(Parametros());
            var c = Calibrar();
            Mantener(e, c, 0.3f, 0.5f);                                      // brazo arriba
            for (int i = 0; i < 30; i++) e.EvaluarSinTracking();             // sale de cuadro 1 s
            Mantener(e, c, -0.8f, 0.5f);                                     // reaparece ya abajo
            Assert.AreEqual(0, e.Repeticiones);
        }

        [Test]
        public void UnaPausaLarga_CuentaUnaInterrupcion()
        {
            var e = new EvaluadorRemo(Parametros(9));
            var c = Calibrar();
            Remada(e, c);
            Mantener(e, c, -0.8f, 7f);        // 7 s sin remar (límite: 6 s)
            Remada(e, c);
            Assert.AreEqual(2, e.Repeticiones);
            Assert.AreEqual(1, e.Metricas.Interrupciones);
        }

        [Test]
        public void LaMejorRacha_MideElTiempoSeguidoRemando()
        {
            var e = new EvaluadorRemo(Parametros(9));
            var c = Calibrar();
            for (int i = 0; i < 3; i++) Remada(e, c);                        // remadas cada ~1 s
            Assert.AreEqual(2.0f, e.Metricas.MejorRachaSeg, 0.2f);
            Assert.AreEqual(0, e.Metricas.Interrupciones);
        }

        [Test]
        public void LasRepeticiones_SeGuardanYSalenEnElCsv()
        {
            string dir = Path.Combine(Path.GetTempPath(), "em_remo_" + Guid.NewGuid().ToString("N"));
            try
            {
                var r = new RepositorioJson(dir);
                var u = r.CrearUsuario("Ana", "65-69");
                r.GuardarResultado(r.CrearSesion(u.id, "Derecha"), new ResultadoMinijuego
                {
                    Minijuego = "Remo", Completado = true, DuracionSeg = 30f, ProgresoFinal = 1f,
                    Repeticiones = 10, RepeticionesObjetivo = 10
                });

                string[] lineas = File.ReadAllLines(r.ExportarCsv());
                StringAssert.Contains("repeticiones", lineas[0]);
                StringAssert.Contains("Remo", lineas[1]);
                StringAssert.Contains(",10,10,", lineas[1]);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
