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
    /// Pruebas de las dificultades de "Rema el bote": retroceso con margen de gracia (Normal) y remo alternado
    /// con las dos manos (Difícil). "alt" = altura de cada muñeca sobre su hombro, en anchos de hombro.
    /// </summary>
    public class PruebasRemoDificultad
    {
        const float Dt = 1f / 30f;
        const float Ancho = 0.4f;
        const float Abajo = -0.8f, Arriba = 0.3f;

        static ParametrosEvaluacion Parametros() => new ParametrosEvaluacion
        {
            umbralPrincipal = 0.10f, umbralSecundario = -0.50f, repeticionesObjetivo = 10,
            pausaMaximaSeg = 6f, visibilidadMinima = 0.5f
        };

        static EvaluadorRemo Normal() => new EvaluadorRemo(Parametros()) { PerdidaPorSegundo = 0.025f, GraciaSeg = 3f };
        static EvaluadorRemo Dificil() => new EvaluadorRemo(Parametros()) { PerdidaPorSegundo = 0.04f, GraciaSeg = 2.5f, DosManosAlternas = true };

        static PoseFrame Frame(float altIzq, float altDer)
        {
            var hIzq = new Vector2(0.5f - Ancho / 2f, 0.5f);
            var hDer = new Vector2(0.5f + Ancho / 2f, 0.5f);
            return new PoseFrame
            {
                TieneCuerpo = true, HombroIzq = hIzq, HombroDer = hDer,
                MunecaIzq = new Vector2(hIzq.x, 0.5f - altIzq * Ancho),
                MunecaDer = new Vector2(hDer.x, 0.5f - altDer * Ancho),
                VisHombroIzq = 1f, VisHombroDer = 1f, VisMunecaIzq = 1f, VisMunecaDer = 1f
            };
        }

        static BodyScaleCalibrator Calibrar()
        {
            var c = new BodyScaleCalibrator();
            for (int i = 0; i < BodyScaleCalibrator.MuestrasRequeridas; i++) c.AcumularMuestra(Frame(Abajo, Abajo));
            return c;
        }

        static ResultadoEvaluacion Mantener(EvaluadorRemo e, BodyScaleCalibrator c, float altIzq, float altDer, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            int pasos = Mathf.RoundToInt(seg / Dt);
            for (int i = 0; i < pasos; i++) r = e.Evaluar(Frame(altIzq, altDer), Dt, c);
            return r;
        }

        // Una remada de ~1 s con la mano indicada (la otra queda abajo).
        static ResultadoEvaluacion Remada(EvaluadorRemo e, BodyScaleCalibrator c, Mano mano)
        {
            Mantener(e, c, mano == Mano.Izquierda ? Arriba : Abajo, mano == Mano.Derecha ? Arriba : Abajo, 0.5f);
            return Mantener(e, c, Abajo, Abajo, 0.5f);
        }

        [Test]
        public void Normal_RemarAUnRitmoConstante_NoPierdeYCompletaConLasRemadasDelObjetivo()
        {
            var e = Normal();
            var c = Calibrar();
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0; i < 10; i++) r = Remada(e, c, Mano.Derecha);
            Assert.IsTrue(r.Completado);
            Assert.AreEqual(10, e.Repeticiones);
        }

        [Test]
        public void Normal_UnaPausaLarga_HaceRetrocederLaBarra()
        {
            var e = Normal();
            var c = Calibrar();
            for (int i = 0; i < 3; i++) Remada(e, c, Mano.Derecha);   // barra en 0.30
            Mantener(e, c, Abajo, Abajo, 7f);                          // 3 s de gracia y luego pierde 2.5 %/s
            Assert.IsTrue(e.Retrocediendo);
            Assert.AreEqual(0.19f, e.Progreso, 0.02f);
        }

        [Test]
        public void Normal_LaBarraNuncaBajaDeCero()
        {
            var e = Normal();
            var c = Calibrar();
            Remada(e, c, Mano.Derecha);
            Mantener(e, c, Abajo, Abajo, 20f);
            Assert.AreEqual(0f, e.Progreso, 1e-6f);
        }

        [Test]
        public void Normal_SinHaberRemadoNunca_NoHayRetroceso()
        {
            var e = Normal();
            Mantener(e, Calibrar(), Abajo, Abajo, 10f);
            Assert.AreEqual(0f, e.Progreso, 1e-6f);
            Assert.IsFalse(e.Retrocediendo);
        }

        [Test]
        public void Facil_SinCambios_UnaPausaNoQuitaBarra()
        {
            var e = new EvaluadorRemo(Parametros());
            var c = Calibrar();
            for (int i = 0; i < 3; i++) Remada(e, c, Mano.Derecha);
            Mantener(e, c, Abajo, Abajo, 10f);
            Assert.AreEqual(0.3f, e.Progreso, 1e-4f);
        }

        [Test]
        public void Dificil_IzquierdaYLuegoDerecha_Cuentan()
        {
            var e = Dificil();
            var c = Calibrar();
            Remada(e, c, Mano.Izquierda);
            Assert.AreEqual(1, e.Repeticiones);
            Remada(e, c, Mano.Derecha);
            Assert.AreEqual(2, e.Repeticiones);
            Assert.AreEqual(0, e.Metricas.Errores);
        }

        [Test]
        public void Dificil_RepetirLaMismaMano_NoCuentaYSeAnotaComoError()
        {
            var e = Dificil();
            var c = Calibrar();
            Remada(e, c, Mano.Izquierda);
            Remada(e, c, Mano.Izquierda);
            Assert.AreEqual(1, e.Repeticiones);
            Assert.AreEqual(1, e.Metricas.Errores);
            Assert.AreEqual(Mano.Derecha, e.ManoSiguiente);
        }

        [Test]
        public void Dificil_SeEmpiezaConLaIzquierda()
        {
            var e = Dificil();
            Remada(e, Calibrar(), Mano.Derecha);
            Assert.AreEqual(0, e.Repeticiones);
            Assert.AreEqual(1, e.Metricas.Errores);
        }

        [Test]
        public void LaDificultad_SaleEnElCsv()
        {
            string dir = Path.Combine(Path.GetTempPath(), "em_dif_" + Guid.NewGuid().ToString("N"));
            try
            {
                var r = new RepositorioJson(dir);
                var u = r.CrearUsuario("Ana", "65-69");
                r.GuardarResultado(r.CrearSesion(u.id, "Derecha"), new ResultadoMinijuego
                {
                    Minijuego = "Remo", Dificultad = "Normal", Completado = true, Repeticiones = 12, RepeticionesObjetivo = 10
                });

                string[] lineas = File.ReadAllLines(r.ExportarCsv());
                StringAssert.Contains("minijuego,dificultad,", lineas[0]);
                StringAssert.Contains(",Remo,Normal,", lineas[1]);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
