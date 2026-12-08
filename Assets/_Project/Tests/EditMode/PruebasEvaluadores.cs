using NUnit.Framework;
using UnityEngine;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de la lógica pura (sin cámara, sin escena). Window > General > Test Runner > EditMode.
    /// "alt" = altura de la muñeca sobre su hombro, en anchos de hombro (negativo = por debajo).
    /// Brazo relajado colgando ~ -1.7 (estimación aproximada).
    /// </summary>
    public class PruebasEvaluadores
    {
        const float Dt = 1f / 30f;

        static PoseFrame Construir(float ancho, float altIzq, float altDer, float vis = 1f)
        {
            var hIzq = new Vector2(0.5f - ancho / 2f, 0.5f);
            var hDer = new Vector2(0.5f + ancho / 2f, 0.5f);
            return new PoseFrame
            {
                TieneCuerpo = true,
                HombroIzq = hIzq, HombroDer = hDer,
                MunecaIzq = new Vector2(hIzq.x, 0.5f - altIzq * ancho),
                MunecaDer = new Vector2(hDer.x, 0.5f - altDer * ancho),
                VisHombroIzq = vis, VisHombroDer = vis, VisMunecaIzq = vis, VisMunecaDer = vis
            };
        }

        static BodyScaleCalibrator Calibrar(float ancho)
        {
            var c = new BodyScaleCalibrator();
            for (int i = 0; i < BodyScaleCalibrator.MuestrasRequeridas; i++)
                c.AcumularMuestra(Construir(ancho, 0f, 0f));
            return c;
        }

        static ResultadoEvaluacion Simular(EvaluadorBase e, BodyScaleCalibrator c, PoseFrame f, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            int pasos = Mathf.RoundToInt(seg / Dt);
            for (int i = 0; i < pasos; i++) r = e.Evaluar(f, Dt, c);
            return r;
        }

        static void SimularSinTracking(EvaluadorBase e, float seg)
        {
            int pasos = Mathf.RoundToInt(seg / Dt);
            for (int i = 0; i < pasos; i++) e.EvaluarSinTracking();
        }

        [Test]
        public void Sostenida_BrazoArriba_CompletaAlPasarElTiempoObjetivo()
        {
            var e = new EvaluadorPosturaSostenida(new ParametrosEvaluacion { tiempoObjetivoSeg = 5f, umbralPrincipal = 0.15f });
            var r = Simular(e, Calibrar(0.4f), Construir(0.4f, 0f, 0.6f), 5.5f);
            Assert.IsTrue(r.Completado);
        }

        [Test]
        public void Sostenida_BrazoAbajo_NoCompleta()
        {
            var e = new EvaluadorPosturaSostenida(new ParametrosEvaluacion { tiempoObjetivoSeg = 5f, umbralPrincipal = 0.15f });
            var r = Simular(e, Calibrar(0.4f), Construir(0.4f, 0f, -1.7f), 10f);
            Assert.IsFalse(r.Completado);
            Assert.Less(r.Progreso, 0.1f);
        }

        [Test]
        public void Simetria_BrazosCaidos_NoCuentaComoExito()
        {
            // Regresión: sin la condición de elevación, dif = 0 cumpliría siempre.
            var e = new EvaluadorSimetria(new ParametrosEvaluacion { tiempoObjetivoSeg = 4f, umbralPrincipal = 0.2f, umbralSecundario = -0.3f });
            var r = Simular(e, Calibrar(0.4f), Construir(0.4f, -1.7f, -1.7f), 10f);
            Assert.IsFalse(r.Completado);
        }

        [Test]
        public void Simetria_BrazosNivelados_Completa()
        {
            var e = new EvaluadorSimetria(new ParametrosEvaluacion { tiempoObjetivoSeg = 4f, umbralPrincipal = 0.2f, umbralSecundario = -0.3f });
            var r = Simular(e, Calibrar(0.4f), Construir(0.4f, 0.1f, 0.1f), 4.5f);
            Assert.IsTrue(r.Completado);
        }

        [Test]
        public void Simetria_BrazosDesnivelados_NoCompleta()
        {
            var e = new EvaluadorSimetria(new ParametrosEvaluacion { tiempoObjetivoSeg = 4f, umbralPrincipal = 0.2f, umbralSecundario = -0.3f });
            var r = Simular(e, Calibrar(0.4f), Construir(0.4f, 0.6f, 0.0f), 10f);
            Assert.IsFalse(r.Completado);
        }

        [Test]
        public void Normalizacion_MismaPostura_MismoResultadoADistintaDistancia()
        {
            var p = new ParametrosEvaluacion { tiempoObjetivoSeg = 5f, umbralPrincipal = 0.15f };
            foreach (float ancho in new[] { 0.4f, 0.15f })
            {
                var cumple = Simular(new EvaluadorPosturaSostenida(p), Calibrar(ancho), Construir(ancho, 0f, 0.6f), 5.5f);
                var noCumple = Simular(new EvaluadorPosturaSostenida(p), Calibrar(ancho), Construir(ancho, 0f, 0.05f), 10f);
                Assert.IsTrue(cumple.Completado, "ancho " + ancho);
                Assert.IsFalse(noCumple.Completado, "ancho " + ancho);
            }
        }

        [Test]
        public void PerderTracking_NoGeneraInterrupciones()
        {
            var e = new EvaluadorPosturaSostenida(new ParametrosEvaluacion { tiempoObjetivoSeg = 60f });
            var c = Calibrar(0.4f);
            var arriba = Construir(0.4f, 0f, 0.6f);
            Simular(e, c, arriba, 2f);
            SimularSinTracking(e, 3f);
            Simular(e, c, arriba, 1f);
            Assert.AreEqual(0, e.Metricas.Interrupciones);
        }

        [Test]
        public void Interrupcion_SoloSeCuentaTrasSuperarLaTolerancia()
        {
            var e = new EvaluadorPosturaSostenida(new ParametrosEvaluacion { tiempoObjetivoSeg = 60f, toleranciaPerdidaSeg = 0.25f });
            var c = Calibrar(0.4f);
            var arriba = Construir(0.4f, 0f, 0.6f);
            var abajo = Construir(0.4f, 0f, -1.7f);

            Simular(e, c, arriba, 2f);
            Simular(e, c, abajo, 0.1f);   // parpadeo corto: dentro de la tolerancia
            Simular(e, c, arriba, 1f);
            Assert.AreEqual(0, e.Metricas.Interrupciones, "un parpadeo no es interrupción");

            Simular(e, c, abajo, 1f);     // pérdida real
            Assert.AreEqual(1, e.Metricas.Interrupciones);
        }

        [Test]
        public void Calibrador_IgnoraMuestrasConHombrosPocoVisibles()
        {
            var c = new BodyScaleCalibrator();
            for (int i = 0; i < 100; i++) c.AcumularMuestra(Construir(0.4f, 0f, 0f, vis: 0.2f));
            Assert.IsFalse(c.EstaCalibrado);
        }
    }
}
