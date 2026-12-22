using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Combat
{
    public enum WeaponShape { Fists, Sword, Axe, Club, Mace, Dagger, Greatsword, GreatAxe, Maul, Spear, Trident, Bow }

    /// <summary>How the weapon is held. Versatile (spear, trident): one hand with a shield or a second weapon, else two.</summary>
    public enum Grip { OneHand, TwoHand, Versatile }

    /// <summary>Which animation family the weapon uses.</summary>
    public enum WeaponStyle { Fists, Blade, Dagger, Heavy2H, Spear, Bow, Chop }

    [System.Serializable]
    public class WeaponStats
    {
        public string Name;
        public WeaponShape Shape;
        public float LightDamage;
        public float HeavyDamage;
        [Tooltip("Max distance (m) from the attacker's edge to the target's edge.")]
        public float Reach;
        [Tooltip("Attack speed multiplier (1 = normal, <1 slower).")]
        public float Speed;
        public float Length;
        public Color Tint;

        // ---- arsenal
        public string Id = "";
        public Grip Grip = Grip.OneHand;
        [Tooltip("Movement speed multiplier while carried (heavy two-handers slow you down).")]
        public float MoveMul = 1f;
        public int Price;
        public string Description = "";
        /// <summary>Versatile weapons held in both hands: damage and reach bonus.</summary>
        public float TwoHandDamageMul = 1.25f, TwoHandReachBonus = 0.3f;

        public WeaponStats(string name, WeaponShape shape, float light, float heavy, float reach, float speed, float length, Color tint)
        {
            Name = name; Shape = shape; LightDamage = light; HeavyDamage = heavy;
            Reach = reach; Speed = speed; Length = length; Tint = tint;
        }

        public bool IsBow => Shape == WeaponShape.Bow;
        public bool IsRanged => IsBow;
        /// <summary>Thrown (G) it flies point first like an arrow and sticks where it lands: every spear (not the tridents).</summary>
        public bool Javelin => Shape == WeaponShape.Spear;
        /// <summary>Made for throwing (the javelin, the hunting spear): it goes further and hits harder than a war spear thrown.</summary>
        public bool ThrowingSpear => Id == "jabalina" || Id == "venablo" || Id == "venablo_lisias";
        /// <summary>The special arms of chapter I: one of each in the world, found where the story puts them (chests, shrines).
        /// They are never sold or bought, and never sink away when dropped.</summary>
        public bool Unique => System.Array.IndexOf(WeaponLibrary.UniqueIds, Id) >= 0;
        /// <summary>Can go in the left hand next to another one-handed weapon.</summary>
        public bool CanDualWield => Grip == Grip.OneHand && !IsBow && Shape != WeaponShape.Fists;

        public WeaponStyle Style
        {
            get
            {
                switch (Shape)
                {
                    case WeaponShape.Fists: return WeaponStyle.Fists;
                    case WeaponShape.Dagger: return WeaponStyle.Dagger;
                    case WeaponShape.Greatsword: case WeaponShape.GreatAxe: case WeaponShape.Maul: return WeaponStyle.Heavy2H;
                    case WeaponShape.Spear: case WeaponShape.Trident: return WeaponStyle.Spear;
                    case WeaponShape.Bow: return WeaponStyle.Bow;
                    case WeaponShape.Axe: case WeaponShape.Mace: case WeaponShape.Club: return WeaponStyle.Chop; // (axes, maces, hammers, picks: they chop and smash)
                    default: return WeaponStyle.Blade;
                }
            }
        }

        public string GripLabel => Grip == Grip.OneHand ? "una mano" : Grip == Grip.TwoHand ? "dos manos" : "una o dos manos";

        WeaponStats With(string id, Grip grip, float moveMul, int price, string desc)
        {
            Id = id; Grip = grip; MoveMul = moveMul; Price = price; Description = desc;
            return this;
        }

        internal static WeaponStats Make(string id, string name, WeaponShape shape, Grip grip, float light, float heavy, float reach,
                                         float speed, float length, Color tint, float moveMul, int price, string desc)
            => new WeaponStats(name, shape, light, heavy, reach, speed, length, tint).With(id, grip, moveMul, price, desc);
    }

    /// <summary>
    /// The arsenal: 12 weapons (one-handed, two-handed, versatile, ranged) plus the training rudis and fists.
    /// Prices are for the mercator; the gladius is free (starting weapon).
    /// </summary>
    public static class WeaponLibrary
    {
        static readonly Color Steel = new Color(0.9f, 0.9f, 0.95f), Iron = new Color(0.75f, 0.75f, 0.78f), Bronze = new Color(1f, 0.82f, 0.5f);

        public static readonly WeaponStats Fists = new WeaponStats("Puños", WeaponShape.Fists, 5f, 11f, 0.75f, 1.25f, 0f, Color.white);
        /// <summary>Wooden training sword used in the ludus.</summary>
        public static readonly WeaponStats Rudis = WeaponStats.Make("rudis", "Gladius de madera", WeaponShape.Sword, Grip.OneHand,
            4f, 9f, 1.2f, 1.05f, 0.72f, Color.white, 1f, 0, "Espada de entrenamiento del ludus.");

        // ---- one hand
        public static readonly WeaponStats Gladius = WeaponStats.Make("gladius", "Gladius", WeaponShape.Sword, Grip.OneHand,
            11f, 24f, 1.25f, 1.0f, 0.75f, Steel, 1f, 0, "Espada corta romana. Equilibrada. Se puede llevar una en cada mano.");
        public static readonly WeaponStats Hispaniensis = WeaponStats.Make("hispaniensis", "Hispaniensis", WeaponShape.Sword, Grip.OneHand,
            15f, 33f, 1.45f, 1.1f, 0.9f, new Color(1f, 0.95f, 0.8f), 1f, 140, "Mejor gladius: mas daño, alcance y velocidad. Una mano.");
        public static readonly WeaponStats Spatha = WeaponStats.Make("spatha", "Spatha", WeaponShape.Sword, Grip.OneHand,
            13f, 28f, 1.55f, 0.85f, 1.0f, new Color(0.85f, 0.88f, 1f), 1f, 110, "Espada larga a una mano: mas alcance, algo mas lenta.");
        public static readonly WeaponStats Dagger = WeaponStats.Make("pugio", "Pugio", WeaponShape.Dagger, Grip.OneHand,
            7f, 16f, 0.85f, 1.5f, 0.28f, Steel, 1.06f, 45, "Daga: muy rapida, poco alcance. Te mueves un poco mas rapido.");
        public static readonly WeaponStats Axe = WeaponStats.Make("hacha", "Hacha", WeaponShape.Axe, Grip.OneHand,
            15f, 34f, 1.3f, 0.75f, 0.85f, Iron, 1f, 90, "Hacha a una mano: golpes duros y lentos. Se puede llevar una en cada mano.");
        public static readonly WeaponStats Mace = WeaponStats.Make("maza", "Maza", WeaponShape.Mace, Grip.OneHand,
            13f, 32f, 1.2f, 0.8f, 0.75f, Iron, 1f, 85, "Maza de hierro: rompe guardias con el golpe fuerte (mas aturdimiento).");

        // ---- two hands (a shield goes on the back)
        public static readonly WeaponStats GreatAxe = WeaponStats.Make("hacha_guerra", "Hacha de guerra", WeaponShape.GreatAxe, Grip.TwoHand,
            24f, 52f, 1.6f, 0.62f, 1.15f, Iron, 0.85f, 190, "Dos manos. Daño enorme pero lenta y te mueves un 15% mas lento. El escudo va a la espalda.");
        public static readonly WeaponStats Greatsword = WeaponStats.Make("mandoble", "Mandoble", WeaponShape.Greatsword, Grip.TwoHand,
            20f, 44f, 1.85f, 0.75f, 1.3f, Steel, 0.92f, 230, "Espada a dos manos: el mayor alcance cuerpo a cuerpo. El escudo va a la espalda.");
        public static readonly WeaponStats Maul = WeaponStats.Make("mazo", "Mazo", WeaponShape.Maul, Grip.TwoHand,
            22f, 56f, 1.5f, 0.58f, 1.1f, new Color(0.65f, 0.6f, 0.55f), 0.82f, 200, "Mazo a dos manos: el golpe mas fuerte. Muy lento. El escudo va a la espalda.");

        // ---- versatile (one hand with a shield or a second weapon, two hands otherwise)
        public static readonly WeaponStats Spear = WeaponStats.Make("lanza", "Lanza", WeaponShape.Spear, Grip.Versatile,
            12f, 26f, 2.0f, 0.95f, 1.9f, Iron, 1f, 110, "Estocadas de largo alcance. Con escudo, a una mano; sin nada en la izquierda, a dos manos (+25% daño, mas alcance).");
        public static readonly WeaponStats Trident = WeaponStats.Make("tridente", "Tridente", WeaponShape.Trident, Grip.Versatile,
            14f, 30f, 1.9f, 0.85f, 1.8f, Bronze, 1f, 150, "El arma del retiarius: como la lanza, algo mas lenta y con mas daño.");

        // ---- ranged
        public static readonly WeaponStats Bow = WeaponStats.Make("arco", "Arco", WeaponShape.Bow, Grip.TwoHand,
            9f, 24f, 0.6f, 1f, 1.3f, new Color(0.7f, 0.5f, 0.3f), 1f, 130,
            "Flechas infinitas. Clic izq.: disparo rapido. Mantener clic der.: tensar (mas daño). El escudo va a la espalda.");

        // ---- the enemies of the campaign: the Persians' own arms and the bandits' (not sold by the mercator)
        static readonly Color PersianIron = new Color(0.78f, 0.76f, 0.72f), Rust = new Color(0.62f, 0.5f, 0.42f);
        public static readonly WeaponStats Akinakes = WeaponStats.Make("akinakes", "Akinakes persa", WeaponShape.Sword, Grip.OneHand,
            11f, 24f, 1.15f, 1.08f, 0.55f, PersianIron, 1f, 80, "La espada corta de los persas: hoja recta y estrecha, guarda dorada en forma de corazon.");
        public static readonly WeaponStats PersianSpear = WeaponStats.Make("lanza_persa", "Lanza persa", WeaponShape.Spear, Grip.Versatile,
            11f, 25f, 1.9f, 1f, 1.75f, PersianIron, 1f, 70, "Lanza de los persas, algo mas corta que la griega, con contrapeso de bronce en el extremo.");
        public static readonly WeaponStats PersianDagger = WeaponStats.Make("daga_persa", "Daga persa", WeaponShape.Dagger, Grip.OneHand,
            7f, 15f, 0.85f, 1.5f, 0.3f, PersianIron, 1.06f, 45, "La daga que el persa lleva al cinto por si pierde su arma.");
        public static readonly WeaponStats Club = WeaponStats.Make("garrote", "Garrote de bandido", WeaponShape.Club, Grip.OneHand,
            9f, 23f, 1.15f, 0.95f, 0.85f, new Color(0.6f, 0.45f, 0.3f), 1f, 20, "Un palo nudoso con clavos: el arma de los salteadores.");
        public static readonly WeaponStats HuntingSpear = WeaponStats.Make("venablo", "Venablo", WeaponShape.Spear, Grip.Versatile,
            10f, 22f, 1.75f, 1.02f, 1.5f, Rust, 1f, 60, "Lanza corta de caza, de hierro mal forjado. Se puede arrojar (G).");
        public static readonly WeaponStats BanditAxe = WeaponStats.Make("hacha_lena", "Hacha de leñador", WeaponShape.Axe, Grip.OneHand,
            13f, 30f, 1.25f, 0.78f, 0.8f, Rust, 1f, 40, "Hacha de cortar leña, robada en alguna aldea.");
        public static readonly WeaponStats Knife = WeaponStats.Make("cuchillo", "Cuchilla", WeaponShape.Dagger, Grip.OneHand,
            6f, 14f, 0.8f, 1.55f, 0.26f, Rust, 1.06f, 30, "Una cuchilla oxidada: lo que le queda al bandido sin su arma.");
        /// <summary>The relic of the fishing port (chapter I): the spear's own numbers, the trident's shape, gilded bronze.</summary>
        public static readonly WeaponStats PoseidonTrident = WeaponStats.Make("tridente_poseidon", "Tridente de Poseidon", WeaponShape.Trident, Grip.Versatile,
            12f, 26f, 2.0f, 0.95f, 1.9f, new Color(1f, 0.86f, 0.45f), 1f, 0, "La reliquia del puerto pesquero: con el bendicen las barcas antes de salir al mar. Golpea como una lanza.");
        /// <summary>Chapter I's chests: the lord of the Mycenaean fort's bronze sword, and the bandits' best blade.</summary>
        public static readonly WeaponStats MycenaeanSword = WeaponStats.Make("espada_micenica", "Espada micenica", WeaponShape.Sword, Grip.OneHand,
            15f, 32f, 1.6f, 0.95f, 0.95f, new Color(1f, 0.78f, 0.45f), 1f, 0, "La espada de bronce del señor de la fortaleza: larga, de hoja ancha, mas antigua que Esparta.");
        // ---- the unique arms (each in one place of chapter I; gilded or marked, better than their kind)
        public static readonly string[] UniqueIds = { "tridente_poseidon", "espada_micenica", "venablo_lisias", "hacha_lykos", "labrys_cnosos", "akinakes_arsames" };
        public static readonly WeaponStats LisiasSpear = WeaponStats.Make("venablo_lisias", "Venablo de Lisias", WeaponShape.Spear, Grip.Versatile,
            13f, 28f, 1.85f, 1.06f, 1.55f, new Color(0.62f, 0.5f, 0.34f), 1.02f, 0, "El venablo del cazador Lisias, al que mato el lobo alfa. Fresno bien recto y punta de buen hierro: arrojado (G) vuela lejos y certero.");
        public static readonly WeaponStats LykosAxe = WeaponStats.Make("hacha_lykos", "Hacha de Lykos", WeaponShape.GreatAxe, Grip.TwoHand,
            23f, 50f, 1.55f, 0.7f, 1.25f, new Color(0.35f, 0.16f, 0.12f), 0.9f, 0, "El hacha del jefe de los bandidos, ennegrecida y con muescas de cien peleas. Pesada y brutal.");
        public static readonly WeaponStats KnossosLabrys = WeaponStats.Make("labrys_cnosos", "Labrys de Cnosos", WeaponShape.GreatAxe, Grip.TwoHand,
            27f, 58f, 1.65f, 0.66f, 1.2f, new Color(1f, 0.82f, 0.4f), 0.86f, 0, "El hacha doble de los reyes de Creta, de bronce dorado, escondida tras la cascada desde antes de Troya.");
        public static readonly WeaponStats ArsamesAkinakes = WeaponStats.Make("akinakes_arsames", "Akinakes de Arsames", WeaponShape.Sword, Grip.OneHand,
            15f, 31f, 1.25f, 1.12f, 0.62f, new Color(0.95f, 0.8f, 0.35f), 1.03f, 0, "La espada del capitan de los Inmortales: hoja de hierro de la India y guarda de oro. Rapida como una serpiente.");
        public static readonly WeaponStats Kopis = WeaponStats.Make("kopis", "Kopis", WeaponShape.Sword, Grip.OneHand,
            16f, 34f, 1.35f, 0.9f, 0.9f, Steel, 1f, 110, "Espada griega de hoja curva hacia dentro, ancha en la punta: corta como un hacha.");
        /// <summary>Kleandros's reward for three Persian camps: his sellswords' own sword and bow.</summary>
        public static readonly WeaponStats MercSword = WeaponStats.Make("espada_mercenario", "Espada de mercenario", WeaponShape.Sword, Grip.OneHand,
            15f, 31f, 1.5f, 1f, 0.95f, new Color(0.62f, 0.62f, 0.66f), 1f, 120, "La espada de los mercenarios de Kleandros: hierro oscuro sin adornos, larga y bien equilibrada.");
        public static readonly WeaponStats MercBow = WeaponStats.Make("arco_mercenario", "Arco de mercenario", WeaponShape.Bow, Grip.TwoHand,
            11f, 29f, 0.6f, 1.05f, 1.3f, new Color(0.42f, 0.3f, 0.2f), 1f, 140,
            "Arco compuesto de cuerno y madera, mas tenso que el de caza: mas daño. Flechas infinitas. Clic izq.: disparo rapido. Mantener clic der.: tensar.");
        // ---- the campaign's own arsenal (480 BC): Greek, Persian, Thracian and the bandits' arms. The ludus keeps the Roman ones.
        static readonly Color Bronze2 = new Color(0.95f, 0.72f, 0.42f), DarkIron = new Color(0.55f, 0.55f, 0.6f), Gilded = new Color(1f, 0.84f, 0.45f);
        static WeaponStats G(string id, string name, WeaponShape shape, Grip grip, float light, float heavy, float reach, float speed, float length, Color tint, float move, int price, string desc)
            => WeaponStats.Make(id, name, shape, grip, light, heavy, reach, speed, length, tint, move, price, desc);

        // swords
        public static readonly WeaponStats XiphosSparta = G("xiphos_esparta", "Xiphos espartano", WeaponShape.Sword, Grip.OneHand, 12f, 25f, 1.15f, 1.12f, 0.6f, Bronze2, 1f, 110,
            "La espada corta del espartano, hoja en forma de hoja de laurel. La acortan para pelear pegados al enemigo: rapida, poco alcance.");
        public static readonly WeaponStats Xiphos = G("xiphos", "Xiphos griego", WeaponShape.Sword, Grip.OneHand, 11f, 24f, 1.3f, 1f, 0.72f, Steel, 1f, 80,
            "La espada de doble filo del hoplita, el arma de reserva cuando se rompe la lanza. Equilibrada.");
        public static readonly WeaponStats XiphosThebes = G("xiphos_tebano", "Xiphos tebano", WeaponShape.Sword, Grip.OneHand, 13f, 27f, 1.35f, 0.98f, 0.78f, Steel, 1f, 120,
            "Xiphos de Tebas, algo mas larga y pesada, con guarda de bronce.");
        public static readonly WeaponStats Machaira = G("majaira", "Majaira", WeaponShape.Sword, Grip.OneHand, 15f, 32f, 1.45f, 0.9f, 0.88f, Iron, 1f, 130,
            "Espada de un solo filo, larga y apenas curva. Tajos fuertes; la prefieren los jinetes.");
        public static readonly WeaponStats CommonSword = G("espada_comun", "Espada comun", WeaponShape.Sword, Grip.OneHand, 10f, 22f, 1.3f, 0.98f, 0.75f, Iron, 1f, 50,
            "Una espada de hierro sin adornos, de las que forja cualquier herrero.");
        public static readonly WeaponStats ShortSword = G("espada_corta", "Espada corta", WeaponShape.Sword, Grip.OneHand, 9f, 20f, 1.1f, 1.1f, 0.55f, Rust, 1f, 35,
            "Hoja corta y mellada: el arma de los salteadores.");
        public static readonly WeaponStats Rhomphaia = G("rhomfaia", "Rhomfaia tracia", WeaponShape.Greatsword, Grip.TwoHand, 21f, 46f, 1.85f, 0.72f, 1.2f, DarkIron, 0.92f, 220,
            "La espada de dos manos de los tracios, de hoja larga y curva. Rara en Grecia: la traen los mercenarios. El escudo va a la espalda.");

        // spears
        public static readonly WeaponStats Dory = G("dory", "Dory", WeaponShape.Spear, Grip.Versatile, 13f, 28f, 2.05f, 0.95f, 2f, Bronze2, 1f, 120,
            "La lanza del hoplita: fresno, punta de hierro y regaton de bronce (el sauroter) para clavarla en tierra o rematar. Con escudo a una mano, sin el a dos.");
        public static readonly WeaponStats CommonSpear = G("lanza_comun", "Lanza comun", WeaponShape.Spear, Grip.Versatile, 11f, 24f, 1.9f, 0.97f, 1.8f, Iron, 1f, 60,
            "Una lanza sencilla de madera y hierro.");
        public static readonly WeaponStats Javelin = G("jabalina", "Jabalina", WeaponShape.Spear, Grip.OneHand, 9f, 18f, 1.6f, 1.12f, 1.45f, Iron, 1.02f, 35,
            "Asta ligera con punta de hierro, hecha para lanzar. Mantene G para arrojarla: vuela de punta y pega fuerte.");
        public static readonly WeaponStats Xyston = G("xyston", "Xyston", WeaponShape.Spear, Grip.Versatile, 13f, 27f, 2.3f, 0.85f, 2.4f, Iron, 0.97f, 150,
            "Lanza larga de jinete, con punta en los dos extremos: el mayor alcance, pero lenta.");
        public static readonly WeaponStats MercSpear = G("lanza_mercenario", "Lanza de mercenario", WeaponShape.Spear, Grip.Versatile, 14f, 29f, 2f, 0.98f, 1.9f, DarkIron, 1f, 140,
            "La lanza de los hombres de Kleandros: hierro oscuro, punta ancha y larga.");
        public static readonly WeaponStats FisherTrident = G("tridente_pesca", "Tridente de pescador", WeaponShape.Trident, Grip.Versatile, 11f, 24f, 1.8f, 0.92f, 1.7f, Iron, 1f, 50,
            "El tridente de pescar atunes del puerto. Pesca y pelea.");

        // maces and hammers
        public static readonly WeaponStats BronzeMace = G("maza_bronce", "Maza de bronce", WeaponShape.Mace, Grip.OneHand, 13f, 31f, 1.2f, 0.8f, 0.75f, Bronze2, 1f, 80,
            "Maza a una mano con cabeza de bronce. El golpe fuerte aturde.");
        public static readonly WeaponStats GreatMace = G("maza_dos_manos", "Maza a dos manos", WeaponShape.Maul, Grip.TwoHand, 21f, 52f, 1.5f, 0.6f, 1.05f, DarkIron, 0.84f, 170,
            "Maza pesada de mango largo. Lenta, pero rompe cualquier guardia. El escudo va a la espalda.");
        public static readonly WeaponStats Hammer = G("martillo", "Martillo", WeaponShape.Mace, Grip.OneHand, 12f, 30f, 1.15f, 0.85f, 0.7f, Iron, 1f, 60,
            "Martillo de herrero, de cabeza cuadrada. Sirve para el yunque y para la cabeza de un persa.");
        public static readonly WeaponStats WarHammer = G("martillo_guerra", "Martillo de guerra a dos manos", WeaponShape.Maul, Grip.TwoHand, 22f, 55f, 1.5f, 0.58f, 1.1f, Iron, 0.82f, 190,
            "Martillo de dos manos: el golpe mas fuerte. Muy lento. El escudo va a la espalda.");
        public static readonly WeaponStats SpikedMace = G("maza_pinchos", "Maza con pinchos", WeaponShape.Mace, Grip.OneHand, 14f, 33f, 1.2f, 0.78f, 0.78f, DarkIron, 1f, 100,
            "Maza de hierro erizada de pinchos.");
        public static readonly WeaponStats WarPick = G("pico", "Pico de guerra", WeaponShape.Axe, Grip.OneHand, 14f, 33f, 1.25f, 0.8f, 0.8f, Iron, 1f, 90,
            "Una punta de hierro en un mango: atraviesa el bronce de los escudos y los cascos.");
        public static readonly WeaponStats PersianMace = G("maza_persa", "Maza persa", WeaponShape.Mace, Grip.OneHand, 13f, 32f, 1.2f, 0.82f, 0.78f, Gilded, 1f, 90,
            "La maza de los oficiales persas, con cabeza de bronce dorado: arma y señal de mando.");

        // axes
        public static readonly WeaponStats WarAxe = G("hacha_guerra_1m", "Hacha de guerra", WeaponShape.Axe, Grip.OneHand, 15f, 34f, 1.3f, 0.75f, 0.85f, Iron, 1f, 100,
            "Hacha de combate a una mano: golpes duros y lentos.");
        public static readonly WeaponStats GreatWarAxe = G("hacha_guerra_2m", "Hacha de guerra a dos manos", WeaponShape.GreatAxe, Grip.TwoHand, 24f, 52f, 1.6f, 0.62f, 1.15f, Iron, 0.85f, 190,
            "Dos manos. Daño enorme pero lenta, y te mueves mas despacio. El escudo va a la espalda.");
        public static readonly WeaponStats Sagaris = G("sagaris", "Sagaris persa", WeaponShape.Axe, Grip.OneHand, 14f, 32f, 1.25f, 0.85f, 0.8f, PersianIron, 1f, 95,
            "El hacha de los persas y los escitas: hoja estrecha de un lado y pico del otro.");
        public static readonly WeaponStats BanditHatchet = G("hacha_bandido", "Hacha de bandido", WeaponShape.Axe, Grip.OneHand, 12f, 28f, 1.2f, 0.8f, 0.75f, Rust, 1f, 30,
            "Hacha corta, oxidada y mellada.");
        public static readonly WeaponStats Labrys = G("labrys", "Labrys", WeaponShape.GreatAxe, Grip.TwoHand, 25f, 54f, 1.6f, 0.6f, 1.15f, Bronze2, 0.84f, 230,
            "Hacha de doble filo de los antiguos reyes de Creta. A dos manos, pesadisima. El escudo va a la espalda.");

        // bows (infinite arrows; left click: quick shot, hold right: draw)
        const string Arrows = " Flechas infinitas. Clic izq.: disparo rapido. Mantener clic der.: tensar.";
        static readonly Color Yew = new Color(0.7f, 0.5f, 0.3f), Horn = new Color(0.42f, 0.3f, 0.2f), Pale = new Color(0.82f, 0.66f, 0.45f);
        public static readonly WeaponStats HuntingBow = G("arco_caza", "Arco de caza", WeaponShape.Bow, Grip.TwoHand, 8f, 22f, 0.6f, 1.02f, 1.25f, Pale, 1f, 40, "Arco sencillo de pastor y cazador." + Arrows);
        public static readonly WeaponStats CommonBow = G("arco_comun", "Arco comun", WeaponShape.Bow, Grip.TwoHand, 9f, 24f, 0.6f, 1f, 1.3f, Yew, 1f, 60, "Arco de madera de tejo." + Arrows);
        public static readonly WeaponStats GreekBow = G("arco_griego", "Arco griego", WeaponShape.Bow, Grip.TwoHand, 9f, 25f, 0.6f, 1.02f, 1.3f, Yew, 1f, 70, "Arco de los psiloi, la infanteria ligera griega." + Arrows);
        public static readonly WeaponStats BanditBow = G("arco_bandido", "Arco de bandido", WeaponShape.Bow, Grip.TwoHand, 7f, 20f, 0.6f, 1f, 1.2f, new Color(0.55f, 0.42f, 0.3f), 1f, 25, "Un arco torcido, de cuerda gastada." + Arrows);
        public static readonly WeaponStats WarBow = G("arco_guerra", "Arco de guerra", WeaponShape.Bow, Grip.TwoHand, 10f, 27f, 0.6f, 0.98f, 1.35f, Horn, 1f, 110, "Arco recio, hecho para atravesar escudos de mimbre." + Arrows);
        public static readonly WeaponStats PersianBow = G("arco_persa", "Arco persa", WeaponShape.Bow, Grip.TwoHand, 10f, 26f, 0.6f, 1.08f, 1.25f, Horn, 1f, 100, "Arco compuesto de los persas: corto y rapido. Dicen que sus flechas tapan el sol." + Arrows);
        public static readonly WeaponStats HeavyBow = G("arco_pesado", "Arco pesado", WeaponShape.Bow, Grip.TwoHand, 12f, 32f, 0.6f, 0.85f, 1.45f, Horn, 1f, 150, "Arco largo y duro de tensar: lento, pero cada flecha pega como una lanza." + Arrows);
        public static readonly WeaponStats ScythianBow = G("arco_escita", "Arco escita", WeaponShape.Bow, Grip.TwoHand, 10f, 26f, 0.6f, 1.12f, 1.15f, new Color(0.35f, 0.25f, 0.18f), 1f, 130, "El arco de doble curva de los escitas, el pueblo de los jinetes arqueros: el mas rapido." + Arrows);
        public static readonly WeaponStats CretanBow = G("arco_cretense", "Arco cretense", WeaponShape.Bow, Grip.TwoHand, 11f, 28f, 0.6f, 1f, 1.35f, new Color(0.5f, 0.36f, 0.24f), 1f, 160, "Los arqueros de Creta son los mejores de Grecia, y se alquilan caros. Su arco tambien." + Arrows);

        // daggers
        public static readonly WeaponStats Encheiridion = G("encheiridion", "Encheiridion", WeaponShape.Dagger, Grip.OneHand, 7f, 16f, 0.85f, 1.5f, 0.28f, Steel, 1.06f, 40,
            "La daga griega comun, de doble filo. Muy rapida, poco alcance; agachado y por la espalda, mata sin ruido.");
        public static readonly WeaponStats HuntingDagger = G("daga_caza", "Daga de caza", WeaponShape.Dagger, Grip.OneHand, 7f, 15f, 0.85f, 1.5f, 0.3f, Iron, 1.06f, 25,
            "Daga ancha de desollar.");
        public static readonly WeaponStats MercDagger = G("daga_mercenario", "Daga de mercenario", WeaponShape.Dagger, Grip.OneHand, 8f, 18f, 0.9f, 1.5f, 0.32f, DarkIron, 1.06f, 60,
            "Larga y negra, para colarse entre las placas de una coraza.");
        public static readonly WeaponStats BanditDagger = G("daga_bandido", "Daga de bandido", WeaponShape.Dagger, Grip.OneHand, 6f, 14f, 0.8f, 1.55f, 0.27f, Rust, 1.06f, 15,
            "Una daga mellada de mango atado con cuero.");

        /// <summary>The campaign's own arsenal, by family (the armoury test lays it out on the ground).</summary>
        public static readonly WeaponStats[] Greek =
        {
            XiphosSparta, Xiphos, XiphosThebes, Machaira, CommonSword, ShortSword, Rhomphaia,
            Dory, CommonSpear, Javelin, Xyston, MercSpear, FisherTrident,
            BronzeMace, GreatMace, Hammer, WarHammer, SpikedMace, WarPick, PersianMace,
            WarAxe, GreatWarAxe, Sagaris, BanditHatchet, Labrys,
            HuntingBow, CommonBow, GreekBow, BanditBow, WarBow, PersianBow, HeavyBow, ScythianBow, CretanBow,
            Encheiridion, HuntingDagger, MercDagger, BanditDagger,
        };
        static WeaponStats[] Join(WeaponStats[] a, WeaponStats[] b) { var l = new List<WeaponStats>(a); l.AddRange(b); return l.ToArray(); }

        /// <summary>The campaign's arms (found by id when another game says what a rival carries).</summary>
        public static readonly WeaponStats[] Campaign = Join(new[] { Akinakes, PersianSpear, PersianDagger, Club, HuntingSpear, BanditAxe, Knife, PoseidonTrident, MycenaeanSword, LisiasSpear, LykosAxe, KnossosLabrys, ArsamesAkinakes, Kopis, MercSword, MercBow }, Greek);

        /// <summary>Everything the mercator sells (and the arena racks can hold), in shop order.</summary>
        public static readonly WeaponStats[] Arsenal =
            { Gladius, Dagger, Mace, Axe, Spatha, Hispaniensis, Spear, Trident, Bow, GreatAxe, Maul, Greatsword };

        public static readonly WeaponStats[] EnemyPool = { Spatha, Axe, Mace };

        public static WeaponStats ByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var w in Arsenal) if (w.Name == name || w.Id == name) return w;
            foreach (var w in Campaign) if (w.Name == name || w.Id == name) return w;
            if (name == Rudis.Name || name == Rudis.Id || name == "Rudis") return Rudis;
            if (name == "Maza" || name == "Club") return Mace;
            return null;
        }

        /// <summary>Opponents' weapons get more varied every day.</summary>
        public static WeaponStats[] PoolForDay(int day)
        {
            var list = new List<WeaponStats> { Gladius, Spatha, Axe, Mace, Dagger };
            if (day >= 2) { list.Add(Spear); list.Add(Trident); list.Add(Bow); }
            if (day >= 3) { list.Add(GreatAxe); list.Add(Maul); list.Add(Greatsword); }
            return list.ToArray();
        }
    }

    public enum ShieldShape { Scutum, RoundWood, RoundIron, Aspis, Boeotian, Spara, Pelta, Taka, Wicker }

    /// <summary>The three shields: block strength, guard-break stagger, disarm resistance, weight.</summary>
    public class ShieldStats
    {
        public string Id, Name, Description;
        public ShieldShape Shape;
        public float BlockLight, BlockHeavy, GuardBreakStagger, DisarmResistance, MoveMul;
        public int Price;
        /// <summary>Its own face and size, when it has them (the campaign's shields: a Spartan aspis is red, a pelta small).</summary>
        public Color Face = new Color(0.55f, 0.4f, 0.25f);
        public float Size = 1f;
        public bool OwnFace;
    }

    public static class ShieldLibrary
    {
        public static readonly ShieldStats Wood = new ShieldStats
        {
            Id = "parma", Name = "Parma de madera", Shape = ShieldShape.RoundWood, BlockLight = 0.92f, BlockHeavy = 0.65f,
            GuardBreakStagger = 0.45f, DisarmResistance = 0.3f, MoveMul = 1f, Price = 40,
            Description = "Escudo redondo ligero. Bloqueo: ligero 92%, fuerte 65%. No te frena."
        };
        public static readonly ShieldStats Scutum = new ShieldStats
        {
            Id = "scutum", Name = "Scutum", Shape = ShieldShape.Scutum, BlockLight = 0.97f, BlockHeavy = 0.8f,
            GuardBreakStagger = 0.35f, DisarmResistance = 0.5f, MoveMul = 0.97f, Price = 75,
            Description = "El gran escudo legionario. Bloqueo: ligero 97%, fuerte 80%. Mitad de desarmes."
        };
        public static readonly ShieldStats Iron = new ShieldStats
        {
            Id = "clipeus", Name = "Clipeus de hierro", Shape = ShieldShape.RoundIron, BlockLight = 0.98f, BlockHeavy = 0.88f,
            GuardBreakStagger = 0.3f, DisarmResistance = 0.6f, MoveMul = 0.93f, Price = 140,
            Description = "Escudo redondo de hierro: el que mejor bloquea (fuerte 88%), pero pesa (-7% velocidad)."
        };
        // ---- the campaign's (480 BC)
        static ShieldStats S(string id, string name, ShieldShape shape, float bl, float bh, float gb, float dr, float move, int price, Color face, float size, string desc)
            => new ShieldStats { Id = id, Name = name, Shape = shape, BlockLight = bl, BlockHeavy = bh, GuardBreakStagger = gb, DisarmResistance = dr, MoveMul = move, Price = price, Face = face, Size = size, OwnFace = true, Description = desc };
        public static readonly ShieldStats AspisSparta = S("aspis_esparta", "Aspis espartano", ShieldShape.Aspis, 0.98f, 0.88f, 0.3f, 0.6f, 0.93f, 160, new Color(0.6f, 0.08f, 0.06f), 1.5f,
            "El aspis de Esparta: bronce sobre madera, rojo, con la lambda de Lacedemonia. Cubre del menton a la rodilla. Bloqueo: ligero 98%, fuerte 88%; pesa.");
        public static readonly ShieldStats Aspis = S("aspis", "Aspis", ShieldShape.Aspis, 0.97f, 0.86f, 0.32f, 0.58f, 0.93f, 140, new Color(0.13f, 0.11f, 0.1f), 1.45f,
            "El gran escudo redondo del hoplita (al que algunos llaman hoplon). Bloqueo: ligero 97%, fuerte 86%; pesa.");
        public static readonly ShieldStats Boeotian = S("escudo_beocio", "Escudo tebano", ShieldShape.Boeotian, 0.97f, 0.85f, 0.32f, 0.55f, 0.94f, 150, new Color(0.18f, 0.3f, 0.6f), 1.4f,
            "El escudo de Beocia, con las dos escotaduras a los lados. Bloqueo: ligero 97%, fuerte 85%.");
        public static readonly ShieldStats Spara = S("spara", "Spara persa", ShieldShape.Spara, 0.95f, 0.72f, 0.4f, 0.45f, 0.98f, 60, new Color(0.72f, 0.6f, 0.38f), 1f,
            "El escudo alto de mimbre y cuero de la infanteria persa: cubre mucho y pesa poco, pero cede al golpe fuerte (72%).");
        public static readonly ShieldStats Taka = S("taka", "Taka persa", ShieldShape.Taka, 0.9f, 0.6f, 0.48f, 0.3f, 1f, 35, new Color(0.7f, 0.56f, 0.32f), 0.8f,
            "Escudo corto de mimbre de los persas, en forma de violin, con un umbo de bronce. Ligero; para el golpe fuerte sirve poco.");
        public static readonly ShieldStats Pelta = S("pelta", "Pelta tracia", ShieldShape.Pelta, 0.91f, 0.62f, 0.45f, 0.3f, 1f, 40, new Color(0.5f, 0.36f, 0.22f), 1.2f,
            "El escudo liviano de los tracios y los peltastas: mimbre y piel de cabra. No te frena.");
        public static readonly ShieldStats HeavyShield = S("escudo_pesado", "Escudo pesado", ShieldShape.Aspis, 0.99f, 0.92f, 0.25f, 0.7f, 0.88f, 200, new Color(0.55f, 0.55f, 0.58f), 1.45f,
            "Un aspis forrado de hierro: casi nada lo atraviesa (fuerte 92%), pero te mueves un 12% mas lento.");
        public static readonly ShieldStats WickerShield = S("escudo_mimbre", "Escudo de mimbre", ShieldShape.Wicker, 0.88f, 0.55f, 0.5f, 0.25f, 1f, 15, new Color(0.62f, 0.5f, 0.3f), 0.95f,
            "Un escudo de bandido, de mimbre trenzado. Algo es algo.");
        public static readonly ShieldStats[] Greek = { AspisSparta, Aspis, Boeotian, HeavyShield, Pelta, Spara, Taka, WickerShield };

        public static readonly ShieldStats[] All = { Wood, Scutum, Iron };

        public static ShieldStats ById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var s in All) if (s.Id == id) return s;
            foreach (var s in Greek) if (s.Id == id) return s;
            return null;
        }
    }
}
