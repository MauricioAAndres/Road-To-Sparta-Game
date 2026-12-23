using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.Net;
using Gladiator.PS2Style;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter III together. THE LEADER'S GAME keeps the clock, the column, Pantites and his men, the Persians, wolves and
    /// bandits (NetArena's rivals: the others see copies), what happens by itself on the road, and the save. EACH PLAYER
    /// talks, chooses, carries and picks up in his own game; what comes of it goes to all: a thing done is a fact ("C3F"),
    /// what it is worth to the column goes to the leader ("C3N"), who tells the column's state four times a second ("C3S").
    /// What the leader's game makes happen in all of them ("C3ACT"): night, the camps, a neighbour who sits down...
    /// Who falls lies there until a companion raises him or the fight is won; if all fall, the fight begins again.
    /// </summary>
    public partial class Chapter3Main
    {
        static NetSession Net { get { var n = NetSession.Instance; return n != null && n.InGame ? n : null; } }
        /// <summary>Alone, or the leader.</summary>
        public static bool Leads { get { var n = Net; return n == null || n.IsHost; } }
        static int Companions { get { var n = Net; return n != null ? Mathf.Max(0, n.Players.Count - 1) : 0; } }
        NetSession hooked; bool welcomed, chasing; float hiT, stateT, partyT, barsT; int bars = -1;
        /// <summary>A fight of the story: whoever falls in it waits for a companion, or for its end.</summary>
        public bool Scripted { get; private set; }
        static string F(float v) => NetSession.F(v);
        static float PF(string s) => NetSession.PF(s);

        void NetBegin()
        {
            hooked = Net; if (hooked == null) return;
            hooked.GameMessage += OnNet; if (NetAvatars.Instance != null) NetAvatars.Instance.LocalExtra = Mine;
            if (Leads) { Share(Group); Share(Archers); }
        }
        void NetEnd() { if (hooked != null) hooked.GameMessage -= OnNet; hooked = null; }

        // ------------------------------------------------------------------ the others
        static IEnumerable<RemoteFighter> Others3() { var av = Net != null ? NetAvatars.Instance : null; if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null && r.Present) yield return r; }
        /// <summary>What each one tells of himself: what he is busy with, what he carries, whether he lies beaten.</summary>
        string Mine() => (doing ?? "") + "~" + (carrying ? "sack" : hera != null ? "hera" : goatHeld ? "goat" : "") + "~" + (D.Down ? "1" : "0");
        static string Tells(RemoteFighter r, int k) { var a = (r.Extra ?? "").Split('~'); return k < a.Length ? a[k] : ""; }
        static bool IsDown(RemoteFighter r) => Tells(r, 2) == "1";
        static int Loads(string what) { int n = 0; foreach (var r in Others3()) if (Tells(r, 1) == what) n++; return n; }
        /// <summary>Everybody who is on his feet (also this player).</summary>
        public List<Fighter> Standing { get { var l = new List<Fighter>(); if (!D.Down) l.Add(player); foreach (var r in Others3()) if (!IsDown(r)) l.Add(r.Fighter); return l; } }
        /// <summary>How far the nearest of the party is.</summary>
        public float NearestOf(Vector3 at) { float d = (player.transform.position - at).magnitude; foreach (var r in Others3()) d = Mathf.Min(d, (r.Fighter.transform.position - at).magnitude); return d; }
        bool AllDown { get { if (!D.Down) return false; foreach (var r in Others3()) if (!IsDown(r)) return false; return true; } }
        public bool OthersBusy { get { foreach (var r in Others3()) if (Tells(r, 0) != "") return true; return false; } }
        /// <summary>Before night falls on everybody: whoever is talking may finish.</summary>
        IEnumerator Await() { if (OthersBusy) hud?.ShowMessage("ESPERANDO A TU COMPAÑERO...", 3f); for (float t = 0f; t < 20f && OthersBusy; t += Time.deltaTime) yield return null; }

        // ------------------------------------------------------------------ fighters of the leader's, shown in all the games
        void Share(IEnumerable<Fighter> l) { if (Net != null && Leads) NetArena.Instance?.AddBots(new List<Fighter>(l) as IEnumerable<Fighter>); }
        void Share(Fighter f) { if (f != null) Share(new[] { f }); }
        void Unshare(List<Fighter> l) { if (Net != null && Leads) NetArena.Instance?.RemoveBots(new List<Fighter>(l)); }
        /// <summary>Gone from every game, now or in a while.</summary>
        void Bury(Fighter f, float secs) { if (f == null) return; if (Net == null) { Destroy(f.gameObject, secs); return; } StartCoroutine(Go()); IEnumerator Go() { if (secs > 0f) yield return new WaitForSeconds(secs); if (f == null) yield break; Unshare(new List<Fighter> { f }); Destroy(f.gameObject); } }
        public void ShareUnit(List<Fighter> l, bool on) { if (on) Share(l); else Unshare(l); }

        // ------------------------------------------------------------------ words for everybody
        int wide; // (something of the story, told by the leader's game: heard from any distance)
        bool alone; // (said in every game by itself)
        IEnumerator Wide(IEnumerator b) { wide++; yield return b; wide--; }
        void SayOut(string who, string line, float secs)
        {
            if (Net == null || alone) return; Vector3 p = player.transform.position;
            Net.Send("C3SAY", F(secs) + "|" + (wide > 0 ? 1 : 0) + "|" + F(p.x) + "|" + F(p.z) + "|" + who + "|" + line);
        }
        /// <summary>A line on the screen of each.</summary>
        public void Tell(string line, float secs) { hud?.ShowMessage(line, secs); Net?.Send("C3TELL", F(secs) + "|" + line); }
        /// <summary>To one of them alone.</summary>
        public void Warn(Fighter who, string line, float secs)
        {
            if (who == player || who == null) { hud?.ShowMessage(line, secs); return; }
            var r = who.GetComponent<RemoteFighter>(); if (r != null) Act("warn", r.PlayerId.ToString(), F(secs), line);
        }
        /// <summary>To each as much.</summary>
        public void Pay(int coins, int xp, string why) { Paid(coins, xp, why); Act("pay", coins.ToString(), xp.ToString(), why); }
        static void Paid(int coins, int xp, string why) { Chapter1Loot.Drachmas += coins; if (xp > 0) Experience.Gain(xp, why); }
        void Act(string what, params string[] a) => Net?.Send("C3ACT", a.Length == 0 ? what : what + "|" + string.Join("|", a));
        /// <summary>Where all of them get up again from now on.</summary>
        void RestAt(Vector3 at) { D.Rest(at); if (Leads) Act("rest", F(at.x), F(at.z)); }
        static readonly Color Gold = new Color(1f, 0.8f, 0.25f);

        // ------------------------------------------------------------------ the column's numbers
        /// <summary>What a player's doings are worth to the column: the leader's game keeps the count.</summary>
        void Worth3(int people, int food, float cheer, int hurt, int sacks) { if (!Leads) Net.Send("C3N", people + "|" + food + "|" + F(cheer) + "|" + hurt + "|" + sacks); }
        void Grow(int n) { People += n; Worth3(n, 0, 0f, 0, 0); }
        void Stock(int n) { Food += n; Worth3(0, n, 0f, 0, 0); }

        // ------------------------------------------------------------------ one thing, one player
        string doing; bool claiming;
        static string KeyOf(string want) { int i = want.IndexOf("  ("); return i > 0 ? want.Substring(0, i) : want; }
        static readonly string[] Shared = { "BEBER", "REZAR", "SENTARSE JUNTO", "SENTARSE EN", "LEVANTARSE", "ABRIR EL COFRE", "SOLTAR LAS PIEDRAS", "CARGAR UN SACO", "DEJAR ", "COGER A NIEVE" };
        RemoteFighter Rival(string key) { foreach (var r in Others3()) if (Tells(r, 0) == key && Flat(r.Fighter.transform.position - player.transform.position) < 9f) return r; return null; }
        /// <summary>E: at once if it can be done by several; else only if no companion is at it.</summary>
        void Do(string want, System.Action act)
        {
            if (Net == null || System.Array.Exists(Shared, s => want.StartsWith(s))) { act(); return; }
            if (Rival(KeyOf(want)) != null) { hud?.ShowMessage("TU COMPAÑERO SE ESTA OCUPANDO DE ESO", 2.5f); return; }
            StartCoroutine(Doing(KeyOf(want)));
        }
        IEnumerator Doing(string key)
        {
            doing = key; claiming = true; yield return new WaitForSeconds(0.25f); claiming = false; // (time for the other games to hear of it)
            var r = Rival(key); string w = null; System.Action a = null; if (!Busy && !D.Down) What(ref w, ref a);
            if (r != null && r.PlayerId < Net.LocalId || w == null || KeyOf(w) != key) { doing = null; if (r != null) hud?.ShowMessage("TU COMPAÑERO SE TE HA ADELANTADO", 2.5f); yield break; }
            a(); float free = 0f; while (free < 0.3f) { free = Busy ? 0f : free + Time.deltaTime; yield return null; }
            doing = null;
        }
        /// <summary>What E does here, done as if it were pressed (the tests).</summary>
        public string Use() { string w = null; System.Action a = null; if (Busy || D.Down) return null; What(ref w, ref a); if (a != null) Do(w, a); return w; }
        void LeaderOnly(string line) => hud?.ShowMessage(line, 3.5f);

        // ------------------------------------------------------------------ near what matters
        bool FoeNear(float r)
        {
            Vector3 p = player.transform.position; var l = Leads ? Hostile : NetArena.Instance != null ? NetArena.Instance.Rivals : new List<Fighter>();
            foreach (var f in l) if (f != null && f.IsAlive && !f.KnockedOut && Flat(f.transform.position - p) < r) return true; return false;
        }
        /// <summary>A fight here (one of a companion's, far away, does not stop him from talking).</summary>
        bool NearFight => Fighting && (Net == null || Scripted || FoeNear(90f));
        bool Chased => Net == null ? Cavalry != null && Cavalry.Chasing : (Leads ? Cavalry != null && Cavalry.Chasing : chasing) && FoeNear(90f);

        // ------------------------------------------------------------------ every frame
        readonly Dictionary<int, (string what, Transform t)> burdens = new Dictionary<int, (string, Transform)>(); readonly HashSet<int> held = new HashSet<int>();
        void NetStep(float dt)
        {
            var n = Net; if (n == null) return;
            if (n.IsHost) { if ((stateT -= dt) <= 0f) { stateT = 0.25f; SendState(); } }
            else if (!welcomed && (hiT -= dt) <= 0f) { hiT = 1f; n.Send("C3HI", ""); }
            KeepDown();
            if ((partyT -= dt) > 0f) return; partyT = 0.2f; Faces(); var land = Chapter3Land.Instance.Others; bool heraAway = false;
            foreach (var r in Others3())
            {
                if (!land.Contains(r.transform)) { land.RemoveAll(t => t == null); land.Add(r.transform); } // (solid ground under them too)
                string has = Tells(r, 1); if (has == "hera") heraAway = true;
                burdens.TryGetValue(r.PlayerId, out var b); if (b.what == has && (b.t != null || has == "" || has == "goat")) continue;
                if (b.t != null) Destroy(b.t.gameObject); Transform t1 = has == "sack" ? SackMade(r.transform) : has == "hera" ? HeraMade(r.transform) : null; if (has == "hera") OnBack(t1); burdens[r.PlayerId] = (has, t1);
            }
            if (heraProp != null && heraProp.gameObject.activeSelf == heraAway) heraProp.gameObject.SetActive(!heraAway);
            if (Leads || (barsT -= 0.2f) > 0f) return; barsT = 0.6f;
            var foes = new List<Fighter>(); if ((Fighting || chasing) && NetArena.Instance != null) foreach (var f in NetArena.Instance.Rivals) if (f.IsAlive && f.gameObject.activeSelf && Flat(f.transform.position - player.transform.position) < (Scripted ? 90f : 60f)) foes.Add(f);
            if (foes.Count != bars) { bars = foes.Count; hud?.ResetEnemies(foes); }
        }
        /// <summary>The faces of his men taken while they stand (theirs are painted by the body: not one asleep by the fire).</summary>
        readonly List<string> faces = new List<string> { "Pantites", "Maron", "Glauco", "Alfeo", "Damon", "Fanocles" };
        void Faces()
        {
            if (faces.Count == 0 || Time.timeSinceLevelLoad < 4f) return; string who = faces[0]; faces.RemoveAt(0); faces.Add(who);
            var f = NetArena.Instance != null ? NetArena.Instance.Named(who) : null; if (f == null || !f.gameObject.activeInHierarchy || f.InActivity || f.KnockedOut || f.Mounted != null) return;
            Portraits.Get(f.DisplayName.ToUpperInvariant()); Portraits.Get(who.ToUpperInvariant()); faces.Remove(who);
        }
        void SendState3() { if (Net != null) SendState(); }
        void SendState()
        {
            int fl = (Fighting ? 1 : 0) | (Scripted ? 2 : 0) | (readying ? 4 : 0) | (Fast ? 8 : 0) | (Cavalry != null && Cavalry.Chasing ? 16 : 0);
            Net.Send("C3S", string.Join("|", Chapter3.Day, F(Chapter3.Hour), People, Lost, loaded, Food, F(heart), Hurt, F(Column.S), F(Column.Speed), F(heldH), Wave, Volunteers, fl));
        }
        void HearState(string[] a)
        {
            if (a.Length < 14) return; int I(int k) => int.TryParse(a[k], out int v) ? v : 0;
            Chapter3.Day = I(0); Chapter3.Hour = PF(a[1]); People = I(2); Lost = I(3); loaded = I(4); Food = I(5); heart = PF(a[6]); Hurt = I(7); Column.Follow(PF(a[8]), PF(a[9])); heldH = PF(a[10]); Wave = I(11); Volunteers = I(12);
            int fl = I(13); Fighting = (fl & 1) != 0; Scripted = (fl & 2) != 0; readying = (fl & 4) != 0; Fast = (fl & 8) != 0; chasing = (fl & 16) != 0;
        }
        void GuestStep(float dt)
        {
            if (Straggler != null) { Straggler.Move(Vector3.zero); if (!Straggler.InActivity) Straggler.TryActivity(Fighter.ActSitGround); }
            if (Has("rear_won") && !AtCamp) WayStep(dt); else Held = false; // (what is to be seen on the road, by how far the column is)
        }

        // ------------------------------------------------------------------ the beaten
        float raiseT; bool raising; public int Raised { get; private set; }
        /// <summary>The copies of the fallen lie here until their player is up again.</summary>
        void KeepDown()
        {
            foreach (var r in Others3())
            {
                var f = r.Fighter; if (!f.IsAlive) continue; bool lies = IsDown(r);
                if (lies) { if (f.KnockedOut) { if (held.Add(r.PlayerId)) f.StayDown(1e5f); } else if (!f.Ragdolled) { if (f.Mounted != null) f.Dismount(); f.KnockDown(-f.transform.forward, 1e5f); held.Add(r.PlayerId); } }
                else if (held.Remove(r.PlayerId)) f.WakeUp(0.6f);
            }
        }
        /// <summary>Beside a fallen companion: E held raises him. True: that is what E does now.</summary>
        bool Raise(float dt)
        {
            RemoteFighter near = null; if (Net != null && !D.Down && player.Mounted == null) foreach (var r in Others3()) if (IsDown(r) && (r.Fighter.transform.position - player.transform.position).magnitude < 2.6f) { near = r; break; }
            if (near == null) { raiseT = 0f; raising = false; return false; }
            if (GameInput.InteractHeld && !GameInput.Paused) raiseT += dt; else raiseT = 0f; raising = true; string who = near.Fighter.DisplayName.ToUpperInvariant();
            Prompt(raiseT > 0f ? "LEVANTANDO A " + who + "...  " + Mathf.FloorToInt(raiseT / ThebesAlarm.ReviveSeconds * 100f) + "%" : "MANTEN " + (GameInput.UsingGamepad ? "(A)" : "E") + " PARA LEVANTAR A " + who);
            if (raiseT >= ThebesAlarm.ReviveSeconds) { raiseT = 0f; Raised++; Act("raise", near.PlayerId.ToString()); hud?.ShowMessage("¡HAS LEVANTADO A " + who + "!", 2.5f); }
            return true;
        }
        public void DebugRaise(int id) => Act("raise", id.ToString());

        /// <summary>Whoever is far from where the story goes on appears there.</summary>
        void Muster(Vector3 at) { if (Net == null || !Leads) return; Come(at); Act("muster", F(at.x), F(at.z)); }
        void Come(Vector3 at)
        {
            if (Flat(player.transform.position - at) < 65f) return; if (player.Mounted != null) player.Dismount(); Beside(at); Tell2("LLEGAS CORRIENDO");
            void Tell2(string s) => hud?.ShowMessage(s, 2f);
        }
        void Beside(Vector3 at)
        {
            int k = Net != null ? Net.SlotOf(Net.LocalId) : 0; Vector3 p = at + new Vector3((k % 2 == 0 ? -1f : 1f) * (1f + k / 2), 0f, k % 2 * 0.8f); p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.2f;
            Chapter3Director.Put(player, p); if (Leads) GroupBeside(); Camera.main?.GetComponent<ArenaCamera>()?.SnapToTarget();
        }

        // ------------------------------------------------------------------ the leader's night and day
        PlayerController darkPc;
        IEnumerator Darken() { InScene = true; doing = null; ChoiceMenu.Instance?.Close(); if (player.InActivity) player.StopActivity(); var pc = Freeze(); if (pc != null) darkPc = pc; yield return Fade(1f, 0.8f); }
        IEnumerator Lighten(float heal)
        {
            if (D.Down) D.GetUp(); if (heal > 0f) player.Health.Heal(player.Health.Max * heal); yield return Fade(0f, 1f);
            if (darkPc != null) darkPc.enabled = true; darkPc = null; InScene = false;
        }
        Coroutine dusk;
        void DuskOn(IEnumerator e) { if (dusk != null) StopCoroutine(dusk); dusk = StartCoroutine(e); }

        /// <summary>Plataea burns, in a guest's game.</summary>
        void GuestEvacuate(string way)
        {
            if (carrying) { carrying = false; if (onBack != null) Destroy(onBack.gameObject); }
            for (int i = 0; i < 3; i++) if (Families[i] != null) Destroy(Families[i].gameObject); if (Elder != null) Destroy(Elder.gameObject); LifeEnd();
            Column.SetWay(way); Column.S = 66f; Column.Gather(FamiliesTold, Has("elder"), way != "shepherds"); Joined(); Column.Place(); Burn(); if (player.Mounted != null) player.Dismount();
            Vector3 at = Column.At(18f, out var dir); Beside(at); player.SetFacing(-dir); player.transform.rotation = Quaternion.LookRotation(-dir); D.Rest(at);
        }

        // ------------------------------------------------------------------ the messages
        void OnNet(int from, string type, string payload)
        {
            if (!type.StartsWith("C3")) return; var a = payload.Split('|');
            switch (type)
            {
                case "C3S": if (!Leads) HearState(a); break;
                case "C3HI": if (Leads) Net.Send("C3ALL", string.Join("|", facts)); break;
                case "C3ALL": if (Leads || welcomed) break; welcomed = true; foreach (var f in a) if (f != "" && facts.Add(f)) Heard(f); break;
                case "C3F": if (facts.Add(payload)) { Debug.Log($"[CH3] fact: {payload} (from {from})"); Heard(payload); } break;
                case "C3N":
                    if (!Leads || a.Length < 5) break; int.TryParse(a[0], out int dp); int.TryParse(a[1], out int df); int.TryParse(a[3], out int dh); int.TryParse(a[4], out int ds);
                    People += dp; Food = Mathf.Max(0, Food + df); if (PF(a[2]) != 0f) Cheer(PF(a[2]), "player " + from); Hurt = Mathf.Max(0, Hurt + dh); loaded += ds; stateT = 0f; break;
                case "C3SAY":
                {
                    var b = payload.Split(new[] { '|' }, 6); if (b.Length < 6 || talking) break;
                    if (b[1] != "1" && Flat(new Vector3(PF(b[2]), 0f, PF(b[3])) - player.transform.position) > 30f) break;
                    hud?.Dialogue?.Say(b[4], b[5], PF(b[0]) + 0.6f); Heardlines++; break;
                }
                case "C3TELL": { int i = payload.IndexOf('|'); if (i > 0) hud?.ShowMessage(payload.Substring(i + 1), PF(payload.Substring(0, i))); break; }
                case "C3BAN": if (a.Length > 3) { hud?.ShowBanner(a[2], a[3], a[1] == "1" ? Red : Gold); D.BannerFor(PF(a[0])); Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f); } break;
                case "C3SAVE": if (!Leads) ChapterSave.StoreGuest(new ChapterSave.GuestKit { Id = Chapter3.Id, Drachmas = Chapter1Loot.Drachmas, Pack = Pack.Save(), Loot = Chapter1Loot.Saved() }); break;
                case "C3ACT": Told(from, a); break;
            }
        }
        /// <summary>Lines heard from the other games (tests).</summary>
        public int Heardlines { get; private set; }

        void Told(int from, string[] a)
        {
            string S(int k) => k < a.Length ? a[k] : ""; Vector3 At(int k) => new Vector3(PF(S(k)), Chapter3Land.HeightAt(PF(S(k)), PF(S(k + 1))), PF(S(k + 1)));
            switch (a[0])
            {
                case "warn": if (S(1) == Net.LocalId.ToString()) hud?.ShowMessage(S(3), PF(S(2))); return;
                case "pay": int.TryParse(S(1), out int c); int.TryParse(S(2), out int x); Paid(c, x, S(3)); return;
                case "raise": if (S(1) == Net.LocalId.ToString() && D.Down) { D.GetUp(); hud?.ShowMessage("TU COMPAÑERO TE HA LEVANTADO", 2.5f); } return;
                case "fetch": if (Straggler != null) FetchDone(); return;
                case "pull": StartCoroutine(LogMove()); return;
                case "roll": StartCoroutine(Roll(false)); return;
                case "save": if (Leads) Quietly(); return;
                case "pace": if (Leads) Fast = S(1) == "1"; return;
                case "stand": if (Leads && Has("meadow") && !Has("stand_won") && !readying && Column.S >= Column.HeadsS + 40f) StartCoroutine(Wide(Stand())); return;
            }
            if (Leads) return; // (the rest is the leader's to say)
            switch (a[0])
            {
                case "rest": D.Rest(At(1)); break;
                case "muster": Come(At(1)); break;
                case "heal": player.Health.Heal(player.Health.Max * PF(S(1))); break;
                case "up": if (D.Down) D.Respawn(); break;
                case "won": if (D.Down) D.GetUp(); break;
                case "dark": DuskOn(Darken()); break;
                case "light": DuskOn(Lighten(PF(S(1)))); break;
                case "evac": GuestEvacuate(S(1)); break;
                case "drop": { var f = Column.People.Find(q => q != null && q.DisplayName == S(1)); if (f != null) { Column.People.Remove(f); Straggler = f; } break; }
                case "lost": if (Straggler != null) { Destroy(Straggler.gameObject); Straggler = null; } break;
                case "camp": StartCoroutine(Camp(S(1).Split(';'))); break;
                case "gone": foreach (var name in S(1).Split(';')) { var f = Column.People.Find(q => q != null && q.DisplayName == name); if (f != null) { Column.People.Remove(f); Destroy(f.gameObject); } } break;
                case "endcamp": Column.Sit(false, CampFire); Column.S = PF(S(1)); EndCamp(); break;
                case "end":
                    Finished = true; ChapterSave.Open(4); ScreenCard.Still("ch_end", "FIN DEL CAPITULO III", S(1) + " DE LOS " + S(2) + " DE PLATEA HAN CRUZADO EL CITERON. EL CAMINO SIGUE... PRONTO", ""); break;
            }
        }

        /// <summary>A companion has done it (or the leader's game says so): what changes to be seen here.</summary>
        void Heard(string f)
        {
            if (f.StartsWith("fam") && f.Length == 4) { int k = f[3] - '0'; if (!Has("evac")) Column.Gather(FamiliesTold, Has("elder"), true); if (k >= 0 && k < 3 && Families[k] != null) Destroy(Families[k].gameObject, 6f); return; }
            if (f.StartsWith("see_")) { Experience.Gain(15, "historias del Citeron"); if (SightsSeen == sights.Count) Experience.Gain(150, "las historias del Citeron"); return; }
            if (f.StartsWith("tmp_tend_")) { Column.Lying.RemoveWhere(q => q == null || q.DisplayName == f.Substring(9)); return; }
            if (f.StartsWith("tmp_for")) { foreach (var s in Spots) if (s.Prop != null && !s.On()) { Destroy(s.Prop.gameObject); s.Prop = null; } return; }
            if (f.StartsWith("tmp_fed")) { Ate(f == "tmp_fed_full" ? 1f : f == "tmp_fed_half" ? 0.4f : 0f); return; }
            if (f.StartsWith("cairn")) { int k = f[5] - '0'; if (cairn[k] != null) Flame(k); if (k == 1 && Leads) StartCoroutine(Wide(CloudWolves())); return; }
            switch (f)
            {
                case "elder": if (!Has("evac")) Column.Gather(FamiliesTold, true, true); if (Elder != null) Destroy(Elder.gameObject, 4f); break;
                case "wheat": if (sackPile != null) Destroy(sackPile.gameObject); break;
                case "hera_in": if (heraProp != null) { Destroy(heraProp.gameObject); heraProp = null; } break;
                case "hys_in": HysiansGo(); break;
                case "thes_in": foreach (var q in thesAll) if (q != null) Destroy(q.gameObject); thesAll.Clear(); Thespians(true); break;
                case "den_won": Column.Join("Iolao, hijo del carbonero", 4874, false); break;
                case "prep_logs": Logs(); break;
                case "prep_stones": Stones(); break;
                case "prep_posts": Posts(); break;
                case "signal": Beacon(); break;
                case "horses_loose": Stampede(Loc("horsecamp", 0f, -24f)); break;
            }
        }
    }
}
