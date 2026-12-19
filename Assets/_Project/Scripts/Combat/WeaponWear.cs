using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// The player's blades lose their edge as they strike (chapter I): 2% a light blow, 5% a heavy one, on whatever they
    /// hit (a guard too). A blunt weapon does less harm: half at no edge at all. A whetstone (V, the healing wheel) gives
    /// back half of what was lost on the weapon in hand; the smith puts it back as new for 15 drachmas. Bows, fists and
    /// kicks do not wear.
    /// </summary>
    public static class WeaponWear
    {
        public const float LightWear = 0.02f, HeavyWear = 0.05f, MinDamage = 0.5f, StoneGives = 0.5f;
        public const int RepairPrice = 15, StonePrice = 10;

        public static bool Here => Gladiator.Arena.Chapter1.Active;

        /// <summary>Does this weapon wear (a blade or a haft that strikes)?</summary>
        public static bool Wears(Weapon w) => w != null && w.Stats != null && !w.Stats.IsRanged && w.Stats.Shape != WeaponShape.Fists && !w.Relic;

        /// <summary>What a weapon's damage is scaled by, from its edge.</summary>
        public static float DamageOf(Weapon w) => w == null ? 1f : Mathf.Lerp(MinDamage, 1f, w.Edge);

        public static string Percent(Weapon w) => Mathf.RoundToInt((w != null ? w.Edge : 1f) * 100f) + "%";
        public static string Percent(float edge) => Mathf.RoundToInt(edge * 100f) + "%";

        /// <summary>The player's weapon struck something: its edge goes down; a word when it crosses half, a quarter, nothing.</summary>
        public static void Struck(Fighter f, Weapon w, AttackType type)
        {
            if (!Here || f == null || type == AttackType.Kick || !Wears(w) || f.GetComponent<PlayerController>() == null) return;
            float before = w.Edge;
            w.Edge = Mathf.Max(0f, w.Edge - (type == AttackType.Heavy ? HeavyWear : LightWear));
            Worn++;
            string name = w.Stats.Name.ToUpperInvariant();
            string said = null;
            if (before > 0f && w.Edge <= 0f) said = "¡" + name + " SIN FILO! HACE LA MITAD DE DAÑO. AFILALA (V) O LLEVALA AL HERRERO";
            else if (before > 0.25f && w.Edge <= 0.25f) said = name + " MUY GASTADA (" + Percent(w) + "): AFILALA CON UNA PIEDRA (V)";
            else if (before > 0.5f && w.Edge <= 0.5f) said = name + " PIERDE EL FILO (" + Percent(w) + ")";
            if (said != null) { Gladiator.UI.GameHUD.For(f)?.ShowOwn(said, 3f); Debug.Log($"[WEAR] {w.Stats.Name} edge {before:0.00} -> {w.Edge:0.00}"); }
        }
        public static int Worn { get; private set; }

        /// <summary>A whetstone on the weapon in hand: the line to show.</summary>
        public static string Sharpen(Fighter f)
        {
            if (f == null || !f.IsAlive) return null;
            if (Supplies.Whetstones <= 0) return "NO TIENES PIEDRAS DE AFILAR (LAS VENDE EL HERRERO)";
            var w = f.CurrentWeapon;
            if (!Wears(w)) return "NO TIENES NADA QUE AFILAR EN LA MANO";
            if (w.Edge >= 0.995f) return w.Stats.Name.ToUpperInvariant() + " YA TIENE TODO SU FILO";
            Supplies.Whetstones--;
            float before = w.Edge;
            w.Edge = Mathf.Min(1f, w.Edge + (1f - w.Edge) * StoneGives);
            Gladiator.Audio.AudioManager.Flat2D("ui_select", 0.5f);
            Debug.Log($"[WEAR] whetstone on {w.Stats.Name}: {before:0.00} -> {w.Edge:0.00}, {Supplies.Whetstones} stones left");
            return "AFILAS " + w.Stats.Name.ToUpperInvariant() + ": FILO " + Percent(before) + " -> " + Percent(w) + "   (TE QUEDAN " + Supplies.Whetstones + " PIEDRAS)";
        }
    }
}
