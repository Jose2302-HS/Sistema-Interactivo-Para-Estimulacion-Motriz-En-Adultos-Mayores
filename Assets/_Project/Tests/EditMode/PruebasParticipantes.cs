using System.Collections.Generic;
using NUnit.Framework;
using EstimulacionMotriz.Data;
using EstimulacionMotriz.Flujo;

namespace EstimulacionMotriz.Tests
{
    /// <summary>
    /// Pruebas de las reglas de la pantalla de participantes (alias, rango de edad, páginas y orden).
    /// El teclado y los botones se prueban a mano.
    /// </summary>
    public class PruebasParticipantes
    {
        [Test]
        public void SePermiten_LetrasConAcentosYEnie_Numeros_EspacioYGuiones()
        {
            foreach (char c in "AaÁáÉéÍíÓóÚúÜüÑñ0123456789 -_.")
                Assert.IsTrue(ReglasParticipante.EsCaracterPermitido(c), "debería permitirse '" + c + "'");
        }

        [Test]
        public void NoSePermiten_SimbolosQueFormenEtiquetasNiSaltosNiControles()
        {
            foreach (char c in "<>@/\\#$%&*()+=[]{}|\"'`~^?!,;:\n\r\b\t")
                Assert.IsFalse(ReglasParticipante.EsCaracterPermitido(c), "no debería permitirse el código " + (int)c);
        }

        [Test]
        public void Limpiar_QuitaEspaciosDeLosExtremos_YAceptaNull()
        {
            Assert.AreEqual("Ana María", ReglasParticipante.Limpiar("  Ana María  "));
            Assert.AreEqual("", ReglasParticipante.Limpiar(null));
            Assert.AreEqual("", ReglasParticipante.Limpiar("   "));
        }

        [Test]
        public void Validar_SinAlias_PideElAlias_AunqueSoloHayaEspacios()
        {
            Assert.AreEqual("Escribe un alias.", ReglasParticipante.Validar("", 2, false));
            Assert.AreEqual("Escribe un alias.", ReglasParticipante.Validar("    ", 2, false));
            Assert.AreEqual("Escribe un alias.", ReglasParticipante.Validar(null, 2, false));
        }

        [Test]
        public void Validar_SinRango_PideElRango()
        {
            Assert.AreEqual("Elige un rango de edad.", ReglasParticipante.Validar("Ana", -1, false));
            Assert.AreEqual("Elige un rango de edad.", ReglasParticipante.Validar("Ana", ReglasParticipante.Rangos.Length, false));
        }

        [Test]
        public void Validar_AliasRepetido_Avisa()
        {
            StringAssert.Contains("ya existe", ReglasParticipante.Validar("Ana", 2, true));
        }

        [Test]
        public void Validar_TodoBien_NoDaAviso()
        {
            Assert.IsNull(ReglasParticipante.Validar("Ana", 0, false));
            Assert.IsNull(ReglasParticipante.Validar("Ana", ReglasParticipante.Rangos.Length - 1, false));
        }

        [Test]
        public void Validar_RevisaPrimeroElAlias_LuegoElRango_LuegoSiEstaRepetido()
        {
            Assert.AreEqual("Escribe un alias.", ReglasParticipante.Validar("", -1, true));
            Assert.AreEqual("Elige un rango de edad.", ReglasParticipante.Validar("Ana", -1, true));
        }

        [Test]
        public void Paginas_SiempreAlMenosUna_YSeRedondeaHaciaArriba()
        {
            Assert.AreEqual(1, ReglasParticipante.Paginas(0, 6));
            Assert.AreEqual(1, ReglasParticipante.Paginas(6, 6));
            Assert.AreEqual(2, ReglasParticipante.Paginas(7, 6));
            Assert.AreEqual(2, ReglasParticipante.Paginas(12, 6));
            Assert.AreEqual(3, ReglasParticipante.Paginas(13, 6));
        }

        [Test]
        public void TextoRango_EsAmable_YVacioSiNoHayDato()
        {
            Assert.AreEqual("65-69 años", ReglasParticipante.TextoRango("65-69"));
            Assert.AreEqual("menos de 60 años", ReglasParticipante.TextoRango("<60"));
            Assert.AreEqual("80 años o más", ReglasParticipante.TextoRango("80+"));
            Assert.AreEqual("", ReglasParticipante.TextoRango("n/d"));
            Assert.AreEqual("", ReglasParticipante.TextoRango(null));
        }

        [Test]
        public void Rangos_SonSiete_YElUltimoEsSinDato()
        {
            Assert.AreEqual(7, ReglasParticipante.Rangos.Length);
            Assert.AreEqual("n/d", ReglasParticipante.Rangos[ReglasParticipante.Rangos.Length - 1]);
        }

        [Test]
        public void Ordenar_PorAlias_SinDistinguirMayusculas()
        {
            var lista = new List<Usuario>
            {
                new Usuario { id = 1, alias = "carmen" }, new Usuario { id = 2, alias = "Ana" },
                new Usuario { id = 3, alias = "Diego" }, new Usuario { id = 4, alias = "beto" }
            };
            ReglasParticipante.Ordenar(lista);
            Assert.AreEqual(new[] { "Ana", "beto", "carmen", "Diego" }, new[] { lista[0].alias, lista[1].alias, lista[2].alias, lista[3].alias });
        }
    }
}
