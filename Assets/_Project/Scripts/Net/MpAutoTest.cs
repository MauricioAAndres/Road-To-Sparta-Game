using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// Two-process multiplayer smoke test. Run one copy with "-mptest host" and another with "-mptest join":
    /// the host creates the room, waits for the other, starts the shared ludus, watches the other gladiator move and
    /// attack, then kicks them. The client finds the game on the network, joins by 127.0.0.1, walks, attacks, jumps
    /// and taunts, and waits to be kicked. Both log "[MPTEST] ..." lines, take a screenshot and quit.
    /// </summary>
    public class MpAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-mptest");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("MpAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<MpAutoTest>().role = args[i + 1];
        }

        string role;

        IEnumerator Start()
        {
            yield return role == "ch1host" ? Ch1Host() : role == "ch1join" ? Ch1Join() : role == "duohost" ? DuoHost() : role == "duojoin" ? DuoJoin() : role == "host" ? HostFlow() : JoinFlow();
            Log("DONE");
            yield return Wait(0.5f);
            Application.Quit();
        }

        static void Log(string s) { Debug.Log("[MPTEST] " + s); }

        static IEnumerator Wait(float s)
        {
            for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null;
        }

        static IEnumerator Until(System.Func<bool> cond, float max)
        {
            for (float t = 0f; t < max && !cond(); t += Time.unscaledDeltaTime) yield return null;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        static string Roster(NetSession ns) => string.Join(",", ns.Players.Select(p => p.Id + ":" + p.G.Name + (p.Host ? "(host)" : "")));

        // ------------------------------------------------------------------ chapter I together
        static Gladiator.Arena.Chapter1Foes.Group Group(string id)
        {
            var F = Gladiator.Arena.Chapter1Foes.Instance;
            if (F != null) foreach (var g in F.Groups) if (g.Id == id) return g;
            return null;
        }
        static Vector3 Ground(Vector3 v, float up = 0.3f) => new Vector3(v.x, Gladiator.Arena.Chapter1Land.HeightAt(v.x, v.z) + up, v.z);

        /// <summary>"-mptest ch1host": opens the room, starts chapter I for both, goes to the bandits' camp (its enemies
        /// come, and go to the other game) and waits for the other player to go down into the cave (its wolves come
        /// for him, in this game).</summary>
        IEnumerator Ch1Host()
        {
            yield return Wait(2f);
            var ns = NetSession.Ensure();
            bool ok = ns.Host();
            Log($"HOST ok={ok}");
            yield return Until(() => ns.Players.Count >= 2, 60f);
            Log($"ROSTER n={ns.Players.Count} [{Roster(ns)}]");
            if (ns.Players.Count < 2) yield break;
            yield return Wait(1f);
            ns.StartArena(false, false, NetSession.ModeChapter1);
            yield return Until(() => Gladiator.Arena.Chapter1Director.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 90f);
            var nav = NetAvatars.Instance;
            if (Gladiator.Arena.Chapter1Director.Instance == null || nav == null || nav.RemoteCount < 1) { Log("FAIL chapter I not loaded together"); yield break; }
            var me = nav.Local;
            var pc = me.GetComponent<PlayerController>(); if (pc != null) pc.enabled = false;
            yield return Wait(4f);
            var other = nav.Remotes.First();
            Log($"CH1 host: chapter active={Gladiator.Arena.Chapter1.Active} mode={ns.ArenaMode} me at {me.transform.position} the other at {other.Fighter.transform.position} unkillable={me.Health.Unkillable} camp men={Gladiator.Arena.Chapter1Things.Instance?.Folk.Count}");
            yield return Shot("mp_ch1_host_campamento");
            var M = Gladiator.Arena.Chapter1Places.Marks;
            Vector3 bc = M["bandits"], dir = new Vector3(Mathf.Sin(60f * Mathf.Deg2Rad), 0f, Mathf.Cos(60f * Mathf.Deg2Rad));
            Gladiator.Arena.Chapter1Director.Put(me, Ground(bc + dir * 80f));
            yield return Wait(4f);
            var gate = Group("bandit_gate"); var camp = Group("bandit_camp");
            Log($"CH1 host: the bandits came gate={(gate != null ? gate.Foes.Count : 0)} camp={(camp != null ? camp.Foes.Count : 0)}; rivals the others are told of {NetArena.Instance?.Rivals.Count}");
            yield return Shot("mp_ch1_host_bandidos");
            // the side quests are the party's: the hunters ask here, the other one learns it
            var Qh = Gladiator.Arena.Chapter1Quests.Instance;
            Qh?.Set("q_hunter");
            Log($"CH1 host: quests here: facts [{Qh?.Facts()}]");
            // the other goes down into the cave: its wolves come for him (this game runs them)
            yield return Until(() => Group("pack") != null, 120f);
            var pack = Group("pack");
            Log($"CH1 host: the cave's wolves came for the other player={pack != null} ({(pack != null ? pack.Foes.Count : 0)}), ground kept round the others={Gladiator.Arena.Chapter1Land.Instance?.Others.Count} the other at {other.Fighter.transform.position}");
            yield return Until(() => pack != null && pack.Awake, 30f);
            Log($"CH1 host: the pack awake={pack?.Awake} (the other player is near them)");
            // the other one goes down among the wolves: raise him (as holding E over him for 10 s does)
            var cdir = Gladiator.Arena.Chapter1Director.Instance;
            yield return Until(() => cdir != null && cdir.IsDown(other.PlayerId), 60f);
            Log($"CH1 host: the other player is down={cdir != null && cdir.IsDown(other.PlayerId)}");
            yield return Wait(2f);
            ns.Send("C1REV", other.PlayerId.ToString());
            yield return Wait(30f);
            Log($"CH1 host: rivals now {NetArena.Instance?.Rivals.Count}");
            var Qe = Gladiator.Arena.Chapter1Quests.Instance;
            Log($"CH1 host: quests: the other one went into the cave cave_in={Qe?.Has("cave_in")} (expected True) hunter stage {Qe?.Stage("hunter")} (expected 2) facts [{Qe?.Facts()}]");
            // what each one wears and carries, seen by the other: the host puts on the Mycenaean helmet and the wolf's
            // pelt and carries the head; the other one put on a leather breastplate
            var T = Gladiator.Arena.Chapter1Things.Instance;
            Gladiator.Arena.Chapter1Loot.Dress(me, new List<string> { "casco_micenico", "piel_lobo" });
            T?.TestTook(false, true);
            Qe?.Set("head_found");
            yield return Wait(1f);
            Log($"CH1 host: wears {Gladiator.Arena.Chapter1Things.ArmorKey(Gladiator.Arena.Chapter1Loot.Worn(me))} carrying {T?.Carrying} (expected head)");
            yield return Until(() => Gladiator.Arena.Chapter1Things.ArmorKey(Gladiator.Arena.Chapter1Loot.Worn(other.Fighter)) == "pectoral_cuero", 60f);
            Log($"CH1 host: the other one's copy wears '{Gladiator.Arena.Chapter1Things.ArmorKey(Gladiator.Arena.Chapter1Loot.Worn(other.Fighter))}' (expected pectoral_cuero) carries shown={T?.RemoteCarryShown(other) != null} (expected False)");
            yield return Wait(25f);
        }

        // ------------------------------------------------------------------ companions against each other, and one horse for two
        /// <summary>"-mptest duohost": chapter I together; strikes the other player with friendly fire off (nothing),
        /// then on (it hurts him), accepts his duel and wins it (he does not die, his health comes back); then claims a
        /// horse and rides it with the other one on the croup.</summary>
        IEnumerator DuoHost()
        {
            yield return Wait(2f);
            var ns = NetSession.Ensure();
            Log($"HOST ok={ns.Host()}");
            yield return Until(() => ns.Players.Count >= 2, 60f);
            if (ns.Players.Count < 2) { Log("FAIL nobody came"); yield break; }
            yield return Wait(1f);
            ns.StartArena(false, false, NetSession.ModeChapter1);
            yield return Until(() => Gladiator.Arena.Chapter1Director.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 90f);
            var nav = NetAvatars.Instance;
            if (nav == null || nav.RemoteCount < 1) { Log("FAIL chapter I not loaded together"); yield break; }
            var me = nav.Local;
            var pc = me.GetComponent<PlayerController>(); if (pc != null) pc.enabled = false;
            var other = nav.Remotes.First();
            var spot = Ground(Gladiator.Arena.Chapter1Places.Spot("camp") + new Vector3(0f, 0f, -40f));
            Gladiator.Arena.Chapter1Director.Put(me, spot);
            me.SetFacing(Vector3.forward);
            yield return Until(() => (other.Fighter.transform.position - me.transform.position).magnitude < 2.6f, 60f);
            Log($"DUO host: the other one is beside me {(other.Fighter.transform.position - me.transform.position).magnitude:0.0} m, weapon {(me.CurrentWeapon != null ? me.CurrentWeapon.Stats.Name : "none")}");
            me.SetSheathed(false, true);
            IEnumerator Strike(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    Vector3 to = other.Fighter.transform.position - me.transform.position; to.y = 0f;
                    if (to.magnitude > 2.2f) { Gladiator.Arena.Chapter1Director.Put(me, other.Fighter.transform.position - to.normalized * 1.6f); to = other.Fighter.transform.position - me.transform.position; to.y = 0f; }
                    me.transform.rotation = Quaternion.LookRotation(to.normalized); me.SetFacing(to);
                    me.TryAttack(AttackType.Light);
                    yield return Wait(1.1f);
                }
            }
            var arena = NetArena.Instance;
            int sent0 = arena != null ? arena.HitsSent : 0;
            yield return Strike(3);
            Log($"DUO host: friendly fire off: blows sent to him {(arena != null ? arena.HitsSent : 0) - sent0} (expected 0)");
            NetDuel.Instance.SetFriendlyFire(true);
            yield return Wait(4f);
            sent0 = arena != null ? arena.HitsSent : 0;
            yield return Strike(3);
            Log($"DUO host: friendly fire on: blows sent to him {(arena != null ? arena.HitsSent : 0) - sent0} (expected > 0); his health as he tells it {other.Fighter.Health.Current:0}/{other.Fighter.Health.Max:0}");
            yield return Wait(2f);
            NetDuel.Instance.SetFriendlyFire(false);
            // his challenge: accepted, and fought until it is over
            yield return Until(() => NetDuel.Instance.ChallengeFrom > 0, 40f);
            Log($"DUO host: challenged by {NetDuel.Instance.ChallengeFrom} (expected {other.PlayerId})");
            NetDuel.Instance.Accept();
            Log($"DUO host: duelling={NetDuel.Instance.Foe == other.PlayerId} my health {me.Health.Current:0}/{me.Health.Max:0} (full) unkillable={me.Health.Unkillable}");
            yield return Wait(4f);
            float t0 = Time.time;
            while (NetDuel.Instance.Foe > 0 && Time.time - t0 < 90f) yield return Strike(1);
            Log($"DUO host: the duel is over in {Time.time - t0:0} s: '{NetDuel.Instance.LastResult}' (expected HAS GANADO); unkillable now={me.Health.Unkillable} his copy alive={other.Fighter.IsAlive} (expected True)");
            yield return Shot("mp_duo_host_duelo");
            // one horse, two on it: I claim it and take the reins, he gets up behind
            var h = HorseRide.Nearest(me.transform.position, 400f, 1e6f);
            if (h == null) { Log("FAIL no horse"); yield break; }
            // (the horse stays where it stands: it is in the same place in the other game)
            Vector3 hp = h.transform.position;
            h.Claim(me, NetSession.TeamColors[0], true);
            Gladiator.Arena.Chapter1Director.Put(me, hp - Vector3.Cross(Vector3.up, h.Forward) * 1.3f + Vector3.up * 0.3f);
            yield return Wait(0.5f);
            Log($"DUO host: mounted my claimed horse={me.TryMount(h)}");
            yield return Until(() => h.Passenger != null, 40f);
            Log($"DUO host: the other one on the croup here={(h.Passenger == other.Fighter)} (expected True)");
            for (float t = 0f; t < 3f; t += Time.deltaTime) { me.Move(h.Forward); yield return null; }
            me.Move(Vector3.zero);
            Vector3 seat = h.transform.position - h.Forward * HorseRide.PillionBehind;
            Log($"DUO host: after a gallop the other one is {(other.Fighter.transform.position - seat).magnitude:0.00} m from the croup, still on={(h.Passenger == other.Fighter)}");
            yield return Wait(1f);
            yield return Shot("mp_duo_host_caballo");
            yield return Wait(10f);
        }

        /// <summary>"-mptest duojoin": the other side of <see cref="DuoHost"/>.</summary>
        IEnumerator DuoJoin()
        {
            yield return Wait(3f);
            var ns = NetSession.Ensure();
            ns.Join("127.0.0.1");
            yield return Until(() => ns.LocalId > 0 || !ns.Active, 10f);
            yield return Until(() => Gladiator.Arena.Chapter1Director.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 120f);
            var nav = NetAvatars.Instance;
            if (nav == null || nav.RemoteCount < 1) { Log("FAIL chapter I not loaded"); yield break; }
            var me = nav.Local;
            var pc = me.GetComponent<PlayerController>(); if (pc != null) pc.enabled = false;
            var host = nav.Remotes.First();
            yield return Wait(8f); // the host goes to his place
            Vector3 hpos = host.Fighter.transform.position;
            Gladiator.Arena.Chapter1Director.Put(me, Ground(hpos + Vector3.forward * 1.5f));
            me.SetFacing(Vector3.back);
            float hp0 = me.Health.Current;
            yield return Until(() => NetDuel.FriendlyFire, 60f);
            float hpA = me.Health.Current;
            Log($"DUO client: friendly fire off: my health {hp0:0} -> {hpA:0} (expected the same)");
            yield return Until(() => !NetDuel.FriendlyFire, 60f);
            float hpB = me.Health.Current;
            Log($"DUO client: friendly fire on: my health {hpA:0} -> {hpB:0} (expected less) alive={me.IsAlive}");
            // a duel: challenged, he accepts; he wins; nobody dies and my health comes back
            Gladiator.Arena.Chapter1Director.Put(me, Ground(host.Fighter.transform.position + Vector3.forward * 1.5f));
            NetDuel.Instance.Challenge(host.PlayerId);
            yield return Until(() => NetDuel.Instance.Foe > 0, 30f);
            Log($"DUO client: duel accepted={NetDuel.Instance.Foe == host.PlayerId} my health {me.Health.Current:0}/{me.Health.Max:0} (full)");
            float low = me.Health.Current;
            for (float t = 0f; t < 100f && NetDuel.Instance.Foe > 0; t += Time.unscaledDeltaTime) { low = Mathf.Min(low, me.Health.Current); yield return null; }
            yield return Wait(0.5f);
            Log($"DUO client: duel over: '{NetDuel.Instance.LastResult}' (expected HAS PERDIDO); lowest health {low:0}; alive={me.IsAlive} (expected True) health now {me.Health.Current:0} (expected {hpB:0}, as before) unkillable={me.Health.Unkillable}");
            yield return Shot("mp_duo_client_duelo");
            // up behind the host on his horse
            yield return Until(() => host.Fighter.Mounted != null, 40f);
            yield return Wait(1.5f);
            var h = host.Fighter.Mounted;
            Log($"DUO client: the host's horse claimed by him here={(h != null && h.Owner == host.Fighter)} cloth={(h != null && h.transform.Find("ClaimCloth") != null)} (expected True True); I may not take its reins={(h != null && h.CanDrive(me))} (expected False)");
            if (h == null) yield break;
            Gladiator.Arena.Chapter1Director.Put(me, h.transform.position + Vector3.Cross(Vector3.up, h.Forward) * 1.3f + Vector3.up * 0.3f);
            yield return Wait(0.5f);
            bool up = me.TryMount(h);
            yield return Wait(1f);
            Log($"DUO client: up on the croup={up} pillion={me.Pillion} (expected True True)");
            yield return Wait(4f);
            Vector3 seat = h.transform.position - h.Forward * HorseRide.PillionBehind;
            Log($"DUO client: after his gallop I am {(me.transform.position - seat).magnitude:0.00} m from the croup, still on={me.Mounted == h}");
            yield return Shot("mp_duo_client_caballo");
            yield return Wait(8f);
        }

        /// <summary>"-mptest ch1join": joins, sees the camp, the host's bandits as copies, goes down into the cave and
        /// meets the wolves the host's game makes for him; goes down hurt and gets up again.</summary>
        IEnumerator Ch1Join()
        {
            yield return Wait(3f);
            var ns = NetSession.Ensure();
            ns.Join("127.0.0.1");
            yield return Until(() => ns.LocalId > 0 || !ns.Active, 10f);
            Log($"WELCOME id={ns.LocalId}");
            yield return Until(() => Gladiator.Arena.Chapter1Director.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 120f);
            var nav = NetAvatars.Instance;
            if (Gladiator.Arena.Chapter1Director.Instance == null || nav == null) { Log("FAIL chapter I not loaded"); yield break; }
            var me = nav.Local;
            var pc = me.GetComponent<PlayerController>(); if (pc != null) pc.enabled = false;
            yield return Wait(3f);
            Log($"CH1 client: chapter active={Gladiator.Arena.Chapter1.Active} me at {me.transform.position} host at {nav.Remotes.First().Fighter.transform.position} unkillable={me.Health.Unkillable} things={Gladiator.Arena.Chapter1Places.Things.Count} camp men={Gladiator.Arena.Chapter1Things.Instance?.Folk.Count} foes made here={Gladiator.Arena.Chapter1Foes.Instance?.Groups.Count} (expected 0: the host makes them)");
            yield return Shot("mp_ch1_client_campamento");
            yield return Wait(10f);
            int rivals = NetArena.Instance != null ? NetArena.Instance.Rivals.Count : -1;
            Log($"CH1 client: copies of the host's enemies {rivals} (expected 10: the bandits)");
            // down into the cave
            var M = Gladiator.Arena.Chapter1Places.Marks;
            Gladiator.Arena.Chapter1Director.Put(me, M["cave_out"] + Vector3.up * 0.2f);
            yield return Wait(1f);
            Vector3 door = M["cave_door"] + Vector3.forward * 2f;
            for (float t = 0f; t < 6f && Gladiator.Arena.Chapter1Foes.Inside == null; t += Time.deltaTime) { Vector3 d = door - me.transform.position; d.y = 0f; me.Move(d.normalized); me.SetFacing(d); yield return null; }
            me.Move(Vector3.zero);
            yield return Wait(2f);
            Log($"CH1 client: inside={Gladiator.Arena.Chapter1Foes.Inside} at {me.transform.position}");
            var Qc = Gladiator.Arena.Chapter1Quests.Instance;
            yield return Wait(1f);
            Log($"CH1 client: quests: from the host q_hunter={Qc?.Has("q_hunter")} bandits_seen={Qc?.Has("bandits_seen")} (expected True, True), hunter stage {Qc?.Stage("hunter")} (expected 2), line '{Qc?.Line.Replace("\n", " / ")}'; facts [{Qc?.Facts()}]");
            float hp0 = me.Health.Current;
            // into the den
            Vector3 den = M["pack"] + Vector3.back * 5f;
            for (float t = 0f; t < 6f; t += Time.deltaTime) { Vector3 d = den - me.transform.position; d.y = 0f; if (d.magnitude < 1f) break; me.Move(d.normalized); me.SetFacing(d); yield return null; }
            me.Move(Vector3.zero);
            int wolves = 0, alpha = 0;
            for (float t = 0f; t < 20f && wolves < 6; t += 0.5f)
            {
                yield return Wait(0.5f);
                wolves = 0; alpha = 0;
                foreach (var f in Object.FindObjectsByType<Gladiator.Arena.WolfBody>(FindObjectsSortMode.None)) { wolves++; if (f.Size > 1.2f) alpha++; }
            }
            Log($"CH1 client: wolves seen here {wolves} (expected 6) alpha {alpha} (expected 1)");
            yield return Wait(12f);
            var dir = Gladiator.Arena.Chapter1Director.Instance;
            Log($"CH1 client: after standing among the wolves hp {me.Health.Current:0}/{me.Health.Max:0} (was {hp0:0}) alive={me.IsAlive} downs={dir?.Downs} down now={dir?.Down}");
            yield return Shot("mp_ch1_client_cueva");
            yield return Until(() => dir != null && dir.Raised > 0, 40f);
            Log($"CH1 client: raised by the host={dir?.Raised > 0} hp {me.Health.Current:0}/{me.Health.Max:0} (expected about 30%) down={dir?.Down} knocked={me.KnockedOut}");
            // the armour and the head the host has on: his copy here shows them
            Gladiator.Arena.Chapter1Loot.Dress(me, new List<string> { "pectoral_cuero" });
            var T = Gladiator.Arena.Chapter1Things.Instance;
            var host = nav.Remotes.First();
            yield return Until(() => T != null && T.RemoteCarryShown(host) != null && Gladiator.Arena.Chapter1Things.ArmorKey(Gladiator.Arena.Chapter1Loot.Worn(host.Fighter)) == "casco_micenico,piel_lobo", 60f);
            Log($"CH1 client: the host's copy wears '{Gladiator.Arena.Chapter1Things.ArmorKey(Gladiator.Arena.Chapter1Loot.Worn(host.Fighter))}' (expected casco_micenico,piel_lobo) carries shown={T?.RemoteCarryShown(host) != null} (expected True) in its arms={host.Fighter.Hug != null}; me carrying {T?.Carrying ?? "nothing"} (expected nothing: he took it)");
            // go and look at him
            Vector3 hp = host.Fighter.transform.position, hf = host.Fighter.transform.forward;
            Gladiator.Arena.Chapter1Director.Put(me, Ground(hp + hf * 3f));
            me.SetFacing(-hf);
            yield return Wait(2.5f);
            var cam = Camera.main;
            if (cam != null) { cam.transform.position = hp + hf * 2.6f + Vector3.up * 1.7f; cam.transform.LookAt(hp + Vector3.up * 1.1f); }
            yield return Shot("mp_ch1_client_companero");
            yield return Wait(8f);
        }

        IEnumerator HostFlow()
        {
            yield return Wait(2f);
            var ns = NetSession.Ensure();
            bool ok = ns.Host();
            Log($"HOST ok={ok} port={ns.Port} ips={string.Join(",", NetSession.LocalAddresses())}");
            yield return Until(() => ns.Players.Count >= 2, 60f);
            Log($"ROSTER n={ns.Players.Count} [{Roster(ns)}]");
            if (ns.Players.Count < 2) yield break;
            Log("ADDRESSES [" + string.Join(" ; ", NetSession.AddressLines()) + "]");
            var pm = Gladiator.UI.PauseMenu.Instance;
            if (pm != null)
            {
                pm.Open();
                pm.ShowPage(Gladiator.UI.PauseMenu.Page.Lobby);
                yield return Wait(0.6f);
                yield return Shot("mp_host_sala");
                pm.Close();
            }
            yield return Wait(1f);
            ns.StartGame();
            yield return Until(() => NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 30f);
            var nav = NetAvatars.Instance;
            Log($"LUDUS inGame={ns.InGame} avatars={(nav != null ? nav.RemoteCount : -1)} local={(nav != null && nav.Local != null ? nav.Local.transform.position.ToString() : "?")}");
            if (nav == null || nav.RemoteCount < 1) yield break;
            int complaints0 = 0; // the partners' complaints before the client starts hitting them
            foreach (var n in Gladiator.Training.TrainingNPC.All) complaints0 += n.Complaints;
            yield return Wait(12f);
            var r = nav.Remotes.First();
            var rp = ns.Get(r.PlayerId);
            Log($"COLORS host={NetSession.ColorNames[ns.Local.Color]} client={(rp != null ? NetSession.ColorNames[rp.Color] : "?")}");
            yield return Shot("mp_host_ludus");
            Log($"REMOTE id={r.PlayerId} name={r.Fighter.DisplayName} received={r.StatesReceived} travelled={r.Travelled:0.00} " +
                $"states=[{string.Join(",", r.StatesSeen.OrderBy(x => x))}] weapon={(r.Fighter.CurrentWeapon != null ? r.Fighter.CurrentWeapon.Stats.Id : "none")}");
            // ---- ludus: the client hits a training partner and throws its rudis; we must see both
            int maxGhosts = 0;
            for (float t = 0f; t < 20f; t += Time.unscaledDeltaTime)
            {
                maxGhosts = Mathf.Max(maxGhosts, nav.GhostCount);
                int c = 0; foreach (var n in Gladiator.Training.TrainingNPC.All) c += n.Complaints;
                if (c > complaints0 && maxGhosts > 0) break;
                yield return null;
            }
            int complaints1 = 0; foreach (var n in Gladiator.Training.TrainingNPC.All) complaints1 += n.Complaints;
            Log($"SYNC partnerHitsSeen={complaints1 - complaints0} (expected >0) thrownCopiesSeen={maxGhosts} (expected >0)");
            yield return Shot("mp_host_lanzada");

            // ---- the town online: both walk in through the ludus' east door
            // the ludus is inside the town: already there
            yield return Until(() => Gladiator.Town.TownBootstrap.Instance != null && NetAvatars.Instance != null, 20f);
            var townH = Gladiator.Town.TownBootstrap.Instance;
            yield return Until(() => NetAvatars.Instance.Remotes.Any(x => x.Present), 30f);
            var simH = Gladiator.Town.TownSimulation.Instance;
            Log($"TOWN host seed={simH.Layout.Seed} netSeed={ns.TownSeed} hour={simH.Hour:0.00} seesClient={NetAvatars.Instance.Remotes.Any(x => x.Present)}");
            yield return Wait(2f);
            var doorH = townH.Houses.Find(hh => hh.Door != null).Door;
            doorH.Toggle(); Gladiator.Town.TownManager.SendDoor(doorH);
            Log($"TOWN host opened door of house {townH.Houses.Find(hh => hh.Door != null).Lot.Id}");
            // a cell gate of the jail, and lying on a bed: the client must see both
            townH.Guards.Suspended = true;
            var jailH = townH.Jail;
            if (jailH != null) { jailH.ExtraDoors[1].Toggle(); Gladiator.Town.TownManager.SendDoor(jailH.ExtraDoors[1]); }
            var bedHouseH = townH.Houses.Find(hh => !hh.Public && hh.Floor == 0 && hh.Furniture.Exists(f => f.Kind == Fighter.ActLie));
            var bedH = bedHouseH.Furniture.Find(f => f.Kind == Fighter.ActLie);
            bool lay = townH.GetComponent<Gladiator.Town.TownManager>().UseFurniture(bedH);
            yield return Wait(3.3f);
            {
                // in bed before the other player: the host cannot start the sleep yet
                var tm0 = townH.GetComponent<Gladiator.Town.TownManager>();
                tm0.BedCount(out int ly0, out int tot0);
                bool early = ly0 < tot0 && tm0.StartSleep(2);
                Log($"SLEEP host first in bed: lying={ly0}/{tot0} sleepStarts={early} (expected 1/2 and False) sleeping={tm0.Sleeping}");
            }
            yield return Wait(2.7f);
            Log($"TOWN host on the bed of house {bedHouseH.Lot.Id}: ok={lay} onFurniture={townH.Player.OnFurniture} offSpot={(townH.Player.transform.position - bedH.At.position).magnitude:0.00}m cellGateOpen={(jailH != null && jailH.ExtraDoors[1].IsOpen)}");
            yield return Shot("mp_host_pueblo");
            // sleeping online: not while the other player is up; once both are in bed the host picks the hours
            {
                var tmS = townH.GetComponent<Gladiator.Town.TownManager>();
                tmS.BedCount(out int ly, out int tot);
                bool alone = tmS.StartSleep(2);
                Log($"SLEEP host alone in bed: lying={ly}/{tot} sleepStarts={alone} (expected False)");
                yield return Until(() => { tmS.BedCount(out ly, out tot); return ly >= tot; }, 20f);
                float hS = simH.Hour; int dS = simH.Day;
                bool all = tmS.StartSleep(2);
                yield return Wait(0.5f);
                bool asleep = tmS.Sleeping;
                yield return Until(() => !tmS.Sleeping, 6f);
                Log($"SLEEP host with everybody in bed: lying={ly}/{tot} sleepStarts={all} (expected True) asleep={asleep} hours {hS:0.0}->{(simH.Day - dS) * 24f + simH.Hour:0.0} (expected +2) stillSleeping={tmS.Sleeping}");
            }
            townH.Player.StopActivity();
            yield return Wait(2.5f);
            // the host buys a house for sale and a bed for it: the client must see whose it is, and the bed
            var tmH = townH.GetComponent<Gladiator.Town.TownManager>();
            var saleH = townH.Houses.Find(hh => hh.Floor == 0 && hh.Lot.ForSale && !Gladiator.Town.HouseDeeds.Owns(townH.Layout.Seed, hh.Lot.Id));
            if (saleH != null)
            {
                var gmH = Gladiator.Core.GameManager.Instance;
                int moneyH = gmH.Profile.Denarii;
                gmH.Profile.AddDenarii(1000);
                bool boughtH = tmH.TryBuy(saleH), bedBought = tmH.BuyFurniture("bed");
                Log($"TOWN host bought house {saleH.Lot.Id}={boughtH} bed={bedBought}");
                yield return Wait(4f);
                Gladiator.Town.HouseDeeds.Remove(townH.Layout.Seed, saleH.Lot.Id);
                Gladiator.Town.HomeFurniture.Clear(townH.Layout.Seed, saleH.Lot.Id);
                gmH.Profile.AddDenarii(moneyH - gmH.Profile.Denarii);
            }

            // ---- MP2: online arena, everyone for himself, no upgrades
            ns.StartArena(false, false);
            yield return Until(() => NetArena.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 30f);
            var na = NetArena.Instance;
            var nav2 = NetAvatars.Instance;
            if (na == null || nav2 == null) { Log("ARENA NOT LOADED"); yield break; }
            var meA = nav2.Local;
            var pcA = meA.GetComponent<PlayerController>(); if (pcA != null) pcA.enabled = false; // the host stands and takes it
            var rivalA = nav2.Remotes.First();
            Log($"ARENA host team={meA.TeamId} hp={meA.Health.Current:0} rival={rivalA.Fighter.DisplayName} rivalTeam={rivalA.Fighter.TeamId} " +
                $"weapon={(meA.CurrentWeapon != null ? meA.CurrentWeapon.Stats.Id : "-")} pos={meA.transform.position}");
            yield return Wait(4f);
            Log($"HUD rivalBars={(Object.FindAnyObjectByType<Gladiator.UI.GameHUD>() != null ? Object.FindAnyObjectByType<Gladiator.UI.GameHUD>().EnemyBarCount : -1)} (expected 0: no rival bars)");
            yield return Shot("mp_host_arena");
            yield return Until(() => na.Ended, 60f);
            Log($"ARENA END winner='{na.Winner}' hostHp={meA.Health.Current:0} hostDead={na.IsDead(ns.LocalId)} hitsTaken={na.HitsTaken} rivalHpSeen={rivalA.Fighter.Health.Current:0}");
            yield return Wait(1f);
            yield return Shot("mp_host_final");
            yield return Until(() => NetArena.Instance == null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1 && ns.Phase == NetSession.PhaseLudus, 20f);
            Log($"BACK phase={ns.Phase} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            yield return Wait(2f);

            // ---- MP3: co-op against the host's bots, "double" (two rivals per player)
            ns.StartArena(false, false, NetSession.ModeWaves);
            yield return Until(() => NetArena.Instance != null && NetArena.Instance.Coop && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 30f);
            var nc = NetArena.Instance;
            if (nc == null) { Log("COOP NOT LOADED"); yield break; }
            var meC = NetAvatars.Instance.Local;
            var pcC = meC.GetComponent<PlayerController>(); if (pcC != null) pcC.enabled = false;
            var partnerC = NetAvatars.Instance.Remotes.First();
            Log($"COOP host bots={nc.Rivals.Count} (expected 2, wave 1 x1.5) myTeam={meC.TeamId} partnerTeam={partnerC.Fighter.TeamId}");
            yield return Wait(5f);
            yield return Shot("mp_host_coop");
            yield return Until(() => nc.Ended, 10f);
            int botsDown = nc.Rivals.Count(b => !b.IsAlive);
            Log($"COOP host after fight: ended={nc.Ended} botHitsFromClient={nc.BotHitsApplied} botsDown={botsDown} hostHp={meC.Health.Current:0} " +
                $"rivalsHp=[{string.Join(",", nc.Rivals.Select(b => b.Health.Current.ToString("0")))}]");
            // bring every wave down until the last one (the client must see each new wave)
            for (float t = 0f; t < 60f && !nc.Ended; t += 4f)
            {
                nc.DebugKillAllBots();
                yield return Wait(4f);
                Log($"COOP host wave={nc.Wave} rivals={nc.Rivals.Count}");
            }
            Log($"COOP END winner='{nc.Winner}' waves={nc.Wave} rivalsTotal={nc.Rivals.Count}");
            yield return Wait(1f);
            yield return Shot("mp_host_coop_final");
            yield return Until(() => NetArena.Instance == null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1 && ns.Phase == NetSession.PhaseLudus, 20f);
            Log($"BACK2 phase={ns.Phase}");
            nav = NetAvatars.Instance;
            r = nav.Remotes.First();
            yield return Wait(2f);

            ns.Kick(r.PlayerId);
            yield return Wait(1.5f);
            Log($"KICK roster={ns.Players.Count} avatars={nav.RemoteCount}");
            ns.Leave(true);
        }

        IEnumerator JoinFlow()
        {
            yield return Wait(3f);
            var ns = NetSession.Ensure();
            ns.StartBrowsing();
            yield return Wait(2.5f);
            var games = ns.FoundGames();
            Log($"DISCOVERY found={games.Count} [{string.Join(",", games.Select(g => g.HostName + "@" + g.Address + ":" + g.Port + " " + g.Count + "p"))}]");
            ns.StopBrowsing();
            ns.Join("127.0.0.1");
            yield return Until(() => ns.LocalId > 0 || !ns.Active, 10f);
            Log($"WELCOME id={ns.LocalId} active={ns.Active}");
            yield return Until(() => NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 30f);
            var nav = NetAvatars.Instance;
            Log($"LUDUS inGame={ns.InGame} avatars={(nav != null ? nav.RemoteCount : -1)} roster=[{Roster(ns)}]");
            if (nav == null || nav.RemoteCount < 1) yield break;
            yield return Wait(1f);

            var me = nav.Local;
            var host = nav.Remotes.First();
            var pc = me.GetComponent<PlayerController>();
            if (pc != null) pc.enabled = false;
            Vector3 start = me.transform.position;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime) { me.Move(Vector3.forward); me.SetFacing(Vector3.forward); yield return null; }
            me.Move(Vector3.zero);
            yield return Wait(0.3f);
            me.TryAttack(AttackType.Light);
            yield return Wait(1f);
            me.TryAttack(AttackType.Heavy);
            yield return Wait(1.3f);
            me.TryJump(Vector3.zero);
            yield return Wait(1.2f);
            me.TryTaunt(0);
            yield return Wait(1.2f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { me.Move(Vector3.right); yield return null; }
            me.Move(Vector3.zero);
            Log($"CLIENT moved={(me.transform.position - start).magnitude:0.00} hostAvatar={host.Fighter.DisplayName} received={host.StatesReceived}");
            yield return Shot("mp_client_ludus");
            ns.SetColor(1); // verde

            // hit a training partner (the host must see it) and throw the rudis (the host must see it fly)
            var partner = Gladiator.Training.TrainingNPC.All.Count > 0 ? Gladiator.Training.TrainingNPC.All[0] : null;
            if (partner != null)
            {
                Vector3 pp = partner.Fighter.transform.position;
                Vector3 from = pp - partner.Fighter.transform.forward * 1.2f;
                me.Controller.enabled = false; me.transform.position = from + Vector3.up * 0.05f; me.Controller.enabled = true;
                me.SetFacing(pp - from);
                me.transform.rotation = Quaternion.LookRotation(new Vector3(pp.x - from.x, 0f, pp.z - from.z));
                yield return Wait(0.4f);
                for (int i = 0; i < 3; i++) { me.SetFacing(partner.Fighter.transform.position - me.transform.position); me.TryAttack(AttackType.Light); yield return Wait(0.7f); }
                Log($"CLIENT hit partner {partner.DisplayName} complaints={partner.Complaints}");
            }
            yield return Wait(0.5f);
            bool threw = me.TryThrow();
            Log($"CLIENT threw={threw}");
            yield return Wait(2f);

            // the town online: go in; the host is there too; same seed and clock; the host's door opens here too
            yield return Wait(3f);
            // the ludus is inside the town: already there
            yield return Until(() => Gladiator.Town.TownBootstrap.Instance != null && NetAvatars.Instance != null, 20f);
            var townC = Gladiator.Town.TownBootstrap.Instance;
            yield return Until(() => NetAvatars.Instance.Remotes.Any(x => x.Present), 30f);
            var simC = Gladiator.Town.TownSimulation.Instance;
            Log($"TOWN client seed={simC.Layout.Seed} netSeed={ns.TownSeed} hour={simC.Hour:0.00} seesHost={NetAvatars.Instance.Remotes.Any(x => x.Present)}");
            yield return Until(() => townC.Houses.Find(hh => hh.Door != null).Door.IsOpen, 15f);
            Log($"TOWN client sees door of house {townC.Houses.Find(hh => hh.Door != null).Lot.Id} open={townC.Houses.Find(hh => hh.Door != null).Door.IsOpen} (expected True) hour={simC.Hour:0.00}");
            // the host lies on a bed and opens a cell of the jail: seen here too, on the bed (not on the floor next to it)
            var bedHouseC = townC.Houses.Find(hh => !hh.Public && hh.Floor == 0 && hh.Furniture.Exists(f => f.Kind == Fighter.ActLie));
            var bedC = bedHouseC.Furniture.Find(f => f.Kind == Fighter.ActLie);
            RemoteFighter hostC = null;
            yield return Until(() => (hostC = NetAvatars.Instance.Remotes.FirstOrDefault(x => x.Present && x.Fighter != null && x.Fighter.OnFurniture)) != null, 15f);
            yield return Wait(1.5f);
            var jailC = townC.Jail;
            bool mat = GameObject.Find("ActivityProps") is GameObject apg && apg.transform.childCount > 0;
            Log($"TOWN client sees host on the bed: onFurniture={(hostC != null)} (expected True) kind={(hostC != null ? hostC.Fighter.ActivityKind : -1)} " +
                $"offSpot={(hostC != null ? (hostC.Fighter.transform.position - bedC.At.position).magnitude : -1f):0.00}m (expected ~0) matOnTheFloor={mat} (expected False) " +
                $"cellGateOpen={(jailC != null && jailC.ExtraDoors[1].IsOpen)} (expected True)");
            if (hostC != null)
            {
                var camC = townC.Cam;
                for (float t = 0f; t < 0.8f; t += Time.deltaTime) { camC.FocusOverride = bedC.At.position + Vector3.up * 0.3f; camC.Distance = 4f; camC.Pitch = 50f; yield return null; }
            }
            yield return Shot("mp_client_pueblo");
            {
                var spN = Gladiator.Town.CitizenSpawner.Instance;
                yield return new WaitForSeconds(1.5f);
                Log($"NPCSYNC guest's townsfolk following the host's={(spN != null ? spN.FollowingHost : -1)} of {(spN != null ? spN.ActiveCount : -1)} bodies (expected more than 0)");
            }
            if (townC.Cam != null) townC.Cam.FocusOverride = null;
            // sleeping online: the guest gets into a bed and waits; the host decides, both sleep and wake together
            {
                var tmS = townC.GetComponent<Gladiator.Town.TownManager>();
                townC.PutInInfirmaryBed(out _);
                yield return Until(() => Gladiator.Town.TownManager.InBed(townC.Player), 6f);
                yield return Wait(0.3f);
                tmS.BedCount(out int lyC, out int totC);
                bool ownChoice = tmS.StartSleep(5);
                float hC = simC.Hour; int dC = simC.Day; float hpC = townC.Player.Health.Current;
                townC.Player.Health.TakeDamage(townC.Player.Health.Current - townC.Player.Health.Max * 0.5f);
                yield return Until(() => tmS.Sleeping, 20f);
                bool put = tmS.Sleeping;
                float tSl = Time.time;
                yield return Until(() => !tmS.Sleeping, 8f);
                yield return Wait(0.6f);
                Log($"SLEEP guest in bed: lying={lyC}/{totC} own choice starts it={ownChoice} (expected False); put to sleep by the host={put} (expected True) for {Time.time - tSl - 0.6f:0.0} s " +
                    $"hours {hC:0.0}->{(simC.Day - dC) * 24f + simC.Hour:0.0} (expected about +2) health {townC.Player.Health.Normalized:0.00} (expected about 0.70) awake={!tmS.Sleeping}");
                townC.Player.Health.Heal(townC.Player.Health.Max);
                if (townC.Player.InActivity) townC.Player.StopActivity();
            }
            yield return Until(() => hostC == null || !hostC.Fighter.InActivity, 10f);
            Log($"TOWN client: host got up={(hostC == null || !hostC.Fighter.InActivity)} ccOn={(hostC != null && hostC.Fighter.Controller.enabled)}");
            yield return Until(() => townC.OtherOwners.Count > 0, 15f);
            foreach (var kv in townC.OtherOwners)
            {
                var hC = townC.HouseOfLot(kv.Key);
                Log($"TOWN client sees house {kv.Key} owned by '{kv.Value}' saleSignHidden={(hC != null && hC.SaleSign != null && !hC.SaleSign.activeSelf)} bedInside={(hC != null && hC.Furniture.Exists(f => f.Kind == Fighter.ActLie))} (expected True) " +
                    $"canBuyIt={townC.GetComponent<Gladiator.Town.TownManager>().TryBuy(hC)} (expected False)");
            }

            // MP2: the host starts the online arena; fight the host until the match ends
            yield return Until(() => NetArena.Instance != null && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 45f);
            var na = NetArena.Instance;
            var navA = NetAvatars.Instance;
            if (na == null || navA == null) { Log("ARENA NOT LOADED"); yield break; }
            var meA = navA.Local;
            var pcA = meA.GetComponent<PlayerController>(); if (pcA != null) pcA.enabled = false;
            var hostA = navA.Remotes.First();
            Log($"ARENA client team={meA.TeamId} hp={meA.Health.Current:0} rival={hostA.Fighter.DisplayName} rivalTeam={hostA.Fighter.TeamId}");
            yield return Wait(1.5f);
            float swing = 0f;
            for (float t = 0f; t < 50f && !na.Ended; t += Time.deltaTime)
            {
                Vector3 to = hostA.transform.position - meA.transform.position; to.y = 0f;
                if (to.magnitude > 1.4f) meA.Move(to.normalized);
                else
                {
                    meA.Move(Vector3.zero);
                    meA.SetFacing(to);
                    if ((swing -= Time.deltaTime) <= 0f) { meA.TryAttack(AttackType.Light); swing = 0.75f; }
                }
                yield return null;
            }
            meA.Move(Vector3.zero);
            yield return Wait(0.5f);
            Log($"ARENA END winner='{na.Winner}' hitsSent={na.HitsSent} hostHpSeen={hostA.Fighter.Health.Current:0} hostDeadSeen={!hostA.Fighter.IsAlive} hostRagdoll={hostA.Fighter.Ragdolled} ragdolls={Ragdoll.Activations} myHp={meA.Health.Current:0}");
            yield return Shot("mp_client_final");
            yield return Until(() => NetArena.Instance == null && ns.Phase == NetSession.PhaseLudus && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 20f);
            Log($"BACK phase={ns.Phase} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");

            // MP3: co-op against the host's bots: hit the nearest rival copy until the match ends
            yield return Until(() => NetArena.Instance != null && NetArena.Instance.Coop && NetAvatars.Instance != null, 45f);
            var nc = NetArena.Instance;
            if (nc == null) { Log("COOP NOT LOADED"); yield break; }
            var meC = NetAvatars.Instance.Local;
            var pcC = meC.GetComponent<PlayerController>(); if (pcC != null) pcC.enabled = false;
            yield return Until(() => nc.Rivals.Count >= 2, 10f);
            Log($"COOP client copies={nc.Rivals.Count} (expected 2) myTeam={meC.TeamId}");
            float swingC = 0f;
            for (float t = 0f; t < 90f && !nc.Ended; t += Time.deltaTime)
            {
                Fighter tgt = null; float best = 1e9f;
                foreach (var b in nc.Rivals) { if (!b.IsAlive) continue; float d = (b.transform.position - meC.transform.position).sqrMagnitude; if (d < best) { best = d; tgt = b; } }
                if (tgt == null || !meC.IsAlive) { meC.Move(Vector3.zero); yield return null; continue; }
                Vector3 to = tgt.transform.position - meC.transform.position; to.y = 0f;
                if (to.magnitude > 1.4f) meC.Move(to.normalized);
                else { meC.Move(Vector3.zero); meC.SetFacing(to); if ((swingC -= Time.deltaTime) <= 0f) { meC.TryAttack(AttackType.Light); swingC = 0.75f; } }
                if (t > 6f && t < 6.05f) yield return Shot("mp_client_coop");
                yield return null;
            }
            meC.Move(Vector3.zero);
            Log($"COOP client END winner='{nc.Winner}' wave={nc.Wave} copies={nc.Rivals.Count} statesReceived={nc.BotStatesReceived} botHitsSent={nc.BotHitsSent} hitsTakenFromBots={nc.HitsTaken} " +
                $"myHp={meC.Health.Current:0} copiesHp=[{string.Join(",", nc.Rivals.Select(b => b.Health.Current.ToString("0")))}] copiesMoved={nc.Rivals.Count(b => b.GetComponent<RemoteFighter>().Travelled > 0.5f)}");
            yield return Shot("mp_client_coop_final");
            yield return Until(() => NetArena.Instance == null && ns.Phase == NetSession.PhaseLudus && NetAvatars.Instance != null && NetAvatars.Instance.RemoteCount >= 1, 25f);
            Log($"BACK2 phase={ns.Phase}");
            nav = NetAvatars.Instance;
            yield return Until(() => !ns.Active, 30f);
            yield return Wait(0.5f);
            Log($"KICKED active={ns.Active} notice='{ns.LastNotice}' avatars={nav.RemoteCount}");

            yield return Wait(2.5f); // the host has closed its room by now
            // Joining failures must say why.
            ns.Join("127.0.0.1:7790"); // nobody listens there
            yield return Until(() => !ns.Active, 10f);
            Log($"FAIL refused notice='{ns.LastNotice}' help='{ns.LastHelp}'");
            var mine = NetSession.LocalAddresses();
            if (mine.Count > 0)
            {
                ns.Join(mine[0]);
                yield return Until(() => !ns.Active, 10f);
                Log($"FAIL own-ip notice='{ns.LastNotice}'");
            }
            ns.Join("192.168.250.77"); // a LAN address of another network: nobody answers
            yield return Until(() => !ns.Active, 12f);
            Log($"FAIL lan notice='{ns.LastNotice}' help='{ns.LastHelp}'");
            var pm = Gladiator.UI.PauseMenu.Instance;
            if (pm != null)
            {
                pm.Open();
                pm.ShowPage(Gladiator.UI.PauseMenu.Page.Multi);
                yield return Wait(0.6f);
                yield return Shot("mp_client_ayuda");
                pm.Close();
            }
        }
    }
}
