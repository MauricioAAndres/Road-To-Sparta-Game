using System.Collections;
using System.Collections.Generic;
using System.IO;
using Gladiator.Arena;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// "-ch2cooptest host|join": chapter II played by two from the wall to the gate, the steps shared out between the one
    /// who leads and his guest: what each does must be done in both games. The city's guards hunt the guest, he falls and
    /// is raised by hand; the game is saved, left and gone on with (his purse and pack as they were); he takes a guard
    /// from behind; the tomb's robbers; the round drawn off; the wrong man blamed and the ambush lost.
    /// "-ch2pittest host|join": the bouts of the pit seen by the other, one at a time, begun at once, the scribe's seal; then
    /// Atagino's way by two: the names sold by both at once (paid once), no refusing after it, the thief, out by the gate.
    /// </summary>
    public class ThebesCoopTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-ch2cooptest"), k = System.Array.IndexOf(args, "-ch2pittest");
            bool pit = i < 0 && k >= 0; if (pit) i = k;
            if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<ThebesCoopTest>() != null) return;
            var go = new GameObject("ThebesCoopTest");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<ThebesCoopTest>(); t.host = args[i + 1] == "host"; t.pitTest = pit;
        }

        bool host, over, pitTest; int fails;
        static void Log(string s) => Debug.Log("[COOPTEST] " + s);
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        void Update() { if (!over && Time.unscaledTime > 420f) { over = true; Log("DONE FAIL timeout"); Application.Quit(1); } }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += Time.unscaledDeltaTime) yield return null; }
        static Fighter Me { get { var b = FindAnyObjectByType<ArenaBootstrap>(); return b != null ? b.Player : null; } }
        static ThebesDirector D => ThebesDirector.Instance;
        static ThebesMain MM => ThebesMain.Instance;
        static ThebesAlarm Al => ThebesAlarm.Instance;
        RemoteFighter Other => NetAvatars.Instance != null ? NetAvatars.Instance.Remote(host ? 2 : 1) : null;
        static void Fall() => Me.Health.TakeDamage(Me.Health.Max * 5f);
        static void KillFoes() { foreach (var f in MM.Foes) if (f != null) f.Health.TakeDamage(f.Health.Max * 10f); }
        static int CopiesOf(string name) { int n = 0; foreach (var r in FindObjectsByType<RemoteFighter>()) if (r.PlayerId >= NetArena.BotIdBase && r.Fighter.DisplayName == name) n++; return n; }
        static int Copies { get { int n = 0; foreach (var r in FindObjectsByType<RemoteFighter>()) if (r.PlayerId >= NetArena.BotIdBase) n++; return n; } }
        static int GroupShown { get { int n = 0; foreach (var f in ThebesWatch.Instance.Group) if (f != null && f.gameObject.activeInHierarchy) n++; return n; } }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), (pitTest ? "autotest_pit_" : "autotest_coop_") + (host ? "host_" : "join_") + name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        // both games go from one step to the next together
        int otherStep, step;
        NetSession hooked;
        void OnGame(int from, string type, string payload) { if (type == "TSTEP") int.TryParse(payload, out otherStep); else if (type == "TFACT") otherFacts = payload; }
        string otherFacts = "";
        IEnumerator Together(string what)
        {
            step++;
            for (float t = 0f; t < 45f && otherStep < step; t += 0.25f) { hooked.Send("TSTEP", step.ToString()); yield return Wait(0.25f); }
            hooked.Send("TSTEP", step.ToString());
            Check(otherStep >= step, "step " + step + ": " + what);
        }

        IEnumerator Start()
        {
            yield return Wait(2f);
            yield return Run();
            over = true;
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(1f);
            Application.Quit(fails == 0 ? 0 : 1);
        }

        /// <summary>Both games hold the same things done.</summary>
        IEnumerator Same(string what, params string[] facts)
        {
            yield return Until(() => { foreach (var f in facts) if (!D.Has(f)) return false; return true; }, 30f);
            foreach (var f in facts) Check(D.Has(f), what + ": " + f + " done here");
            yield return Together(what);
            hooked.Send("TFACT", D.DebugFacts);
            yield return Wait(0.8f);
            Check(otherFacts == D.DebugFacts, what + ": the same things done in both" + (otherFacts == D.DebugFacts ? "" : "\n  mine " + D.DebugFacts + "\n  his  " + otherFacts));
            yield return Together(what + ", told");
        }

        System.Action At(Vector3 p, Vector3? face = null)
        {
            ThebesDirector.Put(Me, p); if (face.HasValue) Me.SetFacing(face.Value);
            string want = null; System.Action act = null; MM.Offer(p, ref want, ref act);
            Log("E says '" + want + "'");
            return act;
        }
        static Vector3 By(Fighter f, float d = 1.4f) => f.transform.position + f.transform.forward * d;
        static Fighter Keeper => ThebesWatch.Instance.Keeper;
        IEnumerator Choose(string label) { yield return Until(() => ChoiceMenu.Instance != null && !string.IsNullOrEmpty(ChoiceMenu.Instance.Describe()) && ChoiceMenu.Instance.Describe().Contains(label), 25f); yield return Wait(0.2f); ChoiceMenu.Instance?.ChooseLabel(label); }
        IEnumerator Hour(int d, float h) { if (host) { Thebes.Day = d; Thebes.Hour = h; } yield return Until(() => Thebes.Day == d && Mathf.Abs(Thebes.Hour - h) < 0.6f, 8f); yield return Wait(1f); }
        IEnumerator Free() { yield return Until(() => D != null && !D.InScene, 40f); }
        static bool Loaded => D != null && MM != null && Me != null;

        IEnumerator Run()
        {
            var ns = hooked = NetSession.Ensure();
            ns.GameMessage += OnGame;
            if (host) { Gladiator.Progression.ChapterSave.ClearTest(); Check(ns.Host(), "room made"); }
            else { yield return Wait(2f); ns.Join("127.0.0.1"); }
            yield return Until(() => LobbyYard.Here && Other != null && Other.Present, 60f);
            if (host) ns.StartArena(false, true, NetSession.ModeChapter2, 0, new NetCampaign { Fresh = true });
            yield return Until(() => Loaded && Other != null && Other.Present, 90f);
            if (!Loaded) { Check(false, "chapter II loaded"); yield break; }
            StartCoroutine(KeepUp());
            yield return Until(() => D.Has("rope"), 20f);
            yield return Free();
            yield return Same("the rope", "rope");
            if (pitTest) { yield return PitAndAtagino(); yield break; }

            // ---- into the tavern
            if (host) { Vector3 t = ThebesCity.Marks["tavern_in"]; ThebesDirector.Put(Me, t); ThebesWatch.Instance.PutGroup(t, Vector3.right); }
            yield return Same("the tavern", "tavern");
            yield return Until(() => D.Has("q_gate") && !D.InScene, 90f);
            Check(Thebes.Day == 2 && Thebes.Hour >= 7f && Thebes.Hour < 8f, $"the first morning: day {Thebes.Day} hour {Thebes.Hour:0.0} (day 2, 7)");
            yield return Same("Ismenias's word", "q_gate");
            Chapter1Loot.Drachmas = 40;

            // ---- by day: the guest hires the cart, the leader takes the tablet; the guest delivers it
            yield return Hour(1, 10f);
            if (host) { At(By(Keeper))?.Invoke(); yield return Choose("UNA TABLILLA"); }
            else At(By(MM.Carter))?.Invoke();
            yield return Same("the cart, the tablet taken", "carter", "res_tablet_on");
            if (host) At(By(MM.Glauco))?.Invoke(); else { yield return Until(() => MM.Hipias.gameObject.activeSelf, 5f); At(By(MM.Hipias))?.Invoke(); }
            yield return Same("the tablet given, Glauco's first job", "res_tablet", "th_purse_on");
            if (host) { At(By(Keeper))?.Invoke(); yield return Choose("UN FOCIO"); }
            else
            {
                yield return Until(() => MM.Cresilas.gameObject.activeSelf, 5f); yield return Wait(0.5f);
                var cr = MM.Cresilas; var act = At(cr.transform.position - cr.transform.forward * 1.1f, cr.transform.forward);
                var pc = Me.GetComponent<PlayerController>(); pc.enabled = false; Me.SetCrouch(true); yield return Wait(0.6f); act?.Invoke(); yield return Wait(0.3f); Me.SetCrouch(false); pc.enabled = true;
            }
            yield return Same("the purse cut, the Phocian asked for", "th_purse", "res_prisoner_on");
            if (!host) Check(Chapter1Loot.Drachmas == 40 + 15 + 12, $"my purse: {Chapter1Loot.Drachmas} (67: 40, Cleon for nothing, Hipias 15, Cresilas 12)");

            // ---- by night: the seal, the Phocian, the watch's change
            yield return Hour(1, 23f);
            if (host) At(ThebesCity.Marks["jail_bars"])?.Invoke(); else At(ThebesCity.Marks["seal_box"])?.Invoke();
            yield return Same("the seal, the Phocian free", "seal", "res_prisoner");
            yield return Wait(1f);
            Check(ThebesCity.InTavern(MM.Fanocles.transform.position), "Fanocles in the tavern");
            if (host) { Chapter1Loot.Drachmas = 40; var o = MM.Counter("inn_tuerto").Find(x => x.Label.StartsWith("INVITAR")); o?.OnChoose(); }
            else { At(By(Keeper))?.Invoke(); yield return Choose("EL FORRAJE"); }
            yield return Same("the watch's change, the fodder asked for", "guardchange", "res_fodder_on");
            Check(MM.Ready, "the three things for the gate: ready");

            // ---- the guest burns the fodder, far from the leader: the guards there turn on him in both games
            var hay = ThebesGen.At(198f, 826f, 0.1f);
            if (!host) { ThebesDirector.Put(Me, hay + Vector3.right * 2.5f); yield return Wait(2f); At(hay + Vector3.right * 2.5f, Vector3.left)?.Invoke(); }
            yield return Same("the fodder burnt", "res_fodder");
            yield return Until(() => Al.Hunting, 5f);
            Check(Al.Hunting, "the fire seen: hunted in both");
            // at the barracks he strikes one of the two at the door
            var struck = ThebesWatch.Instance.Guards.Find(g => g.Id == "g_barracks0");
            if (!host)
            {
                ThebesDirector.Put(Me, struck.Post + struck.Face * 1.5f); yield return Wait(2f);
                struck.F.ReceiveHit(Me, 10f, AttackType.Light, -struck.Face);
            }
            yield return Together("a guard struck");
            yield return Wait(2f);
            int sharedNow = ThebesWatch.Instance.SharedNow, awayNow = ThebesWatch.Instance.AwayNow;
            Check(Al.Hunting, "the guards are after us, known in this game");
            if (host) Check(sharedNow > 0, $"guards roused by him, {Vector3.Distance(Me.transform.position, struck.Post):0} m from me: {sharedNow}");
            else Check(awayNow > 0 && Copies >= awayNow, $"the leader's guards here: {Copies} for {awayNow} of my own put away");
            yield return Shot("guardias");
            yield return Together("hunted");
            // beaten by them: down, not to the tavern, until the leader raises him by hand
            keepUp = host;
            if (!host)
            {
                Fighter foe = null;
                yield return Until(() => (foe = NetArena.Instance.Rivals.Find(r => r != null && r.IsAlive && !r.KnockedOut)) != null, 5f);
                for (float t = 0f; t < 10f && !Al.Down; t += 0.2f) { if (Me.Health.Current > 1.01f) Me.ReceiveHit(foe, 40f, AttackType.Light, -Me.transform.forward); yield return Wait(0.2f); }
                Check(Al.Down && !D.InScene, "beaten by the guards: down here, waiting to be raised");
            }
            yield return Together("he is down");
            if (host)
            {
                yield return Until(() => Other.Fighter.KnockedOut, 5f);
                // they are struck down so that he can kneel by him in peace
                foreach (var f in new List<Fighter>(Al.Pursuers)) if (f != null && f.IsAlive) f.KnockDown(Vector3.forward, 60f);
                yield return Wait(1f);
                ThebesDirector.Put(Me, Other.Fighter.transform.position + Vector3.right * 1.1f + Vector3.up * 0.2f);
                Core.GameInput.DebugInteract = true;
                for (float t = 0f; t < 16f && Other.Fighter.KnockedOut; t += Time.deltaTime) 
                {
                    foreach (var p in Al.Pursuers) if (p != null && p.IsAlive && !p.KnockedOut) p.KnockDown(Vector3.forward, 60f);
                    if (Time.frameCount % 120 == 0) Log($"raising {t:0.0} s: {Vector3.Distance(Me.transform.position, Other.Fighter.transform.position):0.0} m off, my state {Me.State}, {Al.DebugRaise}, paused {Core.GameInput.Paused}");
                    yield return null;
                }
                Core.GameInput.DebugInteract = false;
                yield return Wait(1f);
                Check(!Other.Fighter.KnockedOut, "raised by holding E");
            }
            else { yield return Until(() => !Al.Down, 25f); Check(!Al.Down && !Me.KnockedOut && Al.Raised == 1, $"raised by the leader: hp {Me.Health.Current:0}"); }
            keepUp = true;
            yield return Together("raised");
            ThebesDirector.Put(Me, hay + Vector3.right * (3f + D.SlotOffset()));
            if (host) { yield return Until(() => !Al.Hunting, 5f); foreach (var g in ThebesWatch.Instance.Guards) if (g.F != null && g.F.KnockedOut) g.F.WakeUp(0f); }
            yield return Until(() => !Al.Hunting && ThebesWatch.Instance.SharedNow == 0 && ThebesWatch.Instance.AwayNow == 0, 12f);
            Check(!Al.Hunting && ThebesWatch.Instance.SharedNow == 0 && ThebesWatch.Instance.AwayNow == 0, $"they lost us: hunting={Al.Hunting}, shared {ThebesWatch.Instance.SharedNow}, away {ThebesWatch.Instance.AwayNow}");
            yield return Same("the hunt over");

            // ---- saved, left, gone on with
            int purse = Chapter1Loot.Drachmas; string pack = string.Join(",", Pack.Save()); string done = D.DebugFacts;
            if (!host) Check(D.SaveHere() != null, "the guest is told the leader saves");
            yield return Together("before saving");
            if (host) { string why = D.SaveHere(); Check(why == null, "saved " + why); yield return Wait(2f); ns.BackToLobby(); }
            yield return Until(() => LobbyYard.Here && Other != null && Other.Present, 60f);
            Chapter1Loot.Drachmas = 0;
            if (host) { yield return Wait(2f); ns.StartArena(false, true, NetSession.ModeChapter2, 0, NetCampaign.From(Gladiator.Progression.ChapterSave.LoadChapter2())); }
            yield return Until(() => Loaded && Other != null && Other.Present, 90f);
            yield return Wait(2f);
            Check(D.DebugFacts == done, "gone on with: the same things done");
            Check(Chapter1Loot.Drachmas == purse, $"my purse as it was: {Chapter1Loot.Drachmas} ({purse})");
            Check(string.Join(",", Pack.Save()) == pack, "my pack as it was: " + string.Join(",", Pack.Save()));
            yield return Same("gone on with");

            // ---- the guest takes a guard from behind
            yield return Hour(1, 23f);
            var gd = ThebesWatch.Instance.Guards.Find(g => g.Id == "g_electra_in0");
            Check(gd != null, "the gate's guard");
            if (!host)
            {
                ThebesDirector.Put(Me, gd.Post + gd.Face * -6f); yield return Wait(2.5f);
                var pc = Me.GetComponent<PlayerController>(); pc.enabled = false; Me.SetCrouch(true);
                bool did = false;
                for (float t = 0f; t < 8f && !did; t += 0.4f)
                {
                    ThebesDirector.Put(Me, gd.F.transform.position - gd.F.transform.forward * 1.1f); Me.transform.rotation = gd.F.transform.rotation; Me.SetFacing(gd.F.transform.forward);
                    yield return Wait(0.4f);
                    did = pc.DebugTakedown(false);
                }
                Me.SetCrouch(false); pc.enabled = true;
                Check(did, "taken from behind by the guest");
            }
            yield return Together("taken");
            yield return Wait(4f);
            if (host) Check(gd.F.KnockedOut, "my own guard lies there");
            else
            {
                int lying = 0; foreach (var r in FindObjectsByType<RemoteFighter>()) if (r.PlayerId >= NetArena.BotIdBase && r.Fighter.KnockedOut) lying++;
                Check(!gd.F.gameObject.activeSelf && lying >= 1, $"he lies there 4 s later: copies lying {lying}, mine put away={!gd.F.gameObject.activeSelf}");
            }
            yield return Shot("abatido");
            yield return Together("the guard seen");

            // ---- the tomb's robbers: the guest goes in, the leader is far
            Vector3 tomb = ThebesCity.Marks["tholos_robber0"];
            if (host) ThebesDirector.Put(Me, ThebesCity.Marks["tavern_in"]); else ThebesDirector.Put(Me, tomb + Vector3.up * 0.2f);
            yield return Until(() => host ? MM.Robbers.Count == 3 : CopiesOf("Saqueador") == 2, 10f);
            if (host) Check(MM.Robbers.Count == 3, $"robbers for the guest: {MM.Robbers.Count}"); else Check(CopiesOf("Saqueador") + CopiesOf("Saqueador de tumbas") == 3 && MM.Robbers.Count == 0, "the leader's three robbers here, none of my own");
            yield return Wait(1f); yield return Shot("tumba");
            yield return Together("in the tomb");
            if (host) foreach (var r in MM.Robbers) if (r != null) r.Health.TakeDamage(r.Health.Max * 10f);
            yield return Same("the robbers beaten", "robbers_done");
            if (!host) { yield return Wait(1f); At(ThebesCity.Marks["tholos_chest"])?.Invoke(); }
            yield return Same("the king's gold", "tholos_found");

            // ---- Glauco's round, drawn off by the guest: not done until they lose him
            foreach (var f in new[] { "th_bundle_on", "th_bundle", "th_round_on" }) D.Learn(f);
            Vector3 stall = ThebesGen.At(735f, 805f, 0.1f);
            if (!host) { ThebesDirector.Put(Me, stall); yield return Wait(1.5f); purse = Chapter1Loot.Drachmas; At(stall)?.Invoke(); }
            yield return Wait(3f);
            Check(Al.Hunting && !D.Has("th_round"), $"the round after him: hunting={Al.Hunting}, not done yet={!D.Has("th_round")}");
            yield return Together("the round drawn");
            ThebesDirector.Put(Me, ThebesCity.Marks["electra_in"]);
            yield return Same("the round lost", "th_round");
            if (!host) Check(Chapter1Loot.Drachmas == purse + 25, $"Glauco pays the one who drew them: {Chapter1Loot.Drachmas - purse} (25)");

            // ---- the guest goes to bed: the same hour for both
            yield return Hour(1, 23f);
            yield return Together("to bed");
            if (!host) D.Act("sleep");
            yield return Wait(1f); yield return Free(); yield return Wait(0.5f);
            Check(Thebes.Day == 2 && Mathf.Abs(Thebes.Hour - 7f) < 0.4f, $"slept: day {Thebes.Day} hour {Thebes.Hour:0.0} (day 2, 7)");

            // ---- the wrong one blamed; the ambush lost
            foreach (var f in new[] { "raid", "raid_won", "q_traitor" }) D.Learn(f);
            if (!host) { At(By(Keeper))?.Invoke(); yield return Choose("FUE EUTIMIA"); }
            yield return Same("the wrong one blamed", "traitor_wrong");
            yield return Hour(3, 6f);
            Check(MM.AmbushDue, "the ambush awaits");
            ThebesDirector.Put(Me, ThebesCity.Marks["electra_in"] + Vector3.right * D.SlotOffset() * 1.2f);
            yield return Together("the gate");
            if (host) D.Act("ambush");
            yield return Until(() => MM.InFight, 10f);
            yield return Wait(2f);
            keepUp = false; Fall();
            yield return Until(() => D.Has("alfeo_dead"), 20f);
            Check(D.Has("alfeo_dead"), "both down: lost, Alfeo stays behind");
            yield return Wait(1.5f);
            Check(!Me.KnockedOut && !Al.Down && Me.Health.Normalized > 0.3f, $"on my feet, hp {Me.Health.Current:0}");
            yield return Shot("perdida");
            yield return Until(() => D == null || D.Leaving, 25f);
            Check(D != null && D.Leaving, "out of Thebes");
            yield return Until(() => Chapter3Main.Instance != null, 60f);
            Check(Chapter3Main.Instance != null && Chapter3Main.Instance.Has("ch2_left"), "on into chapter III");
            yield return Wait(host ? 3f : 1f);
        }

        /// <summary>Both at the same instant (the two games are on the same computer: its clock).</summary>
        static IEnumerator AtOnce() { long at = System.DateTime.UtcNow.Ticks / 30000000L + 2; while (System.DateTime.UtcNow.Ticks / 30000000L < at) yield return null; }
        static void Spend(Fighter f) => f.Health.TakeDamage(f.Health.Current - f.Health.Max * 0.15f);
        /// <summary>What the other game holds of a value, both read at the same moment.</summary>
        IEnumerator Tell(string mine) { yield return Together("telling"); hooked.Send("TFACT", mine); yield return Wait(0.8f); }

        IEnumerator PitAndAtagino()
        {
            var L = ThebesInnLife.Instance; var M = ThebesCity.Marks;
            foreach (var f in new[] { "tavern", "q_gate", "res_tablet_on", "th_purse_on", "carter", "guardchange", "raid" }) D.DebugFact(f);
            ThebesWatch.Instance.Mode = ThebesWatch.GroupMode.Tavern; ThebesWatch.Instance.SeatGroup();
            yield return Hour(1, 10f);
            Chapter1Loot.Drachmas = 40;
            ThebesDirector.Put(Me, M["ring_out"] + Vector3.right * D.SlotOffset() * 1.2f);
            yield return Wait(2f);
            yield return Together("at the pit");

            // ---- the guest fights Calias with ten drachmas on himself; the leader watches
            var cal = L.Rivals[1];
            if (!host) Check(L.StartFight(1, 10), "the bout begun");
            yield return Until(() => host ? L.Watched != null : ThebesInnLife.Busy, 5f);
            if (host)
            {
                Check(L.Watched != null && L.Watched.B == 1, "his bout known here");
                Check(!L.StartFight(0, 0) && !L.StartBet(0, 2, 0, 10) && Chapter1Loot.Drachmas == 40, "no other bout meanwhile, nothing paid");
            }
            yield return Wait(6f);
            float worst = 0f, gap = 0f; int n = 0;
            if (host) for (float t = 0f; t < 5f; t += Time.unscaledDeltaTime) { gap = Vector3.Distance(cal.F.transform.position, Other.Fighter.transform.position); worst = Mathf.Max(worst, gap); n++; yield return null; }
            else yield return Wait(5f);
            if (host) Check(L.BlowsSeen > 0 && worst < 6.5f, $"Calias fights him before my eyes: {L.BlowsSeen} blows seen, never more than {worst:0.0} m from him");
            yield return Shot("pelea");
            Vector3 cp = cal.F.transform.position;
            yield return Tell(NetSession.F(cp.x) + " " + NetSession.F(cp.z));
            cp = cal.F.transform.position;
            var o = otherFacts.Split(' '); if (host && o.Length > 1) { float d = new Vector2(NetSession.PF(o[0]) - cp.x, NetSession.PF(o[1]) - cp.z).magnitude; Log($"Calias {d:0.0} m from where his game had him 0.8 s before"); }
            if (!host) Spend(cal.F);
            yield return Until(() => host ? cal.Lost == 1 : !ThebesInnLife.Busy, 6f);
            Check(cal.Lost == 1 && cal.Won == 0, $"Calias lost one here too: won {cal.Won} lost {cal.Lost}");
            if (!host) Check(L.Last != null && L.Last.Won && Chapter1Loot.Drachmas == 50, $"won, paid 20: {Chapter1Loot.Drachmas} (50)"); else Check(Chapter1Loot.Drachmas == 40, "my purse the same");
            yield return Wait(5f);
            if (host) Check(L.Watched == null && !cal.F.KnockedOut && cal.F.Health.Normalized > 0.99f && !cal.F.Harmless, "Calias his own again");
            yield return Together("the first bout");

            // ---- the leader bets on a fight of two; the guest sees both
            if (host) Check(L.StartBet(0, 2, 0, 10), "the bet taken");
            yield return Until(() => host ? ThebesInnLife.Busy : L.Watched != null, 5f);
            int seen = L.BlowsSeen;
            yield return Wait(8f);
            if (!host) Check(L.Watched != null && L.Watched.A == 0 && L.Watched.B == 2 && L.BlowsSeen > seen, $"the two fight here: {L.BlowsSeen - seen} blows seen");
            yield return Shot("apuesta");
            yield return Together("two fight");
            if (host) Spend(L.Rivals[2].F);
            yield return Until(() => L.Rivals[0].Won == 1 || L.Rivals[2].Won == 1, 6f);
            Check(L.Rivals[0].Won + L.Rivals[2].Won == 1 && L.Rivals[0].Lost + L.Rivals[2].Lost == 1, "one won, one lost, in both");
            yield return Tell(L.Rivals[0].Won + " " + L.Rivals[2].Won);
            Check(otherFacts == L.Rivals[0].Won + " " + L.Rivals[2].Won, "the same one won: " + otherFacts);
            yield return Wait(5f);
            yield return Together("the bet");

            // ---- both begin one at the same moment: only one is fought, the other's money back
            Chapter1Loot.Drachmas = 40;
            yield return AtOnce();
            bool began = L.StartFight(host ? 0 : 3, 10);
            yield return Wait(1.5f);
            yield return Tell(ThebesInnLife.Busy ? "1" : "0");
            Check((otherFacts == "1") != ThebesInnLife.Busy, $"one bout only: begun={began}, mine on={ThebesInnLife.Busy}, his on={otherFacts}, called off {L.CalledOff}");
            Check(ThebesInnLife.Busy ? Chapter1Loot.Drachmas == 30 : Chapter1Loot.Drachmas == 40 && L.Watched != null, $"purse {Chapter1Loot.Drachmas}");
            if (ThebesInnLife.Busy) { yield return Wait(1f); Spend(L.Rivals[host ? 0 : 3].F); }
            yield return Until(() => !ThebesInnLife.Busy && L.Watched == null, 12f);
            yield return Wait(4f);
            yield return Together("begun at once");

            // ---- the guest's bout is on when word comes that the leader had begun his: his is called off
            if (!host) L.StartFight(1, 10);
            yield return Wait(1f);
            if (host) hooked.Send("TBPIT", "-1|0");
            yield return Wait(1.5f);
            if (!host) Check(!ThebesInnLife.Busy && L.CalledOff >= 1 && L.Watched != null && L.Watched.B == 0, $"called off: {L.CalledOff}");
            yield return Until(() => L.Watched == null, 12f);
            Check(L.Watched == null, "a bout nobody tells of any more is let go");
            yield return Together("called off");

            // ---- the scribe's seal won by the guest
            Check(!D.Has("seal"), "no seal yet");
            yield return Wait(1f);
            if (!host) { L.SealFight(); yield return Until(() => ThebesInnLife.Busy, 3f); yield return Wait(4f); Spend(L.Rivals[L.Champion].F); }
            yield return Same("the seal won in the pit", "seal");

            // ---- Atagino: the leader is asked in by the porter; both sell the names at once
            Chapter1Loot.Drachmas = 0;
            yield return Hour(1, 10f);
            ThebesDirector.Put(Me, By(MM.Porter, 3f)); yield return Wait(1.5f);
            if (host) At(By(MM.Porter))?.Invoke();
            yield return Same("asked in", "at_met");
            yield return Until(() => MM.Atagino.gameObject.activeSelf, 5f);
            Check(MM.Atagino.gameObject.activeSelf && MM.Hipias.gameObject.activeSelf && MM.Glauco.gameObject.activeSelf, "Atagino there; Hipias and Glauco still free");
            yield return Wait(12f);
            At(By(MM.Atagino))?.Invoke(); yield return Wait(0.5f);
            Log(ChoiceMenu.Instance.Describe()); yield return Shot("atagino");
            yield return Together("before Atagino");
            yield return AtOnce();
            ChoiceMenu.Instance.ChooseLabel("DARLE LOS NOMBRES");
            yield return Same("the names sold", "at_names");
            yield return Wait(8f);
            yield return Tell(Chapter1Loot.Drachmas.ToString());
            int.TryParse(otherFacts, out int his);
            Check(his + Chapter1Loot.Drachmas == 40, $"paid once: {Chapter1Loot.Drachmas} me, {his} him");
            Check(!MM.Hipias.gameObject.activeSelf && !MM.AmbushDue, "Hipias taken, nobody at the gate");
            // the guest sells the thief while the leader still has the old menu before him, with its refusal
            if (host) { D.DebugForget("at_names"); At(By(MM.Atagino))?.Invoke(); yield return Wait(0.4f); D.DebugFact("at_names"); Check(ChoiceMenu.Instance.Describe().Contains("NO SOY UN TRAIDOR"), "the old menu"); }
            yield return Together("the old menu");
            if (host) { ChoiceMenu.Instance.ChooseLabel("NO SOY UN TRAIDOR"); yield return Wait(6f); Check(!D.Has("at_refused"), "too late to refuse"); }
            else { At(By(MM.Atagino))?.Invoke(); yield return Choose("DARLE EL NOMBRE DEL LADRON"); }
            yield return Same("the thief sold", "at_thief");
            Check(!MM.Glauco.gameObject.activeSelf, "Glauco taken");

            // ---- out by the gate, no ambush
            yield return Hour(3, 6f);
            ThebesDirector.Put(Me, M["electra_in"] + Vector3.right * D.SlotOffset() * 1.2f); yield return Wait(1f);
            Check(MM.Ready && !MM.AmbushDue, $"ready={MM.Ready}, no ambush");
            yield return Together("the gate");
            if (!host) D.Act(MM.AmbushDue ? "ambush" : "exit");
            yield return Until(() => D == null || D.Leaving, 40f);
            Check(D != null && D.Leaving, "out of Thebes");
            yield return Until(() => Chapter3Main.Instance != null, 60f);
            Check(Chapter3Main.Instance != null && Chapter3Main.Instance.Has("ch2_left"), "on into chapter III");
            yield return Wait(host ? 3f : 1f);
        }

        bool keepUp = true;
        IEnumerator KeepUp() { while (true) { if (keepUp && Me != null && !Me.KnockedOut) Me.Health.Heal(200f); yield return null; } }
    }
}
