using NUnit.Framework;
using UnityEngine;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Evaluation;
using EstimulacionMotriz.Minigames;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de "Sigue el círculo" con varios círculos: barra por círculo, pausa entre círculos, pérdida de barra
    /// (Normal 5 % y Difícil 8 % por segundo), tolerancia al temblor y recorridos de cada círculo.
    /// "Siguiendo" = la muñeca derecha está sobre el círculo; "lejos" = está a más de un ancho de hombro de él.
    /// </summary>
    public class PruebasTrayectoria
    {
        const float Dt = 1f / 30f;
        static readonly Vector2 Objetivo = new Vector2(0.62f, 0.30f);

        static ParametrosEvaluacion Parametros(float tolerancia) => new ParametrosEvaluacion
        {
            umbralPrincipal = 0.25f, toleranciaPerdidaSeg = tolerancia, visibilidadMinima = 0.5f
        };

        static EvaluadorTrayectoria Crear(int circulos, float perdida, float tolerancia = 0f) =>
            new EvaluadorTrayectoria(Parametros(tolerancia))
            {
                TotalCirculos = circulos, SegundosPorCirculo = 8f, PerdidaPorSegundo = perdida,
                PausaEntreCirculosSeg = 1.5f, PosicionObjetivo = Objetivo
            };

        static PoseFrame Frame(bool siguiendo)
        {
            return new PoseFrame
            {
                TieneCuerpo = true,
                HombroIzq = new Vector2(0.3f, 0.5f), HombroDer = new Vector2(0.7f, 0.5f),   // ancho de hombros = 0.4
                MunecaIzq = new Vector2(0.3f, 0.9f),
                MunecaDer = siguiendo ? Objetivo : Objetivo + new Vector2(0.5f, 0f),
                VisHombroIzq = 1f, VisHombroDer = 1f, VisMunecaIzq = 1f, VisMunecaDer = 1f
            };
        }

        static BodyScaleCalibrator Calibrar()
        {
            var c = new BodyScaleCalibrator();
            for (int i = 0; i < BodyScaleCalibrator.MuestrasRequeridas; i++) c.AcumularMuestra(Frame(true));
            return c;
        }

        static ResultadoEvaluacion Mantener(EvaluadorTrayectoria e, BodyScaleCalibrator c, bool siguiendo, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            int pasos = Mathf.RoundToInt(seg / Dt);
            for (int i = 0; i < pasos; i++) r = e.Evaluar(Frame(siguiendo), Dt, c);
            return r;
        }

        // ------------------------------------------------------------------ círculos y pausa

        [Test]
        public void OchoSegundosSiguiendo_CompletanElCirculo_YElSiguienteSaleTrasLaPausa()
        {
            var e = Crear(2, 0f);
            var c = Calibrar();

            var r = Mantener(e, c, true, 8.1f);
            Assert.AreEqual(1f, r.Progreso, 1e-4f);
            Assert.AreEqual(FaseTrayectoria.Transicion, e.Fase);
            Assert.AreEqual(1, e.Completados);
            Assert.AreEqual(0, e.Circulo);
            Assert.IsFalse(r.Completado, "queda otro círculo");

            r = Mantener(e, c, false, 1.6f);   // pasa la pausa de 1.5 s
            Assert.AreEqual(1, e.Circulo);
            Assert.AreEqual(0f, r.Progreso, 1e-4f, "la barra empieza de nuevo en el siguiente círculo");
            Assert.AreEqual(FaseTrayectoria.Siguiendo, e.Fase);
        }

        [Test]
        public void AlTerminarElUltimoCirculo_SeCompleta_YSeGuardanLosCirculos()
        {
            var e = Crear(2, 0f);
            var c = Calibrar();
            Mantener(e, c, true, 8.1f);
            Mantener(e, c, false, 1.6f);
            var r = Mantener(e, c, true, 8.1f);

            Assert.IsTrue(r.Completado);
            Assert.AreEqual(2, e.Metricas.Repeticiones);
            Assert.AreEqual(2, e.Metricas.RepeticionesObjetivo);
        }

        [Test]
        public void EnLaPausaEntreCirculos_NoHayPerdidaNiAvance()
        {
            var e = Crear(2, 0.08f);
            var c = Calibrar();
            Mantener(e, c, true, 8.1f);
            var r = Mantener(e, c, false, 1.0f);   // dentro de la pausa
            Assert.AreEqual(1f, r.Progreso, 1e-4f);
            Assert.AreEqual(FaseTrayectoria.Transicion, e.Fase);
        }

        [Test]
        public void DificilConCincoCirculos_SeCompletaSiSeSigueTodo()
        {
            var e = Crear(5, 0.08f);
            var c = Calibrar();
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0; i < 5; i++)
            {
                r = Mantener(e, c, true, 8.1f);
                if (i < 4) Mantener(e, c, false, 1.6f);
            }
            Assert.IsTrue(r.Completado);
            Assert.AreEqual(5, e.Completados);
        }

        [Test]
        public void DespuesDeCompletarTodo_SeguirEvaluando_NoCambiaElResultado()
        {
            var e = Crear(1, 0f);
            var c = Calibrar();
            Mantener(e, c, true, 8.1f);
            var r = Mantener(e, c, true, 5f);   // se siguen evaluando cuadros después del final

            Assert.IsTrue(r.Completado);
            Assert.AreEqual(1, e.Completados, "no debe contar círculos de más");
            Assert.AreEqual(1, e.Metricas.Repeticiones);
            Assert.AreEqual(1f, r.Progreso, 1e-4f);
        }

        // ------------------------------------------------------------------ pérdida de barra

        [Test]
        public void Facil_AlejarseNoQuitaProgreso()
        {
            var e = Crear(2, 0f);
            var c = Calibrar();
            Mantener(e, c, true, 4f);
            var r = Mantener(e, c, false, 6f);
            Assert.AreEqual(0.5f, r.Progreso, 0.01f);
        }

        [Test]
        public void Normal_AlejarseBajaLaBarraUnCincoPorCientoPorSegundo()
        {
            var e = Crear(3, 0.05f);
            var c = Calibrar();
            Mantener(e, c, true, 4f);                       // 0.50
            var r = Mantener(e, c, false, 4f);              // pierde 4 s x 5 % = 20 %
            Assert.AreEqual(0.30f, r.Progreso, 0.01f);
        }

        [Test]
        public void Dificil_AlejarseBajaLaBarraUnOchoPorCientoPorSegundo()
        {
            var e = Crear(5, 0.08f);
            var c = Calibrar();
            Mantener(e, c, true, 4f);                       // 0.50
            var r = Mantener(e, c, false, 3f);              // pierde 3 s x 8 % = 24 %
            Assert.AreEqual(0.26f, r.Progreso, 0.01f);
        }

        [Test]
        public void LaBarraNuncaBajaDeCero()
        {
            var e = Crear(5, 0.08f);
            var c = Calibrar();
            Mantener(e, c, true, 1f);
            var r = Mantener(e, c, false, 20f);
            Assert.AreEqual(0f, r.Progreso, 1e-6f);
        }

        // ------------------------------------------------------------------ tracking y tolerancia

        [Test]
        public void PerderElTracking_CongelaElProgreso()
        {
            var e = Crear(5, 0.08f);
            var c = Calibrar();
            Mantener(e, c, true, 4f);
            for (int i = 0; i < 300; i++) e.EvaluarSinTracking();   // 10 s sin verlo, con pérdida activa
            Assert.AreEqual(0.5f, e.Progreso, 0.02f);
        }

        [Test]
        public void UnTropiezoBreve_DentroDeLaTolerancia_NoBajaLaBarra()
        {
            var e = Crear(3, 0.05f, 0.25f);
            var c = Calibrar();
            Mantener(e, c, true, 4f);
            Mantener(e, c, false, 0.2f);   // menos que la tolerancia: se perdona
            var r = Mantener(e, c, true, 0.5f);
            Assert.AreEqual(0.5875f, r.Progreso, 0.02f);
        }

        [Test]
        public void AlEmpezarUnCirculo_LaToleranciaNoRegalaProgreso()
        {
            var e = Crear(2, 0.08f, 0.25f);
            var c = Calibrar();
            Mantener(e, c, true, 8.1f);
            Mantener(e, c, false, 1.6f);                 // empieza el segundo círculo
            var r = Mantener(e, c, false, 2f);           // la mano nunca lo siguió
            Assert.AreEqual(0f, r.Progreso, 1e-6f);
        }

        // ------------------------------------------------------------------ ajustes y recorridos

        [Test]
        public void Ajustes_Facil2_Normal3_Dificil5_ConSusPerdidas()
        {
            var f = AjusteTrayectoria.PorDefecto(Dificultad.Facil);
            var n = AjusteTrayectoria.PorDefecto(Dificultad.Normal);
            var d = AjusteTrayectoria.PorDefecto(Dificultad.Dificil);

            Assert.AreEqual(2, f.circulos);
            Assert.AreEqual(3, n.circulos);
            Assert.AreEqual(5, d.circulos);
            Assert.AreEqual(0f, f.perdidaPct);
            Assert.AreEqual(5f, n.perdidaPct);
            Assert.AreEqual(8f, d.perdidaPct);
            Assert.AreEqual(8f, f.segundosPorCirculo);
            Assert.AreEqual(8f, n.segundosPorCirculo);
            Assert.AreEqual(8f, d.segundosPorCirculo);
        }

        [Test]
        public void Ajustes_LosCirculosVanCadaVezMasRapido()
        {
            var f = AjusteTrayectoria.PorDefecto(Dificultad.Facil);
            var n = AjusteTrayectoria.PorDefecto(Dificultad.Normal);
            var d = AjusteTrayectoria.PorDefecto(Dificultad.Dificil);
            Assert.Greater(f.periodoSeg, n.periodoSeg, "Normal debe ser más rápido que Fácil");
            Assert.Greater(n.periodoSeg, d.periodoSeg, "Difícil debe ser más rápido que Normal");
            Assert.AreEqual(14f, f.periodoSeg, "Fácil conserva la velocidad de siempre");
        }

        [Test]
        public void Patrones_CadaCirculoVaEnOtraDireccionQueElAnterior()
        {
            for (int i = 0; i < 12; i++)
            {
                var a = PatronesTrayectoria.Para(i);
                var b = PatronesTrayectoria.Para(i + 1);
                bool igual = a.radioX == b.radioX && a.radioY == b.radioY && a.sentido == b.sentido
                             && Mathf.Approximately(a.anguloInicial, b.anguloInicial);
                Assert.IsFalse(igual, "los círculos " + i + " y " + (i + 1) + " tienen el mismo recorrido");
            }
            Assert.AreEqual(-PatronesTrayectoria.Para(0).sentido, PatronesTrayectoria.Para(1).sentido,
                            "los dos primeros (Fácil) deben ir en sentidos contrarios");
        }

        [Test]
        public void Patrones_NingunoSeSaleDeLaElipseOriginal()
        {
            for (int i = 0; i < PatronesTrayectoria.Cantidad; i++)
            {
                var p = PatronesTrayectoria.Para(i);
                Assert.LessOrEqual(p.radioX, 0.55f + 1e-4f);
                Assert.LessOrEqual(p.radioY, 0.45f + 1e-4f);
            }
        }

        [Test]
        public void Patrones_LosCincoPuntosDeSalidaSonDistintos()
        {
            var salidas = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 5; i++)
            {
                var p = PatronesTrayectoria.Para(i);
                float x = Mathf.Round(p.radioX * Mathf.Cos(p.anguloInicial) * 100f);
                float y = Mathf.Round(p.radioY * Mathf.Sin(p.anguloInicial) * 100f);
                salidas.Add(x + "," + y);
            }
            Assert.AreEqual(5, salidas.Count);
        }
    }
}
