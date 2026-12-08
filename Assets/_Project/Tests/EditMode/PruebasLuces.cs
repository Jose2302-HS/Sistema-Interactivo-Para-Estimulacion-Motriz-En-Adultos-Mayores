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
    /// Pruebas de "Toca la luz". "alt" = altura de cada muñeca sobre su hombro, en anchos de hombro.
    /// Con retardo fijo de 1 s las pruebas no dependen del azar, salvo el lado de cada luz (se lee de ObjetivoActual).
    /// </summary>
    public class PruebasLuces
    {
        const float Dt = 1f / 30f;
        const float Ancho = 0.4f;
        const float Bajo = -0.9f;   // mano en reposo (abajo del umbral -0.5)
        const float Alto = 0.4f;    // mano levantada (sobre el umbral 0.0)

        static ParametrosEvaluacion Parametros(int rondas = 3) => new ParametrosEvaluacion
        {
            umbralPrincipal = 0.0f, umbralSecundario = -0.5f, repeticionesObjetivo = rondas,
            retardoMinSeg = 1f, retardoMaxSeg = 1f, tiempoConfirmacionSeg = 0.4f, pausaAciertoSeg = 1f,
            visibilidadMinima = 0.5f
        };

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
            for (int i = 0; i < BodyScaleCalibrator.MuestrasRequeridas; i++) c.AcumularMuestra(Frame(Bajo, Bajo));
            return c;
        }

        static ResultadoEvaluacion Mantener(EvaluadorLuces e, BodyScaleCalibrator c, float altIzq, float altDer, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            int pasos = Mathf.RoundToInt(seg / Dt);
            for (int i = 0; i < pasos; i++) r = e.Evaluar(Frame(altIzq, altDer), Dt, c);
            return r;
        }

        // Espera con las dos manos abajo hasta que se enciende la luz.
        static void HastaLaLuz(EvaluadorLuces e, BodyScaleCalibrator c)
        {
            for (int i = 0; i < 300 && e.Fase != FaseLuces.LuzEncendida; i++) e.Evaluar(Frame(Bajo, Bajo), Dt, c);
        }

        static ResultadoEvaluacion Levantar(EvaluadorLuces e, BodyScaleCalibrator c, Mano lado, float seg)
        {
            return Mantener(e, c, lado == Mano.Izquierda ? Alto : Bajo, lado == Mano.Derecha ? Alto : Bajo, seg);
        }

        static Mano Opuesta(Mano m) => m == Mano.Izquierda ? Mano.Derecha : Mano.Izquierda;

        // Lado de la luz simple actual. Estas pruebas usan solo luces simples (sin proporción de luces dobles).
        static Mano Lado(EvaluadorLuces e)
        {
            Assert.AreNotEqual(ObjetivoLuz.Ambas, e.ObjetivoActual, "estas pruebas no deben tener luces dobles");
            return e.ObjetivoActual == ObjetivoLuz.Izquierda ? Mano.Izquierda : Mano.Derecha;
        }

        [Test]
        public void LaLuzNoSeEnciende_SiUnaManoSigueArriba()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            Mantener(e, Calibrar(), Bajo, Alto, 5f);
            Assert.AreEqual(FaseLuces.Esperando, e.Fase);
        }

        [Test]
        public void LaLuzSeEnciende_ConLasDosManosAbajo()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            Mantener(e, Calibrar(), Bajo, Bajo, 1.2f);
            Assert.AreEqual(FaseLuces.LuzEncendida, e.Fase);
        }

        [Test]
        public void LevantarLaManoDelLadoDeLaLuz_Acierta()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var c = Calibrar();
            HastaLaLuz(e, c);
            Levantar(e, c, Lado(e), 0.6f);
            Assert.AreEqual(1, e.Rondas);
            Assert.AreEqual(FaseLuces.Acierto, e.Fase);
        }

        [Test]
        public void LevantarLaManoDelOtroLado_CuentaUnErrorSinPenalizar()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var c = Calibrar();
            HastaLaLuz(e, c);
            Mano lado = Lado(e);

            Levantar(e, c, Opuesta(lado), 1f);
            Assert.AreEqual(1, e.Metricas.Errores);
            Assert.AreEqual(0, e.Rondas);
            Assert.AreEqual(FaseLuces.LuzEncendida, e.Fase, "la luz sigue encendida: no se castiga");

            Mantener(e, c, Bajo, Bajo, 0.3f);
            Levantar(e, c, lado, 0.6f);
            Assert.AreEqual(1, e.Rondas);
        }

        [Test]
        public void ConLasDosManosArriba_NoCuentaNiAciertoNiError()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var c = Calibrar();
            HastaLaLuz(e, c);
            Mantener(e, c, Alto, Alto, 2f);
            Assert.AreEqual(0, e.Rondas);
            Assert.AreEqual(0, e.Metricas.Errores);
        }

        [Test]
        public void UnToqueMuyBreve_NoCuenta()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var c = Calibrar();
            HastaLaLuz(e, c);
            Levantar(e, c, Lado(e), 0.2f);       // menos que el tiempo de confirmación (0.4 s)
            Mantener(e, c, Bajo, Bajo, 0.5f);
            Assert.AreEqual(0, e.Rondas);
        }

        [Test]
        public void ElTiempoDeReaccion_SeMideDesdeQueSeEnciendeLaLuz()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var c = Calibrar();
            HastaLaLuz(e, c);
            Mantener(e, c, Bajo, Bajo, 1.0f);           // tarda 1 s en reaccionar
            Levantar(e, c, Lado(e), 0.6f);
            Assert.AreEqual(1.0f, e.Metricas.TiempoReaccionMedioSeg, 0.1f);
        }

        [Test]
        public void AlCompletarLasRondas_SeCompleta()
        {
            var e = new EvaluadorLuces(Parametros(3), 1);
            var c = Calibrar();
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0; i < 3; i++)
            {
                HastaLaLuz(e, c);
                Levantar(e, c, Lado(e), 0.6f);
                r = Mantener(e, c, Bajo, Bajo, 1.1f);
            }
            Assert.IsTrue(r.Completado);
            Assert.AreEqual(1f, r.Progreso, 1e-4f);
        }

        [Test]
        public void PerderElTracking_PausaElTiempoDeReaccion()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var c = Calibrar();
            HastaLaLuz(e, c);
            for (int i = 0; i < 150; i++) e.EvaluarSinTracking();   // 5 s sin verlo
            Levantar(e, c, Lado(e), 0.6f);
            Assert.AreEqual(1, e.Rondas);
            Assert.Less(e.Metricas.TiempoReaccionMedioSeg, 0.5f);
        }

        [Test]
        public void NuncaHayMasDeDosLucesSeguidasDelMismoLado()
        {
            var e = new EvaluadorLuces(Parametros(200), 7);
            var c = Calibrar();
            int seguidas = 0, maximo = 0;
            Mano anterior = Mano.Derecha;
            for (int i = 0; i < 60; i++)
            {
                HastaLaLuz(e, c);
                seguidas = (i > 0 && Lado(e) == anterior) ? seguidas + 1 : 1;
                maximo = Mathf.Max(maximo, seguidas);
                anterior = Lado(e);
                Levantar(e, c, Lado(e), 0.6f);
                Mantener(e, c, Bajo, Bajo, 1.1f);
            }
            Assert.LessOrEqual(maximo, 2);
        }

        [Test]
        public void ElTiempoDeReaccionYLosErrores_SalenEnElCsv()
        {
            string dir = Path.Combine(Path.GetTempPath(), "em_luces_" + Guid.NewGuid().ToString("N"));
            try
            {
                var r = new RepositorioJson(dir);
                var u = r.CrearUsuario("Ana", "65-69");
                r.GuardarResultado(r.CrearSesion(u.id, "Derecha"), new ResultadoMinijuego
                {
                    Minijuego = "Luces", Completado = true, Repeticiones = 8, RepeticionesObjetivo = 8,
                    TiempoReaccionMedioSeg = 1.25f, Errores = 2
                });

                string[] lineas = File.ReadAllLines(r.ExportarCsv());
                StringAssert.Contains("tiempo_reaccion_medio_seg", lineas[0]);
                StringAssert.Contains("errores", lineas[0]);
                StringAssert.Contains(",8,8,1.25,2,", lineas[1]);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
