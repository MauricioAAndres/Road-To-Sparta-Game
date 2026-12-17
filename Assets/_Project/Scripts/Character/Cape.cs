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
    /// The Spartan's red cloak, down to the ankles: a cloth 11 points across. Its top lies on him: rows of
    /// points fixed on the surface of his body (tunic, breastplate, whatever he wears), from round the base of the neck out over
    /// the shoulders, and moved with it; the cloth hangs free from the last of them, 19 rows down.
    /// Verlet steps at 90 a second (Burst): gravity, the air against each bit of cloth as it faces it (it billows and
    /// slows edge-on, not all alike), a breeze that gusts; then soft links (it folds, it does not stand like a board),
    /// and the body's shapes keep it out: back, hips, thighs, shins, the arms (a swing of the sword pushes it), the
    /// shield as a disc when slung on his back. It never comes round in front of him and does not rise much past the level; fallen (the
    /// ragdoll) both give way and it lies on the ground. It hangs in soft pleats to begin with. Two-sided, one
    /// material, its mesh kept around his chest (the distance fade goes by where the object is). Far from the camera
    /// it steps less often and more coarsely (12 m and 35 m).
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the poser has put the bones
    public class Cape : MonoBehaviour
    {
        const int W = 11, Y = 4, H = Y + 19, H_ = H;   // points across; rows lying on the shoulders, rows in all
        const float Step = 1f / 90f;
        const int Caps = 10;

        HumanoidRig rig;
        Gladiator.Combat.Fighter fighter;
        Transform chest, body;
        // the rows on the shoulders: where each point is on the body as built, and the bones it goes with
        Vector3[] pinAt; BoneWeight[] pinBw; Matrix4x4[] bind; int[] pinBones; readonly Matrix4x4[] pinM = new Matrix4x4[SK.Count];
        readonly Vector3[] pins = new Vector3[W * Y];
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
        MeshRenderer rend;
        int tier; float idle;                // how finely it is stepped this frame (3: not seen, not stepped); how long not stepped
        JobHandle job; bool running;
        static readonly System.Collections.Generic.List<Cape> all = new System.Collections.Generic.List<Cape>();
        static readonly System.Collections.Generic.List<Cape> pending = new System.Collections.Generic.List<Cape>();
        static int rankedFrame = -1;
        static float[] rankKey = new float[64]; static Cape[] rankOf = new Cape[64];
        /// <summary>Cloaks stepped in full (the nearest to the camera), then coarser ones; the rest the coarsest.</summary>
        public const int FineCount = 6, MidCount = 18;
        // the shield, as a disc in its pivot's space (worked out once from its meshes)
        Transform shieldPivot; Vector3 shieldC, shieldN; float shieldR;

        /// <summary>Puts a cloak on him (or takes it off) as the look says; called whenever his body is built.</summary>
        public static void Sync(GameObject fighter, CharacterAppearance look, HumanoidRig rig)
        {
            var c = fighter.GetComponent<Cape>();
            if (look == null || look.Cape <= 0 || rig == null) { if (c != null) { c.Drop(); Destroy(c); } return; }
            if (c == null) c = fighter.AddComponent<Cape>();
            c.Init(rig, look.CapeTint);
        }

        void Drop() { if (holder != null) Destroy(holder.gameObject); if (mesh != null) Destroy(mesh); holder = null; mesh = null; }
        void OnDestroy() { Drop(); Free(); all.Remove(this); }

        public void Init(HumanoidRig r, Color color)
        {
            Drop();
            rig = r; tint = color; s = r.Scale; phase = UnityEngine.Random.value * 10f;
            fighter = GetComponent<Gladiator.Combat.Fighter>();
            chest = r.Bones[SK.Chest]; body = r.transform;
            Pin();
            p = new Vector3[W * H]; prev = new Vector3[W * H];
            Lay(true);
            // it can rise to some fifty-five degrees off the plumb, no more (a row at least this much under the one above)
            rowDrop = 0f; for (int i = 0; i < W; i++) rowDrop += (p[(Y - 1) * W + i].y - p[(H - 1) * W + i].y) / (H - Y); rowDrop *= 0.55f / W;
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
            Lay(false);   // (the pleats are in the rest lengths: it hangs from the start as it will settle)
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
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5f);   // (it never leaves this: no need to work it out each frame)
            var go = new GameObject("Cape");
            holder = go.transform; holder.SetParent(transform, false);
            holder.SetPositionAndRotation(origin, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = rend = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = PS2Materials.Person(PS2Materials.Get("cape_" + ColorUtility.ToHtmlStringRGB(tint), PS2Textures.Cloth, tint));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; mr.receiveShadows = false;
            lastTop = chest.position; acc = 0f; idle = 0f;
            if (!all.Contains(this)) all.Add(this);
        }

        /// <summary>Once a frame: the cloaks by distance from the camera. The nearest few in full, the next ones coarser,
        /// the rest the coarsest; one nobody sees is not stepped at all (it rides on him as it was).</summary>
        static void Rank()
        {
            rankedFrame = UnityEngine.Time.frameCount;
            var cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
            int n = all.Count;
            if (rankKey.Length < n) { rankKey = new float[n * 2]; rankOf = new Cape[n * 2]; }
            for (int i = 0; i < n; i++) { rankOf[i] = all[i]; rankKey[i] = all[i].chest != null ? (all[i].chest.position - eye).sqrMagnitude : 1e9f; }
            System.Array.Sort(rankKey, rankOf, 0, n);
            for (int i = 0; i < n; i++)
            {
                var c = rankOf[i]; float d = Mathf.Sqrt(rankKey[i]);
                c.tier = c.rend != null && !c.rend.isVisible && d > 4f ? 3
                       : i < FineCount && d < 20f ? 0 : i < FineCount + MidCount && d < 35f ? 1 : 2;
                // only the nearest cast a shadow of their own (in a line of seventy the rest are lost in the others')
                var cast = i < FineCount ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                if (c.rend != null && c.rend.shadowCastingMode != cast) c.rend.shadowCastingMode = cast;
                rankOf[i] = null;
            }
        }

        /// <summary>Finds where the cloak's top lies: each point set down on the body's own surface, from outside, as it
        /// is dressed, and bound to the bones that move it there.</summary>
        void Pin()
        {
            var m = rig.Renderer.sharedMesh; bind = m.bindposes;
            var v = m.vertices; var bw = m.boneWeights; var tri = m.triangles;
            var M = rig.Metrics; Vector3 neck = M.Joints[SK.Neck1], arm = M.Joints[SK.LeftArm];
            float left = Mathf.Sign(arm.x), half = Mathf.Abs(arm.x), low = M.ArmY - 0.2f * s;
            // only what is round the shoulders (and never the head: a helmet hangs over them)
            var near = new System.Collections.Generic.List<int>(2048);
            for (int t = 0; t < tri.Length; t += 3)
            {
                Vector3 a = v[tri[t]];
                if (a.y < low || Mathf.Abs(a.x) > half * 1.4f) continue;
                int b = bw[tri[t]].boneIndex0;
                if (b == SK.Head || b == SK.Jaw || b == SK.Neck2) continue;
                near.Add(t);
            }
            pinAt = new Vector3[W * Y]; pinBw = new BoneWeight[W * Y];
            var used = new bool[SK.Count]; var sum = new float[SK.Count];
            for (int j = 0; j < Y; j++)
                for (int i = 0; i < W; i++)
                {
                    float u = i / (W - 1f) * 2f - 1f, e = Mathf.Abs(u), k = j / (Y - 1f), ee = e * e * (3f - 2f * e);   // -1 its left shoulder, 0 the spine, 1 the right
                    float th = u * 100f * Mathf.Deg2Rad, r = M.NeckR + 0.02f * s;
                    // from round the base of the neck ...
                    var n0 = new Vector3(-left * Mathf.Sin(th) * r, neck.y + 0.01f * s, neck.z - Mathf.Cos(th) * r);
                    var d0 = new Vector3(-left * Mathf.Sin(th) * 0.4f, 1f, -0.7f * Mathf.Cos(th));
                    // ... out to the caps of the shoulders, and at the spine a little way down the back
                    var n1 = new Vector3(-left * u * half * 0.98f, M.ArmY + Mathf.Lerp(-0.04f, 0.05f, ee) * s, arm.z + Mathf.Lerp(-0.1f, -0.03f, ee) * s);
                    var d1 = new Vector3(0f, Mathf.Lerp(0.2f, 1f, ee), Mathf.Lerp(-1f, -0.6f, ee));
                    Vector3 q = Vector3.Lerp(n0, n1, k), dir = Vector3.Lerp(d0.normalized, d1.normalized, k).normalized;
                    float from = Mathf.Lerp(0.07f, 0.16f, k) * s, best = from + 0.14f * s; int hit = -1; float hu = 0f, hv = 0f;
                    Vector3 o = q + dir * from;
                    foreach (int t in near)
                    {
                        Vector3 a = v[tri[t]], ab = v[tri[t + 1]] - a, ac = v[tri[t + 2]] - a;
                        Vector3 pv = Vector3.Cross(-dir, ac); float det = Vector3.Dot(ab, pv);
                        if (Mathf.Abs(det) < 1e-12f) continue;
                        Vector3 tv = o - a; float bu = Vector3.Dot(tv, pv) / det; if (bu < 0f || bu > 1f) continue;
                        Vector3 qv = Vector3.Cross(tv, ab); float bv = Vector3.Dot(-dir, qv) / det; if (bv < 0f || bu + bv > 1f) continue;
                        float at = Vector3.Dot(ac, qv) / det;
                        if (at >= 0f && at < best) { best = at; hit = t; hu = bu; hv = bv; }
                    }
                    int p_ = j * W + i;
                    pinAt[p_] = (hit >= 0 ? o - dir * best : q) + dir * ((0.014f + 0.022f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((e - 0.15f) / 0.95f)) * Mathf.Clamp01(k * 1.5f)) * s);   // (more over the roots of the arms: drawn back, they stand up under it)
                    System.Array.Clear(sum, 0, sum.Length);
                    if (hit < 0) sum[SK.Chest] = 1f;
                    else for (int c = 0; c < 3; c++)
                    {
                        var w = bw[tri[hit + c]]; float f = c == 0 ? 1f - hu - hv : c == 1 ? hu : hv;
                        sum[w.boneIndex0] += w.weight0 * f; sum[w.boneIndex1] += w.weight1 * f; sum[w.boneIndex2] += w.weight2 * f; sum[w.boneIndex3] += w.weight3 * f;
                    }
                    var res = new BoneWeight(); float tot = 0f;
                    for (int c = 0; c < 4; c++)
                    {
                        int b = 0; for (int x = 1; x < sum.Length; x++) if (sum[x] > sum[b]) b = x;
                        float w = sum[b]; sum[b] = 0f; tot += w; if (w > 0f) used[b] = true;
                        if (c == 0) { res.boneIndex0 = b; res.weight0 = w; } else if (c == 1) { res.boneIndex1 = b; res.weight1 = w; }
                        else if (c == 2) { res.boneIndex2 = b; res.weight2 = w; } else { res.boneIndex3 = b; res.weight3 = w; }
                    }
                    res.weight0 /= tot; res.weight1 /= tot; res.weight2 /= tot; res.weight3 /= tot;
                    pinBw[p_] = res;
                }
            var l = new System.Collections.Generic.List<int>(); for (int b = 0; b < used.Length; b++) if (used[b]) l.Add(b);
            pinBones = l.ToArray();
        }

        /// <summary>The rows on his shoulders, where they are now.</summary>
        void Pins()
        {
            foreach (int b in pinBones) pinM[b] = rig.Bones[b].localToWorldMatrix * bind[b];
            for (int k = 0; k < pins.Length; k++)
            {
                var w = pinBw[k]; Vector3 a = pinAt[k];
                Vector3 q = pinM[w.boneIndex0].MultiplyPoint3x4(a) * w.weight0;
                if (w.weight1 > 0f) q += pinM[w.boneIndex1].MultiplyPoint3x4(a) * w.weight1;
                if (w.weight2 > 0f) q += pinM[w.boneIndex2].MultiplyPoint3x4(a) * w.weight2;
                if (w.weight3 > 0f) q += pinM[w.boneIndex3].MultiplyPoint3x4(a) * w.weight3;
                pins[k] = q;
            }
        }

        /// <summary>Hanging behind him, from the pins down to his ankles, a little wider below; with
        /// <paramref name="pleats"/> in soft folds (the rest shape: the cloth has more breadth than the straight line).</summary>
        void Lay(bool pleats)
        {
            var B = rig.Bones;
            Vector3 fwd = body.forward, up = body.up;
            Pins();
            const int E = (Y - 1) * W;   // (the last row on his shoulders: it hangs from there)
            float footY = Vector3.Dot((B[SK.LeftFoot].position + B[SK.RightFoot].position) * 0.5f, up) + 0.035f * s;
            Vector3 mid = pins[E + W / 2];
            for (int k = 0; k < pins.Length; k++) p[k] = prev[k] = pins[k];
            for (int j = Y; j < H; j++)
            {
                float t = (j - Y + 1f) / (H - Y);
                for (int i = 0; i < W; i++)
                {
                    Vector3 a = pins[E + i];
                    float len = Mathf.Max(0.5f, Vector3.Dot(a, up) - footY);
                    Vector3 side = a - mid; side -= up * Vector3.Dot(side, up);
                    // past the shoulder blades it falls clear of the back and the seat, a hand's breadth behind
                    float back = 0.11f * s * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f));
                    // the folds: deeper as it goes down (pinned flat at the top)
                    if (pleats) back += Mathf.Sin(i * 1.9f) * 0.035f * s * Mathf.Clamp01(t * 2f);
                    Vector3 q = a - up * (len * t) + side * (0.55f * t) - fwd * back;
                    p[j * W + i] = prev[j * W + i] = q;
                }
            }
        }

        void LateUpdate()
        {
            if (rig == null || chest == null) { if (rig == null) { Drop(); Destroy(this); } return; }
            if (holder == null || !P.IsCreated) return;
            watch.Restart();
            if (rankedFrame != UnityEngine.Time.frameCount) Rank();
            float dt = Mathf.Min(UnityEngine.Time.deltaTime, 0.1f);
            bool moved = (chest.position - lastTop).sqrMagnitude > 1.5f * 1.5f;
            lastTop = chest.position;
            if (tier == 3) { idle += dt; acc = 0f; Ticks += watch.ElapsedTicks; return; }   // nobody sees it: it rides on him as it is
            if (moved || idle > 0.4f) { Lay(false); Load(); }   // put somewhere else, or not stepped for a while: hang again at once
            idle = 0f;
            // the nearest in full (90 steps a second, 5 passes), further ones coarser; never more steps for a slow frame
            // than these (a slow frame would ask for more, and be slower)
            float st = Step * (tier == 0 ? 1f : tier == 1 ? 2f : 3f);
            int most = tier == 0 ? 3 : tier == 1 ? 2 : 1;
            acc += dt;
            int n = Mathf.Min(most, (int)(acc / st));
            acc -= n * st; if (n == most) acc = Mathf.Min(acc, st);
            Pins();
            for (int i = 0; i < W * Y; i++) { aFrom[i] = aTo[i]; aTo[i] = pins[i]; }
            if (n > 0)
            {
                var B = rig.Bones; float c = 0.025f * s;
                void Cap(int i, int x, int y, float r) { caps[i * 2] = new float4(B[x].position, r * s + c); caps[i * 2 + 1] = new float4(B[y].position, 0f); }
                Cap(0, SK.Spine2, SK.Neck1, 0.13f); Cap(1, SK.Hips, SK.Spine2, 0.155f);
                Cap(2, SK.LeftLeg, SK.LeftShin, 0.095f); Cap(3, SK.RightLeg, SK.RightShin, 0.095f);
                Cap(4, SK.LeftShin, SK.LeftFoot, 0.065f); Cap(5, SK.RightShin, SK.RightFoot, 0.065f);
                Cap(6, SK.LeftArm, SK.LeftForeArm, 0.055f); Cap(7, SK.RightArm, SK.RightForeArm, 0.055f);
                Cap(8, SK.LeftForeArm, SK.LeftHand, 0.045f); Cap(9, SK.RightForeArm, SK.RightHand, 0.045f);
                bool down = fighter != null && fighter.Ragdolled;
                // the ground under him (fallen, under the hips; standing, under his feet)
                Vector3 from = (down ? B[SK.Hips].position : (B[SK.LeftFoot].position + B[SK.RightFoot].position) * 0.5f) + Vector3.up * 0.5f;
                float floor = Physics.Raycast(from, Vector3.down, out var gh, 3f, ~0, QueryTriggerInteraction.Ignore) && (fighter == null || !gh.collider.transform.IsChildOf(fighter.transform))
                    ? gh.point.y + 0.015f : Mathf.Min(B[SK.LeftToeBase].position.y, B[SK.RightToeBase].position.y) - 0.02f;
                // the shield as a disc, slung on his back
                float4 sc = float4.zero, sn = float4.zero;
                if (Shield(out Vector3 dc, out Vector3 dn, out float dr)) { sc = new float4(dc, dr); sn = new float4(dn, 0.045f * s + c); }
                // a breeze that comes and goes
                float tm = UnityEngine.Time.time;
                float g1 = Mathf.Sin(tm * 0.37f + phase), g2 = Mathf.Sin(tm * 1.3f + phase * 2f);
                float3 wind = new float3(0.8f, 0f, 0.5f) * (0.6f + 0.5f * g1 + 0.3f * g2);
                origin = chest.position;
                // on the worker threads, all the cloaks at once; the runner after us waits for them and hands the meshes over
                job = new ClothJob
                {
                    P = P, Prev = Prev, RA = RA, RD = RD, RS = RS, RB = RB, RX = RX, From = aFrom, To = aTo, Caps = caps,
                    Floor = floor, Down = down, ShieldC = sc, ShieldN = sn,
                    Drop = rowDrop, Fwd = Flat(body.forward), Top = B[SK.Chest].position, Low = B[SK.Hips].position, Margin = 0.04f * s,
                    Gravity = Physics.gravity, Wind = wind, Time = tm + phase, H = st, Steps = n, Passes = tier == 0 ? 5 : tier == 1 ? 3 : 2,
                    Origin = origin, Verts = mVerts, Norms = mNorms,
                }.Schedule();
                running = true;
                Runner.Ensure();
                pending.Add(this);
            }
            Steps += n;
            Ticks += watch.ElapsedTicks;
        }

        /// <summary>The job is done: its cloth into the mesh, the mesh about his chest.</summary>
        void Finish()
        {
            if (!running) return;
            job.Complete(); running = false;
            if (mesh == null || holder == null) return;
            mesh.SetVertices(mVerts);
            mesh.SetNormals(mNorms);
            holder.SetPositionAndRotation(origin, Quaternion.identity);
        }

        /// <summary>Waits for all the cloaks' jobs of this frame, after they have all been sent off.</summary>
        [DefaultExecutionOrder(1001)]
        class Runner : MonoBehaviour
        {
            static Runner one;
            public static void Ensure()
            {
                if (one != null) return;
                var go = new GameObject("CapeRunner") { hideFlags = HideFlags.HideAndDontSave };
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

        /// <summary>His shield as a disc (centre, facing, radius), worked out from its meshes the first time.</summary>
        bool Shield(out Vector3 c, out Vector3 n, out float r)
        {
            c = n = Vector3.zero; r = 0f;
            var sh = fighter != null ? fighter.EquippedShield : null;
            // (only slung on his back: on his arm it is beside him, and the cloak would catch on its rim and hang there)
            if (sh == null || !sh.OnBack || sh.Pivot == null || !sh.Pivot.gameObject.activeInHierarchy) return false;
            if (sh.Pivot != shieldPivot)
            {
                shieldPivot = sh.Pivot;
                Bounds b = default; bool any = false;
                foreach (var mf in shieldPivot.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    var m = mf.sharedMesh.bounds;
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 corner = m.center + Vector3.Scale(m.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                        Vector3 lp = shieldPivot.InverseTransformPoint(mf.transform.TransformPoint(corner));
                        if (!any) { b = new Bounds(lp, Vector3.zero); any = true; } else b.Encapsulate(lp);
                    }
                }
                if (!any) { shieldPivot = null; return false; }
                shieldC = b.center;
                Vector3 e = b.extents;
                // the thin axis is its facing; the radius the larger of the others
                if (e.x <= e.y && e.x <= e.z) { shieldN = Vector3.right; shieldR = Mathf.Max(e.y, e.z); }
                else if (e.y <= e.z) { shieldN = Vector3.up; shieldR = Mathf.Max(e.x, e.z); }
                else { shieldN = Vector3.forward; shieldR = Mathf.Max(e.x, e.y); }
            }
            c = shieldPivot.TransformPoint(shieldC); n = shieldPivot.TransformDirection(shieldN).normalized; r = shieldR * shieldPivot.lossyScale.x;
            return true;
        }

        static float3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? (float3)v.normalized : new float3(0f, 0f, 1f); }
        NativeArray<float3> P, Prev, aFrom, aTo, mVerts, mNorms; NativeArray<float> RA, RD, RS, RB, RX; NativeArray<float4> caps;

        void Alloc()
        {
            Free();
            P = new NativeArray<float3>(W * H, Allocator.Persistent); Prev = new NativeArray<float3>(W * H, Allocator.Persistent);
            aFrom = new NativeArray<float3>(W * Y, Allocator.Persistent); aTo = new NativeArray<float3>(W * Y, Allocator.Persistent);
            RA = new NativeArray<float>(restAcross, Allocator.Persistent); RD = new NativeArray<float>(restDown, Allocator.Persistent);
            RS = new NativeArray<float>(restShear, Allocator.Persistent); RB = new NativeArray<float>(restBend, Allocator.Persistent); RX = new NativeArray<float>(restBendX, Allocator.Persistent);
            caps = new NativeArray<float4>(Caps * 2, Allocator.Persistent);
            mVerts = new NativeArray<float3>(W * H * 2, Allocator.Persistent); mNorms = new NativeArray<float3>(W * H * 2, Allocator.Persistent);
            Load();
        }
        void Load()
        {
            if (!P.IsCreated) return;
            if (running) { job.Complete(); running = false; }
            for (int k = 0; k < p.Length; k++) { P[k] = p[k]; Prev[k] = prev[k]; }
            for (int i = 0; i < W * Y; i++) aFrom[i] = aTo[i] = p[i];
        }
        void Free()
        {
            if (running) { job.Complete(); running = false; }
            if (P.IsCreated) { mVerts.Dispose(); mNorms.Dispose(); P.Dispose(); Prev.Dispose(); aFrom.Dispose(); aTo.Dispose(); RA.Dispose(); RD.Dispose(); RS.Dispose(); RB.Dispose(); RX.Dispose(); caps.Dispose(); }
        }

        /// <summary>The cloth's steps (Burst). The rows on his shoulders go from where they were last frame to where they are
        /// now, step by step.</summary>
        [BurstCompile]
        struct ClothJob : IJob
        {
            public NativeArray<float3> P, Prev;
            [ReadOnly] public NativeArray<float> RA, RD, RS, RB, RX;
            [ReadOnly] public NativeArray<float3> From, To;
            [ReadOnly] public NativeArray<float4> Caps;
            public float Floor, H, Time; public float3 Gravity, Wind; public int Steps, Passes;
            public float3 Fwd, Top, Low; public float Margin;   // it stays behind him: never past his back's plane
            public float Drop;                                  // and not up past the level: each row at least this much under the one above
            public bool Down;                                   // fallen: neither of those
            public float4 ShieldC, ShieldN;                     // centre + radius, facing + half its thickness (radius 0: none)
            public float3 Origin;                               // the mesh: about his chest, both sides
            [WriteOnly] public NativeArray<float3> Verts, Norms;

            float3 Normal(int i, int j)
            {
                int l = j * W + math.max(0, i - 1), r = j * W + math.min(W - 1, i + 1);
                int u = math.max(0, j - 1) * W + i, d = math.min(H_ - 1, j + 1) * W + i;
                float3 n = math.cross(P[r] - P[l], P[d] - P[u]);
                float m = math.length(n);
                return m > 1e-6f ? n / m : float3.zero;
            }

            public void Execute()
            {
                float3 g = Gravity * (H * H);
                for (int st = 0; st < Steps; st++)
                {
                    float f = (st + 1f) / Steps, tm = Time + st * H;
                    for (int j = Y; j < H_; j++)
                        for (int i = 0; i < W; i++)
                        {
                            int k = j * W + i;
                            float3 v = (P[k] - Prev[k]) / H;
                            // the air: against the cloth as it faces it (strong), along it (weak); the breeze gusts
                            // differently over it
                            float3 gust = Wind * (1f + 0.6f * math.sin(tm * 2.1f + i * 0.7f + j * 0.45f));
                            float3 rel = v - gust;
                            float3 n = Normal(i, j);
                            float3 drag = -n * math.dot(rel, n) * 2.2f - rel * 0.08f;
                            float3 nv = v * 0.999f + (drag) * H;
                            Prev[k] = P[k];
                            P[k] = P[k] + nv * H + g;
                        }
                    for (int i = 0; i < W * Y; i++) P[i] = Prev[i] = math.lerp(From[i], To[i], f);
                    for (int it = 0; it < Passes; it++)
                    {
                        for (int j = Y - 2; j < H_; j++)   // (those above lie on him)
                            for (int i = 0; i < W; i++)
                            {
                                int k = j * W + i;
                                if (i < W - 1) Link(k, k + 1, RA[k], 1f);
                                if (j < H_ - 1) Link(k, k + W, RD[k], 1f);
                                if (i < W - 1 && j < H_ - 1) { Link(k, k + W + 1, RS[k], 0.5f); Link(k + 1, k + W, RS[k], 0.5f); }
                                if (j < H_ - 2) Link(k, k + 2 * W, RB[k], 0.1f);   // (a soft cloth: it folds down its length...)
                                if (i < W - 2) Link(k, k + 2, RX[k], 0.3f);   // (...but keeps its breadth: it does not twist into a rope)
                            }
                        for (int c = 0; c < Caps.Length / 2; c++) Push(Caps[c * 2].xyz, Caps[c * 2 + 1].xyz, Caps[c * 2].w);
                        if (ShieldC.w > 0f) Disc();
                        for (int k = W * Y; k < P.Length; k++)
                        {
                            var q = P[k];
                            if (q.y < Floor) q.y = Floor;
                            if (!Down)
                            {
                                float maxY = P[(Y - 1) * W + k % W].y - (k / W - Y + 1) * Drop;
                                if (q.y > maxY) q.y = maxY;
                                float over = math.dot(q - (k < W * (Y + 5) ? Top : Low), Fwd) - Margin;
                                if (over > 0f) q -= Fwd * over;
                            }
                            P[k] = q;
                        }
                    }
                }
                int o = W * H_;
                for (int j = 0; j < H_; j++)
                    for (int i = 0; i < W; i++)
                    {
                        int k = j * W + i;
                        float3 v = P[k] - Origin, nr = -Normal(i, j);   // (the front faces wind the other way round)
                        Verts[k] = v; Verts[k + o] = v; Norms[k] = nr; Norms[k + o] = -nr;
                    }
            }

            void Link(int a, int b, float rest, float k)
            {
                float3 d = P[b] - P[a];
                float len = math.length(d); if (len < 1e-5f) return;
                float e = (len - rest) / len * 0.5f * k;
                if (a < W * Y) { if (b >= W * Y) P[b] = P[b] - d * (e * 2f); }   // the rows on his shoulders do not give
                else if (b < W * Y) P[a] = P[a] + d * (e * 2f);
                else { P[a] = P[a] + d * e; P[b] = P[b] - d * e; }
            }

            void Push(float3 a, float3 b, float r)
            {
                float3 ab = b - a; float l2 = math.lengthsq(ab); if (l2 < 1e-6f) return;
                float r2 = r * r;
                for (int k = W * Y; k < P.Length; k++)
                {
                    float3 ap = P[k] - a;
                    float t = math.saturate(math.dot(ap, ab) / l2);
                    float3 d = ap - ab * t;
                    float m = math.lengthsq(d);
                    if (m >= r2 || m < 1e-8f) continue;
                    P[k] = P[k] + d * (r / math.sqrt(m) - 1f);
                }
            }

            /// <summary>Out of the shield: off whichever face it was on before the step.</summary>
            void Disc()
            {
                float3 c = ShieldC.xyz, n = ShieldN.xyz; float r = ShieldC.w, th = ShieldN.w;
                for (int k = W * Y; k < P.Length; k++)
                {
                    float3 d = P[k] - c;
                    float h = math.dot(d, n);
                    if (math.abs(h) >= th) continue;
                    float3 radial = d - n * h;
                    if (math.lengthsq(radial) > r * r) continue;
                    float side = math.dot(Prev[k] - c, n) >= 0f ? 1f : -1f;
                    P[k] = P[k] + n * (side * th - h);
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
