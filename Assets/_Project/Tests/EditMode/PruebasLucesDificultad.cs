using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Evaluation;
using EstimulacionMotriz.Minigames;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de las dificultades de "Toca la luz": cantidad de luces, ritmo y luces dobles (levantar las dos manos).
    /// "alt" = altura de cada muñeca sobre su hombro, en anchos de hombro.
    /// </summary>
    public class PruebasLucesDificultad
    {
        const float Dt = 1f / 30f;
        const float Ancho = 0.4f;
        const float Bajo = -0.9f, Alto = 0.4f;
        const float TercioDobles = 1f / 3f;

        static ParametrosEvaluacion Parametros(int luces) => new ParametrosEvaluacion
        {
            umbralPrincipal = 0.0f, umbralSecundario = -0.5f, repeticionesObjetivo = luces,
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

        static void HastaLaLuz(EvaluadorLuces e, BodyScaleCalibrator c)
        {
            for (int i = 0; i < 300 && e.Fase != FaseLuces.LuzEncendida; i++) e.Evaluar(Frame(Bajo, Bajo), Dt, c);
        }

        // Hace lo que pide la luz actual (simple o doble) durante 'seg' segundos.
        static ResultadoEvaluacion Responder(EvaluadorLuces e, BodyScaleCalibrator c, float seg = 0.6f)
        {
            switch (e.ObjetivoActual)
            {
                case ObjetivoLuz.Ambas: return Mantener(e, c, Alto, Alto, seg);
                case ObjetivoLuz.Izquierda: return Mantener(e, c, Alto, Bajo, seg);
                default: return Mantener(e, c, Bajo, Alto, seg);
            }
        }

        // Responde bien a las luces simples hasta que le toca una doble; la deja ENCENDIDA y devuelve el evaluador listo.
        static void HastaUnaLuzDoble(EvaluadorLuces e, BodyScaleCalibrator c)
        {
            for (int i = 0; i < 12; i++)
            {
                HastaLaLuz(e, c);
                if (e.ObjetivoActual == ObjetivoLuz.Ambas) return;
                Responder(e, c);
                Mantener(e, c, Bajo, Bajo, 1.2f);   // baja las manos y deja pasar la pausa del acierto
            }
            Assert.Fail("no apareció ninguna luz doble en 12 luces");
        }

        // ------------------------------------------------------------------ la secuencia

        [Test]
        public void Dificil_TieneLaCantidadExactaDeLucesDobles_BienRepartidas()
        {
            for (int semilla = 1; semilla <= 40; semilla++)
            {
                var sec = new EvaluadorLuces(Parametros(12), semilla, TercioDobles).Secuencia;
                Assert.AreEqual(12, sec.Count);

                int dobles = 0, igualesSeguidas = 0;
                ObjetivoLuz anterior = ObjetivoLuz.Ambas;
                for (int i = 0; i < sec.Count; i++)
                {
                    if (sec[i] == ObjetivoLuz.Ambas)
                    {
                        dobles++;
                        Assert.GreaterOrEqual(i, 2, "semilla " + semilla + ": una doble en las 2 primeras luces");
                        if (i > 0) Assert.AreNotEqual(ObjetivoLuz.Ambas, sec[i - 1], "semilla " + semilla + ": dos dobles seguidas");
                        igualesSeguidas = 0;
                    }
                    else
                    {
                        igualesSeguidas = sec[i] == anterior ? igualesSeguidas + 1 : 1;
                        Assert.LessOrEqual(igualesSeguidas, 2, "semilla " + semilla + ": más de 2 luces seguidas del mismo lado");
                    }
                    anterior = sec[i];
                }
                Assert.AreEqual(4, dobles, "semilla " + semilla);
            }
        }

        [Test]
        public void SinProporcion_NoHayLucesDobles()
        {
            var sec = new EvaluadorLuces(Parametros(10), 5, 0f).Secuencia;
            Assert.AreEqual(10, sec.Count);
            Assert.IsFalse(new List<ObjetivoLuz>(sec).Contains(ObjetivoLuz.Ambas));
        }

        [Test]
        public void LaSecuencia_TieneTantasLucesComoElObjetivo()
        {
            foreach (int n in new[] { 7, 10, 12 })
                Assert.AreEqual(n, new EvaluadorLuces(Parametros(n), 1, 0f).Secuencia.Count);
        }

        // ------------------------------------------------------------------ luces dobles

        [Test]
        public void LuzDoble_ConUnaSolaMano_NoCuentaNiEsError()
        {
            var e = new EvaluadorLuces(Parametros(12), 3, TercioDobles);
            var c = Calibrar();
            HastaUnaLuzDoble(e, c);
            int antes = e.Rondas;

            Mantener(e, c, Alto, Bajo, 1.0f);   // solo la izquierda
            Assert.AreEqual(antes, e.Rondas);
            Assert.AreEqual(0, e.Metricas.Errores);
            Assert.AreEqual(FaseLuces.LuzEncendida, e.Fase);
        }

        [Test]
        public void LuzDoble_ConLasDosManos_Acierta()
        {
            var e = new EvaluadorLuces(Parametros(12), 3, TercioDobles);
            var c = Calibrar();
            HastaUnaLuzDoble(e, c);
            int antes = e.Rondas;

            Mantener(e, c, Alto, Alto, 0.6f);
            Assert.AreEqual(antes + 1, e.Rondas);
            Assert.AreEqual(FaseLuces.Acierto, e.Fase);
        }

        [Test]
        public void LuzDoble_ElTiempoDeReaccion_LlegaHastaQueSubeLaSegundaMano()
        {
            var e = new EvaluadorLuces(Parametros(12), 3, TercioDobles);
            var c = Calibrar();
            HastaUnaLuzDoble(e, c);
            float sumaAntes = e.Metricas.TiempoReaccionMedioSeg * e.Rondas;

            Mantener(e, c, Bajo, Bajo, 1.0f);   // tarda 1 s en empezar
            Mantener(e, c, Alto, Bajo, 0.5f);   // sube la izquierda
            Mantener(e, c, Alto, Alto, 0.6f);   // sube también la derecha y se mantiene

            float reaccion = e.Metricas.TiempoReaccionMedioSeg * e.Rondas - sumaAntes;
            Assert.AreEqual(1.5f, reaccion, 0.12f);
        }

        [Test]
        public void LuzDoble_UnToqueMuyBreve_NoCuenta()
        {
            var e = new EvaluadorLuces(Parametros(12), 3, TercioDobles);
            var c = Calibrar();
            HastaUnaLuzDoble(e, c);
            int antes = e.Rondas;

            Mantener(e, c, Alto, Alto, 0.2f);   // menos que la confirmación (0.4 s)
            Mantener(e, c, Bajo, Bajo, 0.5f);
            Assert.AreEqual(antes, e.Rondas);
        }

        [Test]
        public void Dificil_SeCompletaConLasDoceLuces()
        {
            var e = new EvaluadorLuces(Parametros(12), 3, TercioDobles);
            var c = Calibrar();
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0; i < 12; i++)
            {
                HastaLaLuz(e, c);
                Responder(e, c);
                r = Mantener(e, c, Bajo, Bajo, 1.2f);
            }
            Assert.IsTrue(r.Completado);
            Assert.AreEqual(12, e.Rondas);
            Assert.AreEqual(0, e.Metricas.Errores);
        }

        // ------------------------------------------------------------------ ajustes por dificultad

        [Test]
        public void Ajustes_Facil7_Normal10_Dificil12()
        {
            Assert.AreEqual(7, AjusteLuces.PorDefecto(Dificultad.Facil).luces);
            Assert.AreEqual(10, AjusteLuces.PorDefecto(Dificultad.Normal).luces);
            Assert.AreEqual(12, AjusteLuces.PorDefecto(Dificultad.Dificil).luces);
        }

        [Test]
        public void Ajustes_LasLucesApareceCadaVezMasRapido_YSoloDificilTieneDobles()
        {
            var f = AjusteLuces.PorDefecto(Dificultad.Facil);
            var n = AjusteLuces.PorDefecto(Dificultad.Normal);
            var d = AjusteLuces.PorDefecto(Dificultad.Dificil);

            Assert.Greater(f.EsperaMediaSeg, n.EsperaMediaSeg, "Normal debe ser más rápido que Fácil");
            Assert.Greater(n.EsperaMediaSeg, d.EsperaMediaSeg, "Difícil debe ser más rápido que Normal");
            Assert.GreaterOrEqual(f.pausaAciertoSeg, n.pausaAciertoSeg);
            Assert.GreaterOrEqual(n.pausaAciertoSeg, d.pausaAciertoSeg);

            Assert.AreEqual(0f, f.proporcionDosManos);
            Assert.AreEqual(0f, n.proporcionDosManos);
            Assert.Greater(d.proporcionDosManos, 0f);
        }

        [Test]
        public void Clonar_NoModificaElOriginal()
        {
            var original = Parametros(8);
            var copia = original.Clonar();
            copia.repeticionesObjetivo = 12;
            copia.retardoMinSeg = 9f;
            Assert.AreEqual(8, original.repeticionesObjetivo);
            Assert.AreEqual(1f, original.retardoMinSeg);
        }
    }
}
