using System.Collections;
using System.IO;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// Two-process test of the waiting room: "-roomtest host" and "-roomtest join" (on this machine, 127.0.0.1).
    /// The leader makes a VERSUS by rounds, names team A, gives it a colour, goes into it; the other goes into B.
    /// Starting with somebody unplaced is refused; then LISTO and the other's LISTO start the game at once; back in
    /// the room, LISTO alone starts it when the 30 seconds are up. Lines start with "[ROOMTEST]".
    /// </summary>
    public class RoomAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-roomtest");
            if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<RoomAutoTest>() != null) return;
            var go = new GameObject("RoomAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<RoomAutoTest>().host = args[i + 1] == "host";
        }

        bool host;
        int fails;
        static void Log(string s) => Debug.Log("[ROOMTEST] " + s);
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_room_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        IEnumerator Start()
        {
            yield return Wait(2f);
            yield return host ? Host() : Join();
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(1f);
            Application.Quit(fails == 0 ? 0 : 1);
        }

        IEnumerator Host()
        {
            var ns = NetSession.Ensure();
            Check(ns.Host(), "room made");
            WaitingRoom.Show();
            yield return Until(() => ns.Players.Count >= 2, 60f);
            Check(ns.Players.Count == 2, "the other player came in");
            ns.SetRoom(r => { r.Mode = RoomSettings.Versus; r.Kind = RoomSettings.Rounds; r.Target = 2; r.TeamNames[0] = "LEONES"; r.TeamColors[0] = 6; });
            ns.SetTeam(ns.LocalId, 0);
            yield return Wait(1f);
            Check(ns.Room.ByTeams && ns.Room.TeamNames[0] == "LEONES" && ns.Room.TeamColors[0] == 6, "versus by rounds, team A LEONES in yellow");
            // the other is not placed yet: no start
            if (ns.Players.Exists(p => p.Team < 0)) { ns.SetReady(true); Check(!ns.CountingDown, "refused while somebody has no team: " + ns.StartBlocker()); }
            yield return Until(() => ns.Players.TrueForAll(p => p.Team >= 0), 30f);
            Check(ns.StartBlocker() == null, "everybody placed");
            yield return Wait(1f);
            yield return Shot("host_equipos");
            ns.SetReady(true);
            Check(ns.CountingDown, "LISTO: the 30 seconds started");
            yield return Wait(0.5f);
            yield return Shot("host_cuenta");
            float t0 = Time.unscaledTime;
            yield return Until(() => ns.Phase == NetSession.PhaseArena, 40f);
            Check(ns.Phase == NetSession.PhaseArena && Time.unscaledTime - t0 < 20f, $"everybody ready: started at once ({Time.unscaledTime - t0:0.0} s)");
            Check(!WaitingRoom.Open, "the room closed");
            yield return Wait(8f);
            var me = Gladiator.Arena.ArenaCamera.Instance != null ? Gladiator.Arena.ArenaCamera.Instance.Player : null;
            Check(me != null, "in the arena");
            yield return Shot("host_arena");

            // round two: back to the room, LISTO alone, the 30 seconds run out
            ns.BackToLobby();
            yield return Until(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == TitleScreen.TitleScene, 20f);
            yield return Wait(3f);
            WaitingRoom.Show();
            yield return Wait(1f);
            Check(ns.StartBlocker() == null, "teams kept after the game");
            ns.SetReady(true);
            t0 = Time.unscaledTime;
            yield return Until(() => ns.Phase == NetSession.PhaseArena, 45f);
            float took = Time.unscaledTime - t0;
            Check(ns.Phase == NetSession.PhaseArena && took >= NetSession.ReadyWait - 1f, $"the other not ready: started when the time was up ({took:0.0} s)");
            yield return Wait(6f);
            ns.Leave();
        }

        IEnumerator Join()
        {
            var ns = NetSession.Ensure();
            yield return Wait(2f);
            ns.Join("127.0.0.1");
            yield return Until(() => ns.LocalId > 0, 30f);
            Check(ns.LocalId > 0, "joined the room");
            WaitingRoom.Show();
            yield return Until(() => ns.Room.ByTeams && ns.Room.TeamNames[0] == "LEONES", 30f);
            Check(ns.Room.TeamNames[0] == "LEONES", "sees the leader's choices");
            yield return Wait(2f);
            ns.SetTeam(ns.LocalId, 1);
            yield return Until(() => ns.Local != null && ns.Local.Team == 1, 10f);
            Check(ns.Local != null && ns.Local.Team == 1, "went into team B");
            yield return Until(() => ns.CountingDown, 30f);
            Check(ns.CountingDown, "sees the countdown");
            yield return Wait(0.5f);
            yield return Shot("join_cuenta");
            ns.SetReady(true);
            yield return Until(() => ns.Phase == NetSession.PhaseArena, 40f);
            Check(ns.Phase == NetSession.PhaseArena, "the game started");
            yield return Wait(8f);
            yield return Shot("join_arena");
            yield return Until(() => ns.Phase == NetSession.PhaseLobby, 30f);
            Check(ns.Phase == NetSession.PhaseLobby, "back in the room");
            yield return Until(() => ns.Phase == NetSession.PhaseArena, 60f);
            Check(ns.Phase == NetSession.PhaseArena, "the second game started without our LISTO");
            yield return Until(() => !ns.Active, 30f);
        }
    }
}

namespace Gladiator.Net
{
    /// <summary>
    /// Two-process test of the online versus: "-versustest host" and "-versustest join".
    /// 1) By rounds in the pass closed at both ends, first to 2: the other falls twice, team A wins 2-0.
    /// 2) By kills, everybody for himself, in the arena, first to 2: the leader brings the other down twice, the
    ///    other comes back on his feet each time, the leader wins. Lines start with "[VSTEST]".
    /// </summary>
    public class VersusAutoTest : UnityEngine.MonoBehaviour
    {
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-versustest");
            if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<VersusAutoTest>() != null) return;
            var go = new UnityEngine.GameObject("VersusAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<VersusAutoTest>().host = args[i + 1] == "host";
        }

        bool host;
        int fails;
        static void Log(string s) => UnityEngine.Debug.Log("[VSTEST] " + s);
        void Update() { if (UnityEngine.Time.unscaledTime > 400f) { Log("DONE FAIL timeout"); enabled = false; UnityEngine.Application.Quit(1); } } // a broken step must not hang the test
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        static System.Collections.IEnumerator Wait(float s) { for (float t = 0f; t < s; t += UnityEngine.Time.unscaledDeltaTime) yield return null; }
        static System.Collections.IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += UnityEngine.Time.unscaledDeltaTime) yield return null; }
        static Gladiator.Combat.Fighter Me => Gladiator.Arena.ArenaCamera.Instance != null ? Gladiator.Arena.ArenaCamera.Instance.Player : null;
        static bool InArena(NetSession ns) => ns.Phase == NetSession.PhaseArena && NetArena.Instance != null && Me != null;

        System.Collections.IEnumerator Shot(string name)
        {
            yield return new UnityEngine.WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(UnityEngine.Application.dataPath), "autotest_versus_" + name + ".png");
            var tex = UnityEngine.ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        System.Collections.IEnumerator Start()
        {
            yield return Wait(2f);
            yield return host ? Host() : Join();
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(1f);
            UnityEngine.Application.Quit(fails == 0 ? 0 : 1);
        }

        System.Collections.IEnumerator Host()
        {
            var ns = NetSession.Ensure();
            ns.Host();
            yield return Until(() => ns.Players.Count >= 2, 60f);
            Check(ns.Players.Count == 2, "the other came in");
            // ---- 1) by rounds, in the pass
            ns.SetRoom(r => { r.Mode = RoomSettings.Versus; r.Kind = RoomSettings.Rounds; r.Target = 2; r.Map = RoomSettings.MapPass; r.TeamNames[0] = "LEONES"; });
            ns.SetTeam(ns.LocalId, 0);
            yield return Until(() => ns.StartBlocker() == null, 30f);
            ns.SetReady(true);
            yield return Until(() => InArena(ns), 40f);
            yield return Wait(2f);
            Check(UnityEngine.GameObject.Find("VersusRockfalls") != null, "the pass, closed at both ends");
            Check(Me.transform.position.x < 0f, $"team A starts in the west ({Me.transform.position.x:0.0})");
            yield return Shot("pase_ronda1");
            yield return Until(() => ns.RoundWins[0] >= 1, 30f);
            Check(ns.RoundWins[0] == 1 && ns.RoundWins[1] == 0, "round 1 to team A");
            yield return Until(() => ns.Round == 2 && InArena(ns), 30f);
            yield return Wait(1f);
            Check(ns.Round == 2 && Me.IsAlive, "round 2: everybody back on their feet");
            yield return Until(() => NetArena.Instance != null && NetArena.Instance.Ended, 40f);
            string w = NetArena.Instance != null ? NetArena.Instance.Winner : "";
            Check(w.Contains("LEONES") && ns.RoundWins[0] == 2, "the match to team A, 2-0: '" + w + "'");
            yield return Shot("pase_final");
            yield return Until(() => ns.Phase == NetSession.PhaseLobby, 30f);
            yield return Wait(3f);
            Check(ns.Phase == NetSession.PhaseLobby, "back in the room");

            // ---- 2) by kills, everybody for himself, in the arena
            ns.SetRoom(r => { r.Kind = RoomSettings.DeathmatchSolo; r.Target = 2; r.Map = RoomSettings.MapArena; });
            ns.SetReady(true);
            yield return Until(() => InArena(ns), 50f);
            yield return Wait(2f);
            Check(UnityEngine.GameObject.Find("VersusRockfalls") == null, "the arena this time");
            yield return Until(() => ns.Local.Kills >= 1, 30f);
            Check(ns.Local.Kills == 1, "a kill for the leader");
            yield return Wait(1f);
            yield return Shot("bajas_1");
            yield return Until(() => NetArena.Instance != null && NetArena.Instance.Ended, 40f);
            w = NetArena.Instance != null ? NetArena.Instance.Winner : "";
            Check(ns.Local.Kills == 2 && w.Contains("2 BAJAS"), "the leader reaches 2: '" + w + "'");
            yield return Wait(2f);
            ns.Leave();
        }

        System.Collections.IEnumerator Join()
        {
            var ns = NetSession.Ensure();
            yield return Wait(2f);
            ns.Join("127.0.0.1");
            yield return Until(() => ns.LocalId > 0, 30f);
            yield return Until(() => ns.Room.TeamNames[0] == "LEONES", 30f);
            ns.SetTeam(ns.LocalId, 1);
            yield return Until(() => ns.CountingDown, 30f);
            ns.SetReady(true);
            for (int round = 1; round <= 2; round++)
            {
                yield return Until(() => InArena(ns) && ns.Round == round, 40f);
                yield return Wait(3f);
                if (round == 1) Check(Me.transform.position.x > 0f, $"team B starts in the east ({Me.transform.position.x:0.0})");
                Me.Health.TakeDamage(9999f); // the leader's blow, as it lands in this game
                Log("fell in round " + round);
                if (round == 1)
                {
                    yield return Until(() => ns.RoundWins[0] == 1, 15f);
                    yield return Wait(0.5f);
                    yield return Shot("pase_entre_rondas");
                }
            }
            yield return Until(() => NetArena.Instance != null && NetArena.Instance.Ended, 30f);
            Check(NetArena.Instance != null && NetArena.Instance.Winner.Contains("LEONES"), "sees team A win");
            yield return Until(() => ns.Phase == NetSession.PhaseLobby, 30f);
            yield return Until(() => InArena(ns), 80f);
            Check(ns.VersusKills, "a match by kills");
            yield return Wait(3f);
            for (int k = 1; k <= 2; k++)
            {
                var hostCopy = NetAvatars.Instance != null ? NetAvatars.Instance.Remote(1) : null;
                Me.ReceiveHit(hostCopy != null ? hostCopy.Fighter : null, 9999f, Gladiator.Combat.AttackType.Heavy, UnityEngine.Vector3.forward);
                yield return Wait(0.5f);
                Check(Me.IsAlive && Me.KnockedOut, "down, not dead (" + k + ")");
                if (k == 2) break;
                yield return Wait(NetArena.RespawnSeconds + 1f);
                Check(NetArena.Instance.Respawns == 1 && Me.Health.Normalized > 0.99f && !Me.KnockedOut, "back on his feet, whole");
                yield return Shot("bajas_reaparece");
            }
            yield return Until(() => NetArena.Instance != null && NetArena.Instance.Ended, 20f);
            Check(NetArena.Instance != null && NetArena.Instance.Ended, "the match is over: '" + (NetArena.Instance != null ? NetArena.Instance.Winner : "") + "'");
            yield return Until(() => !ns.Active, 30f);
        }
    }
}

namespace Gladiator.Net
{
    /// <summary>
    /// Two-process test of the endless waves: "-wavetest host" and "-wavetest join". OLEADAS in the pass closed at
    /// both ends; the host brings each wave down at once up to the ninth (waves 5-8 again, grown), checking the
    /// soldiers, archers and champions of each; then both players fall and the match ends at that wave. "[WVTEST]".
    /// </summary>
    public class WavesAutoTest : UnityEngine.MonoBehaviour
    {
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-wavetest");
            if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<WavesAutoTest>() != null) return;
            var go = new UnityEngine.GameObject("WavesAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<WavesAutoTest>().host = args[i + 1] == "host";
        }

        bool host;
        int fails;
        const int LastWave = 9;
        static void Log(string s) => UnityEngine.Debug.Log("[WVTEST] " + s);
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        void Update() { if (UnityEngine.Time.unscaledTime > 420f) { Log("DONE FAIL timeout"); enabled = false; UnityEngine.Application.Quit(1); } }
        static System.Collections.IEnumerator Wait(float s) { for (float t = 0f; t < s; t += UnityEngine.Time.unscaledDeltaTime) yield return null; }
        static System.Collections.IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += UnityEngine.Time.unscaledDeltaTime) yield return null; }
        static Gladiator.Combat.Fighter Me => Gladiator.Arena.ArenaCamera.Instance != null ? Gladiator.Arena.ArenaCamera.Instance.Player : null;
        static bool InArena(NetSession ns) => ns.Phase == NetSession.PhaseArena && NetArena.Instance != null && Me != null;

        System.Collections.IEnumerator Shot(string name)
        {
            yield return new UnityEngine.WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(UnityEngine.Application.dataPath), "autotest_waves_" + name + ".png");
            var tex = UnityEngine.ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        System.Collections.IEnumerator Start()
        {
            yield return Wait(2f);
            if (host)
            {
                // the plan for one player, as the room promised it
                var sb = new System.Text.StringBuilder("PLAN 1p:");
                for (int w = 1; w <= 13; w++) { var p = Gladiator.Arena.VersusField.WavePlan(w); sb.Append($" {w}={p.soldiers}s/{p.archers}a/{p.bosses}c"); }
                Log(sb.ToString());
                var p5 = Gladiator.Arena.VersusField.WavePlan(5); var p6 = Gladiator.Arena.VersusField.WavePlan(6);
                var p8 = Gladiator.Arena.VersusField.WavePlan(8); var p9 = Gladiator.Arena.VersusField.WavePlan(9);
                Check(Gladiator.Arena.VersusField.WavePlan(1).soldiers == 1 && Gladiator.Arena.VersusField.WavePlan(4).soldiers == 6, "waves 1-4: 1, 2, 4, 6");
                Check(p5 == (7, 3, 0) && p6 == (0, 0, 1) && p8 == (6, 4, 2), "wave 5: 7+3 archers, 6: a champion, 8: 6+4 archers+2 champions");
                Check(p9 == (9, 4, 1), "wave 9: wave 5 grown (+2 soldiers, +1 archer, +1 champion)");
                Check(Gladiator.Arena.VersusField.WavePlan(200).soldiers == Gladiator.Arena.VersusField.MaxSoldiers, "a limit to it");
            }
            yield return host ? Host() : Join();
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(1f);
            UnityEngine.Application.Quit(fails == 0 ? 0 : 1);
        }

        System.Collections.IEnumerator Host()
        {
            var ns = NetSession.Ensure();
            ns.Host();
            yield return Until(() => ns.Players.Count >= 2, 60f);
            ns.SetRoom(r => { r.Mode = RoomSettings.Waves; r.Map = RoomSettings.MapPass; });
            yield return Wait(1f);
            ns.SetReady(true);
            yield return Until(() => InArena(ns), 40f);
            yield return Wait(3f);
            var na = NetArena.Instance;
            Check(UnityEngine.GameObject.Find("VersusRockfalls") != null && Me.transform.position.x < -5f, $"the pass, the players at the west end ({Me.transform.position.x:0.0})");
            for (int w = 1; w <= LastWave; w++)
            {
                yield return Until(() => na.Wave == w && na.Rivals.Exists(f => f.IsAlive), 20f);
                yield return Wait(0.5f);
                var plan = Gladiator.Arena.VersusField.WavePlan(w, 2);
                var alive = na.Rivals.FindAll(f => f.IsAlive);
                int archers = alive.FindAll(f => f.ActiveStats.IsBow).Count, champs = alive.FindAll(f => f.DisplayName.Contains("Campeon")).Count;
                Check(alive.Count == plan.soldiers + plan.archers + plan.bosses && archers == plan.archers && champs == plan.bosses,
                      $"wave {w}: {alive.Count} rivals, {archers} archers, {champs} champions (expected {plan.soldiers}+{plan.archers}+{plan.bosses})");
                if (w == 5 || w == 8) yield return Shot("oleada" + w);
                if (w == 5) yield return Wait(4f); // the other game counts its copies meanwhile
                if (w == LastWave) break;
                na.DebugKillAllBots();
            }
            yield return Wait(1f);
            Me.Health.TakeDamage(99999f);
            yield return Until(() => na.Ended, 30f);
            Check(na.Ended && na.Winner.Contains("OLEADA " + LastWave), "both fell: '" + na.Winner + "'");
            yield return Shot("final");
            yield return Wait(2f);
            ns.Leave();
        }

        System.Collections.IEnumerator Join()
        {
            var ns = NetSession.Ensure();
            yield return Wait(2f);
            ns.Join("127.0.0.1");
            yield return Until(() => ns.LocalId > 0, 30f);
            yield return Until(() => ns.CountingDown, 40f);
            ns.SetReady(true);
            yield return Until(() => InArena(ns), 40f);
            Check(Gladiator.Arena.VersusField.Endless(ns), "endless waves");
            var na = NetArena.Instance;
            yield return Until(() => na.Wave >= 5, 120f);
            yield return Wait(1f);
            var copies = na.Rivals.FindAll(f => f.IsAlive);
            var plan = Gladiator.Arena.VersusField.WavePlan(5, 2);
            Check(copies.Count == plan.soldiers + plan.archers && copies.FindAll(f => f.ActiveStats.IsBow).Count == plan.archers,
                  $"wave 5 here too: {copies.Count} copies, {copies.FindAll(f => f.ActiveStats.IsBow).Count} with a bow");
            yield return Until(() => na.Wave >= LastWave, 120f);
            yield return Wait(3f);
            Me.Health.TakeDamage(99999f);
            yield return Until(() => na.Ended, 30f);
            Check(na.Ended && na.Winner.Contains("OLEADA " + LastWave), "sees the end: '" + na.Winner + "'");
            yield return Until(() => !ns.Active, 30f);
        }
    }
}
