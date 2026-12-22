using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gladiator.Arena
{
    /// <summary>
    /// The stay in Corinth (chapter I). The isthmus is shut until the Spartan escort comes down to meet the letter, so the
    /// messenger and his hoplites wait in the city: the town of the Roman campaign, built from a seed of its own and
    /// dressed as a Greek city (Greek names, drachmas, the ludus is the gymnasium). Aristodemus waits in the gymnasium;
    /// once a night has passed (the escort comes at dawn) he sets off again when the player tells him. Meanwhile the
    /// player can buy gear, train, fight in the Isthmian games and help the city (<c>CorinthStay</c>).
    ///
    /// The hoplite's gear on the road is his own kit (<see cref="Kit"/>): spear, aspis and helmet at the start, whatever
    /// he bought in Corinth afterwards. While in Corinth the kit is the game's profile (the shops sell to it); the
    /// gladiator's own profile is put back when the stay ends.
    /// </summary>
    /// <summary>The Greek cities of the road the hoplites can stay in (the town scene dressed as each of them).</summary>
    public enum GreekCity { Corinth, Megara, Sparta }

    public static class Corinth
    {
        /// <summary>Which city the town scene is now (when <see cref="Active"/>).</summary>
        public static GreekCity City = GreekCity.Corinth;

        public class CityInfo
        {
            public string Name, Archon, Prisoner, Card, CardTitle, CardSub;
            public int Seed, Stop;
            public string[] Smiths, Hosts, Carpenters, ArchonGuards;
        }

        public static readonly CityInfo[] Cities =
        {
            new CityInfo { Name = "CORINTO", Seed = 481203, Stop = 3, Archon = "Periandro el arconte", Prisoner = "Tersites el ladron",
                Card = "ch_corinth", CardTitle = "CORINTO", CardSub = "LA CIUDAD DE LOS DOS MARES. AQUI SE REUNEN LOS GRIEGOS",
                Smiths = new[] { "Hefestion", "Kalkos", "Damocles", "Eurimedonte" }, Hosts = new[] { "Kapelos Glauco", "Kapelis Ione", "Kapelos Menon" },
                Carpenters = new[] { "Tekton el carpintero", "Dedalo el carpintero" }, ArchonGuards = new[] { "Lochagos Bias", "Lochagos Kritias" } },
            new CityInfo { Name = "MEGARA", Seed = 480917, Stop = 2, Archon = "Teagenes el arconte", Prisoner = "Dolon el espia persa",
                Card = "city_megara", CardTitle = "MEGARA", CardSub = "LA CIUDAD QUE SALVASTEIS. SUS PUERTAS OS ESTAN ABIERTAS",
                Smiths = new[] { "Pasion", "Euctemon", "Harpalo", "Nicias" }, Hosts = new[] { "Kapelos Orsipo", "Kapelis Doris", "Kapelos Lampon" },
                Carpenters = new[] { "Bitias el carpintero", "Orsilo el carpintero" }, ArchonGuards = new[] { "Lochagos Pirro", "Lochagos Eumelo" } },
            new CityInfo { Name = "ESPARTA", Seed = 480722, Stop = 4, Archon = "Euricrates el eforo", Prisoner = "Anaxilao el traidor",
                Card = "city_sparta", CardTitle = "ESPARTA", CardSub = "LA CIUDAD SIN MURALLAS: SUS MURALLAS SON SUS HOMBRES",
                Smiths = new[] { "Kleandro", "Brasidas", "Agis", "Eudamidas" }, Hosts = new[] { "Kapelos Gorgo", "Kapelis Lampito", "Kapelos Kinisca" },
                Carpenters = new[] { "Ageladas el carpintero", "Tisamenos el carpintero" }, ArchonGuards = new[] { "Hippeus Alcidas", "Hippeus Clearco" } },
        };
        public static CityInfo Info => Cities[(int)City];
        /// <summary>The seed of the city's plan now.</summary>
        public static int CitySeed => Info.Seed;
        /// <summary>The cities this journey stayed in.</summary>
        public static readonly System.Collections.Generic.HashSet<GreekCity> Visited = new System.Collections.Generic.HashSet<GreekCity>();

        /// <summary>Corinth's place among the journey's stops.</summary>
        public const int StopIndex = 3;
        /// <summary>The city's plan (always the same Corinth).</summary>
        public const int Seed = 481203;
        /// <summary>Drachmas the hoplite carries when he sets out from the pass.</summary>
        public const int StartingDrachmas = 120;
        /// <summary>Drachmas for every enemy the player brings down on the road.</summary>
        public const int DrachmasPerKill = 4;

        /// <summary>The town scene being played is Corinth.</summary>
        public static bool Active;
        /// <summary>Tests that ride the whole road straight through (no stay).</summary>
        public static bool SkipStay;
        /// <summary>The town's day the hoplites arrived on (-1: not yet). They may leave from the next day on.</summary>
        public static int ArrivalDay = -1;
        /// <summary>This journey stayed in Corinth already (it does not stop twice).</summary>
        public static bool Stayed;

        static PlayerProfile kit, gladiator;

        /// <summary>The city's errands (see CorinthStay): 0 not given, 1 under way, 2 done. Kept while the game runs.</summary>
        public static readonly int[] Quests = new int[3];
        /// <summary>Where each errand started from (trainings done, fights won).</summary>
        public static readonly int[] QuestBase = new int[3];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active = false; SkipStay = false; ArrivalDay = -1; Stayed = false; kit = null; gladiator = null; City = GreekCity.Corinth; Visited.Clear();
            for (int i = 0; i < Quests.Length; i++) { Quests[i] = 0; QuestBase[i] = 0; }
        }

        /// <summary>The hoplite's own things: his gear, his drachmas (made on first use from the gladiator's look).</summary>
        public static PlayerProfile Kit
        {
            get
            {
                if (kit != null) return kit;
                var gm = GameManager.Ensure();
                var own = gladiator ?? gm.Profile;
                kit = new PlayerProfile
                {
                    Name = own.Name,
                    Strength = own.Strength, Agility = own.Agility, Resistance = own.Resistance,
                    Denarii = StartingDrachmas,
                    MainHand = WeaponLibrary.Dory.Id,
                    OffHand = "",
                    ShieldId = ShieldLibrary.AspisSparta.Id,
                };
                kit.Appearance = ArenaBootstrap.SpartanBody(own.Appearance, null);
                kit.Owned.Add(WeaponLibrary.Dory.Id);
                kit.Owned.Add(ShieldLibrary.AspisSparta.Id);
                foreach (var id in new[] { "galea_bronce", "grebas" })
                {
                    var piece = ArmorLibrary.ById(id);
                    if (piece != null) { kit.Armor[(int)piece.Slot] = id; kit.Owned.Add(id); }
                }
                return kit;
            }
        }

        /// <summary>Arms a hoplite with the kit: the main weapon, the short sword at the belt (Q), the shield.</summary>
        public static void Arm(Fighter f, PlayerProfile p)
        {
            var main = WeaponLibrary.ByName(p.MainHand) ?? WeaponLibrary.Dory;
            f.Equip(WeaponFactory.Create(main));
            var off = WeaponLibrary.ByName(p.OffHand);
            if (off != null) f.EquipOff(WeaponFactory.Create(off));
            else if (main != WeaponLibrary.XiphosSparta) WeaponSwap.Give(f, WeaponFactory.Create(WeaponLibrary.XiphosSparta)); // Q: the short sword
            var sh = ShieldLibrary.ById(p.ShieldId);
            if (sh != null)
            {
                bool aspis = p.ShieldId == "clipeus";
                if (sh.OwnFace) Shield.Attach(f, sh, sh.Face, sh.Size);
                else if (aspis) Shield.Attach(f, sh, new Color(0.6f, 0.08f, 0.06f), Prologue.AspisSize);
                else Shield.Attach(f, sh, p.Appearance.ShieldTint);
            }
        }

        /// <summary>The journey reached Corinth: into the city (the kit becomes the profile the shops sell to).</summary>
        public static void Enter() => Enter(GreekCity.Corinth);

        /// <summary>The hoplites go into a city of the road (Corinth to wait for the escort, Megara after the siege,
        /// Sparta at the end of the chapter).</summary>
        public static void Enter(GreekCity city)
        {
            var gm = GameManager.Ensure();
            City = city;
            Visited.Add(city);
            if (!Active)
            {
                if (gladiator == null) gladiator = gm.Profile;
                var k = Kit;
                gm.SetProfile(k);
            }
            Active = true;
            if (city == GreekCity.Corinth) Stayed = true;
            ArrivalDay = -1; // set by the town when it opens (its clock)
            Journey.Active = false;
            Debug.Log("[CORINTH] entering the city of " + Info.Name);
            Gladiator.UI.ScreenCard.LoadScene(DayCycleManager.TownScene);
        }

        /// <summary>The escort has come: back on the road from Corinth, with the kit.</summary>
        public static void Leave()
        {
            var gm = GameManager.Ensure();
            Active = false;
            if (gladiator != null) { gm.SetProfile(gladiator); gladiator = null; }
            var from = City;
            Debug.Log("[CORINTH] leaving " + Info.Name + " with " + Kit.MainHand + " / " + Kit.ShieldId + ", " + Kit.Denarii + " drachmas");
            City = GreekCity.Corinth;
            if (from == GreekCity.Sparta)
            {
                // the end of the road: back to the title (no ludus in Road to Sparta)
                Gladiator.UI.TitleScreen.BackToTitle();
                return;
            }
            Journey.StartOffline(Cities[(int)from].Stop);
        }

        /// <summary>The kit is the profile in use right now (in Corinth, or an arena fight from it).</summary>
        public static bool KitInUse => kit != null && GameManager.Instance != null && GameManager.Instance.Profile == kit;

        // ------------------------------------------------------------------ the Greek dress of the town's words
        static readonly string[,] Words =
        {
            { "DENARIOS", "DRACMAS" }, { "DENARIO", "DRACMA" }, { "Denarios", "Dracmas" }, { "denarios", "dracmas" }, { "denario", "dracma" },
            { "EL LUDUS", "EL GIMNASIO" }, { "DEL LUDUS", "DEL GIMNASIO" }, { "LUDUS", "GIMNASIO" }, { "el ludus", "el gimnasio" }, { "del ludus", "del gimnasio" }, { "ludus", "gimnasio" },
            { "GOBERNADOR", "ARCONTE" }, { "gobernador", "arconte" }, { "BASILICA", "STOA" }, { "basilica", "stoa" },
            { "GLADIADORES", "ATLETAS" }, { "GLADIADOR", "HOPLITA" }, { "gladiadores", "atletas" }, { "gladiador", "hoplita" },
            { "LA ARENA", "LOS JUEGOS ISTMICOS" }, { "la arena", "los juegos istmicos" },
        };

        /// <summary>The line with Corinth's words (drachmas, the gymnasium, the archon...).</summary>
        public static string Localize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            for (int i = 0; i < Words.GetLength(0); i++)
                if (s.IndexOf(Words[i, 0], System.StringComparison.Ordinal) >= 0) s = s.Replace(Words[i, 0], Words[i, 1]);
            // each city its own games
            if (City == GreekCity.Megara) s = s.Replace("LOS JUEGOS ISTMICOS", "LOS JUEGOS DE MEGARA").Replace("los juegos istmicos", "los juegos de Megara");
            else if (City == GreekCity.Sparta) s = s.Replace("LOS JUEGOS ISTMICOS", "LAS GIMNOPEDIAS").Replace("los juegos istmicos", "las gimnopedias");
            return s;
        }

        public static readonly string[] MaleNames = { "Nikias", "Demetrio", "Teodoro", "Kleon", "Alexis", "Filon", "Timoteo", "Aristo",
            "Lisandro", "Periandro", "Damon", "Eupolis", "Glauco", "Hermes", "Kallias", "Menon", "Nikomaco", "Sosias" };
        public static readonly string[] FemaleNames = { "Agathe", "Kleio", "Dafne", "Eirene", "Fedra", "Helena", "Ione", "Kalliope",
            "Lisistrata", "Melisa", "Nikea", "Penelope", "Rodope", "Safo", "Talia", "Teano", "Xanthe", "Zoe" };
        /// <summary>Greek "family" names: the father's or the place's (Corinth has no Roman gentes).</summary>
        /// <summary>The family names of the city now (its districts and villages).</summary>
        public static string[] CityFamilies => City == GreekCity.Megara ? MegaraFamilies : City == GreekCity.Sparta ? SpartaFamilies : Families;
        static readonly string[] MegaraFamilies = { "de Nisea", "de Minoa", "de Pagas", "de Egostena", "de Tripodisco", "de Aigeiros", "de Caria",
            "del Puerto", "de Gerania", "de Polichne", "de Ereneia", "de Isos", "de Crommyon", "de Tracia" };
        static readonly string[] SpartaFamilies = { "de Pitane", "de Limnas", "de Mesoa", "de Cinosura", "de Amiclas", "de Terapne", "del Eurotas",
            "de Selasia", "de Pelana", "de Belbina", "de Gytion", "de Sellasia", "de Taigeto", "de Faris" };
        public static readonly string[] Families = { "de Lequeo", "de Cencreas", "del Acrocorinto", "de Sicion", "del Istmo", "de Pirene",
            "de Craneo", "de Tenea", "de Solygeia", "de Cleonas", "de Nemea", "de Asopo", "de Kromion", "de Perachora" };
    }
}
