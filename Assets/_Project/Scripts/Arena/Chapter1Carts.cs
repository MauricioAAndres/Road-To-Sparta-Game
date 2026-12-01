using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Carts on chapter I's roads, drawn by one or two horses (not to be ridden, for now), up and down a road at a
    /// walk. Where each one is comes from the chapter's clock alone, so every game online sees it in the same place
    /// (and after a night's sleep it has gone on). Men in its way are pushed aside; far from everybody it is not drawn.
    /// </summary>
    public class Chapter1Carts : MonoBehaviour
    {
        class Def { public string Road; public int Horses; public float Offset; public Color Coat; }
        static readonly Def[] Defs =
        {
            new Def { Road = "center", Horses = 2, Offset = 0.15f, Coat = new Color(0.55f, 0.42f, 0.33f) },
            new Def { Road = "east", Horses = 1, Offset = 0.55f, Coat = new Color(0.38f, 0.3f, 0.26f) },
            new Def { Road = "westlink", Horses = 1, Offset = 0.3f, Coat = new Color(0.7f, 0.62f, 0.52f) },
            new Def { Road = "villageway", Horses = 2, Offset = 0.8f, Coat = new Color(0.48f, 0.36f, 0.28f) },
        };

        /// <summary>Walking pace (m/s of play).</summary>
        public const float Pace = 2.2f;
        const float DrawRange = 320f;

        public class Cart
        {
            public string Road;
            public Transform Root;
            public readonly List<Vector3> Path = new List<Vector3>();
            public readonly List<float> At = new List<float>(); // distance along the road to each point
            public float Length, Offset, Yaw;
            public readonly List<AnimalLife> Horses = new List<AnimalLife>();
            public readonly List<Transform> Wheels = new List<Transform>();
            public Vector3 Last;
            public float Speed;
            public bool Placed;
        }
        public readonly List<Cart> Carts = new List<Cart>();
        public static Chapter1Carts Instance { get; private set; }
        Fighter player;

        public static Chapter1Carts Attach(GameObject host, Fighter p)
        {
            var c = host.AddComponent<Chapter1Carts>();
            c.player = p;
            Instance = c;
            foreach (var d in Defs) c.Build(d);
            c.ParkInCamp();
            Debug.Log($"[CH1] carts on the roads: {c.Carts.Count}");
            return c;
        }

        void OnDestroy() { if (Instance == this) Instance = null; foreach (var c in Carts) if (c.Root != null) Destroy(c.Root.gameObject); if (CampCart != null) Destroy(CampCart.gameObject); }

        void Build(Def d)
        {
            Chapter1Gen.Road road = null;
            foreach (var r in Chapter1Gen.Roads) if (r.Id == d.Road) road = r;
            if (road == null) return;
            var c = new Cart { Road = d.Road, Offset = d.Offset };
            int n = road.Pts.Length / 2;
            for (int i = 0; i < n; i++)
            {
                float x = Chapter1Gen.WorldX(road.Pts[i * 2]), z = Chapter1Gen.WorldZ(road.Pts[i * 2 + 1]);
                var p = new Vector3(x, 0f, z);
                if (c.Path.Count > 0) c.Length += Flat(p - c.Path[c.Path.Count - 1]);
                c.Path.Add(p); c.At.Add(c.Length);
            }
            if (c.Length < 20f) return;
            c.Root = Rig("Cart_" + d.Road, d.Horses, d.Coat, c.Horses, c.Wheels);
            // nothing to bump into or to climb on: it pushes men aside by itself
            foreach (var col in c.Root.GetComponentsInChildren<Collider>()) Destroy(col);
            Solid(c.Root, d.Horses); // the wagon and its horses cannot be walked through (and it pushes men aside)
            Carts.Add(c);
            Place(c, Chapter1.Clock, true);
        }

        /// <summary>A cart and its horse(s) in the shafts: the cart behind, the horses in front (the root faces where it
        /// goes, +z, and stands on the ground at the cart's middle).</summary>
        static Transform Rig(string name, int horses, Color coat, List<AnimalLife> lives, List<Transform> wheels = null)
        {
            var root = new GameObject(name).transform;
            BuildWagon(root, horses, wheels);
            for (int h = 0; h < horses; h++)
            {
                float x = horses == 1 ? 0f : (h == 0 ? -0.65f : 0.65f);
                var horse = ModelProps.Spawn(root, "horse", Vector3.zero, 2.05f, 0f, coat * (h == 0 ? 1f : 0.9f));
                if (horse == null) continue;
                horse.transform.localPosition = new Vector3(x, 0f, 2.3f);
                horse.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the model faces its -z
                var life = AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered);
                life.SetRidden(true); // it does not wander: the cart's walk poses it
                lives?.Add(life);
            }
            return root;
        }

        /// <summary>
        /// The wagon itself, built along the root's +z (the way it goes): a plank bed with low sides and its load, two
        /// spoked wheels on one axle under the middle, the driver's bench at the front over a footboard, and what draws
        /// it: with two horses a single pole between them up to a yoke over their necks, with one horse two shafts along
        /// its flanks. The wheels are kept to be turned as it rolls.
        /// </summary>
        static void BuildWagon(Transform root, int horses, List<Transform> wheels)
        {
            var plank = PS2Materials.Get("wagon_plank", PS2Textures.Wood, new Color(0.62f, 0.47f, 0.32f));
            var dark = PS2Materials.Get("wagon_dark", PS2Textures.Wood, new Color(0.4f, 0.29f, 0.19f));
            var iron = PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f));
            const float bedZ = -1.5f, bedLen = 2.4f, bedW = 1.36f, bedY = 0.82f;
            void B(string n, Vector3 size, Vector3 at, Material m, Quaternion? r = null) => PS2Spawn.Box(root, n, size, at, m, r);
            // the bed, its sides and its tail board
            B("Bed", new Vector3(bedW, 0.07f, bedLen), new Vector3(0f, bedY, bedZ), plank);
            for (int s = -1; s <= 1; s += 2)
            {
                B("Side", new Vector3(0.05f, 0.32f, bedLen), new Vector3(s * (bedW * 0.5f - 0.02f), bedY + 0.19f, bedZ), plank);
                B("Rail", new Vector3(0.08f, 0.05f, bedLen + 0.06f), new Vector3(s * (bedW * 0.5f - 0.02f), bedY + 0.36f, bedZ), dark);
                B("Beam", new Vector3(0.1f, 0.1f, bedLen), new Vector3(s * 0.45f, bedY - 0.08f, bedZ), dark);
            }
            B("Tail", new Vector3(bedW, 0.32f, 0.05f), new Vector3(0f, bedY + 0.19f, bedZ - bedLen * 0.5f + 0.02f), plank);
            // the driver's bench at the front, on two posts, and the footboard below it
            float front = bedZ + bedLen * 0.5f;
            B("Bench", new Vector3(bedW + 0.06f, 0.07f, 0.38f), new Vector3(0f, bedY + 0.52f, front - 0.28f), dark);
            for (int s = -1; s <= 1; s += 2) B("BenchPost", new Vector3(0.07f, 0.48f, 0.07f), new Vector3(s * (bedW * 0.5f - 0.08f), bedY + 0.26f, front - 0.28f), dark);
            B("BenchBack", new Vector3(bedW, 0.22f, 0.05f), new Vector3(0f, bedY + 0.68f, front - 0.48f), plank);
            B("Footboard", new Vector3(bedW - 0.1f, 0.05f, 0.42f), new Vector3(0f, bedY - 0.02f, front + 0.18f), plank, Quaternion.Euler(-14f, 0f, 0f));
            // the load: sacks and jars behind the bench
            var load = ModelProps.Spawn(root, "crates_sacks", Vector3.zero, 0.75f, 0f);
            if (load != null) load.transform.localPosition = new Vector3(0f, bedY + 0.04f, bedZ - 0.35f);
            // the axle and the two wheels (spokes, so their turning shows)
            const float wheelR = 0.52f, axleZ = bedZ - 0.15f;
            B("Axle", new Vector3(bedW + 0.42f, 0.08f, 0.08f), new Vector3(0f, wheelR, axleZ), iron);
            for (int s = -1; s <= 1; s += 2)
            {
                var hub = new GameObject("Wheel").transform;
                hub.SetParent(root, false);
                hub.localPosition = new Vector3(s * (bedW * 0.5f + 0.16f), wheelR, axleZ);
                var rim = new GameObject("Rim");
                rim.transform.SetParent(hub, false);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // the cylinder's axis along the axle
                rim.transform.localPosition = new Vector3(0.04f, 0f, 0f); // (the cylinder grows from its base)
                rim.AddComponent<MeshFilter>().sharedMesh = LowPolyMesh.Cylinder(wheelR, 0.08f, 12);
                rim.AddComponent<MeshRenderer>().sharedMaterial = dark;
                PS2Spawn.Box(hub, "Tyre", new Vector3(0.1f, 0.06f, 0.06f), new Vector3(0f, wheelR - 0.03f, 0f), iron);
                for (int k = 0; k < 3; k++)
                    PS2Spawn.Box(hub, "Spoke", new Vector3(0.1f, wheelR * 1.9f, 0.05f), Vector3.zero, plank, Quaternion.Euler(k * 60f, 0f, 0f));
                PS2Spawn.Box(hub, "Hub", new Vector3(0.16f, 0.14f, 0.14f), Vector3.zero, iron);
                wheels?.Add(hub);
            }
            // what draws it, from under the footboard to the horses
            float poleFrom = front + 0.05f, poleTo = 3.55f, poleY = 0.95f;
            float poleLen = poleTo - poleFrom, poleMid = (poleFrom + poleTo) * 0.5f;
            if (horses >= 2)
            {
                B("Pole", new Vector3(0.1f, 0.1f, poleLen), new Vector3(0f, poleY, poleMid), dark);
                B("Yoke", new Vector3(1.75f, 0.09f, 0.1f), new Vector3(0f, 1.42f, 3.3f), dark);
                B("YokeStay", new Vector3(0.08f, 0.5f, 0.08f), new Vector3(0f, 1.18f, 3.3f), dark);
            }
            else
                for (int s = -1; s <= 1; s += 2)
                {
                    B("Shaft", new Vector3(0.08f, 0.08f, poleLen), new Vector3(s * 0.42f, poleY, poleMid), dark);
                    B("Collar", new Vector3(0.08f, 0.45f, 0.08f), new Vector3(s * 0.42f, poleY + 0.22f, poleTo - 0.25f), dark);
                }
        }

        /// <summary>The cart standing in Leonidas' camp, two horses in its shafts, inside the gate beside the main way
        /// (to look at it closely; it does not go anywhere).</summary>
        public Transform CampCart { get; private set; }

        void ParkInCamp()
        {
            Vector3 c = Chapter1Places.Spot("camp");
            Vector3 at = new Vector3(c.x - 7f, 0f, c.z - 30f);
            at.y = Ground(at);
            var lives = new List<AnimalLife>();
            var wheels = new List<Transform>();
            CampCart = Rig("Cart_camp", 2, new Color(0.5f, 0.38f, 0.3f), lives, wheels);
            CampCart.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f)); // the horses towards the gate
            foreach (var l in lives) l.Drive(0f, 1f); // standing
            foreach (var col in CampCart.GetComponentsInChildren<Collider>()) Destroy(col);
            var blockers = Solid(CampCart, 2);
            // [E] by it: up on the bench and away, like a horse (a companion can sit beside the driver)
            var w = Gladiator.Combat.HorseRide.Make(CampCart.gameObject, null);
            w.Wagon = true;
            w.SeatHeight = BenchY;
            w.Ahead = BenchZ; w.Side = -0.3f;                 // the driver on the left of the bench
            w.SecondSeat = new Vector2(0.34f, BenchZ);         // a companion on its right
            w.NoseAhead = 3.7f - BenchZ;
            w.TopSpeedMul = 0.55f; w.TurnMul = 0.55f;
            w.Blockers = blockers;
            w.Driven = (speed, dt) =>
            {
                foreach (var l in lives) if (l != null) l.Drive(Mathf.Min(speed, 5f), dt);
                foreach (var wh in wheels) if (wh != null) wh.Rotate(Vector3.right, speed * dt / WheelR * Mathf.Rad2Deg, Space.Self);
            };
            CampWagon = w;
        }

        /// <summary>The camp's wagon as a thing to drive (for the tests).</summary>
        public Gladiator.Combat.HorseRide CampWagon { get; private set; }

        /// <summary>The bench's height over the ground and where it is along the wagon (from its root), the wheels' size.</summary>
        const float BenchY = 1.38f, BenchZ = -0.58f, WheelR = 0.52f;

        /// <summary>Boxes that stand in the way: the wagon's body and each horse.</summary>
        static Collider[] Solid(Transform root, int horses)
        {
            var list = new List<Collider>();
            BoxCollider Box(string n, Vector3 c, Vector3 s)
            {
                var b = new GameObject(n).AddComponent<BoxCollider>();
                b.transform.SetParent(root, false);
                b.center = c; b.size = s;
                list.Add(b);
                return b;
            }
            Box("WagonBlock", new Vector3(0f, 0.85f, -1.5f), new Vector3(1.9f, 1.7f, 2.6f));
            for (int h = 0; h < horses; h++)
            {
                float x = horses == 1 ? 0f : (h == 0 ? -0.65f : 0.65f);
                Box("HorseBlock", new Vector3(x, 1.0f, 2.3f), new Vector3(0.5f, 1.6f, 2.1f));
            }
            return list.ToArray();
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        /// <summary>How far along its road the cart is at this hour of the chapter (there and back, at a walk).</summary>
        public static float Along(Cart c, float clock)
        {
            float metresPerHour = Pace * 60f / Chapter1.MinutesPerSecond;
            float s = clock * metresPerHour + c.Offset * 2f * c.Length;
            return Mathf.PingPong(s, c.Length);
        }

        /// <summary>The point of the road <paramref name="s"/> metres along it, and the way it runs there.</summary>
        /// <summary>Where the cart is at this hour of the chapter (on the road plan, y 0).</summary>
        public static Vector3 Where(Cart c, float clock) => PointAt(c, Along(c, clock), out _);

        static Vector3 PointAt(Cart c, float s, out Vector3 dir)
        {
            int i = 1;
            while (i < c.At.Count - 1 && c.At[i] < s) i++;
            float a = c.At[i - 1], b = c.At[i];
            float k = b > a ? Mathf.Clamp01((s - a) / (b - a)) : 0f;
            dir = c.Path[i] - c.Path[i - 1]; dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            return Vector3.Lerp(c.Path[i - 1], c.Path[i], k);
        }

        void Place(Cart c, float clock, bool snap)
        {
            float s = Along(c, clock);
            // which way it goes now: forward while the ping-pong rises
            float ahead = Along(c, clock + 0.01f);
            Vector3 p = PointAt(c, s, out Vector3 dir);
            if (ahead < s) dir = -dir;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            c.Yaw = snap ? yaw : Mathf.MoveTowardsAngle(c.Yaw, yaw, 70f * Time.deltaTime);
            p.y = Ground(p);
            Quaternion r = Quaternion.Euler(0f, c.Yaw, 0f);
            // it leans with the road's slope
            Vector3 fw = r * Vector3.forward;
            float front = Ground(p + fw * 2.4f), back = Ground(p - fw * 1.6f);
            r = Quaternion.LookRotation(fw * 4f + Vector3.up * (front - back), Vector3.up);
            c.Root.SetPositionAndRotation(p, r);
            float dt = Time.deltaTime;
            if (!snap && dt > 0f) c.Speed = Mathf.Lerp(c.Speed, Flat(p - c.Last) / dt, 1f - Mathf.Exp(-4f * dt));
            c.Last = p;
            c.Placed = true;
        }

        static float Ground(Vector3 p)
        {
            float h = Chapter1Land.HeightAt(p.x, p.z);
            // a bridge over a stream: its deck, not the bed under it (and never a wagon's own boxes, nor its horses')
            float best = h;
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, h + 6f, p.z), Vector3.down, 9f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.point.y >= h + 4f || hit.normal.y <= 0.6f) continue;
                if (hit.collider.transform.root.name.StartsWith("Cart_") || hit.collider.GetComponentInParent<Fighter>() != null) continue;
                best = Mathf.Max(best, hit.point.y);
            }
            return best;
        }

        void Update()
        {
            if (player == null) return;
            Vector3 me = player.transform.position;
            float clock = Chapter1.Clock;
            float dt = Time.deltaTime;
            foreach (var c in Carts)
            {
                if (c.Root == null) continue;
                float far = Flat(Where(c, clock) - me); // where it is now (a hidden one has not been moved)
                bool show = far < DrawRange && Chapter1Foes.Inside == null;
                if (c.Root.gameObject.activeSelf != show) c.Root.gameObject.SetActive(show);
                if (!show) { c.Placed = false; continue; }
                Place(c, clock, !c.Placed || c.Speed > 30f);
                foreach (var h in c.Horses) if (h != null) h.Drive(Mathf.Min(c.Speed, 4f), dt);
                foreach (var w in c.Wheels) if (w != null) w.Rotate(Vector3.right, c.Speed * dt / 0.52f * Mathf.Rad2Deg, Space.Self); // they roll
                if (far < 30f) PushAside(c);
            }
        }

        /// <summary>Men in front of the horses or beside the wheels step aside (the cart does not stop).</summary>
        void PushAside(Cart c)
        {
            Vector3 fw = c.Root.forward; fw.y = 0f; fw.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fw);
            Vector3 mid = c.Root.position + fw * 0.6f;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive || f.Mounted != null || f.GetComponent<Gladiator.Net.RemoteFighter>() != null) continue;
                Vector3 to = f.transform.position - mid; to.y = 0f;
                float along = Vector3.Dot(to, fw), across = Vector3.Dot(to, side);
                if (Mathf.Abs(along) > 3.6f || Mathf.Abs(across) > 1.6f) continue;
                Vector3 away = side * (across >= 0f ? 1f : -1f);
                f.Shove(away * 3.5f + fw * Mathf.Max(0f, c.Speed), 0.25f);
            }
        }
    }
}
