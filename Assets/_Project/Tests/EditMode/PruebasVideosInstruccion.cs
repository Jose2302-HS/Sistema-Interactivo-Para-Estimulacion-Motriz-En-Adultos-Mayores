using NUnit.Framework;
using UnityEngine;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Flujo;
using EstimulacionMotriz.Minigames;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de la regla de qué videos se usan por dificultad y de dónde se dibujan en pantalla.
    /// (La reproducción de video en sí no se puede probar sin Unity en ejecución: se prueba a mano.)
    /// </summary>
    public class PruebasVideosInstruccion
    {
        const Dificultad F = Dificultad.Facil, N = Dificultad.Normal, D = Dificultad.Dificil;

        [Test]
        public void SoloFacil_ServiraParaLasTresDificultades()
        {
            Assert.AreEqual(0, ReglasVideos.ConjuntoUsado(true, false, false, F));
            Assert.AreEqual(0, ReglasVideos.ConjuntoUsado(true, false, false, N));
            Assert.AreEqual(0, ReglasVideos.ConjuntoUsado(true, false, false, D));
        }

        [Test]
        public void ConVideosPropiosEnDificil_ElDificilUsaLosSuyos_YNormalLosDeFacil()
        {
            Assert.AreEqual(2, ReglasVideos.ConjuntoUsado(true, false, true, D));
            Assert.AreEqual(0, ReglasVideos.ConjuntoUsado(true, false, true, N));
            Assert.AreEqual(0, ReglasVideos.ConjuntoUsado(true, false, true, F));
        }

        [Test]
        public void SinNingunVideo_NoHayNada_EnNingunaDificultad()
        {
            foreach (var d in new[] { F, N, D })
                Assert.AreEqual(-1, ReglasVideos.ConjuntoUsado(false, false, false, d));
        }

        [Test]
        public void ElUnicoRespaldoEsFacil_NuncaNormal()
        {
            // Hay videos de Fácil y de Normal, pero no de Difícil: Difícil usa los de FÁCIL, no los de Normal.
            Assert.AreEqual(0, ReglasVideos.ConjuntoUsado(true, true, false, D));
            Assert.AreEqual(1, ReglasVideos.ConjuntoUsado(true, true, false, N));
        }

        [Test]
        public void SiFaltanLosDeFacil_NoSeRespaldaHaciaArriba()
        {
            // Solo hay videos de Normal: únicamente Normal tiene; Fácil y Difícil no.
            Assert.AreEqual(-1, ReglasVideos.ConjuntoUsado(false, true, false, F));
            Assert.AreEqual(1, ReglasVideos.ConjuntoUsado(false, true, false, N));
            Assert.AreEqual(-1, ReglasVideos.ConjuntoUsado(false, true, false, D));
        }

        [Test]
        public void UnConfigNuevo_NoTieneVideos_YElBotonNoApareceria()
        {
            var config = ScriptableObject.CreateInstance<MinigameConfig>();
            try
            {
                foreach (var d in new[] { F, N, D })
                {
                    Assert.IsFalse(config.TieneVideos(d));
                    Assert.IsNull(config.VideosPara(d));
                }
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void UnVideoSolo_SeMuestraGrandeYCentrado()
        {
            Rect r = DisposicionVideos.Celda(1, 0);
            Assert.AreEqual(0.5f, (r.xMin + r.xMax) / 2f, 1e-4f, "debe quedar centrado");
            Assert.Greater(r.width, 0.6f, "debe ser grande");
        }

        [Test]
        public void DosVideos_QuedanLadoALado_SinTraslaparse_YSobreElBotonAtras()
        {
            Rect izq = DisposicionVideos.Celda(2, 0), der = DisposicionVideos.Celda(2, 1);
            Assert.Less(izq.xMax, der.xMin, "no deben traslaparse");
            Assert.AreEqual(izq.width, der.width, 0.02f, "del mismo ancho");
            Assert.AreEqual(izq.yMin, der.yMin, 1e-4f);
            Assert.AreEqual(izq.yMax, der.yMax, 1e-4f);
            Assert.GreaterOrEqual(izq.yMin, 0.17f, "el botón Atrás (arriba en y = 0.17) no debe quedar tapado");
        }

        [Test]
        public void TodasLasCeldas_QuedanDentroDeLaPantalla()
        {
            for (int cantidad = 1; cantidad <= 2; cantidad++)
                for (int i = 0; i < cantidad; i++)
                {
                    Rect r = DisposicionVideos.Celda(cantidad, i);
                    Assert.GreaterOrEqual(r.xMin, 0f); Assert.LessOrEqual(r.xMax, 1f);
                    Assert.GreaterOrEqual(r.yMin, 0f); Assert.LessOrEqual(r.yMax, 1f);
                }
        }
    }
}
