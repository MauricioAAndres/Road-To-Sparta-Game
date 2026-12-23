using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gladiator.UI
{
    /// <summary>
    /// The I panel, in words: the categories on the left (EQUIPADO, ARMAS, ARMADURA, ROPA, MOCHILA, MISION), their
    /// things in the middle (what is on him marked with a gold diamond) and the one chosen on the right, compared with
    /// what is worn in its place. The game goes on while it is open (nobody waits: they can hit him): it takes the arrow
    /// keys, E and G from the game while it is up, and the rest (WASD, the mouse) still moves and fights.
    /// </summary>
    public class InventoryView : MonoBehaviour
    {
        public static InventoryView Instance { get; private set; }
        public static readonly string[] Cats = { "EQUIPADO", "ARMAS", "ARMADURA", "ROPA", "MOCHILA", "MISION" };
        public const int CatWorn = 0, CatWeapons = 1, CatArmor = 2, CatClothes = 3, CatPack = 4, CatQuest = 5;

        static readonly string[] Keys = { "kb:upArrow", "kb:downArrow", "kb:leftArrow", "kb:rightArrow", "kb:e", "kb:g",
            "pad:dpad/up", "pad:dpad/down", "pad:dpad/left", "pad:dpad/right", "pad:buttonSouth", "pad:select",
            "mouse:leftButton", "mouse:rightButton" }; // (the mouse works the panel: it does not strike while it is open)
        const int Rows = 13;
        const float RowH = 19f;

        class Row { public string Text, Key, Desc; public Pack.Slot Slot; public bool Header, Quest; }

        GameHUD hud;
        Fighter player;
        RectTransform root;
        Text head, note, card, help;
        readonly Text[] catText = new Text[6];
        readonly Text[] rowText = new Text[Rows];
        readonly Text[] rowKg = new Text[Rows];
        readonly RectTransform[] rowBar = new RectTransform[Rows];
        RectTransform catBar, useBtn, dropBtn;
        Text useTxt, dropTxt;
        readonly List<Row> rows = new List<Row>();
        public int Cat { get; private set; }
        int sel, top;
        float noteT;
        bool shown;

        /// <summary>What the list shows now (tests).</summary>
        public string Listing { get; private set; } = "";
        public string CardText => card != null ? card.text : "";

        public static InventoryView Create(RectTransform parent, GameHUD h, Fighter p)
        {
            var go = new GameObject("Inventory", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<InventoryView>();
            v.hud = h; v.player = p;
            v.Build((RectTransform)go.transform);
            Instance = v;
            return v;
        }

        static readonly Color Ink = new Color(0.91f, 0.86f, 0.75f), Dim = new Color(0.66f, 0.59f, 0.48f), Line = new Color(0.42f, 0.33f, 0.19f, 0.9f);

        void Build(RectTransform r)
        {
            root = r;
            PS2UI.Anchored(r, new Vector2(0.5f, 0.5f), new Vector2(0f, -33f), new Vector2(780f, 360f));
            var bg = PS2UI.Rect(r, "Bg", new Color(0.07f, 0.05f, 0.035f, 0.9f)); PS2UI.Stretch(bg);
            foreach (var y in new[] { 0f, 1f })
            { var l = PS2UI.Rect(r, "Edge", Line); l.anchorMin = new Vector2(0f, y); l.anchorMax = new Vector2(1f, y); l.pivot = new Vector2(0.5f, y); l.sizeDelta = new Vector2(0f, 2f); l.anchoredPosition = Vector2.zero; }
            Pivot(PS2UI.Text(r, "INVENTARIO", 18, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, Vector2.zero, PS2UI.Gold), 0f, 1f, 14f, -8f, 200f, 24f);
            head = Pivot(PS2UI.Text(r, "", 12, TextAnchor.MiddleRight, new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Dim), 1f, 1f, -14f, -10f, 560f, 20f);
            // the columns
            var sep1 = PS2UI.Rect(r, "Sep", Line); Pivot(sep1, 0f, 1f, 150f, -40f, 1f, 270f);
            var sep2 = PS2UI.Rect(r, "Sep", Line); Pivot(sep2, 0f, 1f, 500f, -40f, 1f, 270f);
            catBar = PS2UI.Rect(r, "CatBar", new Color(0.95f, 0.76f, 0.3f, 1f)); Pivot(catBar, 0f, 1f, 12f, -44f, 2f, 20f);
            for (int i = 0; i < Cats.Length; i++)
                catText[i] = Pivot(PS2UI.Text(r, Cats[i], 14, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, Vector2.zero, Dim), 0f, 1f, 22f, -44f - i * 26f, 124f, 20f);
            for (int i = 0; i < Rows; i++)
            {
                rowBar[i] = PS2UI.Rect(r, "Sel", new Color(0.24f, 0.18f, 0.1f, 0.95f)); Pivot(rowBar[i], 0f, 1f, 156f, -42f - i * RowH, 338f, RowH);
                rowText[i] = Pivot(PS2UI.Text(r, "", 13, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, Vector2.zero, Ink), 0f, 1f, 164f, -42f - i * RowH, 280f, RowH);
                rowText[i].supportRichText = true;
                rowKg[i] = Pivot(PS2UI.Text(r, "", 12, TextAnchor.MiddleRight, Vector2.zero, Vector2.zero, Vector2.zero, Dim), 0f, 1f, 430f, -42f - i * RowH, 58f, RowH);
            }
            card = Pivot(PS2UI.Text(r, "", 12, TextAnchor.UpperLeft, Vector2.zero, Vector2.zero, Vector2.zero, Ink), 0f, 1f, 512f, -44f, 254f, 232f);
            // two buttons under the card, for the mouse (the same as E and G)
            useBtn = PS2UI.Rect(r, "UseBtn", new Color(0.24f, 0.18f, 0.1f, 0.95f)); Pivot(useBtn, 0f, 1f, 512f, -282f, 124f, 22f);
            useTxt = Pivot(PS2UI.Text(useBtn, "", 12, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, Vector2.zero, Ink), 0.5f, 0.5f, 0f, 0f, 124f, 22f);
            dropBtn = PS2UI.Rect(r, "DropBtn", new Color(0.24f, 0.18f, 0.1f, 0.95f)); Pivot(dropBtn, 0f, 1f, 642f, -282f, 124f, 22f);
            dropTxt = Pivot(PS2UI.Text(dropBtn, "SOLTAR", 12, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, Vector2.zero, Ink), 0.5f, 0.5f, 0f, 0f, 124f, 22f);
            card.supportRichText = true; card.horizontalOverflow = HorizontalWrapMode.Wrap; card.verticalOverflow = VerticalWrapMode.Truncate;
            note = Pivot(PS2UI.Text(r, "", 12, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, Vector2.zero, PS2UI.Gold), 0.5f, 0f, 0f, 30f, 760f, 18f);
            help = Pivot(PS2UI.Text(r, "", 11, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, Vector2.zero, Dim), 0.5f, 0f, 0f, 8f, 760f, 18f);
            gameObject.SetActive(false);
        }

        static T Pivot<T>(T c, float ax, float ay, float x, float y, float w, float h) where T : Component
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return c;
        }

        /// <summary>Up or down with the I panel (GameHUD): the keys it takes go back to the game when it closes.</summary>
        public void Show(bool on)
        {
            if (on == shown) return;
            shown = on;
            gameObject.SetActive(on);
            foreach (var k in Keys) { if (on) InputBindings.Reserved.Add(k); else InputBindings.Reserved.Remove(k); }
            if (on) { transform.SetAsLastSibling(); hud.HideBanner(); Refresh(); Gladiator.Audio.AudioManager.UI("ui_select"); } // over all the HUD (the bars stay above it)
        }

        void OnDestroy()
        {
            foreach (var k in Keys) InputBindings.Reserved.Remove(k);
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ input
        static bool Key(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
        static bool Pad(System.Func<Gamepad, bool> f) { var g = Gamepad.current; return g != null && f(g); }

        void Update()
        {
            if (!shown || player == null) return;
            hud?.HideBanner(); // a chapter banner does not cover the panel
            if (GameInput.Paused) return;
            if (Key(UnityEngine.InputSystem.Key.UpArrow) || Pad(g => g.dpad.up.wasPressedThisFrame)) Move(-1);
            if (Key(UnityEngine.InputSystem.Key.DownArrow) || Pad(g => g.dpad.down.wasPressedThisFrame)) Move(1);
            if (Key(UnityEngine.InputSystem.Key.LeftArrow) || Pad(g => g.dpad.left.wasPressedThisFrame)) SetCat((Cat + Cats.Length - 1) % Cats.Length);
            if (Key(UnityEngine.InputSystem.Key.RightArrow) || Pad(g => g.dpad.right.wasPressedThisFrame)) SetCat((Cat + 1) % Cats.Length);
            if (Key(UnityEngine.InputSystem.Key.E) || Pad(g => g.buttonSouth.wasPressedThisFrame)) Use();
            if (Key(UnityEngine.InputSystem.Key.G) || Pad(g => g.selectButton.wasPressedThisFrame)) Drop();
            MouseInput();
            if (noteT > 0f && (noteT -= Time.unscaledDeltaTime) <= 0f) note.text = "";
            // the things change under him (a weapon dropped in a fight, a chest): the list follows
            if (Time.frameCount % 15 == 0) Refresh();
        }

        // ------------------------------------------------------------------ the mouse
        /// <summary>Tests: where the mouse would click.</summary>
        public RectTransform RowRect(int i) => rowBar[i];
        public RectTransform CatRect(int i) => (RectTransform)catText[i].transform;
        public RectTransform UseButton => useBtn;
        public int Selected => sel - top;

        Vector2 lastMouse = new Vector2(-1f, -1f);
        float lastClickT; int lastClickRow = -1;

        /// <summary>The mouse on the screen, in the pixels of the camera the HUD is drawn with (the PS2 picture is smaller
        /// than the window, and in split screen it is one half of it).</summary>
        Vector2 MouseOnCanvas(out Camera cam)
        {
            var cv = GetComponentInParent<Canvas>();
            cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            Vector2 p = Mouse.current.position.ReadValue();
            var rt = cam != null ? cam.targetTexture : null;
            if (rt == null) return p;
            var ps2 = cam.GetComponent<Gladiator.PS2Style.PS2RenderSetup>();
            Rect sr = ps2 != null ? ps2.ScreenRect : new Rect(0f, 0f, 1f, 1f);
            return new Vector2((p.x / Screen.width - sr.x) / sr.width * rt.width, (p.y / Screen.height - sr.y) / sr.height * rt.height);
        }

        static bool Over(RectTransform r, Vector2 p, Camera cam) => r != null && RectTransformUtility.RectangleContainsScreenPoint(r, p, cam);

        /// <summary>Hover picks a row, a click on a category opens it, a double click (or the right button) on a row
        /// is E, the buttons under the card are E and G, the wheel moves through the list.</summary>
        void MouseInput()
        {
            var m = Mouse.current;
            if (m == null || GameInput.SeatMouse == null) return;
            Vector2 p = MouseOnCanvas(out Camera cam);
            bool moved = (p - lastMouse).sqrMagnitude > 0.5f;
            lastMouse = p;
            bool click = m.leftButton.wasPressedThisFrame, right = m.rightButton.wasPressedThisFrame;
            float wheel = m.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) Move(wheel > 0f ? -1 : 1);
            for (int i = 0; i < Cats.Length; i++)
                if (click && Over((RectTransform)catText[i].transform, p, cam)) { SetCat(i); return; }
            if (click && Over(useBtn, p, cam) && useBtn.gameObject.activeSelf) { Use(); return; }
            if (click && Over(dropBtn, p, cam) && dropBtn.gameObject.activeSelf) { Drop(); return; }
            for (int i = 0; i < Rows; i++)
            {
                int ri = top + i;
                if (ri >= rows.Count || rows[ri].Header || !Over(rowBar[i], p, cam)) continue;
                if ((moved || click || right) && sel != ri) { sel = ri; Refresh(); Gladiator.Audio.AudioManager.UI("ui_move"); }
                if (right) Use();
                else if (click)
                {
                    if (lastClickRow == ri && Time.unscaledTime - lastClickT < 0.35f) { Use(); lastClickRow = -1; }
                    else { lastClickRow = ri; lastClickT = Time.unscaledTime; }
                }
                return;
            }
        }

        public void SetCat(int c)
        {
            if (c == Cat) return;
            Cat = c; sel = 0; top = 0;
            Refresh();
            SkipHeaders(1);
            Refresh();
            Gladiator.Audio.AudioManager.UI("ui_move");
        }

        void Move(int d)
        {
            if (rows.Count == 0) return;
            sel = Mathf.Clamp(sel + d, 0, rows.Count - 1);
            SkipHeaders(d);
            Refresh();
            Gladiator.Audio.AudioManager.UI("ui_move");
        }

        void SkipHeaders(int d)
        {
            for (int n = 0; n < rows.Count && sel >= 0 && sel < rows.Count && rows[sel].Header; n++)
            {
                int next = sel + (d >= 0 ? 1 : -1);
                if (next < 0 || next >= rows.Count) { d = -d; next = sel + (d >= 0 ? 1 : -1); if (next < 0 || next >= rows.Count) break; }
                sel = next;
            }
        }

        Row Current => sel >= 0 && sel < rows.Count && !rows[sel].Header ? rows[sel] : null;

        /// <summary>E: on (from the pack), off (into the pack), or the journal's next step (MISION).</summary>
        public void Use()
        {
            var r = Current;
            string said = null;
            if (Cat == CatQuest) { hud?.InfoAction?.Invoke(); Refresh(); return; }
            if (r == null) return;
            if (r.Slot != null) said = r.Slot.Key != null ? Pack.TakeOff(player, r.Slot) : "NO LLEVAS NADA AHI";
            else if (r.Key != null && !r.Quest) said = Pack.Equip(player, r.Key);
            Say(said);
            Refresh();
        }

        /// <summary>G: onto the ground (a weapon can be picked up again).</summary>
        public void Drop()
        {
            var r = Current;
            if (r == null || r.Quest) { if (r != null) Say("LOS OBJETOS DE MISION NO SE TIRAN"); return; }
            string said = r.Slot != null ? (r.Slot.Key != null ? Pack.DropWorn(player, r.Slot) : null) : Pack.DropPacked(player, r.Key);
            Say(said);
            Refresh();
        }

        void Say(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            note.text = s; noteT = 3.5f;
            Gladiator.Audio.AudioManager.UI("ui_select");
        }

        /// <summary>Selects the first row holding <paramref name="key"/> (tests).</summary>
        public bool Pick(string key)
        {
            Refresh();
            for (int i = 0; i < rows.Count; i++) if (rows[i].Key == key && !rows[i].Header) { sel = i; Refresh(); return true; }
            return false;
        }

        /// <summary>Selects the EQUIPADO line with this label (tests).</summary>
        public bool PickSlot(string label)
        {
            Refresh();
            for (int i = 0; i < rows.Count; i++) if (rows[i].Slot != null && rows[i].Slot.Label == label) { sel = i; Refresh(); return true; }
            return false;
        }

        // ------------------------------------------------------------------ the lists
        const string Diamond = "<color=#f2c14e>◆</color> ";

        void Fill()
        {
            rows.Clear();
            var worn = Pack.Worn(player);
            switch (Cat)
            {
                case CatWorn:
                    foreach (var s in worn)
                        rows.Add(new Row { Slot = s, Key = s.Key, Text = s.Label + "<color=#a8977a>  ·  </color>" + (s.Key != null ? Pack.NameOf(s.Key).ToUpperInvariant() + EdgeOf(s) : "<color=#7a6c58>—</color>") });
                    break;
                case CatWeapons:
                    rows.Add(new Row { Header = true, Text = "PUESTAS" });
                    foreach (var s in worn) if (s.Key != null && (s.Index == Pack.SlotMain || s.Index == Pack.SlotSecond || s.Index == Pack.SlotShield)) rows.Add(WornRow(s));
                    rows.Add(new Row { Header = true, Text = "EN LA MOCHILA" });
                    AddPacked(k => k == Pack.Kind.Weapon || k == Pack.Kind.Shield);
                    break;
                case CatArmor:
                    foreach (var slot in Pack.ArmorSlots)
                    {
                        Pack.Slot w = null; foreach (var s in worn) if (s.Key != null && Pack.ArmorOf(s.Key) != null && Pack.ArmorOf(s.Key).Slot == slot) w = s;
                        var packed = new List<string>(); foreach (var k in Pack.Items) { var a = Pack.ArmorOf(k); if (a != null && a.Slot == slot) packed.Add(k); }
                        if (w == null && packed.Count == 0) continue;
                        rows.Add(new Row { Header = true, Text = Pack.ArmorLabel(slot) });
                        if (w != null) rows.Add(WornRow(w));
                        foreach (var k in packed) rows.Add(PackRow(k));
                    }
                    if (rows.Count == 0) rows.Add(new Row { Header = true, Text = "NO TIENES ARMADURA" });
                    break;
                case CatClothes:
                    foreach (var s in worn) if (s.Index == Pack.SlotClothes) rows.Add(WornRow(s));
                    AddPacked(k => k == Pack.Kind.Clothes);
                    break;
                case CatPack:
                    AddPacked(k => true);
                    if (Pack.Items.Count == 0) rows.Add(new Row { Header = true, Text = "LA MOCHILA ESTA VACIA" });
                    if (WeaponWear.Here) rows.Add(new Row { Header = true, Text = "PIEDRAS " + Supplies.Whetstones + "  ·  POCIONES " + Supplies.Potions + "  ·  VENDAS " + Supplies.Bandages });
                    break;
                case CatQuest:
                    var q = Pack.QuestSource != null ? Pack.QuestSource() : null;
                    if (q != null) foreach (var kv in q) rows.Add(new Row { Quest = true, Key = "q:" + kv.Key, Text = kv.Key.ToUpperInvariant(), Desc = kv.Value });
                    if (rows.Count == 0) rows.Add(new Row { Header = true, Text = "NO LLEVAS OBJETOS DE MISION" });
                    break;
            }
        }

        Row WornRow(Pack.Slot s) => new Row { Slot = s, Key = s.Key, Text = Diamond + Pack.NameOf(s.Key) + EdgeOf(s) };
        Row PackRow(string k) => new Row { Key = k, Text = Pack.NameOf(k) + EdgeOf(k) };

        /// <summary>The edge of a weapon he holds, worn ("  FILO 63%"), or nothing.</summary>
        string EdgeOf(Pack.Slot s)
        {
            if (!WeaponWear.Here || s == null) return "";
            var w = s.Index == Pack.SlotMain ? player.CurrentWeapon : s.Index == Pack.SlotSecond ? Pack.Second(player) : null;
            return w != null && WeaponWear.Wears(w) && w.Edge < 0.995f ? Edged(w.Edge) : "";
        }
        static string EdgeOf(string key) => WeaponWear.Here && Pack.Edges.TryGetValue(key, out var l) && l.Count > 0 ? Edged(l[l.Count - 1]) : "";
        static string Edged(float e) => "<color=" + (e <= 0.25f ? "#d9534f" : e <= 0.5f ? "#e0a040" : "#a8977a") + ">  FILO " + WeaponWear.Percent(e) + "</color>";

        void AddPacked(System.Func<Pack.Kind, bool> which)
        {
            foreach (var k in Pack.Items) if (which(Pack.KindOf(k))) rows.Add(PackRow(k));
        }

        public void Refresh()
        {
            if (player == null) return;
            Fill();
            sel = Mathf.Clamp(sel, 0, Mathf.Max(0, rows.Count - 1));
            SkipHeaders(1);
            if (sel < top) top = sel;
            if (sel >= top + Rows) top = sel - Rows + 1;
            top = Mathf.Clamp(top, 0, Mathf.Max(0, rows.Count - Rows));
            for (int i = 0; i < Cats.Length; i++) catText[i].color = i == Cat ? PS2UI.Gold : Dim;
            catBar.anchoredPosition = new Vector2(12f, -44f - Cat * 26f);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Rows; i++)
            {
                int ri = top + i;
                bool has = ri < rows.Count;
                var r = has ? rows[ri] : null;
                rowText[i].text = has ? r.Text : "";
                rowText[i].fontSize = has && r.Header ? 11 : 13;
                rowText[i].color = has && r.Header ? Dim : Ink;
                rowKg[i].text = has && !r.Header && !r.Quest && r.Key != null && Cat != CatWorn ? Pack.KgOf(r.Key).ToString("0.#") : "";
                rowBar[i].gameObject.SetActive(has && ri == sel && !r.Header);
                if (has) sb.Append(ri == sel ? "> " : "  ").Append(System.Text.RegularExpressions.Regex.Replace(r.Text, "<.*?>", "")).Append('\n');
            }
            Listing = sb.ToString();
            card.text = Card(Current);
            head.text = Head();
            string e = GameInput.UsingGamepad ? "(A)" : "[E]", g = GameInput.UsingGamepad ? "(SELECT)" : "[G]", lr = GameInput.UsingGamepad ? "(CRUCETA)" : "[← →]";
            var c = Current;
            string use = Cat == CatQuest ? "SIGUIENTE MISION" : c == null ? "" : c.Slot != null ? (c.Slot.Index == Pack.SlotClothes ? "" : "QUITAR") : "EQUIPAR";
            bool empty = c != null && c.Slot != null && c.Slot.Key == null; // (an empty place: nothing to take off or drop)
            if (empty) use = "";
            bool canDrop = Cat != CatQuest && c != null && !(c.Slot != null && c.Slot.Index == Pack.SlotClothes) && !c.Quest && !empty;
            useBtn.gameObject.SetActive(use != "" && !empty && !GameInput.UsingGamepad); useTxt.text = use;
            dropBtn.gameObject.SetActive(canDrop && !GameInput.UsingGamepad);
            help.text = (GameInput.UsingGamepad ? "" : "[CLIC] ELEGIR    [DOBLE CLIC / CLIC DER.] " + (use != "" ? use : "USAR") + "    ").Replace("[DOBLE CLIC / CLIC DER.] USAR    ", "") + (use != "" ? e + " " + use + "    " : "") + (canDrop ? g + " SOLTAR    " : "") + lr + " CATEGORIA    " + (GameInput.UsingGamepad ? "" : "[↑ ↓] ELEGIR    ") + "[" + InputBindings.Short(GameAction.Info) + "] CERRAR";
        }

        string Head()
        {
            float pack = Pack.Load;
            string col = pack > Pack.MaxKg - 2f ? "#e07a5f" : "#e8dcc0";
            string s = "NIVEL " + Gladiator.Progression.Experience.Level;
            if (Gladiator.Arena.Chapter1.Active || Gladiator.Arena.Thebes.Active || Gladiator.Arena.Chapter3.Active) s += "    DRACMAS " + Gladiator.Arena.Chapter1Loot.Drachmas;
            s += "    MOCHILA <color=" + col + ">" + pack.ToString("0.#") + " / " + Pack.MaxKg.ToString("0") + " KG</color>";
            if (player.Armor != null && player.Armor.Count > 0) s += "    ARMADURA " + player.Armor.Weight.ToString("0.#") + " KG (-" + Mathf.RoundToInt(35f * player.ArmorLoad) + "% VEL)";
            s += "    VIDA " + Mathf.CeilToInt(player.Health.Current) + "/" + Mathf.CeilToInt(player.Health.Max);
            return s;
        }

        // ------------------------------------------------------------------ the card
        static string Up(float d, string fmt, bool lessIsBetter = false)
        {
            if (Mathf.Abs(d) < 0.001f) return "";
            bool good = lessIsBetter ? d < 0f : d > 0f;
            return "  <color=" + (good ? "#8fd16a" : "#e07a5f") + ">" + (d > 0f ? "+" : "") + d.ToString(fmt) + "</color>";
        }

        static string Line2(string k, string v) => "<color=#a8977a>" + k + "</color>   " + v + "\n";

        string Card(Row r)
        {
            var sb = new System.Text.StringBuilder();
            if (Cat == CatQuest)
            {
                if (r != null && r.Quest) sb.Append("<color=#f2c14e><size=15>").Append(r.Text).Append("</size></color>\n\n").Append(r.Desc).Append("\n\n");
                var j = hud != null && hud.InfoExtra != null ? hud.InfoExtra() : null;
                if (!string.IsNullOrEmpty(j)) sb.Append("<color=#f2c14e>DIARIO</color>\n").Append(j);
                return sb.ToString();
            }
            if (r == null || r.Key == null)
            {
                if (r != null && r.Slot != null) sb.Append("<color=#f2c14e><size=15>").Append(r.Slot.Label).Append("</size></color>\n\nNO LLEVAS NADA AHI.");
                return sb.ToString();
            }
            string key = r.Key;
            bool on = r.Slot != null;
            string other = on ? null : Pack.WornFor(player, key);
            if (other == key) other = null;
            sb.Append("<color=#f2c14e><size=15>").Append(Pack.NameOf(key).ToUpperInvariant()).Append("</size></color>\n<size=5> </size>\n"); // (a little room: the big name is taller than a line)
            sb.Append("<color=#a8977a>").Append(on ? "LO LLEVAS PUESTO" : "EN LA MOCHILA").Append("</color>\n\n");
            switch (Pack.KindOf(key))
            {
                case Pack.Kind.Weapon:
                {
                    var w = Pack.WeaponOf(key); var o = other != null ? Pack.WeaponOf(other) : null;
                    if (w == null) break;
                    sb.Append(Line2("DAÑO", w.LightDamage.ToString("0") + " / " + w.HeavyDamage.ToString("0") + (o != null ? Up(w.LightDamage - o.LightDamage, "0") : "")));
                    sb.Append(Line2("ALCANCE", w.Reach.ToString("0.0") + " m" + (o != null ? Up(w.Reach - o.Reach, "0.0") : "")));
                    sb.Append(Line2("RAPIDEZ", w.Speed.ToString("0.00") + (o != null ? Up(w.Speed - o.Speed, "0.00") : "")));
                    sb.Append(Line2("EMPUÑADURA", w.GripLabel.ToUpperInvariant()));
                    if (w.Unique) sb.Append("<color=#f2c14e>ARMA UNICA</color>  <color=#a8977a>no hay otra; no se vende</color>\n");
                    break;
                }
                case Pack.Kind.Shield:
                {
                    var s = Pack.ShieldOf(key); var o = other != null ? Pack.ShieldOf(other) : null;
                    if (s == null) break;
                    sb.Append(Line2("BLOQUEO", Mathf.RoundToInt(s.BlockLight * 100f) + "% / " + Mathf.RoundToInt(s.BlockHeavy * 100f) + "%" + (o != null ? Up((s.BlockLight - o.BlockLight) * 100f, "0") : "")));
                    break;
                }
                case Pack.Kind.Armor:
                {
                    var a = Pack.ArmorOf(key); var o = other != null ? Pack.ArmorOf(other) : null;
                    if (a == null) break;
                    string[] zones = { "CABEZA", "TORSO", "BRAZOS", "PIERNAS" };
                    for (int z = 0; z < 4; z++)
                    {
                        float v = a.Protect[z], ov = o != null ? o.Protect[z] : 0f;
                        if (v <= 0f && ov <= 0f) continue;
                        sb.Append(Line2(zones[z], Mathf.RoundToInt(v * 100f) + "%" + (!on ? Up((v - ov) * 100f, "0") : "")));
                    }
                    sb.Append(Line2("TIPO", a.Heavy ? "PESADA" : "LIGERA"));
                    break;
                }
            }
            float kg = Pack.KgOf(key);
            sb.Append(Line2("PESO", kg.ToString("0.#") + " kg" + (other != null ? Up(kg - Pack.KgOf(other), "0.#", true) : "")));
            int price = Pack.PriceOf(key);
            if (price > 0) sb.Append(Line2("VALOR", price + " dr"));
            string desc = Pack.DescOf(key);
            if (!string.IsNullOrEmpty(desc)) sb.Append("\n<i>").Append(desc).Append("</i>\n");
            if (other != null) sb.Append("\n<color=#a8977a>COMPARADO CON:</color> ").Append(Pack.NameOf(other).ToUpperInvariant());
            return sb.ToString();
        }
    }
}
