using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using SK = Gladiator.Character.SomaSkeleton;

namespace Gladiator.Character
{
    /// <summary>
    /// The tunic's skirt as cloth, like the cloak: a tube of points from the waist to the hem, the top two rows pinned
    /// to the hips, the rest hanging. Verlet steps (Burst): gravity, the air against it, soft links round and down
    /// (it keeps its breadth, it folds down its length), the thighs, shins and seat keep it out; each point is drawn
    /// a little towards where the old skinned skirt would have put it (more near the belt, little at the hem) and
    /// never strays far from there, so it swings and lags and settles but does not tangle. The hem is the border's
    /// Greek key. Far from the camera it is not stepped: it simply rides on the legs as the skinned skirt did.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the poser has put the bones
    public class SkirtCloth : MonoBehaviour
    {
        /// <summary>What the builder leaves for the cloth: the rest shape in the body's space (rows from the top, each
        /// <see cref="Cols"/> points round), how each point was weighted, how shut-in it is.</summary>
        public class Data
        {
            public int Rows, Cols, Pinned = 2, Mat;
            public Vector3[] Rest;            // Rows * Cols
            public BW[] Weights;
            public float[] Occlusion;
            public Vector4[] Legs;            // the thighs as they are (the player's model): capsules, two ends each with its radius, left then right
            public float TrimV;               // how far v runs across the border (one row of its pattern)
        }

        /// <summary>Hips, left thigh, right thigh: the only bones the skirt was ever weighted to.</summary>
        static readonly int[] Bones3 = { SK.Hips, SK.LeftLeg, SK.RightLeg };
        const float Step = 1f / 90f;
        public const int FineCount = 8, MidCount = 16;

        HumanoidRig rig;
        Gladiator.Combat.Fighter fighter;
        Data d;
        int R, C, N;
        Matrix4x4[] bind = new Matrix4x4[3];
        Mesh mesh; Transform holder; MeshRenderer rend;
        int born;   // (its first frames it has not been drawn yet: not the same as out of view)
        float acc, idle; int tier; bool fresh = true;
        Vector3 lastHips, origin, lastFacing;
        JobHandle job; bool running;
        public int Steps { get; private set; }
        public static long Ticks;
        static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        static readonly System.Collections.Generic.List<SkirtCloth> all = new System.Collections.Generic.List<SkirtCloth>();
        static readonly System.Collections.Generic.List<SkirtCloth> pending = new System.Collections.Generic.List<SkirtCloth>();
        static int rankedFrame = -1;
        static float[] rankKey = new float[64]; static SkirtCloth[] rankOf = new SkirtCloth[64];

        NativeArray<float3> P, Prev, Rest, Verts, Norms;
        NativeArray<float4> W, Caps;           // per point: bone a, bone b, weight of b; capsules: (a, r), (b, 0)
        NativeArray<float> RA, RD, RS, RB, RX, Pull, Dev;
        NativeArray<float4x4> M0, M1;
        float sign;

        public static SkirtCloth Attach(HumanoidRig r, Data data, Material cloth, Material trim, Color sky, Color ground)
        {
            var c = r.gameObject.AddComponent<SkirtCloth>();
            c.Init(r, data, cloth, trim, sky, ground);
            return c;
        }

        void Init(HumanoidRig r, Data data, Material cloth, Material trim, Color sky, Color ground)
        {
            rig = r; d = data; R = d.Rows; C = d.Cols; N = R * C;
            fighter = GetComponentInParent<Gladiator.Combat.Fighter>();
            var bp = r.Renderer.sharedMesh.bindposes;
            for (int k = 0; k < 3; k++) bind[k] = bp[Bones3[k]];
            float sc = r.transform.lossyScale.x, S = r.Scale;

            // rest lengths (the body's space, at its scale)
            Vector3 X(int j, int i) => d.Rest[j * C + ((i % C) + C) % C] * sc;
            var ra = new float[N]; var rd = new float[N]; var rs = new float[N]; var rb = new float[N]; var rx = new float[N];
            for (int j = 0; j < R; j++)
                for (int i = 0; i < C; i++)
                {
                    int k = j * C + i;
                    ra[k] = Vector3.Distance(X(j, i), X(j, i + 1));
                    rx[k] = Vector3.Distance(X(j, i), X(j, i + 2));
                    if (j < R - 1) { rd[k] = Vector3.Distance(X(j, i), X(j + 1, i)); rs[k] = Vector3.Distance(X(j, i), X(j + 1, i + 1)); }
                    if (j < R - 2) rb[k] = Vector3.Distance(X(j, i), X(j + 2, i));
                }
            // how hard each row is drawn to the skinned shape, and how far it may stray from it: firm under the belt,
            // loose at the hem
            var pull = new float[R]; var dev = new float[R];
            float top = d.Rest[(d.Pinned - 1) * C].y, len = Mathf.Max(0.05f, top - d.Rest[(R - 1) * C].y);
            for (int j = 0; j < R; j++)
            {
                float t = Mathf.Clamp01((top - d.Rest[j * C].y) / len);
                pull[j] = Mathf.Lerp(0.3f, 0.025f, Mathf.Sqrt(t));
                dev[j] = (0.02f + 0.3f * t) * S * sc;
            }
            // the legs and the seat as capsules, each no fatter than leaves the rest shape outside it
            Vector3 J(int bone) => bp[bone].inverse.MultiplyPoint3x4(Vector3.zero) * sc;
            var M = r.Metrics;
            capBones = new[] { SK.LeftLeg, SK.LeftShin, SK.RightLeg, SK.RightShin, SK.LeftShin, SK.LeftFoot, SK.RightShin, SK.RightFoot, SK.LeftLeg, SK.RightLeg };
            float[] nominal = { M.ThighR * 1.02f, M.ThighR * 1.02f, M.CalfR * 1.05f, M.CalfR * 1.05f, M.ThighR * 1.15f };
            capR = new float[nominal.Length];
            for (int c = 0; c < nominal.Length; c++)
            {
                Vector3 a = J(capBones[c * 2]), b = J(capBones[c * 2 + 1]);
                float m = float.MaxValue;
                for (int k = d.Pinned * C; k < N; k++) m = Mathf.Min(m, DistSeg(d.Rest[k] * sc, a, b));
                capR[c] = Mathf.Max(0.02f * S * sc, Mathf.Min(nominal[c] * sc, m - 0.006f * S * sc));
            }
            if (d.Legs != null) { capR[0] = capR[1] = capR[4] = 0.01f * sc; legPad = 0.013f * S * sc; legScale = sc; }   // (its own thighs instead)

            Alloc(ra, rd, rs, rb, rx, pull, dev);

            // the mesh: the cloth down to the border, then the border (its own vertices: its own texture rows)
            int clothRows = R - 1, vc = (clothRows + 2) * (C + 1);
            var uv = new Vector2[vc]; var col = new Color[vc];
            var restN = RestNormals(sc);
            for (int j = 0; j < clothRows + 2; j++)
                for (int i = 0; i <= C; i++)
                {
                    bool border = j >= clothRows;
                    int row = border ? R - 2 + (j - clothRows) : j, k = row * C + i % C, v = j * (C + 1) + i;
                    uv[v] = border ? new Vector2(i / (float)C, (j - clothRows) * d.TrimV) : new Vector2(i / (float)C, row / (R - 1f));
                    col[v] = Color.Lerp(ground, sky, restN[k].y * 0.5f + 0.5f); col[v].a = d.Occlusion[k];
                }
            // which way round makes the faces look out
            Vector3 p0 = X(2, 0), p1 = X(2, 1), p2 = X(3, 0);
            Vector3 ctr = (X(2, 0) + X(2, C / 2)) * 0.5f;
            bool flip = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), p0 - ctr) < 0f;
            var t0 = new System.Collections.Generic.List<int>(); var t1 = new System.Collections.Generic.List<int>();
            for (int j = 0; j < clothRows + 1; j++)
            {
                if (j == clothRows - 1) continue;   // (between the cloth's last row and the border's first: no faces)
                var list = j < clothRows - 1 ? t0 : t1;
                for (int i = 0; i < C; i++)
                {
                    int a = j * (C + 1) + i, b = a + 1, c = a + C + 1, e = c + 1;
                    if (!flip) { list.Add(a); list.Add(b); list.Add(c); list.Add(b); list.Add(e); list.Add(c); }
                    else { list.Add(a); list.Add(c); list.Add(b); list.Add(b); list.Add(c); list.Add(e); }
                }
            }
            sign = 1f;
            {
                // the job's normal (round x down) should look out too
                Vector3 n = Vector3.Cross(X(2, 1) - X(2, C - 1), X(3, 0) - X(1, 0));
                if (Vector3.Dot(n, X(2, 0) - ctr) < 0f) sign = -1f;
            }
            mesh = new Mesh { name = "Skirt" };
            mesh.MarkDynamic();
            mesh.vertices = new Vector3[vc]; mesh.uv = uv; mesh.colors = col;
            mesh.subMeshCount = 2; mesh.SetTriangles(t0, 0); mesh.SetTriangles(t1, 1);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            var go = new GameObject("Skirt");
            holder = go.transform; holder.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterials = new[] { cloth, trim };
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; rend.receiveShadows = false;

            Matrices(M1); M0.CopyFrom(M1);
            fresh = true; acc = 0f; idle = 0f; born = Time.frameCount;
            lastHips = rig.Bones[SK.Hips].position;
            Kick(0, false, true);
            if (!all.Contains(this)) all.Add(this);
        }

        int[] capBones; float[] capR; float legPad, legScale = 1f;
        int LegCaps => d.Legs != null ? d.Legs.Length / 2 : 0;

        static float DistSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
            return Vector3.Distance(p, a + ab * t);
        }

        Vector3[] RestNormals(float sc)
        {
            var n = new Vector3[N];
            for (int j = 0; j < R; j++)
                for (int i = 0; i < C; i++)
                {
                    Vector3 c = Vector3.zero; for (int q = 0; q < C; q++) c += d.Rest[j * C + q]; c /= C;
                    Vector3 o = d.Rest[j * C + i] - c; o.y = 0f;
                    n[j * C + i] = o.sqrMagnitude > 1e-8f ? o.normalized : Vector3.forward;
                }
            return n;
        }

        void Alloc(float[] ra, float[] rd, float[] rs, float[] rb, float[] rx, float[] pull, float[] dev)
        {
            Free();
            P = new NativeArray<float3>(N, Allocator.Persistent); Prev = new NativeArray<float3>(N, Allocator.Persistent);
            Rest = new NativeArray<float3>(N, Allocator.Persistent);
            W = new NativeArray<float4>(N, Allocator.Persistent);
            for (int k = 0; k < N; k++)
            {
                Rest[k] = d.Rest[k];
                var w = d.Weights[k];
                W[k] = new float4(System.Array.IndexOf(Bones3, w.A), System.Array.IndexOf(Bones3, w.B), w.WB, 0f);
                if (W[k].x < 0f || W[k].y < 0f) W[k] = new float4(0f, 0f, 0f, 0f);   // (only those three: anything else rides on the hips)
            }
            RA = new NativeArray<float>(ra, Allocator.Persistent); RD = new NativeArray<float>(rd, Allocator.Persistent);
            RS = new NativeArray<float>(rs, Allocator.Persistent); RB = new NativeArray<float>(rb, Allocator.Persistent);
            RX = new NativeArray<float>(rx, Allocator.Persistent);
            Pull = new NativeArray<float>(pull, Allocator.Persistent); Dev = new NativeArray<float>(dev, Allocator.Persistent);
            M0 = new NativeArray<float4x4>(3, Allocator.Persistent); M1 = new NativeArray<float4x4>(3, Allocator.Persistent);
            Caps = new NativeArray<float4>((capR.Length + LegCaps) * 2, Allocator.Persistent);
            int vc = (R + 1) * (C + 1);
            Verts = new NativeArray<float3>(vc, Allocator.Persistent); Norms = new NativeArray<float3>(vc, Allocator.Persistent);
        }

        void Free()
        {
            if (running) { job.Complete(); running = false; }
            if (!P.IsCreated) return;
            P.Dispose(); Prev.Dispose(); Rest.Dispose(); W.Dispose(); RA.Dispose(); RD.Dispose(); RS.Dispose(); RB.Dispose(); RX.Dispose();
            Pull.Dispose(); Dev.Dispose(); M0.Dispose(); M1.Dispose(); Caps.Dispose(); Verts.Dispose(); Norms.Dispose();
        }

        void OnDestroy() { Free(); all.Remove(this); if (holder != null) Destroy(holder.gameObject); if (mesh != null) Destroy(mesh); }

        void Matrices(NativeArray<float4x4> m)
        {
            for (int k = 0; k < 3; k++) m[k] = rig.Bones[Bones3[k]].localToWorldMatrix * bind[k];
        }

        static void Rank()
        {
            rankedFrame = Time.frameCount;
            var cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
            int n = all.Count;
            if (rankKey.Length < n) { rankKey = new float[n * 2]; rankOf = new SkirtCloth[n * 2]; }
            for (int i = 0; i < n; i++) { rankOf[i] = all[i]; rankKey[i] = all[i].rig != null ? (all[i].rig.Bones[SK.Hips].position - eye).sqrMagnitude : 1e9f; }
            System.Array.Sort(rankKey, rankOf, 0, n);
            for (int i = 0; i < n; i++)
            {
                var c = rankOf[i]; float dd = Mathf.Sqrt(rankKey[i]);
                c.tier = c.rend != null && !c.rend.isVisible && dd > 4f && rankedFrame - c.born > 3 ? 3
                       : i < FineCount && dd < 20f ? 0 : i < FineCount + MidCount && dd < 35f ? 1 : 2;
                var cast = i < FineCount ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                if (c.rend != null && c.rend.shadowCastingMode != cast) c.rend.shadowCastingMode = cast;
                rankOf[i] = null;
            }
        }

        void LateUpdate()
        {
            if (rig == null || holder == null || !P.IsCreated) return;
            watch.Restart();
            if (rankedFrame != Time.frameCount) Rank();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            Vector3 hips = rig.Bones[SK.Hips].position;
            bool moved = (hips - lastHips).sqrMagnitude > 1.5f * 1.5f;
            lastHips = hips;
            // (turned round at once: the cloth would be left behind, on the wrong side of the legs)
            Vector3 facing = transform.forward;
            moved |= lastFacing != Vector3.zero && Vector3.Angle(facing, lastFacing) > 25f;
            lastFacing = facing;
            if (tier == 3)
            {
                // nobody sees it: not worked, only kept where he is (so it is seen again when he comes into view)
                idle += dt; acc = 0f;
                holder.SetPositionAndRotation(hips, Quaternion.identity);
                Ticks += watch.ElapsedTicks; return;
            }
            M0.CopyFrom(M1); Matrices(M1);
            bool reset = fresh || moved || idle > 0.4f;
            idle = 0f;
            if (tier == 2) { Kick(0, false, true); Ticks += watch.ElapsedTicks; return; }   // far: it rides on the legs
            float st = Step * (tier == 0 ? 1f : 2f);
            int most = tier == 0 ? 3 : 2;
            acc += dt;
            int n = Mathf.Min(most, (int)(acc / st));
            acc -= n * st; if (n == most) acc = Mathf.Min(acc, st);
            Kick(n, true, reset);
            Steps += n;
            Ticks += watch.ElapsedTicks;
        }

        void Kick(int steps, bool sim, bool reset)
        {
            var B = rig.Bones;
            for (int c = 0; c < capR.Length; c++)
            {
                Caps[c * 2] = new float4(B[capBones[c * 2]].position, capR[c]);
                Caps[c * 2 + 1] = new float4(B[capBones[c * 2 + 1]].position, capR[c]);
            }
            if (LegCaps > 0)
            {
                Matrix4x4 l = B[SK.LeftLeg].localToWorldMatrix * bind[1], r = B[SK.RightLeg].localToWorldMatrix * bind[2];
                for (int i = 0; i < d.Legs.Length; i++)
                    Caps[capR.Length * 2 + i] = new float4((i < d.Legs.Length / 2 ? l : r).MultiplyPoint3x4(d.Legs[i]), d.Legs[i].w * legScale + legPad);
            }
            bool down = fighter != null && fighter.Ragdolled;
            origin = B[SK.Hips].position;
            float floor = Mathf.Min(B[SK.LeftToeBase].position.y, B[SK.RightToeBase].position.y) - 0.03f;
            if (running) job.Complete();
            job = new SkirtJob
            {
                P = P, Prev = Prev, Rest = Rest, W = W, M0 = M0, M1 = M1, RA = RA, RD = RD, RS = RS, RB = RB, RX = RX,
                Pull = Pull, Dev = Dev, Caps = Caps, Firm = LegCaps > 0, Rows = R, Cols = C, Pinned = d.Pinned,
                Steps = sim ? steps : 0, Sim = sim, Reset = reset, Down = down, Passes = tier == 0 ? 4 : 3,
                H = Step * (tier == 0 ? 1f : 2f), Gravity = Physics.gravity, Floor = floor, Sign = sign,
                Origin = origin, Verts = Verts, Norms = Norms,
            }.Schedule();
            running = true; fresh = false;
            Runner.Ensure();
            pending.Add(this);
        }

        void Finish()
        {
            if (!running) return;
            job.Complete(); running = false;
            if (mesh == null || holder == null) return;
            mesh.SetVertices(Verts);
            mesh.SetNormals(Norms);
            holder.SetPositionAndRotation(origin, Quaternion.identity);
        }

        /// <summary>For the tests: how far the hem is from where the skinned skirt would have it, metres (mean, most).</summary>
        public Vector2 HemOffset()
        {
            if (!P.IsCreated) return Vector2.zero;
            if (running) { job.Complete(); running = false; }
            float sum = 0f, most = 0f;
            for (int i = 0; i < C; i++)
            {
                int k = (R - 1) * C + i;
                float4 w = W[k];
                float3 a = math.transform(M1[(int)w.x], Rest[k]), b = math.transform(M1[(int)w.y], Rest[k]);
                float m = math.distance(P[k], math.lerp(a, b, w.z));
                sum += m; most = Mathf.Max(most, m);
            }
            return new Vector2(sum / C, most);
        }

        [DefaultExecutionOrder(1001)]
        class Runner : MonoBehaviour
        {
            static Runner one;
            public static void Ensure()
            {
                if (one != null) return;
                var go = new GameObject("SkirtRunner") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                one = go.AddComponent<Runner>();
            }
            void LateUpdate()
            {
                if (pending.Count == 0) return;
                watch.Restart();
                JobHandle.ScheduleBatchedJobs();
                for (int i = 0; i < pending.Count; i++) if (pending[i] != null) pending[i].Finish();
                pending.Clear();
                Ticks += watch.ElapsedTicks;
            }
        }

        [BurstCompile]
        struct SkirtJob : IJob
        {
            public NativeArray<float3> P, Prev;
            [ReadOnly] public NativeArray<float3> Rest;
            [ReadOnly] public NativeArray<float4> W, Caps;
            [ReadOnly] public NativeArray<float4x4> M0, M1;
            [ReadOnly] public NativeArray<float> RA, RD, RS, RB, RX, Pull, Dev;
            public int Rows, Cols, Pinned, Steps, Passes;
            public bool Sim, Reset, Down, Firm;   // (Firm: out of the legs last of all, whatever draws it in)
            public float H, Floor, Sign;
            public float3 Gravity, Origin;
            [WriteOnly] public NativeArray<float3> Verts, Norms;

            int Id(int j, int i) => j * Cols + ((i % Cols) + Cols) % Cols;

            float3 Target(int k, float f)
            {
                float4 w = W[k]; int a = (int)w.x, b = (int)w.y;
                float3 p0 = math.lerp(math.transform(M0[a], Rest[k]), math.transform(M0[b], Rest[k]), w.z);
                float3 p1 = math.lerp(math.transform(M1[a], Rest[k]), math.transform(M1[b], Rest[k]), w.z);
                return math.lerp(p0, p1, f);
            }

            public void Execute()
            {
                int n = Rows * Cols;
                if (!Sim || Reset)
                    for (int k = 0; k < n; k++) { float3 t = Target(k, 1f); P[k] = t; Prev[k] = t; }
                if (Sim)
                {
                    float3 g = Gravity * (H * H);
                    var o = new NativeArray<float3>(n, Allocator.Temp);
                    for (int st = 0; st < Steps; st++)
                    {
                        float f = (st + 1f) / Steps;
                        for (int k = Pinned * Cols; k < n; k++)
                        {
                            float3 v = (P[k] - Prev[k]) / H;
                            // the air: against the cloth as it faces it, a little along it
                            float3 nr = Normal(k / Cols, k % Cols);
                            float3 drag = -nr * math.dot(v, nr) * 1.4f - v * 0.1f;
                            float3 nv = v * 0.995f + drag * H;
                            Prev[k] = P[k];
                            P[k] = P[k] + nv * H + g;
                        }
                        for (int k = 0; k < Pinned * Cols; k++) P[k] = Prev[k] = Target(k, f);
                        if (Firm)
                            for (int j = Pinned; j < Rows; j++)      // which way is out of the skirt, for each point
                            {
                                float3 mid = 0f; for (int i = 0; i < Cols; i++) { float3 t = Target(j * Cols + i, f); o[j * Cols + i] = t; mid += t / Cols; }
                                for (int i = 0; i < Cols; i++) { float3 u = o[j * Cols + i] - mid; u.y = 0f; o[j * Cols + i] = math.normalizesafe(u); }
                            }
                        for (int it = 0; it < Passes; it++)
                        {
                            for (int j = 0; j < Rows; j++)
                                for (int i = 0; i < Cols; i++)
                                {
                                    int k = j * Cols + i;
                                    Link(k, Id(j, i + 1), RA[k], 1f);
                                    Link(k, Id(j, i + 2), RX[k], 0.25f);              // (keeps its breadth round)
                                    if (j < Rows - 1) { Link(k, k + Cols, RD[k], 1f); Link(k, Id(j + 1, i + 1), RS[k], 0.4f); }
                                    if (j < Rows - 2) Link(k, k + 2 * Cols, RB[k], 0.08f);   // (folds easily down its length)
                                }
                            for (int c = 0; c < Caps.Length / 2; c++) Push(Caps[c * 2], Caps[c * 2 + 1], o);
                            for (int k = Pinned * Cols; k < n; k++)
                            {
                                int j = k / Cols;
                                float3 t = Target(k, f);
                                float3 q = P[k];
                                q += (t - q) * (Down ? 0.5f : Pull[j]);
                                float3 off = q - t; float m = math.length(off);
                                if (m > Dev[j]) q = t + off * (Dev[j] / m);
                                if (q.y < Floor) q.y = Floor;
                                P[k] = q;
                            }
                        }
                        if (Firm) for (int c = 0; c < Caps.Length / 2; c++) Push(Caps[c * 2], Caps[c * 2 + 1], o);
                    }
                }
                // the mesh: about the hips; the cloth's rows, then the border's two
                int clothRows = Rows - 1;
                for (int j = 0; j < clothRows + 2; j++)
                    for (int i = 0; i <= Cols; i++)
                    {
                        int row = j >= clothRows ? Rows - 2 + (j - clothRows) : j;
                        int k = Id(row, i), v = j * (Cols + 1) + i;
                        Verts[v] = P[k] - Origin;
                        Norms[v] = Normal(row, i);
                    }
            }

            float3 Normal(int j, int i)
            {
                float3 n = math.cross(P[Id(j, i + 1)] - P[Id(j, i - 1)], P[Id(math.min(Rows - 1, j + 1), i)] - P[Id(math.max(0, j - 1), i)]) * Sign;
                float m = math.length(n);
                return m > 1e-6f ? n / m : new float3(0f, 1f, 0f);
            }

            void Link(int a, int b, float rest, float k)
            {
                float3 d = P[b] - P[a];
                float len = math.length(d); if (len < 1e-5f) return;
                float e = (len - rest) / len * 0.5f * k;
                int pin = Pinned * Cols;
                bool fa = a < pin, fb = b < pin;
                if (fa && fb) return;
                if (fa) P[b] = P[b] - d * (e * 2f);
                else if (fb) P[a] = P[a] + d * (e * 2f);
                else { P[a] = P[a] + d * e; P[b] = P[b] - d * e; }
            }

            void Push(float4 ca, float4 cb, NativeArray<float3> o)
            {
                float3 a = ca.xyz, b = cb.xyz;
                float3 ab = b - a; float l2 = math.lengthsq(ab); if (l2 < 1e-8f) return;
                for (int k = Pinned * Cols; k < P.Length; k++)
                {
                    float3 ap = P[k] - a;
                    float t = math.saturate(math.dot(ap, ab) / l2);
                    float3 dd = ap - ab * t;
                    float m = math.lengthsq(dd);
                    float r = math.lerp(ca.w, cb.w, t);
                    if (m >= r * r || m < 1e-10f) continue;
                    if (Firm)
                    {
                        // out of the leg on the skirt's outer side, not to whichever side is nearer: the cloth lies over
                        // the thigh that comes forward, it does not part round it
                        float3 u = o[k] - ab * (math.dot(o[k], ab) / l2); float ul = math.length(u);
                        if (ul > 0.6f)   // (a thigh raised level: it lies on top as it falls)
                        {
                            u /= ul; float du = math.dot(dd, u);
                            P[k] = P[k] + u * (math.sqrt(du * du - m + r * r) - du);
                            continue;
                        }
                    }
                    P[k] = P[k] + dd * (r / math.sqrt(m) - 1f);
                }
            }
        }
    }
}
