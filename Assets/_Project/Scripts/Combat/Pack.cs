using System.Collections.Generic;
using Gladiator.Character;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// The player's backpack (the I panel): up to 2 spare weapons, armour pieces and 2 changes of clothes, 15 kg at most
    /// (only what is needed); what is worn does not count. Each thing is a key: "w:" weapon, "s:" shield, "a:" armour,
    /// "c:" clothes. The quest objects are not carried here: each chapter says which it has (<see cref="QuestSource"/>).
    /// Equipping and taking off go through here, and the game does not stop while it is done.
    /// </summary>
    public static class Pack
    {
        public const float MaxKg = 15f;
        public const int MaxWeapons = 2, MaxClothes = 2;

        public enum Kind { Weapon, Shield, Armor, Clothes }

        public static readonly List<string> Items = new List<string>();
        /// <summary>The clothes on (a key of <see cref="Cloths"/>).</summary>
        public static string Wearing = "propia";
        /// <summary>The chapter's quest objects: name and a line about them.</summary>
        public static System.Func<List<KeyValuePair<string, string>>> QuestSource;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Items.Clear(); Wearing = "propia"; QuestSource = null; }

        /// <summary>A chapter from its beginning: an empty pack.</summary>
        public static void Reset() { Items.Clear(); Edges.Clear(); }

        // ------------------------------------------------------------------ the edge of the weapons packed
        /// <summary>The edge of each weapon in the pack, by its key (one for each copy; a copy with none is new).</summary>
        public static readonly Dictionary<string, List<float>> Edges = new Dictionary<string, List<float>>();
        static readonly Dictionary<string, float> heldEdges = new Dictionary<string, float>();
        /// <summary>A weapon of his goes into the pack: its edge with it.</summary>
        public static void KeepEdge(string key, float edge)
        {
            if (key == null || edge >= 0.999f) return;
            if (!Edges.TryGetValue(key, out var l)) Edges[key] = l = new List<float>();
            l.Add(edge);
        }
        /// <summary>A weapon comes out of the pack (or is sold): its edge (1 if it was new).</summary>
        public static float TakeEdge(string key)
        {
            if (key == null || !Edges.TryGetValue(key, out var l) || l.Count == 0) return 1f;
            float e = l[l.Count - 1]; l.RemoveAt(l.Count - 1);
            if (l.Count == 0) Edges.Remove(key);
            return e;
        }
        static Weapon Made(WeaponStats ws, string key) { var w = WeaponFactory.Create(ws); w.Edge = TakeEdge(key); return w; }
        /// <summary>After a load: the edge the weapons in his hands had, if he holds the same ones.</summary>
        public static void EdgesInHand(Fighter p)
        {
            if (p == null) return;
            if (p.CurrentWeapon != null && heldEdges.TryGetValue("main", out float a) && KeyOf(p.CurrentWeapon.Stats) == heldKey("main")) p.CurrentWeapon.Edge = a;
            var s = Second(p);
            if (s != null && heldEdges.TryGetValue("second", out float b) && KeyOf(s.Stats) == heldKey("second")) s.Edge = b;
        }
        static readonly Dictionary<string, string> heldKeys = new Dictionary<string, string>();
        static string heldKey(string slot) => heldKeys.TryGetValue(slot, out var k) ? k : null;

        // ------------------------------------------------------------------ the clothes
        public class Cloth { public string Id, Name, Desc; public float Kg; }

        public static readonly Cloth[] Cloths =
        {
            new Cloth { Id = "tunica_espartana", Name = "Tunica espartana", Kg = 0.8f, Desc = "La tunica roja de los hoplitas de Esparta. Todos saben quien la lleva." },
            new Cloth { Id = "ropa_mercenario", Name = "Ropa de mercenario", Kg = 1f, Desc = "Capa gris y tunica remendada. Nadie mira dos veces a un mercenario." },
            new Cloth { Id = "ropa_aldeano", Name = "Ropa de aldeano", Kg = 1f, Desc = "Tunica de lana sin tenir y un manto de labrador. En Tebas nadie mira a un campesino." },
            new Cloth { Id = "propia", Name = "Tu ropa", Kg = 0.8f, Desc = "La ropa con la que saliste." },
        };

        public static Cloth ClothById(string id) { foreach (var c in Cloths) if (c.Id == id) return c; return null; }

        /// <summary>The look with these clothes on (the rest of the body as it is).</summary>
        public static CharacterAppearance Dressed(string cloth, CharacterAppearance own)
        {
            CharacterAppearance a;
            if (cloth == "tunica_espartana") a = Gladiator.Arena.ArenaBootstrap.SpartanBody(own, null);
            else if (cloth == "ropa_mercenario") a = Gladiator.Arena.Thebes.DisguiseAs(own, false);
            else if (cloth == "ropa_aldeano") a = Gladiator.Arena.Thebes.DisguiseAs(own, true);
            else return own;
            a.Helmet = own.Helmet;
            return a;
        }

        // ------------------------------------------------------------------ what each thing is
        public static Kind KindOf(string key)
        {
            if (key.StartsWith("w:")) return Kind.Weapon;
            if (key.StartsWith("s:")) return Kind.Shield;
            if (key.StartsWith("a:")) return Kind.Armor;
            return Kind.Clothes;
        }

        static string Id(string key) => key.Length > 2 ? key.Substring(2) : "";

        public static WeaponStats WeaponOf(string key) => KindOf(key) == Kind.Weapon ? WeaponLibrary.ByName(Id(key)) : null;
        public static ShieldStats ShieldOf(string key) => KindOf(key) == Kind.Shield ? ShieldLibrary.ById(Id(key)) : null;
        public static ArmorPiece ArmorOf(string key) => KindOf(key) == Kind.Armor ? ArmorLibrary.ById(Id(key)) : null;
        public static Cloth ClothOf(string key) => KindOf(key) == Kind.Clothes ? ClothById(Id(key)) : null;

        public static string KeyOf(WeaponStats s) => s == null ? null : "w:" + (string.IsNullOrEmpty(s.Id) ? s.Name : s.Id);
        public static string KeyOf(ShieldStats s) => s == null ? null : "s:" + s.Id;
        public static string KeyOf(ArmorPiece p) => p == null ? null : "a:" + p.Id;
        public static string KeyOfCloth(string id) => "c:" + id;

        public static string NameOf(string key)
        {
            switch (KindOf(key))
            {
                case Kind.Weapon: return WeaponOf(key)?.Name ?? Id(key);
                case Kind.Shield: return ShieldOf(key)?.Name ?? Id(key);
                case Kind.Armor: return ArmorOf(key)?.Name ?? Id(key);
                default: return ClothOf(key)?.Name ?? Id(key);
            }
        }

        public static string DescOf(string key)
        {
            switch (KindOf(key))
            {
                case Kind.Weapon: return WeaponOf(key)?.Description ?? "";
                case Kind.Shield: return ShieldOf(key)?.Description ?? "";
                case Kind.Armor: return ArmorOf(key)?.Description ?? "";
                default: return ClothOf(key)?.Desc ?? "";
            }
        }

        public static int PriceOf(string key)
        {
            switch (KindOf(key))
            {
                case Kind.Weapon: return WeaponOf(key)?.Price ?? 0;
                case Kind.Shield: return ShieldOf(key)?.Price ?? 0;
                case Kind.Armor: return ArmorOf(key)?.Price ?? 0;
                default: return 0;
            }
        }

        /// <summary>A weapon's weight to carry (the stats have none: by its kind).</summary>
        public static float WeaponKg(WeaponStats s)
        {
            if (s == null) return 0f;
            switch (s.Shape)
            {
                case WeaponShape.Dagger: return 0.5f;
                case WeaponShape.Sword: return 1.2f;
                case WeaponShape.Axe: return 1.6f;
                case WeaponShape.Club: case WeaponShape.Mace: return 2f;
                case WeaponShape.Spear: return 2.2f;
                case WeaponShape.Trident: return 2.6f;
                case WeaponShape.Bow: return 1f;
                case WeaponShape.Greatsword: return 3f;
                case WeaponShape.GreatAxe: return 3.5f;
                case WeaponShape.Maul: return 5f;
                default: return 0f;
            }
        }

        public static float ShieldKg(ShieldStats s)
        {
            if (s == null) return 0f;
            switch (s.Id)
            {
                case "clipeus": case "aspis": case "aspis_esparta": return 7f;
                case "scutum": return 8f;
                case "escudo_pesado": return 9f;
                case "escudo_beocio": return 6.5f;
                case "spara": return 5f;
                case "pelta": case "taka": case "escudo_mimbre": return 3f;
                default: return 4f;
            }
        }

        public static float KgOf(string key)
        {
            switch (KindOf(key))
            {
                case Kind.Weapon: return WeaponKg(WeaponOf(key));
                case Kind.Shield: return ShieldKg(ShieldOf(key));
                case Kind.Armor: return ArmorOf(key)?.Weight ?? 0f;
                default: return ClothOf(key)?.Kg ?? 0f;
            }
        }

        public static float Load { get { float k = 0f; foreach (var i in Items) k += KgOf(i); return k; } }

        public static int Count(Kind k) { int n = 0; foreach (var i in Items) if (KindOf(i) == k) n++; return n; }

        /// <summary>Why <paramref name="key"/> cannot go into the pack (giving back <paramref name="leaving"/>), or null.</summary>
        public static string CannotTake(string key, string leaving = null)
        {
            if (string.IsNullOrEmpty(key)) return "NO HAY NADA";
            var k = KindOf(key);
            float kg = Load + KgOf(key) - (leaving != null ? KgOf(leaving) : 0f);
            if (kg > MaxKg + 0.001f) return "NO CABE: LA MOCHILA PESARIA " + kg.ToString("0.#") + " KG (MAXIMO " + MaxKg.ToString("0") + ")";
            int same = Count(k) - (leaving != null && KindOf(leaving) == k ? 1 : 0);
            if ((k == Kind.Weapon || k == Kind.Shield) && Count(Kind.Weapon) + Count(Kind.Shield) - (leaving != null && (KindOf(leaving) == Kind.Weapon || KindOf(leaving) == Kind.Shield) ? 1 : 0) >= MaxWeapons)
                return "EN LA MOCHILA CABEN " + MaxWeapons + " ARMAS (O ESCUDOS) COMO MUCHO";
            if (k == Kind.Clothes && same >= MaxClothes) return "EN LA MOCHILA CABEN " + MaxClothes + " MUDAS DE ROPA COMO MUCHO";
            return null;
        }

        /// <summary>Into the pack if it fits: true when it went in.</summary>
        public static bool Receive(string key)
        {
            if (CannotTake(key) != null) return false;
            Items.Add(key);
            Debug.Log($"[PACK] in: {key}; {Load:0.0} kg");
            return true;
        }

        // ------------------------------------------------------------------ what is worn
        /// <summary>One line of EQUIPADO: what goes there and what is in it (null: nothing).</summary>
        public class Slot { public string Label; public string Key; public int Index; }

        public const int SlotMain = 0, SlotSecond = 1, SlotShield = 2, SlotClothes = 11;
        static readonly ArmorSlot[] ArmorOrder = { ArmorSlot.Helmet, ArmorSlot.Shoulders, ArmorSlot.Chest, ArmorSlot.Arms, ArmorSlot.Gloves, ArmorSlot.Legs, ArmorSlot.Ankles, ArmorSlot.Boots };
        static readonly string[] ArmorLabels = { "CASCO", "HOMBRERAS", "PECHERA", "BRAZOS", "GUANTES", "MUSLERA", "GREBAS", "BOTAS / SANDALIAS" };

        public static string ArmorLabel(ArmorSlot s) { int i = System.Array.IndexOf(ArmorOrder, s); return i >= 0 ? ArmorLabels[i] : ArmorLibrary.SlotName(s); }
        public static IEnumerable<ArmorSlot> ArmorSlots => ArmorOrder;

        public static Weapon Second(Fighter p)
        {
            var sw = p.GetComponent<WeaponSwap>();
            if (sw != null && sw.Spare != null) return sw.Spare;
            return p.OffWeapon;
        }

        public static List<Slot> Worn(Fighter p)
        {
            var l = new List<Slot>();
            l.Add(new Slot { Label = "ARMA PRINCIPAL", Key = p.CurrentWeapon != null ? KeyOf(p.CurrentWeapon.Stats) : null, Index = SlotMain });
            var s2 = Second(p);
            l.Add(new Slot { Label = "ARMA SECUNDARIA", Key = s2 != null ? KeyOf(s2.Stats) : null, Index = SlotSecond });
            l.Add(new Slot { Label = "ESCUDO", Key = p.EquippedShield != null ? KeyOf(p.EquippedShield.Stats) : null, Index = SlotShield });
            for (int i = 0; i < ArmorOrder.Length; i++)
            {
                var piece = p.Armor != null ? p.Armor[ArmorOrder[i]] : null;
                l.Add(new Slot { Label = ArmorLabels[i], Key = KeyOf(piece), Index = 3 + i });
            }
            l.Add(new Slot { Label = "ROPA", Key = KeyOfCloth(Wearing), Index = SlotClothes });
            return l;
        }

        /// <summary>Is this thing on him now?</summary>
        public static bool IsWorn(Fighter p, string key)
        {
            foreach (var s in Worn(p)) if (s.Key == key) return true;
            return false;
        }

        /// <summary>What is worn where <paramref name="key"/> would go (to compare and to swap).</summary>
        public static string WornFor(Fighter p, string key)
        {
            switch (KindOf(key))
            {
                case Kind.Weapon: return p.CurrentWeapon != null ? KeyOf(p.CurrentWeapon.Stats) : null;
                case Kind.Shield: return p.EquippedShield != null ? KeyOf(p.EquippedShield.Stats) : null;
                case Kind.Armor: { var a = ArmorOf(key); return a != null && p.Armor != null ? KeyOf(p.Armor[a.Slot]) : null; }
                default: return KeyOfCloth(Wearing);
            }
        }

        // ------------------------------------------------------------------ doing
        /// <summary>From the pack onto him (what was there goes into the pack): the line to show.</summary>
        public static string Equip(Fighter p, string key)
        {
            int at = Items.IndexOf(key);
            if (p == null || at < 0) return null;
            if (!p.IsAlive || p.KnockedOut) return "AHORA NO";
            var k = KindOf(key);
            string old = null;
            if (k == Kind.Weapon)
            {
                var ws = WeaponOf(key); if (ws == null) return null;
                if (p.CurrentWeapon == null)
                {
                    Items.RemoveAt(at);
                    p.Equip(Made(ws, key));
                }
                else if (Second(p) == null && p.EquippedShield == null)
                {
                    Items.RemoveAt(at);
                    WeaponSwap.Give(p, Made(ws, key));
                }
                else
                {
                    old = KeyOf(p.CurrentWeapon.Stats);
                    string why = CannotTake(old, key); if (why != null) return why;
                    Items.RemoveAt(at);
                    float oldEdge = p.CurrentWeapon.Edge;
                    p.ForgetWeapon(p.CurrentWeapon);
                    p.Equip(Made(ws, key));
                    Items.Add(old); KeepEdge(old, oldEdge);
                }
            }
            else if (k == Kind.Shield)
            {
                var ss = ShieldOf(key); if (ss == null) return null;
                if (p.EquippedShield != null)
                {
                    old = KeyOf(p.EquippedShield.Stats);
                    string why = CannotTake(old, key); if (why != null) return why;
                }
                Items.RemoveAt(at);
                if (p.EquippedShield != null) p.EquippedShield.Remove();
                if (ss.OwnFace) Shield.Attach(p, ss, ss.Face, ss.Size);
                else if (ss.Id == "clipeus") Shield.Attach(p, ss, new Color(0.6f, 0.08f, 0.06f), Gladiator.Arena.Prologue.AspisSize);
                else Shield.Attach(p, ss, new Color(0.55f, 0.4f, 0.25f));
                if (old != null) Items.Add(old);
            }
            else if (k == Kind.Armor)
            {
                var a = ArmorOf(key); if (a == null) return null;
                var cur = p.Armor != null ? p.Armor[a.Slot] : null;
                if (cur != null) { old = KeyOf(cur); string why = CannotTake(old, key); if (why != null) return why; }
                Items.RemoveAt(at);
                var ids = new List<string>();
                if (p.Armor != null) foreach (var x in p.Armor.Pieces) if (x != null && x.Slot != a.Slot) ids.Add(x.Id);
                ids.Add(a.Id);
                Gladiator.Arena.Chapter1Loot.Dress(p, ids);
                if (old != null) Items.Add(old);
            }
            else
            {
                var c = ClothOf(key); if (c == null) return null;
                old = KeyOfCloth(Wearing);
                string why = CannotTake(old, key); if (why != null) return why;
                Items.RemoveAt(at);
                WearClothes(p, c.Id);
                Items.Add(old);
            }
            Debug.Log($"[PACK] on: {key}{(old != null ? " (off: " + old + ")" : "")}; pack {Load:0.0} kg");
            return "TE PONES: " + NameOf(key).ToUpperInvariant() + (old != null ? "   (" + NameOf(old).ToUpperInvariant() + " A LA MOCHILA)" : "");
        }

        /// <summary>The body rebuilt with other clothes (the armour stays on).</summary>
        public static void WearClothes(Fighter p, string cloth)
        {
            Wearing = cloth;
            var rig = p.GetComponentInChildren<HumanoidRig>();
            if (rig == null) return;
            var ids = new List<string>();
            if (p.Armor != null) foreach (var x in p.Armor.Pieces) if (x != null) ids.Add(x.Id);
            Gladiator.Arena.CharacterFactory.RebuildBody(p, Dressed(cloth, rig.Appearance), ArmorSet.FromIds(ids));
        }

        /// <summary>Off him and into the pack: the line to show.</summary>
        public static string TakeOff(Fighter p, Slot s)
        {
            if (p == null || s == null || s.Key == null) return null;
            if (s.Index == SlotClothes) return "SIEMPRE LLEVAS ALGO PUESTO: PONTE OTRA ROPA DE LA MOCHILA";
            if (!p.IsAlive || p.KnockedOut) return "AHORA NO";
            string why = CannotTake(s.Key); if (why != null) return why;
            var held = s.Index == SlotMain ? p.CurrentWeapon : s.Index == SlotSecond ? Second(p) : null;
            if (held != null) KeepEdge(s.Key, held.Edge);
            Remove(p, s);
            Items.Add(s.Key);
            Debug.Log($"[PACK] off: {s.Key}; pack {Load:0.0} kg");
            return NameOf(s.Key).ToUpperInvariant() + " A LA MOCHILA";
        }

        /// <summary>Off him and onto the ground (a weapon can be picked up again): the line to show.</summary>
        public static string DropWorn(Fighter p, Slot s)
        {
            if (p == null || s == null || s.Key == null) return null;
            if (s.Index == SlotClothes) return "NO VAS A IR DESNUDO";
            if (s.Index == SlotMain && p.CurrentWeapon != null) { p.DropWeapon(p.transform.forward * 1.5f); return "SUELTAS " + NameOf(s.Key).ToUpperInvariant(); }
            float edge = s.Index == SlotSecond && Second(p) != null ? Second(p).Edge : 1f;
            Remove(p, s);
            if (KindOf(s.Key) == Kind.Weapon) PutDown(p, WeaponOf(s.Key), edge);
            return "DEJAS " + NameOf(s.Key).ToUpperInvariant() + " EN EL SUELO";
        }

        /// <summary>Out of the pack onto the ground: the line to show.</summary>
        public static string DropPacked(Fighter p, string key)
        {
            if (!Items.Remove(key)) return null;
            float edge = TakeEdge(key);
            if (KindOf(key) == Kind.Weapon) PutDown(p, WeaponOf(key), edge);
            Debug.Log($"[PACK] dropped: {key}; pack {Load:0.0} kg");
            return "DEJAS " + NameOf(key).ToUpperInvariant() + " EN EL SUELO";
        }

        static void Remove(Fighter p, Slot s)
        {
            if (s.Index == SlotMain) { if (p.CurrentWeapon != null) p.ForgetWeapon(p.CurrentWeapon); }
            else if (s.Index == SlotSecond)
            {
                var sw = p.GetComponent<WeaponSwap>();
                if (sw != null && sw.Spare != null) sw.Clear();
                else if (p.OffWeapon != null) p.ForgetWeapon(p.OffWeapon);
            }
            else if (s.Index == SlotShield) { if (p.EquippedShield != null) p.EquippedShield.Remove(); }
            else
            {
                var a = ArmorOf(s.Key);
                if (a == null) return;
                var ids = new List<string>();
                if (p.Armor != null) foreach (var x in p.Armor.Pieces) if (x != null && x.Slot != a.Slot) ids.Add(x.Id);
                Gladiator.Arena.Chapter1Loot.Dress(p, ids);
            }
        }

        /// <summary>A weapon on the ground in front of him (anybody can pick it up).</summary>
        static void PutDown(Fighter p, WeaponStats ws, float edge = 1f)
        {
            if (p == null || ws == null) return;
            var w = WeaponFactory.Create(ws);
            w.Edge = edge;
            Vector3 fw = p.transform.forward; fw.y = 0f;
            w.transform.position = p.transform.position + fw.normalized * 0.9f + Vector3.up * 0.4f;
            w.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, fw.normalized), Vector3.up);
            w.gameObject.SetActive(true);
            w.Drop(Vector3.zero);
        }

        // ------------------------------------------------------------------ the saves
        public static List<string> Save()
        {
            var l = new List<string>(Items);
            l.Add("wear:" + Wearing);
            foreach (var kv in Edges) foreach (var e in kv.Value) l.Add("edge:" + kv.Key + "=" + e.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
            return l;
        }

        /// <summary>The save, with the edge of the weapons in his hands.</summary>
        public static List<string> Save(Fighter p)
        {
            var l = Save();
            if (p == null) return l;
            if (p.CurrentWeapon != null && WeaponWear.Wears(p.CurrentWeapon)) l.Add("held:main=" + KeyOf(p.CurrentWeapon.Stats) + "=" + p.CurrentWeapon.Edge.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
            var s = Second(p);
            if (s != null && WeaponWear.Wears(s)) l.Add("held:second=" + KeyOf(s.Stats) + "=" + s.Edge.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
            return l;
        }

        /// <summary>The ludus's Roman arms, in a campaign saved before the campaign had its own: what each one is now.</summary>
        static readonly Dictionary<string, string> Greek = new Dictionary<string, string>
        {
            { "w:lanza", "w:dory" }, { "w:gladius", "w:xiphos_esparta" }, { "w:hispaniensis", "w:majaira" }, { "w:spatha", "w:xiphos_tebano" },
            { "w:pugio", "w:encheiridion" }, { "w:hacha", "w:hacha_guerra_1m" }, { "w:maza", "w:maza_bronce" }, { "w:hacha_guerra", "w:hacha_guerra_2m" },
            { "w:mandoble", "w:rhomfaia" }, { "w:mazo", "w:martillo_guerra" }, { "w:tridente", "w:tridente_pesca" }, { "w:arco", "w:arco_comun" },
            { "s:clipeus", "s:aspis_esparta" }, { "s:parma", "s:pelta" }, { "s:scutum", "s:spara" },
        };
        /// <summary>A key as it is now (an old save's Roman arm: its Greek one).</summary>
        public static string Now(string key)
        {
            if (key == null) return null;
            return Greek.TryGetValue(key, out var g) ? g : key;
        }

        public static void Restore(List<string> saved)
        {
            Items.Clear(); Edges.Clear(); heldEdges.Clear(); heldKeys.Clear();
            if (saved == null) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var raw in saved)
            {
                string s = raw;
                if (s.StartsWith("edge:")) { int q = s.LastIndexOf('='); if (q > 5) s = "edge:" + Now(s.Substring(5, q - 5)) + s.Substring(q); }
                else if (s.StartsWith("held:")) { var ps = s.Substring(5).Split('='); if (ps.Length == 3) s = "held:" + ps[0] + "=" + Now(ps[1]) + "=" + ps[2]; }
                else s = Now(s);
                if (s.StartsWith("wear:")) { Wearing = s.Substring(5); continue; }
                if (s.StartsWith("edge:")) { int eq = s.LastIndexOf('='); if (eq > 5 && float.TryParse(s.Substring(eq + 1), System.Globalization.NumberStyles.Float, inv, out float e)) KeepEdge(s.Substring(5, eq - 5), e); continue; }
                if (s.StartsWith("held:")) { var parts = s.Substring(5).Split('='); if (parts.Length == 3 && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, inv, out float e)) { heldKeys[parts[0]] = parts[1]; heldEdges[parts[0]] = e; } continue; }
                if (KgOf(s) > 0f || KindOf(s) == Kind.Clothes) Items.Add(s);
            }
        }
    }
}
