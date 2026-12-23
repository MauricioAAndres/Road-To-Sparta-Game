using System.Collections.Generic;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;
using G1 = Gladiator.Arena.Chapter1Gen;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>The map of chapter III (M): an old parchment drawn from the land, like chapter I's: the mountains hatched,
    /// the river, the roads, the woods; a place's name is written once it has been found. No mark for the player.</summary>
    public class Chapter3Map : MonoBehaviour
    {
        public static Chapter3Map Instance { get; private set; }
        public static bool Force; bool forced;
        GameHUD hud; RectTransform hudRoot, sheet; GameObject root; Texture2D tex; Font font; Vector2 laidFor;
        readonly List<(Text t, float u, float v, float dy, int size)> labels = new List<(Text, float, float, float, int)>();
        static readonly Color32 Ink = new Color32(64, 38, 18, 255), Red = new Color32(150, 34, 20, 255), Water = new Color32(52, 74, 96, 255);

        public static void Attach(GameObject host, GameHUD h)
        {
            var m = Instance = host.AddComponent<Chapter3Map>(); m.hud = h;
            m.hudRoot = h != null && h.Compass != null ? h.Compass.transform.parent as RectTransform : null; GameHUD.MapAvailable = true;
        }
        void OnDestroy() { if (Instance == this) Instance = null; GameHUD.MapAvailable = false; GameHUD.MapOpen = false; Rebuild(); }
        public void Rebuild() { if (root != null) Destroy(root); root = null; if (tex != null) Destroy(tex); tex = null; labels.Clear(); }

        void Update()
        {
            bool open = GameHUD.MapOpen;
            if (GameInput.MapPressed && !GameInput.Paused) open = !open;
            if (GameHUD.MapOpen && GameInput.InfoPressed) open = false;
            if (GameInput.Paused) open = false;
            if (Force) open = true; else if (forced) open = false;
            forced = Force;
            if (open && root == null) Build();
            if (open && hud != null) hud.InfoOpen = false;
            GameHUD.MapOpen = open;
            if (root == null) return;
            if (root.activeSelf != open) { root.SetActive(open); if (open) root.transform.SetAsLastSibling(); }
            if (open) Layout();
        }

        static bool Known(string id) => id == "electra" || id == "megara" || id == "plataea" || (Chapter3Director.Instance != null && Chapter3Director.Instance.Found.Contains(id));

        void Build()
        {
            if (hudRoot == null) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); tex = Paint(Chapter3Land.Land);
            root = new GameObject("Ch3Map", typeof(RectTransform)); root.transform.SetParent(hudRoot, false);
            var rt = (RectTransform)root.transform; Full(rt);
            var dim = new GameObject("Dim", typeof(RectTransform)).AddComponent<Image>(); dim.transform.SetParent(rt, false); Full(dim.rectTransform); dim.color = new Color(0.04f, 0.03f, 0.02f, 0.93f); dim.raycastTarget = false;
            var img = new GameObject("Sheet", typeof(RectTransform)).AddComponent<RawImage>(); img.transform.SetParent(rt, false); img.texture = tex; img.raycastTarget = false;
            sheet = img.rectTransform; sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(0.5f, 0.5f);
            foreach (var p in G3.Places) if (Known(p.Id)) { bool big = p.Id == "electra" || p.Id == "megara" || p.Id == "plataea"; Label(p.Id == "electra" ? "TEBAS" : p.Id == "megara" ? "MEGARA" : p.Name, p.X, p.Y, p.Id == "plataea" ? 15f : p.Id == "actaeon" ? -14f : p.Id == "megara" ? -20f : 7f, big ? 12 : 8, big ? FontStyle.Bold : FontStyle.Normal); }
            Label("N", 500f, 40f, 0f, 12, FontStyle.Bold);
            var close = MakeText(rt, "(" + InputBindings.Short(GameAction.Map) + ") CERRAR EL MAPA", 11, new Color(0.9f, 0.82f, 0.62f)); close.alignment = TextAnchor.LowerCenter;
            var crt = close.rectTransform; crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0f); crt.anchoredPosition = new Vector2(0f, 3f); crt.sizeDelta = new Vector2(400f, 16f);
            laidFor = Vector2.zero; Layout();
        }
        static void Full(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        void Label(string s, float px, float py, float below, int size, FontStyle style)
        {
            var t = MakeText(sheet, s, size, Ink); t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter;
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.95f, 0.88f, 0.7f, 0.85f); o.effectDistance = new Vector2(1f, -1f);
            labels.Add((t, px / G3.W, 1f - py / G3.H, below, size));
        }
        Text MakeText(RectTransform parent, string s, int size, Color c)
        {
            var go = new GameObject("T", typeof(RectTransform)); go.transform.SetParent(parent, false); var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.text = s; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        void Layout()
        {
            if (sheet == null || hudRoot == null) return;
            Vector2 room = hudRoot.rect.size; if (room == laidFor) return; laidFor = room;
            float h = (room.y - 22f) * 0.98f, w = h * G3.W / G3.H; sheet.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h)); sheet.anchoredPosition = new Vector2(0f, 8f);
            float k = Mathf.Clamp(h / 520f, 0.8f, 2f);
            foreach (var l in labels)
            {
                var rt = l.t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(l.u, l.v); rt.pivot = new Vector2(0.5f, l.dy != 0f ? 1f : 0.5f);
                rt.sizeDelta = new Vector2(10f, 10f); rt.anchoredPosition = new Vector2(0f, -l.dy * w / G3.W); l.t.fontSize = Mathf.Max(7, Mathf.RoundToInt(l.size * k));
            }
        }

        // ------------------------------------------------------------------ the drawing
        Color32[] px;
        void Blend(int i, int j, Color32 c, float a)
        {
            if (i < 0 || j < 0 || i >= G3.W || j >= G3.H || a <= 0f) return;
            int k = (G3.H - 1 - j) * G3.W + i; var o = px[k]; if (a > 1f) a = 1f;
            px[k] = new Color32((byte)(o.r + (c.r - o.r) * a), (byte)(o.g + (c.g - o.g) * a), (byte)(o.b + (c.b - o.b) * a), o.a);
        }
        void Dot(float x, float y, float r, Color32 c, float a)
        {
            for (int j = Mathf.FloorToInt(y - r - 1); j <= y + r + 1; j++) for (int i = Mathf.FloorToInt(x - r - 1); i <= x + r + 1; i++)
                Blend(i, j, c, a * Mathf.Clamp01(r + 0.5f - Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y))));
        }
        void Ring(float x, float y, float r, float w, Color32 c, float a)
        {
            for (int j = Mathf.FloorToInt(y - r - w - 1); j <= y + r + w + 1; j++) for (int i = Mathf.FloorToInt(x - r - w - 1); i <= x + r + w + 1; i++)
                Blend(i, j, c, a * Mathf.Clamp01(w * 0.5f + 0.5f - Mathf.Abs(Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y)) - r)));
        }
        void Stroke(float x0, float y0, float x1, float y1, float w, Color32 c, float a)
        { float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); int n = Mathf.Max(2, Mathf.CeilToInt(len * 2f)); for (int s = 0; s <= n; s++) Dot(x0 + (x1 - x0) * s / n, y0 + (y1 - y0) * s / n, w * 0.5f, c, a); }

        Texture2D Paint(G3.Land L)
        {
            int W = G3.W, H = G3.H; px = new Color32[W * H]; var hg = L.Height;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                int k = j * W + i; float n = G1.Noise(i * 0.02f, j * 0.02f, 71) * 0.6f + G1.Noise(i * 0.09f, j * 0.09f, 72) * 0.3f + G1.Noise(i * 0.5f, j * 0.5f, 73) * 0.1f;
                float lum = 0.86f + 0.16f * n - 0.12f * Mathf.Clamp01((G1.Noise(i * 0.012f, j * 0.012f, 74) - 0.62f) * 4f), edge = Mathf.Min(Mathf.Min(i, W - 1 - i), Mathf.Min(j, H - 1 - j)), tear = 2f + G1.Noise(i * 0.05f + j * 0.05f, (i - j) * 0.03f + 40f, 75) * 7f, burn = Mathf.Clamp01(1f - (edge - tear) / 16f);
                px[(H - 1 - j) * W + i] = new Color32((byte)(232f * lum * (1f - burn * 0.55f)), (byte)(210f * lum * (1f - burn * 0.62f)), (byte)(160f * lum * (1f - burn * 0.72f)), (byte)(edge < tear ? 0 : 255)); if (edge < tear) continue;
                int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(W - 1, i + 1), j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(H - 1, j + 1); float h = hg[k];
                float dx = (hg[j * W + i1] - hg[j * W + i0]) / ((i1 - i0) * G3.Cell), dy = (hg[j1 * W + i] - hg[j0 * W + i]) / ((j1 - j0) * G3.Cell), lit = (dx + dy) * 0.707f, slope = Mathf.Sqrt(dx * dx + dy * dy);
                Blend(i, j, new Color32(150, 110, 62, 255), Mathf.Clamp01(h / 330f) * 0.34f);
                if (lit < 0f) { float sh = Mathf.Clamp01(-lit * 1.2f); Blend(i, j, new Color32(120, 82, 44, 255), sh * 0.35f); if ((i - j + 3000) % 3 == 0) Blend(i, j, Ink, sh * 0.65f); } else Blend(i, j, new Color32(250, 238, 205, 255), Mathf.Clamp01(lit * 0.8f) * 0.35f);
                if (slope < 0.55f && i < W - 1 && j < H - 1) { int c0 = Mathf.FloorToInt(h / 25f); if (c0 != Mathf.FloorToInt(hg[k + 1] / 25f) || c0 != Mathf.FloorToInt(hg[k + W] / 25f)) Blend(i, j, Ink, 0.15f); }
            }
            foreach (var s in G3.Streams) for (int q = 1; q < s.Line.Count; q++) Stroke(s.Line[q - 1][0], s.Line[q - 1][1], s.Line[q][0], s.Line[q][1], s.Half > 2f ? 3f : 1.4f, Water, 0.5f);
            foreach (var r in G3.Roads) { var l = G1.Line(r.Pts); for (int q = 0; q < l.Count; q++) if (r.Main) Dot(l[q][0], l[q][1], 0.7f, Ink, 0.55f); else if (q % 6 < 4) Dot(l[q][0], l[q][1], 0.6f, Ink, 0.7f); }
            var used = new HashSet<int>();
            foreach (var t in L.Trees)
            {
                if (t.Kind == 3) continue; float x = G3.PixelX(t.X), y = G3.PixelY(t.Z); if (L.Sample(L.RoadDist, x, y) < 16f || !used.Add((int)(y / 9f) * 1000 + (int)(x / 9f))) continue;
                if (t.Kind == 0 || t.Kind == 4) { for (int q = 0; q < 5; q++) Dot(x, y - 3.4f + q, 0.2f + q * 0.28f, new Color32(58, 64, 30, 255), 0.35f); Blend((int)x, (int)y + 2, Ink, 0.6f); } else { Dot(x, y - 1f, 1.5f, new Color32(74, 78, 36, 255), 0.4f); Blend((int)x, (int)y + 1, Ink, 0.6f); }
            }
            foreach (var p in G3.Places)
            {
                if (!Known(p.Id)) continue;
                if (p.Id == "plataea") { Ring(p.X, p.Y, 12f, 1.6f, Red, 0.9f); for (int q = 0; q < 9; q++) Dot(p.X - 5f + q % 3 * 5f, p.Y - 5f + q / 3 * 5f, 1.2f, Ink, 0.75f); }
                else if (p.Id == "electra" || p.Id == "megara") { Ring(p.X, p.Y, 6f, 1.5f, Red, 0.9f); Dot(p.X, p.Y, 2f, Ink, 0.8f); }
                else { Ring(p.X, p.Y, 3.4f, 1.1f, Red, 0.9f); Dot(p.X, p.Y, 1f, Red, 0.9f); }
            }
            Stroke(500f, 74f, 500f, 52f, 1.6f, Red, 0.85f); Stroke(500f, 52f, 496f, 59f, 1.4f, Red, 0.85f); Stroke(500f, 52f, 504f, 59f, 1.4f, Red, 0.85f);
            var t2 = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Ch3Map" };
            t2.SetPixels32(px); t2.Apply(false, true); px = null; return t2;
        }
    }
}
