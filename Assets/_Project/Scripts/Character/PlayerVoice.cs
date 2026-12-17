using System.Text.RegularExpressions;

namespace Gladiator.Character
{
    /// <summary>
    /// What the world says to the player, in the player's sex. The lines are written to a man ("ESPARTANO",
    /// "BIENVENIDO", "SI ESTAS HERIDO"...); with a woman made in the creator every text the player reads (the
    /// dialogue box, the messages, the banners, the choice menu) goes through <see cref="Adapt"/> on its way to the
    /// screen, which turns the words said to or about the player into the feminine. Only those: "ESPARTANOS" (a
    /// group), "UN LOBO HERIDO", "EL VIEJO AMIGO" stay as they are.
    /// </summary>
    public static class PlayerVoice
    {
        static bool? woman;

        /// <summary>The player made a woman (the creator's saved character).</summary>
        public static bool Woman
        {
            get { if (woman == null) woman = CharacterAppearance.HasSaved && CharacterAppearance.LoadSaved().IsWoman; return woman.Value; }
            set => woman = value;
        }

        // the player's words, whole words only (upper case, as every line in the game)
        static readonly (Regex find, string put)[] ToWoman =
        {
            (new Regex(@"\bUN ESPARTANO\b"), "UNA ESPARTANA"),
            (new Regex(@"\bEL ESPARTANO\b"), "LA ESPARTANA"),
            (new Regex(@"\bESPARTANO\b"), "ESPARTANA"),
            (new Regex(@"\bBIENVENIDO\b"), "BIENVENIDA"),
            (new Regex(@"\bFORASTERO\b"), "FORASTERA"),
            (new Regex(@"\bHIJO DE ESPARTA\b"), "HIJA DE ESPARTA"),
            (new Regex(@"\bNO SALDRAS VIVO\b"), "NO SALDRAS VIVA"),
            (new Regex(@"\b(ESTES|ESTOY|ESTAS) LISTO\b"), "$1 LISTA"),
            (new Regex(@"\b(ESTAS|CAES) HERIDO\b"), "$1 HERIDA"),
            (new Regex(@"\bCRUZA TU SOLO\b"), "CRUZA TU SOLA"),
        };

        /// <summary>The text as the player should read it.</summary>
        public static string Adapt(string s)
        {
            if (string.IsNullOrEmpty(s) || !Woman) return s;
            foreach (var (find, put) in ToWoman) s = find.Replace(s, put);
            return s;
        }
    }
}
