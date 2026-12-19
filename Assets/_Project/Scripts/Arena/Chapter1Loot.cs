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
            ["camp"] = new Table { First = new[] { Item.Coins(2, 6), Item.Food("PAN Y QUESO") }, Again = new[] { Item.Coins(1, 3), Item.Food("PAN Y QUESO") } },
            // the Persians: darics and their arms; the Immortal's camp a breastplate too
            ["pcamp1"] = new Table { First = new[] { Item.Coins(6, 12, "DARICOS PERSAS"), Item.Weapon("akinakes") }, Again = new[] { Item.Coins(3, 6, "DARICOS PERSAS") } },
            ["pcamp2"] = new Table { First = new[] { Item.Coins(6, 12, "DARICOS PERSAS"), Item.Weapon("daga_persa") }, Again = new[] { Item.Coins(3, 6, "DARICOS PERSAS") } },
            ["pcamp3"] = new Table { First = new[] { Item.Coins(10, 16, "DARICOS PERSAS"), Item.Armor("pectoral_cuero") }, Again = new[] { Item.Coins(3, 6, "DARICOS PERSAS") } },
            ["pcamp4"] = new Table { First = new[] { Item.Coins(6, 12, "DARICOS PERSAS"), Item.Weapon("akinakes") }, Again = new[] { Item.Coins(3, 6, "DARICOS PERSAS") } },
            ["pcamp5"] = new Table { First = new[] { Item.Coins(8, 14, "DARICOS PERSAS"), Item.Weapon("daga_persa") }, Again = new[] { Item.Coins(3, 6, "DARICOS PERSAS") } },
            // the small bandit camps on the mountain road
            ["bcamp1"] = new Table { First = new[] { Item.Coins(5, 10), Item.Food("PAN Y VINO") }, Again = new[] { Item.Coins(2, 5) } },
            ["bcamp2"] = new Table { First = new[] { Item.Coins(6, 12), Item.Weapon("kopis") }, Again = new[] { Item.Coins(2, 5) } },
            // Lykos and his bandits
            ["bandits"] = new Table { First = new[] { Item.Coins(30, 30), Item.Armor("musleras_cuero"), Item.Armor("hombreras_cuero") } },
            // the alpha wolf's cave: its pelt, Lisias' hunting spear and his arm guards
            ["caves_under"] = new Table { First = new[] { Item.Armor("piel_lobo"), Item.Weapon("venablo"), Item.Armor("manica_lino") } },
            // the lord of the Mycenaean fort
            ["ruins_under"] = new Table { First = new[] { Item.Weapon("espada_micenica"), Item.Armor("casco_micenico"), Item.Coins(70, 70, "ORO MICENICO") } },
            // the towers
            ["tower1"] = new Table { First = new[] { Item.Weapon("arco"), Item.Coins(8, 8) } },
            ["pcampbig"] = new Table { First = new[] { Item.Coins(20, 30, "DARICOS PERSAS"), Item.Armor("pectoral_cuero") }, Again = new[] { Item.Coins(4, 8, "DARICOS PERSAS") } },
            // the Persians' great camp: its captain's chest
            ["pfort"] = new Table { First = new[] { Item.Coins(60, 60, "DARICOS PERSAS"), Item.Armor("hombreras_hierro"), Item.Weapon("lanza_persa"), Item.Jewel("EL SELLO DE ARSAMES", 40) }, Again = new[] { Item.Coins(6, 12, "DARICOS PERSAS") } },
            ["tower2"] = new Table { First = new[] { Item.Coins(15, 15), Item.Armor("botas_hierro") } },
            ["falls_cave"] = new Table { First = new[] { Item.Coins(35, 35, "MONEDAS ANTIGUAS"), Item.Jewel("UNA COPA DE PLATA", 25), Item.Weapon("kopis") }, Again = new[] { Item.Coins(2, 6) } },
            // the bandits' den in the catacombs
            // the old silver mine: what the miners left when it fell on them
            ["mine_under"] = new Table { First = new[] { Item.Coins(20, 20, "PLATA EN BRUTO"), Item.Jewel("UNA PEPITA DE PLATA", 25) }, Again = null },
            ["catacombs"] = new Table { First = new[] { Item.Coins(50, 50), Item.Jewel("UN COLLAR DE ORO", 30), Item.Weapon("kopis") } },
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
        static void ResetStatics() { Drachmas = 0; looted.Clear(); LastWeapons.Clear(); }

        static float Now => Chapter1.Day * 24f + Chapter1.Hour;

        public static void Clear() { Drachmas = 0; looted.Clear(); }

        /// <summary>The save's form: "key=hour".</summary>
        public static List<string> Saved()
        {
            var l = new List<string>();
            foreach (var kv in looted) l.Add(kv.Key + "=" + kv.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return l;
        }

        public static void Restore(IEnumerable<string> saved, int drachmas)
        {
            Drachmas = drachmas;
            looted.Clear();
            if (saved == null) return;
            foreach (var s in saved)
            {
                int i = s.LastIndexOf('=');
                if (i <= 0) continue;
                if (float.TryParse(s.Substring(i + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h)) looted[s.Substring(0, i)] = h;
            }
        }

        /// <summary>The chest opened by <paramref name="p"/>: gives what it holds now; the line to show.</summary>
        public static string Open(Ch1Thing t, Fighter p)
        {
            LastWeapons.Clear();
            if (t == null || p == null || t.Key == null || !Tables.TryGetValue(t.Where, out var table)) return "EL COFRE ESTA VACIO";
            Item[] items;
            if (!looted.TryGetValue(t.Key, out float at)) items = table.First;
            else if (table.Again != null && Now - at >= RefillHours) items = table.Again;
            else return "EL COFRE ESTA VACIO";
            looted[t.Key] = Now;
            var lines = new List<string>();
            var rng = new System.Random(t.Key.GetHashCode() ^ (int)(Now * 7f));
            int wi = 0, coins = 0;
            foreach (var it in items)
            {
                switch (it.Kind)
                {
                    case K.Coins:
                    {
                        int n = rng.Next(it.Min, it.Max + 1);
                        coins += n;
                        lines.Add(it.Name != null ? it.Name + " (" + n + " DRACMAS)" : n + " DRACMAS");
                        break;
                    }
                    case K.Jewel: coins += it.Min; lines.Add(it.Name + " (" + it.Min + " DRACMAS)"); break;
                    case K.Food:
                        p.Health.Heal(p.Health.Max * 0.2f);
                        lines.Add(it.Name + ": RECUPERAS FUERZAS");
                        break;
                    case K.Armor: lines.Add(Wear(p, it.Id, ref coins)); break;
                    case K.Weapon:
                    {
                        var ws = WeaponLibrary.ByName(it.Id);
                        if (ws == null) break;
                        var w = WeaponFactory.Create(ws);
                        Vector3 side = Vector3.Cross(Vector3.up, t.Front).normalized;
                        w.transform.position = t.Pos + t.Front * 0.75f + side * (wi++ * 0.6f - 0.3f) + Vector3.up * 0.35f;
                        w.transform.rotation = Quaternion.LookRotation(side, Vector3.up);
                        w.gameObject.SetActive(true);
                        w.Drop(Vector3.zero);
                        LastWeapons.Add(w);
                        lines.Add(ws.Name.ToUpperInvariant() + " (A TUS PIES)");
                        break;
                    }
                }
            }
            { var kit = Gladiator.Combat.Supplies.FromChest(rng); if (kit != null) lines.Add(kit); } // a potion one time in ten, a bandage one in four
            Drachmas += coins;
            string line = "ENCUENTRAS: " + string.Join("  -  ", lines) + (coins > 0 ? "   (TIENES " + Drachmas + " DRACMAS)" : "");
            Debug.Log($"[LOOT] chest {t.Key} {(items == table.First ? "first" : "filled again")}: {string.Join(", ", lines)}; drachmas now {Drachmas}");
            return line;
        }

        static float Worth(ArmorPiece a) => a == null ? 0f : a.Protect[0] + a.Protect[1] + a.Protect[2] + a.Protect[3];

        /// <summary>Put on if it guards more than what is in its place; sold for half its worth if not.</summary>
        static string Wear(Fighter p, string id, ref int coins)
        {
            var a = ArmorLibrary.ById(id);
            if (a == null) return "";
            var cur = p.Armor != null ? p.Armor[a.Slot] : null;
            if (cur != null && Worth(cur) >= Worth(a))
            {
                // not better than what is on: into the backpack if it fits (I), else sold for half
                if (Pack.Receive(Pack.KeyOf(a))) return a.Name.ToUpperInvariant() + " (A LA MOCHILA)";
                int v = Mathf.Max(3, a.Price / 4); // (a quarter, as the sellers pay)
                coins += v;
                return a.Name.ToUpperInvariant() + " (NO CABE EN LA MOCHILA: " + v + " DRACMAS)";
            }
            var ids = new List<string>();
            if (p.Armor != null) foreach (var x in p.Armor.Pieces) if (x != null && x.Slot != a.Slot) ids.Add(x.Id);
            ids.Add(a.Id);
            Dress(p, ids);
            if (Pack.Wearing != "tunica_espartana" && Pack.Wearing != "propia") Pack.WearClothes(p, Pack.Wearing);
            string off = "";
            if (cur != null)
            {
                if (Pack.Receive(Pack.KeyOf(cur))) off = ", " + cur.Name.ToUpperInvariant() + " A LA MOCHILA";
                else { int v = Mathf.Max(3, cur.Price / 4); coins += v; off = ", " + cur.Name.ToUpperInvariant() + " VENDIDA: " + v + " DRACMAS"; }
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
