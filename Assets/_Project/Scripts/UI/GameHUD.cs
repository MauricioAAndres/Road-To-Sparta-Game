using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// Flat, square, no-gradient HUD. The canvas renders into the low-res game RenderTexture,
    /// so text and bars come out chunky and pixelated like a PS2 bitmap-font HUD.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public static readonly Color PlayerColor = new Color(0.82f, 0.12f, 0.08f); // the player's health: red
        public static readonly Color EnemyColor = new Color(0.8f, 0.14f, 0.1f);

        class Bar
        {
            public Fighter F;
            public RectTransform Fill, Trail;
            public Text Label;
            public float TrailValue = 1f;
        }

        readonly List<Bar> bars = new List<Bar>();
        Font font;
        Fighter player;
        PlayerController controller;
        Text weaponText, promptText, msgText, bannerTitle, bannerSub;
        GameObject banner;
        float msgTimer;

        /// <summary>The player's health bar is not shown (the prologue: he cannot die there); his name stays.</summary>
        [System.NonSerialized] public bool HideHealth;

        public void Init(Camera cam, Fighter playerFighter, PlayerController pc, IList<Fighter> enemies)
        {
            player = playerFighter;
            controller = pc;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.pixelPerfect = true;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            var root = (RectTransform)transform;

            hudRoot = root;
            bars.Add(MakeBar(root, player, new Vector2(0, 1), new Vector2(10, -8), 190, PlayerColor, TextAnchor.UpperLeft));
            ResetEnemies(enemies);
            statusText = MakeText(root, "", 13, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(520, 18), new Color(1f, 0.85f, 0.4f));
            // the compass (the road turns it on): where the objective lies, without distances
            Compass = CompassBar.Create(root, font, -28f);
            Compass.gameObject.SetActive(false);

            // Tab held: the state and what is carried (hidden the rest of the time, the screen stays clean)
            infoRoot = new GameObject("InfoPanel", typeof(RectTransform));
            infoRoot.transform.SetParent(root, false);
            var irt = (RectTransform)infoRoot.transform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = irt.offsetMax = Vector2.zero;
            var infoBg = Rect(irt, "Bg", new Color(0f, 0f, 0f, 0.55f));
            infoBg.anchorMin = infoBg.anchorMax = infoBg.pivot = new Vector2(0, 1);
            infoBg.anchoredPosition = new Vector2(6, -74); infoBg.sizeDelta = new Vector2(540, 226); // under the health, stamina and experience bars
            weaponText = MakeText(irt, "", 13, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(10, -78), new Vector2(520, 18), Color.white);
            StatsPanel.Create(irt, new Vector2(0, 1), new Vector2(10, -98));
            itemsText = MakeText(irt, "", 12, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(10, -206), new Vector2(520, 70), new Color(1f, 0.9f, 0.65f));
            itemsText.verticalOverflow = VerticalWrapMode.Overflow;
            infoRoot.SetActive(false);
            Inventory = InventoryView.Create(root, this, player); // the I panel: the inventory in words (the game goes on)
            chargeText = MakeText(root, "", 14, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(500, 20), new Color(1f, 0.8f, 0.35f));
            // the stamina, a thin yellow bar under the health
            var sFrame = Rect(root, "StaminaFrame", new Color(0.05f, 0.03f, 0.02f));
            sFrame.anchorMin = sFrame.anchorMax = sFrame.pivot = new Vector2(0, 1);
            sFrame.anchoredPosition = new Vector2(10, -40); sFrame.sizeDelta = new Vector2(190, 8);
            var sBg = Rect(sFrame, "Bg", new Color(0.22f, 0.18f, 0.06f));
            Inset(sBg, 1.5f);
            staminaFill = Rect(sBg, "Fill", StaminaColor);
            staminaFill.anchorMin = Vector2.zero; staminaFill.anchorMax = Vector2.one;
            staminaFill.offsetMin = staminaFill.offsetMax = Vector2.zero;
            staminaFill.pivot = new Vector2(0f, 0.5f);
            Fighter.AnyExhausted += OnExhausted;
            // the experience, a thin violet bar under the stamina, the level and the points to spend beside it
            var xFrame = Rect(root, "XpFrame", new Color(0.05f, 0.03f, 0.02f));
            xFrame.anchorMin = xFrame.anchorMax = xFrame.pivot = new Vector2(0, 1);
            xFrame.anchoredPosition = new Vector2(10, -50); xFrame.sizeDelta = new Vector2(190, 6);
            var xBg = Rect(xFrame, "Bg", new Color(0.12f, 0.08f, 0.2f));
            Inset(xBg, 1f);
            xpFill = Rect(xBg, "Fill", XpColor);
            xpFill.anchorMin = Vector2.zero; xpFill.anchorMax = Vector2.one;
            xpFill.offsetMin = xpFill.offsetMax = Vector2.zero;
            xpFill.pivot = new Vector2(0f, 0.5f);
            xpText = MakeText(root, "", 10, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(206, -46), new Vector2(200, 14), new Color(0.82f, 0.72f, 1f));
            infoHint = MakeText(root, "", 10, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(10, -60), new Vector2(300, 14), new Color(0.85f, 0.8f, 0.7f, 0.8f));
            promptText = MakeText(root, "", 14, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(400, 20), new Color(1f, 0.92f, 0.5f));
            // subtitles: at the foot of the screen (above the controls line), out of the way of the action
            msgText = MakeText(root, "", 16, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(760, 22), new Color(1f, 0.85f, 0.3f));
            var msgOutline = msgText.gameObject.AddComponent<Outline>();
            msgOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            msgOutline.effectDistance = new Vector2(1, -1);
            Dialogue = DialogueBox.Create(root, font);

            hintText = MakeText(root,
                "WASD mover  RATON apuntar  CLIC IZQ ligero  CLIC DER fuerte  F patada  SHIFT bloquear  ESPACIO saltar/escalar  CTRL esquivar  C agacharse  T burla (mantener: elegir)  G soltar/lanzar  E recoger",
                10, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(1000, 14), new Color(0.85f, 0.8f, 0.7f));

            hintText.gameObject.SetActive(false); // (the line of every control is not shown: the prompts say what E does where it matters)

            banner = new GameObject("Banner", typeof(RectTransform));
            banner.transform.SetParent(root, false);
            var brt = (RectTransform)banner.transform;
            brt.anchorMin = new Vector2(0, 0.5f); brt.anchorMax = new Vector2(1, 0.5f);
            brt.sizeDelta = new Vector2(0, 76); brt.anchoredPosition = Vector2.zero;
            banner.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            bannerTitle = MakeText(brt, "", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(600, 40), Color.white);
            bannerSub = MakeText(brt, "", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -24), new Vector2(600, 18), Color.white);
            banner.SetActive(false);
        }

        Bar MakeBar(RectTransform parent, Fighter f, Vector2 corner, Vector2 offset, float width, Color color, TextAnchor align)
        {
            var container = new GameObject("Bar_" + f.DisplayName, typeof(RectTransform));
            container.transform.SetParent(parent, false);
            var crt = (RectTransform)container.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = corner;
            crt.anchoredPosition = offset;
            crt.sizeDelta = new Vector2(width, 30);

            var label = MakeText(crt, f.DisplayName.ToUpper(), 12, align, new Vector2(corner.x, 1), Vector2.zero, new Vector2(width, 14), Color.white);

            var frame = Rect(crt, "Frame", new Color(0.05f, 0.03f, 0.02f));
            frame.anchorMin = new Vector2(0, 0); frame.anchorMax = new Vector2(1, 0);
            frame.pivot = new Vector2(0.5f, 0); frame.sizeDelta = new Vector2(0, 14); frame.anchoredPosition = Vector2.zero;

            var bg = Rect(frame, "Bg", new Color(0.25f, 0.06f, 0.04f));
            Inset(bg, 2);
            var trail = Rect(bg, "Trail", new Color(0.95f, 0.92f, 0.85f));
            var fill = Rect(bg, "Fill", color);
            foreach (var r in new[] { trail, fill })
            {
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
                if (corner.x > 0.5f) r.pivot = new Vector2(1, 0.5f);
            }
            return new Bar { F = f, Fill = fill, Trail = trail, Label = label };
        }

        static RectTransform Rect(Transform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        static void Inset(RectTransform r, float px)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(px, px); r.offsetMax = new Vector2(-px, -px);
        }

        Text MakeText(RectTransform parent, string s, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, Color c)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = c;
            t.text = s;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = Color.black;
            sh.effectDistance = new Vector2(1, -1);
            return t;
        }

        RectTransform hudRoot;
        Text statusText;
        readonly List<GameObject> enemyBarObjects = new List<GameObject>();

        public int EnemyBarCount => bars.Count - 1;
        /// <summary>Bars with the rivals' health on the right (off: the screen does not tell how hurt they are).</summary>
        public static bool ShowEnemyBars = false;
        GameObject infoRoot;
        Text itemsText, chargeText, infoHint;
        /// <summary>The Tab panel is open (state, stats, things carried).</summary>
        public bool InfoShown => Inventory != null && Inventory.gameObject.activeSelf;
        /// <summary>The I panel (the inventory).</summary>
        public InventoryView Inventory { get; private set; }

        /// <summary>Rebuilds the opponents' health bars (waves bring new ones); tighter spacing when there are many.</summary>
        public void ResetEnemies(IList<Fighter> enemies)
        {
            foreach (var go in enemyBarObjects) if (go != null) Destroy(go);
            enemyBarObjects.Clear();
            bars.RemoveAll(b => b.F != player);
            if (!ShowEnemyBars) return; // the rivals' health is read from how they move, not from a bar
            float step = enemies.Count <= 4 ? 34f : Mathf.Max(22f, 300f / enemies.Count);
            for (int i = 0; i < enemies.Count; i++)
            {
                int before = hudRoot.childCount;
                bars.Add(MakeBar(hudRoot, enemies[i], new Vector2(1, 1), new Vector2(-10, -8 - i * step), 190, EnemyColor, TextAnchor.UpperRight));
                for (int c = before; c < hudRoot.childCount; c++) enemyBarObjects.Add(hudRoot.GetChild(c).gameObject);
            }
        }

        /// <summary>A line at the top centre (wave counter).</summary>
        public string Status => statusText != null ? statusText.text : "";
        public RectTransform StatusRect => statusText != null ? statusText.rectTransform : null;
        public void SetStatus(string s) { if (statusText != null) statusText.text = s; if (Mirror != null && Mirror != this) Mirror.SetStatus(s); }

        /// <summary>Split screen: the other player's HUD, which shows the same status line (the waves, the score).</summary>
        [System.NonSerialized] public GameHUD Mirror;
        /// <summary>Split screen, chapter I: the second player's HUD also shows this one's story (the lines at the foot,
        /// the banners, the talking box). What is about this HUD's own player goes by <see cref="ShowOwn"/>.</summary>
        [System.NonSerialized] public GameHUD Echo;

        /// <summary>The HUD of <paramref name="f"/> (split screen: each player has his own); else any.</summary>
        public static GameHUD For(Fighter f)
        {
            foreach (var h in FindObjectsByType<GameHUD>(FindObjectsSortMode.None)) if (f != null && h.player == f) return h;
            return FindAnyObjectByType<GameHUD>();
        }

        /// <summary>Split screen: the HUD has half the width; the status line goes to the top right, clear of the name and bars.</summary>
        public void FitHalf()
        {
            if (statusText == null) return;
            var rt = statusText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-10f, -8f);
            rt.sizeDelta = new Vector2(440f, 18f);
            statusText.alignment = TextAnchor.UpperRight;
            // the lines at the foot (the crowd, the prompts) and the banner: as wide as the half, wrapping onto a
            // second line instead of running off the edge
            Fit(msgText, 14, 26f, 44f);
            Fit(promptText, 13, 74f, 36f);
            if (bannerTitle != null) { Fit(bannerTitle, 26, 0f, 40f, true); bannerTitle.rectTransform.anchoredPosition = new Vector2(0f, 10f); }
            if (bannerSub != null) { Fit(bannerSub, 12, 0f, 30f, true); bannerSub.rectTransform.anchoredPosition = new Vector2(0f, -26f); }
            // the compass (chapter I): under the bars and the hints, a little smaller, not over the life and the stamina
            if (Compass != null) { var c = (RectTransform)Compass.transform; c.anchoredPosition = new Vector2(0f, -122f); c.localScale = Vector3.one * 0.85f; }
        }

        /// <summary>A text across its parent's width (less a margin), wrapping: <paramref name="y"/> up from the foot, or
        /// round the middle when <paramref name="middle"/>.</summary>
        static void Fit(Text t, int size, float y, float height, bool middle = false)
        {
            if (t == null) return;
            var rt = t.rectTransform;
            float ay = middle ? 0.5f : 0f;
            rt.anchorMin = new Vector2(0f, ay); rt.anchorMax = new Vector2(1f, ay);
            rt.pivot = new Vector2(0.5f, middle ? 0.5f : 0f);
            rt.sizeDelta = new Vector2(-24f, height);
            rt.anchoredPosition = new Vector2(0f, y);
            t.fontSize = Mathf.Min(t.fontSize, size);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
        }

        /// <summary>The talking box with the portrait (the lines "NAME: text" of the characters go there).</summary>
        public DialogueBox Dialogue { get; private set; }
        /// <summary>The compass at the top (off unless a mode turns it on).</summary>
        public CompassBar Compass { get; private set; }

        /// <summary>The line at the foot (tests: does it fit its half?).</summary>
        public Text MessageText => msgText;

        public void ShowMessage(string s, float duration = 1.5f)
        {
            if (Echo != null && Echo != this && !(Dialogue != null && Dialogue.Echo != null && DialogueBox.Split(s, out _, out _))) Echo.ShowMessage(s, duration);
            ShowOwn(s, duration);
        }

        /// <summary>A line at the foot for this HUD's player only (split screen: not echoed to the other half).</summary>
        public void ShowOwn(string s, float duration = 1.5f)
        {
            s = Gladiator.Character.PlayerVoice.Adapt(s);
            if (msgText == null) return;
            if (Dialogue != null && DialogueBox.Split(s, out var who, out var said)) { Dialogue.Say(who, said, duration); return; }
            msgText.text = s;
            msgTimer = duration;
        }

        /// <summary>The big banner for this HUD's player only (split screen: not on the other half).</summary>
        public void ShowOwnBanner(string title, string sub, Color color) { var e = Echo; Echo = null; ShowBanner(title, sub, color); Echo = e; }
        public void HideOwnBanner() { if (banner != null) banner.SetActive(false); }

        public void ShowBanner(string title, string sub, Color color)
        {
            if (Echo != null && Echo != this) Echo.ShowBanner(title, sub, color);
            banner.SetActive(true);
            bannerTitle.text = Gladiator.Character.PlayerVoice.Adapt(title);
            bannerTitle.color = color;
            bannerSub.text = Gladiator.Character.PlayerVoice.Adapt(sub);
        }

        public void HideBanner() { if (banner != null) banner.SetActive(false); if (Echo != null && Echo != this) Echo.HideBanner(); }
        static string BodyNoun(Fighter f) => f.DisplayName.ToUpperInvariant() + (f.IsAlive ? " (DESMAYADO)" : "");

        // ---- stamina
        public static readonly Color StaminaColor = new Color(0.95f, 0.78f, 0.18f);
        RectTransform staminaFill;
        float staminaFlash;

        void OnExhausted(Fighter f)
        {
            if (f == null || player == null) return;
            if (f == player) { ShowOwn("¡SIN RESISTENCIA!  BAJA LA GUARDIA UN MOMENTO", 1.8f); staminaFlash = 1f; }
            else if (Vector3.Distance(f.transform.position, player.transform.position) < 8f) ShowOwn("¡" + f.DisplayName.ToUpper() + " SE QUEDA SIN RESISTENCIA!", 1.6f);
        }

        void OnDestroy() { Fighter.AnyExhausted -= OnExhausted; }

        static readonly Color XpColor = new Color(0.62f, 0.42f, 1f);
        RectTransform xpFill;
        Text xpText;
        float xpShown = -1f;

        void UpdateXp(float dt)
        {
            if (xpFill == null) return;
            float k = Gladiator.Progression.Experience.Fraction;
            // a new level: the bar runs to the end first, then starts again
            xpShown = xpShown < 0f ? k : (k < xpShown - 0.001f ? Mathf.MoveTowards(xpShown, 1.001f, dt * 1.5f) : Mathf.MoveTowards(xpShown, k, dt * 0.8f));
            if (xpShown > 1f) xpShown = 0f;
            xpFill.anchorMax = new Vector2(Mathf.Clamp01(xpShown), 1f);
            int pts = Gladiator.Progression.Experience.Unspent;
            string bless = Gladiator.Progression.Blessings.Line();
            xpText.text = "NV " + Gladiator.Progression.Experience.Level + (pts > 0 ? "   +" + pts + " PUNTOS " + (GameInput.UsingGamepad ? "(PAUSA)" : "(I)") : "") + (bless.Length > 0 ? "   " + bless : "");
            xpText.color = pts > 0 && ((int)(Time.unscaledTime * 2f) & 1) == 0 ? new Color(1f, 0.85f, 0.35f) : new Color(0.82f, 0.72f, 1f);
        }

        void UpdateStamina(float dt)
        {
            if (staminaFill == null || player == null) return;
            float k = Mathf.Clamp01(player.Stamina / Fighter.StaminaMax);
            staminaFill.anchorMax = new Vector2(k, 1f);
            staminaFlash = Mathf.Max(0f, staminaFlash - dt);
            var img = staminaFill.GetComponent<Image>();
            if (img != null) img.color = k < 0.25f || staminaFlash > 0f ? Color.Lerp(StaminaColor, new Color(1f, 0.35f, 0.1f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f)) : StaminaColor;
        }

        Text hintText;
        bool hintShoulder;
        int hintVersion = -1;

        void Update()
        {
            // the split screen: each HUD speaks of its own player's keys or buttons
            var prevSeat = GameInput.Enter(controller != null ? controller.Seat : GameInput.Seat.All);
            try { Tick(); }
            finally { GameInput.Leave(prevSeat); }
        }

        void Tick()
        {
            if (hintText != null && (hintShoulder != GameSettings.ShoulderCamera || hintVersion != InputBindings.Version))
            {
                hintShoulder = GameSettings.ShoulderCamera;
                hintVersion = InputBindings.Version;
                string K(GameAction a) => InputBindings.Short(a);
                string move = K(GameAction.MoveUp) + K(GameAction.MoveLeft) + K(GameAction.MoveDown) + K(GameAction.MoveRight);
                if (move.Length > 4) move = K(GameAction.MoveUp) + "/" + K(GameAction.MoveLeft) + "/" + K(GameAction.MoveDown) + "/" + K(GameAction.MoveRight);
                hintText.text = move + " mover  " + (hintShoulder ? "RATON camara  " + K(GameAction.LockOn) + " fijar" : "RATON apuntar  " + K(GameAction.LockOn) + "+RATON girar camara") +
                    "  " + K(GameAction.Light) + " ligero  " + K(GameAction.Heavy) + " fuerte  " + K(GameAction.Kick) + " patada  " +
                    K(GameAction.Block) + " bloquear  " + K(GameAction.Block) + "+" + K(GameAction.Light) + " golpe sobre el escudo  " +
                    K(GameAction.Phalanx) + " falange (dentro: " + K(GameAction.Kick) + " empujar, " + K(GameAction.Taunt) + " aguantar)  " + K(GameAction.Jump) + " saltar  " + K(GameAction.Dodge) + " esquivar  " +
                    K(GameAction.Crouch) + " agacharse  " + K(GameAction.Taunt) + " burla (mantener: elegir)  " + K(GameAction.Activity) + " acciones  " + K(GameAction.Walk) + " caminar/correr  " + K(GameAction.Drop) + " soltar/lanzar  " +
                    K(GameAction.Interact) + " recoger";
            }
            float dt = Time.unscaledDeltaTime;
            foreach (var b in bars)
            {
                if (b.F == null) continue;
                if (b.F == player)
                {
                    var frame = b.Fill.parent.parent.gameObject;
                    if (frame.activeSelf == HideHealth) frame.SetActive(!HideHealth);
                }
                float v = b.F.Health.Normalized;
                b.TrailValue = b.TrailValue > v ? Mathf.MoveTowards(b.TrailValue, v, dt * 0.45f) : v;
                SetFill(b.Fill, v, b);
                SetFill(b.Trail, b.TrailValue, b);
                b.Label.color = b.F.IsAlive ? Color.white : new Color(0.5f, 0.5f, 0.5f);
            }

            UpdateStamina(Time.unscaledDeltaTime);
            UpdateXp(Time.unscaledDeltaTime);
            if (GameInput.InfoPressed && !GameInput.Paused) infoOpen = !infoOpen;
            if (GameInput.Paused) infoOpen = false;
            bool info = (infoOpen || ForceInfo) && !GameInput.Paused;
            // an extra line in the panel and what E does there (the road: camp)
            if (info && InfoAction != null && GameInput.InteractPressed) InfoAction();
            if (infoRoot != null && infoRoot.activeSelf) infoRoot.SetActive(false);
            if (Inventory != null) Inventory.Show(info && !MapOpen);
            if (infoHint != null)
            {
                string key = InputBindings.ShortNow(GameAction.Info);
                string mk = InputBindings.ShortNow(GameAction.Map);
                infoHint.text = info || MapOpen || key == "-" ? "" : "(" + key + ") INVENTARIO" + (MapAvailable && mk != "-" ? "   (" + mk + ") MAPA" : "");
            }
            if (player != null)
            {
                string charge = "";
                if (player.Charging) charge = "TENSANDO " + Mathf.RoundToInt(player.ChargeLevel * 100f) + "%";
                if (player.MeleeCharging) charge = player.PowerCharged ? "¡GOLPE DEMOLEDOR LISTO! (suelta)" : "CARGANDO " + Mathf.RoundToInt(player.ChargeLevel * 100f) + "%";
                if (chargeText != null) chargeText.text = charge;
                if (info)
                {
                    var w = player.CurrentWeapon;
                    string arms = w != null ? w.Stats.Name.ToUpper() + (player.WeaponInHand ? "" : " (GUARDADA)") : "PUÑOS";
                    if (player.OffWeapon != null) arms += " + " + player.OffWeapon.Stats.Name.ToUpper();
                    if (player.EquippedShield != null) arms += " + " + player.EquippedShield.Stats.Name.ToUpper();
                    string weight = "";
                    if (player.Armor != null && player.Armor.Count > 0)
                        weight = "   PESO " + player.Armor.Weight.ToString("0.#") + " kg (-" + Mathf.RoundToInt(35f * player.ArmorLoad) + "% vel)";
                    float hp = player.Health.Current, max = Mathf.Max(1f, player.Health.Max);
                    weaponText.text = "ARMA: " + arms + weight +
                                      "    HP " + Mathf.CeilToInt(hp) + "/" + Mathf.CeilToInt(max) + " (" + Mathf.RoundToInt(100f * hp / max) + "%)";
                    itemsText.text = ItemsLine() + (InfoExtra != null ? "\n\n" + InfoExtra() : "");
                }
            }

            var nearby = controller != null ? controller.NearbyWeapon : null;
            promptText.text = !string.IsNullOrEmpty(PromptOverride) ? PromptOverride
                : controller != null && controller.NearbyVictim != null && player != null && player.IsAlive
                ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + "ABATIR    " + (GameInput.UsingGamepad ? "(A) " : "[E] ") + "MANTENIDO: EJECUTAR"
                : nearby != null && player != null && player.IsAlive
                ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + "RECOGER " + nearby.Stats.Name.ToUpper()
                : player != null && player.Hauling != null
                ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + "SOLTAR: " + BodyNoun(player.Hauling) + "    " + (GameInput.UsingGamepad ? "(ATAQUE) " : "[" + InputBindings.Short(GameAction.Light) + "] ") + "LANZAR"
                : controller != null && controller.NearbyBody != null && player != null && player.IsAlive
                ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + "CARGAR: " + BodyNoun(controller.NearbyBody)
                : controller != null && controller.NearbyHorse != null && player != null && player.IsAlive
                ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + (controller.NearbyHorse.Wagon ? (controller.NearbyHorse.RightSide(player) ? "SUBIR AL CARRO (ACOMPAÑANTE: MIRAR O ARCO)" : "SUBIR AL CARRO (CONDUCIR)") : controller.NearbyHorse.Rider != null ? "SUBIR A LA GRUPA" : "MONTAR A CABALLO")
                : player != null && player.Mounted != null && player.MountAnim >= 1f
                ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + (player.RideSpeedNow < 3.5f ? (player.Mounted.Wagon ? "BAJAR DEL CARRO" : "BAJAR DEL CABALLO") : (player.Mounted.Wagon ? "SALTAR DEL CARRO" : "SALTAR DEL CABALLO"))
                  + (!player.Pillion && (player.CurrentWeapon == null || player.Sheathed) ? "    " + (GameInput.UsingGamepad ? "(L3) MANTENIDO" : "[ESPACIO] MANTENIDO") + " GALOPE TENDIDO" : "")
                : "";

            // with the talking box up, the other lines at the foot of the screen move up above it
            float lift = Dialogue != null && Dialogue.Visible ? DialogueBox.Height + 50f : 0f; // above the box and its portrait
            if (msgText.rectTransform.anchoredPosition.y != 26f + lift)
            {
                msgText.rectTransform.anchoredPosition = new Vector2(0, 26f + lift);
                promptText.rectTransform.anchoredPosition = new Vector2(0, 70f + lift);
                chargeText.rectTransform.anchoredPosition = new Vector2(0, 96f + lift);
            }
            if (msgTimer > 0f)
            {
                msgTimer -= dt;
                var c = msgText.color;
                c.a = Mathf.Clamp01(msgTimer * 2f);
                msgText.color = c;
            }
            else msgText.text = "";
        }

        bool infoOpen;
        /// <summary>A prompt that wins over picking weapons up (the siege: throw the ladder down).</summary>
        [System.NonSerialized] public string PromptOverride;
        /// <summary>The panel is open (I).</summary>
        public bool InfoOpen { get => infoOpen; set => infoOpen = value; }
        /// <summary>A line more at the foot of the panel (the road: camping), and what E does while it is open.</summary>
        public System.Func<string> InfoExtra;
        public System.Action InfoAction;

        /// <summary>There is a map here (chapter I): the hint tells its key. Open: it covers the screen.</summary>
        public static bool MapAvailable, MapOpen;

        /// <summary>Tests: keep the Tab panel open.</summary>
        public static bool ForceInfo;

        /// <summary>The things carried: the weapons (in the hand, at the belt, on the back), the shield and the armour.</summary>
        string ItemsLine()
        {
            var sb = new System.Text.StringBuilder("OBJETOS\n");
            var w = player.CurrentWeapon;
            if (w != null) sb.Append("  ").Append(w.Stats.Name.ToUpper()).Append(player.WeaponInHand ? "  (EN LA MANO)" : "  (GUARDADA)").Append('\n');
            if (player.OffWeapon != null) sb.Append("  ").Append(player.OffWeapon.Stats.Name.ToUpper()).Append("  (MANO IZQUIERDA)\n");
            var sw = player.GetComponent<WeaponSwap>();
            if (sw != null && sw.Spare != null)
            {
                var s = sw.Spare.Stats;
                bool back = s.Grip != Grip.OneHand || s.IsBow;
                sb.Append("  ").Append(s.Name.ToUpper()).Append(back ? "  (A LA ESPALDA)" : "  (EN LA CINTURA)").Append("   [")
                  .Append(InputBindings.Short(GameAction.Swap)).Append(" CAMBIAR]\n");
            }
            if (player.EquippedShield != null) sb.Append("  ").Append(player.EquippedShield.Stats.Name.ToUpper()).Append(player.EquippedShield.OnBack ? "  (ESPALDA)" : "  (EN EL BRAZO)").Append('\n');
            if (player.Armor != null && player.Armor.Count > 0)
            {
                sb.Append("  ");
                bool first = true;
                foreach (var p in player.Armor.Pieces)
                {
                    if (p == null) continue;
                    if (!first) sb.Append(", ");
                    sb.Append(p.Name.ToUpper());
                    first = false;
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        static void SetFill(RectTransform r, float v, Bar b)
        {
            bool fromRight = r.pivot.x > 0.5f;
            if (fromRight) { r.anchorMin = new Vector2(1f - v, 0f); r.anchorMax = Vector2.one; }
            else { r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(v, 1f); }
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }
    }
}
