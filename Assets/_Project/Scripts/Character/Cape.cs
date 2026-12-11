using Gladiator.PS2Style;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using SK = Gladiator.Character.SomaSkeleton;

namespace Gladiator.Character
{
    /// <summary>
    /// The Spartan's red cloak, down to the ankles: a small cloth (a grid of points pinned across the back of the
    /// shoulders) that falls, swings and is pushed aside by the body and the legs. Verlet steps at a fixed rate,
    /// a few passes over the links, then the points are put out of the body's capsules (back, hips, thighs, shins).
    /// Two-sided, one material, its mesh kept around his chest (the distance fade goes by where the object is). Far from the
    /// camera it steps less often and more coarsely.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the poser has put the bones
    public class Cape : MonoBehaviour
    {
        const int W = 9, H = 16, H_ = H;    // points across, points down
        const float Step = 1f / 90f;

        HumanoidRig rig;
        Transform chest, body;
        Vector3[] anchor;                   // the top row, in the chest's space
        Vector3[] p, prev;
        float[] restAcross, restDown, restShear, restBend, restBendX;
        Mesh mesh; Transform holder;
        Vector3[] verts; Color tint;
        float acc, s, phase, rowDrop;
        Vector3 lastTop;
        public int Steps { get; private set; }
        /// <summary>For the tests: what all the cloaks have cost, in stopwatch ticks.</summary>
        public static long Ticks;
        static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        Vector3 origin;

        /// <summary>Puts a cloak on him (or takes it off) as the look says; called whenever his body is built.</summary>
        public static void Sync(GameObject fighter, CharacterAppearance look, HumanoidRig rig)
        {
            var c = fighter.GetComponent<Cape>();
            if (look == null || look.Cape <= 0 || rig == null) { if (c != null) { c.Drop(); Destroy(c); } return; }
            if (c == null) c = fighter.AddComponent<Cape>();
            c.Init(rig, look.CapeTint);
        }

        void Drop() { if (holder != null) Destroy(holder.gameObject); if (mesh != null) Destroy(mesh); holder = null; mesh = null; }
        void OnDestroy() { Drop(); Free(); }

        public void Init(HumanoidRig r, Color color)
        {
            Drop();
            rig = r; tint = color; s = r.Scale; phase = UnityEngine.Random.value * 10f;
            var B = r.Bones;
            chest = B[SK.Chest]; body = r.transform;
            // the top: across the back of the shoulders, a little over them at the ends (the cloak is pinned there)
            Vector3 fwd = body.forward, up = body.up;
            Vector3 L = B[SK.LeftArm].position, R = B[SK.RightArm].position;
            anchor = new Vector3[W];
            for (int i = 0; i < W; i++)
            {
                float u = i / (W - 1f), m = Mathf.Abs(u - 0.5f) * 2f;   // 0 in the middle, 1 at a shoulder
                Vector3 a = Vector3.LerpUnclamped(L, R, Mathf.Lerp(-0.1f, 1.1f, u))
                          - fwd * (0.1f * s * (1f - m * m * 0.75f))          // round the back, over the shoulder caps
                          + up * (0.05f * s * (0.4f + m * 0.6f));          // up over the shoulders at the ends
                anchor[i] = chest.InverseTransformPoint(a);
            }
            p = new Vector3[W * H]; prev = new Vector3[W * H];
            Lay();
            rowDrop = 0f; for (int i = 0; i < W; i++) rowDrop += (p[i].y - p[(H - 1) * W + i].y) / (H - 1f); rowDrop *= 0.7f / W;   // (it can rise to some forty-five degrees off the plumb, no more)
            restAcross = new float[W * H]; restDown = new float[W * H]; restShear = new float[W * H]; restBend = new float[W * H]; restBendX = new float[W * H];
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int k = j * W + i;
                    if (i < W - 1) restAcross[k] = Vector3.Distance(p[k], p[k + 1]);
                    if (j < H - 1) restDown[k] = Vector3.Distance(p[k], p[k + W]);
                    if (i < W - 1 && j < H - 1) restShear[k] = Vector3.Distance(p[k], p[k + W + 1]);
                    if (j < H - 2) restBend[k] = Vector3.Distance(p[k], p[k + 2 * W]);
                    if (i < W - 2) restBendX[k] = Vector3.Distance(p[k], p[k + 2]);
                }
            Alloc();
            // the mesh: both sides
            mesh = new Mesh { name = "Cape" };
            mesh.MarkDynamic();
            verts = new Vector3[W * H * 2];
            var uv = new Vector2[verts.Length]; var col = new Color[verts.Length];
            Color amb = Color.Lerp(CharacterAppearanceAmbient.Ground, CharacterAppearanceAmbient.Sky, 0.62f);
            for (int k = 0; k < W * H; k++) { uv[k] = uv[k + W * H] = new Vector2((k % W) / (W - 1f) * 2f, (k / W) / (H - 1f) * 4f); col[k] = col[k + W * H] = amb; }
            var tri = new int[(W - 1) * (H - 1) * 12]; int t = 0;
            for (int j = 0; j < H - 1; j++)
                for (int i = 0; i < W - 1; i++)
                {
                    int a = j * W + i, b = a + 1, c = a + W, d = c + 1, o = W * H;
                    tri[t++] = a; tri[t++] = c; tri[t++] = b; tri[t++] = b; tri[t++] = c; tri[t++] = d;
                    tri[t++] = a + o; tri[t++] = b + o; tri[t++] = c + o; tri[t++] = b + o; tri[t++] = d + o; tri[t++] = c + o;
                }
            Fill();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Cape");
            holder = go.transform; holder.SetParent(transform, false);
            holder.SetPositionAndRotation(origin, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = PS2Materials.Person(PS2Materials.Get("cape_" + ColorUtility.ToHtmlStringRGB(tint), PS2Textures.Cloth, tint));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; mr.receiveShadows = false;
            lastTop = chest.position; acc = 0f;
        }

        /// <summary>Hanging still behind him, from the pins down to his ankles, a little wider below.</summary>
        void Lay()
        {
            var B = rig.Bones;
            Vector3 fwd = body.forward, up = body.up;
            float topY = Vector3.Dot(chest.TransformPoint(anchor[W / 2]), up);
            float footY = Vector3.Dot((B[SK.LeftFoot].position + B[SK.RightFoot].position) * 0.5f, up) + 0.035f * s;
            float len = Mathf.Max(0.5f, topY - footY);
            Vector3 mid = chest.TransformPoint(anchor[W / 2]);
            for (int j = 0; j < H; j++)
            {
                float t = j / (H - 1f);
                for (int i = 0; i < W; i++)
                {
                    Vector3 a = chest.TransformPoint(anchor[i]);
                    Vector3 side = a - mid; side -= up * Vector3.Dot(side, up);
                    // past the shoulder blades it falls clear of the back and the seat, a hand's breadth behind
                    float back = 0.11f * s * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f));
                    Vector3 q = a - up * (len * t) + side * (0.55f * t) - fwd * back;
                    p[j * W + i] = prev[j * W + i] = q;
                }
            }
        }

        void LateUpdate()
        {
            if (rig == null || chest == null) { if (rig == null) { Drop(); Destroy(this); } return; }
            watch.Restart();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if ((chest.position - lastTop).sqrMagnitude > 1.5f * 1.5f) { Lay(); Load(); }   // put somewhere else: hang again at once
            lastTop = chest.position;
            var cam = Camera.main;
            float far = cam != null ? (cam.transform.position - chest.position).magnitude : 0f;
            bool coarse = far > 35f;
            float st = coarse ? Step * 3f : Step;
            acc += dt;
            int n = Mathf.Min(4, (int)(acc / st));
            acc -= n * st; if (n == 4) acc = 0f;
            for (int i = 0; i < W; i++) { aFrom[i] = aTo[i]; aTo[i] = chest.TransformPoint(anchor[i]); }
            if (n > 0)
            {
                var B = rig.Bones; float c = 0.025f * s;
                void Cap(int i, int x, int y, float r) { caps[i * 2] = new float4(B[x].position, r * s + c); caps[i * 2 + 1] = new float4(B[y].position, 0f); }
                Cap(0, SK.Spine2, SK.Neck1, 0.13f); Cap(1, SK.Hips, SK.Spine2, 0.155f);
                Cap(2, SK.LeftLeg, SK.LeftShin, 0.095f); Cap(3, SK.RightLeg, SK.RightShin, 0.095f);
                Cap(4, SK.LeftShin, SK.LeftFoot, 0.065f); Cap(5, SK.RightShin, SK.RightFoot, 0.065f);
                float wind = Mathf.Sin(Time.time * 0.7f + phase) * 0.4f + 0.2f;
                new ClothJob
                {
                    P = P, Prev = Prev, RA = RA, RD = RD, RS = RS, RB = RB, RX = RX, From = aFrom, To = aTo, Caps = caps,
                    Floor = Mathf.Min(B[SK.LeftToeBase].position.y, B[SK.RightToeBase].position.y) - 0.02f,
                    Drop = rowDrop, Fwd = Flat(body.forward), Top = B[SK.Chest].position, Low = B[SK.Hips].position, Margin = 0.04f * s,
                    Gravity = Physics.gravity, Wind = new float3(0.6f, 0f, 0.35f) * wind, H = st, Steps = n, Passes = coarse ? 2 : 5,
                }.Run();
                for (int k = 0; k < p.Length; k++) p[k] = P[k];
            }
            Steps += n;
            Fill();
            mesh.vertices = verts;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            holder.SetPositionAndRotation(origin, Quaternion.identity);
            Ticks += watch.ElapsedTicks;
        }

        static float3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? (float3)v.normalized : new float3(0f, 0f, 1f); }
        NativeArray<float3> P, Prev, aFrom, aTo; NativeArray<float> RA, RD, RS, RB, RX; NativeArray<float4> caps;

        void Alloc()
        {
            Free();
            P = new NativeArray<float3>(W * H, Allocator.Persistent); Prev = new NativeArray<float3>(W * H, Allocator.Persistent);
            aFrom = new NativeArray<float3>(W, Allocator.Persistent); aTo = new NativeArray<float3>(W, Allocator.Persistent);
            RA = new NativeArray<float>(restAcross, Allocator.Persistent); RD = new NativeArray<float>(restDown, Allocator.Persistent);
            RS = new NativeArray<float>(restShear, Allocator.Persistent); RB = new NativeArray<float>(restBend, Allocator.Persistent); RX = new NativeArray<float>(restBendX, Allocator.Persistent);
            caps = new NativeArray<float4>(12, Allocator.Persistent);
            Load();
        }
        void Load()
        {
            if (!P.IsCreated) return;
            for (int k = 0; k < p.Length; k++) { P[k] = p[k]; Prev[k] = prev[k]; }
            for (int i = 0; i < W; i++) aFrom[i] = aTo[i] = p[i];
        }
        void Free()
        {
            if (P.IsCreated) { P.Dispose(); Prev.Dispose(); aFrom.Dispose(); aTo.Dispose(); RA.Dispose(); RD.Dispose(); RS.Dispose(); RB.Dispose(); RX.Dispose(); caps.Dispose(); }
        }

        /// <summary>The cloth's steps (Burst): Verlet, the links a few times over, out of the body's capsules, above the ground.
        /// The pinned row goes from where the pins were last frame to where they are now, step by step.</summary>
        [BurstCompile]
        struct ClothJob : IJob
        {
            public NativeArray<float3> P, Prev;
            [ReadOnly] public NativeArray<float> RA, RD, RS, RB, RX;
            [ReadOnly] public NativeArray<float3> From, To;
            [ReadOnly] public NativeArray<float4> Caps;
            public float Floor, H; public float3 Gravity, Wind; public int Steps, Passes;
            public float3 Fwd, Top, Low; public float Margin;   // it stays behind him: never past his back's plane
            public float Drop;                                  // and heavy: each row at least this much under the one above

            public void Execute()
            {
                float3 g = Gravity * (H * H), w = Wind * (H * H * 2f);
                for (int st = 0; st < Steps; st++)
                {
                    float f = (st + 1f) / Steps;
                    for (int k = W; k < P.Length; k++)
                    {
                        float3 v = (P[k] - Prev[k]) * 0.996f;   // (heavy wool: it keeps going with him, the air holds it back little)
                        Prev[k] = P[k];
                        P[k] = P[k] + v + g + w;
                    }
                    for (int i = 0; i < W; i++) P[i] = Prev[i] = math.lerp(From[i], To[i], f);
                    for (int it = 0; it < Passes; it++)
                    {
                        for (int j = 0; j < H_; j++)
                            for (int i = 0; i < W; i++)
                            {
                                int k = j * W + i;
                                if (i < W - 1) Link(k, k + 1, RA[k], 1f);
                                if (j < H_ - 1) Link(k, k + W, RD[k], 1f);
                                if (i < W - 1 && j < H_ - 1) { Link(k, k + W + 1, RS[k], 0.5f); Link(k + 1, k + W, RS[k], 0.5f); }
                                if (j < H_ - 2) Link(k, k + 2 * W, RB[k], 0.3f);
                                if (i < W - 2) Link(k, k + 2, RX[k], 0.35f);   // (it keeps its breadth: no twisting into a ribbon)
                            }
                        for (int c = 0; c < 6; c++) Push(Caps[c * 2].xyz, Caps[c * 2 + 1].xyz, Caps[c * 2].w);
                        for (int k = W; k < P.Length; k++)
                        {
                            var q = P[k];
                            if (q.y < Floor) q.y = Floor;
                            float topY = 0f; for (int i = 0; i < W; i++) topY += P[i].y; topY /= W;
                            float maxY = topY - (k / W) * Drop;
                            if (q.y > maxY) q.y = maxY;
                            float over = math.dot(q - (k < W * 5 ? Top : Low), Fwd) - Margin;
                            if (over > 0f) q -= Fwd * over;
                            P[k] = q;
                        }
                    }
                }
            }

            void Link(int a, int b, float rest, float k)
            {
                float3 d = P[b] - P[a];
                float len = math.length(d); if (len < 1e-5f) return;
                float e = (len - rest) / len * 0.5f * k;
                if (a < W) P[b] = P[b] - d * (e * 2f);          // the pinned row does not give
                else if (b < W) P[a] = P[a] + d * (e * 2f);
                else { P[a] = P[a] + d * e; P[b] = P[b] - d * e; }
            }

            void Push(float3 a, float3 b, float r)
            {
                float3 ab = b - a; float l2 = math.lengthsq(ab); if (l2 < 1e-6f) return;
                float r2 = r * r;
                for (int k = W; k < P.Length; k++)
                {
                    float3 ap = P[k] - a;
                    float t = math.saturate(math.dot(ap, ab) / l2);
                    float3 d = ap - ab * t;
                    float m = math.lengthsq(d);
                    if (m >= r2 || m < 1e-8f) continue;
                    P[k] = P[k] + d * (r / math.sqrt(m) - 1f);
                }
            }
        }

        void Fill()
        {
            int n = W * H;
            origin = chest.position;
            for (int k = 0; k < n; k++) verts[k] = verts[k + n] = p[k] - origin;
        }
    }

    /// <summary>The ambient the bodies are baked with (the cape's vertex light).</summary>
    static class CharacterAppearanceAmbient
    {
        public static Color Sky => new Color(0.5f, 0.48f, 0.52f);
        public static Color Ground => new Color(0.34f, 0.26f, 0.18f);
    }
}
