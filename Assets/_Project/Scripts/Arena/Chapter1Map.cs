using System;
using System.Collections.Generic;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Arena
{
    /// <summary>
    /// The map of chapter I (M): an old parchment drawn from the land itself (the coast and the sea, the mountains in
    /// sepia hatching, the streams, the roads and footpaths, the woods as little trees) with the places written on it.
    /// Like a map of the time it does not say where one is: no mark for the player, one finds oneself by what one sees.
    /// The hidden ways (the blood trail to the cave) are not on it.
    /// </summary>
    public class Chapter1Map : MonoBehaviour
    {
        public static Chapter1Map Instance { get; private set; }
        /// <summary>Tests: keep it open.</summary>
        public static bool Force;
        bool forced;

        GameHUD hud;
        RectTransform hudRoot;
        GameObject root;
        RectTransform sheet;
        Texture2D tex;
        Font font;
        readonly List<(Text t, float u, float v, float dy, int size)> labels = new List<(Text, float, float, float, int)>();
        Vector2 laidFor;

        /// <summary>How many names are written on it (the tests).</summary>
        public int Names { get; private set; }
        public static bool Open => GameHUD.MapOpen;

        static readonly Color32 Ink = new Color32(64, 38, 18, 255), Red = new Color32(150, 34, 20, 255), Water = new Color32(52, 74, 96, 255);

        public static Chapter1Map Attach(GameObject host, GameHUD h)
        {
            var m = host.AddComponent<Chapter1Map>();
            m.hud = h;
            m.hudRoot = h != null && h.Compass != null ? h.Compass.transform.parent as RectTransform : null;
            Instance = m;
            GameHUD.MapAvailable = true;
            return m;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GameHUD.MapAvailable = false; GameHUD.MapOpen = false;
            if (root != null) Destroy(root);
            if (tex != null) Destroy(tex);
        }

        void Update()
        {
            bool open = GameHUD.MapOpen;
            if (GameInput.MapPressed && !GameInput.Paused) open = !open;
            if (GameHUD.MapOpen && GameInput.InfoPressed) open = false; // I: from the map to the panel
            if (GameInput.Paused) open = false;
            if (Force) open = true; else if (forced) open = false;
            forced = Force;
            if (open && root == null) Build();
            if (open && hud != null) hud.InfoOpen = false;
            GameHUD.MapOpen = open;
            if (root != null)
            {
                if (root.activeSelf != open) { root.SetActive(open); if (open) root.transform.SetAsLastSibling(); }
                if (open) Layout();
            }
        }

        // ------------------------------------------------------------------ the sheet and its names
        void Build()
        {
            if (hudRoot == null) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tex = Paint(Chapter1Land.Land);
            root = new GameObject("Ch1Map", typeof(RectTransform));
            root.transform.SetParent(hudRoot, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var dim = new GameObject("Dim", typeof(RectTransform)).AddComponent<Image>();
            dim.transform.SetParent(rt, false);
            var drt = dim.rectTransform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
            dim.color = new Color(0.04f, 0.03f, 0.02f, 0.93f); dim.raycastTarget = false;
            var img = new GameObject("Sheet", typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(rt, false);
            img.texture = tex; img.raycastTarget = false;
            sheet = img.rectTransform;
            sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(0.5f, 0.5f);

            // the places (those the land shows), and the names of the land itself
            foreach (var p in Chapter1Gen.Places)
                if (p.Shown && !string.IsNullOrEmpty(p.Name) && Known(p.Id))
                {
                    bool big = p.Id == "thebes" || p.Id == "camp";
                    float below = (p.Id == "thebes" ? 14f : 6f);
                    Label(p.Name, p.X, p.Y, below, big ? 12 : 9, big ? FontStyle.Bold : FontStyle.Normal, Ink);
                    Names++;
                }
            // what Kleandros marked: his own camp, and the Persians' camps he wants plundered
            {
                var Qk = Chapter1Quests.Instance;
                foreach (var p in Chapter1Gen.Places)
                {
                    if (p.Id == "mcamp2" && (Plan || (Qk != null && Qk.Has("mercs_paid")))) { Label("CAMPAMENTO DE KLEANDROS", p.X, p.Y, 6f, 9, FontStyle.Normal, Ink); Names++; }
                    if (PersiansShown(Qk) && System.Array.IndexOf(Chapter1Quests.PersianCamps, p.Id) >= 0) { Label(Qk.Has("raided_" + p.Id) ? "SAQUEADO" : "PERSAS", p.X, p.Y, 5f, 8, FontStyle.Normal, Qk.Has("raided_" + p.Id) ? Ink : Red); Names++; }
                }
            }
            // (the land's own names are not written: a place's name comes once it has been found)
            Label("N", RoseX, RoseY - 38, 0f, 11, FontStyle.Bold, Ink);
            Label("TIERRA DE LAS TERMOPILAS", 300, 96, 0f, 15, FontStyle.Bold, Ink);

            var close = MakeText(rt, "(" + InputBindings.Short(GameAction.Map) + ") CERRAR EL MAPA", 11, new Color(0.9f, 0.82f, 0.62f));
            close.alignment = TextAnchor.LowerCenter;
            var crt = close.rectTransform; crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0f); crt.anchoredPosition = new Vector2(0f, 6f); crt.sizeDelta = new Vector2(400f, 16f);
            laidFor = Vector2.zero;
            Layout();
        }

        void Label(string s, float px, float py, float below, int size, FontStyle style, Color c)
        {
            var t = MakeText(sheet, s, size, c);
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.95f, 0.88f, 0.7f, 0.85f); o.effectDistance = new Vector2(1f, -1f);
            labels.Add((t, (px - Chapter1Gen.PX0) / Chapter1Gen.W, 1f - (py - Chapter1Gen.PY0) / Chapter1Gen.H, below, size));
        }

        Text MakeText(RectTransform parent, string s, int size, Color c)
        {
            var go = new GameObject("T", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.text = s; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>As big as the screen lets it (the canvas is the low game resolution), the names in the same proportion.</summary>
        void Layout()
        {
            if (sheet == null || hudRoot == null) return;
            Vector2 room = hudRoot.rect.size;
            if (room == laidFor) return;
            laidFor = room;
            float aspect = (float)Chapter1Gen.W / Chapter1Gen.H;
            float w = room.x * 0.96f, h = (room.y - 26f) * 0.97f;
            if (w / h > aspect) w = h * aspect; else h = w / aspect;
            sheet.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            sheet.anchoredPosition = new Vector2(0f, 8f);
            float k = Mathf.Clamp(w / 820f, 0.75f, 2f); // the names were sized for a sheet some 820 wide
            foreach (var l in labels)
            {
                var rt = l.t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(l.u, l.v);
                rt.pivot = new Vector2(0.5f, l.dy > 0f ? 1f : 0.5f);
                rt.sizeDelta = new Vector2(10f, 10f);
                rt.anchoredPosition = new Vector2(0f, -l.dy * w / Chapter1Gen.W);
                l.t.fontSize = Mathf.Max(8, Mathf.RoundToInt(l.size * k));
            }
        }

        // ------------------------------------------------------------------ the drawing
        const float RoseX = 1072f, RoseY = 706f;

        // ------------------------------------------------------------------ the plan (for working on the chapter, not shown to players)
        /// <summary>Draw over the sheet what is on the roads: the paved road (grey), the carts' ways (gold), the
        /// Persian patrols (red, dashed), the Persians' camps (red), the bandits' (orange), the bridges (blue).</summary>
        public static bool Plan;

        /// <summary>The sheet made again (after <see cref="Plan"/> changes).</summary>
        public void Rebuild()
        {
            if (root != null) Destroy(root);
            root = null;
            if (tex != null) Destroy(tex);
            tex = null;
            labels.Clear();
        }

        /// <summary>A place whose name and mark are on the map: Leonidas' camp and Thebes from the start, the others once found.</summary>
        /// <summary>The Persian camps on the map: from Kleandros's second task till he has paid it.</summary>
        static bool PersiansShown(Chapter1Quests Q) => Q != null && Q.Has("q_raids") && !Q.Has("raids_paid");

        static bool Known(string id) => id == "camp" || id == "thebes" || Plan || (Chapter1Quests.Instance != null && Chapter1Quests.Instance.Has("found_" + id));

        static Vector2 OnSheet(Vector3 w) => new Vector2(Chapter1Gen.PixelX(w.x) - Chapter1Gen.PX0, Chapter1Gen.PixelY(w.z) - Chapter1Gen.PY0);

        void Line(List<Vector3> pts, float width, Color32 c, float a, bool dashed = false)
        {
            for (int k = 1; k < pts.Count; k++)
            {
                if (dashed && k % 2 == 0) continue;
                Vector2 p = OnSheet(pts[k - 1]), q = OnSheet(pts[k]);
                Stroke(p.x, p.y, q.x, q.y, width, width, c, a);
            }
        }

        void DrawPlan()
        {
            var grey = new Color32(105, 102, 98, 255); var gold = new Color32(214, 158, 18, 255); var red = new Color32(190, 28, 24, 255);
            var orange = new Color32(236, 118, 18, 255); var blue = new Color32(28, 86, 214, 255); var white = new Color32(250, 246, 236, 255);
            // the paved road, the port to Thebes
            var paved = new List<Vector3>();
            foreach (var id in new[] { "east", "center", "thebes" }) // in the order the road runs
                foreach (var r in Chapter1Gen.Roads)
                {
                    if (r.Id != id) continue;
                    for (int i = 0; i < r.Pts.Length / 2; i++)
                    {
                        if (r.Id == "center" && r.Pts[i * 2 + 1] < 600f) continue;
                        paved.Add(new Vector3(Chapter1Gen.WorldX(r.Pts[i * 2]), 0f, Chapter1Gen.WorldZ(r.Pts[i * 2 + 1])));
                    }
                }
            Line(paved, 5f, grey, 0.75f);
            // the carts' ways
            var carts = Chapter1Carts.Instance;
            if (carts != null) foreach (var c in carts.Carts) Line(c.Path, 2.2f, gold, 0.95f);
            // the patrols
            foreach (var d in Chapter1Foes.PatrolDefs) Line(Chapter1Foes.PatrolPath(d), 2.4f, red, 0.95f, true);
            // the camps
            foreach (var p in Chapter1Gen.Places)
            {
                bool persian = p.Id.StartsWith("pcamp"), bandit = p.Id.StartsWith("bcamp") || p.Id == "bandits", merc = p.Id.StartsWith("mcamp");
                if (merc) { Dot(p.X - Chapter1Gen.PX0, p.Y - Chapter1Gen.PY0, 6f, new Color32(20, 20, 22, 255), 0.95f); Ring(p.X - Chapter1Gen.PX0, p.Y - Chapter1Gen.PY0, 6f, 1.6f, white, 0.9f); continue; }
                if (!persian && !bandit) continue;
                float x = p.X - Chapter1Gen.PX0, y = p.Y - Chapter1Gen.PY0;
                Dot(x, y, p.Id == "bandits" ? 8f : 6f, persian ? red : orange, 0.95f);
                Ring(x, y, p.Id == "bandits" ? 8f : 6f, 1.6f, white, 0.9f);
            }
            // the wolves (green), the village (burning or rebuilt)
            for (int k = 0; k < Chapter1Gen.WolfPacks.Length; k += 2) { Dot(Chapter1Gen.WolfPacks[k] - Chapter1Gen.PX0, Chapter1Gen.WolfPacks[k + 1] - Chapter1Gen.PY0, 4f, new Color32(30, 160, 60, 255), 0.95f); Ring(Chapter1Gen.WolfPacks[k] - Chapter1Gen.PX0, Chapter1Gen.WolfPacks[k + 1] - Chapter1Gen.PY0, 4f, 1.2f, white, 0.9f); }
            for (int k = 0; k < Chapter1Gen.BearDens.Length; k += 2) { Dot(Chapter1Gen.BearDens[k] - Chapter1Gen.PX0, Chapter1Gen.BearDens[k + 1] - Chapter1Gen.PY0, 5.5f, new Color32(110, 64, 30, 255), 0.95f); Ring(Chapter1Gen.BearDens[k] - Chapter1Gen.PX0, Chapter1Gen.BearDens[k + 1] - Chapter1Gen.PY0, 5.5f, 1.4f, white, 0.9f); }
            for (int k = 0; k < Chapter1Gen.BoarSpots.Length; k += 2) { Dot(Chapter1Gen.BoarSpots[k] - Chapter1Gen.PX0, Chapter1Gen.BoarSpots[k + 1] - Chapter1Gen.PY0, 4f, new Color32(150, 110, 200, 255), 0.95f); Ring(Chapter1Gen.BoarSpots[k] - Chapter1Gen.PX0, Chapter1Gen.BoarSpots[k + 1] - Chapter1Gen.PY0, 4f, 1.2f, white, 0.9f); }
            // the skirmishes (mercenaries against Persians: a black and red pair), Pantites' camp (a red cross)
            for (int k = 0; k < Chapter1Gen.Skirmishes.Length; k += 2) { float sx = Chapter1Gen.Skirmishes[k] - Chapter1Gen.PX0, sy = Chapter1Gen.Skirmishes[k + 1] - Chapter1Gen.PY0; Dot(sx - 3f, sy, 4f, new Color32(20, 20, 22, 255), 0.95f); Dot(sx + 3f, sy, 4f, red, 0.95f); Ring(sx, sy, 8f, 1.4f, white, 0.9f); }
            foreach (var p in Chapter1Gen.Places) if (p.Id == "msgcamp") { float x = p.X - Chapter1Gen.PX0, y = p.Y - Chapter1Gen.PY0; Stroke(x - 7f, y - 7f, x + 7f, y + 7f, 3.4f, 3.4f, red, 1f); Stroke(x - 7f, y + 7f, x + 7f, y - 7f, 3.4f, 3.4f, red, 1f); }
            // the bridges
            var roads = Chapter1Roads.Instance;
            if (roads != null)
                foreach (var b in roads.Bridges)
                {
                    Vector2 s = OnSheet(b.Centre);
                    Dot(s.x, s.y, 4.5f, blue, 1f);
                    Ring(s.x, s.y, 4.5f, 1.4f, white, 0.95f);
                }
        }

        static int W => Chapter1Gen.W;
        static int H => Chapter1Gen.H;
        Color32[] px;

        void Blend(int i, int j, Color32 c, float a)
        {
            if (i < 0 || j < 0 || i >= W || j >= H || a <= 0f) return;
            int k = (H - 1 - j) * W + i;
            var o = px[k];
            if (a > 1f) a = 1f;
            px[k] = new Color32((byte)(o.r + (c.r - o.r) * a), (byte)(o.g + (c.g - o.g) * a), (byte)(o.b + (c.b - o.b) * a), o.a);
        }

        void Dot(float x, float y, float r, Color32 c, float a)
        {
            int x0 = Mathf.FloorToInt(x - r - 1), x1 = Mathf.CeilToInt(x + r + 1), y0 = Mathf.FloorToInt(y - r - 1), y1 = Mathf.CeilToInt(y + r + 1);
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    float d = Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y));
                    Blend(i, j, c, a * Mathf.Clamp01(r + 0.5f - d));
                }
        }

        void Ring(float x, float y, float r, float width, Color32 c, float a)
        {
            int x0 = Mathf.FloorToInt(x - r - width - 1), x1 = Mathf.CeilToInt(x + r + width + 1), y0 = Mathf.FloorToInt(y - r - width - 1), y1 = Mathf.CeilToInt(y + r + width + 1);
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    float d = Mathf.Abs(Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y)) - r);
                    Blend(i, j, c, a * Mathf.Clamp01(width * 0.5f + 0.5f - d));
                }
        }

        void Stroke(float x0, float y0, float x1, float y1, float w0, float w1, Color32 c, float a)
        {
            float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            int n = Mathf.Max(2, Mathf.CeilToInt(len * 2f));
            for (int s = 0; s <= n; s++) { float t = s / (float)n; Dot(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, Mathf.Lerp(w0, w1, t) * 0.5f, c, a); }
        }

        Texture2D Paint(Chapter1Gen.Land L)
        {
            px = new Color32[W * H];
            var hgt = L.Height;
            // how far each sea pixel is from the land (for the old engravers' lines along the shore)
            var sea = new float[W * H];
            for (int k = 0; k < sea.Length; k++) sea[k] = hgt[k] < 0f ? 999f : 0f;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { int k = j * W + i; if (sea[k] == 0f) continue; float m = sea[k]; if (i > 0) m = Math.Min(m, sea[k - 1] + 1f); if (j > 0) { m = Math.Min(m, sea[k - W] + 1f); if (i > 0) m = Math.Min(m, sea[k - W - 1] + 1.414f); if (i < W - 1) m = Math.Min(m, sea[k - W + 1] + 1.414f); } sea[k] = m; }
            for (int j = H - 1; j >= 0; j--) for (int i = W - 1; i >= 0; i--) { int k = j * W + i; if (sea[k] == 0f) continue; float m = sea[k]; if (i < W - 1) m = Math.Min(m, sea[k + 1] + 1f); if (j < H - 1) { m = Math.Min(m, sea[k + W] + 1f); if (i < W - 1) m = Math.Min(m, sea[k + W + 1] + 1.414f); if (i > 0) m = Math.Min(m, sea[k + W - 1] + 1.414f); } sea[k] = m; }

            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int k = j * W + i;
                    // the parchment: warm, uneven, with stains
                    float n = Chapter1Gen.Noise(i * 0.02f, j * 0.02f, 71) * 0.6f + Chapter1Gen.Noise(i * 0.09f, j * 0.09f, 72) * 0.3f + Chapter1Gen.Noise(i * 0.5f, j * 0.5f, 73) * 0.1f;
                    float stain = Mathf.Clamp01((Chapter1Gen.Noise(i * 0.012f, j * 0.012f, 74) - 0.62f) * 4f);
                    float r = 232f, g = 212f, b = 168f;
                    float lum = 0.86f + 0.16f * n - 0.12f * stain;
                    r *= lum; g *= lum * 0.99f; b *= lum * 0.95f;
                    float a = 255f;
                    // the edges: worn, darkened, here and there torn
                    float edge = Mathf.Min(Mathf.Min(i, W - 1 - i), Mathf.Min(j, H - 1 - j));
                    float tear = 3f + Chapter1Gen.Noise(i * 0.05f + j * 0.05f, (i - j) * 0.03f, 75) * 9f;
                    if (edge < tear) a = 0f;
                    float burn = Mathf.Clamp01(1f - (edge - tear) / 22f);
                    r *= 1f - burn * 0.55f; g *= 1f - burn * 0.62f; b *= 1f - burn * 0.72f;
                    px[(H - 1 - j) * W + i] = new Color32((byte)r, (byte)g, (byte)b, (byte)a);
                    if (a == 0f) continue;

                    float h = hgt[k];
                    if (h < 0f)
                    {
                        // the sea: a little cooler, lines along the shore, a few waves
                        Blend(i, j, new Color32(196, 196, 170, 255), 0.45f);
                        float d = sea[k];
                        if (d < 1.6f) Blend(i, j, Ink, 0.85f);
                        else if (Mathf.Abs(d - 5f) < 0.55f) Blend(i, j, Water, 0.45f);
                        else if (Mathf.Abs(d - 9.5f) < 0.5f) Blend(i, j, Water, 0.3f);
                        else if (Mathf.Abs(d - 15f) < 0.5f) Blend(i, j, Water, 0.16f);
                        else if (d > 22f && j % 11 == 0)
                        {
                            float wv = Mathf.Sin((i + j * 0.7f) * 0.55f);
                            if (wv > 0.3f && Chapter1Gen.Noise(i * 0.06f, j * 0.06f, 76) > 0.58f) Blend(i, j - (wv > 0.8f ? 1 : 0), Water, 0.35f);
                        }
                        continue;
                    }
                    // the land: shaded from the north-west and hatched where it falls away from the light
                    int i0 = Math.Max(0, i - 1), i1 = Math.Min(W - 1, i + 1), j0 = Math.Max(0, j - 1), j1 = Math.Min(H - 1, j + 1);
                    float dx = (hgt[j * W + i1] - hgt[j * W + i0]) / ((i1 - i0) * Chapter1Gen.Cell);
                    float dy = (hgt[j1 * W + i] - hgt[j0 * W + i]) / ((j1 - j0) * Chapter1Gen.Cell);
                    float lit = (dx + dy) * 0.707f;
                    float slope = Mathf.Sqrt(dx * dx + dy * dy);
                    float high = Mathf.Clamp01(h / 170f);
                    Blend(i, j, new Color32(150, 110, 62, 255), high * 0.28f);
                    if (lit < 0f)
                    {
                        float sh = Mathf.Clamp01(-lit * 1.3f);
                        Blend(i, j, new Color32(120, 82, 44, 255), sh * 0.35f);
                        if ((i - j + 3000) % 3 == 0) Blend(i, j, Ink, sh * 0.7f);
                    }
                    else Blend(i, j, new Color32(250, 238, 205, 255), Mathf.Clamp01(lit * 0.8f) * 0.35f);
                    // a few height lines, faint, where the ground is not too steep
                    if (slope < 0.55f && i < W - 1 && j < H - 1)
                    {
                        int c0 = Mathf.FloorToInt(h / 20f);
                        if (c0 != Mathf.FloorToInt(hgt[k + 1] / 20f) || c0 != Mathf.FloorToInt(hgt[k + W] / 20f)) Blend(i, j, Ink, 0.16f);
                    }
                    // the streams, the roads (a line) and the footpaths (dotted)
                    float st = L.StreamDist[k];
                    if (st < 4.5f) Blend(i, j, Water, st < 2.5f ? 0.8f : 0.35f);
                    float rd = L.RoadDist[k];
                    if (rd < 5f) Blend(i, j, Ink, rd < 3.2f ? 0.78f : 0.3f);
                    float tr = L.TrailDist[k];
                    if (tr < 3.6f && rd >= 5f && ((i + j) / 3) % 2 == 0) Blend(i, j, Ink, 0.55f);
                }

            // the woods: a little tree for some of them, one in each small square
            var used = new HashSet<int>();
            foreach (var t in L.Trees)
            {
                if (t.Kind == 3) continue;
                float x = Chapter1Gen.PixelX(t.X) - Chapter1Gen.PX0, y = Chapter1Gen.PixelY(t.Z) - Chapter1Gen.PY0;
                int key = ((int)(y / 10f)) * 1000 + (int)(x / 10f);
                if (!used.Add(key)) continue;
                x += (Chapter1Gen.Noise(x * 0.7f, y * 0.7f, 77) - 0.5f) * 4f;
                if (t.Kind == 0 || t.Kind == 4)
                {
                    Stroke(x, y - 3.2f, x, y + 1.2f, 0.6f, 2.8f, new Color32(58, 64, 30, 255), 0.5f);
                    Blend((int)x, (int)y + 2, Ink, 0.6f);
                }
                else
                {
                    Dot(x, y - 1f, 1.6f, new Color32(74, 78, 36, 255), 0.42f);
                    Blend((int)x, (int)y + 1, Ink, 0.6f);
                    Blend((int)x, (int)y + 2, Ink, 0.5f);
                }
            }

            // the frontier wall of Boeotia: a heavy line with battlements, its towers
            {
                var P = Chapter1Gen.WallPts;
                for (int k = 2; k < P.Length; k += 2)
                {
                    float ax = P[k - 2] - Chapter1Gen.PX0, ay = P[k - 1] - Chapter1Gen.PY0, bx = P[k] - Chapter1Gen.PX0, by = P[k + 1] - Chapter1Gen.PY0;
                    Stroke(ax, ay, bx, by, 2.6f, 2.6f, Ink, 0.85f);
                    float len = Mathf.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                    for (float u = 2f; u < len; u += 5f) { float t = u / len; Dot(ax + (bx - ax) * t, ay + (by - ay) * t - 2f, 0.9f, Ink, 0.8f); }
                }
                var T = Chapter1Gen.WallTowers;
                for (int k = 0; k < T.Length; k += 2) { Dot(T[k] - Chapter1Gen.PX0, T[k + 1] - Chapter1Gen.PY0, 3f, Ink, 0.9f); Dot(T[k] - Chapter1Gen.PX0, T[k + 1] - Chapter1Gen.PY0, 1.4f, Red, 0.9f); }
            }
            // the places: a ring of red ink (Thebes: its walls; the village and the port: a few houses)
            foreach (var p in Chapter1Gen.Places)
            {
                if (!p.Shown || string.IsNullOrEmpty(p.Name) || !Known(p.Id)) continue;
                float x = p.X - Chapter1Gen.PX0, y = p.Y - Chapter1Gen.PY0;
                if (p.Id == "thebes")
                {
                    Ring(x, y, 11f, 1.6f, Red, 0.9f);
                    for (int q = 0; q < 16; q++) { float an = q * Mathf.PI / 8f; Dot(x + Mathf.Cos(an) * 11f, y + Mathf.Sin(an) * 11f, 1.4f, Red, 0.9f); }
                    for (int q = 0; q < 9; q++) Dot(x - 5f + (q % 3) * 5f, y - 5f + (q / 3) * 5f, 1.2f, Ink, 0.75f);
                }
                else if (p.Id == "village" || p.Id == "port")
                {
                    for (int q = 0; q < 5; q++) Dot(x - 4f + (q % 3) * 4f, y - 2f + (q / 3) * 4f, 1.1f, Ink, 0.8f);
                    Ring(x, y, 7f, 1.1f, Red, 0.8f);
                }
                else
                {
                    Ring(x, y, 3.6f, 1.1f, Red, 0.9f);
                    Dot(x, y, 1f, Red, 0.9f);
                }
            }

            // Kleandros's camp (a ring of ink, a dot), the Persian camps (a red tent; crossed out once plundered)
            {
                var Qk = Chapter1Quests.Instance;
                foreach (var p in Chapter1Gen.Places)
                {
                    float x = p.X - Chapter1Gen.PX0, y = p.Y - Chapter1Gen.PY0;
                    if (p.Id == "mcamp2" && Qk != null && Qk.Has("mercs_paid")) { Ring(x, y, 3.6f, 1.1f, Ink, 0.9f); Dot(x, y, 1.4f, Ink, 0.9f); }
                    if (PersiansShown(Qk) && System.Array.IndexOf(Chapter1Quests.PersianCamps, p.Id) >= 0)
                    {
                        Stroke(x - 3f, y + 2.5f, x, y - 3f, 1.6f, 1.6f, Red, 0.9f); Stroke(x, y - 3f, x + 3f, y + 2.5f, 1.6f, 1.6f, Red, 0.9f); Stroke(x - 3f, y + 2.5f, x + 3f, y + 2.5f, 1.6f, 1.6f, Red, 0.9f);
                        if (Qk.Has("raided_" + p.Id)) { Stroke(x - 4.5f, y - 4.5f, x + 4.5f, y + 4.5f, 1.4f, 1.4f, Ink, 0.95f); Stroke(x - 4.5f, y + 4.5f, x + 4.5f, y - 4.5f, 1.4f, 1.4f, Ink, 0.95f); }
                    }
                }
            }

            // Pantites' camp: a red cross, once he has said where he waits
            var Qx = Chapter1Quests.Instance;
            if (Qx != null && Qx.Has("q_main") && !Qx.Has("thebes_in"))
                foreach (var p in Chapter1Gen.Places)
                    if (p.Id == "msgcamp")
                    {
                        float x = p.X - Chapter1Gen.PX0, y = p.Y - Chapter1Gen.PY0;
                        Stroke(x - 6f, y - 6f, x + 6f, y + 6f, 3f, 3f, Red, 1f); Stroke(x - 6f, y + 6f, x + 6f, y - 6f, 3f, 3f, Red, 1f);
                    }

            // the compass rose, in the sea to the south-east
            {
                float x = RoseX - Chapter1Gen.PX0, y = RoseY - Chapter1Gen.PY0;
                Ring(x, y, 20f, 1f, Ink, 0.7f);
                Ring(x, y, 23f, 0.8f, Ink, 0.45f);
                for (int q = 0; q < 8; q++)
                {
                    float an = q * Mathf.PI / 4f, len = q % 2 == 0 ? (q == 6 ? 30f : 24f) : 13f;
                    var c = q == 6 ? Red : Ink;
                    Stroke(x, y, x + Mathf.Cos(an) * len, y + Mathf.Sin(an) * len, q % 2 == 0 ? 4f : 2.4f, 0.4f, c, 0.85f);
                }
                Dot(x, y, 2f, Ink, 0.9f);
            }

            if (Plan) DrawPlan();
            var t2 = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Ch1Map" };
            t2.SetPixels32(px);
            t2.Apply(false, true);
            px = null;
            return t2;
        }
    }
}
