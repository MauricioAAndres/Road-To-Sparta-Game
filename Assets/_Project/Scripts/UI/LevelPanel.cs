using System.Collections.Generic;
using Gladiator.Core;
using Gladiator.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// The levels on the screen: "+12 EXP" as experience comes in, the "¡NIVEL 4!" call when a level is reached, and
    /// the panel to spend the points (P, or from the pause menu): strength, resistance or agility, one point at a time,
    /// then ACEPTAR. Offline the game stops while the panel is open. Drawn over everything at the window's resolution.
    /// </summary>
    public class LevelPanel : MonoBehaviour
    {
        public static LevelPanel Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.panel != null && Instance.panel.activeSelf;

        static readonly StatType[] Order = { StatType.Strength, StatType.Resistance, StatType.Agility };
        static readonly string[] What =
        {
            "+6% DE DAÑO POR PUNTO",
            "+8 DE VIDA POR PUNTO",
            "+4% DE VELOCIDAD DE ATAQUE Y MAS RAPIDO AL CORRER",
        };

        GameObject panel, call;
        Text callTitle, callSub, title, points, help;
        readonly Text[] rowName = new Text[3], rowValue = new Text[3], rowWhat = new Text[3];
        Text accept;
        readonly int[] pending = new int[3];
        int sel;
        float callT;
        float pausedScale = 1f;
        bool paused;

        class Pop { public Text T; public float Age; }
        readonly List<Pop> pops = new List<Pop>();
        RectTransform popRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("LevelPanel");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LevelPanel>();
            Instance.Build();
        }

        void OnEnable() { Experience.Gained += OnGained; Experience.LevelUp += OnLevel; }
        void OnDisable() { Experience.Gained -= OnGained; Experience.LevelUp -= OnLevel; }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 700;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 1f;
            var root = (RectTransform)transform;

            // the experience coming in: small lines rising at the right
            popRoot = new GameObject("Pops", typeof(RectTransform)).GetComponent<RectTransform>();
            popRoot.SetParent(root, false);
            PS2UI.Anchored(popRoot, new Vector2(1f, 0.5f), new Vector2(-60, 40), new Vector2(500, 300));

            // the level call
            call = new GameObject("LevelCall", typeof(RectTransform));
            call.transform.SetParent(root, false);
            var crt = (RectTransform)call.transform;
            PS2UI.Anchored(crt, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1100, 170));
            var cbg = call.AddComponent<Image>();
            cbg.color = new Color(0.04f, 0.02f, 0.01f, 0.78f);
            var cl1 = PS2UI.Rect(crt, "Line", Gold(0.9f)); PS2UI.Anchored(cl1, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1100, 4));
            var cl2 = PS2UI.Rect(crt, "Line", Gold(0.9f)); PS2UI.Anchored(cl2, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1100, 4));
            callTitle = Words(crt, 76, new Vector2(0.5f, 0.5f), new Vector2(0, 28), Gold(1f), FontStyle.Bold);
            callSub = Words(crt, 30, new Vector2(0.5f, 0.5f), new Vector2(0, -46), new Color(0.97f, 0.92f, 0.8f), FontStyle.Normal);
            call.SetActive(false);

            // the points: a small box on the right, the game goes on (I or P opens it, 1 2 3 spend a point)
            panel = new GameObject("Points", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            var box = PS2UI.Rect(panel.transform, "Box", new Color(0.06f, 0.035f, 0.02f, 0.88f));
            PS2UI.Anchored((RectTransform)panel.transform, new Vector2(1f, 0.5f), new Vector2(-40, 60), new Vector2(760, 450));
            PS2UI.Stretch(box);
            var b1 = PS2UI.Rect(box, "Line", Gold(0.9f)); PS2UI.Anchored(b1, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(760, 4));
            var b2 = PS2UI.Rect(box, "Line", Gold(0.9f)); PS2UI.Anchored(b2, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(760, 4));
            title = Words(box, 40, new Vector2(0.5f, 1f), new Vector2(0, -18), Gold(1f), FontStyle.Bold);
            points = Words(box, 26, new Vector2(0.5f, 1f), new Vector2(0, -72), new Color(0.97f, 0.92f, 0.8f), FontStyle.Normal);
            for (int i = 0; i < 3; i++)
            {
                float y = -120 - i * 82;
                rowName[i] = Words(box, 34, new Vector2(0f, 1f), new Vector2(40, y), Color.white, FontStyle.Bold);
                rowName[i].alignment = TextAnchor.MiddleLeft;
                ((RectTransform)rowName[i].transform).sizeDelta = new Vector2(480, 44);
                rowValue[i] = Words(box, 34, new Vector2(1f, 1f), new Vector2(-40, y), Color.white, FontStyle.Bold);
                rowValue[i].alignment = TextAnchor.MiddleRight;
                ((RectTransform)rowValue[i].transform).sizeDelta = new Vector2(200, 44);
                rowWhat[i] = Words(box, 20, new Vector2(0f, 1f), new Vector2(100, y - 40), new Color(0.85f, 0.8f, 0.7f), FontStyle.Italic);
                rowWhat[i].alignment = TextAnchor.MiddleLeft;
                ((RectTransform)rowWhat[i].transform).sizeDelta = new Vector2(600, 26);
            }
            accept = Words(box, 2, new Vector2(0.5f, 0f), new Vector2(0, -100), Color.clear, FontStyle.Normal);
            help = Words(box, 20, new Vector2(0.5f, 0f), new Vector2(0, 14), new Color(0.85f, 0.8f, 0.7f), FontStyle.Normal);
            panel.SetActive(false);
        }

        static Color Gold(float a) => new Color(1f, 0.8f, 0.32f, a);

        static Text Words(Transform parent, int size, Vector2 anchor, Vector2 pos, Color c, FontStyle style)
        {
            var t = PS2UI.Text(parent, "", size, TextAnchor.MiddleCenter, anchor, pos, new Vector2(1000, size * 1.5f), c);
            t.fontStyle = style;
            t.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.75f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        void OnGained(int amount, string why)
        {
            var t = Words(popRoot, 30, new Vector2(1f, 0f), new Vector2(-10, 0), new Color(0.75f, 0.6f, 1f), FontStyle.Bold);
            t.alignment = TextAnchor.MiddleRight;
            t.text = "+" + amount + " EXP";
            pops.Add(new Pop { T = t });
            if (pops.Count > 6) { Destroy(pops[0].T.gameObject); pops.RemoveAt(0); }
        }

        void OnLevel(int level)
        {
            callTitle.text = "¡NIVEL " + level + "!";
            callSub.text = "+" + Experience.PointsPerLevel + " PUNTOS PARA REPARTIR   -   " + OpenKey() + (GameInput.UsingGamepad ? "" : " Y ELIGE CON 1, 2 O 3");
            callT = 4.5f;
            call.SetActive(true);
            Audio.AudioManager.Flat2D("horn_win", 0.55f);
        }

        static string OpenKey() => GameInput.UsingGamepad ? "MENU DE PAUSA" : "PULSA I";

        /// <summary>Shows the points box (I, P, or the pause menu). The game goes on behind it.</summary>
        public void Open()
        {
            if (panel.activeSelf) return;
            panel.SetActive(true);
            openedAt = Time.frameCount;
            Refresh();
            Debug.Log($"[XP] points box open: level {Experience.Level}, {Experience.Unspent} points");
        }

        public void Close() { if (panel.activeSelf) panel.SetActive(false); }

        /// <summary>One point on row <paramref name="row"/> (0 strength, 1 resistance, 2 agility), at once.</summary>
        public static bool SpendOne(int row)
        {
            if (row < 0 || row > 2 || Experience.Unspent <= 0) return false;
            var st = Order[row];
            if (!Experience.Spend(st == StatType.Strength ? 1 : 0, st == StatType.Agility ? 1 : 0, st == StatType.Resistance ? 1 : 0)) return false;
            var gm = GameManager.Instance;
            var p = Experience.Player;
            if (gm != null && p != null && p.isActiveAndEnabled) StatEffects.Refresh(p, gm.Profile);
            Audio.AudioManager.Flat2D("ui_select", 0.8f);
            return true;
        }

        // kept for the tests
        public void AddPending(int row) { SpendOne(row); Refresh(); }
        public void Confirm() { Close(); }

        int openedAt;

        void Refresh()
        {
            var gm = GameManager.Instance;
            int left = Experience.Unspent;
            title.text = "NIVEL " + Experience.Level + (left > 0 ? "  -  " + left + (left == 1 ? " PUNTO" : " PUNTOS") : "");
            points.text = "EXP " + Experience.Xp + " / " + Experience.Needed;
            for (int i = 0; i < 3; i++)
            {
                int now = gm != null ? StatEffects.Total(gm.Profile, Order[i]) : Experience.Bonus(Order[i]);
                rowName[i].text = (GameInput.UsingGamepad ? "" : "[" + (i + 1) + "]  ") + PlayerProfile.Label(Order[i]);
                rowName[i].color = left > 0 ? Gold(1f) : new Color(0.8f, 0.76f, 0.68f);
                rowValue[i].text = now.ToString();
                rowWhat[i].text = What[i];
            }
            help.text = left > 0 ? (GameInput.UsingGamepad ? "LOS PUNTOS SE REPARTEN EN EL MENU DE PAUSA" : "1 / 2 / 3  SUMAR UN PUNTO      I  CERRAR")
                                 : "SIN PUNTOS: SUBE DE NIVEL PARA GANAR MAS     I  CERRAR";
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // the experience lines rise and fade
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.Age += dt;
                var rt = (RectTransform)p.T.transform;
                rt.anchoredPosition = new Vector2(-10, p.Age * 60f);
                var c = p.T.color; c.a = Mathf.Clamp01(2.2f - p.Age); p.T.color = c;
                if (p.Age > 2.2f) { Destroy(p.T.gameObject); pops.RemoveAt(i); }
            }
            if (callT > 0f)
            {
                callT -= dt;
                var g = call.GetComponent<Image>();
                float a = Mathf.Clamp01(callT / 0.6f);
                g.color = new Color(0.04f, 0.02f, 0.01f, 0.78f * a);
                callTitle.color = Gold(a); callSub.color = new Color(0.97f, 0.92f, 0.8f, a);
                if (callT <= 0f) call.SetActive(false);
            }

            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool pKey = kb != null && kb.pKey.wasPressedThisFrame, iKey = GameInput.InfoPressed;
            if (!panel.activeSelf)
            {
                // I opens it when there are points to spend (P always)
                if ((pKey || (iKey && Experience.Unspent > 0)) && CanOpen()) Open();
                return;
            }
            bool toggle = pKey || iKey; // I (or P) again closes it, points or not
            if (Time.frameCount == openedAt) return;
            if (toggle || GameInput.Paused || (kb != null && kb.escapeKey.wasPressedThisFrame) || TitleScreen.Open || ScreenCard.Showing) { Close(); return; }
            for (int d = 1; d <= 3; d++)
                if (GameInput.DigitPressed(d)) SpendOne(d - 1);
            Refresh();
        }

        /// <summary>P works in play (not on the title, under a card, in the pause menu or with no hero on the field).</summary>
        static bool CanOpen()
        {
            if (TitleScreen.Open || ScreenCard.Showing || GameInput.Paused || ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen) return false;
            return Experience.Player != null || Object.FindAnyObjectByType<StatsPanel>() != null;
        }
    }
}

namespace Gladiator.UI
{
    /// <summary>-xptest: into the pass, a level comes, the points panel, three points spent; photographs and numbers.</summary>
    public class XpAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-xptest") < 0) return;
            if (FindAnyObjectByType<XpAutoTest>() != null) return;
            var go = new GameObject("XpAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<XpAutoTest>();
        }

        static void Log(string s) => Debug.Log("[XPTEST] " + s);
        static System.Collections.IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        System.Collections.IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_xp_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        System.Collections.IEnumerator Start()
        {
            Gladiator.Progression.Experience.ResetForTest();
            yield return Wait(1.5f);
            Gladiator.Arena.Prologue.StartOffline();
            yield return Wait(8f);
            var gm = Core.GameManager.Instance;
            var p = Gladiator.Progression.Experience.Player;
            Log($"start: level {Gladiator.Progression.Experience.Level} xp {Gladiator.Progression.Experience.Xp}/{Gladiator.Progression.Experience.Needed} player={(p != null ? p.DisplayName : "-")} hp {p?.Health.Max:0} dmg x{p?.DamageMultiplier:0.00}");
            float hp0 = p != null ? p.Health.Max : 0f, dmg0 = p != null ? p.DamageMultiplier : 0f;
            Gladiator.Progression.Experience.Gain(40, "prueba");
            yield return Wait(0.6f);
            Gladiator.Progression.Experience.Gain(90, "prueba");
            yield return Wait(0.8f);
            Log($"after 130 xp: level {Gladiator.Progression.Experience.Level} (expected 2) xp {Gladiator.Progression.Experience.Xp}/{Gladiator.Progression.Experience.Needed} points {Gladiator.Progression.Experience.Unspent} (expected 3)");
            yield return Shot("01_subes_de_nivel");
            yield return Wait(4.5f);
            var lp = LevelPanel.Instance;
            lp.Open();
            lp.AddPending(0); lp.AddPending(0); lp.AddPending(1); lp.AddPending(2); // the fourth one does not fit
            yield return Wait(0.5f);
            Log($"panel open={LevelPanel.IsOpen} timeScale={Time.timeScale}");
            yield return Shot("02_repartir_puntos");
            lp.Confirm();
            yield return Wait(0.5f);
            Log($"spent: FUE +{Gladiator.Progression.Experience.Bonus(Gladiator.Progression.StatType.Strength)} (expected 2) RES +{Gladiator.Progression.Experience.Bonus(Gladiator.Progression.StatType.Resistance)} (expected 1) AGI +{Gladiator.Progression.Experience.Bonus(Gladiator.Progression.StatType.Agility)} (expected 0), points left {Gladiator.Progression.Experience.Unspent}");
            if (p != null) Log($"player: hp max {hp0:0} -> {p.Health.Max:0} (expected +8), damage x{dmg0:0.00} -> x{p.DamageMultiplier:0.00} (expected +0.12), panel open={LevelPanel.IsOpen} timeScale={Time.timeScale}");
            yield return Wait(1f);
            var gh = FindAnyObjectByType<GameHUD>();
            if (gh != null) gh.InfoOpen = true; // the I panel: below the bars
            yield return Wait(0.6f);
            yield return Shot("03_hud");
            if (gh != null) gh.InfoOpen = false;
            Log("DONE");
            Application.Quit(0);
        }
    }
}
