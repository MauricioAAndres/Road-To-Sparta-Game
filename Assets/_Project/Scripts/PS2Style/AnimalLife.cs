using System.Collections.Generic;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.PS2Style
{
    /// <summary>
    /// Life for the generated animals (goat, sheep, horse: ModelProps). The models come without bones, so a few poses
    /// are baked from each mesh once - the head bent down to graze (the neck bends, the body stays), a walk and a run
    /// cycle (each leg swung from the hip, the diagonal pairs together) and, for the horse, rearing up on the hind legs -
    /// and every animal swaps between them: it grazes, lifts its head and looks about, and now and then walks a few steps
    /// round the place it was put. They are shy: a man running at them, a blow struck nearby or someone stepping right
    /// up sends goats and sheep off at a run (the whole flock goes with them) and makes a tethered horse rear; afterwards
    /// they stand alert a while and wander back. Only animals on screen are animated, a dozen frames a second.
    /// </summary>
    public class AnimalLife : MonoBehaviour
    {
        public enum Kind { Grazer, Tethered, Mount }

        const int GrazeFrames = 6, WalkFrames = 8, RunFrames = 6, RearFrames = 5;
        const float FleeFar = 16f; // the farthest a frightened animal runs from home

        class Shape
        {
            public Vector3 Fwd;      // the way the model faces (model space)
            public float LegTop;     // the hips, as a part of the height
            public float NeckY;      // the base of the neck
            public float HeadMax;    // degrees the head bends down to graze
            public float Speed;      // walking, metres a second at one metre tall
            public float Run;        // running, times the walk
        }

        static readonly Dictionary<string, Shape> Shapes = new Dictionary<string, Shape>
        {
            { "horse", new Shape { Fwd = Vector3.back, LegTop = 0.42f, NeckY = 0.6f, HeadMax = 92f, Speed = 0.45f, Run = 4f } },
            { "goat", new Shape { Fwd = Vector3.back, LegTop = 0.4f, NeckY = 0.58f, HeadMax = 85f, Speed = 0.7f, Run = 4.2f } },
            { "sheep", new Shape { Fwd = Vector3.right, LegTop = 0.3f, NeckY = 0.55f, HeadMax = 65f, Speed = 0.6f, Run = 3.8f } },
            { "wolf", new Shape { Fwd = Vector3.forward, LegTop = 0.45f, NeckY = 0.62f, HeadMax = 60f, Speed = 0.9f, Run = 4.5f } },
        };

        /// <summary>The way model <paramref name="name"/> faces, in its own space.</summary>
        public static Vector3 FwdOf(string name) => Shapes.TryGetValue(name, out var s) ? s.Fwd : Vector3.forward;

        class Frames { public Mesh[] Graze, Walk, Run, Rear; }
        static readonly Dictionary<string, Frames> baked = new Dictionary<string, Frames>();

        // the animals being animated now (on screen), for a fright to spread through a flock
        static readonly List<AnimalLife> Awake = new List<AnimalLife>();

        // blows struck lately (where, when): they frighten the animals round about
        struct Noise { public Vector3 At; public float Time; }
        static readonly List<Noise> noises = new List<Noise>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            Awake.Clear();
            noises.Clear();
            Fighter.AnyHitResolved -= OnHit;
            Fighter.AnyHitResolved += OnHit;
        }

        static void OnHit(HitResult r)
        {
            if (noises.Count >= 16) noises.RemoveAt(0);
            noises.Add(new Noise { At = r.Point, Time = Time.time });
        }

        /// <summary>The ground under a point, where the land is a height field (chapter I): the grazers walk on it.</summary>
        public static System.Func<float, float, float> GroundAt;

        public static bool Animates(string name) => Shapes.ContainsKey(name);

        /// <summary>Gives the animal <paramref name="go"/> (a ModelProps prop of model <paramref name="name"/>) its life.</summary>
        public static AnimalLife Add(GameObject go, string name, Kind kind, float roam = 3.5f)
        {
            if (go == null || !Shapes.ContainsKey(name)) return null;
            var f = Get(name, go.GetComponent<MeshFilter>().sharedMesh);
            if (f == null) return null;
            var a = go.AddComponent<AnimalLife>();
            a.frames = f;
            a.shape = Shapes[name];
            a.kind = kind;
            a.roam = kind == Kind.Grazer ? roam : 0f;
            a.home = go.transform.position;
            a.mf = go.GetComponent<MeshFilter>();
            { var bb = a.mf.sharedMesh.bounds; Vector3 fw0 = a.shape.Fwd; a.halfL = Mathf.Max(0.05f, Mathf.Abs(Vector3.Dot(bb.extents, new Vector3(Mathf.Abs(fw0.x), 0f, Mathf.Abs(fw0.z))))); }
            a.senseClock = Random.value * 0.3f;
            a.enabled = false; // till it is seen
            return a;
        }

        /// <summary>For the tests: shows pose <paramref name="k"/> of a set (0 graze, 1 walk, 2 run, 3 rear) on the prop.</summary>
        public static void ShowFrame(GameObject go, string name, int set, int k)
        {
            if (go == null || !Shapes.ContainsKey(name)) return;
            var mf = go.GetComponent<MeshFilter>();
            var f = Get(name, mf.sharedMesh);
            if (f == null) return;
            var s = set == 1 ? f.Walk : set == 2 ? f.Run : set == 3 ? f.Rear : f.Graze;
            mf.sharedMesh = s[Mathf.Clamp(k, 0, s.Length - 1)];
        }

        public static void ShowFrame(GameObject go, string name, bool walk, int k) => ShowFrame(go, name, walk ? 1 : 0, k);

        static Frames Get(string name, Mesh src)
        {
            if (baked.TryGetValue(name, out var f)) return f;
            if (src == null || !src.isReadable) { baked[name] = null; return null; }
            var s = Shapes[name];
            f = new Frames { Graze = new Mesh[GrazeFrames], Walk = new Mesh[WalkFrames], Run = new Mesh[RunFrames], Rear = new Mesh[RearFrames] };
            var v0 = src.vertices;
            var n0 = src.normals;
            for (int k = 0; k < GrazeFrames; k++)
            {
                float t = k / (float)(GrazeFrames - 1);
                f.Graze[k] = Pose(src, v0, n0, s, s.HeadMax * t * t * (3f - 2f * t), 0f, 0f, name + "_g" + k);
            }
            for (int k = 0; k < WalkFrames; k++)
                f.Walk[k] = Pose(src, v0, n0, s, 12f, 24f * Mathf.Sin(k * Mathf.PI * 2f / WalkFrames), 0f, name + "_w" + k);
            for (int k = 0; k < RunFrames; k++)
                f.Run[k] = Pose(src, v0, n0, s, -6f, 38f * Mathf.Sin(k * Mathf.PI * 2f / RunFrames), 0f, name + "_r" + k);
            for (int k = 0; k < RearFrames; k++)
            {
                float t = k / (float)(RearFrames - 1);
                f.Rear[k] = Pose(src, v0, n0, s, -20f * t, 0f, t * t * (3f - 2f * t), name + "_up" + k);
            }
            baked[name] = f;
            return f;
        }

        static Mesh Pose(Mesh src, Vector3[] v0, Vector3[] n0, Shape s, float head, float leg, float rear, string name)
        {
            var b = src.bounds;
            Vector3 up = Vector3.up, fwd = s.Fwd, side = Vector3.Cross(up, fwd);
            float halfL = Mathf.Max(0.05f, Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(fwd.x), 0f, Mathf.Abs(fwd.z)))));
            float halfW = Mathf.Max(0.05f, Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)))));
            Vector3 pivot = fwd * (0.3f * halfL) + up * s.NeckY;
            // rearing: the body tips back about the hind hooves, the forelegs fold up under the chest
            Vector3 hind = -fwd * (0.75f * halfL);
            var qRear = Quaternion.AngleAxis(-34f * rear, side);
            float tuck = 75f * rear * Mathf.Deg2Rad;
            var v = new Vector3[v0.Length];
            var n = n0 != null && n0.Length == v0.Length ? new Vector3[v0.Length] : null;
            for (int i = 0; i < v0.Length; i++)
            {
                Vector3 p = v0[i];
                Vector3 nn = n != null ? n0[i] : Vector3.up;
                float u = Vector3.Dot(p, fwd) / halfL, sd = Vector3.Dot(p, side) / halfW, y = p.y;
                // the neck and head bend down about the base of the neck
                float wH = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.7f, u)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.LegTop, s.LegTop + 0.14f, y));
                if (wH > 0f && head != 0f)
                {
                    var q = Quaternion.AngleAxis(head * wH, side);
                    p = pivot + q * (p - pivot);
                    nn = q * nn;
                }
                float wl = y < s.LegTop ? (s.LegTop - y) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.35f, Mathf.Abs(sd))) : 0f;
                // the legs swing from the hips, front left with hind right
                if (leg != 0f && wl > 0f)
                {
                    float sign = (u > 0f ? 1f : -1f) * (sd > 0f ? 1f : -1f);
                    float a = leg * sign * Mathf.Deg2Rad;
                    p += fwd * (wl * Mathf.Sin(a)) + up * (wl * (1f - Mathf.Cos(a)));
                }
                if (rear > 0f)
                {
                    if (wl > 0f && u > 0f) // the forelegs, folded forward and up (one a little more than the other)
                    {
                        float a = tuck * (sd > 0f ? 1f : 0.8f);
                        p += fwd * (wl * Mathf.Sin(a)) + up * (wl * (1f - Mathf.Cos(a)));
                    }
                    p = hind + qRear * (p - hind);
                    nn = qRear * nn;
                }
                v[i] = p;
                if (n != null) n[i] = nn;
            }
            var m = new Mesh { name = "mdl_" + name, indexFormat = src.indexFormat };
            m.vertices = v;
            if (n != null) m.normals = n;
            m.uv = src.uv;
            m.colors = src.colors;
            m.subMeshCount = src.subMeshCount;
            for (int k = 0; k < src.subMeshCount; k++) m.SetTriangles(src.GetTriangles(k), k);
            m.RecalculateBounds();
            m.UploadMeshData(true);
            return m;
        }

        Frames frames;
        Shape shape;
        Kind kind;
        float roam;
        Vector3 home;
        MeshFilter mf;

        enum Doing { Graze, Look, Walk, Flee, Rear }
        Doing doing;
        float timer, frameClock, head, walkPhase, chew, senseClock, rearT, calmAt;
        Vector3 target;
        Mesh shown;
        bool started;

        public bool Fleeing => doing == Doing.Flee;
        public bool Rearing => doing == Doing.Rear;
        float halfL = 1f, rearNow;
        /// <summary>How far up it stands now (0 on its four hooves, 1 reared): what goes on its back turns with it.</summary>
        public float RearNow => rearNow;
        /// <summary>The turn of its body for a rear of <paramref name="amount"/> (model space): about the hind hooves, nose up.</summary>
        public Quaternion RearTurn(float amount, out Vector3 pivot)
        {
            pivot = -shape.Fwd * (0.75f * halfL);
            return Quaternion.AngleAxis(-34f * amount, Vector3.Cross(Vector3.up, shape.Fwd));
        }
        /// <summary>Ridden: shows it reared <paramref name="t"/> of the way up (0..1); off again with 0 (Drive takes over).</summary>
        public void RiddenRear(float t)
        {
            if (frames == null || mf == null) return;
            int k = Mathf.Clamp(Mathf.RoundToInt(t * (RearFrames - 1)), 0, RearFrames - 1);
            float u = k / (float)(RearFrames - 1); rearNow = u * u * (3f - 2f * u);
            var m = frames.Rear[k];
            if (!ReferenceEquals(m, shown)) { mf.sharedMesh = m; shown = m; }
        }
        public Vector3 Home => home;

        void OnBecameVisible() { enabled = true; }
        void OnBecameInvisible() { enabled = false; }
        void OnEnable() { if (!Awake.Contains(this)) Awake.Add(this); }
        void OnDisable() { Awake.Remove(this); }

        void Start()
        {
            if (started) return;
            started = true;
            doing = Random.value < 0.7f ? Doing.Graze : Doing.Look;
            timer = Random.Range(0.5f, 6f);
            head = doing == Doing.Graze ? 1f : 0f;
            chew = Random.value * 10f;
        }

        /// <summary>Something frightening at <paramref name="from"/>: a grazer runs off (and its flock with it), a
        /// tethered horse rears, a ridden one tosses its head.</summary>
        public void Scare(Vector3 from, bool spread = true)
        {
            Start();
            if (kind == Kind.Mount) { doing = Doing.Look; head = 0.35f; timer = Random.Range(1f, 2f); return; }
            if (kind == Kind.Tethered)
            {
                if (doing == Doing.Rear || Time.time < calmAt) return;
                doing = Doing.Rear;
                rearT = 0f;
                timer = Random.Range(1.4f, 1.8f);
                calmAt = Time.time + timer + 3f;
                return;
            }
            Vector3 away = transform.position - from; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            away.y = 0f;
            away = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f) * away.normalized;
            target = transform.position + away * Random.Range(8f, 12f);
            Vector3 off = target - home; off.y = 0f;
            if (off.magnitude > FleeFar) target = home + off.normalized * FleeFar;
            target.y = home.y;
            bool already = doing == Doing.Flee;
            bounces = 0;
            doing = Doing.Flee;
            timer = Random.Range(3.5f, 5f);
            if (!spread || already) return;
            // the flock goes with it
            for (int i = 0; i < Awake.Count; i++)
            {
                var o = Awake[i];
                if (o == this || o == null || o.kind != Kind.Grazer || o.doing == Doing.Flee) continue;
                if ((o.transform.position - transform.position).sqrMagnitude < 64f) o.Scare(from, false);
            }
        }

        /// <summary>Looks about for men and blows; returns where the fright comes from, or null.</summary>
        Vector3? Sense()
        {
            Vector3 me = transform.position;
            float k = kind == Kind.Grazer ? 1f : 0.55f; // a horse stands its ground better than a sheep
            for (int i = 0; kind != Kind.Mount && i < Fighter.All.Count; i++) // a ridden horse minds only the blows
            {
                var f = Fighter.All[i];
                if (f == null || (f.Health != null && f.Health.IsDead)) continue;
                Vector3 d = f.transform.position - me; d.y = 0f;
                float dd = d.sqrMagnitude;
                if (dd > 144f) continue;
                float speed = 0f;
                if (f.Controller != null) { var vel = f.Controller.velocity; vel.y = 0f; speed = vel.magnitude; }
                float r = (f.IsAttacking ? 8f : speed > 3.5f ? 6.5f : 2.6f) * k;
                if (dd < r * r) return f.transform.position;
            }
            float now = Time.time;
            for (int i = noises.Count - 1; i >= 0; i--)
            {
                if (now - noises[i].Time > 1.5f) { noises.RemoveAt(i); continue; }
                Vector3 d = noises[i].At - me; d.y = 0f;
                float r = 13f * k;
                if (d.sqrMagnitude < r * r) return noises[i].At;
            }
            return null;
        }

        bool ridden;

        /// <summary>Somebody rides it (HorseRide): it does not wander or take fright; <see cref="Drive"/> poses it.</summary>
        public void SetRidden(bool on)
        {
            Start();
            ridden = on;
            if (on) return;
            home = transform.position; // left here: it stays here
            doing = Doing.Look;
            timer = Random.Range(2f, 5f);
            head = 0f;
        }

        /// <summary>Ridden at <paramref name="speed"/> m/s: standing, walking or galloping.</summary>
        public void Drive(float speed, float dt)
        {
            float scale = transform.localScale.y;
            bool gallop = speed > 3.2f;
            walkPhase += dt * speed / ((gallop ? 1.5f : 0.9f) * scale);
            frameClock += dt;
            if (frameClock < (gallop ? 0.06f : 0.08f)) return;
            frameClock = 0f;
            rearNow = 0f;
            Mesh m = speed < 0.4f ? frames.Graze[0]
                   : gallop ? frames.Run[Mathf.FloorToInt(walkPhase * RunFrames) % RunFrames]
                   : frames.Walk[Mathf.FloorToInt(walkPhase * WalkFrames) % WalkFrames];
            if (!ReferenceEquals(m, shown)) { mf.sharedMesh = m; shown = m; }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || ridden) return;
            timer -= dt;
            float scale = transform.localScale.y;

            senseClock -= dt;
            if (senseClock <= 0f)
            {
                senseClock = 0.25f;
                if (doing != Doing.Rear)
                {
                    var from = Sense();
                    if (from.HasValue) Scare(from.Value);
                }
            }

            switch (doing)
            {
                case Doing.Graze:
                    head = Mathf.MoveTowards(head, 1f, dt * 0.9f);
                    if (timer <= 0f) Next();
                    break;
                case Doing.Look:
                    head = Mathf.MoveTowards(head, kind == Kind.Mount ? 0.15f : 0f, dt * 1.1f);
                    if (timer <= 0f) Next();
                    break;
                case Doing.Rear:
                    head = 0f;
                    // up quickly, a moment on the hind legs (the forelegs pawing), back down
                    rearT = timer > 1.1f ? Mathf.MoveTowards(rearT, 1f, dt * 3f)
                          : timer > 0.45f ? 0.8f + 0.2f * Mathf.Abs(Mathf.Sin(timer * 9f))
                          : Mathf.MoveTowards(rearT, 0f, dt * 2.6f);
                    if (timer <= 0f) { rearT = 0f; doing = Doing.Look; timer = Random.Range(3f, 6f); }
                    break;
                case Doing.Walk:
                case Doing.Flee:
                    bool flee = doing == Doing.Flee;
                    head = Mathf.MoveTowards(head, 0f, dt * (flee ? 4f : 1.2f));
                    Vector3 to = target - transform.position; to.y = 0f;
                    if (to.magnitude < 0.3f || timer <= 0f)
                    {
                        if (flee) { doing = Doing.Look; timer = Random.Range(3f, 6f); } // stands alert, ears up
                        else Next();
                        break;
                    }
                    // the model faces fwd: turn the prop so that fwd looks at the target
                    Quaternion face = Quaternion.LookRotation(to) * Quaternion.Inverse(Quaternion.LookRotation(shape.Fwd));
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, face, (flee ? 420f : 90f) * dt);
                    float speed = shape.Speed * scale * (flee ? shape.Run : 1f);
                    Vector3 way = transform.rotation * shape.Fwd; way.y = 0f;
                    if (Blocked(way, scale, speed * dt, out Vector3 wallN))
                    {
                        if (flee && bounces < 3)
                        {
                            // along the rock instead of into it
                            bounces++;
                            Vector3 along = Vector3.ProjectOnPlane(way, wallN); along.y = 0f;
                            if (along.sqrMagnitude < 0.04f) along = Vector3.Cross(Vector3.up, wallN);
                            Vector3 n = wallN; n.y = 0f;
                            target = transform.position + along.normalized * Random.Range(4f, 7f) + n.normalized * 1.2f;
                            target.y = home.y;
                            transform.rotation = Quaternion.LookRotation(along) * Quaternion.Inverse(Quaternion.LookRotation(shape.Fwd));
                            probeClock = 0f; lastBlocked = false;
                        }
                        else { doing = Doing.Look; timer = Random.Range(1.5f, 3f); bounces = 0; }
                        break;
                    }
                    transform.position += way.normalized * (speed * dt);
                    if (GroundAt != null && kind == Kind.Grazer) { var gp = transform.position; gp.y = GroundAt(gp.x, gp.z); transform.position = gp; } // on the lie of the land (up and down the slopes)
                    walkPhase += dt * speed / ((flee ? 1.5f : 0.9f) * scale);
                    break;
            }

            frameClock += dt;
            if (frameClock < (doing == Doing.Flee ? 0.06f : 0.08f)) return;
            frameClock = 0f;
            Mesh m;
            rearNow = 0f;
            if (doing == Doing.Flee)
                m = frames.Run[Mathf.FloorToInt(walkPhase * RunFrames) % RunFrames];
            else if (doing == Doing.Rear)
                { int k = Mathf.Clamp(Mathf.RoundToInt(rearT * (RearFrames - 1)), 0, RearFrames - 1); float u = k / (float)(RearFrames - 1); rearNow = u * u * (3f - 2f * u); m = frames.Rear[k]; }
            else if (doing == Doing.Walk && head < 0.3f)
                m = frames.Walk[Mathf.FloorToInt(walkPhase * WalkFrames) % WalkFrames];
            else
            {
                float h = head;
                if (doing == Doing.Graze && head > 0.95f) { chew += 0.08f; h -= 0.12f * (0.5f + 0.5f * Mathf.Sin(chew * 5f)); }
                m = frames.Graze[Mathf.Clamp(Mathf.RoundToInt(h * (GrazeFrames - 1)), 0, GrazeFrames - 1)];
            }
            if (!ReferenceEquals(m, shown)) { mf.sharedMesh = m; shown = m; }
        }

        int bounces;
        float probeClock;
        bool lastBlocked;
        Vector3 lastN;

        /// <summary>A rock, a hill, a wall or a cart just ahead (looked for a few times a second).</summary>
        bool Blocked(Vector3 way, float scale, float step, out Vector3 normal)
        {
            normal = lastN;
            probeClock -= Time.deltaTime;
            if (probeClock > 0f) return lastBlocked;
            probeClock = 0.12f;
            lastBlocked = false;
            if (way.sqrMagnitude < 1e-4f) return false;
            float r = 0.16f * scale;
            Vector3 from = transform.position + Vector3.up * (0.4f * scale);
            if (Physics.SphereCast(from, r, way.normalized, out RaycastHit hit, 0.5f * scale + step + 0.25f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore)
                && hit.normal.y < 0.6f && hit.collider.GetComponentInParent<Fighter>() == null)
            {
                lastBlocked = true;
                lastN = normal = hit.normal;
            }
            return lastBlocked;
        }

        void Next()
        {
            bounces = 0;
            if (kind == Kind.Mount)
            {
                doing = Doing.Look;
                timer = Random.Range(2f, 6f);
                head = Random.value < 0.4f ? 0.35f : 0f; // a toss of the head
                return;
            }
            float r = Random.value;
            Vector3 off = transform.position - home; off.y = 0f;
            if (roam > 0f && doing != Doing.Walk && (r < 0.35f || (off.magnitude > roam * 1.5f && r < 0.8f)))
            {
                doing = Doing.Walk;
                // far from home (after a fright): back towards it; else a few steps about it
                Vector2 c = Random.insideUnitCircle * roam;
                target = home + new Vector3(c.x, 0f, c.y);
                target.y = home.y;
                Vector3 to = target - transform.position; to.y = 0f;
                timer = to.magnitude / Mathf.Max(0.1f, shape.Speed * transform.localScale.y) + 2f;
            }
            else if (doing == Doing.Graze && r < 0.75f)
            {
                doing = Doing.Look;
                timer = Random.Range(1.5f, 4f);
            }
            else
            {
                doing = Doing.Graze;
                timer = Random.Range(3f, 9f);
            }
        }
    }
}
