using NUnit.Framework;
using UnityEngine;
using EstimulacionMotriz.Interaccion;

namespace EstimulacionMotriz.Tests
{
    /// <summary>Pruebas del mapeo muñeca -> pantalla (sin cámara ni escena).</summary>
    public class PruebasCursor
    {
        const float CX = 0.6f, CY = 0.2f, RX = 0.9f, RY = 0.55f;
        const float Delta = 1e-4f;

        // Cuerpo de ejemplo: hombros separados 0.4; "lado" decide cuál es el hombro activo.
        static Vector2 Mapear(Vector2 muneca, bool derecha, float escala = 1f)
        {
            Vector2 activo = derecha ? new Vector2(1.0f, 0.7f) : new Vector2(0.6f, 0.7f);
            Vector2 otro = derecha ? new Vector2(0.6f, 0.7f) : new Vector2(1.0f, 0.7f);
            return MapeoCursor.Mapear(muneca * escala, activo * escala, otro * escala, 0.4f * escala, CX, CY, RX, RY);
        }

        [Test]
        public void PosicionNeutral_DaElCentroDeLaPantalla_ConAmbasManos()
        {
            // neutral = hombro + (0.6 anchos hacia fuera, 0.2 anchos arriba); 1 ancho = 0.4
            var der = Mapear(new Vector2(1.0f + 0.24f, 0.7f - 0.08f), true);
            var izq = Mapear(new Vector2(0.6f - 0.24f, 0.7f - 0.08f), false);
            Assert.AreEqual(0.5f, der.x, Delta); Assert.AreEqual(0.5f, der.y, Delta);
            Assert.AreEqual(0.5f, izq.x, Delta); Assert.AreEqual(0.5f, izq.y, Delta);
        }

        [Test]
        public void SubirLaMano_SubeElCursor()
        {
            var neutral = Mapear(new Vector2(1.24f, 0.62f), true);
            var arriba = Mapear(new Vector2(1.24f, 0.62f - 0.08f), true);   // 0.2 anchos más arriba
            Assert.Greater(arriba.y, neutral.y);
        }

        [Test]
        public void ExtenderElBrazoHaciaFuera_MueveElCursorHaciaSuLado()
        {
            var derNeutral = Mapear(new Vector2(1.24f, 0.62f), true);
            var derFuera = Mapear(new Vector2(1.24f + 0.16f, 0.62f), true);
            Assert.Greater(derFuera.x, derNeutral.x, "la mano derecha, hacia fuera, va a la derecha de la pantalla");

            var izqNeutral = Mapear(new Vector2(0.36f, 0.62f), false);
            var izqFuera = Mapear(new Vector2(0.36f - 0.16f, 0.62f), false);
            Assert.Less(izqFuera.x, izqNeutral.x, "la mano izquierda, hacia fuera, va a la izquierda de la pantalla");
        }

        [Test]
        public void LaMismaPostura_DaElMismoCursor_ADistintaDistanciaDeLaCamara()
        {
            var cerca = Mapear(new Vector2(1.40f, 0.55f), true, 1f);
            var lejos = Mapear(new Vector2(1.40f, 0.55f), true, 0.5f);   // todo a la mitad de tamaño
            Assert.AreEqual(cerca.x, lejos.x, Delta);
            Assert.AreEqual(cerca.y, lejos.y, Delta);
        }
    }
}
