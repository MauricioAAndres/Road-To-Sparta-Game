using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// What the player carries to heal himself (chapter I): potions of life (50 at once) and bandages (40 over 8 seconds,
    /// 5 a second). Held V opens the wheel to use one; a chest holds a potion one time in ten, a bandage one in four.
    /// A new chapter I starts with 1 potion and 2 bandages; they are kept in the chapter's save.
    /// </summary>
    public static class Supplies
    {
        public const float PotionHeal = 50f, BandageHeal = 40f, BandagePerSecond = 5f;
        public const float PotionChance = 0.10f, BandageChance = 0.25f;
        public const int StartPotions = 1, StartBandages = 2;

        public static int Potions = StartPotions, Bandages = StartBandages;
        /// <summary>Whetstones (the smith sells them): each gives back half the edge lost by the weapon in hand.</summary>
        public static int Whetstones;
        /// <summary>Life still to come from the bandages put on.</summary>
        public static float BandageLeft { get; private set; }
        /// <summary>The kit can be used here (chapter I).</summary>
        public static bool Here => Gladiator.Arena.Chapter1.Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Reset(); }

        /// <summary>A new chapter: the kit one starts with.</summary>
        public static void Reset() { Potions = StartPotions; Bandages = StartBandages; Whetstones = 0; BandageLeft = 0f; }

        public static void Set(int potions, int bandages, int whetstones = 0) { Potions = Mathf.Max(0, potions); Bandages = Mathf.Max(0, bandages); Whetstones = Mathf.Max(0, whetstones); BandageLeft = 0f; }

        public static string PotionLabel => "POCION DE VIDA (" + Potions + ")";
        public static string StoneLabel => "PIEDRA DE AFILAR (" + Whetstones + ")";
        public static string BandageLabel => "VENDAJE (" + Bandages + ")" + (BandageLeft > 0f ? " ..." : "");

        /// <summary>Drinks a potion: the line to show.</summary>
        public static string DrinkPotion(Fighter f)
        {
            if (f == null || !f.IsAlive) return null;
            if (Potions <= 0) return "NO TE QUEDAN POCIONES";
            if (f.Health.Current >= f.Health.Max - 0.5f) return "YA TIENES TODA LA VIDA";
            Potions--;
            f.Health.Heal(PotionHeal);
            Gladiator.Audio.AudioManager.Flat2D("ui_select", 0.7f);
            Debug.Log($"[KIT] potion: hp {f.Health.Current:0}/{f.Health.Max:0}, {Potions} left");
            return "BEBES UNA POCION: +" + PotionHeal.ToString("0") + " DE VIDA   (TE QUEDAN " + Potions + ")";
        }

        /// <summary>Puts on a bandage (it heals over the next 8 seconds): the line to show.</summary>
        public static string PutBandage(Fighter f)
        {
            if (f == null || !f.IsAlive) return null;
            if (Bandages <= 0) return "NO TE QUEDAN VENDAJES";
            if (f.Health.Current >= f.Health.Max - 0.5f) return "YA TIENES TODA LA VIDA";
            Bandages--;
            BandageLeft += BandageHeal;
            Gladiator.Audio.AudioManager.Flat2D("ui_select", 0.5f);
            Debug.Log($"[KIT] bandage on: {BandageLeft:0} to heal, {Bandages} left");
            return "TE VENDAS LAS HERIDAS: +" + BandageHeal.ToString("0") + " DE VIDA EN " + (BandageHeal / BandagePerSecond).ToString("0") + " SEGUNDOS   (TE QUEDAN " + Bandages + ")";
        }

        /// <summary>The bandages heal, 5 a second, while there is life to give back.</summary>
        public static void Tick(Fighter f, float dt)
        {
            if (BandageLeft <= 0f || f == null) return;
            if (!f.IsAlive) { BandageLeft = 0f; return; }
            float k = Mathf.Min(BandageLeft, BandagePerSecond * dt);
            BandageLeft -= k;
            f.Health.Heal(k);
        }

        /// <summary>What a chest adds besides its own things (null: nothing).</summary>
        public static string FromChest(System.Random rng)
        {
            string s = null;
            if (rng.NextDouble() < PotionChance) { Potions++; s = "UNA POCION DE VIDA"; }
            if (rng.NextDouble() < BandageChance) { Bandages++; s = s == null ? "UN VENDAJE" : s + "  -  UN VENDAJE"; }
            return s;
        }
    }
}
