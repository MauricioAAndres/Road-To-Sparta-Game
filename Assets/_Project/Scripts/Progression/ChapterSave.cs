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

        static string Prefix => Gladiator.UI.ScreenCard.ScriptedTest ? "Test." : "";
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
            PlayerPrefs.Save();
        }
        public static void ClearChapter2() { PlayerPrefs.DeleteKey(Key2); PlayerPrefs.Save(); Debug.Log("[SAVE] chapter II cleared"); }
        static string KeyOpen => Prefix + "Gladiator.Chapters.v1";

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

        /// <summary>For the tests: their copy wiped.</summary>
        public static void ClearTest()
        {
            if (!Gladiator.UI.ScreenCard.ScriptedTest) return;
            PlayerPrefs.DeleteKey(Key1); PlayerPrefs.DeleteKey(Key2); PlayerPrefs.DeleteKey(KeyOpen); PlayerPrefs.Save();
        }

        /// <summary>The menus' line for chapter II.</summary>
        public static string Chapter2Label => HasChapter2 ? "CAPITULO II: CONTINUAR" : "CAPITULO II: TEBAS";
        public static string Chapter2Note => Opened >= 2 ? "Tebas: entra de noche con Pantites y sus hoplitas, y sal antes de la tercera noche."
                                                         : "Llega a las puertas de Tebas para terminar el capitulo I y abrir el capitulo II.";
    }
}
