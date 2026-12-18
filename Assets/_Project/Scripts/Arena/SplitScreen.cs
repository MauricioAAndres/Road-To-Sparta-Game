using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Two players on one machine, the screen split down the middle: the first plays with the keyboard and mouse
    /// (left half), the second with a gamepad (right half), each with his own fighter, camera and HUD.
    /// In the arena: DUELO (one against the other) or JUNTOS (the two against the waves of rivals).
    /// Nothing is won or lost for the saved game; at the end E / ENTER / (A) plays again, ESC goes back to the menu.
    /// </summary>
    public static class SplitScreen
    {
        /// <summary>The arena being loaded / played is a split-screen game.</summary>
        public static bool Active { get; private set; }
        /// <summary>JUNTOS (the two against the waves); otherwise DUELO (one against the other).</summary>
        public static bool Coop { get; private set; }
        /// <summary>The second player's fighter, camera and HUD (while a split-screen arena is up).</summary>
        public static Fighter Second { get; private set; }
        public static GameHUD SecondHud { get; private set; }
        public static GameHUD FirstHud { get; private set; }

        public const string P2Name = "Jugador 2";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Coop = false; Second = null; SecondHud = FirstHud = null; }

        /// <summary>From the title: the arena, split in two.</summary>
        public static void Start(bool coop)
        {
            Active = true;
            Coop = coop;
            Prologue.Active = false;
            Journey.Active = false;
            Chapter1.Active = false;
            Thebes.Active = false;
            GameInput.SetSeatPad(null);
            GameManager.Ensure();
            Debug.Log("[SPLIT] start " + (coop ? "coop" : "versus"));
            ScreenCard.LoadScene(DayCycleManager.ArenaScene);
        }

        /// <summary>Any other game (the title is back): one player again.</summary>
        public static void Stop()
        {
            if (Active) Debug.Log("[SPLIT] stop");
            Active = false;
            Second = null;
            SecondHud = FirstHud = null;
        }

        /// <summary>The arena's encounter for the split screen.</summary>
        public static EncounterType Encounter => Coop ? EncounterType.Waves : EncounterType.Duel;

        /// <summary>
        /// Called by ArenaBootstrap once the first player, his camera and loadout exist (before the HUD and the rules):
        /// the first player is put on the keyboard and mouse and the left half; the second one is made, armed like the
        /// first (all equal), on the gamepad and the right half. Versus: he goes into <paramref name="enemies"/>.
        /// </summary>
        public static void Setup(ArenaBootstrap boot, Camera cam1, PlayerController pc1, List<Fighter> enemies, PlayerProfile profile)
        {
            var p1 = pc1.Fighter;
            pc1.Seat = GameInput.Seat.KeyboardMouse;
            var cc1 = cam1.GetComponent<ArenaCamera>();
            cc1.Seat = GameInput.Seat.KeyboardMouse;

            // the second gladiator: a face of his own (his own little dice, not the city's), the tunic in another colour
            var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(Coop ? 4242 : 1717), false);
            look.Name = P2Name;
            Color tint = Gladiator.Net.NetSession.TeamColors[2];
            look.ClothOverride = tint;
            look.CrestOverride = tint;
            if (look.Outfit == 0) look.Outfit = 1;
            Vector3 at = Coop ? p1.transform.position + new Vector3(1.8f, 0f, 0f) : new Vector3(0f, 0.05f, 5f);
            var p2 = CharacterFactory.Create(P2Name, look, at, Coop ? p1.transform.rotation : Quaternion.LookRotation(Vector3.back),
                                             Coop ? p1.TeamId : 1, profile.ArmorSet);
            // the same arms as the first player
            p2.Equip(WeaponFactory.Create(WeaponLibrary.ByName(profile.MainHand) ?? WeaponLibrary.Gladius));
            var off = WeaponLibrary.ByName(profile.OffHand);
            if (off != null) p2.EquipOff(WeaponFactory.Create(off));
            StatEffects.ApplyToPlayer(p2, profile);
            var shield = ShieldLibrary.ById(profile.ShieldId);
            if (shield != null) Shield.Attach(p2, shield, tint);

            // his camera, the right half; the first player's keeps the left one and stays "the" camera
            var cam2 = boot.BuildCamera();
            cam2.gameObject.name = "Camera P2";
            cam2.gameObject.tag = "Untagged";
            var cc2 = cam2.GetComponent<ArenaCamera>();
            cc2.Seat = GameInput.Seat.Pad;
            cc2.Player = p2;
            cc2.SnapToTarget();
            cc1.MakeMain();
            var rs1 = cam1.GetComponent<PS2RenderSetup>();
            var rs2 = cam2.GetComponent<PS2RenderSetup>();
            if (rs1 != null) { rs1.SetScreenRect(new Rect(0f, 0f, 0.5f, 1f)); rs1.MakeMain(); }
            if (rs2 != null) rs2.SetScreenRect(new Rect(0.5f, 0f, 0.5f, 1f));
            else cam2.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            if (rs1 == null) cam1.rect = new Rect(0f, 0f, 0.5f, 1f);

            var pc2 = p2.gameObject.AddComponent<PlayerController>();
            pc2.AimCamera = cam2;
            pc2.Seat = GameInput.Seat.Pad;

            var foesOf2 = Coop ? (IList<Fighter>)enemies : new List<Fighter> { p1 };
            var hud2 = new GameObject("HUD P2", typeof(RectTransform)).AddComponent<GameHUD>();
            hud2.Init(cam2, p2, pc2, foesOf2);
            if (!Coop) enemies.Add(p2);
            Second = p2;
            SecondHud = hud2;
            var bar = new GameObject("SplitDivider").AddComponent<SplitDivider>();
            bar.Init(boot);
            Debug.Log($"[SPLIT] setup {(Coop ? "coop" : "versus")}: P1 {p1.DisplayName} (keyboard+mouse, left), P2 (gamepad {(GameInput.PadOfSeat != null ? GameInput.PadOfSeat.displayName : "none")}, right)");
        }

        /// <summary>The first player's HUD, once made (ArenaBootstrap).</summary>
        public static void SetFirstHud(GameHUD hud)
        {
            FirstHud = hud; // (its first line comes from ArenaManager.Begin)
            // half the width each: the status line (the waves) to the top right, clear of the names; the second
            // player sees the same one
            hud.FitHalf();
            if (SecondHud != null) { SecondHud.FitHalf(); hud.Mirror = SecondHud; }
            string title = Coop ? "OLEADAS  -  OLEADA 1" : "DUELO  -  ¡LUCHA!";
            if (SecondHud != null)
                SecondHud.ShowMessage(GameInput.PadOfSeat != null ? title : "CONECTA UN MANDO PARA EL JUGADOR 2", 4f);
        }

        /// <summary>A line for both halves.</summary>
        public static void Say(string s, float t)
        {
            if (FirstHud != null) FirstHud.ShowMessage(s, t);
            if (SecondHud != null) SecondHud.ShowMessage(s, t);
        }

        /// <summary>The match is over: each half says how it went for its player.</summary>
        public static void ShowEnd(bool p1Won, ArenaManager m)
        {
            const string again = "E / ENTER  -  (A):  OTRA VEZ        ESC:  MENU";
            Color gold = new Color(1f, 0.8f, 0.25f), red = new Color(0.85f, 0.15f, 0.1f);
            if (Coop)
            {
                string sub = $"OLEADAS SUPERADAS {m.WavesCleared}   BAJAS {m.EnemiesDown}      " + again;
                if (FirstHud != null) FirstHud.ShowBanner(p1Won ? "VICTORIA" : "DERROTA", sub, p1Won ? gold : red);
                if (SecondHud != null) SecondHud.ShowBanner(p1Won ? "VICTORIA" : "DERROTA", sub, p1Won ? gold : red);
            }
            else
            {
                if (FirstHud != null) FirstHud.ShowBanner(p1Won ? "VICTORIA" : "DERROTA", again, p1Won ? gold : red);
                if (SecondHud != null) SecondHud.ShowBanner(p1Won ? "DERROTA" : "VICTORIA", again, p1Won ? red : gold);
            }
            Debug.Log($"[SPLIT] end {(Coop ? "coop" : "versus")} p1Won={p1Won} cleared={m.WavesCleared} down={m.EnemiesDown}");
        }

        /// <summary>Co-op: one of the two fell. True if the other is still standing (the match goes on).</summary>
        public static bool OtherStands(Fighter fallen, Fighter p1)
        {
            var other = fallen == p1 ? Second : p1;
            if (other == null || !other.IsAlive) return false;
            Say(fallen == p1 ? "¡HA CAIDO EL JUGADOR 1!" : "¡HA CAIDO EL JUGADOR 2!", 3f);
            return true;
        }
    }

    /// <summary>The thin dark line between the two halves.</summary>
    public class SplitDivider : MonoBehaviour
    {
        public void Init(ArenaBootstrap boot)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -90; // over the two frames, under the menus
            var line = new GameObject("Line", typeof(RectTransform));
            line.transform.SetParent(transform, false);
            var rt = (RectTransform)line.transform;
            rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(4f, 0f);
            var img = line.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.05f, 0.03f, 0.02f);
            img.raycastTarget = false;
        }
    }

    /// <summary>"-splittest": the split arena, DUELO then JUNTOS; photographs both and checks the two seats.
    /// Lines start with "[SPLITTEST]".</summary>
    public class SplitScreenAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-splittest") < 0) return;
            if (FindAnyObjectByType<SplitScreenAutoTest>() != null) return;
            var go = new GameObject("SplitScreenAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<SplitScreenAutoTest>();
        }

        static void Log(string s) { Debug.Log("[SPLITTEST] " + s); }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        int fails;

        void Check(bool ok, string what) { if (!ok) fails++; Log((ok ? "ok   " : "FAIL ") + what); }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_split_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        IEnumerator Start()
        {
            yield return Wait(1f);
            foreach (bool coop in new[] { false, true })
            {
                SplitScreen.Start(coop);
                float t0 = Time.unscaledTime;
                while (FindAnyObjectByType<ArenaManager>() == null && Time.unscaledTime - t0 < 20f) yield return null;
                yield return Wait(2.5f);
                string mode = coop ? "coop" : "versus";
                var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                var cams = FindObjectsByType<ArenaCamera>(FindObjectsSortMode.None);
                var huds = FindObjectsByType<GameHUD>(FindObjectsSortMode.None);
                Check(pcs.Length == 2, $"{mode}: two players ({pcs.Length})");
                Check(cams.Length == 2, $"{mode}: two cameras ({cams.Length})");
                Check(huds.Length == 2, $"{mode}: two HUDs ({huds.Length})");
                bool kb = false, pad = false;
                foreach (var pc in pcs) { kb |= pc.Seat == GameInput.Seat.KeyboardMouse; pad |= pc.Seat == GameInput.Seat.Pad; }
                Check(kb && pad, $"{mode}: one on keyboard+mouse, one on the gamepad");
                {
                    // no experience here: levels are only for the campaign
                    int lv = Experience.Level, xp = Experience.Xp;
                    Experience.Gain(500, "prueba");
                    Check(!Experience.Earning && Experience.Level == lv && Experience.Xp == xp, $"{mode}: no experience outside the campaign");
                }
                var p1 = ArenaCamera.Instance != null ? ArenaCamera.Instance.Player : null;
                Check(p1 != null && p1 != SplitScreen.Second, $"{mode}: the main camera follows player 1");
                foreach (var c in cams)
                {
                    var rs = c.GetComponent<PS2RenderSetup>();
                    Log($"{mode}: camera {c.name} seat={c.Seat} rect={(rs != null ? rs.ScreenRect.ToString() : "-")} rt={(rs != null && rs.Target != null ? rs.Target.width + "x" + rs.Target.height : "-")}");
                }
                var m = FindAnyObjectByType<ArenaManager>();
                if (!coop)
                {
                    Check(m != null && m.Enemies.Contains(SplitScreen.Second), "versus: player 2 is player 1's rival");
                    Check(SplitScreen.Second != null && p1 != null && SplitScreen.Second.TeamId != p1.TeamId, "versus: different sides");
                    // the two come to blows in the middle (moved by hand: nobody holds the keys in the test)
                    var a = p1; var b = SplitScreen.Second;
                    a.transform.position = new Vector3(-0.9f, a.transform.position.y, 0f);
                    b.transform.position = new Vector3(0.9f, b.transform.position.y, 0f);
                    a.SetFacing(Vector3.right); b.SetFacing(Vector3.left);
                }
                else
                {
                    Check(SplitScreen.Second != null && p1 != null && SplitScreen.Second.TeamId == p1.TeamId, "coop: same side");
                    Check(m != null && m.Enemies.Count > 0, $"coop: rivals in the sand ({(m != null ? m.Enemies.Count : 0)})");
                    // the wave counter: top right on both halves (clear of the names), the same on both
                    var h1 = SplitScreen.FirstHud; var h2 = SplitScreen.SecondHud;
                    Check(h1 != null && h2 != null && h1.StatusRect.anchorMin.x == 1f && h2.StatusRect.anchorMin.x == 1f, "coop: the status line at the top right of each half");
                    Check(h1 != null && h2 != null && h1.Status.Length > 0 && h1.Status == h2.Status, $"coop: both see the waves ('{(h1 != null ? h1.Status : "")}' / '{(h2 != null ? h2.Status : "")}')");
                    // player 2's wheel: in the middle of his half (the right one)
                    PlayerController pc2 = null;
                    foreach (var pc in pcs) if (pc.Seat == GameInput.Seat.Pad) pc2 = pc;
                    var view2 = pc2 != null && pc2.AimCamera != null ? pc2.AimCamera.GetComponent<PS2RenderSetup>() : null;
                    var wheel = Gladiator.UI.TauntWheel.Create();
                    wheel.CenterOn(view2 != null ? view2.ScreenRect.center : new Vector2(0.5f, 0.5f));
                    wheel.Open();
                    yield return null;
                    float wx = wheel.Root.position.x / Screen.width;
                    Check(view2 != null && Mathf.Abs(wx - view2.ScreenRect.center.x) < 0.02f && wx > 0.6f, $"coop: player 2's wheel in his half (x={wx:0.00} of the screen)");
                    yield return Shot("coop_rueda_p2");
                    Destroy(wheel.gameObject);
                    // the key hints: each seat speaks of its own device
                    var prev = GameInput.Enter(GameInput.Seat.Pad); bool padSays = GameInput.UsingGamepad; GameInput.Leave(prev);
                    prev = GameInput.Enter(GameInput.Seat.KeyboardMouse); bool kbSays = GameInput.UsingGamepad; GameInput.Leave(prev);
                    Check(padSays && !kbSays, "coop: hints by seat (player 2 the pad's buttons, player 1 the keys)");
                }
                {
                    // a long line at the foot (the crowd's): inside each half, wrapped, not cut at the middle
                    var hs = FindObjectsByType<GameHUD>(FindObjectsSortMode.None);
                    const string longMsg = "¡EL PUBLICO RUGE!  LA MULTITUD CORE TU NOMBRE MIENTRAS CAE EL ULTIMO RIVAL SOBRE LA ARENA";
                    foreach (var h in hs) h.ShowMessage(longMsg, 4f);
                    yield return null;
                    foreach (var h in hs)
                    {
                        var t = h.MessageText; if (t == null) continue;
                        var cs = new Vector3[4]; t.rectTransform.GetWorldCorners(cs);
                        var canvas = t.canvas; var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, cs[0]), b = RectTransformUtility.WorldToScreenPoint(cam, cs[2]);
                        float w = (b.x - a.x) / Screen.width;
                        Check(w < 0.5f && t.horizontalOverflow == HorizontalWrapMode.Wrap, $"{mode}: the line at the foot fits its half ({w:0.00} of the screen, wraps)");
                    }
                }
                yield return Wait(1.5f);
                yield return Shot(mode);
            }
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(0.5f);
            Application.Quit(fails == 0 ? 0 : 1);
        }
    }
}
