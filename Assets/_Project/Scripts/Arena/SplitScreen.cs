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
        /// <summary>The campaign for two (chapter I): the story, its foes and its save are player 1's; player 2 goes along.</summary>
        public static bool Campaign { get; private set; }
        /// <summary>The second player's fighter, camera and HUD (while a split-screen arena is up).</summary>
        /// <summary>The first player's fighter (keyboard and mouse, the left half).</summary>
        public static Fighter First { get; private set; }
        public static Fighter Second { get; private set; }
        public static GameHUD SecondHud { get; private set; }
        public static GameHUD FirstHud { get; private set; }

        public const string P2Name = "Jugador 2";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Coop = false; Campaign = false; First = Second = null; SecondHud = FirstHud = null; }

        /// <summary>From the title: the arena, split in two.</summary>
        public static void Start(bool coop)
        {
            Active = true;
            Coop = coop;
            Campaign = false;
            Prologue.Active = false;
            Journey.Active = false;
            Chapter1.Active = false;
            Thebes.Active = false; Chapter3.Active = false;
            GameInput.SetSeatPad(null);
            GameManager.Ensure();
            Debug.Log("[SPLIT] start " + (coop ? "coop" : "versus"));
            ScreenCard.LoadScene(DayCycleManager.ArenaScene);
        }

        /// <summary>From the title (CAMPAÑA > PANTALLA DIVIDIDA): chapter I for two, together. <paramref name="go"/> starts
        /// or continues it as alone (the save is player 1's).</summary>
        public static void StartChapter1(System.Action go)
        {
            Active = true;
            Coop = true;
            Campaign = true;
            GameInput.SetSeatPad(null);
            Debug.Log("[SPLIT] start chapter I");
            if (go != null) go(); else Chapter1.StartOffline();
        }

        /// <summary>Any other game (the title is back): one player again.</summary>
        public static void Stop()
        {
            if (Active) Debug.Log("[SPLIT] stop");
            Active = false;
            Campaign = false;
            First = Second = null;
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
            First = p1;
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
            Vector3 at = Coop ? p1.transform.position + p1.transform.right * 1.8f : new Vector3(0f, 0.05f, 5f);
            Fighter p2;
            if (Campaign)
            {
                // chapter I: a hoplite like the first one (the spear, Q: the short sword, the bronze shield in his colour)
                var body = ArenaBootstrap.SpartanBody(look, tint);
                body.ClothOverride = tint; // his tunic and cloak in his colour: the two are told apart at a glance
                p2 = CharacterFactory.Create(P2Name, body, at, p1.transform.rotation, p1.TeamId, Prologue.SpartanArmor());
                p2.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
                WeaponSwap.Give(p2, WeaponFactory.Create(WeaponLibrary.XiphosSparta));
                var aspis = ShieldLibrary.AspisSparta;
                if (aspis != null) Shield.Attach(p2, aspis, tint, Prologue.AspisSize);
                StatEffects.ApplyToPlayer(p2, profile);
            }
            else
            {
                p2 = CharacterFactory.Create(P2Name, look, at, Coop ? p1.transform.rotation : Quaternion.LookRotation(Vector3.back),
                                             Coop ? p1.TeamId : 1, profile.ArmorSet);
                // the same arms as the first player
                p2.Equip(WeaponFactory.Create(WeaponLibrary.ByName(profile.MainHand) ?? WeaponLibrary.Gladius));
                var off = WeaponLibrary.ByName(profile.OffHand);
                if (off != null) p2.EquipOff(WeaponFactory.Create(off));
                StatEffects.ApplyToPlayer(p2, profile);
                var shield = ShieldLibrary.ById(profile.ShieldId);
                if (shield != null) Shield.Attach(p2, shield, tint);
            }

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
            if (Campaign)
            {
                // chapter I: the story is told on both halves (the lines, the banners, the talking box, the compass)
                if (SecondHud != null)
                {
                    hud.Echo = SecondHud;
                    if (hud.Dialogue != null) hud.Dialogue.Echo = SecondHud.Dialogue;
                    Second.gameObject.AddComponent<SplitMate>().Init(hud, SecondHud);
                    if (GameInput.PadOfSeat == null) SecondHud.ShowOwn("CONECTA UN MANDO PARA EL JUGADOR 2", 5f);
                }
                return;
            }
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

        /// <summary>CAMPAÑA > PANTALLA DIVIDIDA > CAPITULOS > CAPITULO I: the two together in the open land (the test's own
        /// save, not the player's).</summary>
        IEnumerator Chapter()
        {
            SplitScreen.StartChapter1(null);
            float t0 = Time.unscaledTime;
            while (Chapter1Director.Instance == null && Time.unscaledTime - t0 < 60f) yield return null;
            yield return Wait(2.2f);
            var dir = Chapter1Director.Instance;
            Check(dir != null, "chapter I: under way");
            if (dir == null) yield break;
            var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            var cams = FindObjectsByType<ArenaCamera>(FindObjectsSortMode.None);
            var huds = FindObjectsByType<GameHUD>(FindObjectsSortMode.None);
            Check(SplitScreen.Active && SplitScreen.Campaign, "chapter I: split screen, the campaign");
            Check(pcs.Length == 2 && cams.Length == 2 && huds.Length == 2, $"chapter I: two players, cameras, HUDs ({pcs.Length}/{cams.Length}/{huds.Length})");
            bool kb = false, pad = false;
            foreach (var pc in pcs) { kb |= pc.Seat == GameInput.Seat.KeyboardMouse; pad |= pc.Seat == GameInput.Seat.Pad; }
            Check(kb && pad, "chapter I: one on keyboard+mouse, one on the gamepad");
            var p1 = SplitScreen.First; var p2 = SplitScreen.Second;
            Check(p1 != null && p2 != null && p1.TeamId == p2.TeamId, "chapter I: the two on the same side");
            Check(p2 != null && p2.CurrentWeapon != null && p2.CurrentWeapon.Stats.Name == WeaponLibrary.Dory.Name, $"chapter I: player 2 a hoplite with the spear ({(p2 != null && p2.CurrentWeapon != null ? p2.CurrentWeapon.Stats.Name : "-")})");
            Check(Experience.Earning, "chapter I: player 1 earns experience (the campaign)");
            var h1 = SplitScreen.FirstHud; var h2 = SplitScreen.SecondHud;
            for (float w = 0f; w < 3f && h1 != null && h1.Status.Length == 0; w += Time.unscaledDeltaTime) yield return null; // (written every 20 frames: slow while the land loads)
            // the story on both halves: the opening banner is up now
            yield return Shot("capitulo1");
            Check(h1 != null && h2 != null && h1.Status.Length > 0 && h1.Status == h2.Status, $"chapter I: the same clock and place on both ('{(h1 != null ? h1.Status : "")}')");
            Check(h2 != null && h2.Compass != null && h2.Compass.gameObject.activeSelf && h2.Compass.TargetName == h1.Compass.TargetName, $"chapter I: player 2's compass to the same goal ({(h2 != null && h2.Compass != null ? h2.Compass.TargetName : "-")})");
            Check(((RectTransform)h1.Compass.transform).anchoredPosition.y < -100f && ((RectTransform)h2.Compass.transform).anchoredPosition.y < -100f, "chapter I: the compass under the bars on both halves");
            // each on the other's compass (moved apart a little: beside him the mark is not shown)
            if (p2 != null) { Chapter1Director.Put(p2, p1.transform.position + p1.transform.right * 14f + Vector3.up * 0.3f); }
            yield return Wait(1f);
            Check(h1.Compass.Mates.Contains(p2) && !h1.Compass.Mates.Contains(p1) && h2.Compass.Mates.Contains(p1) && !h2.Compass.Mates.Contains(p2), $"chapter I: each player on the other's compass (1 sees {h1.Compass.Mates.Count}, 2 sees {h2.Compass.Mates.Count})");
            yield return Shot("capitulo1_brujula");
            h1.ShowMessage("PRUEBA: LA HISTORIA EN LAS DOS MITADES", 3f);
            Check(h2.MessageText.text == h1.MessageText.text, "chapter I: a line of the story on both halves");
            h1.ShowOwn("PRUEBA: SOLO PARA EL JUGADOR 1", 3f);
            Check(h2.MessageText.text != h1.MessageText.text, "chapter I: a line of player 1's own only on his half");
            h1.ShowMessage("LEONIDAS: VE A TEBAS, Y VUELVE CON VIDA.", 4f);
            yield return null;
            Check(h1.Dialogue != null && h2.Dialogue != null && h2.Dialogue.Visible && h2.Dialogue.Speaker == h1.Dialogue.Speaker, "chapter I: the talking box on both halves");
            yield return Wait(1f);
            yield return Shot("capitulo1_dialogo");
            h1.Dialogue.Hide();
            // the foes go for either: none bound to player 1 only
            int bound = 0, ais = 0;
            foreach (var ai in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) { ais++; if (ai.OnlyTarget == p1) bound++; }
            Check(bound == 0, $"chapter I: the foes go for either player ({ais} of them, {bound} bound to player 1)");
            Check(Chapter1Land.Instance != null && Chapter1Land.Instance.Others.Contains(p2.transform), "chapter I: the land is made under player 2 as well");
            // player 2 beaten, then player 1: both come back at the last rest, together
            var mate = SplitMate.Instance;
            Check(mate != null, "chapter I: player 2's helper");
            if (mate == null) yield break;
            mate.DebugDown();
            yield return Wait(0.5f);
            Check(mate.Down && p2.KnockedOut, "chapter I: player 2 down when beaten");
            yield return Shot("capitulo1_caido_p2");
            p1.Health.TakeDamage(p1.Health.Current);
            float t1 = Time.unscaledTime;
            while ((mate.Down || dir.Down || Time.unscaledTime - t1 < 1f) && Time.unscaledTime - t1 < 8f) yield return null;
            Check(!mate.Down && !dir.Down && Vector3.Distance(p1.transform.position, p2.transform.position) < 4f && Vector3.Distance(p1.transform.position, p2.transform.position) > 0.5f, $"chapter I: both down, both back at the last rest, side by side ({Vector3.Distance(p1.transform.position, p2.transform.position):0.0} m apart)");
            // player 1 goes far (a door, a fire): player 2 comes along
            Chapter1Director.Put(p2, p2.transform.position + Vector3.forward * 30f);
            yield return Wait(0.3f);
            int f0 = mate.Follows;
            Chapter1Director.Put(p1, p1.transform.position + Vector3.left * 2f);
            yield return Wait(0.3f);
            Check(mate.Follows == f0 + 1 && Vector3.Distance(p1.transform.position, p2.transform.position) < 3f, $"chapter I: player 2 comes along when player 1 is put far ({Vector3.Distance(p1.transform.position, p2.transform.position):0.0} m)");
            yield return Wait(1.5f);
            yield return Shot("capitulo1_juntos");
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
            yield return Chapter();
            Log(fails == 0 ? "DONE PASS" : "DONE FAIL " + fails);
            yield return Wait(0.5f);
            Application.Quit(fails == 0 ? 0 : 1);
        }
    }

    /// <summary>
    /// Split screen, chapter I: what the second player needs to go along with the first one. The story, its foes and
    /// its save are the first player's (Chapter1Director); this one keeps the second: his compass (the same goal),
    /// falling beaten and coming back ((A): beside the first player), being raised by the first (hold E over him) and
    /// raising him ((A) held over him), and coming along when the first one goes far (a door, a fire, a long ride).
    /// </summary>
    public class SplitMate : MonoBehaviour
    {
        public static SplitMate Instance { get; private set; }
        Fighter me;
        GameHUD hud1, hud2;
        public bool Down { get; private set; }
        public int Downs { get; private set; }
        public int Follows { get; private set; }
        public int Raised { get; private set; }
        float raiseT, helpT, bannerT, allDownT;
        float questT;
        UnityEngine.UI.Text quest2;
        public const float FarAway = 20f, Leash = 140f;

        public void Init(GameHUD first, GameHUD second)
        {
            Instance = this;
            me = GetComponent<Fighter>();
            hud1 = first; hud2 = second;
            if (me != null) me.Health.Unkillable = true; // beaten, he lies there: (A) to come back, or the first one raises him
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static bool Pressed(GameInput.Seat s) { var prev = GameInput.Enter(s); bool b = !GameInput.Paused && GameInput.InteractPressed; GameInput.Leave(prev); return b; }
        static bool Held(GameInput.Seat s) { var prev = GameInput.Enter(s); bool b = !GameInput.Paused && GameInput.InteractHeld; GameInput.Leave(prev); return b; }

        /// <summary>The first player's E (the second one's (A) does not bring him back at his last rest).</summary>
        public static bool FirstPressed() => SplitScreen.Second == null ? !GameInput.Paused && GameInput.InteractPressed : Pressed(GameInput.Seat.KeyboardMouse);

        /// <summary>The first player was put somewhere far (a door, his last rest...): the second one comes along.</summary>
        public static void Follow(Fighter first, Vector3 at)
        {
            var m = Instance;
            if (m == null || m.me == null || first == null) return;
            if ((m.me.transform.position - at).magnitude < FarAway) return;
            Vector3 side = first.transform.right; side.y = 0f;
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            if (m.me.Mounted != null) m.me.Dismount();
            Chapter1Director.Put(m.me, at + side.normalized * 1.2f);
            m.Follows++;
            Debug.Log($"[SPLIT] player 2 comes along to {at} ({m.Follows})");
        }

        void Update()
        {
            var dir = Chapter1Director.Instance;
            if (me == null || dir == null) return;
            var p1 = SplitScreen.First;
            float dt = Time.deltaTime;
            Compass();
            if ((questT -= dt) <= 0f) { questT = 0.25f; Quest(); }
            if (p1 == null) return;
            float apart = (me.transform.position - p1.transform.position).magnitude;
            // far behind (lost, or left in the dark of a cave): back beside the first one
            if (!Down && !dir.Down && apart > Leash) Follow(p1, p1.transform.position);

            // beaten: to the ground; (A) back beside the first player (or at the last rest, if he lies too)
            if (!Down && me.IsAlive && me.Health.Current <= 1.01f) GoDown();
            if (Down)
            {
                if (!me.KnockedOut) me.KnockDown(-me.transform.forward, 1e5f);
                if ((bannerT -= dt) <= 0f) { bannerT = 1.5f; hud2?.ShowBanner("HAS CAIDO", dir.Down ? "ESPERA: LOS DOS HAN CAIDO" : "PULSA (A) PARA VOLVER JUNTO AL JUGADOR 1, O ESPERA A QUE TE LEVANTE", new Color(1f, 0.4f, 0.3f)); }
                if (Pressed(GameInput.Seat.Pad) && !dir.Down) Back(p1.transform.position + p1.transform.right * 1.2f, 1f, "VUELVES JUNTO AL JUGADOR 1");
                // the first one holds E over him: up after ten seconds
                if (!dir.Down && p1.IsAlive && !p1.KnockedOut && apart < 2.4f && Held(GameInput.Seat.KeyboardMouse))
                {
                    raiseT += dt;
                    if ((helpT -= dt) <= 0f) { helpT = 0.25f; hud1?.ShowOwn("LEVANTANDO AL JUGADOR 2...  " + Mathf.FloorToInt(raiseT / Chapter1Director.ReviveSeconds * 100f) + "%", 0.5f); }
                    if (raiseT >= Chapter1Director.ReviveSeconds) { Back(me.transform.position, Chapter1Director.ReviveLife, "¡EL JUGADOR 1 TE HA LEVANTADO!", true); hud1?.ShowOwn("¡HAS LEVANTADO AL JUGADOR 2!", 2.5f); }
                }
                else raiseT = 0f;
            }
            // the first one lies beaten: (A) held over him raises him
            else if (dir.Down && me.IsAlive && !me.KnockedOut && apart < 2.4f && Held(GameInput.Seat.Pad))
            {
                raiseT += dt;
                if ((helpT -= dt) <= 0f) { helpT = 0.25f; hud2?.ShowOwn("LEVANTANDO AL JUGADOR 1...  " + Mathf.FloorToInt(raiseT / Chapter1Director.ReviveSeconds * 100f) + "%", 0.5f); }
                if (raiseT >= Chapter1Director.ReviveSeconds) { raiseT = 0f; dir.DebugRaised(); Raised++; hud1?.ShowOwn("¡EL JUGADOR 2 TE HA LEVANTADO!", 3f); hud2?.ShowOwn("¡HAS LEVANTADO AL JUGADOR 1!", 2.5f); Debug.Log("[SPLIT] player 2 raised player 1"); }
            }
            else raiseT = 0f;
            if (!Down && dir.Down && apart >= 2.4f && (helpT -= dt) <= 0f) { helpT = 3f; hud2?.ShowOwn("EL JUGADOR 1 HA CAIDO: MANTEN (A) JUNTO A EL PARA LEVANTARLO", 2.8f); }

            // both beaten: both come back at the last rest
            if (Down && dir.Down)
            {
                if ((allDownT += dt) > 2.5f) { allDownT = 0f; Vector3 back = dir.Trapped ?? dir.RestSpot; dir.Respawn(); Back(back + p1.transform.right * 1.2f, 1f, "VUELVES AL ULTIMO DESCANSO"); }
            }
            else allDownT = 0f;
        }

        void GoDown()
        {
            Down = true;
            Downs++;
            raiseT = 0f; bannerT = 0f;
            if (me.Mounted != null) me.Dismount();
            me.KnockDown(-me.transform.forward, 1e5f);
            hud1?.ShowOwn("¡HA CAIDO EL JUGADOR 2!  MANTEN E JUNTO A EL PARA LEVANTARLO", 3.5f);
            Debug.Log($"[SPLIT] player 2 is down ({Downs})");
        }

        /// <summary>Up again: at <paramref name="at"/> (where he lies, when raised), with that much of his life.</summary>
        public void Back(Vector3 at, float life, string say, bool inPlace = false)
        {
            if (!Down) return;
            Down = false;
            raiseT = 0f;
            me.WakeUp(inPlace ? 0.6f : 0f);
            if (!inPlace) Chapter1Director.Put(me, at);
            me.Health.Heal(me.Health.Max * life);
            hud2?.HideBanner();
            hud2?.ShowOwn(say, 3f);
            Debug.Log($"[SPLIT] player 2 is up ({say})");
        }

        /// <summary>For the tests: down now (as if beaten).</summary>
        public void DebugDown() { if (!Down) { me.Health.TakeDamage(me.Health.Current - 1f); GoDown(); } }

        // the quest followed (chapter I's line at the top right): under the clock on both halves, the same on the second
        void Quest()
        {
            var root1 = hud1 != null && hud1.Compass != null ? hud1.Compass.transform.parent : null;
            var root2 = hud2 != null && hud2.Compass != null ? hud2.Compass.transform.parent as RectTransform : null;
            var q1 = root1 != null ? root1.Find("Ch1Quest") : null;
            if (q1 == null || root2 == null) return;
            var rt1 = (RectTransform)q1;
            rt1.anchoredPosition = new Vector2(-12f, -30f);
            var t1 = q1.GetComponent<UnityEngine.UI.Text>();
            if (quest2 == null)
            {
                var go = Instantiate(q1.gameObject, root2, false);
                go.name = "Ch1Quest";
                quest2 = go.GetComponent<UnityEngine.UI.Text>();
            }
            quest2.text = t1 != null ? t1.text : "";
            quest2.gameObject.SetActive(q1.gameObject.activeSelf);
        }

        // the same goal on his compass, read from where he looks
        void Compass()
        {
            var c1 = hud1 != null ? hud1.Compass : null; var c2 = hud2 != null ? hud2.Compass : null;
            if (c1 == null || c2 == null) return;
            if (c2.gameObject.activeSelf != c1.gameObject.activeSelf) c2.gameObject.SetActive(c1.gameObject.activeSelf);
            c2.Target = c1.Target;
            c2.TargetName = c1.TargetName;
            c2.Foes.Clear(); c2.Foes.AddRange(c1.Foes);
            var pc = GetComponent<PlayerController>();
            if (c2.Viewer == null && pc != null && pc.AimCamera != null) c2.Viewer = pc.AimCamera.transform;
            c2.Owner = SplitScreen.Second; if (SplitScreen.First != null) c1.Owner = SplitScreen.First;
        }
    }
}
