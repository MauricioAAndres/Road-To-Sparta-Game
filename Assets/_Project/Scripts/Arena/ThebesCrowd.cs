using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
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
    /// <para>They are drawn with GPU instancing, near the camera only, as bodies baked on loading: the game's own
    /// people (ten looks) posed at moments of the walk and the idle clips, each moment one mesh - no bones, no
    /// animator; one walks by showing the next.</para>
    /// <para>Near the player (24 m) the nearest twenty are taken over by whole fighters from a pool ("heroes": the
    /// same look, a body that collides, can be struck and can gesture - one waves at the player who looks his way),
    /// handed back when he is 30 m off (one stuck against something turns about and goes elsewhere). Nobody stays by a
    /// wall: the cells beside a shut one push them back toward their middle, and no place to go to is among them. All of them step aside from the player and out of the carts' way.</para>
    /// <para>On unless "-nocrowd"; then it stands for the walkers there were (the watch's along the streets and the
    /// agora's aisles, the traffic's who went where they pleased): the keepers and those at work stay as they were.
    /// Before the tavern (the night of the mission) only a few are out.</para>
    /// <para>A blow, a death, the watch after the player: a "scare" there. Around it a flee field is made (how far
    /// each cell is from it by the ways one can walk, 40 m about), and those within 17 m run up it - around the
    /// walls, never through them - until 36 m off (or 15 s); then they turn and watch a while before going on their way.
    /// Fear spreads: one running past makes his neighbours run. Some farther off stop to look.</para>
    /// <para>The near (the whole fighters) now and then do something where they are: sit on a bench of the map's,
    /// stop before a stall to look at its wares, pray at the agora's altar, drink at a plaza's fountain; frightened,
    /// they drop it and run. One in six carries a water jar on his shoulder (baked so, and so as a whole fighter).</para>
    /// </summary>
    public class ThebesCrowd : MonoBehaviour
    {
        public static ThebesCrowd Instance { get; private set; }
        /// <summary>Whether the crowd walks Thebes (decided before the city's people are made).</summary>
        public static bool Enabled => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nocrowd") < 0;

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
            public float Anim;   // where in the walk's cycle (0..1)
            public int Goal;
            public byte State;   // 0 walk to the goal, 1 mill about it, 2 stand still, 3 flee, 4 stand and look at the scare
            public byte Look;    // which of the figures
            public byte Hero;    // 1: a whole fighter stands for him now (not drawn; he moves where the fighter is)
            public byte Out;     // 1: out in the streets (drawn); 0: at home. Changed only where nobody sees him
            public byte Scare;   // which scare he runs from or looks at (index + 1; 0 none)
            public uint Rng;
        }
        NativeArray<Agent> agents;
        NativeArray<byte> edge;   // 1: an open cell beside a shut one (a wall, a stall): nobody stays there
        public int EdgeCells { get; private set; }
        /// <summary>For the tests: the middle of a place the crowd goes to (its cells', on the ground).</summary>
        public Vector3? GoalCentre(string name)
        {
            var g = Goals.Find(x => x.Name == name); if (g == null || g.Cells.Count == 0) return null;
            Vector3 s = Vector3.zero;
            foreach (int o in g.Cells) { int k = openCell[o]; s += new Vector3(ThebesGen.WX(X0 + (k % NX + 0.5f) * CellM), ground[o], ThebesGen.WZ(Y0 + (k / NX + 0.5f) * CellM)); }
            s /= g.Cells.Count;
            // the cell of it nearest that middle (the middle itself may be a roof)
            float bd = float.MaxValue; Vector3 best = s;
            foreach (int o in g.Cells) { int k = openCell[o]; var p = new Vector3(ThebesGen.WX(X0 + (k % NX + 0.5f) * CellM), ground[o], ThebesGen.WZ(Y0 + (k / NX + 0.5f) * CellM)); float d = (p - s).sqrMagnitude; if (d < bd) { bd = d; best = p; } }
            return best;
        }
        public int Unstuck { get; private set; }
        public int Count { get; private set; }
        /// <summary>How many should be out at this hour (the first so many).</summary>
        public int Active { get; private set; }
        /// <summary>How many are moved: those that should be out, and those still in sight on their way home.</summary>
        int Sim;
        public int Simulated => Sim;
        Vector3 lastEye = new Vector3(1e6f, 0f, 1e6f);
        public float SimMs { get; private set; }
        public float MaxSimMs;   // the worst since it was last set to zero (the tests)
        public float DrawMs { get; private set; }
        public int Drawn { get; private set; }
        public const float DrawRange = ThebesSight.FadeTo + 2f;

        NativeParallelMultiHashMap<int, int> buckets;

        Fighter player;

        public static ThebesCrowd Attach(GameObject host, Fighter player, int count = 1200)
        {
            var c = host.AddComponent<ThebesCrowd>();
            c.Count = count; c.player = player;
            Instance = c;
            return c;
        }

        void Start()
        {
            scares = new NativeArray<float4>(MaxScares, Allocator.Persistent); scareCorner = new NativeArray<int2>(MaxScares, Allocator.Persistent);
            scareField = new NativeArray<float>(MaxScares * FleeW * FleeW, Allocator.Persistent);
            Fighter.AnyHitResolved += OnHitSeen; Fighter.AnyDied += OnDiedSeen;
            StartCoroutine(Build());
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Fighter.AnyHitResolved -= OnHitSeen; Fighter.AnyDied -= OnDiedSeen;
            if (scares.IsCreated) { scares.Dispose(); scareCorner.Dispose(); scareField.Dispose(); }
            void D<T>(ref NativeArray<T> a) where T : struct { if (a.IsCreated) a.Dispose(); }
            D(ref openIdx); D(ref openCell); D(ref ground); D(ref stepCost); D(ref edge); D(ref fields); D(ref goalWeight); D(ref goalKind); D(ref lookWalk); D(ref lookRun); D(ref lookPace);
            D(ref gateSpawn); D(ref dwellSpawn); D(ref agents); D(ref carts);
            foreach (var h in heroes) if (h.F != null) Destroy(h.F.gameObject);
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
            edge = new NativeArray<byte>(nOpen, Allocator.Persistent);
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
                if (shut > 0) EdgeCells++;
                edge[o] = (byte)(shut > 0 ? 1 : 0);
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
            MakeBodies();
            MakeSpots();
            Ready = true;
            // two whole fighters of each look made beforehand, a frame apiece (so the near are taken at no cost)
            for (int k = 0; k < Looks * 2 && lookApp != null; k++)
            {
                yield return null;
                int l = k % Looks;
                var app = lookApp[l];
                var h = new Hero { Look = l };
                h.F = CharacterFactory.Create(app.Femininity > 0.5f ? "Ciudadana" : "Ciudadano", app.Clone(), new Vector3(0f, -500f, 0f), Quaternion.identity, 50, ArmorSet.Empty);
                h.F.Health.Unkillable = true; h.F.Harmless = true; h.F.Civilian = true;
                h.F.gameObject.SetActive(false);
                heroes.Add(h);
            }
        }

        void MakeGoals()
        {
            Goals.Clear();
            // (not by a wall; and under the sky only, where asked: a lot's goal is its street and yard, not its rooms)
            bool Fit(int o, bool outdoors)
            {
                if (o < 0 || edge[o] != 0) return false;
                if (!outdoors) return true;
                int k = openCell[o];
                Vector3 p = new Vector3(ThebesGen.WX(X0 + (k % NX + 0.5f) * CellM), ground[o] + 0.4f, ThebesGen.WZ(Y0 + (k / NX + 0.5f) * CellM));
                return !Physics.Raycast(p, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore);
            }
            Goal Rect(string name, Vector2 c, Vector2 half, float weight, Kind kind = Kind.Dwell, bool outdoors = false)
            {
                var g = new Goal { Name = name, Kind = kind, Weight = weight };
                for (float y = c.y - half.y; y <= c.y + half.y; y += CellM)
                    for (float x = c.x - half.x; x <= c.x + half.x; x += CellM)
                    {
                        if (x < X0 || y < Y0 || x >= X1 || y >= Y1) continue;
                        int o = openIdx[CellOf(x, y)]; if (Fit(o, outdoors) && g.Has.Add(o)) g.Cells.Add(o);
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
                        int o = openIdx[CellOf(x, y)]; if ((kind == Kind.Gate ? o >= 0 : Fit(o, false)) && g.Has.Add(o)) g.Cells.Add(o); // (a gate is narrow: its walls allowed)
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
                Rect(id, L.C, L.Half * 0.85f, id == "tavern" ? 0.8f : 1f, Kind.Dwell, true);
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
                var ag = new Agent { Out = 1, Rng = (uint)(rnd.Next(1, int.MaxValue)), Speed = 1.15f + (float)rnd.NextDouble() * 0.4f, Look = (byte)rnd.Next(Looks), Phase = (float)rnd.NextDouble() * 10f, Wander = (float)rnd.NextDouble() * 6.283f };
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
            Active = Count; Sim = Count;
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

            public static void Push(ref NativeList<float2> h, float2 v)
            {
                h.Add(v); int c = h.Length - 1;
                while (c > 0) { int p = (c - 1) >> 1; if (h[p].x <= h[c].x) break; var t = h[p]; h[p] = h[c]; h[c] = t; c = p; }
            }
            public static float2 Pop(ref NativeList<float2> h)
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

        /// <summary>One scare's flee field: the walking distance from it, over a window of the plan around it.</summary>
        [BurstCompile]
        struct FleeJob : IJob
        {
            public int NX, NY, Off;
            public int2 Corner, Start;   // the window's first cell; the scare's cell (both in the plan's cells)
            [ReadOnly] public NativeArray<int> OpenIdx;
            [ReadOnly] public NativeArray<float> Ground, Cost;
            [NativeDisableParallelForRestriction] public NativeArray<float> Field;

            public void Execute()
            {
                for (int w = 0; w < FleeW * FleeW; w++) Field[Off + w] = 1e9f;
                var heap = new NativeList<float2>(1024, Allocator.Temp);
                int s0 = (Start.y - Corner.y) * FleeW + Start.x - Corner.x;
                Field[Off + s0] = 0f; FieldJob.Push(ref heap, new float2(0f, s0));
                while (heap.Length > 0)
                {
                    float2 top = FieldJob.Pop(ref heap);
                    int w = (int)top.y;
                    if (top.x > Field[Off + w]) continue;
                    int wi = w % FleeW, wj = w / FleeW, i = Corner.x + wi, j = Corner.y + wj;
                    int o = OpenIdx[j * NX + i];
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int ni = wi + di, nj = wj + dj;
                            if (ni < 0 || nj < 0 || ni >= FleeW || nj >= FleeW) continue;
                            int ii = i + di, jj = j + dj;
                            if (ii < 0 || jj < 0 || ii >= NX || jj >= NY) continue;
                            int n = OpenIdx[jj * NX + ii];
                            if (n < 0 || math.abs(Ground[n] - Ground[o]) > 0.5f) continue;
                            if (di != 0 && dj != 0 && (OpenIdx[j * NX + ii] < 0 || OpenIdx[jj * NX + i] < 0)) continue;
                            float d = top.x + (di != 0 && dj != 0 ? 1.4142f : 1f) * CellM * 0.5f * (Cost[o] + Cost[n]);
                            int nw = nj * FleeW + ni;
                            if (d < Field[Off + nw]) { Field[Off + nw] = d; FieldJob.Push(ref heap, new float2(d, nw)); }
                        }
                }
                heap.Dispose();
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
            public float Dt, WalkCycleM;
            [ReadOnly] public NativeArray<float> LookWalk, LookRun, LookPace;   // each look's stride walking and running, and his pace
            public float2 PlayerP;
            public float RunCycleM;
            public float2 Eye, EyeFwd;
            public float ViewCos, SeenR;
            [ReadOnly] public NativeArray<float4> Scares;    // plan x, y, on (1/0)
            [ReadOnly] public NativeArray<int2> ScareCorner;
            [ReadOnly] public NativeArray<float> ScareField;
            public int CartCount;
            [ReadOnly] public NativeArray<float4> Carts;   // plan x, y, forward x, y
            [ReadOnly] public NativeArray<float> CartAhead;
            [ReadOnly] public NativeArray<int> OpenIdx, OpenCell, GateSpawn;
            [ReadOnly] public NativeArray<float> Ground, Fields, GoalWeight;
            [ReadOnly] public NativeArray<byte> Edge;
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

            bool Seen(float2 p)
            {
                float2 v = p - Eye; float l = math.length(v);
                if (l > SeenR) return false;
                return l < 4f || math.dot(v / l, EyeFwd) > ViewCos;
            }

            float FleeD(int s, float2 p)
            {
                int wi = (int)math.floor((p.x - X0) / CellM) - ScareCorner[s].x, wj = (int)math.floor((p.y - Y0) / CellM) - ScareCorner[s].y;
                if (wi < 0 || wj < 0 || wi >= FleeW || wj >= FleeW) return 1e9f;
                return ScareField[s * FleeW * FleeW + wj * FleeW + wi];
            }

            /// <summary>Away from the scare: toward the neighbouring cell farthest from it by the ways (zero if none is).</summary>
            float2 Uphill(int s, float2 p)
            {
                int2 c = ScareCorner[s];
                int wi = (int)math.floor((p.x - X0) / CellM) - c.x, wj = (int)math.floor((p.y - Y0) / CellM) - c.y;
                if (wi < 0 || wj < 0 || wi >= FleeW || wj >= FleeW) return float2.zero;
                int off = s * FleeW * FleeW;
                float best = ScareField[off + wj * FleeW + wi]; if (best >= 1e8f) return float2.zero;
                int bi = -1, bj = -1;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int ni = wi + di, nj = wj + dj;
                        if (ni < 0 || nj < 0 || ni >= FleeW || nj >= FleeW) continue;
                        float d = ScareField[off + nj * FleeW + ni];
                        if (d >= 1e8f) continue;
                        if (di != 0 && dj != 0 && (ScareField[off + wj * FleeW + ni] >= 1e8f || ScareField[off + nj * FleeW + wi] >= 1e8f)) continue;
                        if (d > best) { best = d; bi = ni; bj = nj; }
                    }
                if (bi < 0) return float2.zero;
                float2 v = new float2(X0 + (c.x + bi + 0.5f) * CellM, Y0 + (c.y + bj + 0.5f) * CellM) - p;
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
                    // a scare near: run (within reach of it by the ways), or now and then stop and look
                    if (ag.State < 3)
                        for (int s = 0; s < MaxScares; s++)
                        {
                            if (Scares[s].z <= 0f) continue;
                            float fd = FleeD(s, ag.P);
                            if (fd < PanicR) { ag.State = 3; ag.Scare = (byte)(s + 1); ag.Phase = 15f; break; }
                            if (fd < GawkR && r.NextFloat() < Dt * 0.8f) { ag.State = 4; ag.Scare = (byte)(s + 1); ag.Phase = 5f + r.NextFloat() * 8f; break; }
                        }
                    if (ag.State == 0)
                    {
                        if (d < 1.2f)
                        {
                            if (GoalKind[ag.Goal] == (byte)Kind.Gate && !(ag.Out != 0 && Seen(ag.P)))
                            {
                                // out of the city; another man comes in by some gate, going somewhere
                                int s = GateSpawn[r.NextInt(GateSpawn.Length)];
                                for (int t = 0; t < 8 && Seen(Centre(s)); t++) s = GateSpawn[r.NextInt(GateSpawn.Length)]; // (in by a gate out of sight)
                                ag.P = Centre(s) + (r.NextFloat2() - 0.5f) * CellM * 0.6f; ag.Y = Ground[s]; ag.V = float2.zero;
                                ag.Look = (byte)r.NextInt(Looks);
                                ag.Goal = PickGoal(ref r, ag.Goal);
                                if (GoalKind[ag.Goal] == (byte)Kind.Gate) ag.Goal = 0;
                                ag.Rng = r.state; Agents[a] = ag; return;
                            }
                            ag.State = 1; ag.Timer = GoalKind[ag.Goal] == (byte)Kind.Gate ? 3f + r.NextFloat() * 6f : 30f + r.NextFloat() * 120f; // (at a gate in sight: he lingers)
                        }
                        else want = Downhill(o, ag.Goal, ag.P);
                    }
                    if (ag.State == 1)
                    {
                        if (ag.Timer <= 0f) { if (!(GoalKind[ag.Goal] == (byte)Kind.Gate && r.NextFloat() < 0.6f)) ag.Goal = PickGoal(ref r, ag.Goal); ag.State = 0; }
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
                    else if (ag.State == 3)
                    {
                        int s = math.max(0, ag.Scare - 1);
                        float fd = FleeD(s, ag.P);
                        ag.Phase -= Dt;
                        if (fd >= SafeR || ag.Phase <= 0f) { ag.State = 4; ag.Phase = 3f + r.NextFloat() * 6f; }   // far enough (or run long enough): turn and look
                        else
                        {
                            float2 u = Uphill(s, ag.P);
                            if (math.lengthsq(u) < 0.01f) { float2 aw = ag.P - Scares[s].xy; u = math.lengthsq(aw) > 1e-4f ? math.normalize(aw) : new float2(1f, 0f); }
                            want = u * (2.4f + (ag.Rng % 7) * 0.08f);
                        }
                    }
                    else if (ag.State == 4)
                    {
                        int s = math.max(0, ag.Scare - 1);
                        float2 to = Scares[s].xy - ag.P;
                        ag.Wander = math.atan2(to.x, -to.y);
                        ag.Phase -= Dt;
                        if (Scares[s].z > 0f && FleeD(s, ag.P) < PanicR * 0.8f) { ag.State = 3; ag.Phase = 15f; }
                        else if (ag.Phase <= 0f) { ag.State = 0; ag.Scare = 0; if (r.NextFloat() < 0.5f) ag.Goal = PickGoal(ref r, ag.Goal); }
                    }
                }
                // keep apart from the nearest
                float2 push = float2.zero;
                byte caught = 0;
                int bx = (int)math.floor(ag.P.x / 2f), by = (int)math.floor(ag.P.y / 2f);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (Buckets.TryGetFirstValue((bx + dx) * 4096 + by + dy, out int b, out var it))
                            do
                            {
                                if (b == a || Before[b].Out == 0) continue;
                                float2 dv = ag.P - Before[b].P; float l2 = math.lengthsq(dv);
                                if (l2 < 0.7f * 0.7f && l2 > 1e-6f) push += dv / math.sqrt(l2) * (0.7f - math.sqrt(l2));
                                if (l2 < 3f * 3f && Before[b].State == 3 && Before[b].Scare != 0) caught = Before[b].Scare;
                            } while (Buckets.TryGetNextValue(out b, ref it));
                    }
                // the walls: off a shut side of his cell, back toward its middle (nobody stands against a wall)
                if (o >= 0 && Edge[o] != 0)
                {
                    int k = OpenCell[o], ci = k % NX, cj = k / NX;
                    float fx = (ag.P.x - X0) / CellM - ci, fy = (ag.P.y - Y0) / CellM - cj;
                    const float mg = 0.55f;
                    if ((ci == 0 || OpenIdx[cj * NX + ci - 1] < 0) && fx < mg) push.x += (mg - fx) * 0.9f;
                    if ((ci == NX - 1 || OpenIdx[cj * NX + ci + 1] < 0) && fx > 1f - mg) push.x -= (fx - (1f - mg)) * 0.9f;
                    if ((cj == 0 || OpenIdx[(cj - 1) * NX + ci] < 0) && fy < mg) push.y += (mg - fy) * 0.9f;
                    if ((cj == NY - 1 || OpenIdx[(cj + 1) * NX + ci] < 0) && fy > 1f - mg) push.y -= (fy - (1f - mg)) * 0.9f;
                }
                // one running by: fear spreads
                if (caught != 0 && ag.State != 3 && o >= 0 && r.NextFloat() < Dt * 3f && Scares[caught - 1].z > 0f) { ag.State = 3; ag.Scare = caught; ag.Phase = 15f; }
                // the player: a step aside, never through him
                float2 fromPl = ag.P - PlayerP; float dpl = math.length(fromPl);
                if (dpl < 1.3f && dpl > 1e-4f) { push += fromPl / dpl * (1.3f - dpl) * 1.5f; if (math.dot(want, -fromPl) > 0f) want *= 0.3f; }
                // a cart coming: off its line, to the side nearer, a little back
                for (int c = 0; c < CartCount; c++)
                {
                    float4 cr = Carts[c];
                    float2 to = ag.P - cr.xy;
                    if (math.lengthsq(to) > 14f * 14f) continue;
                    float2 fw = cr.zw, side = new float2(-fw.y, fw.x);
                    float along = math.dot(to, fw), across = math.dot(to, side);
                    if (along < -3.5f || along > CartAhead[c] || math.abs(across) > 2.9f) continue;
                    float sgn = math.abs(across) > 0.15f ? math.sign(across) : ((a & 1) == 0 ? 1f : -1f);
                    want = math.normalize(side * sgn + (along > 0f ? fw * 0.25f : float2.zero)) * 1.6f;
                    if (ag.State == 2) ag.State = 1;
                    break;
                }
                float2 target = want * (ag.Speed * LookPace[ag.Look]) + push * 3f;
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
                float spd = math.length(ag.V);
                ag.Anim = math.frac(ag.Anim + Dt * spd / (ag.State == 3 && spd > RunFrom && a % 6 != 3 ? LookRun[ag.Look] : LookWalk[ag.Look]));
                ag.Rng = r.state;
                Agents[a] = ag;
            }
        }

        // ================================================================== each frame
        NativeArray<Agent> before;
        NativeArray<float4> carts; NativeArray<float> cartAhead;

        // ================================================================== the scares
        public const int MaxScares = 4, FleeW = 65;   // (a window 81 m square)
        public const float PanicR = 17f, GawkR = 32f, SafeR = 36f, RunFrom = 1.9f;
        public float ScareMs { get; private set; }
        NativeArray<float4> scares; NativeArray<int2> scareCorner; NativeArray<float> scareField;
        readonly float[] scareUntil = new float[MaxScares], scareMade = new float[MaxScares];
        public int ScaresRaised { get; private set; }
        float huntScare;

        /// <summary>Something frightful here (a blow, a death): those near run from it, some farther off look.</summary>
        public void Scare(Vector3 at, float secs = 10f)
        {
            if (!Ready) return;
            float2 p = new float2(ThebesGen.PX(at.x), ThebesGen.PY(at.z));
            int slot = -1;
            for (int s = 0; s < MaxScares; s++) if (scares[s].z > 0f && math.distance(scares[s].xy, p) < 8f) { slot = s; break; }
            bool same = slot >= 0;
            if (!same)
            {
                float oldest = float.MaxValue;
                for (int s = 0; s < MaxScares; s++) { if (scares[s].z <= 0f) { slot = s; break; } if (scareUntil[s] < oldest) { oldest = scareUntil[s]; slot = s; } }
            }
            scareUntil[slot] = Mathf.Max(same ? scareUntil[slot] : 0f, Time.time + secs);
            if (same && (math.distance(scares[slot].xy, p) < 3f || Time.time - scareMade[slot] < 0.3f)) return;
            // its cell (the nearest with room, if it stood on a stall or a wall)
            int ci = Mathf.FloorToInt((p.x - X0) / CellM), cj = Mathf.FloorToInt((p.y - Y0) / CellM), si = -1, sj = -1;
            for (int r = 0; r <= 3 && si < 0; r++)
                for (int dj = -r; dj <= r && si < 0; dj++)
                    for (int di = -r; di <= r; di++)
                    {
                        int i = ci + di, j = cj + dj;
                        if (i < 0 || j < 0 || i >= NX || j >= NY || openIdx[j * NX + i] < 0) continue;
                        si = i; sj = j; break;
                    }
            if (si < 0) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int2 corner = new int2(si - FleeW / 2, sj - FleeW / 2);
            new FleeJob { NX = NX, NY = NY, Off = slot * FleeW * FleeW, Corner = corner, Start = new int2(si, sj), OpenIdx = openIdx, Ground = ground, Cost = stepCost, Field = scareField }.Run();
            scareCorner[slot] = corner; scares[slot] = new float4(p, 1f, 0f); scareMade[slot] = Time.time; ScareMs = (float)clock.Elapsed.TotalMilliseconds;
            if (!same) { ScaresRaised++; Debug.Log($"[CROWD] a scare at plan ({p.x:0}, {p.y:0})"); }
        }

        void OnHitSeen(HitResult r)
        {
            if (r.Target == null || Takedown.Silent) return;
            bool ours = r.Attacker != null && (r.Attacker == player || r.Attacker.GetComponent<Gladiator.Net.RemoteFighter>() != null);
            if (ours || r.Target.Civilian || r.Target == player || r.Killed) Scare(r.Target.transform.position);
        }
        void OnDiedSeen(Fighter f) { if (f != null && !Takedown.Silent) Scare(f.transform.position, 14f); }

        /// <summary>How many run and how many stand looking now.</summary>
        public (int flee, int look) Afraid()
        {
            int fl = 0, lk = 0;
            for (int a = 0; a < Sim; a++) { if (agents[a].Out == 0) continue; byte s = agents[a].State; if (s == 3) fl++; else if (s == 4) lk++; }
            return (fl, lk);
        }
        void Update()
        {
            if (!Ready) return;
            HeroesIn();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            // few by night: the rest are at home (not moved, not drawn)
            float h = HourOverride ?? Thebes.Hour;
            float day = h >= 7f && h < 20f ? 1f : h >= 5.5f && h < 7f ? (h - 5.5f) / 1.5f : h >= 20f && h < 22f ? 1f - (h - 20f) / 2f * 0.9f : 0.1f;
            if (HourOverride == null && Thebes.Director != null && !Thebes.Director.Has("tavern")) day = 0.03f; // the night of the mission: the streets nearly empty
            Active = Mathf.Clamp(Mathf.RoundToInt(Count * Mathf.Max(0.03f, day)), 1, Count);
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            // the scares: over when their time is up; the watch after the player is one that follows him
            for (int s = 0; s < MaxScares; s++) if (scares[s].z > 0f && Time.time > scareUntil[s]) scares[s] = new float4(scares[s].xy, 0f, 0f);
            var alarm = ThebesAlarm.Instance;
            if (alarm != null && alarm.Hunting && player != null && (huntScare -= dt) <= 0f) { huntScare = 0.5f; Scare(player.transform.position, 3f); }
            buckets.Clear();
            if (!before.IsCreated || before.Length != Count) { if (before.IsCreated) before.Dispose(); before = new NativeArray<Agent>(Count, Allocator.Persistent); }
            NativeArray<Agent>.Copy(agents, before);
            // the carts as they stand now
            var tr = ThebesTraffic.Instance;
            int nc = tr != null ? tr.Carts.Count : 0;
            if (!carts.IsCreated || carts.Length < Mathf.Max(1, nc))
            {
                if (carts.IsCreated) { carts.Dispose(); cartAhead.Dispose(); }
                carts = new NativeArray<float4>(Mathf.Max(4, nc), Allocator.Persistent); cartAhead = new NativeArray<float>(Mathf.Max(4, nc), Allocator.Persistent);
            }
            int cc = 0;
            for (int i = 0; i < nc; i++)
            {
                var c = tr.Carts[i];
                if (c.Root == null || !c.Root.gameObject.activeInHierarchy) continue;
                Vector3 p = c.Root.position, fw = c.Root.forward; fw.y = 0f; if (fw.sqrMagnitude < 1e-4f) continue; fw.Normalize();
                carts[cc] = new float4(ThebesGen.PX(p.x), ThebesGen.PY(p.z), fw.x, -fw.z);
                cartAhead[cc] = c.Speed > 0.2f || c.Blocked ? 11f : 4.5f;
                cc++;
            }
            Vector3 pp = player != null ? player.transform.position : new Vector3(1e6f, 0f, 1e6f);
            // where the camera looks (the gates: nobody leaves or comes in where he is seen)
            float2 eyeP = new float2(1e6f, 1e6f), eyeF = new float2(0f, 1f); float viewCos = 1f;
            var cm = Camera.main;
            if (cm != null)
            {
                Vector3 e = cm.transform.position, f = cm.transform.forward;
                eyeP = new float2(ThebesGen.PX(e.x), ThebesGen.PY(e.z));
                float2 ff = new float2(f.x, -f.z); eyeF = math.lengthsq(ff) > 1e-4f ? math.normalize(ff) : new float2(0f, 1f);
                viewCos = Mathf.Cos((Camera.VerticalToHorizontalFieldOfView(cm.fieldOfView, cm.aspect) * 0.5f + 15f) * Mathf.Deg2Rad);
            }
            var bj = new BucketJob { Agents = before.GetSubArray(0, Sim), Buckets = buckets.AsParallelWriter() }.Schedule(Sim, 64);
            var mj = new MoveJob
            {
                NX = NX, NY = NY, Open = nOpen, Goals = Goals.Count, Dt = dt, WalkCycleM = walkCycleM, RunCycleM = runCycleM, LookWalk = lookWalk, LookRun = lookRun, LookPace = lookPace,
                Scares = scares, ScareCorner = scareCorner, ScareField = scareField,
                Eye = eyeP, EyeFwd = eyeF, ViewCos = viewCos, SeenR = DrawRange,
                PlayerP = new float2(ThebesGen.PX(pp.x), ThebesGen.PY(pp.z)), CartCount = cc, Carts = carts, CartAhead = cartAhead,
                OpenIdx = openIdx, OpenCell = openCell, GateSpawn = gateSpawn, Ground = ground, Edge = edge, Fields = fields, GoalWeight = goalWeight, GoalKind = goalKind,
                Buckets = buckets, Before = before, Agents = agents,
            }.Schedule(Sim, 32, bj);
            mj.Complete();
            HeroesOut(dt);
            SimMs = (float)clock.Elapsed.TotalMilliseconds;
            MaxSimMs = Mathf.Max(MaxSimMs, SimMs);
            clock.Restart();
            Draw();
            DrawMs = (float)clock.Elapsed.TotalMilliseconds;
        }

        void OnDisable() { if (before.IsCreated) before.Dispose(); }

        // ================================================================== the heroes: whole fighters for the nearest
        public const int HeroCount = 20, PoolMax = 32;
        const float WaveEveryM = 30f;
        float walkedSinceWave; Vector3 lastPlayer;
        /// <summary>For the tests: how many whole ones turned on the spot (facing swinging, hardly moving) in the last check.</summary>
        public int Spinning()
        {
            int n = 0;
            foreach (var h in heroes)
            {
                if (h.Agent < 0 || h.F == null || !h.F.gameObject.activeInHierarchy) continue;
                if (h.SpinT > 2f) n++;
            }
            return n;
        }
        public const float HeroIn = 24f, HeroOut = 30f;
        class Hero { public Fighter F; public int Agent = -1, Look = -1; public float Wave, Roll, Busy, Walked, StuckT; public int Stucks; public Vector3 Last, Vs, Fw0, SpinFrom; public float SpinT, Turned, SpinCheck; public Spot S; public bool There; public GameObject Jar; }
        readonly List<Hero> heroes = new List<Hero>();
        CharacterAppearance[] lookApp;
        float heroCheck;
        public int Heroes { get { int n = 0; foreach (var h in heroes) if (h.Agent >= 0) n++; return n; } }
        public int Rebuilt { get; private set; }
        public int Waves { get; private set; }
        public int LastNear, Released; public string LastRelease = "";
        public string HeroReport()
        {
            var sb = new System.Text.StringBuilder();
            Vector3 pp = player != null ? player.transform.position : Vector3.zero;
            foreach (var h in heroes) if (h.Agent >= 0 && h.F != null) { var ag = agents[h.Agent]; sb.Append($" [{(h.F.transform.position - pp).magnitude:0.0} m, agent {(World(ag) - h.F.transform.position).magnitude:0.0} m off, {h.F.State}, active {h.F.gameObject.activeInHierarchy}]"); }
            float2 pl = new float2(ThebesGen.PX(pp.x), ThebesGen.PY(pp.z)); float best = 1e9f; int within = 0;
            for (int a = 0; a < Sim; a++) { if (agents[a].Out == 0) continue; float d = math.distance(agents[a].P, pl); best = math.min(best, d); if (d < HeroIn) within++; }
            return $"player {(player != null ? player.name : "none")} at plan ({pl.x:0}, {pl.y:0}), nearest man {best:0.0} m, {within} within {HeroIn} m; near {LastNear}, released {Released} (last: {LastRelease}):" + sb;
        }

        Vector3 World(in Agent ag) => new Vector3(ThebesGen.WX(ag.P.x), ag.Y, ThebesGen.WZ(ag.P.y));

        /// <summary>Before the move: where each hero's fighter stands is where his man is (he may have been pushed).</summary>
        void HeroesIn()
        {
            foreach (var h in heroes)
            {
                if (h.Agent < 0 || h.F == null) continue;
                var ag = agents[h.Agent];
                Vector3 p = h.F.transform.position;
                ag.P = new float2(ThebesGen.PX(p.x), ThebesGen.PY(p.z)); ag.Y = p.y;
                agents[h.Agent] = ag;
            }
        }

        /// <summary>After the move: each hero walks as his man wants; now and then the nearest are handed over.</summary>
        void HeroesOut(float dt)
        {
            if (player == null || lookApp == null) return;
            Vector3 pp = player.transform.position;
            float2 pl = new float2(ThebesGen.PX(pp.x), ThebesGen.PY(pp.z));
            if (NoHeroes) { foreach (var h in heroes) if (h.Agent >= 0) Release(h); return; }
            if ((heroCheck -= dt) <= 0f) { heroCheck = 0.25f; Hand(pl); }
            // a greeting now and then, not one after another: one each thirty metres he walks, to one he is looking at
            var cm = Camera.main;
            Vector3 look = cm != null ? cm.transform.forward : player.transform.forward; look.y = 0f; look.Normalize();
            Vector3 moved = pp - lastPlayer; moved.y = 0f; lastPlayer = pp;
            if (moved.magnitude < 5f) walkedSinceWave += moved.magnitude;
            foreach (var h in heroes)
            {
                if (h.Agent < 0 || h.F == null) continue;
                var f = h.F; var ag = agents[h.Agent];
                h.Wave -= dt;
                // (for the tests: turning a lot and going nowhere for long)
                {
                    Vector3 fw = f.transform.forward; fw.y = 0f;
                    h.Turned += Vector3.Angle(h.Fw0, fw); h.Fw0 = fw;
                    if ((h.SpinCheck -= dt) <= 0f)
                    {
                        Vector3 mv = f.transform.position - h.SpinFrom; mv.y = 0f;
                        h.SpinT = h.Turned > 360f && mv.magnitude < 0.6f ? h.SpinT + 1.5f : 0f;
                        h.Turned = 0f; h.SpinCheck = 1.5f; h.SpinFrom = f.transform.position;
                    }
                }
                if (h.S != null)
                {
                    if (ag.State >= 3) Leave(h, ref ag, true);   // frightened: he drops it (and runs, below)
                    else { Doing(h, f, ref ag, pp, dt); agents[h.Agent] = ag; continue; }
                }
                if (f.State != FighterState.Idle) { f.Move(Vector3.zero); continue; } // (gesturing, struck...)
                Vector3 v = new Vector3(ag.V.x, 0f, -ag.V.y);
                float sp = v.magnitude;
                if (ag.State == 3 && sp > 0.5f) { f.WalkMode = Carrier(h.Agent); f.Move(v / sp); f.SetFacing(v); continue; }   // running from it
                if (ag.State == 4) { f.Move(Vector3.zero); var sc = scares[math.max(0, ag.Scare - 1)]; Vector3 to = new Vector3(ThebesGen.WX(sc.x), 0f, ThebesGen.WZ(sc.y)) - f.transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) f.SetFacing(to); continue; }
                // the player near and looking his way: now and then a wave
                Vector3 toMe = f.transform.position - pp; toMe.y = 0f;
                if (h.Wave <= 0f && walkedSinceWave >= WaveEveryM && toMe.magnitude < 8f && toMe.magnitude > 2.5f && Vector3.Dot(look, toMe.normalized) > 0.9f)
                {
                    h.Wave = 60f;
                    f.Move(Vector3.zero); f.SetFacing(-toMe);
                    if (f.TryTaunt(3)) { Waves++; walkedSinceWave = 0f; ag.State = 2; ag.Phase = 3.5f; ag.V = float2.zero; agents[h.Agent] = ag; continue; }
                }
                // now and then: something to do near where he is
                if ((h.Roll -= dt) <= 0f)
                {
                    h.Roll = 2.5f + UnityEngine.Random.value * 3f;
                    if (UnityEngine.Random.value < 0.45f && PickSpot(h, f.transform.position, pp, Carrier(h.Agent))) { ag.State = 2; ag.Phase = 999f; ag.V = float2.zero; agents[h.Agent] = ag; continue; }
                }
                // his way, smoothed over half a second: the crowd's wants shift frame to frame (the field, the
                // others, a wall), and a whole man following them as they are turns on the spot
                h.Vs = Vector3.Lerp(h.Vs, v, Mathf.Clamp01(dt * 2.5f));
                float vs = h.Vs.magnitude;
                if (vs > 0.4f && sp > 0.25f)
                {
                    f.WalkMode = true; f.Move(h.Vs / Mathf.Max(vs, 1.2f)); f.SetFacing(h.Vs);
                    // walking into something (a wall, a bed of a tree, a crowd): he stops a while; the second time
                    // running he goes off the other way, slowly
                    if (Stuck(h, f, dt))
                    {
                        Unstuck++; h.Stucks++; h.Vs = Vector3.zero;
                        if (h.Stucks >= 2) { h.Stucks = 0; ag.Wander += Mathf.PI; ag.State = 1; ag.Timer = 0f; }
                        else { ag.State = 2; ag.Phase = 2f + UnityEngine.Random.value * 3f; }
                        ag.V = float2.zero; agents[h.Agent] = ag;
                    }
                }
                else { f.Move(Vector3.zero); h.StuckT = 0f; h.Last = f.transform.position; if (vs < 0.1f) h.Stucks = 0; }
            }
        }

        /// <summary>Walking but not getting on: under 30 cm in the last 1.2 s.</summary>
        static bool Stuck(Hero h, Fighter f, float dt)
        {
            h.StuckT += dt;
            if (h.StuckT < 1.2f) return false;
            Vector3 d = f.transform.position - h.Last; d.y = 0f;
            h.StuckT = 0f; h.Last = f.transform.position;
            return d.magnitude < 0.3f;
        }

        /// <summary>For the tests: how many out stand within a fifth of a cell (25 cm) of a wall.</summary>
        public int AgainstWalls(Vector3 near, float r)
        {
            int n = 0;
            float2 c = new float2(ThebesGen.PX(near.x), ThebesGen.PY(near.z));
            for (int a = 0; a < Sim; a++)
            {
                var ag = agents[a]; if (ag.Out == 0 || math.distance(ag.P, c) > r) continue;
                int i = (int)math.floor((ag.P.x - X0) / CellM), j = (int)math.floor((ag.P.y - Y0) / CellM);
                if (i <= 0 || j <= 0 || i >= NX - 1 || j >= NY - 1 || openIdx[j * NX + i] < 0) { n++; continue; }
                float fx = (ag.P.x - X0) / CellM - i, fy = (ag.P.y - Y0) / CellM - j;
                if ((openIdx[j * NX + i - 1] < 0 && fx < 0.2f) || (openIdx[j * NX + i + 1] < 0 && fx > 0.8f) || (openIdx[(j - 1) * NX + i] < 0 && fy < 0.2f) || (openIdx[(j + 1) * NX + i] < 0 && fy > 0.8f)) n++;
            }
            return n;
        }

        // ================================================================== what the near do
        enum Do : byte { Sit, Browse, Pray, Drink, Lean }
        class Spot { public Vector3 At, Face; public Do Kind; public Hero By; }
        readonly List<Spot> spots = new List<Spot>();
        public int Sat { get; private set; }
        public int Browsed { get; private set; }
        public int Prayed { get; private set; }
        public int Drank { get; private set; }
        public int Leaned { get; private set; }
        /// <summary>For the tests: a wall chosen, none within reach (9 m, in sight), given up on the way, refused.</summary>
        public int LeanPicked, LeanNone, LeanGaveUp, LeanRefused;
        /// <summary>The walls found to lean on so far (looked for about the player as he goes).</summary>
        public int LeanSpots { get; private set; }
        readonly HashSet<long> wallScanned = new HashSet<long>();
        float wallScanAt;

        /// <summary>Walls to lean on: about the player, every few seconds, the ground on a 2 m grid not looked at yet
        /// (each once); where one stands still by a wall (the player's own test: a flat face from the knees to over the
        /// head, nothing in the way) a place to lean is kept. Not in the taverns, not two within 2.5 m.</summary>
        void ScanWalls(Vector3 pp)
        {
            if (Time.time < wallScanAt || LeanSpots >= 500) return;
            wallScanAt = Time.time + 3f;
            const float step = 2f, R = 20f;
            int ci = Mathf.RoundToInt(ThebesGen.PX(pp.x) / step), cj = Mathf.RoundToInt(ThebesGen.PY(pp.z) / step);
            int n = Mathf.CeilToInt(R / step);
            var dirs = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int dj = -n; dj <= n; dj++)
                for (int di = -n; di <= n; di++)
                {
                    if (di * di + dj * dj > n * n) continue;
                    int i = ci + di, j = cj + dj;
                    long key = ((long)i << 32) ^ (uint)j;
                    if (!wallScanned.Add(key)) continue;
                    float X = i * step, Y = j * step;
                    if (ThebesGen.CityDepth(X, Y) < 0f) continue;
                    Vector3 q = ThebesGen.At(X, Y, 0f);
                    if (ThebesCity.InTavern(q)) continue;
                    foreach (var d in dirs)
                    {
                        if (!ThebesUses.WallAt(q, d, out var at, out var face)) continue;
                        if (Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.5f, 0.2f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                        bool near = false;
                        foreach (var sp in spots) if (sp.Kind == Do.Lean && (sp.At - at).sqrMagnitude < 2.5f * 2.5f) { near = true; break; }
                        if (near) continue;
                        spots.Add(new Spot { At = at, Face = face, Kind = Do.Lean }); LeanSpots++;
                        break;
                    }
                }
        }
        public int Spots => spots.Count;
        /// <summary>For the tests: the bench seat nearest a place, and which way one sits on it.</summary>
        /// <summary>For the tests: the nearest whole fighter free (no jar) goes to drink at the fountain place nearest <paramref name="near"/>.</summary>
        public string LastSendWhy = "";
        public Fighter SendToDrink(Vector3 near)
        {
            Spot sp = null; float bd = float.MaxValue;
            foreach (var s in spots) if (s.Kind == Do.Drink && s.By == null) { float d = (s.At - near).sqrMagnitude; if (d < bd) { bd = d; sp = s; } }
            if (sp == null) return null;
            Hero best = null; bd = 14f * 14f;   // (one near enough to get there in time)
            foreach (var h in heroes) if (h.Agent >= 0 && h.F != null && h.S == null && h.F.State == FighterState.Idle && Clear(h.F.transform.position, sp.At)) { float d = (h.F.transform.position - sp.At).sqrMagnitude; if (d < bd) { bd = d; best = h; } }
            if (best == null)
            {
                LastSendWhy = $"spot at {(sp.At - near).magnitude:0.0} m; heroes:";
                foreach (var h in heroes) if (h.Agent >= 0 && h.F != null) LastSendWhy += $" [{(h.F.transform.position - sp.At).magnitude:0} m, spot={h.S != null}, jar={Carrier(h.Agent)}, {h.F.State}]";
                return null;
            }
            best.S = sp; sp.By = best; best.There = false; best.Walked = 0f; best.StuckT = 0f; best.Last = best.F.transform.position;
            var ag = agents[best.Agent]; ag.State = 2; ag.Phase = 999f; agents[best.Agent] = ag;
            return best.F;
        }
        public bool NearestSeat(Vector3 near, out Vector3 at, out Vector3 face) => Nearest(Do.Sit, near, out at, out face);
        /// <summary>The nearest place of a sort (0 a bench's seat, 1 before a stall, 2 at the altar, 3 at a fountain)
        /// within <paramref name="within"/> m that nobody is on nor on his way to (for the player's E).</summary>
        public bool FreeSpot(int kind, Vector3 near, float within, out Vector3 at, out Vector3 face)
        {
            at = face = Vector3.zero; float bd = within * within;
            foreach (var s in spots)
            {
                if ((int)s.Kind != kind || s.By != null) continue;
                Vector3 d = s.At - near; d.y = 0f;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; at = s.At; face = s.Face; }
            }
            return bd < within * within;
        }
        public bool NearestDrink(Vector3 near, out Vector3 at, out Vector3 face) => Nearest(Do.Drink, near, out at, out face);
        bool Nearest(Do kind, Vector3 near, out Vector3 at, out Vector3 face)
        {
            at = face = Vector3.zero; float bd = float.MaxValue;
            foreach (var s in spots) if (s.Kind == kind) { float d = (s.At - near).sqrMagnitude; if (d < bd) { bd = d; at = s.At; face = s.Face; } }
            return bd < float.MaxValue;
        }
        public int DoingNow { get { int n = 0; foreach (var h in heroes) if (h.S != null) n++; return n; } }

        bool OpenAt(Vector3 w)
        {
            int i = Mathf.FloorToInt((ThebesGen.PX(w.x) - X0) / CellM), j = Mathf.FloorToInt((ThebesGen.PY(w.z) - Y0) / CellM);
            return i >= 0 && j >= 0 && i < NX && j < NY && openIdx[j * NX + i] >= 0;
        }

        /// <summary>The places to do something: the map's benches (not those the plazas' and the yard's sitters have),
        /// before the stalls, before the agora's altar.</summary>
        void MakeSpots()
        {
            spots.Clear();
            var taken = new List<Vector3>();
            foreach (var kv in ThebesCity.Marks) if (kv.Key.Contains("seat")) taken.Add(kv.Value);
            int sit = 0, browse = 0, pray = 0, drink = 0;
            var props = ThebesMapFile.Props;
            if (props != null)
                foreach (var b in props)
                {
                    if (b != null && (b.kind == "fountain_big" || b.kind == "fountain_mid"))
                    {
                        // on the four sides of the basin (its block is square: the round rim touches it there), looking in
                        Vector3 fc = new Vector3(ThebesGen.WX(b.x), 0f, ThebesGen.WZ(b.y));
                        float fsc = b.tall / Mathf.Max(0.01f, ThebesProps.Tall(b.kind));
                        float R = (b.kind == "fountain_big" ? 3.1f : 1.75f) * fsc + 0.32f;
                        var fq = Quaternion.Euler(0f, b.yaw, 0f);
                        float[] along = b.kind == "fountain_big" ? new[] { -0.9f * fsc, 0.9f * fsc } : new[] { 0f };
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 dir = fq * (Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward), side = Vector3.Cross(Vector3.up, dir);
                            foreach (float u in along)
                            {
                                Vector3 at = fc + dir * R + side * u; at.y = ThebesGen.HeightAt(at.x, at.z);
                                if (!OpenAt(at + dir * 0.9f)) continue;
                                spots.Add(new Spot { At = at, Face = -dir, Kind = Do.Drink }); drink++;
                            }
                        }
                        continue;
                    }
                    if (b == null || !b.kind.StartsWith("bench_")) continue;
                    float sc = b.tall / Mathf.Max(0.01f, ThebesProps.Tall(b.kind));
                    var q = Quaternion.Euler(0f, b.yaw, 0f);
                    Vector3 c = new Vector3(ThebesGen.WX(b.x), 0f, ThebesGen.WZ(b.y)), face = q * Vector3.forward;
                    if (b.kind != "bench_wood" && ((int)(b.x * 7f + b.y * 3f) & 1) == 1) face = -face; // (no back: either way)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 at = c + q * new Vector3(s * 0.48f * sc, 0f, 0f);
                        at.y = ThebesGen.HeightAt(at.x, at.z) + 0.02f;
                        bool used = false; foreach (var t in taken) if ((t - at).sqrMagnitude < 0.6f * 0.6f) { used = true; break; }
                        if (used || !OpenAt(at - face * 0.7f)) continue;
                        spots.Add(new Spot { At = at, Face = face, Kind = Do.Sit }); sit++;
                    }
                }
            foreach (var pre in new[] { "stall", "mstall", "astall" })
                for (int i = 0; i < 300; i++)
                {
                    if (!ThebesCity.Marks.TryGetValue(pre + i, out var kp)) { if (i > 20) break; continue; }
                    var fw = ThebesCity.Faces.TryGetValue(pre + i, out var ff) ? ff : Vector3.forward; fw.y = 0f; if (fw.sqrMagnitude < 0.01f) continue; fw.Normalize();
                    Vector3 side = Vector3.Cross(Vector3.up, fw);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 at = kp + fw * 1.75f + side * (s * 0.9f);
                        at.y = ThebesGen.HeightAt(at.x, at.z);
                        if (!OpenAt(at)) continue;
                        spots.Add(new Spot { At = at, Face = -fw, Kind = Do.Browse }); browse++;
                    }
                }
            if (ThebesCity.Marks.TryGetValue("altar", out var al))
            {
                var fw = ThebesCity.Faces.TryGetValue("altar", out var ff) ? ff : Vector3.right; fw.y = 0f; fw.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, fw);
                for (int s = -1; s <= 1; s++)
                {
                    Vector3 at = al + side * (s * 1.1f) - fw * (s == 0 ? 0f : 0.3f);
                    at.y = ThebesGen.HeightAt(at.x, at.z);
                    if (!OpenAt(at)) continue;
                    spots.Add(new Spot { At = at, Face = fw, Kind = Do.Pray }); pray++;
                }
            }
            Debug.Log($"[CROWD] places to do something: {sit} seats on benches, {browse} before stalls, {pray} at the altar, {drink} at the fountains");
        }

        bool PickSpot(Hero h, Vector3 from, Vector3 pp, bool onlyDrink = false)
        {
            ScanWalls(pp);
            Spot best = null; float bd = 9f * 9f;
            bool lean = UnityEngine.Random.value < 0.7f;   // (half the time a wall may do: else the walls, being many, would take all)
            foreach (var s in spots)
            {
                if (s.By != null || (onlyDrink && s.Kind != Do.Drink) || (s.Kind == Do.Lean && !lean)) continue;
                float d = (s.At - from).sqrMagnitude;
                if (d >= bd || (s.At - pp).sqrMagnitude < 1.5f * 1.5f || !Clear(from, StandAt(s))) continue;
                bd = d; best = s;
            }
            if (best == null)
            {
                if (lean) { bool any = false; foreach (var s in spots) if (s.Kind == Do.Lean && (s.At - from).sqrMagnitude < 81f) { any = true; break; } if (any) LeanNone++; }
                return false;
            }
            if (best.Kind == Do.Lean) LeanPicked++;
            h.S = best; best.By = h; h.There = false; h.Walked = 0f; h.StuckT = 0f; h.Last = from;
            return true;
        }

        /// <summary>Nothing but people between (he walks to a place straight, so it must be in sight: no wall, stall or cart).</summary>
        static readonly RaycastHit[] sightHits = new RaycastHit[16];
        static bool Clear(Vector3 a, Vector3 b)
        {
            a.y += 0.9f; b.y += 0.9f;
            Vector3 d = b - a; float len = d.magnitude; if (len < 0.3f) return true;
            int n = Physics.SphereCastNonAlloc(a, 0.25f, d / len, sightHits, len - 0.3f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (sightHits[i].collider.GetComponentInParent<Fighter>() == null) return false;
            return true;
        }

        Vector3 StandAt(Spot s) => s.Kind == Do.Sit ? s.At - s.Face * 0.7f : s.Kind == Do.Lean ? s.At + s.Face * 0.45f : s.At;

        /// <summary>On his way to it, or at it (seated, looking at the wares, praying), till his time there is up.</summary>
        void Doing(Hero h, Fighter f, ref Agent ag, Vector3 pp, float dt)
        {
            ag.State = 2; ag.Phase = 999f; ag.V = float2.zero;
            var s = h.S;
            if (!h.There)
            {
                if (f.State != FighterState.Idle) { f.Move(Vector3.zero); return; }
                Vector3 to = StandAt(s) - f.transform.position; to.y = 0f;
                h.Walked += dt;
                if (h.Walked > 14f || (StandAt(s) - pp).sqrMagnitude < 0.8f * 0.8f) { if (s.Kind == Do.Lean) LeanGaveUp++; Leave(h, ref ag, false); return; } // (held up, or the player stands there)
                if (to.magnitude > 0.35f)
                {
                    f.WalkMode = true; f.Move(to.normalized * Mathf.Clamp01(to.magnitude / 0.8f + 0.35f)); f.SetFacing(to);
                    // held up on the way (someone in it, a thing the sight missed): he gives it up after a second and a half
                    if (Stuck(h, f, dt)) { Unstuck++; if (s.Kind == Do.Lean) LeanGaveUp++; Leave(h, ref ag, false); }
                    return;
                }
                f.Move(Vector3.zero);
                h.There = true;
                bool ok = true;
                var pose = new Pose(s.At, Quaternion.LookRotation(s.Face));
                switch (s.Kind)
                {
                    case Do.Sit: ok = f.TryActivityAt(Fighter.ActChair, pose, StandAt(s), false); h.Busy = 15f + UnityEngine.Random.value * 30f; if (ok) Sat++; break;
                    case Do.Pray: ok = f.TryActivityAt(Fighter.ActPray, pose, s.At, false); h.Busy = 10f + UnityEngine.Random.value * 12f; if (ok) Prayed++; break;
                    case Do.Lean: ok = f.TryActivityAt(Fighter.ActLean, pose, StandAt(s), false); h.Busy = 18f + UnityEngine.Random.value * 30f; if (ok) Leaned++; else LeanRefused++; break;
                    case Do.Drink:
                        if (h.Jar != null && h.Jar.activeSelf)
                        {
                            // the jar set down by him on the ground, to his right, while he drinks
                            var po = f.GetComponentInChildren<HumanoidPoser>(); if (po != null) po.ShoulderLoad = null;
                            Vector3 jp = s.At + Vector3.Cross(Vector3.up, s.Face) * -0.55f - s.Face * 0.15f; jp.y = ThebesGen.HeightAt(jp.x, jp.z);
                            h.Jar.transform.SetPositionAndRotation(jp, Quaternion.LookRotation(s.Face));
                        }
                        ok = f.TryActivityAt(Fighter.ActDrink, pose, s.At, false); h.Busy = 6f + UnityEngine.Random.value * 8f; if (ok) Drank++; break;
                    default: f.SetFacing(s.Face); h.Busy = 5f + UnityEngine.Random.value * 9f; Browsed++; break;
                }
                if (!ok) Leave(h, ref ag, false);
                return;
            }
            h.Busy -= dt;
            if (s.Kind == Do.Browse) { f.Move(Vector3.zero); f.SetFacing(s.Face); }
            if (h.Busy > 0f) return;
            if (f.InActivity) f.StopActivity();   // (he gets up: his own pace)
            Leave(h, ref ag, false);
        }

        void Leave(Hero h, ref Agent ag, bool abort)
        {
            if (abort && h.F != null && h.F.InActivity) h.F.AbortActivity();
            if (h.Jar != null && h.Jar.activeSelf && h.F != null) { var po = h.F.GetComponentInChildren<HumanoidPoser>(); if (po != null) po.ShoulderLoad = h.Jar.transform; } // (the jar back on his shoulder)
            if (h.S != null) h.S.By = null;
            h.S = null; h.There = false; h.Roll = 6f + UnityEngine.Random.value * 6f;
            if (ag.State < 3) { ag.State = 1; ag.Phase = 0f; }
        }

        void Hand(float2 pl)
        {
            // let go of those gone far (or home for the night)
            foreach (var h in heroes)
            {
                if (h.Agent < 0) continue;
                var ag = agents[h.Agent];
                string why = h.Agent >= Sim || agents[h.Agent].Out == 0 ? "home" : h.F == null ? "gone" : !h.F.IsAlive ? "dead" : math.distance(ag.P, pl) > (h.S != null && h.There ? 40f : HeroOut) ? $"far {math.distance(ag.P, pl):0}" : null;
                if (why != null) { LastRelease = why; Released++; Release(h); }
            }
            // take on the nearest not yet taken
            var near = new List<(float d, int a)>();
            for (int a = 0; a < Sim; a++)
            {
                var ag = agents[a]; if (ag.Hero != 0 || ag.Out == 0) continue;
                float d = math.distance(ag.P, pl); if (d < HeroIn) near.Add((d, a));
            }
            LastNear = near.Count;
            if (near.Count == 0) return;
            near.Sort((x, y) => x.d.CompareTo(y.d));
            int taken = 0; foreach (var h in heroes) if (h.Agent >= 0) taken++;
            bool dear = false; // one body made or re-dressed a turn at most (each is some milliseconds)
            foreach (var (d, a) in near)
            {
                if (taken >= HeroCount) break;
                Hero free = null;
                foreach (var h in heroes) if (h.Agent < 0 && h.F != null && h.Look == agents[a].Look) { free = h; break; } // (the same clothes: nothing to make)
                if (free == null)
                {
                    if (dear) continue;
                    if (heroes.Count < PoolMax) { free = new Hero(); heroes.Add(free); }
                    else foreach (var h in heroes) if (h.Agent < 0) { free = h; break; }
                    if (free == null) continue;
                    dear = true;
                }
                Take(free, a); taken++;
            }
        }

        void Take(Hero h, int a)
        {
            var ag = agents[a];
            var app = lookApp[ag.Look % Looks];
            Vector3 at = World(ag);
            Vector3 fw = new Vector3(ag.V.x, 0f, -ag.V.y);
            Quaternion rot = fw.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fw) : Quaternion.Euler(0f, ag.Wander * Mathf.Rad2Deg, 0f);
            if (h.F == null)
            {
                h.F = CharacterFactory.Create(app.Femininity > 0.5f ? "Ciudadana" : "Ciudadano", app.Clone(), at, rot, 50, ArmorSet.Empty);
                h.F.Health.Unkillable = true; h.F.Harmless = true; h.F.Civilian = true;
                h.Look = ag.Look;
            }
            else
            {
                if (h.Look != ag.Look) { h.F.gameObject.SetActive(true); CharacterFactory.RebuildBody(h.F, app.Clone(), ArmorSet.Empty); h.Look = ag.Look; Rebuilt++; }
                h.F.DisplayName = app.Femininity > 0.5f ? "Ciudadana" : "Ciudadano";
                h.F.gameObject.SetActive(true);
                ThebesWatch.Place(h.F, at);
                h.F.transform.rotation = rot;
            }
            h.F.SetFacing(rot * Vector3.forward);
            // the jar on the shoulder, if he carries one
            var poser = h.F.GetComponentInChildren<HumanoidPoser>();
            if (Carrier(a) && h.Jar == null) h.Jar = MakeJar(h.F.transform);
            if (h.Jar != null) h.Jar.SetActive(Carrier(a));
            if (poser != null) poser.ShoulderLoad = Carrier(a) ? h.Jar.transform : null;
            h.Agent = a; h.Wave = UnityEngine.Random.Range(0f, 8f);
            ag.Hero = 1; agents[a] = ag;
        }

        void Release(Hero h)
        {
            if (h.S != null) { h.S.By = null; h.S = null; h.There = false; }
            if (h.Agent >= 0 && h.Agent < agents.Length)
            {
                var ag = agents[h.Agent];
                if (h.F != null) { Vector3 p = h.F.transform.position; ag.P = new float2(ThebesGen.PX(p.x), ThebesGen.PY(p.z)); ag.Y = p.y; }
                ag.Hero = 0; agents[h.Agent] = ag;
            }
            h.Agent = -1;
            if (h.F != null) { if (h.F.InActivity) h.F.AbortActivity(); h.F.Move(Vector3.zero); h.F.gameObject.SetActive(false); }
        }

        // ================================================================== drawing: baked bodies, instanced
        const int Looks = 16, OldFrom = 10, YoungFrom = 13, WalkFrames = 12, IdleFrames = 6, RunFrames = 10, RunAt = WalkFrames + IdleFrames, JarAt = RunAt + RunFrames, JarIdle = JarAt + WalkFrames, Frames = JarIdle + 1;
        /// <summary>Whether this man carries a water jar on his shoulder (one in six).</summary>
        public static bool Carrier(int a) => a % 6 == 3;
        static GameObject MakeJar(Transform parent)
        {
            var jar = ThebesProps.Build(parent, "jar_small", parent.position, 0.5f, 0f);
            foreach (var c in jar.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (var r in jar.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return jar;
        }
        float runCycleM = 2.4f, idleSecs = 4f;
        Mesh[,] bodies;               // look, moment
        Material bodyMat;             // one for all: each part's colour is in its vertices
        readonly List<Matrix4x4>[,] batch = new List<Matrix4x4>[Looks, Frames];
        float walkCycleM = 1.6f;
        NativeArray<float> lookWalk, lookRun, lookPace;
        /// <summary>For the tests: a whole one near the player who is old (or a child).</summary>
        public Fighter HeroOfAge(bool child)
        {
            foreach (var h in heroes)
                if (h.Agent >= 0 && h.F != null && h.F.gameObject.activeInHierarchy && h.S == null && (child ? h.Look >= YoungFrom : h.Look >= OldFrom && h.Look < YoungFrom)) return h.F;
            return null;
        }
        /// <summary>For the tests: how many of the out are old, how many children, and their strides.</summary>
        public string Ages()
        {
            int old = 0, young = 0, outN = 0;
            for (int a = 0; a < Sim; a++) { var ag = agents[a]; if (ag.Out == 0) continue; outN++; if (ag.Look >= YoungFrom) young++; else if (ag.Look >= OldFrom) old++; }
            return $"{outN} out: {old} old, {young} children; strides walking {lookWalk[0]:0.00} m (a man), {lookWalk[OldFrom]:0.00} (old), {lookWalk[YoungFrom]:0.00}..{lookWalk[Looks - 1]:0.00} (children)";
        }
        public float BakeMs { get; private set; }
        Mesh[] figures;
        Material figureMat;

        /// <summary>Ten of the city's people built as the game builds anyone, posed at moments of the walk and the idle,
        /// each moment baked into a mesh (a hundred and forty meshes; the bones go).</summary>
        void MakeBodies()
        {
            var walk = MotionLibrary.Get("walk_f"); var idle = MotionLibrary.Get("idle"); var run = MotionLibrary.Get("run_f") ?? walk;
            for (int l = 0; l < Looks; l++) for (int f = 0; f < Frames; f++) batch[l, f] = new List<Matrix4x4>(64);
            lookWalk = new NativeArray<float>(Looks, Allocator.Persistent); lookRun = new NativeArray<float>(Looks, Allocator.Persistent); lookPace = new NativeArray<float>(Looks, Allocator.Persistent);
            for (int l = 0; l < Looks; l++) { lookWalk[l] = walkCycleM; lookRun[l] = runCycleM; lookPace[l] = 1f; }
            if (walk == null || idle == null) { MakeFigures(); return; }
            float t0 = Time.realtimeSinceStartup;
            bodies = new Mesh[Looks, Frames];
            lookApp = new CharacterAppearance[Looks];
            var avg = new Dictionary<Texture, Color>();
            Color Tint(Material mat)
            {
                // the part's colour: the material's, times its texture's on average (at a distance the grain is lost)
                if (mat == null) return Color.white;
                Color c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                var tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") as Texture2D : null;
                if (tex != null)
                {
                    if (!avg.TryGetValue(tex, out var a))
                    {
                        a = Color.white;
                        try { var px = tex.GetPixels32(); double r = 0, g = 0, b = 0; foreach (var p in px) { r += p.r; g += p.g; b += p.b; } float k = 1f / (255f * Mathf.Max(1, px.Length)); a = new Color((float)r * k, (float)g * k, (float)b * k); }
                        catch { }
                        avg[tex] = a;
                    }
                    c *= a;
                }
                return c;
            }
            Color[] cloth = { new Color(0.8f, 0.76f, 0.66f), new Color(0.6f, 0.5f, 0.36f), new Color(0.5f, 0.56f, 0.6f), new Color(0.7f, 0.45f, 0.3f), new Color(0.75f, 0.7f, 0.5f),
                              new Color(0.45f, 0.5f, 0.35f), new Color(0.62f, 0.3f, 0.28f), new Color(0.85f, 0.82f, 0.76f), new Color(0.4f, 0.42f, 0.55f), new Color(0.66f, 0.58f, 0.4f) };
            for (int l = 0; l < Looks; l++)
            {
                var lr = new System.Random(7700 + l * 17);
                var look = CharacterAppearance.Random(lr, l % 3 == 2);
                look.Helmet = false; look.Outfit = 1; look.Shirt = 1 + l % 3; look.ClothOverride = cloth[l % cloth.Length];
                float pace = 1f;
                if (l >= OldFrom && l < YoungFrom)
                {
                    // the old: grey or white, bent, slower, in long plain wool; the men with long beards
                    look.HairColor = 4 + lr.Next(2); look.HairStyle = lr.Next(3) == 0 ? 0 : 1;
                    if (look.Femininity < 0.5f) look.Beard = 3;
                    look.Posture = 0.02f; look.ShoulderBack = 0.2f; look.Muscle = 0.2f; look.Fat = 0.3f + (float)lr.NextDouble() * 0.2f; look.Height = 0.3f;
                    look.Shirt = 3; look.ClothOverride = Color.Lerp(cloth[l % cloth.Length], new Color(0.45f, 0.42f, 0.38f), 0.5f);
                    pace = 0.78f;
                }
                else if (l >= YoungFrom)
                {
                    // the children: 1,15 to 1,4 m, light, quick
                    look.HeightOverride = 1.15f + (l - YoungFrom) * 0.12f;
                    look.Beard = 0; look.Muscle = 0.1f; look.Fat = 0.2f; look.HeadSize = 0.8f; look.Neck = 0.2f; look.Shoulders = 0.2f;
                    look.Shirt = 1; look.HairStyle = 1 + lr.Next(2);
                    pace = 0.92f;
                }
                lookApp[l] = look.Clone();
                lookApp[l].ClothOverride = look.ClothOverride;
                var root = new GameObject("crowd_bake");
                var body = new GameObject("Body").transform; body.SetParent(root.transform, false);
                var rig = HumanoidBuilder.Build(body, look, CharacterFactory.AmbientSky, CharacterFactory.AmbientGround, ArmorSet.Empty);
                var poser = root.AddComponent<HumanoidPoser>();
                poser.Init(rig);
                if (l == 0) { idleSecs = Mathf.Max(1f, idle.Duration); walkCycleM = Mathf.Max(0.5f, poser.StrideSpeed(walk) * walk.Duration); runCycleM = Mathf.Max(0.8f, poser.StrideSpeed(run) * run.Duration); }
                lookWalk[l] = Mathf.Max(0.4f, poser.StrideSpeed(walk) * walk.Duration); lookRun[l] = Mathf.Max(0.6f, poser.StrideSpeed(run) * run.Duration); lookPace[l] = pace;
                var smr = rig.Renderer;
                Matrix4x4 toRoot = smr.transform.localToWorldMatrix; // (the root stands at the world's origin)
                var src = smr.sharedMaterials;
                Color[] colours = null; int[] tris = null;
                var jar = MakeJar(root.transform);
                var jarMfs = jar.GetComponentsInChildren<MeshFilter>(true);
                for (int f = 0; f < Frames; f++)
                {
                    bool jf = f >= JarAt;
                    poser.ShoulderLoad = jf ? jar.transform : null;
                    if (f < WalkFrames) poser.PoseStill(walk, (float)f / WalkFrames);
                    else if (f < RunAt) poser.PoseStill(idle, (float)(f - WalkFrames) / IdleFrames);
                    else if (f < JarAt) poser.PoseStill(run, (float)(f - RunAt) / RunFrames);
                    else if (f < JarIdle) poser.PoseStill(walk, (float)(f - JarAt) / WalkFrames);
                    else poser.PoseStill(idle, 0f);
                    var m = new Mesh { name = $"crowd_body{l}_{f}" };
                    smr.BakeMesh(m, true);
                    var v = m.vertices; var n = m.normals;
                    for (int i = 0; i < v.Length; i++) { v[i] = toRoot.MultiplyPoint3x4(v[i]); if (i < n.Length) n[i] = toRoot.MultiplyVector(n[i]).normalized; }
                    m.vertices = v; if (n.Length == v.Length) m.normals = n;
                    if (colours == null)
                    {
                        // one submesh: the parts' colours into the vertices (the same for every moment of this look)
                        var vc = m.colors; colours = new Color[v.Length];
                        var all = new List<int>();
                        for (int sm = 0; sm < m.subMeshCount; sm++)
                        {
                            var t = m.GetTriangles(sm); Color c = Tint(sm < src.Length ? src[sm] : null);
                            foreach (int i in t) colours[i] = c;
                            all.AddRange(t);
                        }
                        tris = all.ToArray();
                    }
                    if (jf)
                    {
                        // the jar on his shoulder: its meshes added, coloured as its parts
                        var vl = new List<Vector3>(v); var nl = new List<Vector3>(n.Length == v.Length ? n : new Vector3[v.Length]); var cl = new List<Color>(colours); var tl = new List<int>(tris);
                        foreach (var mf in jarMfs)
                        {
                            var jm = mf.sharedMesh; if (jm == null) continue;
                            var r = mf.GetComponent<Renderer>(); Color tint = Tint(r != null ? r.sharedMaterial : null);
                            Matrix4x4 tm = mf.transform.localToWorldMatrix;
                            int b0 = vl.Count; var jv = jm.vertices; var jn = jm.normals; var jc = jm.colors;
                            for (int i = 0; i < jv.Length; i++)
                            {
                                vl.Add(tm.MultiplyPoint3x4(jv[i]));
                                nl.Add(i < jn.Length ? tm.MultiplyVector(jn[i]).normalized : Vector3.up);
                                cl.Add((i < jc.Length ? jc[i] : Color.white) * tint);
                            }
                            foreach (int t in jm.triangles) tl.Add(b0 + t);
                        }
                        m.Clear();
                        m.indexFormat = vl.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                        m.SetVertices(vl); m.SetNormals(nl); m.SetColors(cl); m.SetTriangles(tl, 0);
                    }
                    else
                    {
                        m.colors = colours;
                        m.subMeshCount = 1; m.SetTriangles(tris, 0);
                    }
                    m.RecalculateBounds();
                    m.UploadMeshData(true);
                    bodies[l, f] = m;
                }
                DestroyImmediate(root);
            }
            bodyMat = new Material(PS2Materials.LitShader) { name = "PS2_crowd_bodies", enableInstancing = true };
            bodyMat.SetTexture("_BaseMap", PS2Textures.White);
            bodyMat.SetColor("_BaseColor", Color.white);
            bodyMat.SetFloat("_LightingAmount", 1f);
            bodyMat.SetFloat("_FogAmount", 1f);
            bodyMat.SetFloat("_VertexAlbedo", 1f);
            bodyMat.SetFloat("_FadeByDistance", 1f);
            bodyMat.SetFloat("_Cull", 0f); // (both faces, as the whole characters: no hole where an arm twists the skin)
            BakeMs = (Time.realtimeSinceStartup - t0) * 1000f;
            Debug.Log($"[CROWD] bodies: {Looks} looks x {Frames} moments baked in {BakeMs:0} ms, {bodies[0, 0].vertexCount} vertices each, one material; a stride of {walkCycleM:0.00} m walking, {runCycleM:0.00} m running");
        }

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
            }
            figureMat = new Material(PS2Materials.LitShader) { name = "PS2_crowd", enableInstancing = true };
            figureMat.SetTexture("_BaseMap", PS2Textures.White);
            figureMat.SetColor("_BaseColor", Color.white);
            figureMat.SetFloat("_LightingAmount", 1f);
            figureMat.SetFloat("_FogAmount", 1f);
            figureMat.SetFloat("_VertexAlbedo", 1f);
            figureMat.SetFloat("_FadeByDistance", 1f);
        }

        /// <summary>Not drawn (still moved): to measure what drawing them costs.</summary>
        public bool Hidden;
        /// <summary>For the tests: no whole fighters (all of them drawn as bodies), to measure what the heroes cost.</summary>
        public bool NoHeroes;
        /// <summary>For the tests: the hour the crowd lives by, whatever the chapter's clock says.</summary>
        public float? HourOverride;

        void Draw()
        {
            var cam = Camera.main;
            if (cam == null || Hidden) { Drawn = 0; return; }
            if (bodies == null && figures == null) MakeFigures();
            for (int l = 0; l < Looks; l++) for (int f = 0; f < Frames; f++) batch[l, f].Clear();
            Vector3 c = cam.transform.position;
            // the camera jumped (the player put elsewhere, a cut): nobody saw a thing, all may change at once
            bool cut = (c - lastEye).sqrMagnitude > 25f * 25f; lastEye = c;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            int drawn = 0;
            for (int a = 0; a < Sim; a++)
            {
                var ag = agents[a];
                float wx = ThebesGen.WX(ag.P.x), wz = ThebesGen.WZ(ag.P.y);
                float dx = wx - c.x, dz = wz - c.z;
                bool seen = dx * dx + dz * dz < DrawRange * DrawRange && GeometryUtility.TestPlanesAABB(planes, new Bounds(new Vector3(wx, ag.Y + 0.9f, wz), new Vector3(0.6f, 1.9f, 0.6f)));
                // home for the night, or out again: only where nobody sees it happen
                byte want = (byte)(a < Active ? 1 : 0);
                if (ag.Out != want && (!seen || cut) && ag.Hero == 0) { ag.Out = want; agents[a] = ag; }
                if (!seen || ag.Out == 0 || ag.Hero != 0) continue;
                // facing where he goes (plan X east = world +x, plan Y south = world -z)
                Vector3 fwd = new Vector3(ag.V.x, 0f, -ag.V.y);
                Quaternion rot = fwd.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fwd) : Quaternion.Euler(0f, ag.Wander * Mathf.Rad2Deg, 0f);
                float sp = Mathf.Sqrt(ag.V.x * ag.V.x + ag.V.y * ag.V.y);
                int frame = bodies == null ? 0
                          : Carrier(a) ? (sp < 0.2f ? JarIdle : JarAt + (int)(ag.Anim * WalkFrames) % WalkFrames)   // (the jar: never runs with it)
                          : sp < 0.2f ? WalkFrames + (int)(Time.time * IdleFrames / idleSecs + a * 0.618f) % IdleFrames   // (each in his own time)
                          : ag.State == 3 && sp > RunFrom ? RunAt + (int)(ag.Anim * RunFrames) % RunFrames : (int)(ag.Anim * WalkFrames) % WalkFrames;
                batch[ag.Look % Looks, frame].Add(Matrix4x4.TRS(new Vector3(wx, ag.Y, wz), rot, Vector3.one));
                drawn++;
            }
            Drawn = drawn;
            while (Sim > Active && agents[Sim - 1].Out == 0 && agents[Sim - 1].Hero == 0) Sim--;
            if (Sim < Active)
            {
                for (int a = Sim; a < Active; a++) { var ag = agents[a]; ag.Out = (byte)(cut ? 1 : 0); ag.State = 0; agents[a] = ag; } // (out when unseen)
                Sim = Active;
            }
            for (int l = 0; l < Looks; l++)
                for (int f = 0; f < Frames; f++)
                {
                    var list = batch[l, f];
                    if (list.Count == 0) continue;
                    if (bodies == null) { Graphics.RenderMeshInstanced(new RenderParams(figureMat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }, figures[l], 0, list); continue; }
                    var mesh = bodies[l, f];
                    var rps = new RenderParams(bodyMat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false };
                    for (int k = 0; k < list.Count; k += 1023)
                        Graphics.RenderMeshInstanced(rps, mesh, 0, list, Mathf.Min(1023, list.Count - k), k);
                }
        }
    }
}
