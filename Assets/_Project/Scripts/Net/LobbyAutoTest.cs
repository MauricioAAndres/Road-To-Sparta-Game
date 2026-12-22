using System.Collections;
using System.IO;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// Two-process test of the room's yard: "-lobbytest host" and "-lobbytest join". Both come into the yard with their
    /// own character and see each other; the leader walks, sits, takes a shield; the other sees it; a duel with real
    /// blows until one loses (nobody dies); LISTO at the gate starts the game; back in the yard after it; the leader
    /// closes the room and both are at the title. Lines start with "[YARDTEST]".
    /// </summary>
    public class LobbyAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-lobbytest"); bool g = i < 0;
            if (g) i = System.Array.IndexOf(args, "-yardgames");
            if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<LobbyAutoTest>() != null) return;
            var go = new GameObject("LobbyAutoTest");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<LobbyAutoTest>(); t.host = args[i + 1] == "host"; t.games = g;
        }

        /// <summary>"-yardgames host|join": the four games of the yard instead (the post, the weights, the throws, the arm-wrestling),
        /// each played by the leader and seen by the other, who then sees his records; two pull against each other, then
        /// the leader against the strong man.</summary>
        bool games;
        bool host;
        int fails;
        static void Log(string s) => Debug.Log("[YARDTEST] " + s);
        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }
        void Update() { if (Time.unscaledTime > 260f) { Log("DONE FAIL timeout"); enabled = false; Application.Quit(1); } }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += Time.unscaledDeltaTime) yield return null; }
        static Fighter Me => LobbyYard.Here ? LobbyYard.Instance.Player : null;
        static RemoteFighter Other(int id) => NetAvatars.Instance != null ? NetAvatars.Instance.Remote(id) : null;
        static string Scene => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_yard_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        static void Put(Vector3 at, Vector3 face)
        {
            var f = Me; f.Controller.enabled = false;
            f.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.LookRotation(face));
            f.Controller.enabled = true; f.SetFacing(face);
        }

        /// <summary>Walks there on his own legs (the player's hand off).</summary>
        IEnumerator Walk(Vector3 to)
        {
            var c = Me.GetComponent<PlayerController>(); c.enabled = false;
            for (float t = 0f; t < 8f && Me != null; t += Time.deltaTime)
            {
                Vector3 d = to - Me.transform.position; d.y = 0f;
                if (d.magnitude < 0.25f) break;
                Me.Move(d.normalized); Me.SetFacing(d); yield return null;
            }
            if (Me != null) { Me.Move(Vector3.zero); c.enabled = true; }
        }

        IEnumerator Start()
        {
            yield return Wait(2f);
            yield return games ? (host ? GamesHost() : GamesJoin()) : host ? Host() : Join();
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(1f);
            Application.Quit(fails == 0 ? 0 : 1);
        }

        IEnumerator Host()
        {
            var ns = NetSession.Ensure();
            // by the menu, as a player does
            PauseMenu.Instance.OpenMultiplayer(); yield return Wait(1f);
            PauseMenu.Instance.HostGame();
            Check(ns.IsHost, "room made from the menu");
            yield return Until(() => LobbyYard.Here, 20f);
            yield return Wait(0.5f);
            Check(!PauseMenu.Instance.IsOpen && !TitleScreen.Open && !WaitingRoom.Open, "no menu left over it");
            Check(LobbyYard.Here && Me != null && !GameInputPaused, "the leader is in the yard");
            Check(Me.DisplayName == Gladiator.Core.GameManager.Ensure().Profile.Name, "with his own character: " + Me.DisplayName);
            yield return Until(() => Other(2) != null && Other(2).Present, 60f);
            Check(Other(2) != null && Other(2).Present, "sees the other in the yard");
            yield return Wait(1f);
            yield return Shot("host_llegada");
            yield return Walk(new Vector3(3.2f, 0f, -1.5f));
            // the bench by the fire, by its own prompt
            var y = LobbyYard.Instance;
            Vector3 fire = new Vector3(6.2f, 0f, 3.4f), o = new Vector3(-1f, 0f, -1f).normalized;
            Put(fire + o * 3.1f + Vector3.Cross(Vector3.up, o) * 0.48f, -o);
            yield return Wait(0.6f);
            Check(y.Prompt.Contains("SENTARSE"), "at the bench: '" + y.Prompt + "'");
            y.DebugUse();
            yield return Until(() => Me.InActivity, 3f);
            Check(Me.InActivity, "sat down");
            yield return Wait(4f);
            yield return Shot("host_banco");
            Check(y.Prompt == "LEVANTARSE", "'" + y.Prompt + "'");
            y.DebugUse();
            yield return Until(() => !Me.InActivity, 6f);
            foreach (var (at, face, want) in new[] { (new Vector3(-3.5f, 0f, 9.3f), Vector3.forward, "BEBER"), (new Vector3(4.6f, 0f, 8.2f), Vector3.forward, "LA MESA"), (new Vector3(0f, 0f, 9f), Vector3.forward, "HACEN"), (new Vector3(-6.5f, 0f, 4.5f), Vector3.left, "PALUS"), (new Vector3(-8f, 0f, 9.2f), Vector3.forward, "ESCUDO") })
            {
                Put(at, face); yield return Wait(0.5f);
                Check(y.Prompt.Contains(want == "HACEN" ? "LISTO" : want), "at " + at + ": '" + y.Prompt + "'");
            }
            y.DebugUse(); yield return Wait(0.5f);
            Check(Me.EquippedShield != null, "took a wooden shield");
            y.DebugUse(); yield return Wait(0.5f);
            Check(Me.EquippedShield == null, "left it");
            // the table: the room's choices
            Put(new Vector3(4.6f, 0f, 8.2f), Vector3.forward); yield return Wait(0.5f);
            y.DebugUse(); yield return Wait(0.6f);
            Check(WaitingRoom.Open, "the table opens the room's choices");
            yield return Shot("host_mesa");
            WaitingRoom.Instance.Close(false);
            yield return Wait(0.3f);
            Check(!WaitingRoom.Open && LobbyYard.Here && !GameInputPaused, "closed: back in the yard");
            // no duel: a blow does nothing
            var foe = Other(2);
            Put(foe.transform.position + Vector3.left * 1.2f, Vector3.right); yield return Wait(0.6f);
            Check(y.Prompt.Contains("RETAR"), "beside him: '" + y.Prompt + "'");
            Me.TryAttack(AttackType.Light); yield return Wait(1.2f);
            Check(y.HitsSent == 0, "no duel, no blows");
            y.DebugUse();
            yield return Until(() => NetDuel.InDuel, 15f);
            Check(NetDuel.InDuel, "the duel is on");
            float t0 = Time.unscaledTime; bool shot = false;
            while (NetDuel.InDuel && Time.unscaledTime - t0 < 70f)
            {
                Vector3 d = foe.transform.position - Me.transform.position; d.y = 0f;
                Me.SetFacing(d);
                if (d.magnitude > 1.6f) Me.Move(d.normalized); else { Me.Move(Vector3.zero); Me.TryAttack(AttackType.Light); }
                if (!shot && y.HitsSent >= 2) { shot = true; yield return Shot("host_duelo"); }
                yield return null;
            }
            Check(y.HitsSent > 0 && NetDuel.Instance.LastResult.Contains("GANADO"), $"won it with {y.HitsSent} blows: '{NetDuel.Instance.LastResult}'");
            Check(Me.IsAlive, "alive");
            yield return Wait(3f);
            // LISTO at the gate
            ns.SetRoom(r => { r.Mode = RoomSettings.Waves; r.Map = RoomSettings.MapArena; });
            Put(new Vector3(0f, 0f, 9f), Vector3.forward); yield return Wait(0.5f);
            y.DebugUse();
            Check(ns.CountingDown, "LISTO at the gate: the countdown");
            yield return Until(() => Scene == "Arena", 40f);
            Check(Scene == "Arena" && ns.Phase == NetSession.PhaseArena, "the game started");
            yield return Wait(6f);
            ns.BackToLobby();
            yield return Until(() => LobbyYard.Here && Other(2) != null && Other(2).Present, 30f);
            Check(LobbyYard.Here && Other(2) != null && Other(2).Present, "after it, together in the yard again");
            yield return Wait(3f);
            yield return Shot("host_vuelta");
            ns.Leave();
            yield return Until(() => Scene == TitleScreen.TitleScene, 25f);
            Check(Scene == TitleScreen.TitleScene, "the room closed: the title");
            yield return Wait(3f);
        }

        static Gladiator.Training.TrainingMinigame Station(string id)
        {
            foreach (var s in FindObjectsByType<Gladiator.Training.TrainingMinigame>(FindObjectsSortMode.None)) if (s.Id == id) return s;
            return null;
        }

        IEnumerator GamesHost()
        {
            var ns = NetSession.Ensure();
            ns.Host();
            yield return Until(() => LobbyYard.Here && Other(2) != null && Other(2).Present, 60f);
            Check(Other(2) != null && Other(2).Present, "both in the yard");
            yield return Wait(1.5f);
            var y = LobbyYard.Instance;
            var gm = Gladiator.Core.GameManager.Ensure();
            int str = gm.Profile.Strength, res = gm.Profile.Resistance, agi = gm.Profile.Agility;
            Gladiator.Training.TrainingMinigame.AutoPlay = true;
            foreach (string id in new[] { "palus", "pesas", "esquiva" })
            {
                var st = Station(id);
                Put(st.InteractPoint, st.PlayerFacing); yield return Wait(0.5f);
                Check(y.Prompt.StartsWith(st.Title), "at the station: '" + y.Prompt + "'");
                y.DebugUse(); yield return Wait(1f);
                Check(Gladiator.Training.TrainingMinigame.PlayerRunning == st, "playing " + id);
                yield return Wait(id == "esquiva" ? 9f : 5f);
                yield return Shot("juego_" + id);
                if (id == "esquiva") st.StopRequested = true;
                yield return Until(() => Gladiator.Training.TrainingMinigame.PlayerRunning == null, 40f);
                yield return Wait(0.6f);
                float b = y.Best(id, out int who);
                Check(who == 1 && b > 0f, $"record of {id}: {b:0.00}; '{y.Prompt}'");
                Check(Me.GetComponent<PlayerController>().enabled && !Me.ExternalArmControl, "his own man again");
            }
            Gladiator.Training.TrainingMinigame.AutoPlay = false;
            Check(gm.Profile.Strength == str && gm.Profile.Resistance == res && gm.Profile.Agility == agi, "no stat won here");
            // the barrel: he waits, the other comes
            var w = y.Wrestle;
            Put(YardWrestle.At + Vector3.left * 1.1f, Vector3.right); yield return Wait(0.5f);
            Check(y.Prompt.Contains("PULSEADA"), "at the barrel: '" + y.Prompt + "'");
            y.DebugUse(); yield return Wait(0.6f);
            Check(ChoiceMenu.Instance.IsOpen, "against whom?");
            yield return Shot("pulso_menu");
            ChoiceMenu.Instance.ChooseLabel("CONTRA OTRO JUGADOR"); yield return Wait(0.5f);
            Check(w.Waiting && y.Prompt.Contains("ESPERANDO"), "waits: '" + y.Prompt + "'");
            w.BotRate = 9f;
            yield return Until(() => w.Busy, 30f);
            Check(w.Busy, "the match is on");
            yield return Wait(3f);
            yield return Shot("pulso_host");
            Check(w.ArmOn(Me) && w.ArmOn(Other(2).Fighter), "both arms on the barrel");
            Check(YardWrestle.Hands(Me, Other(2).Fighter) < 0.15f, $"their hands locked ({YardWrestle.Hands(Me, Other(2).Fighter):0.00} m)");
            yield return Until(() => !w.Busy, 35f);
            Check(w.LastResult == 1 && w.Wins == 1, $"won, the faster hand ({w.LastResult})");
            yield return Wait(0.5f);
            Check(Me.GetComponent<PlayerController>().enabled && Me.CurrentWeapon != null && Me.CurrentWeapon.gameObject.activeSelf && Gladiator.Arena.ArenaCamera.Instance.enabled, "his own man again, sword and camera back");
            // against the strong man: a quick hand beats the easy one, a slow one loses to the hard
            foreach (var (label, rate, want) in new[] { ("CONTRA BULIS: FACIL", 9f, 1), ("CONTRA BULIS: MUY DIFICIL", 3f, -1) })
            {
                w.BotRate = rate;
                Put(YardWrestle.At + Vector3.left * 1.1f, Vector3.right);
                yield return Until(() => y.Prompt.StartsWith("LA PULSEADA") && !y.Prompt.Contains("OCUPADO"), 6f);
                y.DebugUse(); yield return Wait(0.4f);
                ChoiceMenu.Instance.ChooseLabel(label); yield return Wait(3f);
                Check(w.Busy && w.ArmOn(w.StrongMan), label);
                if (want == 1) yield return Shot("pulso_bulis");
                yield return Until(() => !w.Busy, 35f);
                Check(w.LastResult == want, $"result {w.LastResult} (expected {want})");
                yield return Wait(0.8f);
            }
            Check(w.Wins == 1, "the strong man's do not count for the record");
            yield return Wait(5f);
            ns.Leave();
            yield return Wait(1f);
        }

        IEnumerator GamesJoin()
        {
            var ns = NetSession.Ensure();
            yield return Wait(3f);
            ns.Join("127.0.0.1");
            yield return Until(() => LobbyYard.Here && Other(1) != null && Other(1).Present, 40f);
            Check(LobbyYard.Here && Other(1) != null, "both in the yard");
            var y = LobbyYard.Instance; var l = Other(1);
            var post = Station("palus"); var bar = (Gladiator.Training.WeightLiftMinigame)Station("pesas"); var dodge = Station("esquiva");
            Put(new Vector3(-3.5f, 0f, 2f), Vector3.left);
            yield return Until(() => post.Watched >= 4, 60f);
            Check(post.Watched >= 4, $"sees him strike the post ({post.Watched})");
            Put(new Vector3(-5.25f, 0f, -6.5f), Vector3.forward); // (before the lifter)
            yield return Until(() => bar.WatchedHigh > 0.6f, 60f);
            yield return Shot("ve_pesas");
            Check(bar.WatchedHigh > 0.6f && l.Fighter.ExternalArmControl, $"sees him lift the bar ({bar.WatchedHigh:0.00})");
            Put(new Vector3(7f, 0f, -6f), Vector3.right);
            yield return Until(() => dodge.Watched >= 3, 60f);
            yield return Wait(0.6f);
            yield return Shot("ve_esquiva");
            Check(dodge.Watched >= 3 && !l.Fighter.ExternalArmControl, $"sees the throws ({dodge.Watched})");
            yield return Until(() => { y.Best("esquiva", out int q); return q == 1; }, 40f);
            foreach (string id in new[] { "palus", "pesas", "esquiva" }) { float b = y.Best(id, out int who); Check(who == 1 && b > 0f, $"knows his record of {id}: {b:0.00}"); }
            var w = y.Wrestle; w.BotRate = 5f;
            Put(YardWrestle.At + Vector3.right * 1.1f, Vector3.left);
            yield return Until(() => y.Prompt.StartsWith("PULSEAR CON"), 40f);
            Check(y.Prompt.StartsWith("PULSEAR CON"), "'" + y.Prompt + "'");
            yield return Wait(1.5f); // (the leader looks at himself waiting)
            y.DebugUse();
            yield return Until(() => w.Busy, 5f);
            Check(w.Busy, "the match is on");
            yield return Wait(3.2f);
            yield return Shot("pulso_join");
            Check(w.ArmOn(Me) && w.ArmOn(l.Fighter) && w.Bar > 0.5f, $"both arms on the barrel, the bar going his way ({w.Bar:0.00})");
            yield return Until(() => !w.Busy, 35f);
            Check(w.LastResult == -1, "lost it");
            Put(YardWrestle.At + new Vector3(0f, 0f, -3f), Vector3.forward);
            yield return Until(() => w.ArmOn(w.StrongMan), 30f);
            Check(w.ArmOn(w.StrongMan) && w.ArmOn(l.Fighter), "sees him against the strong man");
            yield return Until(() => { y.Best("pulso", out int q); return q == 1; }, 10f);
            Check(y.Best("pulso", out _) == 1f, "knows his victory");
            yield return Until(() => !ns.Active, 90f);
            Check(!ns.Active, "the room closed");
        }

        static bool GameInputPaused => Gladiator.Core.GameInput.Paused;

        IEnumerator Join()
        {
            var ns = NetSession.Ensure();
            yield return Wait(3f);
            PauseMenu.Instance.OpenMultiplayer(); yield return Wait(0.5f);
            PauseMenu.Instance.JoinGame("127.0.0.1");
            yield return Until(() => LobbyYard.Here, 30f);
            yield return Wait(0.5f);
            Check(!PauseMenu.Instance.IsOpen && !TitleScreen.Open && !WaitingRoom.Open, "no menu left over it");
            Check(LobbyYard.Here && Me != null, "the other is in the yard too");
            yield return Until(() => Other(1) != null && Other(1).Present, 20f);
            Check(Other(1) != null && Other(1).Present, "sees the leader");
            var c = Me.GetComponent<PlayerController>(); if (c != null) c.enabled = false; // stands where he is
            var l = Other(1);
            yield return Until(() => l.Fighter.InActivity, 40f);
            Check(l.Fighter.InActivity && l.Fighter.ActivityKind == Fighter.ActChair, "sees him sit on the bench");
            Check(l.Travelled > 3f, $"saw him walk ({l.Travelled:0.0} m)");
            yield return Until(() => l.Fighter.EquippedShield != null, 40f);
            Check(l.Fighter.EquippedShield != null, "sees his shield");
            yield return Until(() => NetDuel.Instance.ChallengeFrom == 1, 40f);
            Check(NetDuel.Instance.ChallengeFrom == 1, "challenged");
            yield return Wait(0.5f);
            Check(LobbyYard.Instance.Prompt.Contains("ACEPTAR"), "'" + LobbyYard.Instance.Prompt + "'");
            float hp = Me.Health.Current;
            yield return Shot("join_reto");
            LobbyYard.Instance.DebugUse();
            yield return Until(() => !NetDuel.InDuel, 80f);
            Check(NetDuel.Instance.LastResult.Contains("PERDIDO") && Me.IsAlive, $"lost it, alive, after {LobbyYard.Instance.HitsTaken} blows: '{NetDuel.Instance.LastResult}'");
            Check(Mathf.Abs(Me.Health.Current - hp) < 1f, "his health as before");
            yield return Until(() => ns.CountingDown, 40f);
            yield return Wait(1f);
            Put(new Vector3(0f, 0f, 9f), Vector3.forward); yield return Wait(0.6f);
            Check(LobbyYard.Instance.Prompt == "LISTO", "at the gate: '" + LobbyYard.Instance.Prompt + "'");
            LobbyYard.Instance.DebugUse();
            yield return Until(() => Scene == "Arena", 20f);
            Check(Scene == "Arena", "the game started at once");
            yield return Until(() => LobbyYard.Here && Other(1) != null && Other(1).Present, 40f);
            Check(LobbyYard.Here && Other(1) != null, "in the yard again");
            yield return Until(() => Scene == TitleScreen.TitleScene, 30f);
            Check(Scene == TitleScreen.TitleScene && !ns.Active, "the leader closed it: the title");
            yield return Wait(2f);
        }
    }
}
