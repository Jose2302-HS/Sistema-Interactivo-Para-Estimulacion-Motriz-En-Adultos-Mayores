using NUnit.Framework;
using UnityEngine;
using EstimulacionMotriz.Captura;
using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de jugar con medio cuerpo en cámara y las manos fuera del cuadro (sobre las piernas).
    /// "alt" = altura de la muñeca sobre su hombro, en anchos de hombro (negativo = bajo el hombro).
    /// Una muñeca "fuera de cuadro" = visibilidad muy baja (0.05) y estimada bajo el hombro (p. ej. alt = -1.3).
    /// </summary>
    public class PruebasManosFueraDeVista
    {
        const float Dt = 1f / 30f;
        const float Ancho = 0.4f;
        const float VisOk = 1f, VisNo = 0.05f;
        const string NoTeVeo = "No te veo";

        static PoseFrame Frame(float altIzq, float altDer, float visMunecaIzq = VisOk, float visMunecaDer = VisOk, float visHombros = VisOk)
        {
            var hIzq = new Vector2(0.5f - Ancho / 2f, 0.5f);
            var hDer = new Vector2(0.5f + Ancho / 2f, 0.5f);
            return new PoseFrame
            {
                TieneCuerpo = true, HombroIzq = hIzq, HombroDer = hDer,
                MunecaIzq = new Vector2(hIzq.x, 0.5f - altIzq * Ancho),
                MunecaDer = new Vector2(hDer.x, 0.5f - altDer * Ancho),
                VisHombroIzq = visHombros, VisHombroDer = visHombros, VisMunecaIzq = visMunecaIzq, VisMunecaDer = visMunecaDer
            };
        }

        static BodyScaleCalibrator Calibrar()
        {
            var c = new BodyScaleCalibrator();
            for (int i = 0; i < BodyScaleCalibrator.MuestrasRequeridas; i++) c.AcumularMuestra(Frame(0f, 0f));
            return c;
        }

        static ParametrosEvaluacion Parametros() => new ParametrosEvaluacion
        {
            umbralPrincipal = 0.10f, umbralSecundario = -0.50f, repeticionesObjetivo = 10, pausaMaximaSeg = 6f, visibilidadMinima = 0.5f,
            retardoMinSeg = 1f, retardoMaxSeg = 1f, tiempoConfirmacionSeg = 0.4f, pausaAciertoSeg = 1f
        };

        // ------------------------------------------------------------------ la lectura de una muñeca

        [Test]
        public void SiLaMunecaSeVe_SeUsaLaAlturaMedida()
        {
            float altura;
            var estado = LecturaMuneca.Leer(Frame(-1f, 0.3f), Mano.Derecha, Calibrar(), Parametros(), -1f, out altura);
            Assert.AreEqual(EstadoMuneca.Visible, estado);
            Assert.AreEqual(0.3f, altura, 1e-3f);
        }

        [Test]
        public void SiNoSeVeYSeEstimaBajoElHombro_CuentaComoManoAbajo()
        {
            float altura;
            var estado = LecturaMuneca.Leer(Frame(-1f, -0.2f, VisOk, VisNo), Mano.Derecha, Calibrar(), Parametros(), -1f, out altura);
            Assert.AreEqual(EstadoMuneca.FueraDeVista, estado);
            Assert.AreEqual(-1f, altura, 1e-3f, "se asume abajo: nunca más arriba de la altura asumida");
        }

        [Test]
        public void SiNoSeVeYSeEstimaSobreElHombro_NoEsFiable()
        {
            float altura;
            Assert.AreEqual(EstadoMuneca.NoFiable,
                LecturaMuneca.Leer(Frame(-1f, 0.4f, VisOk, VisNo), Mano.Derecha, Calibrar(), Parametros(), -1f, out altura));
        }

        [Test]
        public void SiElHombroNoSeVe_NuncaEsFiable()
        {
            float altura;
            Assert.AreEqual(EstadoMuneca.NoFiable,
                LecturaMuneca.Leer(Frame(-1f, -1.3f, VisOk, VisOk, 0.2f), Mano.Derecha, Calibrar(), Parametros(), -1f, out altura));
        }

        [Test]
        public void ConElInterruptorApagado_SeExigeVerLaMuneca()
        {
            var p = Parametros(); p.permitirManoFueraDeVista = false;
            float altura;
            Assert.AreEqual(EstadoMuneca.NoFiable,
                LecturaMuneca.Leer(Frame(-1f, -1.3f, VisOk, VisNo), Mano.Derecha, Calibrar(), p, -1f, out altura));
        }

        [Test]
        public void ConAlturaMaximaAlta_SeIgnoraLaPosicionEstimada()
        {
            var p = Parametros(); p.alturaMaximaManoFueraDeVista = 10f;
            float altura;
            Assert.AreEqual(EstadoMuneca.FueraDeVista,
                LecturaMuneca.Leer(Frame(-1f, 0.4f, VisOk, VisNo), Mano.Derecha, Calibrar(), p, -1f, out altura));
        }

        // ------------------------------------------------------------------ Rema el bote

        static ResultadoEvaluacion Mantener(EvaluadorRemo e, BodyScaleCalibrator c, float altDer, float visDer, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0, n = Mathf.RoundToInt(seg / Dt); i < n; i++) r = e.Evaluar(Frame(-1.3f, altDer, VisNo, visDer), Dt, c);
            return r;
        }

        [Test]
        public void Remo_LaManoSaleDelCuadroAlBajar_LaRemadaSiCuenta()
        {
            var e = new EvaluadorRemo(Parametros());
            var c = Calibrar();
            Mantener(e, c, 0.3f, VisOk, 0.5f);          // sube (se ve)
            Mantener(e, c, -0.2f, 0.8f, 0.2f);          // baja (se ve)
            var r = Mantener(e, c, -1.2f, VisNo, 0.5f); // la mano sale del cuadro por abajo
            Assert.AreEqual(1, e.Repeticiones);
            Assert.IsTrue(r.TrackingOk);
        }

        [Test]
        public void Remo_ConElInterruptorApagado_LaRemadaSePierdeComoAntes()
        {
            var p = Parametros(); p.permitirManoFueraDeVista = false;
            var e = new EvaluadorRemo(p);
            var c = Calibrar();
            Mantener(e, c, 0.3f, VisOk, 0.5f);
            Mantener(e, c, -0.2f, 0.8f, 0.2f);
            var r = Mantener(e, c, -1.2f, VisNo, 0.5f);
            Assert.AreEqual(0, e.Repeticiones);
            Assert.IsFalse(r.TrackingOk);
        }

        [Test]
        public void Remo_ManosSobreLasPiernas_NoDiceNoTeVeo_NiCuentaRemadasFalsas()
        {
            var e = new EvaluadorRemo(Parametros());
            var r = Mantener(e, Calibrar(), -1.3f, VisNo, 5f);
            Assert.IsTrue(r.TrackingOk);
            StringAssert.DoesNotContain(NoTeVeo, r.Feedback);
            Assert.AreEqual(0, e.Repeticiones);
        }

        [Test]
        public void Remo_ManoSinVerseYEstimadaArriba_SigueSiendoNoTeVeo()
        {
            var e = new EvaluadorRemo(Parametros());
            var r = Mantener(e, Calibrar(), 0.4f, VisNo, 1f);
            Assert.IsFalse(r.TrackingOk);
            StringAssert.Contains(NoTeVeo, r.Feedback);
        }

        [Test]
        public void Remo_Dificil_AmbasManosFueraDelCuadro_SigueViendoseBien()
        {
            var e = new EvaluadorRemo(Parametros()) { DosManosAlternas = true };
            var c = Calibrar();
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0; i < 90; i++) r = e.Evaluar(Frame(-1.3f, -1.3f, VisNo, VisNo), Dt, c);
            Assert.IsTrue(r.TrackingOk);
        }

        // ------------------------------------------------------------------ Toca la luz

        static ResultadoEvaluacion Mantener(EvaluadorLuces e, BodyScaleCalibrator c, float altIzq, float visIzq, float altDer, float visDer, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0, n = Mathf.RoundToInt(seg / Dt); i < n; i++) r = e.Evaluar(Frame(altIzq, altDer, visIzq, visDer), Dt, c);
            return r;
        }

        [Test]
        public void Luces_ManosSobreLasPiernas_LaLuzSeEnciendeYNuncaDiceNoTeVeo()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var r = Mantener(e, Calibrar(), -1.4f, VisNo, -1.4f, VisNo, 1.3f);
            Assert.AreEqual(FaseLuces.LuzEncendida, e.Fase);
            Assert.IsTrue(r.TrackingOk);
        }

        [Test]
        public void Luces_SubeUnaManoVisible_ConLaOtraFueraDelCuadro_Acierta()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var c = Calibrar();
            Mantener(e, c, -1.4f, VisNo, -1.4f, VisNo, 1.3f);              // se enciende la luz
            bool izquierda = e.ObjetivoActual == ObjetivoLuz.Izquierda;
            if (izquierda) Mantener(e, c, 0.5f, VisOk, -1.4f, VisNo, 0.6f);
            else Mantener(e, c, -1.4f, VisNo, 0.5f, VisOk, 0.6f);
            Assert.AreEqual(1, e.Rondas);
            Assert.AreEqual(0, e.Metricas.Errores);
        }

        [Test]
        public void Luces_UnaManoEstimadaArribaYSinVerse_EsNoTeVeo()
        {
            var e = new EvaluadorLuces(Parametros(), 1);
            var r = Mantener(e, Calibrar(), -1.4f, VisNo, 0.5f, VisNo, 1f);
            Assert.IsFalse(r.TrackingOk);
        }

        // ------------------------------------------------------------------ Sigue el círculo

        static readonly Vector2 Objetivo = new Vector2(0.62f, 0.30f);   // arriba del hombro (alt = +0.5)

        static PoseFrame FrameCirculo(Vector2 munecaDer, float visMunecaDer, float visHombros = VisOk)
        {
            return new PoseFrame
            {
                TieneCuerpo = true, HombroIzq = new Vector2(0.3f, 0.5f), HombroDer = new Vector2(0.7f, 0.5f),
                MunecaIzq = new Vector2(0.3f, 0.9f), MunecaDer = munecaDer,
                VisHombroIzq = visHombros, VisHombroDer = visHombros, VisMunecaIzq = VisOk, VisMunecaDer = visMunecaDer
            };
        }

        static EvaluadorTrayectoria CrearCirculo() => new EvaluadorTrayectoria(new ParametrosEvaluacion
        {
            umbralPrincipal = 0.25f, toleranciaPerdidaSeg = 0f, visibilidadMinima = 0.5f
        })
        { TotalCirculos = 5, SegundosPorCirculo = 8f, PerdidaPorSegundo = 0.08f, PausaEntreCirculosSeg = 1.5f, PosicionObjetivo = Objetivo };

        static ResultadoEvaluacion Mantener(EvaluadorTrayectoria e, BodyScaleCalibrator c, Vector2 muneca, float vis, float seg)
        {
            ResultadoEvaluacion r = default(ResultadoEvaluacion);
            for (int i = 0, n = Mathf.RoundToInt(seg / Dt); i < n; i++) r = e.Evaluar(FrameCirculo(muneca, vis), Dt, c);
            return r;
        }

        [Test]
        public void Circulo_ManoFueraDelCuadroAbajo_NoEsNoTeVeo_ConsumeBarra()
        {
            var e = CrearCirculo();
            var c = Calibrar();
            Mantener(e, c, Objetivo, VisOk, 4f);                                   // sigue el círculo: barra en 0.5
            var r = Mantener(e, c, new Vector2(0.7f, 1.1f), VisNo, 2f);            // la mano baja y sale del cuadro
            Assert.IsTrue(r.TrackingOk, "no debe decir 'no te veo'");
            Assert.IsTrue(e.ManoFueraDeVista);
            Assert.AreEqual(0.34f, e.Progreso, 0.02f, "no sigue el círculo: pierde 8 % por segundo");
        }

        [Test]
        public void Circulo_ManoSinVerseYEstimadaArriba_CongelaElProgreso()
        {
            var e = CrearCirculo();
            var c = Calibrar();
            Mantener(e, c, Objetivo, VisOk, 4f);
            var r = Mantener(e, c, Objetivo, VisNo, 2f);                           // no se ve, pero se estima justo en el círculo (arriba)
            Assert.IsFalse(r.TrackingOk);
            Assert.AreEqual(0.5f, e.Progreso, 0.02f, "sin seguridad de dónde está la mano, no se castiga ni se premia");
        }

        // ------------------------------------------------------------------ los hombros siempre se exigen

        [Test]
        public void ConLosHombrosSinVerse_NingunEjercicioDaPorBuenoAlUsuario()
        {
            var c = Calibrar();
            var remo = new EvaluadorRemo(Parametros());
            var luces = new EvaluadorLuces(Parametros(), 1);
            var circulo = CrearCirculo();

            Assert.IsFalse(remo.Evaluar(Frame(-1f, -1.3f, VisOk, VisNo, 0.2f), Dt, c).TrackingOk);
            Assert.IsFalse(luces.Evaluar(Frame(-1.3f, -1.3f, VisNo, VisNo, 0.2f), Dt, c).TrackingOk);
            Assert.IsFalse(circulo.Evaluar(FrameCirculo(Objetivo, VisOk, 0.2f), Dt, c).TrackingOk);
        }
    }
}
