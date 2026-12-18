using System;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Progression
{
    /// <summary>
    /// The hero's experience and level, one for the whole game (the gladiator in the ludus, the hoplite on the road):
    /// kills, won fights, the road's deeds, the siege, the battles and the errands give experience; every level gives
    /// <see cref="PointsPerLevel"/> points to spend on strength, resistance or agility. The points spent are added on
    /// top of the training's (see <see cref="StatEffects"/>). Kept in PlayerPrefs; a new game starts again from level 1.
    /// </summary>
    public static class Experience
    {
        public const int PointsPerLevel = 3, MaxLevel = 40;
        const string Key = "Gladiator.Xp.v1";

        [Serializable]
        class Save { public int Level = 1, Xp, Unspent, Str, Agi, Res; }
        static Save s;
        static Save S { get { if (s == null) Load(); return s; } }

        public static int Level => S.Level;
        /// <summary>Experience gathered towards the next level.</summary>
        public static int Xp => S.Xp;
        /// <summary>Points earned and not yet spent.</summary>
        public static int Unspent => S.Unspent;
        /// <summary>Experience needed to go from this level to the next.</summary>
        public static int Needed => Need(S.Level);
        public static int Need(int level) => 100 + 60 * (Mathf.Max(1, level) - 1);
        public static float Fraction => S.Level >= MaxLevel ? 1f : Mathf.Clamp01(S.Xp / (float)Needed);

        /// <summary>Experience gained: (amount, why). Levels: the new level.</summary>
        public static event Action<int, string> Gained;
        public static event Action<int> LevelUp;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s = null; Gained = null; LevelUp = null; Changed = null; player = null; Fighter.AnyDied -= OnDied; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Listen() { Fighter.AnyDied -= OnDied; Fighter.AnyDied += OnDied; }

        static void Load()
        {
            s = null;
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json)) { try { s = JsonUtility.FromJson<Save>(json); } catch { s = null; } }
            if (s == null) s = new Save();
            s.Level = Mathf.Clamp(s.Level, 1, MaxLevel);
        }

        static void Store()
        {
            if (Gladiator.UI.ScreenCard.ScriptedTest) return; // the tests never touch the player's save
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(S));
            PlayerPrefs.Save();
        }

        /// <summary>The points spent on <paramref name="stat"/> with the levels.</summary>
        public static int Bonus(StatType stat) => stat == StatType.Strength ? S.Str : stat == StatType.Agility ? S.Agi : S.Res;

        /// <summary>Experience is earned only in the campaign (its missions and the foes brought down there): never in
        /// the waves or a versus, on one screen split in two or online. Chapter I for two on one screen is the campaign: player 1 earns.</summary>
        public static bool Earning
        {
            get
            {
                if (Gladiator.Arena.SplitScreen.Active && !Gladiator.Arena.SplitScreen.Campaign) return false; // (chapter I for two: player 1 earns, as alone)
                var ns = Gladiator.Net.NetSession.Instance;
                if (ns != null && ns.InGame && ns.ArenaMode < Gladiator.Net.NetSession.ModePrologue) return false; // versus, duel, waves...
                return true;
            }
        }

        /// <summary>Adds experience; every level reached gives its points. Nothing outside the campaign (<see cref="Earning"/>).</summary>
        public static void Gain(int amount, string why)
        {
            if (amount <= 0) return;
            if (!Earning) { Debug.Log($"[XP] no experience outside the campaign ({why})"); return; }
            amount = Mathf.RoundToInt(amount * Blessings.XpMul); // Apollo's favour
            var save = S;
            int levels = 0;
            save.Xp += amount;
            while (save.Level < MaxLevel && save.Xp >= Need(save.Level))
            {
                save.Xp -= Need(save.Level);
                save.Level++;
                save.Unspent += PointsPerLevel;
                levels++;
            }
            if (save.Level >= MaxLevel) save.Xp = 0;
            Store();
            Debug.Log($"[XP] +{amount} {why}: level {save.Level}, {save.Xp}/{Need(save.Level)}, points {save.Unspent}");
            Gained?.Invoke(amount, why);
            if (levels > 0) LevelUp?.Invoke(save.Level);
            Changed?.Invoke();
        }

        /// <summary>Spends points: <paramref name="str"/>, <paramref name="agi"/>, <paramref name="res"/> (all or nothing).</summary>
        public static bool Spend(int str, int agi, int res)
        {
            int n = str + agi + res;
            if (str < 0 || agi < 0 || res < 0 || n <= 0 || n > S.Unspent) return false;
            S.Str += str; S.Agi += agi; S.Res += res; S.Unspent -= n;
            Store();
            Debug.Log($"[XP] spent: FUE +{str} AGI +{agi} RES +{res} (now FUE +{S.Str} AGI +{S.Agi} RES +{S.Res}, {S.Unspent} left)");
            Changed?.Invoke();
            return true;
        }

        /// <summary>A new game: level 1, nothing gathered.</summary>
        public static void Reset()
        {
            s = new Save();
            Store();
            Changed?.Invoke();
        }

        /// <summary>The save as text: each character of the title's PERSONAJES keeps his own (CharacterSlots).</summary>
        public static string Export() => JsonUtility.ToJson(S);

        /// <summary>Another character's save becomes the one in play (empty: a new one, level 1).</summary>
        public static void Import(string json)
        {
            s = null;
            if (!string.IsNullOrEmpty(json)) { try { s = JsonUtility.FromJson<Save>(json); } catch { s = null; } }
            if (s == null) s = new Save();
            s.Level = Mathf.Clamp(s.Level, 1, MaxLevel);
            Store();
            Changed?.Invoke();
        }

        /// <summary>The level written in a save made by <see cref="Export"/> (1 if there is none).</summary>
        public static int LevelIn(string json)
        {
            if (string.IsNullOrEmpty(json)) return 1;
            try { var x = JsonUtility.FromJson<Save>(json); return x != null ? Mathf.Clamp(x.Level, 1, MaxLevel) : 1; }
            catch { return 1; }
        }

        /// <summary>For the tests: a clean start that is never saved.</summary>
        public static void ResetForTest() { s = new Save(); Changed?.Invoke(); }

        // ------------------------------------------------------------------ kills
        static Fighter player;
        /// <summary>The fighter this machine plays (the one with the player's controller).</summary>
        public static Fighter Player
        {
            get
            {
                if (player == null || !player.isActiveAndEnabled)
                {
                    var pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                    player = pc != null ? pc.GetComponent<Fighter>() : null;
                }
                return player;
            }
        }

        /// <summary>Experience for bringing down <paramref name="f"/>: the tougher the man (or beast), the more.</summary>
        public static int KillXp(Fighter f) => Mathf.Clamp(Mathf.RoundToInt(f.Health.Max / 8f), 3, 40);

        static void OnDied(Fighter f)
        {
            if (f == null || f.Spectator) return;
            var p = Player;
            if (p == null || f == p || f.LastAttacker != p || f.TeamId == p.TeamId) return;
            Gain(KillXp(f), "baja: " + f.DisplayName);
        }
    }
}
