using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gladiator.Arena
{
    /// <summary>
    /// The map editor of Thebes (F2): the city from straight above, the game stopped. Its roads and streets drawn over it:
    /// pick one, drag its points, add a point (Shift+click on it), take one away (right click or Supr), draw new ones,
    /// change their kind (principal, calle, callejon, tierra) and width. Ctrl+Z / Ctrl+Y undo and redo, Ctrl+S saves the
    /// map file; APLICAR saves and builds Thebes again from it (the editor opens again where it was).
    /// </summary>
    public class ThebesEditor : MonoBehaviour
    {
        public static ThebesEditor Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.open;
        /// <summary>After APLICAR: the editor opens again on the new city, the view where it was.</summary>
        static bool reopen; static Vector3 reCenter; static float reSize = 160f;

        enum Tool { Select, Draw, Houses, Props, Paint }

        Fighter player;
        bool open;
        Camera cam;
        float? hour; float gameHour;
        /// <summary>Tests: the houses tool on (their outlines drawn).</summary>
        public void HousesTool() { tool = Tool.Houses; drawing = null; }
        public void PropsTool() { tool = Tool.Props; drawing = null; }
        public void PaintTool() { tool = Tool.Paint; drawing = null; }
        readonly List<Behaviour> paused = new List<Behaviour>();
        bool fog; float shadow, timeScale = 1f;

        ThebesMapFile.Map map;
        readonly List<string> undo = new List<string>(), redo = new List<string>();
        bool dirty;
        Tool tool = Tool.Select;
        int sel = -1, selPt = -1, hoverRoad = -1, hoverPt = -1;
        bool dragging; bool dragPushed;
        string newKind = "calle";
        int hsel = -1; bool hplace, hdrag, hdragPushed; Vector2 hoff; string hKind = "comun"; float hYaw; int unfixClicks;
        int psel = -1; bool pplace, pdrag, pdragPushed, painting; Vector2 poff, lastPaint; string pKind = "olive_tree"; float pYaw; int linePieces, pCat; System.Random prng = new System.Random(7);
        ThebesMapFile.Road drawing;
        string note = ""; float noteT;
        int forgetClicks; float forgetT;
        Rect panel;
        GUIStyle label, small, button, head, smallButton;

        public static ThebesEditor Attach(GameObject host, Fighter p)
        {
            var e = host.AddComponent<ThebesEditor>();
            e.player = p;
            Instance = e;
            return e;
        }

        void Start() { if (reopen) { reopen = false; Open(); cam.transform.position = reCenter; cam.orthographicSize = reSize; Say("MAPA APLICADO: " + ThebesMapFile.Source.ToUpperInvariant()); } }

        void OnDestroy() { if (open) Close(); if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ open / close
        public void Open()
        {
            if (open) return;
            open = true;
            map = ThebesMapFile.FromLines(ThebesGen.Roads);
            var fx = ThebesMapFile.FixedHouses;
            if (fx != null) { map.fixedHouses = true; foreach (var h0 in fx) map.houses.Add(h0.Copy()); }
            var fp = ThebesMapFile.Props; if (fp != null) foreach (var p0 in fp) map.props.Add(p0.Copy());
            var fs = ThebesMapFile.Strokes; if (fs != null) foreach (var s0 in fs) if (s0 != null && s0.pts != null) map.floors.Add(new ThebesMapFile.Stroke { kind = s0.kind, r = s0.r, pts = new List<Vector2>(s0.pts) });
            stroke = null;
            psel = -1; pplace = false;
            hsel = -1; hplace = false;
            undo.Clear(); redo.Clear(); dirty = false; sel = selPt = -1; drawing = null; tool = Tool.Select;
            // the game stops: the clock, the people, the player's hands
            timeScale = Time.timeScale; Time.timeScale = 0f;
            ThebesDirector.Hold = true;
            GameInput.Paused = true; // the game hears no keys (the editor reads them itself)
            paused.Clear();
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) if (c.enabled) { c.enabled = false; paused.Add(c); }
            foreach (var c in FindObjectsByType<ArenaCamera>(FindObjectsSortMode.None)) if (c.enabled) { c.enabled = false; paused.Add(c); }
            // every other camera and the screen's canvases off (the map alone, in daylight)
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.enabled) { c.enabled = false; paused.Add(c); }
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; paused.Add(c); }
            hour = DayNightCycle.ForcedHour; DayNightCycle.ForcedHour = 12f; gameHour = Thebes.Hour; Thebes.Hour = 12f;
            fog = RenderSettings.fog; RenderSettings.fog = false;
            shadow = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 600f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            // the camera straight above, north up
            var go = new GameObject("EditorCam");
            cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 160f;
            cam.nearClipPlane = 1f; cam.farClipPlane = 2000f;
            cam.depth = 50f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.45f, 0.5f, 0.42f);
            Vector3 at = player != null ? player.transform.position : ThebesGen.Flat(745f, 860f);
            go.transform.position = new Vector3(at.x, 700f, at.z);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Debug.Log("[TEB] editor: open");
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            if (cam != null) Destroy(cam.gameObject);
            DayNightCycle.ForcedHour = hour; Thebes.Hour = gameHour;
            foreach (var b in paused) if (b != null) b.enabled = true;
            paused.Clear();
            RenderSettings.fog = fog; QualitySettings.shadowDistance = shadow;
            Time.timeScale = timeScale <= 0f ? 1f : timeScale;
            ThebesDirector.Hold = false;
            GameInput.Paused = false; GameInput.SuppressFrame = Time.frameCount;
            Debug.Log("[TEB] editor: closed");
        }

        /// <summary>Close, and the player stands where the view is (on the ground there).</summary>
        public void GoHere()
        {
            Vector3 c = cam != null ? cam.transform.position : player.transform.position;
            Close();
            if (player != null) ThebesWatch.Place(player, new Vector3(c.x, ThebesGen.HeightAt(c.x, c.z), c.z));
        }

        // ------------------------------------------------------------------ edits (also for the tests)
        void Push() { undo.Add(JsonUtility.ToJson(map)); if (undo.Count > 100) undo.RemoveAt(0); redo.Clear(); dirty = true; }
        public void Undo() { if (undo.Count == 0) return; redo.Add(JsonUtility.ToJson(map)); map = JsonUtility.FromJson<ThebesMapFile.Map>(undo[undo.Count - 1]); undo.RemoveAt(undo.Count - 1); Fix(); dirty = true; Say("DESHECHO"); }
        public void Redo() { if (redo.Count == 0) return; undo.Add(JsonUtility.ToJson(map)); map = JsonUtility.FromJson<ThebesMapFile.Map>(redo[redo.Count - 1]); redo.RemoveAt(redo.Count - 1); Fix(); dirty = true; Say("REHECHO"); }
        void Fix() { if (map.floors == null) map.floors = new List<ThebesMapFile.Stroke>(); stroke = null; if (psel >= map.props.Count) psel = -1; if (hsel >= map.houses.Count) hsel = -1; if (sel >= map.roads.Count) sel = -1; if (sel < 0 || selPt >= map.roads[sel].pts.Count) selPt = -1; }

        public int RoadCount => map != null ? map.roads.Count : 0;
        public ThebesMapFile.Road RoadAt(int i) => map.roads[i];
        public int IndexOf(string id) { for (int i = 0; i < map.roads.Count; i++) if (map.roads[i].id == id) return i; return -1; }

        public int AddRoad(string kind, IList<Vector2> pts)
        {
            Push();
            var r = new ThebesMapFile.Road { id = NewId(), kind = kind, width = ThebesMapFile.DefaultWidth(kind), pts = new List<Vector2>(pts) };
            map.roads.Add(r);
            sel = map.roads.Count - 1; selPt = -1;
            return sel;
        }

        public void MovePoint(int road, int i, Vector2 p, bool push = true)
        {
            if (push) Push();
            var pts = map.roads[road].pts;
            bool loop = pts.Count > 2 && (pts[0] - pts[pts.Count - 1]).sqrMagnitude < 0.01f;
            pts[i] = p;
            if (loop && i == 0) pts[pts.Count - 1] = p;
            else if (loop && i == pts.Count - 1) pts[0] = p;
        }

        public void InsertPoint(int road, int after, Vector2 p) { Push(); map.roads[road].pts.Insert(after + 1, p); }

        public void DeletePoint(int road, int i)
        {
            var pts = map.roads[road].pts;
            if (pts.Count <= 2) { DeleteRoad(road); return; }
            Push(); pts.RemoveAt(i); selPt = -1;
        }

        public void DeleteRoad(int road) { Push(); map.roads.RemoveAt(road); sel = -1; selPt = -1; }

        public void SetKind(int road, string kind)
        {
            var r = map.roads[road];
            if (r.kind == kind) return;
            Push();
            // the width follows the kind, unless it had been set by hand
            if (Mathf.Abs(r.width - ThebesMapFile.DefaultWidth(r.kind)) < 0.01f) r.width = ThebesMapFile.DefaultWidth(kind);
            r.kind = kind;
        }

        public void SetWidth(int road, float w) { Push(); map.roads[road].width = Mathf.Clamp(Mathf.Round(w * 2f) / 2f, 2f, 14f); }

        string NewId() { int n = 1; while (IndexOf("e_" + n) >= 0) n++; return "e_" + n; }

        // ------------------------------------------------------------------ the houses (once fixed)
        public bool HousesFixed => map != null && map.fixedHouses;
        public int HouseCount => map != null ? map.houses.Count : 0;
        public ThebesMapFile.House HouseAt(int i) => map.houses[i];
        public int SelectedHouse => hsel;

        /// <summary>The city's houses as they stand go into the map, each one to move by hand (the streets no longer raise them).</summary>
        public void FixHouses()
        {
            if (map.fixedHouses) return;
            Push();
            map.fixedHouses = true; map.houses.Clear();
            foreach (var h in ThebesCity.Placed) map.houses.Add(h.Copy());
            hsel = -1;
            Say($"{map.houses.Count} CASAS FIJADAS");
        }

        /// <summary>Back to houses the city raises along its streets (the hand-placed ones go).</summary>
        public void UnfixHouses() { if (!map.fixedHouses) return; Push(); map.fixedHouses = false; map.houses.Clear(); hsel = -1; hplace = false; Say("CASAS AUTOMATICAS"); }

        static float Snap5(float v) => Mathf.Round(v * 2f) / 2f;

        public int AddHouse(string kind, Vector2 at, float yaw)
        {
            Push();
            ThebesMapFile.HouseSize(kind, out float w, out float d, out float h);
            map.houses.Add(new ThebesMapFile.House { x = Snap5(at.x), y = Snap5(at.y), yaw = Mathf.Repeat(yaw, 360f), w = w, d = d, h = h, kind = kind });
            return hsel = map.houses.Count - 1;
        }

        public void MoveHouse(int i, Vector2 to, bool push = true) { if (push) Push(); map.houses[i].x = Snap5(to.x); map.houses[i].y = Snap5(to.y); }
        public void TurnHouse(int i, float deg) { Push(); map.houses[i].yaw = Mathf.Repeat(Mathf.Round((map.houses[i].yaw + deg) * 10f) / 10f, 360f); }
        public void DeleteHouse(int i) { Push(); map.houses.RemoveAt(i); hsel = -1; }
        public int CopyHouse(int i) { Push(); var h = map.houses[i].Copy(); h.x += 3f; h.y += 3f; map.houses.Add(h); return hsel = map.houses.Count - 1; }

        public void SetHouseKind(int i, string kind)
        {
            var h = map.houses[i];
            if (h.kind == kind) return;
            Push();
            ThebesMapFile.HouseSize(kind, out h.w, out h.d, out h.h);
            h.kind = kind;
        }

        public void SizeHouse(int i, float dw, float dd, float dh)
        {
            var h = map.houses[i];
            if (h.kind == "entrable") return; // its rooms want its own size
            Push();
            float min = h.kind == "noble" ? 12f : 4f;
            h.w = Mathf.Clamp(h.w + dw, min, 40f); h.d = Mathf.Clamp(h.d + dd, min, 40f); h.h = Mathf.Clamp(h.h + dh, 2.6f, 9f);
        }

        Quaternion HQ(ThebesMapFile.House h) => Quaternion.Euler(0f, h.yaw, 0f);

        /// <summary>The house under a plan point (the topmost: the last drawn), or -1.</summary>
        int HouseUnder(Vector2 plan)
        {
            Vector3 p = ThebesGen.Flat(plan.x, plan.y);
            for (int i = map.houses.Count - 1; i >= 0; i--)
            {
                var h = map.houses[i];
                Vector3 l = Quaternion.Inverse(HQ(h)) * (p - ThebesGen.Flat(h.x, h.y));
                if (Mathf.Abs(l.x) <= h.w * 0.5f && Mathf.Abs(l.z) <= h.d * 0.5f) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------ the trees and things
        public int PropCount => map != null ? map.props.Count : 0;
        public ThebesMapFile.Prop PropAt(int i) => map.props[i];

        /// <summary>A group's pieces where they would go: round <paramref name="at"/>, the whole turned <paramref name="yaw"/>.</summary>
        static List<ThebesMapFile.Prop> SetAt(string set, Vector2 at, float yaw)
        {
            var l = ThebesMapFile.SetPieces(set);
            float c = Mathf.Cos(yaw * Mathf.Deg2Rad), s = Mathf.Sin(yaw * Mathf.Deg2Rad);
            foreach (var p in l)
            {
                float x = p.x, y = p.y;
                p.x = at.x + x * c - y * s; p.y = at.y + x * s + y * c; p.yaw = Mathf.Repeat(p.yaw + yaw, 360f);
            }
            return l;
        }

        /// <summary>Puts a whole group (one undo); returns how many pieces.</summary>
        public int PutSet(string set, Vector2 at, float yaw)
        {
            Push();
            var l = SetAt(set, at, yaw);
            foreach (var p in l)
            {
                int i = AddProp(p.kind, new Vector2(p.x, p.y), p.yaw, false);
                map.props[i].tall = Mathf.Round(p.tall * 100f) / 100f;
                if (!ThebesMapFile.IsTree(p.kind)) map.props[i].yaw = Mathf.Round(p.yaw * 10f) / 10f;
            }
            psel = -1;
            return l.Count;
        }

        public int AddProp(string kind, Vector2 at, float yaw, bool push = true)
        {
            if (push) Push(); else dirty = true;
            bool tree = ThebesMapFile.IsTree(kind);
            float tall = ThebesMapFile.PropTall(kind);
            // trees each a little different: their height, which way they grow
            if (tree) { tall *= 0.85f + (float)prng.NextDouble() * 0.3f; yaw = (float)prng.NextDouble() * 360f; }
            float R1(float v) => Mathf.Round(v * 10f) / 10f;
            map.props.Add(new ThebesMapFile.Prop { kind = kind, x = R1(at.x), y = R1(at.y), yaw = R1(Mathf.Repeat(yaw, 360f)), tall = Mathf.Round(tall * 100f) / 100f });
            return psel = map.props.Count - 1;
        }

        public void MoveProp(int i, Vector2 to, bool push = true) { if (push) Push(); map.props[i].x = Mathf.Round(to.x * 10f) / 10f; map.props[i].y = Mathf.Round(to.y * 10f) / 10f; }
        public void TurnProp(int i, float deg) { Push(); map.props[i].yaw = Mathf.Repeat(Mathf.Round(map.props[i].yaw + deg), 360f); }
        public void DeleteProp(int i) { Push(); map.props.RemoveAt(i); psel = -1; }
        public int CopyProp(int i) { Push(); var p = map.props[i].Copy(); p.x += 2f; p.y += 2f; map.props.Add(p); return psel = map.props.Count - 1; }
        public void SizeProp(int i, float f) { Push(); var p = map.props[i]; p.tall = Mathf.Clamp(Mathf.Round(p.tall * f * 100f) / 100f, 0.3f, 25f); }
        public void SetPropKind(int i, string kind) { var p = map.props[i]; if (p.kind == kind) return; Push(); p.kind = kind; p.tall = ThebesMapFile.PropTall(kind); }

        /// <summary>A wall torch near a house (within 1.6 m of a wall, or inside it): on that wall, looking out.</summary>
        /// <summary>The things that stick to the nearest wall: the wall torch and the door.</summary>
        static bool OnWall(string kind) => kind == "torch_wall" || kind == "door_wall";

        public bool WallSnap(Vector2 plan, out Vector2 at, out float yaw)
        {
            at = plan; yaw = 0f;
            if (map == null) return false;
            float best = 1.6f; bool hit = false;
            Vector3 p = ThebesGen.Flat(plan.x, plan.y);
            foreach (var h in map.houses)
            {
                if (Mathf.Abs(h.x - plan.x) > 30f || Mathf.Abs(h.y - plan.y) > 30f) continue;
                var q = HQ(h); Vector3 o = ThebesGen.Flat(h.x, h.y);
                Vector3 l = Quaternion.Inverse(q) * (p - o);
                float hw = h.w * 0.5f, hd = h.d * 0.5f, ax = Mathf.Abs(l.x), az = Mathf.Abs(l.z);
                bool inside = ax <= hw && az <= hd;
                // which wall: inside, the nearest one; outside, the one it stands furthest beyond
                bool side = inside ? hw - ax < hd - az : ax - hw > az - hd;
                float cx = Mathf.Clamp(l.x, -hw, hw), cz = Mathf.Clamp(l.z, -hd, hd);
                Vector3 n;
                if (side) { cx = Mathf.Sign(l.x) * hw; n = new Vector3(Mathf.Sign(l.x), 0f, 0f); }
                else { cz = Mathf.Sign(l.z) * hd; n = new Vector3(0f, 0f, Mathf.Sign(l.z)); }
                float d = (new Vector3(cx, 0f, cz) - new Vector3(l.x, 0f, l.z)).magnitude;
                if (d >= best) continue;
                best = d; hit = true;
                Vector3 wn = q * n, w = o + q * new Vector3(cx, 0f, cz) + wn * 0.07f;
                at = new Vector2(ThebesGen.PX(w.x), ThebesGen.PY(w.z));
                yaw = Mathf.Repeat(Mathf.Atan2(wn.x, wn.z) * Mathf.Rad2Deg, 360f);
            }
            return hit;
        }

        // ------------------------------------------------------------------ the painted floors
        public int StrokeCount => map != null && map.floors != null ? map.floors.Count : 0;
        public ThebesMapFile.Stroke StrokeAt(int i) => map.floors[i];
        string fKind = "lajas"; float fR = 1.5f; ThebesMapFile.Stroke stroke;

        /// <summary>A whole stroke of the brush (one undo): a floor (or "borrar") along the points.</summary>
        public int PaintStroke(string kind, float r, IList<Vector2> pts)
        {
            Push();
            if (map.floors == null) map.floors = new List<ThebesMapFile.Stroke>();
            var s = new ThebesMapFile.Stroke { kind = kind, r = Mathf.Clamp(r, 0.25f, 6f) };
            foreach (var p in pts) s.pts.Add(new Vector2(Mathf.Round(p.x * 10f) / 10f, Mathf.Round(p.y * 10f) / 10f));
            map.floors.Add(s);
            return map.floors.Count - 1;
        }

        /// <summary>The prop under the mouse (within its reach, or a few pixels for the small ones), or -1.</summary>
        int PropUnder(Vector2 plan, Vector2 mouse)
        {
            int best = -1; float bd = float.MaxValue, mpp = MetresPerPixel;
            for (int i = map.props.Count - 1; i >= 0; i--)
            {
                var p = map.props[i];
                float d = (new Vector2(p.x, p.y) - plan).magnitude, reach = Mathf.Max(ThebesMapFile.PropRadius(p), 8f * mpp);
                if (d <= reach && d < bd) { bd = d; best = i; }
            }
            return best;
        }

        static Color PropColor(string kind) => System.Array.IndexOf(ThebesMapFile.WaterKinds, kind) >= 0 ? new Color(0.4f, 0.75f, 1f) : System.Array.IndexOf(ThebesMapFile.GardenKinds, kind) >= 0 ? new Color(0.6f, 1f, 0.5f) : ThebesMapFile.IsTree(kind) ? new Color(0.35f, 0.9f, 0.35f) : ThebesMapFile.IsLight(kind) ? new Color(1f, 0.5f, 0.15f) : kind.StartsWith("statue") || kind == "hoplite_statue" || kind == "broken_column" || kind == "greek_altar" ? new Color(0.92f, 0.92f, 0.98f) : new Color(0.95f, 0.8f, 0.45f);

        void DrawProp(ThebesMapFile.Prop p, Color c, bool on)
        {
            float r = Mathf.Max(ThebesMapFile.PropRadius(p) / MetresPerPixel, 5f);
            Vector2 g = Gui(new Vector2(p.x, p.y));
            var o = ThebesGen.Flat(p.x, p.y); var q = Quaternion.Euler(0f, p.yaw, 0f);
            Vector2 C(float x, float z) => GuiW(o + q * new Vector3(x, 0f, z) * (r * MetresPerPixel));
            float px = on ? 3f : 1.5f;
            Line(C(-1, -1), C(1, -1), px, c); Line(C(1, -1), C(1, 1), px, c); Line(C(1, 1), C(-1, 1), px, c); Line(C(-1, 1), C(-1, -1), px, c);
            if (!ThebesMapFile.IsTree(p.kind)) Line(g, C(0f, 1.6f), px, c);
            else Dot(g, Mathf.Min(6f, r), c);
        }

        static readonly string[] Cats = { "ARBOLES", "COSAS", "LUCES", "AGUA", "JARDIN", "CERCAS", "MERCADO", "PLAZAS" };
        static readonly string[][] CatK = { ThebesMapFile.TreeKinds, ThebesMapFile.ThingKinds, ThebesMapFile.LightKinds, ThebesMapFile.WaterKinds, ThebesMapFile.GardenKinds, ThebesMapFile.FenceKinds, ThebesMapFile.StallKinds, ThebesMapFile.SetKinds };
        static readonly string[][] CatN = { ThebesMapFile.TreeNames, ThebesMapFile.ThingNames, ThebesMapFile.LightNames, ThebesMapFile.WaterNames, ThebesMapFile.GardenNames, ThebesMapFile.FenceNames, ThebesMapFile.StallNames, ThebesMapFile.SetNames };
        static string[] CatKinds(int c) => CatK[c];
        static string[] CatNames(int c) => CatN[c];

        void PropPanel()
        {
            GUILayout.Label($"Arboles y cosas puestos a mano: {map.props.Count}", small);
            bool editing = psel >= 0 && !pplace;
            string cur = editing ? map.props[psel].kind : pKind;
            System.Action<string> pick = kd => { pKind = kd; if (ThebesMapFile.IsSet(kd)) { pplace = true; psel = -1; } else if (editing) SetPropKind(psel, kd); };
            // one category at a time (the one of what is chosen when a prop is picked)
            if (editing) for (int c = 0; c < Cats.Length; c++) if (System.Array.IndexOf(CatKinds(c), cur) >= 0) pCat = c;
            for (int r = 0; r < Cats.Length; r += 3)
            {
                GUILayout.BeginHorizontal();
                for (int c = r; c < Mathf.Min(r + 3, Cats.Length); c++)
                    if (GUILayout.Toggle(pCat == c, Cats[c], smallButton, GUILayout.Height(24f)) && pCat != c) pCat = c;
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(4f);
            Grid(CatKinds(pCat), CatNames(pCat), cur, pick, 3);
            if (ThebesProps.Linear(cur)) GUILayout.Label("Arrastrando se pone en fila, una pieza tras otra, siguiendo el mouse.", small);
            if (OnWall(cur)) GUILayout.Label("Se pega sola a la pared de la casa mas cercana (a menos de 1,6 m), mirando hacia afuera.", small);
            if (ThebesMapFile.IsSet(cur)) GUILayout.Label("Click: pone la plaza entera (despues cada cosa se edita sola). Q / E: girarla. Un deshacer la saca toda.", small);
            if (GUILayout.Toggle(pplace, pplace ? "PONIENDO: CLICK EN EL MAPA" : "PONER EN EL MAPA", button)) { if (!pplace) { pplace = true; psel = -1; } } else pplace = false;
            if (pplace) GUILayout.Label("Click: uno. Arrastrar: una fila (pintar). Q / E: girar. Click derecho o Esc: dejar de poner.", small);
            else if (editing)
            {
                var p = map.props[psel];
                GUILayout.Label($"X {p.x:0.0}  Y {p.y:0.0}  giro {p.yaw:0}°", small);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Alto: {p.tall:0.0} m", label, GUILayout.Width(130f));
                if (GUILayout.Button("-", button, GUILayout.Width(40f))) SizeProp(psel, 1f / 1.1f);
                if (GUILayout.Button("+", button, GUILayout.Width(40f))) SizeProp(psel, 1.1f);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("GIRAR -15", button)) TurnProp(psel, -15f);
                if (GUILayout.Button("GIRAR +15", button)) TurnProp(psel, 15f);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("COPIAR (Ctrl+D)", button)) CopyProp(psel);
                if (GUILayout.Button("BORRAR (Supr)", button)) DeleteProp(psel);
                GUILayout.EndHorizontal();
                GUILayout.Label("Arrastrar: mover. Q / E: girar 15 (Shift: 90).", small);
            }
            else GUILayout.Label("Click en uno para elegirlo. (Los arboles que arma el campo solo no se editan aca.)", small);
        }

        void Grid(string[] kinds, string[] names, string current, System.Action<string> pick, int cols)
        {
            foreach (var nm in names) if (nm.Length > 10) cols = Mathf.Min(cols, 2); // the long names, two to a row
            GridRows(kinds, names, current, pick, cols);
        }

        void GridRows(string[] kinds, string[] names, string current, System.Action<string> pick, int cols)
        {
            for (int i = 0; i < kinds.Length; i += cols)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + cols, kinds.Length); j++)
                {
                    var c = GUI.backgroundColor;
                    if (kinds[j] == current) GUI.backgroundColor = PropColor(current);
                    if (GUILayout.Button(names[j], smallButton, GUILayout.Width(252f / cols))) pick(kinds[j]);
                    GUI.backgroundColor = c;
                }
                GUILayout.EndHorizontal();
            }
        }

        public void Save() { ThebesMapFile.Save(map); dirty = false; Say("GUARDADO EN " + ThebesMapFile.FilePath); }

        /// <summary>Save, and Thebes is built again from the file (from its save, if there is one); the editor opens again.</summary>
        public void Apply()
        {
            Save();
            reopen = true; reCenter = cam.transform.position; reSize = cam.orthographicSize;
            Close();
            Debug.Log("[TEB] editor: applying the map (Thebes again)");
            Thebes.Continue();
        }

        public void Forget()
        {
            ThebesMapFile.Forget();
            reopen = true; reCenter = cam.transform.position; reSize = cam.orthographicSize;
            Close();
            Thebes.Continue();
        }

        void Say(string s) { note = s; noteT = 4f; }

        // ------------------------------------------------------------------ the plan and the screen
        Vector2 PlanOfScreen(Vector2 s) { Vector3 w = cam.ScreenToWorldPoint(new Vector3(s.x, s.y, 10f)); return new Vector2(ThebesGen.PX(w.x), ThebesGen.PY(w.z)); }
        /// <summary>A plan point on the screen, GUI way up (y from the top).</summary>
        Vector2 Gui(Vector2 p) { Vector3 s = cam.WorldToScreenPoint(ThebesGen.Flat(p.x, p.y) + Vector3.up * 50f); return new Vector2(s.x, Screen.height - s.y); }
        float MetresPerPixel => cam.orthographicSize * 2f / Screen.height;

        int NearestPoint(int road, Vector2 mouse, float px)
        {
            int best = -1; float bd = px;
            var pts = map.roads[road].pts;
            for (int i = 0; i < pts.Count; i++) { float d = (Gui(pts[i]) - mouse).magnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        int NearestRoad(Vector2 planP, out int seg)
        {
            int best = -1; seg = -1; float bd = 1e9f, mpp = MetresPerPixel;
            for (int r = 0; r < map.roads.Count; r++)
            {
                var pts = map.roads[r].pts;
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    float d = ThebesGen.DistTo(new[] { pts[i], pts[i + 1] }, planP.x, planP.y, out _) - map.roads[r].width * 0.5f;
                    if (d < bd) { bd = d; best = r; seg = i; }
                }
            }
            return bd < 8f * mpp ? best : -1;
        }

        /// <summary>Near another road's point: there (so streets meet).</summary>
        Vector2 Snap(Vector2 p, Vector2 mouse, int skipRoad, int skipPt)
        {
            for (int r = 0; r < map.roads.Count; r++)
                for (int i = 0; i < map.roads[r].pts.Count; i++)
                {
                    if (r == skipRoad && i == skipPt) continue;
                    if ((Gui(map.roads[r].pts[i]) - mouse).magnitude < 9f) return map.roads[r].pts[i];
                }
            return new Vector2(Mathf.Round(p.x * 2f) / 2f, Mathf.Round(p.y * 2f) / 2f);
        }

        // ------------------------------------------------------------------ input
        void Update()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (noteT > 0f) noteT -= Time.unscaledDeltaTime;
            if (forgetT > 0f) forgetT -= Time.unscaledDeltaTime; else forgetClicks = 0;
            if (k != null && k.f2Key.wasPressedThisFrame && (open || !GameInput.Paused)) { if (open) Close(); else Open(); return; }
            if (!open || cam == null || k == null || m == null) return;

            bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed, shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            // the view: WASD / arrows, the wheel (towards the mouse), dragging with the right or middle button
            float dt = Time.unscaledDeltaTime, sp = cam.orthographicSize * 1.2f * dt;
            Vector3 mv = Vector3.zero;
            if (!ctrl)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) mv.z += sp;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) mv.z -= sp;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) mv.x += sp;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) mv.x -= sp;
            }
            cam.transform.position += mv;
            Vector2 ms = m.position.ReadValue(), mouse = new Vector2(ms.x, Screen.height - ms.y);
            bool overPanel = panel.Contains(mouse);
            float wheel = m.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && !overPanel)
            {
                Vector3 before = cam.ScreenToWorldPoint(new Vector3(ms.x, ms.y, 10f));
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * (wheel > 0f ? 0.85f : 1.18f), 12f, 480f);
                Vector3 after = cam.ScreenToWorldPoint(new Vector3(ms.x, ms.y, 10f));
                cam.transform.position += new Vector3(before.x - after.x, 0f, before.z - after.z);
            }
            if (m.middleButton.isPressed || (m.rightButton.isPressed && ((tool == Tool.Select && hoverPt < 0) || (tool == Tool.Houses && !hplace) || (tool == Tool.Props && !pplace) || tool == Tool.Paint)))
            {
                Vector2 d = m.delta.ReadValue() * MetresPerPixel;
                cam.transform.position -= new Vector3(d.x, 0f, d.y);
            }

            // keys
            if (ctrl && k.zKey.wasPressedThisFrame) Undo();
            if (ctrl && k.yKey.wasPressedThisFrame) Redo();
            if (ctrl && k.sKey.wasPressedThisFrame) Save();
            if (!ctrl && k.digit1Key.wasPressedThisFrame) { tool = Tool.Select; drawing = null; }
            if (!ctrl && k.digit2Key.wasPressedThisFrame) { tool = Tool.Draw; drawing = null; }
            if (!ctrl && k.digit3Key.wasPressedThisFrame) { tool = Tool.Houses; drawing = null; }
            if (!ctrl && k.digit4Key.wasPressedThisFrame) { tool = Tool.Props; drawing = null; }
            if (!ctrl && k.digit5Key.wasPressedThisFrame) { tool = Tool.Paint; drawing = null; }
            if (k.escapeKey.wasPressedThisFrame) { if (drawing != null) drawing = null; else if (hplace) hplace = false; else if (pplace) pplace = false; else { sel = -1; selPt = -1; hsel = -1; psel = -1; } }

            Vector2 plan = PlanOfScreen(ms);
            hoverRoad = NearestRoad(plan, out int hoverSeg);
            hoverPt = sel >= 0 ? NearestPoint(sel, mouse, 9f) : -1;

            if (tool == Tool.Select)
            {
                if ((k.deleteKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) && sel >= 0)
                {
                    if (selPt >= 0) DeletePoint(sel, selPt); else DeleteRoad(sel);
                }
                if (m.rightButton.wasPressedThisFrame && !overPanel && sel >= 0 && hoverPt >= 0) DeletePoint(sel, hoverPt);
                if (m.leftButton.wasPressedThisFrame && !overPanel)
                {
                    if (sel >= 0 && hoverPt >= 0) { selPt = hoverPt; dragging = true; dragPushed = false; }
                    else if (sel >= 0 && shift && hoverRoad == sel)
                    {
                        NearestRoad(plan, out int sg);
                        InsertPoint(sel, sg, Snap(plan, mouse, -1, -1));
                        selPt = sg + 1; dragging = true; dragPushed = true;
                    }
                    else { sel = hoverRoad; selPt = -1; }
                }
                if (dragging && m.leftButton.isPressed && sel >= 0 && selPt >= 0)
                {
                    Vector2 to = Snap(plan, mouse, sel, selPt);
                    if (to != map.roads[sel].pts[selPt]) { MovePoint(sel, selPt, to, !dragPushed); dragPushed = true; }
                }
                if (!m.leftButton.isPressed) dragging = false;
            }
            else if (tool == Tool.Paint)
            {
                // the brush: Q / E smaller, bigger; dragging paints (one undo a stroke); Shift+click a straight line on
                // from where the last stroke ended
                if (k.qKey.wasPressedThisFrame) fR = Mathf.Max(0.25f, fR - (fR > 2f ? 0.5f : 0.25f));
                if (k.eKey.wasPressedThisFrame) fR = Mathf.Min(6f, fR + (fR >= 2f ? 0.5f : 0.25f));
                if (m.leftButton.wasPressedThisFrame && !overPanel)
                {
                    var last = map.floors.Count > 0 ? map.floors[map.floors.Count - 1] : null;
                    var pts = new List<Vector2>();
                    if (shift && last != null && last.pts.Count > 0) pts.Add(last.pts[last.pts.Count - 1]);
                    pts.Add(plan);
                    PaintStroke(fKind, fR, pts);
                    stroke = shift && pts.Count > 1 ? null : map.floors[map.floors.Count - 1];
                }
                else if (stroke != null && m.leftButton.isPressed)
                {
                    var last = stroke.pts[stroke.pts.Count - 1];
                    if ((plan - last).magnitude >= Mathf.Max(0.3f, fR * 0.35f)) stroke.pts.Add(new Vector2(Mathf.Round(plan.x * 10f) / 10f, Mathf.Round(plan.y * 10f) / 10f));
                }
                if (!m.leftButton.isPressed) stroke = null;
            }
            else if (tool == Tool.Props)
            {
                float turn = (k.qKey.wasPressedThisFrame ? -1f : 0f) + (k.eKey.wasPressedThisFrame ? 1f : 0f);
                if (k.rKey.wasPressedThisFrame && !ctrl) turn = 6f;
                if (shift) turn *= 6f;
                if (pplace)
                {
                    // a click puts one; dragging paints a row (trees spaced by their size), one undo for the stroke
                    pYaw = Mathf.Repeat(pYaw + turn * 15f, 360f);
                    if (ThebesMapFile.IsSet(pKind))
                    {
                        // a whole square at once (Q / E turn it): one undo, each piece then its own
                        if (m.leftButton.wasPressedThisFrame && !overPanel) PutSet(pKind, plan, pYaw);
                        if (m.rightButton.wasPressedThisFrame && !overPanel) pplace = false;
                        return;
                    }
                    if (ThebesProps.Linear(pKind))
                    {
                        // fences and hedges: dragging lays pieces end to end along the mouse, each turned along it
                        float len = ThebesProps.PieceLength;
                        if (m.leftButton.wasPressedThisFrame && !overPanel) { painting = true; lastPaint = plan; linePieces = 0; }
                        else if (painting && m.leftButton.isPressed)
                        {
                            Vector2 d = plan - lastPaint;
                            while (d.magnitude >= len)
                            {
                                Vector2 dir = d.normalized;
                                float yaw = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                                AddProp(pKind, lastPaint + dir * (len * 0.5f), yaw, linePieces == 0);
                                lastPaint += dir * len; linePieces++; d = plan - lastPaint;
                            }
                        }
                        if (painting && !m.leftButton.isPressed)
                        {
                            if (linePieces == 0) AddProp(pKind, lastPaint, pYaw, true); // a click: one piece, turned with Q / E
                            painting = false;
                        }
                        if (m.rightButton.wasPressedThisFrame && !overPanel) pplace = false;
                        return;
                    }
                    if (OnWall(pKind))
                    {
                        // on the nearest wall of a house, looking out (with no wall near: where the mouse is, turned with Q / E)
                        if (m.leftButton.wasPressedThisFrame && !overPanel)
                        {
                            bool w = WallSnap(plan, out var at, out float wy);
                            AddProp(pKind, w ? at : plan, w ? wy : pYaw, true);
                            if (!w) Say("SIN PARED CERCA: QUEDA DONDE ESTA EL MOUSE");
                        }
                        if (m.rightButton.wasPressedThisFrame && !overPanel) pplace = false;
                        return;
                    }
                    if (m.leftButton.wasPressedThisFrame && !overPanel) { AddProp(pKind, plan, pYaw, true); painting = true; lastPaint = plan; }
                    else if (painting && m.leftButton.isPressed && !overPanel)
                    {
                        float gap = ThebesMapFile.IsTree(pKind) ? Mathf.Clamp(ThebesMapFile.PropTall(pKind) * 0.8f, 2.5f, 8f) : Mathf.Max(1.5f, ThebesMapFile.PropTall(pKind) * 1.2f);
                        if ((plan - lastPaint).magnitude >= gap) { AddProp(pKind, plan, pYaw, false); lastPaint = plan; }
                    }
                    if (!m.leftButton.isPressed) painting = false;
                    if (m.rightButton.wasPressedThisFrame && !overPanel) pplace = false;
                    return;
                }
                if (psel >= 0)
                {
                    if (turn != 0f) TurnProp(psel, turn * 15f);
                    if (k.deleteKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) { DeleteProp(psel); return; }
                    if (ctrl && k.dKey.wasPressedThisFrame) CopyProp(psel);
                }
                if (m.leftButton.wasPressedThisFrame && !overPanel)
                {
                    psel = PropUnder(plan, mouse);
                    if (psel >= 0) { pdrag = true; pdragPushed = false; poff = plan - new Vector2(map.props[psel].x, map.props[psel].y); }
                }
                if (pdrag && m.leftButton.isPressed && psel >= 0)
                {
                    Vector2 to = plan - poff; var p = map.props[psel];
                    if (OnWall(p.kind) && WallSnap(to, out var wat, out float wyaw)) to = wat; else wyaw = p.yaw;
                    if ((to - new Vector2(p.x, p.y)).magnitude > 0.1f) { MoveProp(psel, to, !pdragPushed); pdragPushed = true; p.yaw = Mathf.Round(Mathf.Repeat(wyaw, 360f) * 10f) / 10f; }
                }
                if (!m.leftButton.isPressed) pdrag = false;
            }
            else if (tool == Tool.Houses)
            {
                if (!map.fixedHouses) return;
                // Q / E turn (15 degrees; with Shift 90), R a quarter; Supr deletes; Ctrl+D copies
                float turn = (k.qKey.wasPressedThisFrame ? -1f : 0f) + (k.eKey.wasPressedThisFrame ? 1f : 0f);
                if (k.rKey.wasPressedThisFrame && !ctrl) turn = 6f;
                if (shift) turn *= 6f;
                if (hplace)
                {
                    hYaw = Mathf.Repeat(hYaw + turn * 15f, 360f);
                    if (m.leftButton.wasPressedThisFrame && !overPanel) { AddHouse(hKind, plan, hYaw); Say("CASA NUEVA (" + hKind.ToUpperInvariant() + ")"); }
                    if (m.rightButton.wasPressedThisFrame && !overPanel) hplace = false;
                    return;
                }
                if (hsel >= 0)
                {
                    if (turn != 0f) TurnHouse(hsel, turn * 15f);
                    if (k.deleteKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) { DeleteHouse(hsel); return; }
                    if (ctrl && k.dKey.wasPressedThisFrame) CopyHouse(hsel);
                }
                if (m.leftButton.wasPressedThisFrame && !overPanel)
                {
                    hsel = HouseUnder(plan);
                    if (hsel >= 0) { hdrag = true; hdragPushed = false; hoff = plan - new Vector2(map.houses[hsel].x, map.houses[hsel].y); }
                }
                if (hdrag && m.leftButton.isPressed && hsel >= 0)
                {
                    Vector2 to = plan - hoff;
                    var h = map.houses[hsel];
                    if (Mathf.Abs(Snap5(to.x) - h.x) > 0.01f || Mathf.Abs(Snap5(to.y) - h.y) > 0.01f) { MoveHouse(hsel, to, !hdragPushed); hdragPushed = true; }
                }
                if (!m.leftButton.isPressed) hdrag = false;
            }
            else
            {
                // drawing: each click a point; Enter, a right click or a double point ends it
                if (m.leftButton.wasPressedThisFrame && !overPanel)
                {
                    Vector2 p = Snap(plan, mouse, -1, -1);
                    if (drawing == null) drawing = new ThebesMapFile.Road { kind = newKind, width = ThebesMapFile.DefaultWidth(newKind) };
                    if (drawing.pts.Count > 0 && (drawing.pts[drawing.pts.Count - 1] - p).magnitude < 0.6f) EndDraw();
                    else drawing.pts.Add(p);
                }
                if ((m.rightButton.wasPressedThisFrame && !overPanel) || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) EndDraw();
            }
        }

        void EndDraw()
        {
            if (drawing != null && drawing.pts.Count >= 2) { AddRoad(drawing.kind, drawing.pts); map.roads[sel].width = drawing.width; Say("CAMINO NUEVO: " + map.roads[sel].id); }
            drawing = null;
        }

        // ------------------------------------------------------------------ drawing
        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            float len = (b - a).magnitude; if (len < 0.5f) return;
            var keep = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, a);
            GUI.color = c;
            GUI.DrawTexture(new Rect(a.x, a.y - w * 0.5f, len, w), Texture2D.whiteTexture);
            GUI.matrix = keep;
        }

        void Dot(Vector2 p, float s, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(p.x - s * 0.5f, p.y - s * 0.5f, s, s), Texture2D.whiteTexture); }

        static Texture2D disk;
        /// <summary>A round spot <paramref name="s"/> pixels across.</summary>
        void Disk(Vector2 p, float s, Color c)
        {
            if (disk == null)
            {
                const int N = 64; disk = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float d = new Vector2(x + 0.5f - N * 0.5f, y + 0.5f - N * 0.5f).magnitude; disk.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(N * 0.5f - d))); }
                disk.Apply();
            }
            GUI.color = c; GUI.DrawTexture(new Rect(p.x - s * 0.5f, p.y - s * 0.5f, s, s), disk);
        }

        void PaintPanel()
        {
            GUILayout.Label($"Pisos pintados: {StrokeCount} trazos", small);
            var kinds = new string[ThebesMapFile.FloorKinds.Length + 1]; var names = new string[kinds.Length];
            for (int i = 0; i < ThebesMapFile.FloorKinds.Length; i++) { kinds[i] = ThebesMapFile.FloorKinds[i]; names[i] = ThebesMapFile.FloorNames[i]; }
            kinds[kinds.Length - 1] = "borrar"; names[kinds.Length - 1] = "BORRAR";
            KindButtons(kinds, names, fKind, kd => fKind = kd, kd => { int i = System.Array.IndexOf(ThebesMapFile.FloorKinds, kd); return i >= 0 ? ThebesCity.FloorTint(i) : new Color(1f, 0.4f, 0.35f); });
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Pincel: {fR * 2f:0.0} m", label, GUILayout.Width(130f));
            if (GUILayout.Button("-", button, GUILayout.Width(40f))) fR = Mathf.Max(0.25f, fR - (fR > 2f ? 0.5f : 0.25f));
            if (GUILayout.Button("+", button, GUILayout.Width(40f))) fR = Mathf.Min(6f, fR + (fR >= 2f ? 0.5f : 0.25f));
            GUILayout.EndHorizontal();
            GUILayout.Label("Arrastrar: pintar. Shift+click: una linea recta desde donde termino el ultimo trazo (para caminos). Q / E: pincel mas chico / mas grande. BORRAR saca el piso pintado.", small);
            GUILayout.Label("El piso se ve en el juego al APLICAR; aca se ve el dibujo.", small);
        }

        static Color KindColor(string kind) => kind == "principal" ? new Color(1f, 0.82f, 0.3f) : kind == "calle" ? new Color(0.45f, 0.85f, 1f) : kind == "callejon" ? new Color(0.75f, 0.6f, 1f) : new Color(0.85f, 0.55f, 0.3f);

        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true }; label.normal.textColor = Color.white;
            small = new GUIStyle(label) { fontSize = 13 };
            head = new GUIStyle(label) { fontSize = 20, fontStyle = FontStyle.Bold }; head.normal.textColor = new Color(1f, 0.85f, 0.4f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 15 };
            smallButton = new GUIStyle(button) { fontSize = 12, padding = new RectOffset(2, 2, 3, 3) };
        }

        void OnGUI()
        {
            if (!open || cam == null || map == null) return;
            Styles();
            float mpp = MetresPerPixel;
            // the roads
            for (int r = 0; r < map.roads.Count; r++)
            {
                var rd = map.roads[r];
                bool on = r == sel, hov = r == hoverRoad && !on;
                Color c = KindColor(rd.kind); c.a = on ? 0.85f : hov ? 0.7f : 0.45f;
                float w = Mathf.Max(3f, rd.width / mpp);
                for (int i = 0; i + 1 < rd.pts.Count; i++) Line(Gui(rd.pts[i]), Gui(rd.pts[i + 1]), w, c);
                if (on || hov) for (int i = 0; i + 1 < rd.pts.Count; i++) Line(Gui(rd.pts[i]), Gui(rd.pts[i + 1]), 2f, Color.white);
            }
            // the chosen one's points
            if (sel >= 0 && sel < map.roads.Count)
            {
                var pts = map.roads[sel].pts;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 g = Gui(pts[i]);
                    Dot(g, i == selPt ? 15f : i == hoverPt ? 13f : 11f, Color.black);
                    Dot(g, i == selPt ? 11f : i == hoverPt ? 9f : 7f, i == selPt ? new Color(1f, 0.3f, 0.2f) : Color.white);
                }
            }
            // the one being drawn, on to the mouse
            Vector2 ms = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            Vector2 mouse = new Vector2(ms.x, Screen.height - ms.y);
            if (drawing != null && drawing.pts.Count > 0)
            {
                Color c = KindColor(drawing.kind); c.a = 0.8f;
                float w = Mathf.Max(3f, drawing.width / mpp);
                for (int i = 0; i + 1 < drawing.pts.Count; i++) Line(Gui(drawing.pts[i]), Gui(drawing.pts[i + 1]), w, c);
                Line(Gui(drawing.pts[drawing.pts.Count - 1]), mouse, 2f, Color.white);
                foreach (var p in drawing.pts) Dot(Gui(p), 9f, Color.white);
            }
            // the houses: their outlines and a tick where the door looks
            if (Event.current.type == EventType.Repaint && map.fixedHouses && (tool == Tool.Houses || hsel >= 0))
            {
                Rect screen = new Rect(-200f, -200f, Screen.width + 400f, Screen.height + 400f);
                for (int i = 0; i < map.houses.Count; i++)
                {
                    if (tool != Tool.Houses && i != hsel) continue;
                    var h = map.houses[i];
                    Vector2 cg = Gui(new Vector2(h.x, h.y));
                    if (!screen.Contains(cg)) continue;
                    bool on = i == hsel;
                    DrawHouse(h, HouseColor(h.kind, on ? 1f : 0.85f), on ? 3f : 1.5f);
                }
            }
            // the trees and things put by hand: a square as wide as they reach, a tick where they look
            if (Event.current.type == EventType.Repaint && (tool == Tool.Props || psel >= 0))
            {
                Rect screen = new Rect(-100f, -100f, Screen.width + 200f, Screen.height + 200f);
                for (int i = 0; i < map.props.Count; i++)
                {
                    if (tool != Tool.Props && i != psel) continue;
                    var p = map.props[i];
                    Vector2 cg = Gui(new Vector2(p.x, p.y));
                    if (!screen.Contains(cg)) continue;
                    DrawProp(p, i == psel ? Color.white : PropColor(p.kind), i == psel);
                }
            }
            if (pplace && tool == Tool.Props && !panel.Contains(mouse))
            {
                Vector2 pl1 = PlanOfScreen(ms);
                if (ThebesMapFile.IsSet(pKind)) foreach (var sp in SetAt(pKind, pl1, pYaw)) DrawProp(sp, Color.white, false);
                else if (OnWall(pKind) && WallSnap(pl1, out var wat, out float wy)) DrawProp(new ThebesMapFile.Prop { kind = pKind, x = wat.x, y = wat.y, yaw = wy, tall = ThebesMapFile.PropTall(pKind) }, new Color(1f, 0.6f, 0.2f), true);
                else DrawProp(new ThebesMapFile.Prop { kind = pKind, x = pl1.x, y = pl1.y, yaw = pYaw, tall = ThebesMapFile.PropTall(pKind) }, Color.white, true);
            }
            // the painted floors (as they will be once applied), the brush on the mouse
            if (Event.current.type == EventType.Repaint && tool == Tool.Paint && map.floors != null)
            {
                foreach (var s in map.floors)
                {
                    if (s == null || s.pts.Count == 0) continue;
                    int fk = System.Array.IndexOf(ThebesMapFile.FloorKinds, s.kind);
                    Color c = fk >= 0 ? ThebesCity.FloorTint(fk) : new Color(0.55f, 0.12f, 0.1f); c.a = 0.6f;
                    float w = Mathf.Max(2f, s.r * 2f / mpp);
                    for (int i = 0; i + 1 < s.pts.Count; i++) Line(Gui(s.pts[i]), Gui(s.pts[i + 1]), w, c);
                    foreach (var p in s.pts) Disk(Gui(p), w, c);
                }
                if (!panel.Contains(mouse)) { float w = fR * 2f / mpp; Disk(mouse, w + 4f, Color.black); Disk(mouse, w, fKind == "borrar" ? new Color(1f, 0.3f, 0.25f, 0.5f) : new Color(1f, 1f, 1f, 0.35f)); }
            }
            if (hplace && tool == Tool.Houses && !panel.Contains(mouse))
            {
                Vector2 pl0 = PlanOfScreen(ms);
                ThebesMapFile.HouseSize(hKind, out float gw, out float gd, out float gh);
                DrawHouse(new ThebesMapFile.House { x = Snap5(pl0.x), y = Snap5(pl0.y), yaw = hYaw, w = gw, d = gd, h = gh, kind = hKind }, Color.white, 2.5f);
            }
            GUI.color = Color.white;

            // the panel
            panel = new Rect(10f, 10f, 300f, Screen.height - 20f);
            GUI.color = new Color(0f, 0f, 0f, 0.72f); GUI.DrawTexture(panel, Texture2D.whiteTexture); GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(panel.x + 12f, panel.y + 10f, panel.width - 24f, panel.height - 20f));
            GUILayout.Label("EDITOR DE TEBAS", head);
            GUILayout.Label("Mapa: " + ThebesMapFile.Source, small);
            Vector2 pl = PlanOfScreen(ms);
            GUILayout.Label($"Cursor: X {pl.x:0}  Y {pl.y:0}   zoom {cam.orthographicSize:0}", small);
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(tool == Tool.Select, "1 SELECCIONAR", button)) { if (tool != Tool.Select) { tool = Tool.Select; drawing = null; } }
            if (GUILayout.Toggle(tool == Tool.Draw, "2 DIBUJAR", button)) tool = Tool.Draw;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(tool == Tool.Houses, "3 CASAS", button)) { if (tool != Tool.Houses) { tool = Tool.Houses; drawing = null; } }
            if (GUILayout.Toggle(tool == Tool.Props, "4 ARBOLES Y COSAS", smallButton, GUILayout.Height(26f))) { if (tool != Tool.Props) { tool = Tool.Props; drawing = null; } }
            GUILayout.EndHorizontal();
            if (GUILayout.Toggle(tool == Tool.Paint, "5 PISOS (PINCEL)", button)) { if (tool != Tool.Paint) { tool = Tool.Paint; drawing = null; } }
            GUILayout.Space(8f);
            if (tool == Tool.Paint) PaintPanel();
            else if (tool == Tool.Props) PropPanel();
            else if (tool == Tool.Houses) HousePanel();
            else if (tool == Tool.Draw)
            {
                GUILayout.Label("Tipo del camino nuevo:", small);
                KindButtons(newKind, kd => { newKind = kd; if (drawing != null) { drawing.kind = kd; drawing.width = ThebesMapFile.DefaultWidth(kd); } });
                GUILayout.Label("Click: agregar punto. Enter o click derecho: terminar. Esc: cancelar. Cerca de otro punto se engancha.", small);
            }
            else if (sel >= 0 && sel < map.roads.Count)
            {
                var r = map.roads[sel];
                GUILayout.Label($"Camino: {r.id}  ({r.pts.Count} puntos)", label);
                KindButtons(r.kind, kd => SetKind(sel, kd));
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Ancho: {r.width:0.0} m", label, GUILayout.Width(130f));
                if (GUILayout.Button("-", button, GUILayout.Width(40f))) SetWidth(sel, r.width - 0.5f);
                if (GUILayout.Button("+", button, GUILayout.Width(40f))) SetWidth(sel, r.width + 0.5f);
                GUILayout.EndHorizontal();
                if (GUILayout.Button(selPt >= 0 ? "BORRAR PUNTO (Supr)" : "BORRAR CAMINO (Supr)", button)) { if (selPt >= 0) DeletePoint(sel, selPt); else DeleteRoad(sel); }
                GUILayout.Label("Arrastrar un punto: moverlo. Shift+click en el camino: punto nuevo. Click derecho en un punto: borrarlo.", small);
            }
            else GUILayout.Label("Click en un camino para elegirlo.", small);
            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            GUI.enabled = undo.Count > 0; if (GUILayout.Button("DESHACER", button)) Undo();
            GUI.enabled = redo.Count > 0; if (GUILayout.Button("REHACER", button)) Redo();
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (GUILayout.Button("GUARDAR (Ctrl+S)" + (dirty ? " *" : ""), button)) Save();
            if (GUILayout.Button("APLICAR (guardar y rearmar Tebas)", button, GUILayout.Height(34f))) Apply();
            if (GUILayout.Button("IR AQUI Y JUGAR", button)) GoHere();
            if (GUILayout.Button("CERRAR (F2)", button)) Close();
            GUILayout.Space(10f);
            GUI.enabled = ThebesMapFile.OwnFile;
            if (GUILayout.Button(forgetClicks > 0 ? "¿SEGURO? CLICK OTRA VEZ" : "VOLVER AL MAPA DEL JUEGO", button))
            {
                if (forgetClicks > 0) Forget(); else { forgetClicks = 1; forgetT = 3f; }
            }
            GUI.enabled = true;
            GUILayout.FlexibleSpace();
            GUILayout.Label("Mover: WASD / flechas, arrastrar con click derecho o rueda. Zoom: rueda. Ctrl+Z / Ctrl+Y: deshacer / rehacer.", small);
            if (noteT > 0f) GUILayout.Label(note, label);
            GUILayout.EndArea();
            // the colours
            float y = Screen.height - 34f, x = panel.xMax + 14f;
            for (int i = 0; i < ThebesMapFile.Kinds.Length; i++)
            {
                Dot(new Vector2(x + 8f, y + 10f), 14f, KindColor(ThebesMapFile.Kinds[i]));
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 20f, y, 120f, 24f), ThebesMapFile.KindNames[i], small);
                x += 130f;
            }
        }

        void KindButtons(string current, System.Action<string> pick) => KindButtons(ThebesMapFile.Kinds, ThebesMapFile.KindNames, current, pick, KindColor);

        void KindButtons(string[] kinds, string[] names, string current, System.Action<string> pick, System.Func<string, Color> color)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < kinds.Length; i++)
            {
                var c = GUI.backgroundColor;
                if (kinds[i] == current) GUI.backgroundColor = color(current);
                if (GUILayout.Button(names[i], kinds.Length > 3 && names[i].Length > 7 ? smallButton : button)) pick(kinds[i]);
                GUI.backgroundColor = c;
            }
            GUILayout.EndHorizontal();
        }

        static Color HouseColor(string kind, float a = 1f)
        {
            Color c = kind == "chica" ? new Color(0.6f, 1f, 0.55f) : kind == "noble" ? new Color(1f, 0.55f, 0.85f) : kind == "entrable" ? new Color(1f, 0.95f, 0.3f) : new Color(1f, 0.6f, 0.35f);
            c.a = a; return c;
        }

        /// <summary>A world point on the screen, GUI way up.</summary>
        Vector2 GuiW(Vector3 w) { Vector3 s = cam.WorldToScreenPoint(new Vector3(w.x, 50f, w.z)); return new Vector2(s.x, Screen.height - s.y); }

        void DrawHouse(ThebesMapFile.House h, Color c, float px)
        {
            var q = HQ(h); Vector3 o = ThebesGen.Flat(h.x, h.y);
            Vector2 C(float x, float z) => GuiW(o + q * new Vector3(x, 0f, z));
            float hw = h.w * 0.5f, hd = h.d * 0.5f;
            Vector2 a = C(-hw, -hd), b = C(hw, -hd), cc = C(hw, hd), d = C(-hw, hd);
            Line(a, b, px, c); Line(b, cc, px, c); Line(cc, d, px, c); Line(d, a, px, c);
            // the door's side: a tick out from the front
            Line(C(0f, hd), C(0f, hd + 2.2f), px + 1f, c);
        }

        void HousePanel()
        {
            if (!map.fixedHouses)
            {
                GUILayout.Label("Ahora las casas las arma la ciudad sola, a lo largo de las calles.", small);
                GUILayout.Label("Para moverlas, girarlas, borrarlas o agregar nuevas hay que FIJARLAS: quedan guardadas en el mapa una por una (desde ahi, cambiar calles ya no mueve las casas).", small);
                if (dirty && undo.Count > 0) GUILayout.Label("Ojo: tenes cambios sin aplicar; las casas que se fijan son las de la ciudad que se ve.", small);
                if (GUILayout.Button($"FIJAR LAS CASAS ({ThebesCity.Placed.Count})", button, GUILayout.Height(34f))) FixHouses();
                return;
            }
            GUILayout.Label($"Casas fijadas: {map.houses.Count}", label);
            GUILayout.Label(hplace ? "Tipo de la casa nueva:" : hsel >= 0 ? "Tipo de la casa elegida:" : "Tipo para agregar:", small);
            KindButtons(ThebesMapFile.HouseKinds, ThebesMapFile.HouseKindNames, hsel >= 0 && !hplace ? map.houses[hsel].kind : hKind,
                kd => { hKind = kd; if (hsel >= 0 && !hplace) SetHouseKind(hsel, kd); }, kd => HouseColor(kd));
            if (GUILayout.Toggle(hplace, hplace ? "AGREGANDO: CLICK EN EL MAPA" : "AGREGAR CASAS", button)) { if (!hplace) { hplace = true; hsel = -1; } } else hplace = false;
            if (hplace) GUILayout.Label("Click: una casa. Q / E: girar (Shift: 90). Click derecho o Esc: dejar de agregar.", small);
            else if (hsel >= 0)
            {
                var h = map.houses[hsel];
                GUILayout.Label($"X {h.x:0.0}  Y {h.y:0.0}  giro {h.yaw:0}°", small);
                if (h.kind != "entrable")
                {
                    void Row(string name, float v, float dw, float dd, float dh)
                    {
                        GUILayout.BeginHorizontal();
                        GUILayout.Label($"{name}: {v:0.0} m", label, GUILayout.Width(130f));
                        if (GUILayout.Button("-", button, GUILayout.Width(40f))) SizeHouse(hsel, -dw, -dd, -dh);
                        if (GUILayout.Button("+", button, GUILayout.Width(40f))) SizeHouse(hsel, dw, dd, dh);
                        GUILayout.EndHorizontal();
                    }
                    Row("Ancho", h.w, 0.5f, 0f, 0f); Row("Fondo", h.d, 0f, 0.5f, 0f); Row("Alto", h.h, 0f, 0f, 0.4f);
                }
                else GUILayout.Label("(las entrables tienen su tamaño: adentro hay cuartos)", small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("GIRAR -15", button)) TurnHouse(hsel, -15f);
                if (GUILayout.Button("GIRAR +15", button)) TurnHouse(hsel, 15f);
                if (GUILayout.Button("90", button, GUILayout.Width(44f))) TurnHouse(hsel, 90f);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("COPIAR (Ctrl+D)", button)) CopyHouse(hsel);
                if (GUILayout.Button("BORRAR (Supr)", button)) DeleteHouse(hsel);
                GUILayout.EndHorizontal();
                GUILayout.Label("Arrastrar: mover. Q / E: girar 15 (Shift: 90). R: 90. La raya marca la puerta.", small);
            }
            else GUILayout.Label("Click en una casa para elegirla.", small);
            GUILayout.Space(6f);
            if (unfixClicks > 0 && forgetT <= 0f) unfixClicks = 0;
            if (GUILayout.Button(unfixClicks > 0 ? "¿SEGURO? SE PIERDEN LAS CASAS A MANO" : "VOLVER A CASAS AUTOMATICAS", button))
            {
                if (unfixClicks > 0) { UnfixHouses(); unfixClicks = 0; } else { unfixClicks = 1; forgetT = 3f; }
            }
        }

        /// <summary>Tests: the editor's camera.</summary>
        public Camera Cam => cam;
    }
}
