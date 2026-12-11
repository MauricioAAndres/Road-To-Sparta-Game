using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The crowd of Thebes (phase 1): many people who are only data - where each one is, where he goes, what he does -
    /// moved all together by a Burst job, not one GameObject each.
    /// <para>The ground they walk is a plan of the city in cells of 1.25 m (built once on loading with batched physics
    /// queries: the ground under each cell, and whether a man fits on it). Over it, one flow field per place people go
    /// to (the market, the agora, the squares, the baths, the temple, the tavern, the gates): the distance to that place
    /// from every cell, worked out once (Dijkstra, a Burst job per place, all at once). Whoever goes there only looks
    /// which neighbouring cell is nearer: no one asks for a way, however many they are.</para>
    /// <para>Each man has a simple mind: walk to a place, mill about it a while (now and then standing still), then
    /// choose another; who reaches a gate leaves the city, and another comes in by some gate. Few by night.</para>
    /// <para>For now they are drawn as plain figures with GPU instancing (no bones), near the camera only; the bodies
    /// and the near "heroes" come later. On with "-crowd".</para>
    /// </summary>
    public class ThebesCrowd : MonoBehaviour
    {
        public static ThebesCrowd Instance { get; private set; }

        // ------------------------------------------------------------------ the plan
        public const float CellM = 1.25f, X0 = 220f, Y0 = 470f, X1 = 1290f, Y1 = 1270f;
        public static readonly int NX = Mathf.CeilToInt((X1 - X0) / CellM), NY = Mathf.CeilToInt((Y1 - Y0) / CellM);

        NativeArray<int> openIdx;      // cell -> its index among the open cells (-1: no room)
        NativeArray<int> openCell;     // open cell -> its cell
        NativeArray<float> ground;     // open cell -> the height of its ground
        NativeArray<float> stepCost;   // open cell -> what crossing it costs (streets less, beside walls more)
        NativeArray<float> fields;     // goal * open + cell -> distance to the goal (metres, weighted)
        int nOpen;

        public bool Ready { get; private set; }
        public int OpenCells => nOpen;
        public float BuildSeconds { get; private set; }

        // ------------------------------------------------------------------ the places
        public enum Kind : byte { Dwell, Gate }
        public class Goal { public string Name; public Kind Kind; public float Weight; public List<int> Cells = new List<int>(); public HashSet<int> Has = new HashSet<int>(); }
        public readonly List<Goal> Goals = new List<Goal>();
        NativeArray<float> goalWeight; NativeArray<byte> goalKind;
        NativeArray<int> gateSpawn;     // open cells just inside the gates, to come in by
        NativeArray<int> dwellSpawn;    // (goal, open cell) pairs where people stand about, at the start

        // ------------------------------------------------------------------ the people
        public struct Agent
        {
            public float2 P, V;
            public float Y, Speed, Timer, Wander, Phase;
            public int Goal;
            public byte State;   // 0 walk to the goal, 1 mill about it, 2 stand still
            public byte Look;    // which of the figures
            public uint Rng;
        }
        NativeArray<Agent> agents;
        public int Count { get; private set; }
        public int Active { get; private set; }
        public float SimMs { get; private set; }
        public float DrawMs { get; private set; }
        public int Drawn { get; private set; }
        public const float DrawRange = 110f;

        NativeParallelMultiHashMap<int, int> buckets;

        public static ThebesCrowd Attach(GameObject host, int count = 1200)
        {
            var c = host.AddComponent<ThebesCrowd>();
            c.Count = count;
            Instance = c;
            return c;
        }

        void Start() => StartCoroutine(Build());

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            void D<T>(ref NativeArray<T> a) where T : struct { if (a.IsCreated) a.Dispose(); }
            D(ref openIdx); D(ref openCell); D(ref ground); D(ref stepCost); D(ref fields); D(ref goalWeight); D(ref goalKind);
            D(ref gateSpawn); D(ref dwellSpawn); D(ref agents);
            if (buckets.IsCreated) buckets.Dispose();
        }

        static int CellOf(float X, float Y)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((X - X0) / CellM), 0, NX - 1), j = Mathf.Clamp(Mathf.FloorToInt((Y - Y0) / CellM), 0, NY - 1);
            return j * NX + i;
        }
        static Vector2 PlanOf(int cell) => new Vector2(X0 + (cell % NX + 0.5f) * CellM, Y0 + (cell / NX + 0.5f) * CellM);

        /// <summary>Whether a man has room at this point of the world (false until the plan is made).</summary>
        public bool Open(Vector3 w) => Ready && openIdx[CellOf(ThebesGen.PX(w.x), ThebesGen.PY(w.z))] >= 0;

        // ================================================================== building the plan and the fields
        IEnumerator Build()
        {
            yield return null; yield return null; // (the city's things all in place)
            float t0 = Time.realtimeSinceStartup;
            Physics.SyncTransforms();
            int n = NX * NY;
            // which cells to look at: inside the wall, or on a road
            var roads = new byte[n];
            void Stroke(Vector2[] pts, float half, byte v)
            {
                for (int s = 0; s + 1 < pts.Length; s++)
                {
                    Vector2 a = pts[s], b = pts[s + 1]; float len = (b - a).magnitude;
                    for (float t = 0f; t <= len; t += CellM * 0.5f)
                    {
                        Vector2 p = Vector2.Lerp(a, b, len > 0f ? t / len : 0f);
                        for (float dx = -half; dx <= half; dx += CellM * 0.5f)
                            for (float dy = -half; dy <= half; dy += CellM * 0.5f)
                            {
                                if (dx * dx + dy * dy > half * half) continue;
                                float X = p.x + dx, Y = p.y + dy;
                                if (X < X0 || Y < Y0 || X >= X1 || Y >= Y1) continue;
                                int k = CellOf(X, Y); if (roads[k] < v) roads[k] = v;
                            }
                    }
                }
            }
            foreach (var r in ThebesGen.Roads) Stroke(r.Pts, r.Width * 0.5f, r.Paved && r.Rank < 2 ? (byte)2 : (byte)1);
            var wet = new byte[n];
            foreach (var r in ThebesGen.Rivers) { var pts = r.Pts; for (int s = 0; s + 1 < pts.Length; s++) { Vector2 a = pts[s], b = pts[s + 1]; float len = (b - a).magnitude, half = r.Width * 0.5f + 1.5f; for (float t = 0f; t <= len; t += CellM * 0.5f) { Vector2 p = Vector2.Lerp(a, b, len > 0f ? t / len : 0f); for (float dx = -half; dx <= half; dx += CellM * 0.5f) for (float dy = -half; dy <= half; dy += CellM * 0.5f) { float X = p.x + dx, Y = p.y + dy; if (X >= X0 && Y >= Y0 && X < X1 && Y < Y1) wet[CellOf(X, Y)] = 1; } } } }
            var look = new List<int>(n / 2);
            for (int k = 0; k < n; k++)
            {
                if (wet[k] != 0) continue;
                Vector2 P = PlanOf(k);
                if (roads[k] == 0 && ThebesGen.CityDepth(P.x, P.y) < -3f) continue;
                look.Add(k);
            }
            yield return null;
            // the ground under each cell: a ray down from 1.6 m over the land (a floor raised a little is found; a table
            // or a roof is not ground)
            var q = new QueryParameters(Ragdoll.GroundMask, false, QueryTriggerInteraction.Ignore, false);
            int m = look.Count;
            var terrain = new float[m];
            var hitY = new float[m];
            const int Batch = 65536;
            for (int s = 0; s < m; s += Batch)
            {
                int c = Mathf.Min(Batch, m - s);
                var cmds = new NativeArray<RaycastCommand>(c, Allocator.TempJob);
                var res = new NativeArray<RaycastHit>(c, Allocator.TempJob);
                for (int i = 0; i < c; i++)
                {
                    Vector2 P = PlanOf(look[s + i]);
                    float wx = ThebesGen.WX(P.x), wz = ThebesGen.WZ(P.y), h = ThebesGen.HeightAt(wx, wz);
                    terrain[s + i] = h;
                    cmds[i] = new RaycastCommand(new Vector3(wx, h + 1.6f, wz), Vector3.down, q, 3.2f);
                }
                RaycastCommand.ScheduleBatch(cmds, res, 256, 1).Complete();
                for (int i = 0; i < c; i++) hitY[s + i] = res[i].normal.sqrMagnitude > 0.1f ? res[i].point.y : float.NaN;
                cmds.Dispose(); res.Dispose();
                yield return null;
            }
            // whether a man fits: a box from knee height to over the head, clear of everything
            var fits = new bool[m];
            for (int s = 0; s < m; s += Batch)
            {
                int c = Mathf.Min(Batch, m - s);
                var cmds = new NativeArray<OverlapBoxCommand>(c, Allocator.TempJob);
                var res = new NativeArray<ColliderHit>(c, Allocator.TempJob);
                for (int i = 0; i < c; i++)
                {
                    Vector2 P = PlanOf(look[s + i]);
                    float gy = float.IsNaN(hitY[s + i]) ? terrain[s + i] : hitY[s + i];
                    cmds[i] = new OverlapBoxCommand(new Vector3(ThebesGen.WX(P.x), gy + 1.05f, ThebesGen.WZ(P.y)), new Vector3(0.3f, 0.65f, 0.3f), Quaternion.identity, q);
                }
                OverlapBoxCommand.ScheduleBatch(cmds, res, 256, 1).Complete();
                for (int i = 0; i < c; i++)
                {
                    float gy = hitY[s + i];
                    bool flat = float.IsNaN(gy) || gy - terrain[s + i] < 0.75f; // (a table, a bench, a roof under the ray: no)
                    fits[s + i] = flat && res[i].entityId.Equals(default(EntityId));
                }
                cmds.Dispose(); res.Dispose();
                yield return null;
            }
            // the open cells
            openIdx = new NativeArray<int>(n, Allocator.Persistent);
            for (int k = 0; k < n; k++) openIdx[k] = -1;
            var cells = new List<int>(m); var heights = new List<float>(m);
            for (int i = 0; i < m; i++)
            {
                if (!fits[i]) continue;
                openIdx[look[i]] = cells.Count;
                cells.Add(look[i]);
                heights.Add(float.IsNaN(hitY[i]) ? terrain[i] : hitY[i]);
            }
            nOpen = cells.Count;
            openCell = new NativeArray<int>(cells.ToArray(), Allocator.Persistent);
            ground = new NativeArray<float>(heights.ToArray(), Allocator.Persistent);
            stepCost = new NativeArray<float>(nOpen, Allocator.Persistent);
            for (int o = 0; o < nOpen; o++)
            {
                int k = openCell[o], i = k % NX, j = k / NX, shut = 0;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        int ii = i + di, jj = j + dj;
                        if (ii < 0 || jj < 0 || ii >= NX || jj >= NY || openIdx[jj * NX + ii] < 0) shut++;
                    }
                stepCost[o] = (roads[k] == 2 ? 0.8f : roads[k] == 1 ? 0.9f : 1f) + shut * 0.25f;
            }
            yield return null;
            MakeGoals();
            // the fields: one Dijkstra per place, all at once
            int G = Goals.Count;
            fields = new NativeArray<float>(G * nOpen, Allocator.Persistent);
            var starts = new NativeList<int2>(Allocator.TempJob);
            foreach (var g in Goals) foreach (var o in g.Cells) starts.Add(new int2(Goals.IndexOf(g), o));
            var job = new FieldJob { NX = NX, NY = NY, Open = nOpen, OpenIdx = openIdx, OpenCell = openCell, Ground = ground, Cost = stepCost, Starts = starts.AsArray(), Fields = fields };
            var handle = job.Schedule(G, 1);
            while (!handle.IsCompleted) yield return null;
            handle.Complete();
            starts.Dispose();
            BuildSeconds = Time.realtimeSinceStartup - t0;
            int reach = 0;
            for (int o = 0; o < nOpen; o++) if (fields[o] < 1e8f) reach++;
            Debug.Log($"[CROWD] the plan: {NX}x{NY} cells of {CellM} m, {m} looked at, {nOpen} with room ({reach} reach {Goals[0].Name}); {G} places: {string.Join(", ", Goals.ConvertAll(g => $"{g.Name} {g.Cells.Count}"))}; in {BuildSeconds:0.00} s");
            Spawn();
            Ready = true;
        }

        void MakeGoals()
        {
            Goals.Clear();
            Goal Rect(string name, Vector2 c, Vector2 half, float weight, Kind kind = Kind.Dwell)
            {
                var g = new Goal { Name = name, Kind = kind, Weight = weight };
                for (float y = c.y - half.y; y <= c.y + half.y; y += CellM)
                    for (float x = c.x - half.x; x <= c.x + half.x; x += CellM)
                    {
                        if (x < X0 || y < Y0 || x >= X1 || y >= Y1) continue;
                        int o = openIdx[CellOf(x, y)]; if (o >= 0 && g.Has.Add(o)) g.Cells.Add(o);
                    }
                if (g.Cells.Count > 0) Goals.Add(g);
                return g;
            }
            Goal Disc(string name, Vector2 c, float r, float weight, Kind kind = Kind.Dwell, Goal into = null)
            {
                var g = into ?? new Goal { Name = name, Kind = kind, Weight = weight };
                for (float y = c.y - r; y <= c.y + r; y += CellM)
                    for (float x = c.x - r; x <= c.x + r; x += CellM)
                    {
                        if ((new Vector2(x, y) - c).sqrMagnitude > r * r || x < X0 || y < Y0 || x >= X1 || y >= Y1) continue;
                        int o = openIdx[CellOf(x, y)]; if (o >= 0 && g.Has.Add(o)) g.Cells.Add(o);
                    }
                if (g.Cells.Count > 0 && into == null) Goals.Add(g);
                return g;
            }
            var L = ThebesGen.LotOf("agora"); Rect("agora", L.C, L.Half - new Vector2(4f, 4f), 5f);
            L = ThebesGen.LotOf("market"); Rect("market", L.C, L.Half - new Vector2(2f, 2f), 7f);
            // the squares by quarter (three across, two down): one field each, to the nearest square of the quarter
            var quarters = new Goal[6];
            foreach (var sq in ThebesCity.Plazas)
            {
                Vector2 P = new Vector2(ThebesGen.PX(sq.At.x), ThebesGen.PY(sq.At.z));
                int qi = Mathf.Clamp(Mathf.FloorToInt((P.x - 300f) / 300f), 0, 2) + (P.y < 860f ? 0 : 3);
                if (quarters[qi] == null) quarters[qi] = new Goal { Name = "plazas" + qi, Kind = Kind.Dwell, Weight = 0f };
                Disc(null, P, Mathf.Clamp(sq.Ring + 3f, 5f, 12f), 0f, Kind.Dwell, quarters[qi]);
                quarters[qi].Weight += 0.25f;
            }
            foreach (var g in quarters) if (g != null && g.Cells.Count > 0) { g.Weight = Mathf.Min(g.Weight, 2f); Goals.Add(g); }
            foreach (var id in new[] { "baths", "artemis", "tavern" })
            {
                L = ThebesGen.LotOf(id); if (L == null) continue;
                // before its door: the street side of the lot (the whole lot when there is room in it)
                Rect(id, L.C, L.Half * 0.85f, id == "tavern" ? 0.8f : 1f);
            }
            var spawn = new List<int>();
            foreach (var gt in ThebesGen.Gates)
            {
                if (gt.Postern) continue;
                Vector2 inward = (new Vector2(745f, 860f) - gt.At).normalized;
                var g = Disc("gate_" + gt.Id, gt.At + inward * 6f, 4.5f, 0.5f, Kind.Gate);
                foreach (var o in g.Cells) spawn.Add(o);
            }
            goalWeight = new NativeArray<float>(Goals.Count, Allocator.Persistent);
            goalKind = new NativeArray<byte>(Goals.Count, Allocator.Persistent);
            for (int i = 0; i < Goals.Count; i++) { goalWeight[i] = Goals[i].Weight; goalKind[i] = (byte)Goals[i].Kind; }
            gateSpawn = new NativeArray<int>(spawn.Count > 0 ? spawn.ToArray() : new[] { 0 }, Allocator.Persistent);
        }

        void Spawn()
        {
            agents = new NativeArray<Agent>(Count, Allocator.Persistent);
            var rnd = new System.Random(651);
            // where they start: most standing about the places (as many as each one's weight says), some on their way
            float wsum = 0f; foreach (var g in Goals) if (g.Kind == Kind.Dwell) wsum += g.Weight * Mathf.Sqrt(g.Cells.Count);
            for (int a = 0; a < Count; a++)
            {
                var ag = new Agent { Rng = (uint)(rnd.Next(1, int.MaxValue)), Speed = 1.15f + (float)rnd.NextDouble() * 0.4f, Look = (byte)rnd.Next(Looks), Phase = (float)rnd.NextDouble() * 10f, Wander = (float)rnd.NextDouble() * 6.283f };
                int cell;
                if (rnd.NextDouble() < 0.8)
                {
                    float pick = (float)rnd.NextDouble() * wsum; Goal g = null; int gi = 0;
                    for (int i = 0; i < Goals.Count && g == null; i++) { if (Goals[i].Kind != Kind.Dwell) continue; pick -= Goals[i].Weight * Mathf.Sqrt(Goals[i].Cells.Count); if (pick <= 0f) { g = Goals[i]; gi = i; } }
                    if (g == null) { gi = 0; g = Goals[0]; }
                    cell = g.Cells[rnd.Next(g.Cells.Count)];
                    ag.Goal = gi; ag.State = 1; ag.Timer = 20f + (float)rnd.NextDouble() * 120f;
                }
                else
                {
                    // somewhere on the streets between, going to some place
                    int tries = 0;
                    do { cell = rnd.Next(nOpen); } while (tries++ < 50 && fields[cell] > 1e8f);
                    ag.Goal = rnd.Next(Goals.Count); ag.State = 0;
                }
                Vector2 P = PlanOf(openCell[cell]) + new Vector2((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * CellM * 0.8f;
                ag.P = new float2(P.x, P.y); ag.Y = ground[cell];
                agents[a] = ag;
            }
            buckets = new NativeParallelMultiHashMap<int, int>(Count, Allocator.Persistent);
            Active = Count;
        }

        // ================================================================== the jobs
        [BurstCompile]
        struct FieldJob : IJobParallelFor
        {
            public int NX, NY, Open;
            [ReadOnly] public NativeArray<int> OpenIdx, OpenCell;
            [ReadOnly] public NativeArray<float> Ground, Cost;
            [ReadOnly] public NativeArray<int2> Starts;
            [NativeDisableParallelForRestriction] public NativeArray<float> Fields;

            public void Execute(int g)
            {
                int off = g * Open;
                for (int o = 0; o < Open; o++) Fields[off + o] = 1e9f;
                var heap = new NativeList<float2>(4096, Allocator.Temp); // (distance, open index)
                for (int s = 0; s < Starts.Length; s++)
                    if (Starts[s].x == g) { Fields[off + Starts[s].y] = 0f; Push(ref heap, new float2(0f, Starts[s].y)); }
                while (heap.Length > 0)
                {
                    float2 top = Pop(ref heap);
                    int o = (int)top.y;
                    if (top.x > Fields[off + o]) continue;
                    int k = OpenCell[o], i = k % NX, j = k / NX;
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int ii = i + di, jj = j + dj;
                            if (ii < 0 || jj < 0 || ii >= NX || jj >= NY) continue;
                            int n = OpenIdx[jj * NX + ii];
                            if (n < 0 || math.abs(Ground[n] - Ground[o]) > 0.5f) continue;
                            if (di != 0 && dj != 0 && (OpenIdx[j * NX + ii] < 0 || OpenIdx[jj * NX + i] < 0)) continue; // (no corner cutting)
                            float d = top.x + (di != 0 && dj != 0 ? 1.4142f : 1f) * 1.25f * 0.5f * (Cost[o] + Cost[n]);
                            if (d < Fields[off + n]) { Fields[off + n] = d; Push(ref heap, new float2(d, n)); }
                        }
                }
                heap.Dispose();
            }

            static void Push(ref NativeList<float2> h, float2 v)
            {
                h.Add(v); int c = h.Length - 1;
                while (c > 0) { int p = (c - 1) >> 1; if (h[p].x <= h[c].x) break; var t = h[p]; h[p] = h[c]; h[c] = t; c = p; }
            }
            static float2 Pop(ref NativeList<float2> h)
            {
                var top = h[0]; int last = h.Length - 1; h[0] = h[last]; h.RemoveAt(last);
                int c = 0, len = h.Length;
                while (true)
                {
                    int l = c * 2 + 1, r = l + 1, m = c;
                    if (l < len && h[l].x < h[m].x) m = l;
                    if (r < len && h[r].x < h[m].x) m = r;
                    if (m == c) break;
                    var t = h[m]; h[m] = h[c]; h[c] = t; c = m;
                }
                return top;
            }
        }

        [BurstCompile]
        struct BucketJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Agent> Agents;
            public NativeParallelMultiHashMap<int, int>.ParallelWriter Buckets;
            public void Execute(int a) => Buckets.Add(Key(Agents[a].P), a);
        }
        static int Key(float2 p) => (int)math.floor(p.x / 2f) * 4096 + (int)math.floor(p.y / 2f);

        [BurstCompile]
        struct MoveJob : IJobParallelFor
        {
            public int NX, NY, Open, Goals;
            public float Dt;
            [ReadOnly] public NativeArray<int> OpenIdx, OpenCell, GateSpawn;
            [ReadOnly] public NativeArray<float> Ground, Fields, GoalWeight;
            [ReadOnly] public NativeArray<byte> GoalKind;
            [ReadOnly] public NativeParallelMultiHashMap<int, int> Buckets;
            [ReadOnly] public NativeArray<Agent> Before;
            [NativeDisableParallelForRestriction] public NativeArray<Agent> Agents;

            int Cell(float2 p)
            {
                int i = (int)math.floor((p.x - X0) / CellM), j = (int)math.floor((p.y - Y0) / CellM);
                if (i < 0 || j < 0 || i >= NX || j >= NY) return -1;
                return OpenIdx[j * NX + i];
            }
            float2 Centre(int o) { int k = OpenCell[o]; return new float2(X0 + (k % NX + 0.5f) * CellM, Y0 + (k / NX + 0.5f) * CellM); }

            /// <summary>Toward the neighbouring cell nearest the goal (zero when none is nearer).</summary>
            float2 Downhill(int o, int g, float2 p)
            {
                int off = g * Open, k = OpenCell[o], i = k % NX, j = k / NX;
                float best = Fields[off + o]; int bn = -1;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int ii = i + di, jj = j + dj;
                        if (ii < 0 || jj < 0 || ii >= NX || jj >= NY) continue;
                        int n = OpenIdx[jj * NX + ii];
                        if (n < 0) continue;
                        if (di != 0 && dj != 0 && (OpenIdx[j * NX + ii] < 0 || OpenIdx[jj * NX + i] < 0)) continue;
                        float d = Fields[off + n];
                        if (d < best) { best = d; bn = n; }
                    }
                if (bn < 0) return float2.zero;
                float2 v = Centre(bn) - p;
                return math.lengthsq(v) > 1e-6f ? math.normalize(v) : float2.zero;
            }

            int PickGoal(ref Unity.Mathematics.Random r, int now)
            {
                float sum = 0f; for (int g = 0; g < Goals; g++) if (g != now) sum += GoalWeight[g];
                float x = r.NextFloat() * sum;
                for (int g = 0; g < Goals; g++) { if (g == now) continue; x -= GoalWeight[g]; if (x <= 0f) return g; }
                return 0;
            }

            public void Execute(int a)
            {
                var ag = Before[a];
                var r = new Unity.Mathematics.Random(ag.Rng);
                int o = Cell(ag.P);
                float2 want = float2.zero;
                if (o < 0)
                {
                    // out of the plan (pushed into a wall): back toward where he came from
                    want = -ag.V;
                }
                else
                {
                    float d = Fields[ag.Goal * Open + o];
                    ag.Timer -= Dt;
                    if (ag.State == 0)
                    {
                        if (d < 1.2f)
                        {
                            if (GoalKind[ag.Goal] == (byte)Kind.Gate)
                            {
                                // out of the city; another man comes in by some gate, going somewhere
                                int s = GateSpawn[r.NextInt(GateSpawn.Length)];
                                ag.P = Centre(s) + (r.NextFloat2() - 0.5f) * CellM * 0.6f; ag.Y = Ground[s]; ag.V = float2.zero;
                                ag.Look = (byte)r.NextInt(Looks);
                                ag.Goal = PickGoal(ref r, ag.Goal);
                                if (GoalKind[ag.Goal] == (byte)Kind.Gate) ag.Goal = 0;
                                ag.Rng = r.state; Agents[a] = ag; return;
                            }
                            ag.State = 1; ag.Timer = 30f + r.NextFloat() * 120f;
                        }
                        else want = Downhill(o, ag.Goal, ag.P);
                    }
                    if (ag.State == 1)
                    {
                        if (ag.Timer <= 0f) { ag.Goal = PickGoal(ref r, ag.Goal); ag.State = 0; }
                        else if (r.NextFloat() < Dt * 0.06f) { ag.State = 2; ag.Wander = r.NextFloat() * 6.2832f; ag.Phase = 3f + r.NextFloat() * 12f; }
                        else
                        {
                            ag.Wander += (r.NextFloat() - 0.5f) * Dt * 2.2f;
                            want = new float2(math.cos(ag.Wander), math.sin(ag.Wander)) * 0.55f; // (slow, looking about)
                            if (d > 4f) want = Downhill(o, ag.Goal, ag.P);   // drifted off: back in
                        }
                    }
                    else if (ag.State == 2)
                    {
                        ag.Phase -= Dt;
                        if (ag.Phase <= 0f) ag.State = 1;
                    }
                }
                // keep apart from the nearest
                float2 push = float2.zero;
                int bx = (int)math.floor(ag.P.x / 2f), by = (int)math.floor(ag.P.y / 2f);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (Buckets.TryGetFirstValue((bx + dx) * 4096 + by + dy, out int b, out var it))
                            do
                            {
                                if (b == a) continue;
                                float2 dv = ag.P - Before[b].P; float l2 = math.lengthsq(dv);
                                if (l2 < 0.7f * 0.7f && l2 > 1e-6f) push += dv / math.sqrt(l2) * (0.7f - math.sqrt(l2));
                            } while (Buckets.TryGetNextValue(out b, ref it));
                    }
                float2 target = want * ag.Speed + push * 3f;
                ag.V = math.lerp(ag.V, target, math.saturate(Dt * 4f));
                float2 next = ag.P + ag.V * Dt;
                int on = Cell(next);
                if (on < 0 || (o >= 0 && math.abs(Ground[on] - Ground[o]) > 0.5f))
                {
                    // slide along the wall, else turn away
                    float2 nx = new float2(next.x, ag.P.y), ny = new float2(ag.P.x, next.y);
                    int cx = Cell(nx), cy = Cell(ny);
                    if (cx >= 0) { next = nx; on = cx; }
                    else if (cy >= 0) { next = ny; on = cy; }
                    else { next = ag.P; on = o; ag.V = float2.zero; ag.Wander += 2.5f; }
                }
                ag.P = next;
                if (on >= 0) ag.Y = math.lerp(ag.Y, Ground[on], math.saturate(Dt * 8f));
                if (ag.State != 2) ag.Phase += Dt * math.length(ag.V) * 1.9f;
                ag.Rng = r.state;
                Agents[a] = ag;
            }
        }

        // ================================================================== each frame
        NativeArray<Agent> before;
        void Update()
        {
            if (!Ready) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            // few by night: the rest are at home (not moved, not drawn)
            float h = Thebes.Hour;
            float day = h >= 7f && h < 20f ? 1f : h >= 5.5f && h < 7f ? (h - 5.5f) / 1.5f : h >= 20f && h < 22f ? 1f - (h - 20f) / 2f * 0.9f : 0.1f;
            Active = Mathf.Clamp(Mathf.RoundToInt(Count * Mathf.Max(0.1f, day)), 1, Count);
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            buckets.Clear();
            if (!before.IsCreated || before.Length != Count) { if (before.IsCreated) before.Dispose(); before = new NativeArray<Agent>(Count, Allocator.Persistent); }
            NativeArray<Agent>.Copy(agents, before);
            var bj = new BucketJob { Agents = before.GetSubArray(0, Active), Buckets = buckets.AsParallelWriter() }.Schedule(Active, 64);
            var mj = new MoveJob
            {
                NX = NX, NY = NY, Open = nOpen, Goals = Goals.Count, Dt = dt,
                OpenIdx = openIdx, OpenCell = openCell, GateSpawn = gateSpawn, Ground = ground, Fields = fields, GoalWeight = goalWeight, GoalKind = goalKind,
                Buckets = buckets, Before = before, Agents = agents,
            }.Schedule(Active, 32, bj);
            mj.Complete();
            SimMs = (float)clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            Draw();
            DrawMs = (float)clock.Elapsed.TotalMilliseconds;
        }

        void OnDisable() { if (before.IsCreated) before.Dispose(); }

        // ================================================================== drawing (for now: plain figures, instanced)
        const int Looks = 8;
        Mesh[] figures;
        Material figureMat;
        readonly List<Matrix4x4>[] batch = new List<Matrix4x4>[Looks];

        void MakeFigures()
        {
            figures = new Mesh[Looks];
            Color[] tunic = { new Color(0.8f, 0.76f, 0.66f), new Color(0.6f, 0.5f, 0.36f), new Color(0.5f, 0.56f, 0.6f), new Color(0.7f, 0.45f, 0.3f),
                              new Color(0.75f, 0.7f, 0.5f), new Color(0.45f, 0.5f, 0.35f), new Color(0.62f, 0.3f, 0.28f), new Color(0.85f, 0.82f, 0.76f) };
            Color[] skin = { new Color(0.78f, 0.58f, 0.42f), new Color(0.62f, 0.44f, 0.3f), new Color(0.86f, 0.68f, 0.52f) };
            for (int i = 0; i < Looks; i++)
            {
                var b = new MeshBuilder();
                Color t = tunic[i], s = skin[i % skin.Length], hair = new Color(0.16f, 0.12f, 0.09f);
                b.AddBox(new Vector3(-0.09f, 0.4f, 0f), new Vector3(0.12f, 0.8f, 0.14f), Quaternion.identity, s * 0.9f);   // the legs
                b.AddBox(new Vector3(0.09f, 0.4f, 0f), new Vector3(0.12f, 0.8f, 0.14f), Quaternion.identity, s * 0.9f);
                b.AddBox(new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 0.7f, 0.26f), Quaternion.identity, t);              // the tunic
                b.AddBox(new Vector3(0f, 1.38f, 0f), new Vector3(0.44f, 0.2f, 0.24f), Quaternion.identity, t * 0.95f);     // the shoulders
                b.AddBox(new Vector3(-0.27f, 1.05f, 0f), new Vector3(0.1f, 0.6f, 0.11f), Quaternion.identity, s);          // the arms
                b.AddBox(new Vector3(0.27f, 1.05f, 0f), new Vector3(0.1f, 0.6f, 0.11f), Quaternion.identity, s);
                b.AddBox(new Vector3(0f, 1.6f, 0.01f), new Vector3(0.2f, 0.24f, 0.22f), Quaternion.identity, s);          // the head
                b.AddBox(new Vector3(0f, 1.7f, -0.02f), new Vector3(0.22f, 0.08f, 0.24f), Quaternion.identity, hair);
                figures[i] = b.Build("crowd_figure" + i);
                batch[i] = new List<Matrix4x4>(256);
            }
            figureMat = new Material(PS2Materials.LitShader) { name = "PS2_crowd", enableInstancing = true };
            figureMat.SetTexture("_BaseMap", PS2Textures.White);
            figureMat.SetColor("_BaseColor", Color.white);
            figureMat.SetFloat("_LightingAmount", 1f);
            figureMat.SetFloat("_FogAmount", 1f);
            figureMat.SetFloat("_VertexAlbedo", 1f);
        }

        void Draw()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (figures == null) MakeFigures();
            for (int i = 0; i < Looks; i++) batch[i].Clear();
            Vector3 c = cam.transform.position;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            int drawn = 0;
            for (int a = 0; a < Active; a++)
            {
                var ag = agents[a];
                float wx = ThebesGen.WX(ag.P.x), wz = ThebesGen.WZ(ag.P.y);
                float dx = wx - c.x, dz = wz - c.z;
                if (dx * dx + dz * dz > DrawRange * DrawRange) continue;
                var bounds = new Bounds(new Vector3(wx, ag.Y + 0.9f, wz), new Vector3(0.6f, 1.9f, 0.6f));
                if (!GeometryUtility.TestPlanesAABB(planes, bounds)) continue;
                // facing where he goes (plan X east = world +x, plan Y south = world -z)
                Vector3 fwd = new Vector3(ag.V.x, 0f, -ag.V.y);
                Quaternion rot = fwd.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fwd) : Quaternion.Euler(0f, ag.Wander * Mathf.Rad2Deg, 0f);
                float bob = ag.State == 2 ? 0f : Mathf.Abs(Mathf.Sin(ag.Phase * Mathf.PI)) * 0.04f;
                batch[ag.Look % Looks].Add(Matrix4x4.TRS(new Vector3(wx, ag.Y + bob, wz), rot, Vector3.one));
                drawn++;
            }
            Drawn = drawn;
            var rp = new RenderParams(figureMat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false };
            for (int i = 0; i < Looks; i++)
                for (int s = 0; s < batch[i].Count; s += 1023)
                    Graphics.RenderMeshInstanced(rp, figures[i], 0, batch[i], Mathf.Min(1023, batch[i].Count - s), s);
        }
    }
}
