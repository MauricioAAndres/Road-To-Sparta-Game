using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiator.Progression
{
    /// <summary>
    /// The player's own progress in the chapters, kept on this computer (PlayerPrefs): chapter I's facts (the quests and
    /// what happened in its world), Artemis' blessing, the last place he rested at (where he goes on from), the day and
    /// the hour, the trident he carries; and the chapters he may play (finishing chapter I opens chapter II, also when it
    /// was finished together, online). The tests write their own copy, never the player's.
    /// </summary>
    public static class ChapterSave
    {
        [Serializable]
        public class Ch1
        {
            public List<string> Facts = new List<string>();
            public bool Artemis, HasRest, Trident, Finished;
            public Vector3 Rest;
            public int Day;
            public float Hour = 8f;
            public int Saves;
            /// <summary>His drachmas, the armour he wears, the chests he has looted ("key=hour").</summary>
            public int Drachmas;
            /// <summary>The healing kit carried (HasKit false in older saves: the kit one starts with).</summary>
            public bool HasKit;
            public int Potions, Bandages, Whetstones;
            /// <summary>The backpack and the clothes on (Gladiator.Combat.Pack.Save).</summary>
            public List<string> Pack = new List<string>();
            public List<string> Armor = new List<string>();
            public List<string> Looted = new List<string>();
            /// <summary>Where he saved (Esc > GUARDAR PARTIDA, or the bed / the fire he rested at): where he goes on from.</summary>
            public bool HasPos;
            public Vector3 Pos;
        }

        static string Prefix => Gladiator.UI.ScreenCard.ScriptedTest ? "Test." + Gladiator.UI.ScreenCard.TestName + "." : "";
        static string Key1 => Prefix + "Gladiator.Ch1.v1";
        static string Key2 => Prefix + "Gladiator.Ch2.v1";

        /// <summary>Chapter II as it was left: the way over the wall, what is done, the clock, the places found.</summary>
        [Serializable]
        public class Ch2
        {
            public string Way = "cart";
            public bool Villager;
            public List<string> Facts = new List<string>();
            public List<string> Found = new List<string>();
            public int Day = 1;
            public float Hour = 22f;
            public int Saves;
            public List<string> Pack = new List<string>();
            /// <summary>His drachmas (-1 in older saves: as he came).</summary>
            public int Drachmas = -1;
            /// <summary>This game's own name (the guests keep their things of it by it).</summary>
            public string Id = "";
        }

        /// <summary>Chapter III as it was left: what is done, the clock, the column (how far along its way, how many).</summary>
        [Serializable]
        public class Ch3
        {
            /// <summary>This game's name, from save to save (the guests keep their own things of it by this).</summary>
            public string Id = "";
            public List<string> Facts = new List<string>(), Found = new List<string>(), Pack = new List<string>(), Loot = new List<string>();
            public int Day, People, Lost, Loaded, Drachmas, Saves;
            public float Hour = 6.2f, S;
            /// <summary>The column: its rations (-1: from before it had any), its wounded, its heart.</summary>
            public int Food = -1, Hurt;
            public float Heart = 50f;
            /// <summary>Hours of the second day the column was held (not counted against its head start).</summary>
            public float Held;
            public bool HasPos;
            public Vector3 Pos;
        }
        static string Key3 => Prefix + "Gladiator.Ch3.v1";
        public static bool HasChapter3 => PlayerPrefs.HasKey(Key3);
        public static Ch3 LoadChapter3()
        {
            string json = PlayerPrefs.GetString(Key3, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Ch3>(json); } catch { return null; }
        }
        public static void StoreChapter3(Ch3 c)
        {
            if (c == null) return;
            var old = LoadChapter3(); c.Saves = (old != null ? old.Saves : 0) + 1;
            PlayerPrefs.SetString(Key3, JsonUtility.ToJson(c)); PlayerPrefs.SetInt(KeyLast, 3); PlayerPrefs.Save();
        }
        public static void ClearChapter3() { PlayerPrefs.DeleteKey(Key3); PlayerPrefs.Save(); Debug.Log("[SAVE] chapter III cleared"); }

        /// <summary>What a guest had in somebody else's chapter II or III when its leader last saved (and the chests he opened).</summary>
        [Serializable] public class GuestKit { public string Id; public int Drachmas; public List<string> Pack = new List<string>(), Loot = new List<string>(); }
        [Serializable] class GuestKits { public List<GuestKit> L = new List<GuestKit>(); }
        static string KeyGuest => Prefix + "Gladiator.Ch2Guest.v1";
        static GuestKits Kits() { try { return JsonUtility.FromJson<GuestKits>(PlayerPrefs.GetString(KeyGuest, "")) ?? new GuestKits(); } catch { return new GuestKits(); } }
        public static GuestKit LoadGuest(string id) => string.IsNullOrEmpty(id) ? null : Kits().L.Find(k => k.Id == id);
        public static void StoreGuest(GuestKit k)
        {
            if (k == null || string.IsNullOrEmpty(k.Id)) return;
            var all = Kits();
            all.L.RemoveAll(o => o.Id == k.Id);
            all.L.Add(k);
            while (all.L.Count > 8) all.L.RemoveAt(0); // the last games he joined
            PlayerPrefs.SetString(KeyGuest, JsonUtility.ToJson(all));
            PlayerPrefs.Save();
        }

        public static bool HasChapter2 => PlayerPrefs.HasKey(Key2);
        public static Ch2 LoadChapter2()
        {
            string json = PlayerPrefs.GetString(Key2, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Ch2>(json); } catch { return null; }
        }
        public static void StoreChapter2(Ch2 c)
        {
            if (c == null) return;
            var old = LoadChapter2(); c.Saves = (old != null ? old.Saves : 0) + 1;
            PlayerPrefs.SetString(Key2, JsonUtility.ToJson(c));
            PlayerPrefs.SetInt(KeyLast, 2);
            PlayerPrefs.Save();
        }
        public static void ClearChapter2() { PlayerPrefs.DeleteKey(Key2); PlayerPrefs.Save(); Debug.Log("[SAVE] chapter II cleared"); }
        static string KeyOpen => Prefix + "Gladiator.Chapters.v1";

        static string KeyLast => Prefix + "Gladiator.LastChapter.v1";
        /// <summary>What CONTINUAR goes on with, alone or in a room: the chapter saved last (1, 2 or 3; 0: nothing saved).</summary>
        public static int Last
        {
            get
            {
                int l = PlayerPrefs.GetInt(KeyLast, 0);
                if (l == 1 && HasChapter1) return 1;
                if (l == 3 && HasChapter3) return 3;
                return HasChapter2 ? 2 : HasChapter1 ? 1 : 0;
            }
        }
        /// <summary>What CONTINUAR goes on with, in words ("" when nothing is saved).</summary>
        public static string LastLabel
        {
            get
            {
                if (Last == 3) { var c = LoadChapter3(); return c == null ? "" : "CAPITULO III, DIA " + (c.Day + 1) + " " + Clock(c.Hour); }
                if (Last == 2) { var c = LoadChapter2(); return c == null ? "" : "CAPITULO II, DIA " + c.Day + " " + Clock(c.Hour); }
                if (Last == 1) { var c = LoadChapter1(); return c == null ? "" : "CAPITULO I, DIA " + (c.Day + 1) + " " + Clock(c.Hour); }
                return "";
            }
        }
        static string Clock(float h) { int m = Mathf.FloorToInt(Mathf.Repeat(h, 24f) * 60f); return (m / 60).ToString("00") + ":" + (m % 60).ToString("00"); }

        /// <summary>A chapter I under way (or finished) to go on with.</summary>
        public static bool HasChapter1 => PlayerPrefs.HasKey(Key1);

        public static Ch1 LoadChapter1()
        {
            string json = PlayerPrefs.GetString(Key1, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Ch1>(json); } catch { return null; }
        }

        public static void StoreChapter1(Ch1 c)
        {
            if (c == null) return;
            c.Saves++;
            PlayerPrefs.SetString(Key1, JsonUtility.ToJson(c));
            PlayerPrefs.SetInt(KeyLast, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Chapter I from the start again (the chapters already opened stay open).</summary>
        public static void ClearChapter1()
        {
            PlayerPrefs.DeleteKey(Key1);
            PlayerPrefs.Save();
            Debug.Log("[SAVE] chapter I cleared: it starts again");
        }

        /// <summary>The last chapter this player may play (1 at first).</summary>
        public static int Opened => Mathf.Max(1, PlayerPrefs.GetInt(KeyOpen, 1));

        public static void Open(int chapter)
        {
            if (chapter <= Opened) return;
            PlayerPrefs.SetInt(KeyOpen, chapter);
            PlayerPrefs.Save();
            Debug.Log($"[SAVE] chapter {chapter} is open for this player");
        }

        /// <summary>The tests that go on from a saved game: their copy is kept when chapter I opens.</summary>
        public static bool TestKeeps => Array.IndexOf(Environment.GetCommandLineArgs(), "-ch1save2") >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "-roomcamptest") >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "-ch3nettest") >= 0;

        /// <summary>For the tests: their copy wiped.</summary>
        public static void ClearTest()
        {
            if (!Gladiator.UI.ScreenCard.ScriptedTest) return;
            PlayerPrefs.DeleteKey(Key1); PlayerPrefs.DeleteKey(Key2); PlayerPrefs.DeleteKey(Key3); PlayerPrefs.DeleteKey(KeyOpen); PlayerPrefs.DeleteKey(KeyLast); PlayerPrefs.DeleteKey(KeyGuest); PlayerPrefs.Save();
        }

        /// <summary>The menus' line for chapter II.</summary>
        public static string Chapter2Label => HasChapter2 ? "CAPITULO II: CONTINUAR" : "CAPITULO II: TEBAS";
        public static string Chapter2Note => Opened >= 2 ? "Tebas: entra de noche con Pantites y sus hoplitas, y sal antes de la tercera noche."
                                                         : "Llega a las puertas de Tebas para terminar el capitulo I y abrir el capitulo II.";
    }
}
