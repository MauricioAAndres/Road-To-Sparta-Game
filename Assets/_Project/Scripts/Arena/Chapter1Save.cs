using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Progression;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Keeps the player's chapter I (see <see cref="ChapterSave"/>) when he says so: Esc > GUARDAR PARTIDA (not with
    /// enemies near), or when he sleeps or rests by a fire; and on finishing the chapter. Alone, or hosting: the world's facts, the last resting place, the clock, the trident in
    /// hand, Artemis' blessing. Joining another's game: only what is his own (the blessing, and the chapter finished
    /// together), his own world's facts kept as they were. Coming back, all of it is as it was left, the player at his
    /// last resting place.
    /// </summary>
    public class Chapter1Saver : MonoBehaviour
    {
        public static Chapter1Saver Instance { get; private set; }
        Fighter player;
        Chapter1Director dir;
        public bool Loaded { get; private set; }
        public int Writes { get; private set; }

        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        static bool Guest => Net != null && !Net.IsHost;

        public static Chapter1Saver Attach(GameObject host, Fighter p, Chapter1Director d)
        {
            var s = host.AddComponent<Chapter1Saver>();
            s.player = p; s.dir = d;
            Instance = s;
            s.Restore();
            return s;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>The chapter as it was left (alone or hosting); the blessing in any case.</summary>
        void Restore()
        {
            if (Gladiator.UI.ScreenCard.ScriptedTest && !ChapterSave.TestKeeps) ChapterSave.ClearTest();
            var c = ChapterSave.LoadChapter1();
            // the room's CAPITULO I: the leader's starts again (his save stays as it is until he saves this one)
            startsAgain = Net != null && Net.IsHost && Net.Campaign.Fresh;
            if (startsAgain) { c = null; Blessings.ForgetArtemis(); }
            Chapter1Loot.Clear();
            if (c != null && c.HasKit) Supplies.Set(c.Potions, c.Bandages, c.Whetstones); else Supplies.Reset();
            Gladiator.Combat.Pack.Restore(c != null ? c.Pack : null); // the backpack (and the clothes on)
            Gladiator.Combat.Pack.EdgesInHand(player); // (the edge of the weapons he holds, if they are the same)
            if (Guest) FollowLeader();
            if (c == null) { Debug.Log("[SAVE] chapter I: nothing saved, it starts at the camp"); return; }
            if (c.Artemis) Blessings.GrantArtemis(player);
            if (c.Armor != null && c.Armor.Count > 0) Chapter1Loot.Dress(player, c.Armor);
            if (Gladiator.Combat.Pack.Wearing != "tunica_espartana") Gladiator.Combat.Pack.WearClothes(player, Gladiator.Combat.Pack.Wearing);
            Chapter1Loot.Restore(Guest ? null : c.Looted, c.Drachmas);
            if (Guest) { Debug.Log($"[SAVE] chapter I: joined another's game: only his own is his (the blessing, {c.Drachmas} drachmas, {c.Armor?.Count ?? 0} pieces of armour)"); return; }
            var Q = Chapter1Quests.Instance;
            if (Q != null) Q.Restore(c.Facts);
            Chapter1.Day = c.Day; Chapter1.Hour = c.Hour;
            if (c.HasRest) dir.RestSpot = c.Rest;
            if (c.HasPos || c.HasRest)
            {
                Vector3 at = c.HasPos ? c.Pos : c.Rest;
                Chapter1Land.Instance?.Prepare(at);
                Chapter1Foes.Instance?.SetUnder(at);
                Chapter1Director.Put(player, at);
            }
            if (c.Trident && Q != null && Q.Has("trident_taken") && !Q.Has("trident_back"))
            {
                var w = WeaponFactory.Create(WeaponLibrary.PoseidonTrident);
                w.Relic = true;
                player.Equip(w);
            }
            Loaded = true;
            Debug.Log($"[SAVE] chapter I as it was left: {c.Facts.Count} facts, day {c.Day} {Journey.Clock(c.Hour)}, at {(c.HasPos ? c.Pos.ToString() : c.HasRest ? c.Rest.ToString() : "the camp")}, trident={c.Trident}, blessed={c.Artemis}, finished={c.Finished}, drachmas={c.Drachmas}, armour=[{string.Join(",", c.Armor ?? new List<string>())}], chests looted={c.Looted?.Count ?? 0}");
        }

        bool startsAgain;

        /// <summary>Joining a leader who goes on with his saved chapter: his world's facts, his clock, and beside him.</summary>
        void FollowLeader()
        {
            var g = Net.Campaign;
            if (!g.Resume) return;
            Chapter1Quests.Instance?.Restore(g.Facts);
            Chapter1.Day = g.Day; Chapter1.Hour = g.Hour;
            if (g.HasRest) dir.RestSpot = g.Rest;
            if (g.HasPos)
            {
                Vector3 at = g.Pos;
                Chapter1Land.Instance?.Prepare(at);
                Chapter1Foes.Instance?.SetUnder(at);
                // beside him in the open; indoors or underground, right where he is
                Vector3 by = at + Quaternion.Euler(0f, 120f * Net.SlotOf(Net.LocalId), 0f) * Vector3.forward * 1.2f;
                float here = Chapter1Land.HeightAt(at.x, at.z), there = Chapter1Land.HeightAt(by.x, by.z);
                if (Mathf.Abs(at.y - here) < 0.6f && Mathf.Abs(there - here) < 0.8f && !Physics.CheckCapsule(new Vector3(by.x, there + 0.6f, by.z), new Vector3(by.x, there + 1.6f, by.z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    at = new Vector3(by.x, there + 0.15f, by.z);
                Chapter1Director.Put(player, at);
            }
            Debug.Log($"[SAVE] chapter I: on with the leader's saved game: {g.Facts.Count} facts, day {g.Day} {Journey.Clock(g.Hour)}, at {player.transform.position}");
        }

        /// <summary>Esc > GUARDAR PARTIDA: saved right where he stands (null), or why not.</summary>
        public string SaveHere()
        {
            if (player == null || !player.IsAlive || player.KnockedOut || (dir != null && dir.Down)) return "AHORA NO SE PUEDE GUARDAR";
            var foes = Chapter1Foes.Instance;
            if (foes != null && foes.Threat(player.transform.position)) return "NO PUEDES GUARDAR CON ENEMIGOS CERCA";
            if (player.Mounted != null) return "BAJA DEL CABALLO PARA GUARDAR";
            if (!player.IsGrounded) return "AHORA NO SE PUEDE GUARDAR";
            Save(false, player.transform.position + Vector3.up * 0.2f);
            Debug.Log($"[SAVE] saved by the player at {player.transform.position}");
            return null;
        }

        bool HoldsTrident => player != null && ((player.CurrentWeapon != null && player.CurrentWeapon.Stats == WeaponLibrary.PoseidonTrident) || (player.OffWeapon != null && player.OffWeapon.Stats == WeaponLibrary.PoseidonTrident));

        /// <summary>Writes the player's chapter I now.</summary>
        public void Save(bool finished = false, Vector3? at = null)
        {
            if (player == null) return;
            var c = (startsAgain ? null : ChapterSave.LoadChapter1()) ?? new ChapterSave.Ch1();
            startsAgain = false;
            c.Artemis = c.Artemis || Blessings.Artemis;
            c.Finished = c.Finished || finished;
            c.Drachmas = Chapter1Loot.Drachmas;
            c.HasKit = true; c.Potions = Supplies.Potions; c.Bandages = Supplies.Bandages; c.Whetstones = Supplies.Whetstones;
            c.Armor = Chapter1Loot.Worn(player);
            c.Pack = Gladiator.Combat.Pack.Save(player);
            if (!Guest)
            {
                var Q = Chapter1Quests.Instance;
                if (Q != null) c.Facts = new List<string>(Q.AllFacts);
                c.Day = Chapter1.Day; c.Hour = Chapter1.Hour;
                if (dir != null) { c.HasRest = dir.RestSpot != Chapter1.StartPos; c.Rest = dir.RestSpot; }
                c.HasPos = at.HasValue || c.HasRest; c.Pos = at ?? dir?.RestSpot ?? c.Rest;
                c.Trident = HoldsTrident;
                c.Looted = Chapter1Loot.Saved();
            }
            ChapterSave.StoreChapter1(c);
            Writes++;
        }

        /// <summary>The gates of Thebes reached (alone or together): chapter I finished, chapter II open for him.</summary>
        public void Finish()
        {
            Save(true);
            ChapterSave.Open(2);
            Debug.Log("[SAVE] chapter I finished: chapter II open");
        }
    }
}
