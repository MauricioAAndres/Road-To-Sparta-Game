using System.Collections;
using System.Collections.Generic;
using System.IO;
using Gladiator.Arena;
using Gladiator.Combat;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// "-ch3nettest host|join plataea|road|heads": chapter III with two games. plataea: a new one from the room; each
    /// warns his family, sacks, one man for one of them only, night by the leader's word, the rearguard (blows, fallen,
    /// raised, lost, won), saved, and gone on with. road: the lookout found by the guest, the camp, the night, the
    /// Thespians. heads: what was prepared, the riders, the stones let go by the guest, the end.
    /// </summary>
    public class Chapter3CoopTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(args, "-ch3nettest");
            if (i < 0 || i + 2 >= args.Length || FindAnyObjectByType<Chapter3CoopTest>() != null) return;
            var go = new GameObject("Chapter3CoopTest"); DontDestroyOnLoad(go); var t = go.AddComponent<Chapter3CoopTest>(); t.host = args[i + 1] == "host"; t.watch = args[i + 1] == "watch"; t.part = args[i + 2];
        }

        bool host, watch, over; string part; int fails, errors;
        static void Log(string s) => Debug.Log("[CH3NET] " + s);
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        void Update() { if (!over && Time.unscaledTime > 330f) { over = true; Log("DONE FAIL timeout"); Application.Quit(1); } }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += Time.unscaledDeltaTime) yield return null; }
        IEnumerator Must(System.Func<bool> c, float max, string what) { yield return Until(c, max); Check(c(), what); }
        static Fighter Me { get { var b = FindAnyObjectByType<ArenaBootstrap>(); return b != null ? b.Player : null; } }
        static Chapter3Director D => Chapter3Director.Instance;
        static Chapter3Main M => Chapter3Main.Instance;
        static Chapter3Column C => M.Column;
        RemoteFighter Other => NetAvatars.Instance != null ? NetAvatars.Instance.Remote(host ? 2 : 1) : null;
        static List<Fighter> Copies { get { var l = new List<Fighter>(); foreach (var r in FindObjectsByType<RemoteFighter>()) if (r.PlayerId >= NetArena.BotIdBase) l.Add(r.Fighter); return l; } }
        static int Shown(string name) => Copies.FindAll(f => f.DisplayName.StartsWith(name) && f.gameObject.activeInHierarchy).Count;
        static void Fall() => Me.Health.TakeDamage(Me.Health.Max * 5f);
        static void Slay(List<Fighter> l) { foreach (var f in new List<Fighter>(l)) if (f != null && f.IsAlive) f.Health.TakeDamage(99999f); }
        static void Put(Vector3 at, Vector3 look)
        {
            at.y = Chapter3Land.HeightAt(at.x, at.z) + 0.2f; Chapter3Director.Put(Me, at); Vector3 d = look - at; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) { Me.SetFacing(d); Me.transform.rotation = Quaternion.LookRotation(d); }
        }
        IEnumerator Press(string expect) { yield return Wait(0.6f); string w = M.Use(); Check(w != null && w.Contains(expect), $"E: '{w}' (expected {expect})"); yield return Wait(0.35f); }
        IEnumerator Fast() { yield return null; Time.timeScale = 4f; yield return Until(() => !M.Busy, 40f); Time.timeScale = 1f; Check(!M.Busy, "the talk over"); }
        IEnumerator Pick(string label) { Time.timeScale = 4f; yield return Until(() => ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen, 30f); Time.timeScale = 1f; Check(ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen && ChoiceMenu.Instance.ChooseLabel(label), "chose " + label); }
        IEnumerator Shot(string name)
        {
            FindAnyObjectByType<ArenaCamera>()?.SnapToTarget(); yield return Wait(0.35f); yield return new WaitForEndOfFrame(); var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_c3n_" + name + (host ? "_host" : "_join") + ".png"), tex.EncodeToPNG()); Destroy(tex);
        }

        // both games go from one step to the next together
        int otherStep, step; string told = ""; NetSession ns;
        void OnGame(int from, string type, string payload) { if (type == "TSTEP") { var a = payload.Split('#'); int.TryParse(a[0], out otherStep); told = a.Length > 1 ? a[1] : ""; } }
        /// <summary>Both here; <paramref name="tell"/>: a number of this game, which must be the same in the other.</summary>
        IEnumerator Together(string what, string tell = "")
        {
            step++; for (float t = 0f; t < 60f && otherStep < step; t += 0.2f) { ns.Send("TSTEP", step + "#" + tell); yield return Wait(0.2f); }
            for (int k = 0; k < 2; k++) { ns.Send("TSTEP", step + "#" + tell); yield return null; }
            Check(otherStep >= step, "---- step " + step + ": " + what); if (tell != "" && otherStep == step) Check(told == tell, $"the same in both games: {tell} / {told}");
        }
        static string Numbers => $"{M.People} people, {M.Food} rations, {M.Hurt} hurt, {M.Loaded} sacks, heart {M.Heart:0}";

        IEnumerator Start()
        {
            Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception) errors++; };
            yield return Wait(2f); yield return Run(); over = true; Check(errors == 0, errors + " exceptions");
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails); yield return Wait(1f); Application.Quit(fails == 0 ? 0 : 1);
        }

        IEnumerator Run()
        {
            ns = NetSession.Ensure(); ns.GameMessage += OnGame; Chapter3Main.HoldEnd = false;
            if (host)
            {
                ChapterSave.ClearTest(); if (part != "plataea") ChapterSave.StoreChapter3(Before()); Check(ns.Host(), "room made");
            }
            else { yield return Wait(3f); ns.Join("127.0.0.1"); }
            if (watch) { yield return Watch(); yield break; }
            if (host && part == "heads") yield return Must(() => ns.Players.Count == 3, 60f, "three players");
            yield return Until(() => LobbyYard.Here && Other != null && Other.Present, 60f);
            if (host)
            {
                ns.SetRoom(r => r.Mode = RoomSettings.Campaign); ns.SetRoom(r => r.Chapter = part == "plataea" ? RoomSettings.ChapterThree : RoomSettings.Continue);
                Check(ns.StartBlocker() == null, "the table: " + ns.Room.ChapterLabel + " " + ns.StartBlocker()); if (part != "plataea") Check(ChapterSave.Last == 3, "CONTINUAR: " + ChapterSave.LastLabel);
                ns.SetReady(true);
            }
            else { yield return Until(() => ns.CountingDown, 60f); ns.SetReady(true); }
            yield return Load(); if (M == null) yield break;
            if (part == "plataea") yield return Plataea(); else if (part == "road") yield return Road(); else if (part == "woods") yield return Woods(); else if (part == "cloud") yield return Cloud(); else if (part == "life") yield return Life3(); else yield return Heads();
            yield return Wait(host ? 3f : 1f);
        }
        IEnumerator Load()
        {
            yield return Until(() => D != null && M != null && Me != null && Other != null && Other.Present, 90f); Check(D != null && M != null && Me != null && Other != null, "in chapter III, both"); if (M == null) yield break;
            yield return Wait(3f); foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false; StartCoroutine(KeepUp());
        }
        bool keepUp = true; IEnumerator KeepUp() { while (true) { if (keepUp && Me != null && Me.IsAlive && D != null && !D.Down) Me.Health.Heal(200f); yield return null; } }

        ChapterSave.Ch3 Before()
        {
            var sv = new ChapterSave.Ch3 { Id = "nettest", Hour = 20.6f, People = 30, Food = 40, Heart = 50f, Drachmas = 40, S = 71f, HasPos = true, Pos = Chapter3Land.At(196f, 353f) };
            sv.Facts.AddRange(new[] { "set_out", "taught", "river", "plataea_met", "fam0", "fam1", "fam2", "elder", "wheat", "evac", "rear_won" });
            if (part == "life") sv.Facts.RemoveAll(f => f != "set_out" && f != "taught" && f != "river" && f != "plataea_met"); if (part == "life") { sv.People = 8; sv.Food = 0; sv.S = 0f; sv.Hour = 8f; sv.Pos = Chapter3Land.At(200f, 330f); }
            if (part == "woods") { sv.Facts.AddRange(new[] { "way_woods", "ambush", "den_known" }); } if (part == "cloud") { sv.Facts.AddRange(new[] { "way_shepherds", "ambush", "camped" }); sv.Day = 1; sv.Hour = 8f; }
            if (part == "heads" || part == "riders") { sv.Day = 1; sv.Hour = 9f; sv.Facts.AddRange(new[] { "ambush", "warned", "post_met", "post_quiet", "camped", "thes_met", "thes_in", "meadow", "camp_talk" }); }
            return sv;
        }

        // ------------------------------------------------------------------ Plataea
        IEnumerator Plataea()
        {
            float apart = Vector3.Distance(Me.transform.position, Other.transform.position); Check(apart < 7f, $"beside the other: {apart:0.0} m");
            int own = M.Group.FindAll(f => f != null).Count; Check(host ? own == 4 : own == 0 && Shown("Pantites") == 1 && Copies.FindAll(f => !f.Harmless || true).Count >= 4, $"Pantites and his men: {own} of mine, {Copies.Count} copies, one Pantites {Shown("Pantites")}");
            Check(host == (M.Cavalry != null), "the cavalry is the leader's");
            yield return Shot("01_salida"); Time.timeScale = 4f; yield return Until(() => M.Has("set_out") && !M.Busy, 40f); Time.timeScale = 1f; yield return Together("the opening, in each game");

            // the patrol sees the guest, the leader far from it
            Vector3 where = Vector3.zero; void Pos(int f, string t, string p) { if (t == "TPOS") { var a = p.Split('|'); where = new Vector3(NetSession.PF(a[0]), 0f, NetSession.PF(a[1])); } }
            ns.GameMessage += Pos; if (host) { yield return Wait(0.5f); var u = M.Cavalry.Units.Find(q => q.Id == "plain"); Vector3 at = Chapter3Cavalry.Along(u.Path, u.Cum, u.S + u.Dir * 40f, out _); for (int k = 0; k < 4; k++) { ns.Send("TPOS", NetSession.F(at.x) + "|" + NetSession.F(at.z)); yield return Wait(0.1f); } }
            else { yield return Until(() => where != Vector3.zero, 10f); Put(where, where + Vector3.forward); Log("on the riders' road, " + where); }
            if (host) yield return Must(() => M.Cavalry.Chasing, 25f, "the riders have seen the guest");
            else
            {
                yield return Must(() => Copies.Exists(f => f.Mounted != null && f.gameObject.activeInHierarchy && Vector3.Distance(f.transform.position, Me.transform.position) < 40f), 25f, "riders near me, on their horses"); var one = Copies.Find(f => f.Mounted != null && f.gameObject.activeInHierarchy);
                if (one != null) { Me.SetFacing(one.transform.position - Me.transform.position); Me.transform.rotation = Quaternion.LookRotation(new Vector3(one.transform.position.x - Me.transform.position.x, 0f, one.transform.position.z - Me.transform.position.z)); } yield return Shot("02_jinetes");
            }
            yield return Together("the riders after him"); int coins = Chapter1Loot.Drachmas; yield return Together("purse");
            if (host) { yield return Wait(1f); Slay(M.Cavalry.Units.Find(q => q.Id == "plain").Foes); } yield return Must(() => Chapter1Loot.Drachmas == coins + 6, 8f, $"each his six drachmas: {coins} -> {Chapter1Loot.Drachmas}"); ns.GameMessage -= Pos;
            if (host) foreach (var u in M.Cavalry.Units) if (!u.Gone) { M.Cavalry.Rouse(u); Slay(u.Foes); } yield return Wait(1f);

            // Arimnestos: the guest talks to him, the leader stands by and hears it
            M.DebugFact("river"); Vector3 sq = C.Chief.transform.position; Put(sq + (host ? new Vector3(-3f, 0f, 2f) : new Vector3(1.6f, 0f, 1.2f)), sq); yield return Wait(1.5f); yield return Fast(); yield return Together("in the square");
            int heard = M.Heardlines; if (!host) { yield return Press("ARIMNESTO"); yield return Shot("03_arimnesto"); yield return Fast(); } yield return Must(() => M.Has("plataea_met"), 40f, "Arimnestos met"); if (host) Check(M.Heardlines > heard, $"the leader heard it: {M.Heardlines - heard} lines"); yield return Wait(1f);
            yield return Together("met", Numbers);
            // one family each, at once
            { var f = M.Families[host ? 0 : 1]; Put(f.transform.position + f.transform.forward * 1.7f, f.transform.position); yield return Press("AVISAR"); yield return Fast(); }
            yield return Must(() => M.Has("fam0") && M.Has("fam1"), 40f, "two families told, one by each"); yield return Wait(8f); Check(M.Families[0] == null && M.Families[1] == null, "gone from their doors"); yield return Together("families", Numbers + $", {C.People.Count} by the cart");
            // the same old man, both at once: only one of them talks
            var e = M.Elder; Put(e.transform.position + (host ? Vector3.right : Vector3.left) * 1.7f, e.transform.position); yield return Wait(1f); yield return Together("by Lacon"); M.Use(); yield return Wait(1f); bool mine = M.Busy; int both = -1; void One(int f, string t, string p) { if (t == "TONE") both = p == "1" ? 1 : 0; } ns.GameMessage += One; for (int k = 0; k < 5; k++) { ns.Send("TONE", mine ? "1" : "0"); yield return Wait(0.2f); } ns.GameMessage -= One; Check(both >= 0 && (both == 1) != mine, $"Lacon talks to one of the two only: me {mine}, the other {both == 1}");
            if (mine) { yield return Pick("LOS NIÑOS"); yield return Fast(); } yield return Must(() => M.Has("elder"), 40f, "Lacon comes"); yield return Together("Lacon");
            // the wheat: the guest two sacks, the leader one
            for (int k = 0; k < (host ? 1 : 2); k++)
            {
                Put(M.SacksAt + new Vector3(2f, 0f, host ? 1.5f : -1.5f), M.SacksAt); yield return Press("SACO DE TRIGO"); Check(M.Carrying, "a sack on my back"); if (k == 0) { yield return Together("each with a sack"); yield return Wait(0.8f); Check(Other.transform.Find("Sack") != null, "the other's sack to be seen on him"); Me.transform.rotation = Quaternion.LookRotation(Other.transform.position - Me.transform.position); yield return Shot("04_sacos"); }
                Put(C.Wagon.position - C.Wagon.right * 2.6f, C.Wagon.position); yield return Press("DEJAR EL SACO");
            }
            yield return Must(() => M.Has("wheat"), 20f, "the wheat loaded"); yield return Wait(1f); yield return Together("the wheat", Numbers);
            // by night
            Put(sq + (host ? new Vector3(1.6f, 0f, 1.2f) : new Vector3(-1.8f, 0f, 1.2f)), sq); if (!host) { yield return Press("ARIMNESTO"); Check(!M.Busy, "the way is not the guest's to choose"); } yield return Together("ready to leave");
            if (host) { yield return Press("ARIMNESTO"); yield return Pick("EL PASO"); }
            yield return Must(() => M.Has("evac"), 40f, "Plataea burns"); yield return Must(() => M.Scripted && (host ? M.Foes.Count : NetArena.Instance.Rivals.Count) > 0, 60f, "the rearguard"); yield return Wait(1.5f);
            Check(M.Way == "pass" && !M.InScene && Vector3.Distance(Me.transform.position, Other.transform.position) < 40f, $"both in the square: {Vector3.Distance(Me.transform.position, Other.transform.position):0} m, scene {M.InScene}");
            if (host) Check(M.Foes.Count == 6, $"{M.Foes.Count} Persians (6: one for the companion)"); else Check(NetArena.Instance.Rivals.FindAll(f => f.IsAlive).Count >= 6, $"{NetArena.Instance.Rivals.Count} foes to be seen"); yield return Shot("05_arde");
            yield return Blows(); yield return Together("blows struck");
            keepUp = host; if (!host) Fall(); yield return Wait(3f);
            if (host) Check(Other.Fighter.KnockedOut && M.Fighting, $"the guest lies there: {Other.Fighter.KnockedOut}, the fight goes on: {M.Fighting}"); else { Check(D.Down && Me.KnockedOut && M.Scripted, "down, waiting for him"); yield return Shot("06_caido"); }
            yield return Together("one down"); if (host) M.DebugRaise(2); yield return Wait(1.5f); Check(host ? !Other.Fighter.KnockedOut : !D.Down && !Me.KnockedOut, "raised"); yield return Together("raised");
            // both: lost, and it begins again
            keepUp = false; if (!host) Fall(); yield return Wait(0.6f); if (host) Fall(); yield return Wait(1f); Check(D.Down, "both down"); yield return Must(() => !D.Down, 12f, "up again together"); keepUp = true; yield return Wait(3f);
            if (host) Check(M.Foes.FindAll(f => f != null && f.IsAlive).Count == 6, "the fight from its beginning"); yield return Together("again");
            keepUp = host; if (!host) Fall(); yield return Wait(2f); if (host) Slay(M.Foes); yield return Must(() => M.Has("rear_won"), 20f, "the rearguard won"); keepUp = true; yield return Wait(1f); Check(!D.Down && !Me.KnockedOut, "won: whoever had fallen is up"); yield return Wait(1f); yield return Fast();
            yield return Must(() => !M.Busy && !C.Halt || !host, 20f, "on the way"); yield return Wait(1f);
            // the column, walked with
            for (float t = 0f; t < 14f; t += Time.unscaledDeltaTime) { Vector3 to = C.At(C.S - 3f, host ? 3f : -3f) - Me.transform.position; to.y = 0f; if (to.magnitude > 25f) Put(C.At(C.S - 3f, 3f), C.At(C.S)); else { Me.Move(to.magnitude > 1f ? to.normalized : Vector3.zero); if (to.magnitude > 1f) Me.SetFacing(to); } yield return null; }
            Me.Move(Vector3.zero); Check(C.S > 72f, $"they climb: {C.S:0} m"); yield return Shot("07_columna"); if (host) ns.Send("TCOL", NetSession.F(C.S)); float his = -1f; void Col(int f, string t, string p) { if (t == "TCOL") his = NetSession.PF(p); }
            ns.GameMessage += Col; yield return Together("walking"); if (host) for (int k = 0; k < 5; k++) { ns.Send("TCOL", NetSession.F(C.S)); yield return Wait(0.2f); } else { yield return Wait(0.8f); Check(his > 0f && Mathf.Abs(his - C.S) < 5f, $"the column at {C.S:0.0} m here, {his:0.0} in the leader's"); } ns.GameMessage -= Col;
            Chapter1Loot.Drachmas = host ? 31 : 57; Check(host ? M.SaveHere() == null : M.SaveHere() != null, "only the leader saves"); yield return Wait(1f); string numbers = Numbers; float s0 = C.S; yield return Together("saved", numbers);
            if (host) { ns.BackToLobby(); } yield return Until(() => LobbyYard.Here && Other != null && Other.Present, 60f); yield return Wait(1f);
            if (host) { ns.SetRoom(r => r.Mode = RoomSettings.Campaign); ns.SetRoom(r => r.Chapter = RoomSettings.Continue); Check(ns.StartBlocker() == null, "CONTINUAR: " + ns.Room.ChapterLabel); ns.SetReady(true); } else { yield return Until(() => ns.CountingDown, 60f); ns.SetReady(true); }
            yield return Load(); if (M == null) yield break; Check(M.Has("rear_won") && Mathf.Abs(C.S - s0) < 14f && Chapter1Loot.Drachmas == (host ? 31 : 57), $"gone on with: column {s0:0} -> {C.S:0}, {Chapter1Loot.Drachmas} drachmas"); apart = Vector3.Distance(Me.transform.position, Other.transform.position); Check(apart < 9f, $"beside the other: {apart:0.0} m"); yield return Shot("08_continuar"); yield return Together("going on", $"{M.People} people, {M.Food} rations"); if (host) ns.BackToLobby(); yield return Wait(2f);
        }
        IEnumerator Blows()
        {
            var na = NetArena.Instance; if (host) { int a0 = na.BotHitsApplied; for (float t = 0f; t < 30f && na.BotHitsApplied == a0; t += Time.unscaledDeltaTime) { foreach (var f in M.Foes) if (f != null && f.IsAlive) f.Health.Heal(200f); yield return null; } Check(na.BotHitsApplied > a0, $"the guest's blows count: {na.BotHitsApplied - a0}"); yield break; }
            Me.SetSheathed(false, true); int s0 = na.BotHitsSent; for (float t = 0f; t < 24f && na.BotHitsSent == s0; t += 1f)
            {
                var foe = na.Rivals.Find(r => r != null && r.IsAlive && r.gameObject.activeSelf);
                if (foe != null) { Vector3 to = foe.transform.position - Me.transform.position; to.y = 0f; Put(foe.transform.position - to.normalized * 1.5f, foe.transform.position); Me.TryAttack(AttackType.Light); } yield return Wait(1f);
            }
            Check(na.BotHitsSent > s0, $"my blows told to the leader: {na.BotHitsSent - s0}");
        }

        // ------------------------------------------------------------------ the road, the camp
        IEnumerator Road()
        {
            Check(M.Way == "pass" && M.People == 30, "from the leader's save: " + Numbers); foreach (var f in new[] { "ambush", "warned" }) if (host) M.DebugFact(f);
            if (host) M.DebugColumn(C.SAt(320f, 422f) - 12f); yield return Wait(2f); Put(C.At(C.S - 3f, host ? 2f : -2f), C.At(C.S)); yield return Wait(1f); yield return Must(() => M.HeldBy == "post", 40f, "held under the lookout, in both games"); yield return Must(() => M.Has("post_met"), 10f, "Maron sees it"); yield return Wait(1f); yield return Fast(); yield return Together("under the lookout");
            // the guest goes up and is seen; the leader stays below
            M.WayTargetTest(out var post); if (!host) { yield return Must(() => Shown("Vigia") + Copies.FindAll(f => Vector3.Distance(f.transform.position, post) < 14f).Count >= 3, 10f, "the lookouts to be seen"); Put(post + (C.At(C.S) - post).normalized * 9f, post); yield return Wait(1f); yield return Shot("11_puesto"); }
            yield return Must(() => M.Fighting, 15f, "they have seen the guest"); yield return Together("seen"); if (host) { Check(M.NestAwake, "awake"); Slay(M.NestMen); } yield return Must(() => M.Has("post_quiet") || M.Has("signal"), 15f, "the lookout dealt with: " + M.Has("post_quiet")); yield return Wait(1f); yield return Fast(); yield return Together("the lookout", $"held {M.HeldBy}, {M.Has("signal")}");
            // the camp
            if (host) { M.DebugHurt(3); M.DebugColumn(C.CampS - 4f); } yield return Wait(1f); Put(C.At(C.S - 3f, host ? 2f : -2f), C.At(C.S)); yield return Must(() => M.AtCamp, 60f, "the camp"); yield return Wait(3f); Check(C.People.FindAll(f => f.InActivity).Count >= C.People.Count - 1, "round the fire"); Check(M.Lying == M.Hurt && M.Lying == 3, $"{M.Lying} lying, {M.Hurt} hurt"); yield return Together("the camp", Numbers); yield return Shot("12_campamento");
            if (!host) { int f0 = M.Food; yield return At("meal"); yield return Press("REPARTIR"); yield return Pick("RACION ENTERA"); yield return Wait(1f); Check(M.Food == f0 - 30, $"the guest gives out the meal: {f0} -> {M.Food}"); } else { yield return At("hurt"); yield return Press("VENDAR"); yield return Fast(); } yield return Must(() => M.Fed && M.Lying == 2 && M.Hurt == 2, 20f, $"fed {M.Fed}, {M.Lying} lying"); yield return Together("the meal", Numbers);
            if (!host) { yield return At("forage"); yield return Press("RECOGER"); yield return Fast(); } yield return Must(() => M.Spots.FindAll(q => q.Id == "forage" && q.On()).Count == 2, 20f, "one handful less"); yield return Wait(0.6f); yield return Together("gathered", Numbers);
            if (!host) { yield return At("talk"); yield return Press("PANTITES"); yield return Shot("13_pantites"); yield return Pick("MIRA"); yield return Fast(); } yield return Must(() => M.Has("camp_talk"), 60f, "the talk with Pantites"); yield return Together("talked");
            yield return At("sleep"); if (!host) { yield return Press("DORMIR"); Check(!M.Busy, "not the guest's to say"); } yield return Together("by the blanket"); if (host) { yield return Press("DORMIR"); yield return Pick("YO"); }
            yield return Must(() => M.Scripted, 40f, "bandits in the night"); yield return Wait(2f); Check(host ? M.Foes.Count == 4 : NetArena.Instance.Rivals.FindAll(f => f.IsAlive && f.gameObject.activeSelf).Count >= 4, "four of them"); Check(!M.InScene, "awake"); yield return Shot("14_noche"); yield return Together("the night"); if (host) Slay(M.Foes);
            yield return Must(() => M.Has("camped"), 40f, "dawn"); yield return Wait(2f); yield return Must(() => !M.InScene && !M.AtCamp && !D.Down, 20f, "up"); Check(Chapter3.Day == 1 && Mathf.Abs(Chapter3.Hour - 6.7f) < 0.7f, $"day {Chapter3.Day + 1}, {Chapter3.Hour:0.0}"); yield return Wait(1f); yield return Together("dawn", $"{M.People} people, {M.Food} rations, {M.Hurt} hurt, {C.People.Count} shown"); yield return Shot("15_alba");
            // one sits down; the guest fetches him
            if (host) { Put(C.At(C.S - 3f, 2f), C.At(C.S)); M.Drop(); } yield return Must(() => M.Straggler != null, 10f, "one sits down"); if (!host) { var f = M.Straggler; yield return Wait(1.5f); Put(f.transform.position + f.transform.forward * 2f, f.transform.position); yield return Press("LEVANTAR"); } yield return Must(() => M.Straggler == null, 15f, "fetched"); yield return Together("fetched", $"{C.People.Count} shown");
            // the Thespians
            yield return Must(() => WalkTo(() => M.HeldBy == "thes"), 60f, "the Thespians in the way"); if (M.HeldBy == "thes")
            {
                yield return Wait(1f); yield return Fast(); yield return Together("by the Thespians"); if (!host) { M.WayTargetTest(out var t); Put(t + (C.At(C.S) - t).normalized * 2f, t); yield return Press("EUFRON"); yield return Pick("SUBID"); yield return Fast(); } yield return Must(() => M.Has("thes_in"), 40f, "they come"); yield return Wait(1.5f); yield return Together("with them", $"{M.People} people, {M.Food} rations, {C.People.Count} shown"); yield return Shot("16_tespias");
            }
            if (host) ns.BackToLobby(); yield return Wait(2f);
        }
        bool WalkTo(System.Func<bool> until) { if (until()) { Me.Move(Vector3.zero); Time.timeScale = 1f; return true; } Time.timeScale = 3f; Vector3 to = C.At(C.S - 3f, host ? 3f : -3f) - Me.transform.position; to.y = 0f; if (to.magnitude > 20f) Put(C.At(C.S - 3f, 3f), C.At(C.S)); else Me.Move(to.magnitude > 1f ? to.normalized : Vector3.zero); if (to.magnitude > 1f) Me.SetFacing(to); return false; }
        IEnumerator At(string id)
        {
            var s = M.SpotOf(id); if (s == null) { Check(false, "no spot " + id); yield break; } Vector3 side = Vector3.Cross(Vector3.up, M.CampAt - s.At); side.y = 0f; Put(s.At + side.normalized * (host ? 0.9f : -0.9f), s.At); yield return Wait(0.6f);
        }

        /// <summary>A third game, which only goes along: it must see the same.</summary>
        IEnumerator Watch()
        {
            yield return Until(() => ns.CountingDown, 90f); ns.SetReady(true); yield return Load(); if (M == null) yield break; Check(ns.Players.Count == 3, ns.Players.Count + " players"); int shown = 0; foreach (var r in NetAvatars.Instance.Remotes) if (r.PlayerId < NetArena.BotIdBase && r.Present) shown++; Check(shown == 2, "the two others to be seen");
            yield return Must(() => M.Has("prep_stones") && M.Has("prep_posts"), 90f, "prepared by the others"); yield return Must(() => M.Wave == 3, 120f, "the third wave"); Check(Flat(Me.transform.position - M.HeadsAt) < 70f, "brought to the fight"); yield return Must(() => M.Has("stand_won"), 60f, "the pass held"); yield return Must(() => M == null || M.Finished, 120f, "the end"); yield return Must(() => ns.Phase == NetSession.PhaseLobby || !ns.Active, 40f, "back in the room");
        }
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        // ------------------------------------------------------------------ by the woods: the fir, the den
        IEnumerator Woods()
        {
            Check(M.Way == "woods", "by the woods"); if (host) M.DebugColumn(C.AmbushS - 6f); yield return Wait(1f); Put(C.At(C.S - 3f, host ? 2f : -2f), C.At(C.S)); yield return Must(() => M.HeldBy == "log", 40f, "the fir in the way, in both games"); yield return Must(() => M.Has("log_told"), 30f, "told"); yield return Wait(0.8f); yield return Fast(); yield return Together("by the fir");
            Vector3 l = C.At(C.AmbushS + 13f); Put(C.At(C.AmbushS + 9.6f, host ? 1.5f : -1.5f), l); yield return Together("at it");
            for (int k = 0; k < 3; k++) { if (host == (k == 1)) { yield return Press("APARTAR"); if (k == 2) yield return Shot("31_tronco"); } yield return Wait(4f); yield return Together("pull " + k); }
            yield return Must(() => M.Has("log_clear"), 15f, "the road clear"); yield return Together("clear", $"held {M.HeldBy}");
            if (host) M.DebugFact("camped"); yield return Must(() => M.Has("camped"), 5f, "after the camp"); if (host) M.DebugColumn(C.SAt(494f, 488f) - 30f); yield return Wait(1f); Put(C.At(C.S - 3f, host ? 2f : -2f), C.At(C.S)); yield return Must(() => WalkTo(() => M.HeldBy == "den"), 60f, "by the den"); if (host) yield return Pick("ESPERAD"); yield return Must(() => M.Has("den_go"), 40f, "the column waits"); yield return Wait(1f); yield return Fast(); yield return Together("to the den");
            M.WayTargetTest(out var den); if (!host) { Put(den + (C.At(C.S) - den).normalized * 30f, den); yield return Wait(1.5f); Check(Copies.FindAll(f => Flat(f.transform.position - den) < 16f).Count == 4, "four in the den to be seen"); yield return Shot("32_guarida"); var one = Copies.Find(f => Flat(f.transform.position - den) < 16f); if (one != null) Put(one.transform.position + one.transform.forward * 5f, one.transform.position); }
            yield return Must(() => M.Fighting, 20f, "they have seen the guest"); yield return Together("seen"); int purse = Chapter1Loot.Drachmas; yield return Together("purse"); if (host) Slay(M.NestMen); yield return Must(() => M.Has("den_won"), 15f, "the den won"); yield return Wait(1.5f); yield return Fast(); Check(Chapter1Loot.Drachmas == purse + 30, $"thirty drachmas each: {purse} -> {Chapter1Loot.Drachmas}"); yield return Wait(1f);
            yield return Together("the boy", $"{M.People} people, {M.Food} rations, {C.People.Count} shown"); if (host) ns.BackToLobby(); yield return Wait(2f);
        }

        // ------------------------------------------------------------------ by the shepherds' path: the cloud, wolves, the goats
        IEnumerator Cloud()
        {
            Check(M.Way == "shepherds", "by the shepherds' path"); if (host) M.DebugColumn(C.SAt(150f, 522f) - 70f); yield return Wait(1f); Put(C.At(C.S - 3f, host ? 2f : -2f), C.At(C.S)); yield return Must(() => WalkTo(() => M.Has("cloud_met")), 80f, "into the cloud"); yield return Wait(1f); yield return Fast(); yield return Must(() => WalkTo(() => M.HeldBy == "cairn"), 60f, "held in the cloud"); yield return Together("in the cloud", "lit " + M.Cairns);
            int first = M.Cairns; for (int k = first; k < 3; k++)
            {
                Vector3 c = M.CairnAt(k); if (host == (k == 2)) { Put(c + (C.At(C.S) - c).normalized * 2f, c); yield return Press("ENCENDER"); yield return Shot("33_senal" + k); } int n = k; yield return Must(() => M.Has("cairn" + n), 20f, "cairn " + k);
                if (k == 1) { yield return Must(() => M.Scripted, 20f, "the wolves"); yield return Wait(1.5f); int w = host ? M.Foes.Count : NetArena.Instance.Rivals.FindAll(f => f.IsAlive && Flat(f.transform.position - c) < 60f).Count; Check(w == 4, w + " of them"); Check(Flat(Me.transform.position - c) < 70f, "both there"); yield return Shot("34_lobos"); yield return Together("the fight in the cloud"); if (host) Slay(M.Foes); yield return Must(() => !M.Fighting, 20f, "over"); yield return Wait(1f); yield return Fast(); }
                yield return Together("cairn " + k, "lit " + M.Cairns);
            }
            yield return Must(() => !M.Held, 20f, "on"); if (host) ns.BackToLobby(); yield return Wait(2f);
        }

        // ------------------------------------------------------------------ Plataea's life: Hera, the goat, the Persians' horses
        IEnumerator Life3()
        {
            Check(!M.Has("evac") && M.FolkOf("Mirto") != null, "Plataea by day"); IEnumerator Meet(string who) { var f = M.FolkOf(who); if (f == null) { Check(false, "no " + who); yield break; } Vector3 p = f.transform.position; Put(p + f.transform.forward * 1.6f, p); yield return Wait(1f); yield return Press(who.ToUpperInvariant()); yield return Fast(); }
            if (!host) yield return Meet("Mirto"); yield return Must(() => M.Has("goat_ask"), 40f, "the goat asked for"); yield return Together("Mirto"); if (host) { var g = M.GoatNow; Check(g != null, "the goat is in the leader's game too"); if (g != null) { Put(g.transform.position + new Vector3(0f, 0f, -1.8f), g.transform.position); yield return Press("NIEVE"); } } yield return Together("the goat led");
            if (host) { Vector3 girl = M.FolkOf("Mirto").transform.position; Put(girl + new Vector3(0f, 0f, 8f), girl); yield return Wait(3f); yield return Meet("Mirto"); } yield return Must(() => M.Has("goat_home"), 30f, "the goat home"); yield return Together("the goat home");
            if (!host) yield return Meet("Climene, sacerdotisa de Hera"); yield return Wait(1f); yield return Together("Hera"); yield return Wait(0.6f); if (host) Check(Other.transform.Find("Hera") != null || System.Array.Exists(Other.GetComponentsInChildren<Transform>(), t => t.name.Contains("Hera")), "Hera on the other's back"); Vector3 seen = Other.transform.position; if (host) { Put(seen + Other.transform.forward * -3f, seen); yield return Wait(0.5f); yield return Shot("41_hera"); }
            yield return Together("carried"); if (!host) { Put(C.Wagon.position - C.Wagon.right * 2.6f, C.Wagon.position); yield return Press("HERA"); } yield return Must(() => M.Has("hera_in"), 20f, "Hera in the cart"); yield return Wait(1f); yield return Together("in the cart", $"heart {M.Heart:0}");
            // the horses, loosed by the guest: the leader is in Plataea
            Vector3 hc = Chapter3Main.Loc("horsecamp", 0f, -24f); if (!host) { Put(hc + Vector3.back * 3f, hc); Me.SetCrouch(true); yield return Wait(2.5f); Me.SetCrouch(true); Check(Copies.FindAll(f => Flat(f.transform.position - Chapter3Main.Loc("horsecamp", 0f, 0f)) < 40f).Count >= 4, "the horses' guards to be seen"); yield return Shot("42_caballos"); yield return Press("SOLTAR LOS CABALLOS"); }
            yield return Must(() => M.Has("horses_loose"), 25f, "loose, in both games"); yield return Must(() => M.Fighting, 10f, "the guards awake"); if (!host) yield return Shot("43_sueltos"); yield return Together("they come"); if (host) Slay(M.NestMen); yield return Must(() => M.Has("camp_won"), 15f, "the horses' camp won"); yield return Wait(1f); yield return Together("over", Numbers); if (host) ns.BackToLobby(); yield return Wait(2f);
        }

        // ------------------------------------------------------------------ the Oak Heads
        IEnumerator Heads()
        {
            Check(M.Has("meadow"), "on the meadow: " + Numbers); if (host) M.DebugColumn(C.HeadsS + 60f); yield return Wait(2f);
            bool logs = part == "heads"; Vector3 at = host ? M.PostsAt : M.LogsAt; if (host || logs) { Put(at + Vector3.forward * 0.8f, at); yield return Press(host ? "ARQUEROS" : "TRONCOS"); yield return Fast(); } yield return Together("two at work");
            if (!host) { Put(M.StonesAt + Vector3.forward * 0.8f, M.StonesAt); yield return Press("PIEDRAS"); yield return Fast(); } yield return Must(() => M.Has("prep_logs") == logs && M.Has("prep_stones") && M.Has("prep_posts"), 40f, "all prepared, in both games"); yield return Together("prepared");
            Put(M.HeadsAt + (host ? Vector3.back : Vector3.left * 1.5f), M.LogsAt); yield return Wait(1f); if (!host) Check(Copies.FindAll(f => Vector3.Distance(f.transform.position, M.HeadsAt) < 40f).Count >= 3, $"the leader's archers and men to be seen: {Copies.Count}"); yield return Shot("21_paso"); if (!host) yield return Press("ESPERAR");
            for (int w = 1; w <= 3; w++)
            {
                int n = w; yield return Must(() => M.Wave == n && M.Fighting && (host ? M.Foes.Count : NetArena.Instance.Rivals.FindAll(f => f.IsAlive).Count) > 0, 60f, "wave " + w); yield return Wait(1.5f); Log($"wave {w}: {(host ? M.Foes.Count : NetArena.Instance.Rivals.FindAll(f => f.IsAlive).Count)} foes, {Copies.FindAll(f => f.Mounted != null).Count} copies riding");
                if (w == 1)
                {
                    Vector3 mouth = C.At(C.HeadsS - 38f); if (!host) { Put(M.StonesAt + Vector3.back * 0.6f, mouth); yield return Until(() => NetArena.Instance.Rivals.Exists(f => f.IsAlive && Vector3.Distance(f.transform.position, mouth) < 13f), 14f); yield return Press("SOLTAR"); yield return Shot("22_piedras"); }
                    else { yield return Must(() => M.Rolled > 0, 30f, "the guest's stones"); Log($"{M.Rolled} under them"); }
                }
                else { Put(M.HeadsAt + (host ? Vector3.zero : Vector3.left * 2f), M.LogsAt); yield return Wait(3f); yield return Shot((logs ? "23_oleada" : "25_jinetes") + w); if (!logs && w == 2) { int r = host ? M.Foes.FindAll(f => f != null && f.Mounted != null).Count : NetArena.Instance.Rivals.FindAll(f => f.IsAlive && f.Mounted != null).Count; Check(r >= 3, r + " of them riding"); } }
                if (w == 3) Check(host ? M.Captain != null : Shown("Artembares") == 1, "Artembares himself"); int c0 = Chapter1Loot.Drachmas; yield return Together("wave " + w); if (host) Slay(M.Foes); if (w == 3) { yield return Must(() => Chapter1Loot.Drachmas == c0 + 40, 15f, "forty drachmas each"); } else yield return Until(() => !M.Fighting, 15f);
            }
            yield return Must(() => M.Has("stand_won"), 30f, "the pass held"); yield return Wait(1f); yield return Fast(); yield return Together("held", $"{M.People} people, {M.Lost} lost");
            // noon's camp, and Megara
            if (host) M.DebugColumn(C.NoonS - 3f); yield return Wait(1f); Put(C.At(C.S - 3f, host ? 2f : -2f), C.At(C.S)); yield return Must(() => M.AtCamp, 60f, "noon's camp"); yield return Wait(2.5f); yield return At("go"); if (!host) { yield return Press("LEVANTAR EL CAMPO"); Check(!M.Busy, "the leader's to say"); } yield return Together("noon"); if (host) { yield return At("go"); yield return Press("LEVANTAR EL CAMPO"); }
            yield return Must(() => M.Has("noon") && !M.AtCamp && !M.InScene, 40f, "up again"); yield return Together("on again"); if (host) M.DebugColumn(C.Len - 14f); yield return Wait(1f); yield return Until(() => WalkTo(() => M.Finished || host && M.InScene), 60f); Time.timeScale = 1f; yield return Must(() => M == null || M.Finished, 60f, "Megara"); yield return Wait(1.5f); yield return Shot("24_fin"); Check(ChapterSave.Opened >= 4, "chapter IV open");
            yield return Must(() => ns.Phase == NetSession.PhaseLobby, 40f, "back in the room"); yield return Wait(2f);
        }
    }
}
