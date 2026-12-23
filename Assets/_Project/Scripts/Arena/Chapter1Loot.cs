using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// What chapter I's chests hold. The first time a chest is opened it gives all it holds: drachmas (or Persian darics,
    /// counted in drachmas), food (life back), armour (worn at once if it guards more than what is in that place; if not,
    /// it is sold for half its worth) and weapons (laid on the ground in front of it, to be picked up with E). The chests
    /// of the bosses and the hidden ones give their loot only once; the others (the camp, the Persian camps) fill again
    /// with a little money and food a day later. Each player loots his own chests (online too): what he takes, his
    /// drachmas and the armour he wears are his and are saved with his chapter (see <see cref="Chapter1Saver"/>).
    /// </summary>
    public static class Chapter1Loot
    {
        enum K { Coins, Food, Armor, Weapon, Jewel }
        struct Item
        {
            public K Kind; public string Id, Name; public int Min, Max;
            public static Item Coins(int a, int b, string name = null) => new Item { Kind = K.Coins, Min = a, Max = b, Name = name };
            public static Item Food(string name) => new Item { Kind = K.Food, Name = name };
            public static Item Armor(string id) => new Item { Kind = K.Armor, Id = id };
            public static Item Weapon(string id) => new Item { Kind = K.Weapon, Id = id };
            public static Item Jewel(string name, int worth) => new Item { Kind = K.Jewel, Name = name, Min = worth, Max = worth };
        }
        class Table { public Item[] First, Again; } // Again null: once only

        static readonly Dictionary<string, Table> Tables = new Dictionary<string, Table>
        {
            // Leonidas' camp: a few coins and the soldiers' bread
            ["camp"] = new Table { First = new[] { Item.Coins(1, 3), Item.Food("PAN Y QUESO") }, Again = new[] { Item.Food("PAN Y QUESO") } },
            // the Persians: darics and their arms; the Immortal's camp a breastplate too
            ["pcamp1"] = new Table { First = new[] { Item.Coins(2, 5, "DARICOS PERSAS"), Item.Weapon("akinakes") }, Again = new[] { Item.Coins(1, 2, "DARICOS PERSAS") } },
            ["pcamp2"] = new Table { First = new[] { Item.Coins(2, 5, "DARICOS PERSAS"), Item.Weapon("arco_persa") }, Again = new[] { Item.Coins(1, 2, "DARICOS PERSAS") } },
            ["pcamp3"] = new Table { First = new[] { Item.Coins(4, 6, "DARICOS PERSAS"), Item.Armor("pectoral_cuero") }, Again = new[] { Item.Coins(1, 2, "DARICOS PERSAS") } },
            ["pcamp4"] = new Table { First = new[] { Item.Coins(2, 5, "DARICOS PERSAS"), Item.Weapon("sagaris") }, Again = new[] { Item.Coins(1, 2, "DARICOS PERSAS") } },
            ["pcamp5"] = new Table { First = new[] { Item.Coins(3, 6, "DARICOS PERSAS"), Item.Weapon("maza_persa") }, Again = new[] { Item.Coins(1, 2, "DARICOS PERSAS") } },
            // the small bandit camps on the mountain road
            ["bcamp1"] = new Table { First = new[] { Item.Coins(2, 5), Item.Food("PAN Y VINO") }, Again = new[] { Item.Coins(0, 2) } },
            ["bcamp2"] = new Table { First = new[] { Item.Coins(3, 6), Item.Weapon("kopis") }, Again = new[] { Item.Coins(0, 2) } },
            // Lykos and his bandits
            ["bandits"] = new Table { First = new[] { Item.Coins(12, 12), Item.Armor("musleras_cuero"), Item.Armor("hombreras_cuero"), Item.Weapon("hacha_lykos") } },
            // the alpha wolf's cave: its pelt, Lisias' hunting spear and his arm guards
            ["caves_under"] = new Table { First = new[] { Item.Armor("piel_lobo"), Item.Weapon("venablo_lisias"), Item.Armor("manica_lino") } },
            // the lord of the Mycenaean fort
            ["ruins_under"] = new Table { First = new[] { Item.Weapon("espada_micenica"), Item.Armor("casco_micenico"), Item.Coins(30, 30, "ORO MICENICO") } },
            // the towers
            ["tower1"] = new Table { First = new[] { Item.Weapon("arco_griego"), Item.Coins(4, 4) } },
            ["pcampbig"] = new Table { First = new[] { Item.Coins(8, 12, "DARICOS PERSAS"), Item.Armor("pectoral_cuero"), Item.Weapon("arco_escita") }, Again = new[] { Item.Coins(2, 3, "DARICOS PERSAS") } },
            // the Persians' great camp: its captain's chest
            ["pfort"] = new Table { First = new[] { Item.Coins(24, 24, "DARICOS PERSAS"), Item.Armor("hombreras_hierro"), Item.Weapon("lanza_persa"), Item.Jewel("EL SELLO DE ARSAMES", 20), Item.Weapon("akinakes_arsames") }, Again = new[] { Item.Coins(2, 5, "DARICOS PERSAS") } },
            ["tower2"] = new Table { First = new[] { Item.Coins(6, 6), Item.Armor("botas_hierro"), Item.Weapon("arco_guerra") } },
            ["falls_cave"] = new Table { First = new[] { Item.Coins(15, 15, "MONEDAS ANTIGUAS"), Item.Jewel("UNA COPA DE PLATA", 12), Item.Weapon("labrys_cnosos") }, Again = null },
            // the bandits' den in the catacombs
            // the old silver mine: what the miners left when it fell on them
            ["mine_under"] = new Table { First = new[] { Item.Coins(8, 8, "PLATA EN BRUTO"), Item.Jewel("UNA PEPITA DE PLATA", 12) }, Again = null },
            // chapter III
            ["farm"] = new Table { First = new[] { Item.Coins(5, 5), Item.Food("PAN Y HIGOS SECOS") } },
            ["horsecamp"] = new Table { First = new[] { Item.Coins(14, 14, "DARICOS PERSAS"), Item.Weapon("lanza_persa"), Item.Armor("hombreras_hierro") } },
            ["hysiae"] = new Table { First = new[] { Item.Coins(4, 4), Item.Armor("botas_cuero") } },
            ["den"] = new Table { First = new[] { Item.Coins(12, 12), Item.Jewel("UN ANILLO DE CORINTO", 10), Item.Weapon("majaira") } },
            ["zeus"] = new Table { First = new[] { Item.Armor("casco_corintio"), Item.Jewel("UNA HOJA DE ROBLE DE ORO", 20) } },
            ["eleutherae"] = new Table { First = new[] { Item.Coins(10, 10), Item.Armor("linotorax"), Item.Weapon("arco_griego") } },
            ["catacombs"] = new Table { First = new[] { Item.Coins(20, 20), Item.Jewel("UN COLLAR DE ORO", 15), Item.Weapon("majaira") } },
        };

        public const float RefillHours = 24f;
        /// <summary>The player's drachmas (chapter I).</summary>
        public static int Drachmas;
        /// <summary>The chests already looted: key -> the hour (Day*24+Hour) they were.</summary>
        static readonly Dictionary<string, float> looted = new Dictionary<string, float>();
        public static int LootedCount => looted.Count;
        /// <summary>Has he opened a chest of that place yet.</summary>
        public static bool LootedAny(string where) { foreach (var k in looted.Keys) if (k.StartsWith(where + "#")) return true; return false; }
        /// <summary>For the tests: the weapons the last chest put down.</summary>
        public static readonly List<Weapon> LastWeapons = new List<Weapon>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Drachmas = 0; looted.Clear(); inside.Clear(); LastWeapons.Clear(); }

        static float Now => Chapter1.Day * 24f + Chapter1.Hour;

        public static void Clear() { Drachmas = 0; looted.Clear(); inside.Clear(); }

        /// <summary>The save's form: "key=hour".</summary>
        public static List<string> Saved()
        {
            var l = new List<string>();
            foreach (var kv in looted) l.Add(kv.Key + "=" + kv.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var kv in inside) if (kv.Value.Count > 0) l.Add("in:" + kv.Key + "=" + string.Join("|", kv.Value)); // (what was left in it)
            return l;
        }

        public static void Restore(IEnumerable<string> saved, int drachmas)
        {
            Drachmas = drachmas;
            looted.Clear(); inside.Clear();
            if (saved == null) return;
            foreach (var s in saved)
            {
                if (s.StartsWith("in:")) { int e = s.IndexOf('='); if (e > 3) inside[s.Substring(3, e - 3)] = new List<string>(s.Substring(e + 1).Split('|')); continue; }
                int i = s.LastIndexOf('=');
                if (i <= 0) continue;
                if (float.TryParse(s.Substring(i + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h)) looted[s.Substring(0, i)] = h;
            }
        }

        // ------------------------------------------------------------------ what is inside
        /// <summary>What lies in each opened chest and has not been taken yet (saved: "in:key=entry|entry").
        /// An entry: "$:n:NAME" coins, "j:n:NAME" a jewel, "f:NAME" food, "a:id" armour, "w:id" a weapon, "potion", "bandage".</summary>
        static readonly Dictionary<string, List<string>> inside = new Dictionary<string, List<string>>();

        /// <summary>The chest looked into: it fills the first time (and again a day later, the chests that do); what is in it now.</summary>
        public static List<string> Look(Ch1Thing t)
        {
            if (t == null || t.Key == null || !Tables.TryGetValue(t.Where, out var table)) return new List<string>();
            if (!inside.TryGetValue(t.Key, out var l)) inside[t.Key] = l = new List<string>();
            Item[] items = null;
            if (!looted.TryGetValue(t.Key, out float at)) items = table.First;
            else if (table.Again != null && Now - at >= RefillHours) items = table.Again;
            if (items == null) return l;
            looted[t.Key] = Now;
            var rng = new System.Random(t.Key.GetHashCode() ^ (int)(Now * 7f));
            foreach (var it in items)
                switch (it.Kind)
                {
                    case K.Coins: { int n = rng.Next(it.Min, it.Max + 1); if (n > 0) l.Add("$:" + n + ":" + (it.Name ?? "")); break; }
                    case K.Jewel: l.Add("j:" + it.Min + ":" + it.Name); break;
                    case K.Food: l.Add("f:" + it.Name); break;
                    case K.Armor: l.Add("a:" + it.Id); break;
                    case K.Weapon:
                        var ws = WeaponLibrary.ByName(it.Id);
                        if (ws != null && (!ws.Unique || items == table.First)) l.Add("w:" + it.Id);
                        break;
                }
            if (rng.NextDouble() < Supplies.PotionChance) l.Add("potion"); // a potion one time in ten, a bandage one in four
            if (rng.NextDouble() < Supplies.BandageChance) l.Add("bandage");
            Debug.Log($"[LOOT] chest {t.Key} {(items == table.First ? "first" : "filled again")}: {string.Join(", ", l)}");
            return l;
        }

        /// <summary>How an entry reads in the chest's window.</summary>
        public static string Label(string e)
        {
            var p = e.Split(':');
            switch (p[0])
            {
                case "$": return (p.Length > 2 && p[2] != "" ? p[2] + " - " : "") + p[1] + " DRACMAS";
                case "j": return p[2] + " - VALE " + p[1] + " DRACMAS";
                case "f": return p[1];
                case "potion": return "POCION DE VIDA";
                case "bandage": return "VENDAJE";
                case "a": { var a = ArmorLibrary.ById(p[1]); return a != null ? a.Name.ToUpperInvariant() : p[1]; }
                case "w": { var w = WeaponLibrary.ByName(p[1]); return w == null ? p[1] : w.Name.ToUpperInvariant() + (w.Unique ? "   (UNICA)" : ""); }
            }
            return e;
        }

        /// <summary>The words under the chest's window for an entry.</summary>
        public static string Blurb(string e)
        {
            if (e.StartsWith("w:") || e.StartsWith("a:"))
            {
                string d = Pack.DescOf(e);
                var w = e.StartsWith("w:") ? WeaponLibrary.ByName(e.Substring(2)) : null;
                if (w != null) d = "DAÑO " + w.LightDamage.ToString("0") + "/" + w.HeavyDamage.ToString("0") + "  ALCANCE " + w.Reach.ToString("0.0") + "  PESO " + Pack.KgOf(e).ToString("0.#") + " KG.  " + d + (w.Unique ? "  UN ARMA UNICA: NO HAY OTRA, NO SE VENDE Y NUNCA SE PIERDE." : "");
                return d;
            }
            if (e.StartsWith("f:")) return "Comer: recuperas un poco de vida.";
            if (e.StartsWith("j:")) return "Una pieza de valor: se cambia por dracmas al tomarla.";
            return null;
        }

        /// <summary>One thing out of the chest: the line to show (null: it stays, there is no room for it).</summary>
        public static string Take(Ch1Thing t, Fighter p, string e)
        {
            if (t == null || !inside.TryGetValue(t.Key, out var l) || !l.Contains(e)) return null;
            string said = null;
            var parts = e.Split(':');
            switch (parts[0])
            {
                case "$": case "j":
                {
                    int n = int.Parse(parts[1]);
                    Drachmas += n;
                    said = Label(e) + "   (TIENES " + Drachmas + " DRACMAS)";
                    break;
                }
                case "f": p.Health.Heal(p.Health.Max * 0.2f); said = parts[1] + ": RECUPERAS FUERZAS"; break;
                case "potion": Supplies.Potions++; said = "UNA POCION DE VIDA"; break;
                case "bandage": Supplies.Bandages++; said = "UN VENDAJE"; break;
                case "a": said = Wear(p, parts[1]); break;
                case "w":
                {
                    var ws = WeaponLibrary.ByName(parts[1]);
                    if (ws == null) break;
                    if (Pack.Receive(e)) { said = ws.Name.ToUpperInvariant() + " (A LA MOCHILA)"; break; }
                    // the pack is full of arms: it goes on the ground in front of the chest, to be picked up with E
                    var w = WeaponFactory.Create(ws);
                    Vector3 side = Vector3.Cross(Vector3.up, t.Front).normalized;
                    w.transform.position = t.Pos + t.Front * 0.75f + side * (LastWeapons.Count * 0.6f - 0.3f) + Vector3.up * 0.35f;
                    w.transform.rotation = Quaternion.LookRotation(side, Vector3.up);
                    w.gameObject.SetActive(true);
                    w.Drop(Vector3.zero);
                    LastWeapons.Add(w);
                    said = ws.Name.ToUpperInvariant() + " (NO CABE EN LA MOCHILA: A TUS PIES)";
                    break;
                }
            }
            if (said == null) return null;
            l.Remove(e);
            Debug.Log($"[LOOT] took {e} from {t.Key}: {said}; drachmas {Drachmas}");
            return said;
        }

        /// <summary>The chest opened and all taken at once (tests, and the old way): the line to show.</summary>
        public static string Open(Ch1Thing t, Fighter p)
        {
            LastWeapons.Clear();
            var l = Look(t);
            if (l.Count == 0) return "EL COFRE ESTA VACIO";
            var lines = new List<string>();
            foreach (var e in new List<string>(l)) { var s = Take(t, p, e); if (s != null) lines.Add(s.Split(new[] { "   (TIENES" }, System.StringSplitOptions.None)[0]); }
            return "ENCUENTRAS: " + string.Join("  -  ", lines) + "   (TIENES " + Drachmas + " DRACMAS)";
        }

        static float Worth(ArmorPiece a) => a == null ? 0f : a.Protect[0] + a.Protect[1] + a.Protect[2] + a.Protect[3];

        /// <summary>Put on if it guards more than what is in its place; into the pack if not (null: no room, it stays).</summary>
        /// <summary>An armour piece given (a reward): worn if better, else into the pack; null if neither.</summary>
        public static string Give(Fighter p, string id) => Wear(p, id);

        static string Wear(Fighter p, string id)
        {
            var a = ArmorLibrary.ById(id);
            if (a == null) return null;
            var cur = p.Armor != null ? p.Armor[a.Slot] : null;
            if (cur != null && Worth(cur) >= Worth(a))
                return Pack.Receive(Pack.KeyOf(a)) ? a.Name.ToUpperInvariant() + " (A LA MOCHILA)" : null;
            var ids = new List<string>();
            if (p.Armor != null) foreach (var x in p.Armor.Pieces) if (x != null && x.Slot != a.Slot) ids.Add(x.Id);
            ids.Add(a.Id);
            Dress(p, ids);
            if (Pack.Wearing != "tunica_espartana" && Pack.Wearing != "propia") Pack.WearClothes(p, Pack.Wearing);
            string off = "";
            if (cur != null)
            {
                if (Pack.Receive(Pack.KeyOf(cur))) off = ", " + cur.Name.ToUpperInvariant() + " A LA MOCHILA";
                else { int v = Mathf.Max(2, cur.Price / 5); Drachmas += v; off = ", " + cur.Name.ToUpperInvariant() + " VENDIDA: " + v + " DRACMAS"; }
            }
            return a.Name.ToUpperInvariant() + " (TE LA PONES" + off + ")";
        }

        /// <summary>The body rebuilt with these pieces on.</summary>
        public static void Dress(Fighter p, List<string> ids)
        {
            var rig = p.GetComponentInChildren<HumanoidRig>();
            if (rig == null) { p.SetArmor(ArmorSet.FromIds(ids)); return; }
            CharacterFactory.RebuildBody(p, rig.Appearance, ArmorSet.FromIds(ids));
        }

        public static List<string> Worn(Fighter p)
        {
            var l = new List<string>();
            if (p != null && p.Armor != null) foreach (var x in p.Armor.Pieces) if (x != null) l.Add(x.Id);
            return l;
        }
    }
}
