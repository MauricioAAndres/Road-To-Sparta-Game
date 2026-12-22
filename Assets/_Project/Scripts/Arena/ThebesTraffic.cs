using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Thebes's streets once the group is in the tavern (the mission done): horses to ride (four by the tavern's door,
    /// one at each place of note, one inside each gate), carts that come in by a gate of the wall, go round the city
    /// (the market, the agora, the tavern, the armourer, the carpenter, the jail, the barracks, the Cadmea, a while at
    /// each) and out by another gate and back the same way, and more of the city's people walking where they please.
    /// Whoever is before a cart's horses steps out of its way till it has passed.
    /// The ways are found on a plan of where there is room (a grid of the city: the houses, the walls and the stalls
    /// stand in it), the streets preferred. Where a cart is comes from the chapter's clock (less what it stood still),
    /// so every game online sees it nearly in the same place.
    /// </summary>
    public class ThebesTraffic : MonoBehaviour
    {
        public static ThebesTraffic Instance { get; private set; }

        // ------------------------------------------------------------------ the plan of where there is room
        const float CellM = 2.5f, X0 = 220f, Y0 = 470f, X1 = 1290f, Y1 = 1270f;
        static readonly int NX = Mathf.CeilToInt((X1 - X0) / CellM), NY = Mathf.CeilToInt((Y1 - Y0) / CellM);
        bool[] open;
        float[] cost;
        public bool Ready { get; private set; }
        public int OpenCells { get; private set; }

        Fighter player;
        ThebesDirector D;
        ThebesWatch W;

        public static ThebesTraffic Attach(GameObject host, Fighter p, ThebesDirector d, ThebesWatch w)
        {
            var t = host.AddComponent<ThebesTraffic>();
            t.player = p; t.D = d; t.W = w;
            Instance = t;
            return t;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (bayRoot != null) Destroy(bayRoot.gameObject);
            foreach (var c in Carts) { if (c.Driver != null) Destroy(c.Driver.gameObject); foreach (var r in c.Riders) if (r.f != null) Destroy(r.f.gameObject); if (c.Root != null) Destroy(c.Root.gameObject); }
            foreach (var w in Walkers) if (w.F != null) Destroy(w.F.gameObject);
            if (horseRoot != null) Destroy(horseRoot.gameObject);
        }

        static int Idx(int i, int j) => j * NX + i;
        static Vector2Int CellOf(float X, float Y) => new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((X - X0) / CellM), 0, NX - 1), Mathf.Clamp(Mathf.FloorToInt((Y - Y0) / CellM), 0, NY - 1));
        static Vector2 PlanOf(int i, int j) => new Vector2(X0 + (i + 0.5f) * CellM, Y0 + (j + 0.5f) * CellM);
        static Vector3 WorldOf(int i, int j) { var p = PlanOf(i, j); return ThebesGen.At(p.x, p.y, 0f); }
        public bool Open(Vector3 w) { if (!Ready) return false; var c = CellOf(ThebesGen.PX(w.x), ThebesGen.PY(w.z)); return open[Idx(c.x, c.y)]; }

        /// <summary>Built a slice a frame: a box the size of a cart's width at each cell, up off the ground.</summary>
        IEnumerator BuildPlan()
        {
            float t0 = Time.realtimeSinceStartup;
            open = new bool[NX * NY]; cost = new float[NX * NY];
            int mask = Ragdoll.GroundMask;
            var half = new Vector3(1.15f, 0.85f, 1.15f);
            // the roads and the waters drawn on the plan first (cheaper than asking each cell how far they are)
            var roads = new byte[NX * NY]; var wet = new bool[NX * NY];
            void Stroke(Vector2[] pts, float half, System.Action<int> mark)
            {
                for (int s = 0; s + 1 < pts.Length; s++)
                {
                    Vector2 a = pts[s], b = pts[s + 1];
                    float len = (b - a).magnitude;
                    for (float t = 0f; t <= len; t += CellM * 0.5f)
                    {
                        Vector2 p = Vector2.Lerp(a, b, len > 0f ? t / len : 0f);
                        for (float dx = -half; dx <= half; dx += CellM * 0.5f)
                            for (float dy = -half; dy <= half; dy += CellM * 0.5f)
                            {
                                if (dx * dx + dy * dy > half * half) continue;
                                float X = p.x + dx, Y = p.y + dy;
                                if (X < X0 || Y < Y0 || X >= X1 || Y >= Y1) continue;
                                var cl = CellOf(X, Y); mark(Idx(cl.x, cl.y));
                            }
                    }
                }
            }
            foreach (var r in ThebesGen.Roads) { byte v = r.Paved && r.Rank < 2 ? (byte)2 : (byte)1; Stroke(r.Pts, r.Width * 0.5f + 1.2f, k => { if (roads[k] < v) roads[k] = v; }); }
            foreach (var r in ThebesGen.Rivers) Stroke(r.Pts, r.Width * 0.5f + 3f, k => wet[k] = true);
            yield return null;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int j = 0; j < NY; j++)
            {
                for (int i = 0; i < NX; i++)
                {
                    Vector2 P = PlanOf(i, j);
                    int k = Idx(i, j);
                    if (wet[k]) continue;
                    byte rk = roads[k];
                    // outside the wall: only on the roads (and the band by the wall, for the gates)
                    if (rk == 0 && ThebesGen.CityDepth(P.x, P.y) < -4f) continue;
                    float h = ThebesGen.HeightAt(ThebesGen.WX(P.x), ThebesGen.WZ(P.y));
                    Vector3 c = new Vector3(ThebesGen.WX(P.x), h + 0.6f + half.y, ThebesGen.WZ(P.y));
                    if (Physics.CheckBox(c, half, Quaternion.identity, mask, QueryTriggerInteraction.Ignore)) continue;
                    open[k] = true; OpenCells++;
                    cost[k] = rk == 2 ? 0.55f : rk == 1 ? 0.7f : 1f;
                }
                if (clock.Elapsed.TotalMilliseconds > 6.0) { yield return null; clock.Restart(); } // a slice a frame: no stutter
            }
            // the braziers and fires (their thin legs slip between the checks): a ring shut round each
            var fire = new bool[NX * NY];
            foreach (var L in ThebesCity.Lights)
            {
                Vector2 F = new Vector2(ThebesGen.PX(L.x), ThebesGen.PY(L.z));
                for (float a = -1.8f; a <= 1.8f; a += CellM * 0.5f)
                    for (float b = -1.8f; b <= 1.8f; b += CellM * 0.5f)
                    {
                        if (a * a + b * b > 1.8f * 1.8f) continue;
                        var cl = CellOf(F.x + a, F.y + b);
                        if (cl.x < 0 || cl.y < 0 || cl.x >= NX || cl.y >= NY) continue;
                        int k = Idx(cl.x, cl.y);
                        fire[k] = true; if (open[k]) { open[k] = false; OpenCells--; }
                    }
            }
            // the torches on poles along the streets: the cells round each shut
            foreach (var L in ThebesCity.RoadPosts)
            {
                Vector2 F = new Vector2(ThebesGen.PX(L.x), ThebesGen.PY(L.z));
                for (float a = -0.7f; a <= 0.7f; a += CellM * 0.5f)
                    for (float b = -0.7f; b <= 0.7f; b += CellM * 0.5f)
                    {
                        var cl = CellOf(F.x + a, F.y + b);
                        if (cl.x < 0 || cl.y < 0 || cl.x >= NX || cl.y >= NY) continue;
                        int k = Idx(cl.x, cl.y);
                        if (open[k]) { open[k] = false; OpenCells--; }
                    }
            }
            // through the gates (their leaves are shut while this is made; by day they stand open)
            foreach (var gt in ThebesGen.Gates)
            {
                if (gt.Postern) continue;
                Vector2 inward = (new Vector2(745f, 860f) - gt.At).normalized, along = new Vector2(-inward.y, inward.x);
                for (float a = -7f; a <= 7f; a += CellM * 0.5f)
                    for (float b = -1.4f; b <= 1.4f; b += CellM * 0.5f)
                    {
                        Vector2 P = gt.At + inward * a + along * b;
                        var cl = CellOf(P.x, P.y); int k = Idx(cl.x, cl.y);
                        if (!open[k] && !fire[k]) { open[k] = true; cost[k] = 0.7f; OpenCells++; }
                    }
            }
            // keep off the walls of houses: a cell beside a shut one costs more (the middle of the street)
            var add = new float[NX * NY];
            for (int j = 1; j < NY - 1; j++)
                for (int i = 1; i < NX - 1; i++)
                {
                    int k = Idx(i, j); if (!open[k]) continue;
                    int shut = 0;
                    for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) if (!open[Idx(i + di, j + dj)]) shut++;
                    add[k] = shut * 0.6f;
                }
            for (int k = 0; k < add.Length; k++) cost[k] += add[k];
            Ready = true;
            Debug.Log($"[TEB] the streets' plan: {NX}x{NY} cells, {OpenCells} with room, in {Time.realtimeSinceStartup - t0:0.00} s");
        }


        /// <summary>A spot with room all round it (two cells, 5 m): somewhere one stops in the open.</summary>
        bool Roomy(Vector2 q)
        {
            var c = CellOf(q.x, q.y);
            for (int dj = -2; dj <= 2; dj++)
                for (int di = -2; di <= 2; di++)
                {
                    int i = c.x + di, j = c.y + dj;
                    if (i < 0 || j < 0 || i >= NX || j >= NY || !open[Idx(i, j)]) return false;
                }
            return true;
        }
        /// <summary>The cell with room nearest to a point of the plan (null: none within <paramref name="within"/> m).</summary>
        Vector2Int? NearestOpen(Vector2 P, float within = 30f, System.Func<Vector2, bool> ok = null)
        {
            var c0 = CellOf(P.x, P.y);
            int r = Mathf.CeilToInt(within / CellM);
            Vector2Int? best = null; float bd = float.MaxValue;
            for (int dj = -r; dj <= r; dj++)
                for (int di = -r; di <= r; di++)
                {
                    int i = c0.x + di, j = c0.y + dj;
                    if (i < 0 || j < 0 || i >= NX || j >= NY || !open[Idx(i, j)]) continue;
                    Vector2 q = PlanOf(i, j);
                    if (ok != null && !ok(q)) continue;
                    float d = (q - P).sqrMagnitude;
                    if (d < bd) { bd = d; best = new Vector2Int(i, j); }
                }
            return best;
        }

        // A* over the plan
        float[] g; int[] came; int[] stamp; int stampNow;
        readonly List<(float f, int k)> heap = new List<(float, int)>();
        static readonly int[] DI = { 1, -1, 0, 0, 1, 1, -1, -1 }, DJ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly float[] DL = { 1f, 1f, 1f, 1f, 1.4142f, 1.4142f, 1.4142f, 1.4142f };
        public int Searches { get; private set; }

        void Push(float f, int k)
        {
            heap.Add((f, k));
            int i = heap.Count - 1;
            while (i > 0) { int p = (i - 1) / 2; if (heap[p].f <= heap[i].f) break; (heap[p], heap[i]) = (heap[i], heap[p]); i = p; }
        }
        (float f, int k) Pop()
        {
            var top = heap[0];
            int last = heap.Count - 1;
            heap[0] = heap[last]; heap.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < heap.Count && heap[l].f < heap[m].f) m = l;
                if (r < heap.Count && heap[r].f < heap[m].f) m = r;
                if (m == i) break;
                (heap[m], heap[i]) = (heap[i], heap[m]); i = m;
            }
            return top;
        }

        /// <summary>The way from one cell to another (plan points, smoothed), or null.</summary>
        List<Vector2> Search(Vector2Int a, Vector2Int b, int maxSteps = 400000)
        {
            int n = NX * NY;
            if (g == null) { g = new float[n]; came = new int[n]; stamp = new int[n]; }
            stampNow++; Searches++;
            heap.Clear();
            int ka = Idx(a.x, a.y), kb = Idx(b.x, b.y);
            g[ka] = 0f; came[ka] = -1; stamp[ka] = stampNow;
            Push(H(a, b), ka);
            int steps = 0;
            bool found = false;
            while (heap.Count > 0 && steps++ < maxSteps)
            {
                var (f, k) = Pop();
                if (k == kb) { found = true; break; }
                int i = k % NX, j = k / NX;
                float gk = g[k];
                if (f - H(new Vector2Int(i, j), b) > gk + 1e-3f) continue; // a stale entry
                for (int d = 0; d < 8; d++)
                {
                    int ni = i + DI[d], nj = j + DJ[d];
                    if (ni < 0 || nj < 0 || ni >= NX || nj >= NY) continue;
                    int nk = Idx(ni, nj);
                    if (!open[nk]) continue;
                    if (d >= 4 && (!open[Idx(i + DI[d], j)] || !open[Idx(i, j + DJ[d])])) continue; // no cutting a corner
                    float ng = gk + DL[d] * cost[nk];
                    if (stamp[nk] == stampNow && g[nk] <= ng) continue;
                    stamp[nk] = stampNow; g[nk] = ng; came[nk] = k;
                    Push(ng + H(new Vector2Int(ni, nj), b), nk);
                }
            }
            if (!found) return null;
            var cells = new List<int>();
            for (int k = kb; k != -1; k = came[k]) cells.Add(k);
            cells.Reverse();
            // pulled tight: from each kept point straight on to the furthest one in plain sight
            var pts = new List<Vector2>();
            int at = 0;
            pts.Add(PlanOf(cells[0] % NX, cells[0] / NX));
            while (at < cells.Count - 1)
            {
                int far = at + 1;
                for (int t = cells.Count - 1; t > at + 1; t--)
                    if (Clear(cells[at], cells[t])) { far = t; break; }
                pts.Add(PlanOf(cells[far] % NX, cells[far] / NX));
                at = far;
            }
            return pts;
        }

        static float H(Vector2Int a, Vector2Int b) { int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y); return 0.9f * (Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy)); }

        bool Clear(int ka, int kb)
        {
            Vector2 a = PlanOf(ka % NX, ka / NX), b = PlanOf(kb % NX, kb / NX);
            float len = (b - a).magnitude;
            if (len > 90f) return false;
            int steps = Mathf.CeilToInt(len / (CellM * 0.4f));
            for (int s = 1; s < steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
                var c = CellOf(p.x, p.y);
                int k = Idx(c.x, c.y);
                if (!open[k] || cost[k] > 1.4f) return false; // and not hugging a wall
            }
            return true;
        }

        // ------------------------------------------------------------------ the carts
        public class Cart
        {
            public string Name;
            public Transform Root;
            public readonly List<Vector3> Path = new List<Vector3>();
            public readonly List<float> At = new List<float>();
            public float Length;
            /// <summary>Its timetable, there and back: (from, to) seconds, (from, to) metres along.</summary>
            public readonly List<(float t0, float t1, float s0, float s1)> Legs = new List<(float, float, float, float)>();
            public float Cycle, Offset, Delay, Yaw, Speed;
            public Vector3 Last;
            public bool Placed, Blocked;
            public float BlockedFor, GoRound;
            public int Stops;
            public readonly List<string> StopNames = new List<string>();
            public readonly List<float> Knots = new List<float>();
            public readonly List<AnimalLife> Horses = new List<AnimalLife>();
            public readonly List<Transform> Wheels = new List<Transform>();
            public Fighter Driver;
            public readonly List<(Fighter f, float side)> Riders = new List<(Fighter, float)>();
            public string Load = "";
            public float HoofPhase;
            /// <summary>How far to the right of its way's middle it goes now (it keeps to its side of the street).</summary>
            public float Lane;
            public Vector3 LaneVec;
            /// <summary>Where it unloads at the end of its way (plan): the bay's middle, the way in (the cart faces it arriving).</summary>
            public Vector2 Bay, BayAxis;
            public bool HasBay;
            public string BayName = "";
            public string Where = "";
        }
        public readonly List<Cart> Carts = new List<Cart>();

        /// <summary>The stops, in order (after the gate it comes in by), each a mark or a place on the plan.</summary>
        static readonly (string id, string name)[] Round =
        {
            ("market", "EL MERCADO"), ("agora", "EL AGORA"), ("tavern_door", "LA TABERNA"), ("armorer", "EL ARMERO"),
            ("carpenter", "EL CARPINTERO"), ("jail", "LA CARCEL"), ("barracks", "EL CUARTEL"), ("cadmea_gate", "LA CADMEA"),
        };
        /// <summary>Each cart and its own way, there and back: where it loads outside the walls (along the roads and the
        /// tracks, on the plan), the gate it comes in by, the stops it serves; what it carries, its horses, where it is at the start.</summary>
        static readonly (string id, string load, string from, Vector2[] far, string gate, string[] stops, int horses, Color coat, float offset)[] Defs =
        {
            ("piedra", "stone", "LA CANTERA", new[] { new Vector2(583f, 1433f), new Vector2(605f, 1420f), new Vector2(650f, 1385f), new Vector2(697f, 1345f), new Vector2(700f, 1300f), new Vector2(722f, 1240f) },
                "electra", new[] { "site1", "agora", "site0" }, 2, new Color(0.45f, 0.34f, 0.27f), 0.05f),
            ("troncos", "logs", "LOS LEÑADORES", new[] { new Vector2(62f, 1051f), new Vector2(150f, 1030f), new Vector2(232f, 985f), new Vector2(262f, 925f), new Vector2(262f, 861f), new Vector2(300f, 860f) },
                "neita", new[] { "site1", "tavern_door", "carpenter" }, 2, new Color(0.55f, 0.42f, 0.33f), 0.35f),
            ("gente", "people", "EL ARRABAL", new[] { new Vector2(716f, 440f), new Vector2(734f, 500f) },
                "proitide", new[] { "market", "tavern_door", "inn_parra_door", "agora" }, 1, new Color(0.66f, 0.56f, 0.45f), 0.6f),
            ("vino", "wine", "LA GRANJA DEL ISMENO", new[] { new Vector2(1322f, 782f), new Vector2(1300f, 840f), new Vector2(1290f, 900f), new Vector2(1250f, 852f), new Vector2(1190f, 843f) },
                "homoloide", new[] { "inn_tuerto_door", "market", "inn_parra_door", "tavern_door" }, 1, new Color(0.38f, 0.3f, 0.26f), 0.2f),
            ("heno", "hay", "LA GRANJA DEL CAMINO DEL SUR", new[] { new Vector2(776f, 1314f), new Vector2(740f, 1308f), new Vector2(704f, 1296f), new Vector2(722f, 1240f) },
                "electra", new[] { "cadmea_gate", "jail", "barracks" }, 2, new Color(0.62f, 0.5f, 0.38f), 0.75f),
            ("mercancias", "goods", "", new Vector2[0],
                "proitide", new[] { "armorer", "carpenter", "jail", "barracks", "market" }, 1, new Color(0.5f, 0.4f, 0.3f), 0.9f),
        };
        static readonly Dictionary<string, string> StopName = new Dictionary<string, string>
        {
            { "site0", "LA OBRA DEL TEMPLO" }, { "site1", "LA OBRA DE LA CASA" }, { "inn_parra_door", "LA TABERNA DE LA PARRA" }, { "inn_tuerto_door", "LA TABERNA DEL TUERTO" },
        };
        static readonly Dictionary<string, string> BayNames = new Dictionary<string, string>
        {
            { "site0", "EL DESCARGADERO DE LA OBRA DEL TEMPLO" }, { "carpenter", "EL DESCARGADERO DEL CARPINTERO" }, { "agora", "LA PARADA DEL AGORA" },
            { "tavern_door", "EL DESCARGADERO DE LA TABERNA" }, { "barracks", "EL DESCARGADERO DEL CUARTEL" }, { "market", "EL DESCARGADERO DEL MERCADO" },
        };
        static string NameOfStop(string id) { foreach (var r in Round) if (r.id == id) return r.name; return StopName.TryGetValue(id, out var n) ? n : id.ToUpperInvariant(); }
        public const float Pace = 2.2f, Dwell = 12f, EndDwell = 25f;
        /// <summary>How long a cart stands in the bay at the end of its way, unloading (seconds of play), before it goes
        /// back out of Thebes.</summary>
        public const float BayDwell = 200f;
        /// <summary>Each cart keeps to the right of the way it goes (going and coming back on its two sides of the street),
        /// as far as there is room: so two that meet pass each other.</summary>
        public const float LaneOff = 1.35f;
        const float ShowRange = 260f;

        /// <summary>A gate's outside and inside: points on the plan, along its road.</summary>
        static void GateEnds(string id, out Vector2 outside, out Vector2 inside)
        {
            var g = ThebesGen.GateOf(id);
            Vector2 c = g.At, mid = new Vector2(745f, 860f);
            Vector2 inward = (mid - c).normalized;
            // a little way out on its road (short of the rivers that run round the city), a little way in
            outside = c - inward * 24f; inside = c + inward * 12f;
        }

        Vector2 StopPoint(string id)
        {
            if (id == "market") { var l = ThebesGen.LotOf("market"); return l.C + new Vector2(-l.Half.x - 4f, 0f); }
            if (ThebesCity.Marks.TryGetValue(id, out var m)) return new Vector2(ThebesGen.PX(m.x), ThebesGen.PY(m.z));
            var lot = ThebesGen.LotOf(id);
            return lot != null ? lot.C : new Vector2(745f, 860f);
        }

        IEnumerator BuildCarts()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); float worst = 0f;
            // first every cart's bay, shut on the plan so that no other cart's way runs through one
            var bayOf = new (bool got, Vector2 bay, Vector2 axis)[Defs.Length];
            for (int n = 0; n < Defs.Length; n++)
            {
                var d = Defs[n];
                if (d.stops.Length == 0 || !FindBay(StopPoint(d.stops[d.stops.Length - 1]), out var b, out var a)) continue;
                bayOf[n] = (true, b, a); Bays.Add(b);
                Vector2 sd = new Vector2(-a.y, a.x);
                for (float u = -BayHalfL - 0.5f; u <= BayHalfL + 0.5f; u += CellM * 0.5f)
                    for (float v = -BayHalfW - 0.3f; v <= BayHalfW + 0.3f; v += CellM * 0.5f)
                    {
                        var r = b + a * u + sd * v; if (r.x < X0 || r.y < Y0 || r.x >= X1 || r.y >= Y1) continue;
                        var cl = CellOf(r.x, r.y); int kk = Idx(cl.x, cl.y); if (open[kk]) { open[kk] = false; OpenCells--; }
                    }
            }
            for (int n = 0; n < Defs.Length; n++)
            {
                var d = Defs[n];
                GateEnds(d.gate, out var o0, out var i0);
                var gname = ThebesGen.GateOf(d.gate).Name;
                var stops = new List<(Vector2 p, string name, float dwell)> { (o0, d.far.Length > 0 ? "FUERA DE " + gname : "FUERA DE " + gname, d.far.Length > 0 ? 0f : EndDwell), (i0, gname, 0f) };
                var c = new Cart { Name = "carro_" + d.id, Offset = d.offset, Load = d.load };
                for (int k = 0; k < d.stops.Length; k++)
                {
                    var sp = StopPoint(d.stops[k]);
                    bool last = k == d.stops.Length - 1;
                    // the last: a bay off the street by it, where it stands a few minutes unloading (the way in, then in)
                    if (last && bayOf[n].got)
                    {
                        var bay = bayOf[n].bay; var axis = bayOf[n].axis;
                        c.HasBay = true; c.Bay = bay; c.BayAxis = axis; c.BayName = BayNames.TryGetValue(d.stops[k], out var bn) ? bn : "EL DESCARGADERO";
                        stops.Add((bay - axis * BayIn, NameOfStop(d.stops[k]), 0f));
                    }
                    else stops.Add((sp, NameOfStop(d.stops[k]), last ? EndDwell : Dwell));
                }
                var knots = new List<(float s, float dwell, string name)>();
                bool ok = true;
                Vector2Int? prev = null;
                // first the way out there (where it loads), along the roads and the tracks
                if (d.far.Length > 0)
                {
                    AddPoint(c, d.far[0]);
                    knots.Add((0f, EndDwell * 2f, d.from)); c.StopNames.Add(d.from); c.Knots.Add(0f);
                    for (int k = 1; k < d.far.Length; k++) AddPoint(c, d.far[k]);
                }
                for (int k = 0; k < stops.Count; k++)
                {
                    var cell = NearestOpen(stops[k].p, 30f);
                    if (cell == null) { Debug.Log($"[TEB] cart {c.Name}: no room by {stops[k].name}"); ok = false; break; }
                    if (prev != null)
                    {
                        double t0 = sw.Elapsed.TotalMilliseconds;
                        var way = Search(prev.Value, cell.Value);
                        worst = Mathf.Max(worst, (float)(sw.Elapsed.TotalMilliseconds - t0));
                        yield return null;
                        if (way == null) { Debug.Log($"[TEB] cart {c.Name}: no way to {stops[k].name}"); ok = false; break; }
                        for (int q = 1; q < way.Count; q++) AddPoint(c, way[q]);
                    }
                    else AddPoint(c, k == 0 ? stops[0].p : PlanOf(cell.Value.x, cell.Value.y));
                    knots.Add((c.Length, stops[k].dwell, stops[k].name));
                    c.StopNames.Add(stops[k].name);
                    c.Knots.Add(c.Length);
                    prev = cell;
                }
                if (!ok || c.Length < 50f) continue;
                if (c.HasBay)
                {
                    // straight in from the way in (the plan's last cell may lie a little aside), and the stand there
                    AddPoint(c, c.Bay - c.BayAxis * BayIn);
                    AddPoint(c, c.Bay);
                    knots.Add((c.Length, BayDwell, c.BayName)); c.StopNames.Add(c.BayName); c.Knots.Add(c.Length);
                    DressBay(c, n);
                }
                Timetable(c, knots);
                c.Root = Chapter1Carts.Rig("Cart_" + c.Name, d.horses, d.coat, c.Horses, c.Wheels);
                LoadCart(c, n);
                foreach (var col in c.Root.GetComponentsInChildren<Collider>()) Destroy(col);
                Chapter1Carts.Solid(c.Root, d.horses);
                c.Driver = MakeDriver(c, n);
                Carts.Add(c);
                c.Root.gameObject.SetActive(false);
                Debug.Log($"[TEB] cart {c.Name}: {c.Length:0} m by {string.Join(" > ", c.StopNames)}; a round there and back {c.Cycle / 60f:0} min of play");
            }
            Debug.Log($"[TEB] the carts' ways found in {sw.Elapsed.TotalMilliseconds:0} ms, the longest search {worst:0} ms");
            cartsBuilt = true;
        }
        bool cartsBuilt;

        // ------------------------------------------------------------------ the bays where the carts unload
        public readonly List<Vector2> Bays = new List<Vector2>();
        const float BayIn = 9f, BayHalfW = 2.6f, BayHalfL = 5.2f;
        Transform bayRoot;

        /// <summary>A bay for a cart near a stop: a box off the street (its middle off the paving, the street's traffic
        /// not stopped by it), all of it with room on the plan and nothing built in it, nearly flat, a way in before it
        /// along its length; not another cart's. The nearest, the way in toward the stop preferred.</summary>
        bool FindBay(Vector2 P, out Vector2 bay, out Vector2 axis)
        {
            bay = P; axis = Vector2.up;
            float best = float.MaxValue; bool got = false;
            var dirs = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            for (float dy = -32f; dy <= 32f; dy += CellM)
                for (float dx = -32f; dx <= 32f; dx += CellM)
                {
                    Vector2 q = P + new Vector2(dx, dy);
                    float dist = new Vector2(dx, dy).magnitude;
                    if (dist > 32f || dist + 0f >= best) continue;
                    if (ThebesGen.CityDepth(q.x, q.y) < 6f || ThebesGen.RoadDist(q.x, q.y, out _) < 0.8f) continue;
                    bool near = false; foreach (var b in Bays) if ((b - q).magnitude < 12f) near = true;
                    if (near) continue;
                    foreach (var a in dirs)
                    {
                        Vector2 sd = new Vector2(-a.y, a.x);
                        bool room = true;
                        for (float u = -BayHalfL; u <= BayHalfL + 0.01f && room; u += CellM * 0.8f)
                            for (float v = -BayHalfW + 0.4f; v <= BayHalfW - 0.4f + 0.01f && room; v += CellM * 0.8f)
                            {
                                var r = q + a * u + sd * v; var cl = CellOf(r.x, r.y);
                                if (r.x < X0 || r.y < Y0 || r.x >= X1 || r.y >= Y1 || !open[Idx(cl.x, cl.y)]) room = false;
                            }
                        if (!room) continue;
                        // the way in: room along it
                        for (float u = 0f; u <= BayIn && room; u += CellM) { var r = q - a * (BayHalfL + u * 0.5f); var cl = CellOf(r.x, r.y); if (!open[Idx(cl.x, cl.y)]) room = false; }
                        if (!room) continue;
                        // nothing built in it (the plan's cells are coarse), the ground nearly flat
                        Vector3 w = ThebesGen.At(q.x, q.y, 0f);
                        var rot = Quaternion.LookRotation(new Vector3(a.x, 0f, -a.y));
                        if (Physics.CheckBox(w + Vector3.up * 1.2f, new Vector3(BayHalfW, 0.9f, BayHalfL), rot, Ragdoll.GroundMask & ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                        // and nothing on the way in, a cart's width
                        Vector3 win = ThebesGen.At(q.x - a.x * (BayHalfL + BayIn) * 0.5f, q.y - a.y * (BayHalfL + BayIn) * 0.5f, 0f);
                        if (Physics.CheckBox(win + Vector3.up * 1.2f, new Vector3(1.3f, 0.9f, (BayIn - BayHalfL) * 0.5f + 0.5f), rot, Ragdoll.GroundMask & ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                        float h0 = ThebesGen.HeightAt(ThebesGen.WX(q.x + a.x * BayHalfL), ThebesGen.WZ(q.y + a.y * BayHalfL)), h1 = ThebesGen.HeightAt(ThebesGen.WX(q.x - a.x * BayHalfL), ThebesGen.WZ(q.y - a.y * BayHalfL));
                        if (Mathf.Abs(h0 - h1) > 1.2f) continue;
                        float score = dist + 0.25f * ((q - a * BayIn) - P).magnitude;
                        if (score < best) { best = score; bay = q; axis = a; got = true; }
                    }
                }
            return got;
        }

        /// <summary>The bay itself: the ground beaten and strewn with straw, a rail to tie the horses to and their trough
        /// on one side, and what this cart brings piled on the other (blocks, logs, jars, hay, crates; for the people's
        /// cart a bench to wait on).</summary>
        void DressBay(Cart c, int n)
        {
            if (bayRoot == null) bayRoot = new GameObject("CartBays").transform;
            var root = new GameObject("Bay_" + c.Name).transform; root.SetParent(bayRoot, false);
            Vector3 mid = ThebesGen.At(c.Bay.x, c.Bay.y, 0f);
            Vector3 fw = new Vector3(c.BayAxis.x, 0f, -c.BayAxis.y), rt = new Vector3(fw.z, 0f, -fw.x);
            var rot = Quaternion.LookRotation(fw);
            root.SetPositionAndRotation(mid, rot);
            var M = Gladiator.PS2Style.PS2Materials.Get("bay_earth", Gladiator.PS2Style.PS2Textures.Sand, new Color(0.55f, 0.46f, 0.34f));
            var straw = Gladiator.PS2Style.PS2Materials.Get("cart_straw", Gladiator.PS2Style.PS2Textures.Cloth, new Color(0.78f, 0.68f, 0.42f));
            var wood = Gladiator.PS2Style.PS2Materials.Get("wagon_dark", Gladiator.PS2Style.PS2Textures.Wood, new Color(0.4f, 0.29f, 0.19f));
            var plank = Gladiator.PS2Style.PS2Materials.Get("wagon_plank", Gladiator.PS2Style.PS2Textures.Wood, new Color(0.62f, 0.47f, 0.32f));
            var lime = Gladiator.PS2Style.PS2Materials.Get("cart_stone", Gladiator.PS2Style.PS2Textures.Stone, new Color(0.84f, 0.8f, 0.7f));
            var water = Gladiator.PS2Style.PS2Materials.Get("bay_water", Gladiator.PS2Style.PS2Textures.White, new Color(0.3f, 0.42f, 0.48f));
            var rnd = new System.Random(8900 + n);
            float Rr(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            // each piece set on the ground where it stands (the bay is only nearly flat)
            Vector3 At(float x, float z, float up) { var p = mid + rt * x + fw * z; p.y = ThebesGen.HeightAt(p.x, p.z) + up; return root.InverseTransformPoint(p); }
            void B(string nm, Vector3 size, float x, float z, float up, Material m, float yaw = 0f, bool solid = true)
            {
                var go = Gladiator.PS2Style.PS2Spawn.Box(root, nm, size, At(x, z, up), m, Quaternion.Euler(0f, yaw, 0f));
                if (solid) Gladiator.PS2Style.PS2Spawn.BoxCollider(root, At(x, z, up), size, Quaternion.Euler(0f, yaw, 0f));
            }
            // the beaten ground, the straw dropped about
            for (float z = -BayHalfL + 1f; z <= BayHalfL - 1f; z += 2f) B("Ground", new Vector3(BayHalfW * 2f - 1.2f, 0.04f, 2.05f), 0f, z, 0.03f, M, 0f, false);
            for (int i = 0; i < 7; i++) B("Straw", new Vector3(Rr(0.4f, 0.9f), 0.03f, Rr(0.3f, 0.7f)), Rr(-1.4f, 1.4f), Rr(-4f, 4f), 0.06f, straw, Rr(0f, 180f), false);
            // the rail and the trough at the horses' end, on its left
            float sx = -(BayHalfW - 0.35f);
            foreach (float z in new[] { 1.6f, 4.4f }) B("Post", new Vector3(0.14f, 1.2f, 0.14f), sx, z, 0.6f, wood);
            B("Rail", new Vector3(0.08f, 0.08f, 3f), sx, 3f, 1.05f, wood, 0f, false);
            B("Trough", new Vector3(0.6f, 0.45f, 1.6f), sx + 0.1f, 3f, 0.23f, plank);
            B("Water", new Vector3(0.48f, 0.02f, 1.48f), sx + 0.1f, 3f, 0.44f, water, 0f, false);
            // what it brings, on its right toward the tail
            float px = BayHalfW - 0.6f;
            switch (c.Load)
            {
                case "stone":
                    for (int l = 0; l < 2; l++) for (int i = 0; i < 3 - l; i++) B("Block", new Vector3(0.75f, 0.5f, 1f), px - 0.1f, -3.6f + i * 1.05f + l * 0.5f, 0.25f + l * 0.5f, lime, Rr(-4f, 4f));
                    break;
                case "logs":
                    for (int l = 0; l < 3; l++) for (int i = 0; i < 3 - l; i++)
                        {
                            var go = new GameObject("Log"); go.transform.SetParent(root, false);
                            go.transform.localPosition = At(px - 0.55f + i * 0.4f + l * 0.2f, -4.8f, 0.2f + l * 0.34f); go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                            go.AddComponent<MeshFilter>().sharedMesh = Gladiator.PS2Style.LowPolyMesh.Cylinder(0.18f, 3.6f, 7);
                            go.AddComponent<MeshRenderer>().sharedMaterial = Gladiator.PS2Style.PS2Materials.Get("cart_log", Gladiator.PS2Style.PS2Textures.Wood, new Color(0.5f, 0.38f, 0.26f));
                        }
                    Gladiator.PS2Style.PS2Spawn.BoxCollider(root, At(px - 0.15f, -3f, 0.5f), new Vector3(1.4f, 1f, 3.6f));
                    break;
                case "wine":
                    for (int i = 0; i < 6; i++) { var a = Gladiator.PS2Style.ModelProps.Spawn(root, "greek_amphora", mid, 0.85f, Rr(0f, 360f)); if (a != null) a.transform.localPosition = At(px - (i % 2) * 0.55f, -4f + (i / 2) * 0.6f, 0f); }
                    break;
                case "hay":
                    { var h = Gladiator.PS2Style.ModelProps.Spawn(root, "haystack", mid, 1.4f, Rr(0f, 90f)); if (h != null) h.transform.localPosition = At(BayHalfW - 0.2f, -3f, 0f); }
                    break;
                case "people":
                    B("Bench", new Vector3(0.45f, 0.08f, 2.4f), px, -2.5f, 0.45f, plank);
                    foreach (float z in new[] { -3.5f, -1.5f }) B("BenchLeg", new Vector3(0.35f, 0.42f, 0.1f), px, z, 0.21f, wood, 0f, false);
                    break;
                default:
                    { var g = Gladiator.PS2Style.ModelProps.Spawn(root, "crates_sacks", mid, 0.9f, Rr(0f, 360f)); if (g != null) g.transform.localPosition = At(px, -3f, 0f); }
                    break;
            }
        }

        /// <summary>For the tests: the cart's clock moved so that it stands in its bay now, <paramref name="into"/> seconds
        /// after it got there.</summary>
        public void DebugAtBay(Cart c, float into)
        {
            if (!c.HasBay) return;
            float sBay = c.Knots[c.Knots.Count - 1];
            foreach (var L in c.Legs)
                if (L.s0 == L.s1 && Mathf.Abs(L.s0 - sBay) < 0.5f)
                {
                    float now = Mathf.Repeat(PlayTime(c), c.Cycle);
                    c.Delay += now - (L.t0 + into);
                    c.Placed = false;
                    return;
                }
        }
        /// <summary>For the tests: seconds it stands in its bay.</summary>
        public static float BayStand(Cart c)
        {
            if (!c.HasBay) return 0f;
            float sBay = c.Knots[c.Knots.Count - 1];
            foreach (var L in c.Legs) if (L.s0 == L.s1 && Mathf.Abs(L.s0 - sBay) < 0.5f) return L.t1 - L.t0;
            return 0f;
        }

        static void AddPoint(Cart c, Vector2 P)
        {
            var w = new Vector3(ThebesGen.WX(P.x), 0f, ThebesGen.WZ(P.y));
            if (c.Path.Count > 0) { float d = Flat(w - c.Path[c.Path.Count - 1]); if (d < 0.3f) return; c.Length += d; }
            c.Path.Add(w); c.At.Add(c.Length);
        }

        /// <summary>There: on from stop to stop at a walk, a while at each; and back the same way.</summary>
        static void Timetable(Cart c, List<(float s, float dwell, string name)> knots)
        {
            float t = 0f;
            void Go(float s0, float s1) { float dt = Mathf.Abs(s1 - s0) / Pace; if (dt > 0f) { c.Legs.Add((t, t + dt, s0, s1)); t += dt; } }
            void Stay(float s, float secs) { if (secs > 0f) { c.Legs.Add((t, t + secs, s, s)); t += secs; } }
            Stay(knots[0].s, knots[0].dwell);
            for (int k = 1; k < knots.Count; k++) { Go(knots[k - 1].s, knots[k].s); Stay(knots[k].s, knots[k].dwell); }
            for (int k = knots.Count - 2; k >= 0; k--) { Go(knots[k + 1].s, knots[k].s); if (k > 0) Stay(knots[k].s, knots[k].dwell); }
            c.Cycle = t;
        }

        /// <summary>Seconds of play since the chapter began (the clock, less what this cart stood still).</summary>
        static float PlayTime(Cart c) => (float)(Thebes.Clock * 60.0 / Chapter1.MinutesPerSecond) - c.Delay + c.Offset * c.Cycle;

        /// <summary>How far along it is now, and whether it goes back (or stands).</summary>
        static float Along(Cart c, float time, out int way, out int leg)
        {
            float t = Mathf.Repeat(time, c.Cycle);
            way = 0; leg = 0;
            for (int i = 0; i < c.Legs.Count; i++)
            {
                var L = c.Legs[i];
                if (t > L.t1 && i < c.Legs.Count - 1) continue;
                leg = i;
                way = L.s1 > L.s0 ? 1 : L.s1 < L.s0 ? -1 : 0;
                float k = L.t1 > L.t0 ? Mathf.Clamp01((t - L.t0) / (L.t1 - L.t0)) : 1f;
                return Mathf.Lerp(L.s0, L.s1, k);
            }
            return 0f;
        }

        static Vector3 PointAt(Cart c, float s, out Vector3 dir)
        {
            int i = 1;
            while (i < c.At.Count - 1 && c.At[i] < s) i++;
            float a = c.At[i - 1], b = c.At[i];
            float k = b > a ? Mathf.Clamp01((s - a) / (b - a)) : 0f;
            dir = c.Path[i] - c.Path[i - 1]; dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            return Vector3.Lerp(c.Path[i - 1], c.Path[i], k);
        }

        /// <summary>Where the cart is now (on the plan, y 0).</summary>
        public static Vector3 Where(Cart c) => PointAt(c, Along(c, PlayTime(c), out _, out _), out _);

        static float Ground(Vector3 p)
        {
            float h = ThebesGen.HeightAt(p.x, p.z);
            float best = h;
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, h + 3f, p.z), Vector3.down, 6f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.point.y >= h + 1.2f || hit.normal.y <= 0.7f) continue;
                if (hit.collider.transform.root.name.StartsWith("Cart_") || hit.collider.GetComponentInParent<HorseRide>() != null) continue;
                best = Mathf.Max(best, hit.point.y);
            }
            return best;
        }

        void Place(Cart c, bool snap)
        {
            float time = PlayTime(c);
            float s = Along(c, time, out int way, out int leg);
            Vector3 p = PointAt(c, s, out Vector3 dir);
            if (way < 0) dir = -dir;
            if (way == 0)
            {
                // standing at a stop: facing the way it goes on
                float s2 = Along(c, time + 60f, out int w2, out _);
                if (w2 != 0) { PointAt(c, s2, out dir); if (w2 < 0) dir = -dir; }
                else if (!snap) dir = c.Root.forward;
                // (put there at once: as it came in, along its way; at the end of the way, the way in)
            }
            dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            // its side of the street: to the right of the way it goes, less where the street is narrow
            {
                dir.Normalize();
                Vector3 right = new Vector3(dir.z, 0f, -dir.x);
                float want = 0f;
                foreach (float off in new[] { LaneOff, LaneOff * 0.55f }) if (Roomy(p + right * off, dir)) { want = off; break; }
                // (standing, it keeps where it stands: once it sets off it crosses over to its side as it goes, as in a turn)
                Vector3 target = right * want;
                if (snap) c.LaneVec = target;
                else if (way != 0) c.LaneVec = Vector3.MoveTowards(c.LaneVec, target, 0.9f * Time.deltaTime);
                c.Lane = Vector3.Dot(c.LaneVec, right);
                p += c.LaneVec;
            }
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            c.Yaw = snap ? yaw : Mathf.MoveTowardsAngle(c.Yaw, yaw, 80f * Time.deltaTime);
            p.y = Ground(p);
            Quaternion r = Quaternion.Euler(0f, c.Yaw, 0f);
            Vector3 fw = r * Vector3.forward;
            float front = Ground(p + fw * 2.4f), back = Ground(p - fw * 1.6f);
            r = Quaternion.LookRotation(fw * 4f + Vector3.up * Mathf.Clamp(front - back, -1.2f, 1.2f), Vector3.up);
            c.Root.SetPositionAndRotation(p, r);
            float dt = Time.deltaTime;
            if (!snap && dt > 0f) c.Speed = Mathf.Lerp(c.Speed, Flat(p - c.Last) / dt, 1f - Mathf.Exp(-4f * dt));
            c.Last = p;
            c.Placed = true;
            // where it stands now (the tests, the log)
            c.Where = way == 0 ? NameAt(c, s) : "";
        }

        /// <summary>Room for a cart at this world point: an open cell of the plan (outside the plan, out in the fields: yes).</summary>
        static readonly Collider[] roomHits = new Collider[16];
        bool Roomy(Vector3 w, Vector3 dir)
        {
            float X = ThebesGen.PX(w.x), Y = ThebesGen.PY(w.z);
            if (X >= X0 && X <= X1 && Y >= Y0 && Y <= Y1 && !Open(w)) return false;
            // in the city only on a street's paving (its two sides), not across a square, a yard or a gateway
            if (ThebesGen.CityDepth(X, Y) > -2f && (ThebesGen.RoadDist(X, Y, out _) > 0.4f || ThebesGen.InLot(X, Y, 1.5f, out _))) return false;
            // the cart's own width and length there, a little over the ground: nothing built in it (people, horses and
            // the other carts move, they do not count)
            float g = ThebesGen.HeightAt(w.x, w.z);
            int n = Physics.OverlapBoxNonAlloc(new Vector3(w.x, g + 1.15f, w.z), new Vector3(0.95f, 0.8f, 2.2f), roomHits, Quaternion.LookRotation(dir), Ragdoll.GroundMask & ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = roomHits[i];
                if (h.transform.root.name.StartsWith("Cart_") || h.GetComponentInParent<Fighter>() != null || h.GetComponentInParent<AnimalLife>() != null) continue;
                return false;
            }
            return true;
        }

        /// <summary>For the tests: where a cart would be at a time of play (seconds), in the middle of its way or on its
        /// side of the street; and whether it moves then.</summary>
        public Vector3 Sample(Cart c, float time, bool lanes, out bool moving)
        {
            float s = Along(c, time + c.Offset * c.Cycle, out int way, out _);
            Vector3 p = PointAt(c, s, out Vector3 dir);
            moving = way != 0;
            if (!lanes || way == 0) return p;
            if (way < 0) dir = -dir;
            dir.y = 0f; dir.Normalize();
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            foreach (float off in new[] { LaneOff, LaneOff * 0.55f }) if (Roomy(p + right * off, dir)) return p + right * off;
            return p;
        }

        static string NameAt(Cart c, float s)
        {
            for (int i = 0; i < c.Knots.Count; i++) if (Mathf.Abs(c.Knots[i] - s) < 0.5f) return c.StopNames[i];
            return "";
        }

        Fighter MakeDriver(Cart c, int n)
        {
            var look = CharacterAppearance.Random(new System.Random(9700 + n * 37), true);
            look.Name = "Carretero"; look.Helmet = false; look.Outfit = 2;
            var f = CharacterFactory.Create("Carretero", look, c.Root.position, c.Root.rotation, 50);
            if (f == null) return null;
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
            var poser = f.GetComponentInChildren<HumanoidPoser>();
            float lift = Mathf.Max(0.2f, Chapter1Carts.BenchY - (poser != null ? poser.HipHeight : 0.95f));
            if (f.Controller != null) f.Controller.enabled = false;
            f.OnBench = true;
            f.transform.SetParent(c.Root, false);
            f.transform.localPosition = new Vector3(-0.3f, lift, Chapter1Carts.BenchZ);
            f.transform.localRotation = Quaternion.identity;
            return f;
        }

        /// <summary>What the cart carries, in its bed (in place of the sacks and crates every wagon is built with): logs
        /// longer than the bed, blocks of the quarry's stone, jars of wine in straw, a heap of hay, or people sitting on
        /// boards along its sides.</summary>
        void LoadCart(Cart c, int n)
        {
            const float bedZ = -1.5f, bedY = 0.82f;
            if (c.Load == "goods" || c.Load == "") return;
            foreach (Transform t in c.Root) if (t.name == "crates_sacks") Destroy(t.gameObject);
            var wood = Gladiator.PS2Style.PS2Materials.Get("cart_log", Gladiator.PS2Style.PS2Textures.Wood, new Color(0.5f, 0.38f, 0.26f));
            var cut = Gladiator.PS2Style.PS2Materials.Get("cart_logend", Gladiator.PS2Style.PS2Textures.Wood, new Color(0.78f, 0.62f, 0.42f));
            var lime = Gladiator.PS2Style.PS2Materials.Get("cart_stone", Gladiator.PS2Style.PS2Textures.Stone, new Color(0.84f, 0.8f, 0.7f));
            var straw = Gladiator.PS2Style.PS2Materials.Get("cart_straw", Gladiator.PS2Style.PS2Textures.Cloth, new Color(0.78f, 0.68f, 0.42f));
            var plank = Gladiator.PS2Style.PS2Materials.Get("wagon_dark", Gladiator.PS2Style.PS2Textures.Wood, new Color(0.4f, 0.29f, 0.19f));
            var rnd = new System.Random(8800 + n);
            float Rr(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            switch (c.Load)
            {
                case "logs":
                    foreach (var (x, y) in new[] { (-0.38f, 0.2f), (0f, 0.2f), (0.38f, 0.2f), (-0.19f, 0.52f), (0.19f, 0.52f), (0f, 0.82f) })
                    {
                        float len = Rr(3.3f, 3.8f), r = Rr(0.15f, 0.19f);
                        var go = new GameObject("Log"); go.transform.SetParent(c.Root, false);
                        go.transform.localPosition = new Vector3(x, bedY + 0.04f + y, bedZ - 1.9f); go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, Rr(0f, 360f), 0f);
                        go.AddComponent<MeshFilter>().sharedMesh = Gladiator.PS2Style.LowPolyMesh.Cylinder(r, len, 7);
                        go.AddComponent<MeshRenderer>().sharedMaterial = wood;
                        Gladiator.PS2Style.PS2Spawn.Box(c.Root, "LogEnd", new Vector3(r * 1.6f, r * 1.6f, 0.02f), new Vector3(x, bedY + 0.04f + y, bedZ - 1.91f), cut);
                    }
                    foreach (float x in new[] { -0.6f, 0.6f }) Gladiator.PS2Style.PS2Spawn.Box(c.Root, "Stake", new Vector3(0.07f, 1.1f, 0.07f), new Vector3(x, bedY + 0.55f, bedZ + 0.2f), plank);
                    break;
                case "stone":
                    Gladiator.PS2Style.PS2Spawn.Box(c.Root, "Block", new Vector3(1.05f, 0.62f, 0.9f), new Vector3(0f, bedY + 0.35f, bedZ + 0.45f), lime, Quaternion.Euler(0f, 3f, 0f));
                    Gladiator.PS2Style.PS2Spawn.Box(c.Root, "Block", new Vector3(0.95f, 0.55f, 0.85f), new Vector3(0.04f, bedY + 0.32f, bedZ - 0.6f), lime, Quaternion.Euler(0f, -4f, 0f));
                    for (int i = 0; i < 6; i++) Gladiator.PS2Style.PS2Spawn.Box(c.Root, "Chip", Vector3.one * Rr(0.15f, 0.28f), new Vector3(Rr(-0.5f, 0.5f), bedY + 0.12f, bedZ + Rr(-1.1f, 1.1f)), lime, Quaternion.Euler(Rr(0f, 40f), Rr(0f, 360f), 0f));
                    break;
                case "wine":
                    Gladiator.PS2Style.PS2Spawn.Box(c.Root, "Straw", new Vector3(1.2f, 0.22f, 2.2f), new Vector3(0f, bedY + 0.14f, bedZ), straw);
                    for (int i = 0; i < 8; i++)
                    {
                        var a = Gladiator.PS2Style.ModelProps.Spawn(c.Root, "greek_amphora", Vector3.zero, 0.78f, Rr(0f, 360f));
                        if (a != null) a.transform.localPosition = new Vector3((i % 2 == 0 ? -0.3f : 0.3f), bedY + 0.2f, bedZ + 0.85f - (i / 2) * 0.55f);
                    }
                    break;
                case "hay":
                    {
                        var h = Gladiator.PS2Style.ModelProps.Spawn(c.Root, "haystack", Vector3.zero, 1.5f, 0f);
                        if (h != null) { h.transform.localPosition = new Vector3(0f, bedY + 0.05f, bedZ); h.transform.localScale = Vector3.Scale(h.transform.localScale, new Vector3(0.55f, 1f, 0.95f)); }
                        Gladiator.PS2Style.PS2Spawn.Box(c.Root, "Straw", new Vector3(1.3f, 0.3f, 2.3f), new Vector3(0f, bedY + 0.2f, bedZ), straw);
                    }
                    break;
                case "people":
                    foreach (float s in new[] { -1f, 1f }) Gladiator.PS2Style.PS2Spawn.Box(c.Root, "SideBoard", new Vector3(0.3f, 0.06f, 2.1f), new Vector3(s * 0.48f, bedY + 0.4f, bedZ - 0.1f), plank);
                    string[] who = { "Viajero", "Campesina", "Anciano", "Campesino" };
                    var seats = new[] { (-1f, -0.75f), (1f, -1.05f), (-1f, -1.75f), (1f, -2.0f) };
                    for (int i = 0; i < seats.Length; i++)
                    {
                        bool woman = who[i] == "Campesina";
                        var look = CharacterAppearance.Random(new System.Random(9750 + n * 41 + i * 7), !woman);
                        look.Name = who[i]; look.Helmet = false; look.Outfit = 2;
                        var f = CharacterFactory.Create(who[i], look, c.Root.position, c.Root.rotation, 50);
                        if (f == null) continue;
                        foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
                        f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
                        var poser = f.GetComponentInChildren<HumanoidPoser>();
                        float lift = Mathf.Max(0.2f, bedY + 0.43f - (poser != null ? poser.HipHeight : 0.95f));
                        if (f.Controller != null) f.Controller.enabled = false;
                        f.OnBench = true;
                        float side = seats[i].Item1;
                        f.transform.SetParent(c.Root, false);
                        f.transform.localPosition = new Vector3(side * 0.45f, lift, bedZ + 1.2f + seats[i].Item2);
                        f.transform.localRotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
                        c.Riders.Add((f, side));
                    }
                    break;
            }
        }

        void RunCarts(float dt, bool show)
        {
            Vector3 me = player.transform.position;
            foreach (var c in Carts)
            {
                if (c.Root == null) continue;
                float far = Flat(Where(c) - me);
                bool on = show && far < ShowRange;
                if (c.Root.gameObject.activeSelf != on) c.Root.gameObject.SetActive(on);
                if (!on) { c.Placed = false; continue; }
                c.Blocked = InTheWay(c);
                c.BlockedFor = c.Blocked ? c.BlockedFor + dt : 0f;
                if (c.BlockedFor > 10f) { c.GoRound = Time.time + 6f; c.BlockedFor = 0f; }
                if (c.Blocked) c.Delay += dt;
                Place(c, !c.Placed || c.Speed > 30f);
                if (c.Blocked) c.Speed = 0f;
                foreach (var h in c.Horses) if (h != null) h.Drive(Mathf.Min(c.Speed, 4f), dt);
                foreach (var w in c.Wheels) if (w != null) w.Rotate(Vector3.right, c.Speed * dt / Chapter1Carts.WheelR * Mathf.Rad2Deg, Space.Self);
                if (c.Driver != null) { c.Driver.BenchSpeed = c.Speed; c.Driver.SetFacing(c.Root.forward); }
                foreach (var r in c.Riders) if (r.f != null) { r.f.BenchSpeed = c.Speed; r.f.SetFacing(c.Root.right * -r.side); }
                if (far < 30f) PushAside(c);
                if (far < 60f) HorsesAside(c, dt);
                if (far < 45f) Hooves(c, dt);
            }
        }

        void Hooves(Cart c, float dt)
        {
            if (c.Speed < 0.4f) return;
            float was = c.HoofPhase;
            c.HoofPhase += c.Speed * dt / 2.3f;
            for (int k = 0; k < 4; k++)
            {
                float b = k * 0.25f;
                if ((was < b && c.HoofPhase >= b) || (was < b + 1f && c.HoofPhase >= b + 1f))
                    Gladiator.Audio.AudioManager.Instance?.Play("hoof", c.Root.position + c.Root.forward * 2.3f, 0.16f + 0.04f * c.Horses.Count, 0.06f);
            }
            c.HoofPhase %= 1f;
        }

        /// <summary>Someone before its horses: it waits (a player always; the rest it pushes past after a while).</summary>
        bool InTheWay(Cart c)
        {
            Vector3 fw = c.Root.forward; fw.y = 0f; if (fw.sqrMagnitude < 1e-4f) return false; fw.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fw), o = c.Root.position;
            bool was = c.Blocked;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive || f.OnBench || f == c.Driver || f.transform.IsChildOf(c.Root) || !f.gameObject.activeInHierarchy) continue;
                Vector3 to = f.transform.position - o; to.y = 0f;
                if (to.sqrMagnitude > 100f) continue;
                float along = Vector3.Dot(to, fw), across = Vector3.Dot(to, side);
                float reach = was ? 7.5f : 6.5f, half = f.Mounted != null ? 2.1f : 1.6f;
                bool someone = f == player || f.GetComponent<Gladiator.Net.RemoteFighter>() != null;
                if (!someone && Time.time < c.GoRound) continue;
                if (along > 0.5f && along < reach && Mathf.Abs(across) < half) { if (!was) c.Stops++; return true; }
            }
            return false;
        }

        void PushAside(Cart c)
        {
            if (c.Speed < 0.3f || c.Blocked) return;
            Vector3 fw = c.Root.forward; fw.y = 0f; fw.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fw), mid = c.Root.position + fw * 0.6f;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive || f.Mounted != null || f.OnBench || f == c.Driver || f.GetComponent<Gladiator.Net.RemoteFighter>() != null) continue;
                Vector3 to = f.transform.position - mid; to.y = 0f;
                float along = Vector3.Dot(to, fw), across = Vector3.Dot(to, side);
                if ((along > 0.5f && Time.time >= c.GoRound) || along > 6.5f || along < -3.6f || Mathf.Abs(across) > 1.6f) continue;
                f.Shove(side * (across >= 0f ? 1f : -1f) * 3.5f + fw * Mathf.Max(0f, c.Speed), 0.25f);
            }
        }

        void HorsesAside(Cart c, float dt)
        {
            if (c.Speed < 0.2f) return;
            Vector3 fw = c.Root.forward; fw.y = 0f; if (fw.sqrMagnitude < 1e-4f) return; fw.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fw), o = c.Root.position;
            foreach (var h in HorseRide.All)
            {
                if (h == null || h.Rider != null || h.Passenger != null || h.Wagon || !h.isActiveAndEnabled || h.transform.IsChildOf(c.Root)) continue;
                Vector3 to = h.transform.position - o; to.y = 0f;
                float along = Vector3.Dot(to, fw), across = Vector3.Dot(to, side);
                if (along < -3f || along > 9f || Mathf.Abs(across) > 3.4f) continue;
                float s = across >= 0f ? 1f : -1f;
                Vector3 p = h.transform.position + side * s * Mathf.Min(3.4f - Mathf.Abs(across), 2.6f * dt);
                p.y = ThebesGen.HeightAt(p.x, p.z);
                h.transform.position = p;
            }
        }

        /// <summary>For the city's people: a cart coming at him (before its horses, or about to be): the way to step
        /// aside, off its line (zero: none).</summary>
        public Vector3 Dodge(Fighter f)
        {
            if (f == null) return Vector3.zero;
            Vector3 p = f.transform.position;
            foreach (var c in Carts)
            {
                if (c.Root == null || !c.Root.gameObject.activeSelf) continue;
                Vector3 to = p - c.Root.position; to.y = 0f;
                if (to.sqrMagnitude > 14f * 14f) continue;
                Vector3 fw = c.Root.forward; fw.y = 0f; if (fw.sqrMagnitude < 1e-4f) continue; fw.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, fw);
                float along = Vector3.Dot(to, fw), across = Vector3.Dot(to, side);
                // standing at a stop it is not coming: only its own length
                float ahead = c.Speed > 0.2f || c.Blocked ? 11f : 4.5f;
                if (along < -3.5f || along > ahead || Mathf.Abs(across) > 2.7f) continue;
                float s = Mathf.Abs(across) > 0.15f ? Mathf.Sign(across) : (f.DisplayName.Length % 2 == 0 ? 1f : -1f);
                // off to the side it is nearer to (the street's edge), and a little back from it
                return (side * s + (along > 0f ? fw * 0.25f : Vector3.zero)).normalized;
            }
            return Vector3.zero;
        }
        public int Dodges { get; private set; }
        /// <summary>The longest way found for a walker (ms).</summary>
        public float WalkSearchMs { get; private set; }

        // ------------------------------------------------------------------ the people walking where they please
        public class Walker { public Fighter F; public List<Vector3> Path = new List<Vector3>(); public int Next; public float Pause, Stuck; public Vector3 LastPos; }
        public readonly List<Walker> Walkers = new List<Walker>();
        public const int Wanderers = 40;
        readonly Queue<Walker> wantWay = new Queue<Walker>();

        IEnumerator MakeWalkers()
        {
            var rng = new System.Random(77);
            Color[] cloth = { new Color(0.8f, 0.76f, 0.66f), new Color(0.6f, 0.5f, 0.36f), new Color(0.5f, 0.56f, 0.6f), new Color(0.7f, 0.45f, 0.3f), new Color(0.75f, 0.7f, 0.5f), new Color(0.55f, 0.6f, 0.45f) };
            string[] names = { "Ciudadano", "Mercader", "Esclavo", "Aguador", "Alfarero", "Pastor", "Herrero", "Panadero" };
            int tries = 0;
            while (!ThebesCrowd.Enabled && Walkers.Count < Wanderers && tries++ < 2000) // (with the crowd: none)
            {
                var P = new Vector2(Mathf.Lerp(360f, 1140f, (float)rng.NextDouble()), Mathf.Lerp(560f, 1180f, (float)rng.NextDouble()));
                if (ThebesGen.CityDepth(P.x, P.y) < 8f) continue;
                if (ThebesGen.InLot(P.x, P.y, 0f, out var lot) && (lot.Id == "tavern" || lot.Id == "cadmea")) continue;
                var cell = NearestOpen(P, 8f);
                if (cell == null) continue;
                int n = Walkers.Count;
                var look = CharacterAppearance.Random(new System.Random(4100 + n * 17), rng.NextDouble() < 0.4);
                look.Helmet = false; look.Outfit = 1; look.Shirt = 1 + n % 3; look.ClothOverride = cloth[n % cloth.Length];
                string name = look.Femininity > 0.5f ? "Ciudadana" : names[n % names.Length];
                var at = WorldOf(cell.Value.x, cell.Value.y) + Vector3.up * 0.1f;
                var f = CharacterFactory.Create(name, look, at, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), 50, ArmorSet.Empty);
                if (f == null) continue;
                foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
                f.Health.Unkillable = true; f.Harmless = true; f.Civilian = true; // (blows land on them: whoever strikes one has the watch on him)
                var w = new Walker { F = f, Pause = (float)rng.NextDouble() * 6f, LastPos = at };
                Walkers.Add(w);
                W?.Folk.Add(f);
                f.gameObject.SetActive(false);
                if (Walkers.Count % 2 == 0) yield return null; // a couple a frame
            }
            Debug.Log($"[TEB] {Walkers.Count} more of the city's people, walking where they please");
        }

        /// <summary>Somewhere else in the city to go to, 25 to 90 m off.</summary>
        void NewWay(Walker w)
        {
            if (w.F == null) return;
            Vector3 p = w.F.transform.position;
            Vector2 P = new Vector2(ThebesGen.PX(p.x), ThebesGen.PY(p.z));
            var from = NearestOpen(P, 8f);
            if (from == null) { w.Pause = 3f; w.Next = 0; return; }
            for (int tries = 0; tries < 6; tries++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(25f, 90f);
                Vector2 T = P + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (ThebesGen.CityDepth(T.x, T.y) < 8f) continue;
                if (ThebesGen.InLot(T.x, T.y, 0f, out var lot) && (lot.Id == "tavern" || lot.Id == "cadmea")) continue;
                var to = NearestOpen(T, 10f, Roomy); // not up against a wall (they would stand there looking at it)
                if (to == null) continue;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var way = Search(from.Value, to.Value, 18000);
                WalkSearchMs = Mathf.Max(WalkSearchMs, (float)sw.Elapsed.TotalMilliseconds);
                if (way == null || way.Count < 2) continue;
                w.Path.Clear();
                foreach (var q in way) w.Path.Add(ThebesGen.At(q.x, q.y, 0f));
                w.Next = 1;
                return;
            }
            w.Pause = 4f; w.Next = 0; // (asks again after the pause)
        }

        void RunWalkers(float dt, bool show)
        {
            Vector3 me = player.transform.position;
            // two ways found a frame at most
            if (wantWay.Count > 0) NewWay(wantWay.Dequeue()); // one way found a frame
            foreach (var w in Walkers)
            {
                var f = w.F; if (f == null) continue;
                if (f.gameObject.activeSelf != show) f.gameObject.SetActive(show);
                if (!show) continue;
                if ((f.transform.position - me).sqrMagnitude > 150f * 150f) { f.Move(Vector3.zero); continue; }
                // a cart coming: out of its way first
                Vector3 fl = ThebesAlarm.Flee(f);
                if (fl != Vector3.zero) { f.WalkMode = false; f.Move(fl); f.SetFacing(fl); continue; }
                Vector3 dv = Dodge(f);
                if (dv != Vector3.zero) { Dodges++; f.WalkMode = false; f.Move(dv); f.SetFacing(-dv); continue; }
                if (w.Pause > 0f) { w.Pause -= dt; f.Move(Vector3.zero); continue; }
                if (w.Next <= 0 || w.Next >= w.Path.Count)
                {
                    if (w.Next >= 0) { w.Next = -1; w.Pause = Random.Range(3f, 12f); wantWay.Enqueue(w); } // (-1: waiting for its way)
                    f.Move(Vector3.zero);
                    continue;
                }
                Vector3 to = w.Path[w.Next] - f.transform.position; to.y = 0f;
                if (to.magnitude < 1.1f) { w.Next++; continue; }
                if (to.magnitude > 60f) { ThebesWatch.Place(f, w.Path[w.Next]); continue; }
                // stuck against something: another way
                w.Stuck = (f.transform.position - w.LastPos).sqrMagnitude < 0.01f ? w.Stuck + dt : 0f;
                w.LastPos = f.transform.position;
                if (w.Stuck > 4f) { w.Stuck = 0f; w.Next = -1; wantWay.Enqueue(w); continue; }
                f.WalkMode = true;
                f.Move(to.normalized); f.SetFacing(to);
            }
        }

        // ------------------------------------------------------------------ the horses
        Transform horseRoot;
        public readonly List<HorseRide> Horses = new List<HorseRide>();
        public int ByTheTavern { get; private set; }

        void MakeHorses()
        {
            horseRoot = new GameObject("ThebesHorses").transform;
            // off the carts' ways (they stand by the street, not in it)
            bool Off(Vector2 q)
            {
                var w = new Vector3(ThebesGen.WX(q.x), 0f, ThebesGen.WZ(q.y));
                foreach (var c in Carts)
                    for (int i = 1; i < c.Path.Count; i++)
                        if (DistToSeg(w, c.Path[i - 1], c.Path[i]) < 3.2f) return false;
                foreach (var h in Horses) if (h != null && Flat(h.transform.position - ThebesGen.At(q.x, q.y)) < 2.6f) return false;
                return true;
            }
            // four by the tavern's door
            var door = ThebesCity.Marks["tavern_door"];
            Vector2 D0 = new Vector2(ThebesGen.PX(door.x), ThebesGen.PY(door.z));
            for (int i = 0; i < 4; i++)
            {
                var cell = NearestOpen(D0 + new Vector2(5f + i * 2.8f, 4f), 14f, Off);
                if (cell != null && One(cell.Value, 90f, "la taberna")) ByTheTavern++;
            }
            // one at each place of note, one inside each gate
            foreach (var id in new[] { "agora", "market", "armorer", "carpenter", "barracks", "jail", "baths", "cadmea_gate", "atagino", "palace" })
            {
                Vector2 P = StopPoint(id);
                var cell = NearestOpen(P + new Vector2(4f, 3f), 22f, Off);
                if (cell != null) One(cell.Value, Random.Range(0f, 360f), id);
            }
            foreach (var g in ThebesGen.Gates)
            {
                if (g.Postern) continue;
                GateEnds(g.Id, out _, out var inside);
                var cell = NearestOpen(inside + (new Vector2(745f, 860f) - inside).normalized * 10f, 18f, Off);
                if (cell != null) One(cell.Value, Random.Range(0f, 360f), g.Id);
            }
            Debug.Log($"[TEB] horses in the city: {Horses.Count}, {ByTheTavern} by the tavern");
        }

        bool One(Vector2Int cell, float yaw, string where)
        {
            Vector3 at = WorldOf(cell.x, cell.y);
            Color[] coats = { new Color(0.62f, 0.5f, 0.44f), new Color(0.4f, 0.3f, 0.25f), new Color(0.75f, 0.68f, 0.58f), new Color(0.3f, 0.26f, 0.24f) };
            var horse = ModelProps.Spawn(horseRoot, "horse", at, 2.05f, yaw + 180f, coats[Horses.Count % coats.Length]);
            if (horse == null) return false;
            AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered);
            var ride = HorseRide.Make(horse, PS2Spawn.BoxCollider(horseRoot, at + Vector3.up * 0.8f, new Vector3(0.7f, 1.6f, 1.9f), Quaternion.Euler(0f, yaw, 0f)));
            if (ride == null) return false;
            Horses.Add(ride);
            return true;
        }

        static float DistToSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = a.y = b.y = 0f;
            Vector3 ab = b - a; float l = ab.sqrMagnitude;
            float t = l > 1e-4f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l) : 0f;
            return (a + ab * t - p).magnitude;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        // ------------------------------------------------------------------ the running
        bool started, horsesMade;
        public bool Started => started;

        IEnumerator Start()
        {
            yield return BuildPlan();
            yield return BuildCarts();
            yield return MakeWalkers();
            started = true;
        }

        void Update()
        {
            if (!started || player == null || D == null) return;
            bool tavern = D.Has("tavern");
            if (tavern && !horsesMade) { horsesMade = true; MakeHorses(); }
            // the streets are alive by day once the group is in the city's tavern
            bool day = tavern && !Thebes.Night;
            float dt = Time.deltaTime;
            ThebesCity.SwingGates(day, 4f, dt); // the gates open by day for the carts, shut at night
            RunCarts(dt, day);
            RunWalkers(dt, day);
        }
    }
}
