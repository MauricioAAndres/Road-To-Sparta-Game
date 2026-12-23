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
    /// "-ch2fighttest host|join": chapter II's two fights with two games. The raid won (the same Persians in both, a blow
    /// of the other player counts, he falls and stays down, is raised, falls again and is up when it is won); the raid
    /// lost (both down: both to the jail); the ambush called by the one who does not lead, the leader far away, won: both
    /// leave Thebes together.
    /// </summary>
    public class ThebesFightTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-ch2fighttest");
            if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<ThebesFightTest>() != null) return;
            var go = new GameObject("ThebesFightTest");
            DontDestroyOnLoad(go);
            go.AddComponent<ThebesFightTest>().host = args[i + 1] == "host";
        }

        bool host, over; int fails;
        static void Log(string s) => Debug.Log("[FIGHTTEST] " + s);
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        void Update() { if (!over && Time.unscaledTime > 270f) { over = true; Log("DONE FAIL timeout"); Application.Quit(1); } }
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
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_fight_" + (host ? "host_" : "join_") + name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        // both games go from one step to the next together
        int otherStep, step;
        NetSession hooked;
        void OnGame(int from, string type, string payload) { if (type == "TSTEP") int.TryParse(payload, out otherStep); }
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

        IEnumerator Run()
        {
            var ns = hooked = NetSession.Ensure();
            ns.GameMessage += OnGame;
            if (host) { Gladiator.Progression.ChapterSave.ClearTest(); Check(ns.Host(), "room made"); }
            else { yield return Wait(2f); ns.Join("127.0.0.1"); }
            yield return Until(() => LobbyYard.Here && Other != null && Other.Present, 60f);
            if (host) ns.StartArena(false, false, NetSession.ModeChapter2);
            yield return Until(() => D != null && MM != null && Me != null && Other != null && Other.Present, 90f);
            if (D == null || MM == null) { Check(false, "chapter II loaded"); yield break; }
            yield return Until(() => !D.InScene && D.Has("rope"), 5f);
            yield return Together("in chapter II");

            // ---- the raid, won
            foreach (var f in new[] { "rope", "tavern", "q_gate", "seal", "carter", "guardchange", "res_prisoner" }) D.Learn(f);
            ThebesWatch.Instance.Mode = ThebesWatch.GroupMode.Tavern; ThebesWatch.Instance.SeatGroup();
            yield return Until(() => !D.InScene, 30f);
            ThebesDirector.Put(Me, ThebesCity.Marks["tavern_in"] + Vector3.right * D.SlotOffset() * 1.2f);
            yield return Wait(1f);
            yield return Together("in the tavern");
            if (host) { Thebes.Day = 2; Thebes.Hour = 21.5f; }
            yield return Until(() => MM.Raiding, 15f);
            Check(MM.Raiding, "the raid begins");
            yield return Wait(1.5f);
            if (host) Check(MM.Foes.Count == 5, $"{MM.Foes.Count} Persians (expected 5: 4 and one for the companion)");
            else
            {
                Check(Copies == 9 && MM.Foes.Count == 0, $"{Copies} copies of the leader's fighters (expected 9: 5 Persians, Pantites and his 3), {MM.Foes.Count} of my own (0)");
                Check(GroupShown == 0 && CopiesOf(ThebesWatch.Instance.Group[0].DisplayName) == 1, $"one Pantites: {GroupShown} of my own group in sight (0)");
            }
            yield return Shot("asalto");
            // the other one strikes a Persian; the leader stays on his feet
            var na = NetArena.Instance;
            if (host)
            {
                int a0 = na.BotHitsApplied;
                for (float t = 0f; t < 25f && na.BotHitsApplied == a0; t += Time.deltaTime) { Me.Health.Heal(200f); foreach (var f in MM.Foes) if (f != null && f.IsAlive) f.Health.Heal(200f); yield return null; }
                Check(na.BotHitsApplied > a0, $"blows of the other player on my Persians: {na.BotHitsApplied - a0}");
            }
            else
            {
                var pc = Me.GetComponent<PlayerController>(); if (pc != null) pc.enabled = false;
                Me.SetSheathed(false, true);
                for (float t = 0f; t < 20f && na.BotHitsSent == 0; t += 1f)
                {
                    Me.Health.Heal(200f);
                    var foe = na.Rivals.Find(r => r != null && r.IsAlive);
                    if (foe != null)
                    {
                        Vector3 to = foe.transform.position - Me.transform.position; to.y = 0f;
                        ThebesDirector.Put(Me, foe.transform.position - to.normalized * 1.5f);
                        Me.transform.rotation = Quaternion.LookRotation(to.normalized); Me.SetFacing(to);
                        Me.TryAttack(AttackType.Light);
                    }
                    yield return Wait(1f);
                }
                Check(na.BotHitsSent > 0, $"blows on the copies told to the leader: {na.BotHitsSent}");
                if (pc != null) pc.enabled = true;
            }
            StartCoroutine(KeepUp());
            yield return Together("blows struck");
            // he falls: he stays down in both games, and the raid goes on
            keepUp = host;
            if (!host) Fall();
            yield return Wait(4.5f);
            if (host) { Check(Other.Fighter.KnockedOut && MM.InFight, $"the other one lies there 4.5 s later={Other.Fighter.KnockedOut}, the raid goes on={MM.InFight}"); }
            else Check(Al.Down && Me.KnockedOut && MM.InFight && !D.InScene, $"down={Al.Down} on the ground={Me.KnockedOut}, not sent away, the raid goes on={MM.InFight}");
            yield return Shot("caido");
            yield return Together("one down");
            if (host) ns.Send("TBREV", "2"); // (what holding E ten seconds beside him sends)
            yield return Wait(1.5f);
            if (host) Check(!Other.Fighter.KnockedOut, "raised: his copy is up"); else Check(!Al.Down && !Me.KnockedOut, $"raised: hp {Me.Health.Current:0}/{Me.Health.Max:0}");
            yield return Together("raised");
            if (!host) Fall();
            yield return Wait(1.5f);
            if (host) KillFoes();
            yield return Until(() => D.Has("raid_won"), 15f);
            keepUp = true;
            yield return Wait(0.7f);
            Check(D.Has("raid_won") && D.Has("clue_purse") && !MM.InFight, "the raid won, the purse found");
            Check(!Al.Down && !Me.KnockedOut && !Other.Fighter.KnockedOut, $"everybody up: down={Al.Down} copy down={Other.Fighter.KnockedOut}");
            Check(GroupShown == 4 && Copies == 0 && MM.Foes.Count == 0, $"Pantites and his 3 back in the tavern: {GroupShown} (4), copies left {Copies} (0)");
            yield return Shot("ganado");
            yield return Until(() => D.Has("q_traitor"), 40f);
            Check(D.Has("q_traitor"), "the traitor to be found");
            yield return Together("after the raid");

            // ---- the raid, lost: both down, both to the jail
            foreach (var f in new[] { "raid", "raid_won", "clue_purse", "q_traitor" }) D.DebugForget(f);
            yield return Wait(0.5f);
            yield return Together("again");
            if (host) D.Act("raid");
            yield return Until(() => MM.InFight, 10f);
            yield return Wait(1.5f);
            keepUp = false;
            int jail0 = D.Jailed;
            Fall();
            yield return Until(() => D.Jailed > jail0, 15f);
            Check(D.Jailed == jail0 + 1 && !D.Has("raid_won") && MM.RaidsLost == 1, $"the raid lost: jailed {D.Jailed - jail0} (1), raids lost {MM.RaidsLost} (1)");
            yield return Until(() => !D.InScene, 20f);
            Check(!Al.Down && !Me.KnockedOut && Me.Health.Normalized > 0.9f && Copies == 0, $"out of the jail on my feet, hp {Me.Health.Current:0}, copies {Copies}");
            keepUp = true;
            yield return Together("out of the jail");

            // ---- the ambush: called by the one who does not lead, the leader in the tavern
            if (host) { Thebes.Day = 3; Thebes.Hour = 6f; ThebesDirector.Put(Me, ThebesCity.Marks["tavern_in"]); }
            else ThebesDirector.Put(Me, ThebesCity.Marks["electra_in"]);
            yield return Wait(3f);
            Check(MM.AmbushDue, "the ambush awaits");
            yield return Together("the gate");
            if (!host) D.Act("ambush");
            yield return Until(() => MM.InFight, 10f);
            yield return Wait(2f);
            float gate = Vector3.Distance(Me.transform.position, ThebesCity.Marks["electra_in"]);
            Check(MM.InFight && gate < 14f, $"the ambush: {gate:0} m from the gate");
            if (host) Check(MM.Foes.Count == 7, $"{MM.Foes.Count} Persians (expected 7)");
            else Check(Copies - CopiesOf("Guardia tebano") == 12 && !MM.Fanocles.gameObject.activeSelf && CopiesOf(MM.Fanocles.DisplayName) == 1, $"{Copies} copies (expected 12 and the roused guards of the city: 7 Persians, Pantites's 4, Fanocles): {string.Join(", ", System.Array.ConvertAll(FindObjectsByType<RemoteFighter>(), r => r.PlayerId + " " + r.Fighter.DisplayName + (r.Fighter.IsAlive ? "" : " (dead)")))}; Fanocles's own shown={MM.Fanocles.gameObject.activeSelf}");
            yield return Shot("emboscada");
            yield return Together("fighting at the gate");
            Chapter1Loot.Drachmas = host ? 33 : 57; if (host) KillFoes();
            yield return Until(() => D == null || D.Leaving, 20f);
            Check(D != null && D.Leaving && D.Has("ambush_done") && !D.Has("alfeo_dead"), "won: out of Thebes together");
            // and straight on over Cithaeron, the whole party
            yield return Until(() => Chapter3Main.Instance != null && Me != null && Other != null && Other.Present, 60f);
            Check(Chapter3Main.Instance != null && Chapter3Main.Instance.Has("ch2_ambush_done") && Chapter3Main.Instance.Has("ch2_res_prisoner") && Chapter1Loot.Drachmas == (host ? 33 : 57), "in chapter III, with what was done in Thebes");
            yield return Wait(2f); float apart = Vector3.Distance(Me.transform.position, Other.transform.position); Check(apart < 7f, $"beside the other: {apart:0.0} m, {Chapter1Loot.Drachmas} drachmas");
            yield return Wait(host ? 3f : 1f);
        }

        bool keepUp = true;
        IEnumerator KeepUp() { while (true) { if (keepUp && Me != null && !Me.KnockedOut) Me.Health.Heal(200f); yield return null; } }
    }
}
