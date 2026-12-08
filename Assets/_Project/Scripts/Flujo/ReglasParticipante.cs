using System;
using System.Collections.Generic;
using EstimulacionMotriz.Data;

namespace EstimulacionMotriz.Flujo
{
    public static class ReglasParticipante
    {
        public const int LongitudMaximaAlias = 24;

        public static readonly string[] Rangos = { "<60", "60-64", "65-69", "70-74", "75-79", "80+", "n/d" };

        public static bool EsCaracterPermitido(char c)
        {
            return char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.';
        }

        public static string Limpiar(string alias) { return (alias ?? "").Trim(); }

        public static string Validar(string alias, int rangoElegido, bool aliasYaExiste)
        {
            if (Limpiar(alias).Length == 0) return "Escribe un alias.";
            if (rangoElegido < 0 || rangoElegido >= Rangos.Length) return "Elige un rango de edad.";
            if (aliasYaExiste) return "Ese alias ya existe. Elige otro, o búscalo en la lista de participantes.";
            return null;
        }

        public static int Paginas(int total, int porPagina)
        {
            if (porPagina <= 0) return 1;
            return Math.Max(1, (total + porPagina - 1) / porPagina);
        }

        public static string TextoRango(string rango)
        {
            switch (rango)
            {
                case null:
                case "":
                case "n/d": return "";
                case "<60": return "menos de 60 años";
                case "80+": return "80 años o más";
                default: return rango + " años";
            }
        }

        public static void Ordenar(List<Usuario> usuarios)
        {
            usuarios.Sort((a, b) => string.Compare(a.alias, b.alias, StringComparison.CurrentCultureIgnoreCase));
        }
    }
}
