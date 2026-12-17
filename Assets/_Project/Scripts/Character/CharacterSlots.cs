using UnityEngine;

namespace Gladiator.Character
{
    /// <summary>
    /// Up to four characters made in the creator (title > PERSONAJES), each kept in PlayerPrefs. The one made or
    /// changed last is the active one: it is also stored as the single saved look the rest of the game reads
    /// (CharacterAppearance.LoadSaved), so the chapters are played with him.
    /// A hoplite saved before the slots existed becomes the first slot.
    /// </summary>
    public static class CharacterSlots
    {
        public const int Count = 4;
        /// <summary>"-slottest": the slots of the test, apart from the player's own (nothing of his is touched).</summary>
        public static readonly bool Testing = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-slottest") >= 0;
        static string Key => Testing ? "Gladiator.SlotTest.v1." : "Gladiator.Slot.v1.";
        static string ActiveKey => Testing ? "Gladiator.SlotTest.Active" : "Gladiator.Slot.Active";

        /// <summary>The test's slots, emptied.</summary>
        public static void ClearTestSlots()
        {
            if (!Testing) return;
            for (int i = 0; i < Count; i++) { PlayerPrefs.DeleteKey(Key + i); PlayerPrefs.DeleteKey(XpKey + i); }
            PlayerPrefs.DeleteKey(ActiveKey);
            PlayerPrefs.Save();
        }

        /// <summary>The slot being made or changed in the creator now (-1: none).</summary>
        public static int Editing = -1;

        static bool migrated;
        static void Migrate()
        {
            if (migrated) return;
            migrated = true;
            if (Testing) return;
            for (int i = 0; i < Count; i++) if (PlayerPrefs.HasKey(Key + i)) return;
            if (!CharacterAppearance.HasSaved) return;
            PlayerPrefs.SetString(Key + 0, JsonUtility.ToJson(CharacterAppearance.LoadSaved()));
            PlayerPrefs.SetInt(ActiveKey, 0);
            PlayerPrefs.Save();
            Debug.Log("[SLOTS] the saved hoplite is now character 1");
        }

        public static bool Has(int i) { Migrate(); return i >= 0 && i < Count && PlayerPrefs.HasKey(Key + i); }

        /// <summary>The look kept in slot <paramref name="i"/>, or null if it is empty.</summary>
        public static CharacterAppearance Load(int i)
        {
            if (!Has(i)) return null;
            try
            {
                var a = JsonUtility.FromJson<CharacterAppearance>(PlayerPrefs.GetString(Key + i));
                if (a == null) return null;
                a.MigrateClothes();
                return a;
            }
            catch (System.Exception) { return null; }
        }

        /// <summary>The slot's name in the menu: the character's name, or PERSONAJE N while it is empty.</summary>
        public static string Label(int i)
        {
            var a = Load(i);
            if (a == null) return "PERSONAJE " + (i + 1);
            string name = !string.IsNullOrWhiteSpace(a.Name) ? a.Name.Trim().ToUpperInvariant() : "PERSONAJE " + (i + 1);
            return name + "   NV " + LevelOf(i);
        }

        // ------------------------------------------------------------------ each one's experience
        static string XpKey => Testing ? "Gladiator.SlotTest.Xp." : "Gladiator.Slot.Xp.";

        /// <summary>The level of the character in slot <paramref name="i"/> (the one played: the level in play).</summary>
        public static int LevelOf(int i)
        {
            if (i == Active && Has(i)) return Gladiator.Progression.Experience.Level;
            return Gladiator.Progression.Experience.LevelIn(PlayerPrefs.GetString(XpKey + i, ""));
        }

        /// <summary>Another character becomes the one played: the experience of the one before is put away with him,
        /// and the new one's is taken out (a new character starts at level 1).</summary>
        static void SwapExperience(int from, int to)
        {
            if (from == to || !Has(from)) return; // (no character before: what was gathered goes to the new one)
            PlayerPrefs.SetString(XpKey + from, Gladiator.Progression.Experience.Export());
            Gladiator.Progression.Experience.Import(PlayerPrefs.GetString(XpKey + to, ""));
            PlayerPrefs.DeleteKey(XpKey + to); // in play now: the live save is his
            Debug.Log($"[SLOTS] experience: character {from + 1} put away, character {to + 1} at level {Gladiator.Progression.Experience.Level}");
        }

        /// <summary>The character played now (the last one made or changed).</summary>
        public static int Active
        {
            get { Migrate(); return Mathf.Clamp(PlayerPrefs.GetInt(ActiveKey, 0), 0, Count - 1); }
        }

        /// <summary>Keeps <paramref name="a"/> in slot <paramref name="i"/> and makes him the one played.</summary>
        public static void Store(int i, CharacterAppearance a)
        {
            if (i < 0 || i >= Count || a == null) return;
            Migrate();
            SwapExperience(Active, i);
            PlayerPrefs.SetString(Key + i, JsonUtility.ToJson(a));
            PlayerPrefs.SetInt(ActiveKey, i);
            if (Testing) PlayerPrefs.Save(); else a.Save(); // the single saved look (and PlayerPrefs.Save)
            Debug.Log($"[SLOTS] character {i + 1} stored: {a.Name}");
        }
    }
}
