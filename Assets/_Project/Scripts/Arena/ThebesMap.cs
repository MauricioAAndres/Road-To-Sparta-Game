using System.Collections.Generic;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Arena
{
    /// <summary>
    /// The map of chapter II (M): Thebes and its plain on parchment, drawn from the land itself (the sea, the waters, the
    /// roads, the frontier wall, the city's ring of walls and its streets, its great buildings), the places' names once
    /// found, and a red X where the group must go now. Like chapter I's, no mark for the player.
    /// </summary>
    public class ThebesMap : MonoBehaviour
    {
        public static ThebesMap Instance { get; private set; }
        public static bool Force;
        bool forced;
        GameHUD hud; RectTransform hudRoot; GameObject root; RectTransform sheet; Texture2D tex; Font font;
        readonly List<(Text t, float u, float v, int size)> labels = new List<(Text, float, float, int)>();
        Vector2 laidFor;
        const int TW = 800, TH = 700; // 2 m a pixel
        const float X0 = 0f, Y0 = 0f, Scale = 2f;

        public static ThebesMap Attach(GameObject host, GameHUD h)
        {
            var m = host.AddComponent<ThebesMap>();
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

        public void Rebuild() { if (root != null) Destroy(root); root = null; labels.Clear(); }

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
            if (root != null)
            {
                if (root.activeSelf != open) { root.SetActive(open); if (open) { root.transform.SetAsLastSibling(); Rebuild(); Build(); } }
                if (open) Layout();
            }
        }

        void Build()
        {
            if (hudRoot == null) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (tex == null) tex = Paint();
            root = new GameObject("TebMap", typeof(RectTransform));
            root.transform.SetParent(hudRoot, false);
            var rt = (RectTransform)root.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var dim = new GameObject("Dim", typeof(RectTransform)).AddComponent<Image>();
            dim.transform.SetParent(rt, false);
            var drt = dim.rectTransform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
            dim.color = new Color(0.04f, 0.03f, 0.02f, 0.93f); dim.raycastTarget = false;
            var img = new GameObject("Sheet", typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(rt, false); img.texture = tex; img.raycastTarget = false;
            sheet = img.rectTransform; sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(0.5f, 0.5f);
            var ink = new Color(0.25f, 0.15f, 0.07f);
            var D = Thebes.Director;
            Label("TEBAS", 745f, 700f, 15, FontStyle.Bold, ink);
            Label("MURALLA DE BEOCIA", 380f, 62f, 10, FontStyle.Bold, ink);
            Label("TIERRA DE BEOCIA", 300f, 1330f, 14, FontStyle.Bold, ink);
            foreach (var p in ThebesGen.Places) if (p.R > 0f && D != null && D.Found.Contains(p.Name)) Label(p.Name, p.X, p.Y + 18f, 9, FontStyle.Normal, ink);
            foreach (var l in ThebesGen.Lots) if (D != null && D.Found.Contains(l.Name)) Label(l.Name, l.C.x, l.C.y, 8, FontStyle.Normal, ink);
            foreach (var g in ThebesGen.Gates) if (!g.Postern) Label(g.Name, g.At.x, g.At.y + (g.At.y > 1000f ? 16f : -14f), 7, FontStyle.Italic, ink);
            // where to go now: a red X
            string key = D == null ? "rope" : !D.Has("rope") ? "rope" : !D.Has("tavern") ? "tavern_door" : "electra_in";
            if (ThebesCity.Marks.TryGetValue(key, out var at)) Label("X", ThebesGen.PX(at.x), ThebesGen.PY(at.z), 16, FontStyle.Bold, new Color(0.62f, 0.12f, 0.08f));
            if (D != null && !D.Has("rope")) Label("PANTITES", ThebesGen.RopeX, 30f, 8, FontStyle.Bold, new Color(0.62f, 0.12f, 0.08f));
            Label("N", 1540f, 1290f, 12, FontStyle.Bold, ink);
            var close = Text(rt, "(" + InputBindings.Short(GameAction.Map) + ") CERRAR EL MAPA", 11, new Color(0.9f, 0.82f, 0.62f));
            close.alignment = TextAnchor.LowerCenter;
            var crt = close.rectTransform; crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0f); crt.anchoredPosition = new Vector2(0f, 6f); crt.sizeDelta = new Vector2(400f, 16f);
            laidFor = Vector2.zero;
            Layout();
        }

        void Label(string s, float X, float Y, int size, FontStyle style, Color c)
        {
            var t = Text(sheet, s, size, c);
            t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter;
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.95f, 0.88f, 0.7f, 0.85f); o.effectDistance = new Vector2(1f, -1f);
            labels.Add((t, (X - X0) / (TW * Scale), 1f - (Y - Y0) / (TH * Scale), size));
        }

        Text Text(RectTransform parent, string s, int size, Color c)
        {
            var go = new GameObject("T", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.text = s; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        void Layout()
        {
            if (sheet == null || hudRoot == null) return;
            Vector2 room = hudRoot.rect.size;
            if (room == laidFor) return;
            laidFor = room;
            float aspect = (float)TW / TH;
            float w = room.x * 0.96f, h = (room.y - 26f) * 0.97f;
            if (w / h > aspect) w = h * aspect; else h = w / aspect;
            sheet.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            sheet.anchoredPosition = new Vector2(0f, 8f);
            float k = Mathf.Clamp(w / 720f, 0.75f, 2f);
            foreach (var l in labels)
            {
                var rt = l.t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(l.u, l.v);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(10f, 10f);
                rt.anchoredPosition = Vector2.zero;
                l.t.fontSize = Mathf.Max(7, Mathf.RoundToInt(l.size * k));
            }
        }

        // ------------------------------------------------------------------ the drawing
        Color32[] px;
        static readonly Color Paper = new Color(0.9f, 0.83f, 0.66f), InkC = new Color(0.3f, 0.2f, 0.1f), WaterC = new Color(0.45f, 0.58f, 0.62f);

        Texture2D Paint()
        {
            float t0 = Time.realtimeSinceStartup;
            px = new Color32[TW * TH];
            for (int j = 0; j < TH; j++)
                for (int i = 0; i < TW; i++)
                {
                    float X = X0 + i * Scale, Y = Y0 + j * Scale;
                    float h = ThebesGen.HeightAt(ThebesGen.WX(X), ThebesGen.WZ(Y));
                    float n = Mathf.PerlinNoise(X / 37f, Y / 37f) * 0.06f + Mathf.PerlinNoise(X / 7f, Y / 7f) * 0.03f;
                    Color c = Paper * (0.95f + n);
                    // the hills in sepia, darker as they rise
                    c = Color.Lerp(c, new Color(0.7f, 0.58f, 0.4f), Mathf.InverseLerp(14f, 60f, h) * 0.7f);
                    if (X > ThebesGen.CoastX(Y)) c = Color.Lerp(c, WaterC, Mathf.InverseLerp(0f, -3f, h) * 0.8f + 0.2f);
                    px[(TH - 1 - j) * TW + i] = c;
                }
            // the vineyards, the grove: little marks
            for (float X = 800f; X < 930f; X += 6f) for (float Y = 160f; Y < 370f; Y += 4f) Dot(X, Y, 0.8f, new Color(0.45f, 0.5f, 0.28f), 0.6f);
            for (float X = 206f; X < 330f; X += 10f) for (float Y = 168f; Y < 302f; Y += 10f) Dot(X, Y, 2.2f, new Color(0.42f, 0.48f, 0.28f), 0.7f);
            // the waters
            foreach (var r in ThebesGen.Rivers) Poly(r.Pts, r.Width * 0.5f + 1.5f, WaterC * 0.85f, 0.9f);
            // the roads, the streets
            foreach (var r in ThebesGen.Tracks) Poly(r.Pts, 2f, new Color(0.58f, 0.44f, 0.28f), 0.7f);
            foreach (var r in ThebesGen.Roads) Poly(r.Pts, Mathf.Max(2.2f, r.Width * 0.45f), r.Paved ? new Color(0.62f, 0.52f, 0.38f) : new Color(0.58f, 0.44f, 0.28f), 0.85f);
            // the city: the quarters' houses as hatching, the great buildings as blocks
            for (float X = 350f; X < 1160f; X += Scale)
                for (float Y = 540f; Y < 1200f; Y += Scale)
                {
                    float cd = ThebesGen.CityDepth(X, Y);
                    if (cd < 0f) continue;
                    if (ThebesGen.InLot(X, Y, 0f, out var lot)) { Blend(X, Y, lot.Id == "cadmea" ? new Color(0.78f, 0.68f, 0.5f) : new Color(0.66f, 0.55f, 0.4f), 0.55f); continue; }
                    if (ThebesGen.RoadDist(X, Y, out _, true) < 0f) continue;
                    bool hatch = Mathf.Repeat(X + Y, 7f) < 2.2f && cd > 9f;
                    Blend(X, Y, hatch ? new Color(0.55f, 0.42f, 0.28f) : new Color(0.84f, 0.76f, 0.6f), hatch ? 0.5f : 0.4f);
                }
            // the walls
            var wall = ThebesGen.CityWall;
            for (int i = 0; i < wall.Length; i++) Seg(wall[i], wall[(i + 1) % wall.Length], 3.2f, InkC, 1f);
            Seg(new Vector2(ThebesGen.BoeotiaX0, ThebesGen.BoeotiaY), new Vector2(ThebesGen.BoeotiaX1, ThebesGen.BoeotiaY), 3f, InkC, 1f);
            foreach (float tx in ThebesGen.BoeotiaTowers) Dot(tx, ThebesGen.BoeotiaY, 6f, InkC, 1f);
            for (int i = 0; i < wall.Length; i++) Dot(wall[i].x, wall[i].y, 6f, InkC, 1f);
            // the Persians' tents (red)
            for (int row = 0; row < 4; row++) for (int i = 0; i < 5; i++) Dot(92f + i * 24f + (row % 2) * 10f, 780f + row * 34f, 5f, new Color(0.6f, 0.18f, 0.12f), 0.9f);
            foreach (var p in new[] { new Vector2(1090f, 245f), new Vector2(1210f, 405f) }) for (int i = 0; i < 3; i++) { float a = i * 120f * Mathf.Deg2Rad; Dot(p.x + Mathf.Sin(a) * 11f, p.y - Mathf.Cos(a) * 11f, 4.5f, new Color(0.6f, 0.18f, 0.12f), 0.9f); }
            // the compass rose
            Seg(new Vector2(1540f, 1310f), new Vector2(1540f, 1380f), 2.5f, InkC, 1f);
            Seg(new Vector2(1505f, 1345f), new Vector2(1575f, 1345f), 1.5f, InkC, 1f);
            var t = new Texture2D(TW, TH, TextureFormat.RGBA32, true) { name = "ThebesMap", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(px); t.Apply(true, true);
            px = null;
            Debug.Log($"[TEB] the map drawn in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
            return t;
        }

        void Blend(float X, float Y, Color c, float a)
        {
            int i = Mathf.RoundToInt((X - X0) / Scale), j = Mathf.RoundToInt((Y - Y0) / Scale);
            if (i < 0 || j < 0 || i >= TW || j >= TH) return;
            int k = (TH - 1 - j) * TW + i;
            px[k] = Color.Lerp(px[k], c, a);
        }

        void Dot(float X, float Y, float r, Color c, float a)
        {
            for (float y = -r; y <= r; y += Scale * 0.5f)
                for (float x = -r; x <= r; x += Scale * 0.5f)
                    if (x * x + y * y <= r * r) Blend(X + x, Y + y, c, a);
        }

        void Seg(Vector2 a, Vector2 b, float r, Color c, float al)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / Scale));
            for (int s = 0; s <= n; s++) { var p = Vector2.Lerp(a, b, s / (float)n); Dot(p.x, p.y, r, c, al * 0.35f); }
        }

        void Poly(Vector2[] pts, float r, Color c, float a) { for (int i = 0; i + 1 < pts.Length; i++) Seg(pts[i], pts[i + 1], r, c, a); }
    }
}
