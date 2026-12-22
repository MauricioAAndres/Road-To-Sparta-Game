using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Carts on chapter I's roads, drawn by one or two horses, a carter on the bench: from the fishing port to Thebes
    /// and to Leonidas' camp, down the middle road, round the village, and along the mountain road past the Persians'
    /// and the bandits' camps. Where each one is comes from the chapter's clock (less the time it stood still), so every
    /// game online sees it in the same place. Passing a camp, now and then its men fall on the cart: the carter gets
    /// down and shelters by it, the cart stands until the raiders are beaten, have robbed it, or nobody is near.
    /// In Leonidas' camp two carts stand ready to be driven (E, as a horse): one with two horses, one with one.
    /// </summary>
    public class Chapter1Carts : MonoBehaviour
    {
        /// <summary>A cart's way: pieces of the drawing's roads, one after the other.</summary>
        class Def { public string Name; public int Horses; public float Offset; public Color Coat; public System.Action<List<Vector3>> Way; }

        static void Road(List<Vector3> path, string id, System.Func<int, float, float, bool> keep = null, bool backwards = false)
        {
            foreach (var r in Chapter1Gen.Roads)
            {
                if (r.Id != id) continue;
                // along the smooth line the bridges and the land are made on (not the straight strokes between its points)
                var line = Chapter1Gen.LineIdx(r.Pts);
                int n = line.Count;
                for (int k = 0; k < n; k++)
                {
                    var lp = line[backwards ? n - 1 - k : k];
                    int i = lp.i; float px = lp.x, py = lp.y;
                    if (keep != null && !keep(i, r.Pts[i * 2], r.Pts[i * 2 + 1])) continue;
                    var p = new Vector3(Chapter1Gen.WorldX(px), 0f, Chapter1Gen.WorldZ(py));
                    if (path.Count > 0 && Flat(p - path[path.Count - 1]) < 0.5f) continue;
                    path.Add(p);
                }
            }
        }

        static readonly Def[] Defs =
        {
            // the fishing port to Thebes, on the paved road down the coast
            new Def { Name = "puerto-tebas", Horses = 2, Offset = 0.55f, Coat = new Color(0.38f, 0.3f, 0.26f),
                      Way = p => { Road(p, "east"); Road(p, "center", (i, x, y) => y >= 600f && y < 610f); } }, // (the gates of Boeotia are shut: it turns back before them)
            // the fishing port to Leonidas' camp
            new Def { Name = "puerto-campamento", Horses = 1, Offset = 0.2f, Coat = new Color(0.7f, 0.62f, 0.52f),
                      Way = p => { Road(p, "eastlink", null, true); Road(p, "center", (i, x, y) => i <= 3, true); } },
            new Def { Name = "camino-central", Horses = 2, Offset = 0.15f, Coat = new Color(0.55f, 0.42f, 0.33f), Way = p => Road(p, "center") },
            new Def { Name = "aldea", Horses = 2, Offset = 0.8f, Coat = new Color(0.48f, 0.36f, 0.28f), Way = p => Road(p, "villageway") },
            // the mountain road: past the Persians' and the bandits' camps
            new Def { Name = "montaña", Horses = 1, Offset = 0.35f, Coat = new Color(0.6f, 0.5f, 0.4f), Way = p => Road(p, "west") },
        };

        /// <summary>Walking pace (m/s of play).</summary>
        public const float Pace = 2.2f;
        const float DrawRange = 320f;
        /// <summary>Passing within this of a camp its men may fall on the cart (this often), if a player is near enough to see it.</summary>
        public const float RaidReach = 95f, RaidChance = 0.4f, RaidWitness = 170f;

        public class Cart
        {
            public string Road;
            public int Index;
            public Transform Root;
            public readonly List<Vector3> Path = new List<Vector3>();
            public readonly List<float> At = new List<float>(); // distance along the road to each point
            public float Length, Offset, Yaw;
            public readonly List<AnimalLife> Horses = new List<AnimalLife>();
            public readonly List<Transform> Wheels = new List<Transform>();
            public Vector3 Last;
            public float Speed;
            public bool Placed;
            /// <summary>The carter on the bench (down beside the cart while it is raided).</summary>
            public Fighter Driver;
            public bool DriverDown;
            /// <summary>Hours of the clock it stood still (raided): it goes on from where it stopped.</summary>
            public float Delay;
            /// <summary>Stopped: someone stands (or rides) before its horses.</summary>
            public bool Blocked;
            public int Stops;
            public float BlockedFor, GoRound;
            // the raid on it (the host's game runs it)
            public Chapter1Foes.Group Raid;
            public string RaidCamp, Rolled;
            public float RaidSince, RaidEnd, NoWitness;
            public int Raids, Saved, Robbed;
            public float HoofPhase;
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
            Debug.Log($"[CH1] carts on the roads: {c.Carts.Count} ({string.Join(", ", c.Carts.ConvertAll(x => x.Road + " " + x.Length.ToString("0") + " m"))}), 2 to drive in the camp");
            return c;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (hooked != null) hooked.GameMessage -= OnNet;
            foreach (var c in Carts) { if (c.Driver != null) Destroy(c.Driver.gameObject); if (c.Root != null) Destroy(c.Root.gameObject); }
            if (CampCart != null) Destroy(CampCart.gameObject);
            if (CampCart1 != null) Destroy(CampCart1.gameObject);
        }

        void Build(Def d)
        {
            var c = new Cart { Road = d.Name, Offset = d.Offset, Index = Carts.Count };
            var way = new List<Vector3>();
            d.Way(way);
            foreach (var p in way)
            {
                if (c.Path.Count > 0) c.Length += Flat(p - c.Path[c.Path.Count - 1]);
                c.Path.Add(p); c.At.Add(c.Length);
            }
            if (c.Length < 20f) return;
            c.Root = Rig("Cart_" + d.Name, d.Horses, d.Coat, c.Horses, c.Wheels);
            // nothing to climb on: its own boxes stand in the way, and it pushes men aside
            foreach (var col in c.Root.GetComponentsInChildren<Collider>()) Destroy(col);
            Solid(c.Root, d.Horses);
            Carts.Add(c);
            Place(c, Chapter1.Clock, true);
            c.Driver = MakeDriver(c);
        }

        // ------------------------------------------------------------------ the carter
        Fighter MakeDriver(Cart c)
        {
            var look = CharacterAppearance.Random(new System.Random(9100 + c.Index * 37), true);
            look.Name = "Carretero"; look.Helmet = false; look.Outfit = 2;
            var f = CharacterFactory.Create("Carretero", look, c.Root.position, c.Root.rotation, 50);
            if (f == null) return null;
            Gladiator.UI.Portraits.Tag(f, "Aldeano");
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            f.Health.Unkillable = true; // beaten to the ground by raiders, never killed
            var poser = f.GetComponentInChildren<HumanoidPoser>();
            benchLift = Mathf.Max(0.2f, BenchY - (poser != null ? poser.HipHeight : 0.95f));
            Seat(c, f);
            return f;
        }
        float benchLift = 0.45f;

        /// <summary>Up on the bench, on its left (where the driver sits): he goes with the cart.</summary>
        void Seat(Cart c, Fighter f)
        {
            if (f == null) return;
            if (f.Controller != null) f.Controller.enabled = false;
            f.SetCrouch(false); f.SetBlock(false);
            f.OnBench = true;
            f.transform.SetParent(c.Root, false);
            f.transform.localPosition = new Vector3(-0.3f, benchLift, BenchZ);
            f.transform.localRotation = Quaternion.identity;
            c.DriverDown = false;
        }

        /// <summary>Down beside the cart (raided): crouched behind its wheel, his arms over his head.</summary>
        void GetDown(Cart c)
        {
            var f = c.Driver;
            if (f == null || c.DriverDown) return;
            c.DriverDown = true;
            f.OnBench = false;
            f.transform.SetParent(null, true);
            Vector3 at = c.Root.position - c.Root.right * 1.6f + c.Root.forward * -0.6f;
            at.y = Ground(at) + 0.05f;
            f.transform.SetPositionAndRotation(at, Quaternion.LookRotation(c.Root.right));
            if (f.Controller != null) f.Controller.enabled = true;
            f.SetCrouch(true); f.SetBlock(true);
        }

        // ------------------------------------------------------------------ the two in the camp, to drive
        /// <summary>The camp's carts (the two-horse one, the one-horse one): roots and the things to drive.</summary>
        public Transform CampCart { get; private set; }
        public Transform CampCart1 { get; private set; }
        public HorseRide CampWagon { get; private set; }
        public HorseRide CampWagon1 { get; private set; }

        void ParkInCamp()
        {
            Vector3 c = Chapter1Places.Spot("camp");
            CampWagon = Park("Cart_camp", new Vector3(c.x - 7f, 0f, c.z - 30f), 180f, 2, new Color(0.5f, 0.38f, 0.3f));
            CampWagon1 = Park("Cart_camp1", new Vector3(c.x - 12.5f, 0f, c.z - 30f), 180f, 1, new Color(0.62f, 0.52f, 0.42f));
            CampCart = CampWagon != null ? CampWagon.transform : null;
            CampCart1 = CampWagon1 != null ? CampWagon1.transform : null;
        }

        /// <summary>A cart standing ready: [E] by its left side up on the bench to drive it, by its right side beside the driver.</summary>
        HorseRide Park(string name, Vector3 at, float yaw, int horses, Color coat)
        {
            at.y = Ground(at);
            var lives = new List<AnimalLife>();
            var wheels = new List<Transform>();
            var root = Rig(name, horses, coat, lives, wheels);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            foreach (var l in lives) l.Drive(0f, 1f); // standing
            foreach (var col in root.GetComponentsInChildren<Collider>()) Destroy(col);
            var blockers = Solid(root, horses);
            var w = HorseRide.Make(root.gameObject, null);
            w.Wagon = true;
            w.SeatHeight = BenchY;
            w.Ahead = BenchZ; w.Side = -0.3f;                 // the driver on the left of the bench
            w.SecondSeat = new Vector2(0.34f, BenchZ);         // a companion on its right
            w.NoseAhead = 3.7f - BenchZ;
            w.TopSpeedMul = horses == 1 ? 0.5f : 0.55f; w.TurnMul = horses == 1 ? 0.62f : 0.55f;
            w.Blockers = blockers;
            w.Driven = (speed, dt) =>
            {
                foreach (var l in lives) if (l != null) l.Drive(Mathf.Min(speed, 5f), dt);
                foreach (var wh in wheels) if (wh != null) wh.Rotate(Vector3.right, speed * dt / WheelR * Mathf.Rad2Deg, Space.Self);
            };
            return w;
        }

        /// <summary>The bench's height over the ground and where it is along the wagon (from its root), the wheels' size.</summary>
        public const float BenchY = 1.38f, BenchZ = -0.58f, WheelR = 0.52f;

        /// <summary>A cart and its horse(s) in the shafts: the cart behind, the horses in front (the root faces where it
        /// goes, +z, and stands on the ground at the cart's middle).</summary>
        public static Transform Rig(string name, int horses, Color coat, List<AnimalLife> lives, List<Transform> wheels = null)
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

        /// <summary>Boxes that stand in the way: the wagon's body and each horse.</summary>
        public static Collider[] Solid(Transform root, int horses)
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

        /// <summary>Where the cart is at this hour of the chapter (on the road plan, y 0), the time it stood still counted.</summary>
        public static Vector3 Where(Cart c, float clock) => PointAt(c, Along(c, clock - c.Delay), out _);

        /// <summary>The point of the road <paramref name="s"/> metres along it, and the way it runs there.</summary>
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
            clock -= c.Delay;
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
                if (hit.collider.transform.root.name.StartsWith("Cart_") || hit.collider.GetComponentInParent<Fighter>() != null || hit.collider.GetComponentInParent<HorseRide>() != null) continue; // (never up onto a horse standing in the road)
                best = Mathf.Max(best, hit.point.y);
            }
            return best;
        }

        void Update()
        {
            if (player == null) return;
            Hook();
            Vector3 me = player.transform.position;
            float clock = Chapter1.Clock;
            float dt = Time.deltaTime;
            bool host = Chapter1Foes.Host;
            foreach (var c in Carts)
            {
                if (c.Root == null) continue;
                if (host && c.Raid != null) RunRaid(c, dt);
                float far = Flat(Where(c, clock) - me); // where it is now (a hidden one has not been moved)
                bool show = far < DrawRange && Chapter1Foes.Inside == null;
                if (c.Root.gameObject.activeSelf != show) c.Root.gameObject.SetActive(show);
                if (c.DriverDown && c.Driver != null && c.Driver.gameObject.activeSelf != show) c.Driver.gameObject.SetActive(show);
                if (!show) { c.Placed = false; continue; }
                // someone in the way (before the horses): the team stops and waits till the road is clear (the host's game holds its clock back)
                c.Blocked = c.Raid == null && !c.DriverDown && InTheWay(c);
                c.BlockedFor = c.Blocked ? c.BlockedFor + dt : 0f;
                if (c.BlockedFor > 12f) { c.GoRound = Time.time + 6f; c.BlockedFor = 0f; } // a man of the land who will not budge: it goes on, pushing him aside
                if (host && c.Blocked) c.Delay += dt * Chapter1.MinutesPerSecond / 60f;
                bool still = c.Raid != null || c.DriverDown || c.Blocked;
                Place(c, clock, !c.Placed || c.Speed > 30f);
                if (still) c.Speed = 0f;
                foreach (var h in c.Horses) if (h != null) h.Drive(Mathf.Min(c.Speed, 4f), dt);
                foreach (var w in c.Wheels) if (w != null) w.Rotate(Vector3.right, c.Speed * dt / WheelR * Mathf.Rad2Deg, Space.Self); // they roll
                if (c.Driver != null)
                {
                    c.Driver.BenchSpeed = c.Speed;
                    if (!c.DriverDown) { c.Driver.SetFacing(c.Root.forward); c.Driver.Health.Heal(3f * dt); }
                }
                if (far < 30f) PushAside(c);
                if (far < 60f) HorsesAside(c, dt);
                if (far < 45f) Hooves(c, dt);
                if (host && c.Raid == null && !c.DriverDown) WatchCamps(c);
            }
            if (host) SendState(dt);
        }

        /// <summary>The team's hooves at a walk, near enough to hear them.</summary>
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

        /// <summary>Someone before the horses, close enough to be trodden on (a man, a rider, a beast): the cart waits.</summary>
        bool InTheWay(Cart c)
        {
            Vector3 fw = c.Root.forward; fw.y = 0f; if (fw.sqrMagnitude < 1e-4f) return false; fw.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fw);
            Vector3 o = c.Root.position;
            bool was = c.Blocked;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive || f.OnBench || f == c.Driver || !f.gameObject.activeInHierarchy) continue;
                Vector3 to = f.transform.position - o; to.y = 0f;
                float along = Vector3.Dot(to, fw), across = Vector3.Dot(to, side);
                // the horses reach some 4.5 m ahead of the wagon's middle; a rider is wider
                float reach = was ? 7.5f : 6.5f, half = f.Mounted != null ? 2.1f : 1.6f;
                bool someone = f == player || f.GetComponent<Gladiator.Net.RemoteFighter>() != null;
                if (!someone && Time.time < c.GoRound) continue;
                if (along > 0.5f && along < reach && Mathf.Abs(across) < half) { if (!was) { c.Stops++; Debug.Log($"[CH1] the cart '{c.Road}' stops: {f.DisplayName} in the way"); } return true; }
            }
            return false;
        }

        /// <summary>A horse left standing in the road before the team (nobody on it): it walks out of the way, to the side.</summary>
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
                p.y = Chapter1Land.HeightAt(p.x, p.z);
                h.transform.position = p;
                HorsesMoved++;
            }
        }
        public int HorsesMoved { get; private set; }

        /// <summary>Men beside the wheels step aside (before the horses the cart stops instead).</summary>
        void PushAside(Cart c)
        {
            if (c.Speed < 0.3f || c.Blocked) return;
            Vector3 fw = c.Root.forward; fw.y = 0f; fw.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fw);
            Vector3 mid = c.Root.position + fw * 0.6f;
            foreach (var f in Fighter.All)
            {
                if (f == null || !f.IsAlive || f.Mounted != null || f.OnBench || f == c.Driver || f.GetComponent<Gladiator.Net.RemoteFighter>() != null) continue;
                Vector3 to = f.transform.position - mid; to.y = 0f;
                float along = Vector3.Dot(to, fw), across = Vector3.Dot(to, side);
                if ((along > 0.5f && Time.time >= c.GoRound) || along > 6.5f || along < -3.6f || Mathf.Abs(across) > 1.6f) continue; // (ahead of it: it waits, see InTheWay)
                Vector3 away = side * (across >= 0f ? 1f : -1f);
                f.Shove(away * 3.5f + fw * Mathf.Max(0f, c.Speed), 0.25f);
            }
        }

        // ------------------------------------------------------------------ raids (the host's game runs them)
        /// <summary>The players (the local one, and online the others' hoplites).</summary>
        IEnumerable<Fighter> Players()
        {
            yield return player;
            if (SplitScreen.Second != null) yield return SplitScreen.Second;
            var av = Gladiator.Net.NetAvatars.Instance;
            if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null) yield return r.Fighter;
        }

        float NearestPlayer(Vector3 p)
        {
            float best = 1e9f;
            foreach (var f in Players()) if (f != null && f.IsAlive) best = Mathf.Min(best, Flat(f.transform.position - p));
            return best;
        }

        /// <summary>The camps whose men fall on carts: the Persians' and the bandits'.</summary>
        static IEnumerable<(string id, bool persians)> Camps()
        {
            foreach (var p in Chapter1Gen.Places)
                if (p.Id.StartsWith("pcamp")) yield return (p.Id, true);
                else if (p.Id.StartsWith("bcamp") || p.Id == "bandits") yield return (p.Id, false);
        }

        /// <summary>Passing a camp (once each time it comes by), its men may fall on the cart, if a player is near to see it.</summary>
        void WatchCamps(Cart c)
        {
            string near = null; bool persians = false; Vector3 at = Vector3.zero;
            foreach (var (id, per) in Camps())
            {
                if (!Chapter1Places.Marks.TryGetValue(id, out var m)) continue;
                if (Flat(m - c.Root.position) < RaidReach) { near = id; persians = per; at = m; break; }
            }
            if (near == null) { c.Rolled = null; return; }
            if (c.Rolled == near) return;
            c.Rolled = near;
            var F = Chapter1Foes.Instance;
            if (F == null || F.CampCleared(near) || NearestPlayer(c.Root.position) > RaidWitness) return;
            if (Random.value < RaidChance) StartRaid(c, near, at, persians);
        }

        /// <summary>For the tests: the men of the camp <paramref name="camp"/> fall on this cart now.</summary>
        public bool ForceRaid(Cart c, string camp)
        {
            if (c.Raid != null || !Chapter1Places.Marks.TryGetValue(camp, out var at)) return false;
            StartRaid(c, camp, at, camp.StartsWith("pcamp"));
            return c.Raid != null;
        }

        void StartRaid(Cart c, string camp, Vector3 at, bool persians)
        {
            var F = Chapter1Foes.Instance;
            if (F == null) return;
            c.Raids++;
            c.Raid = F.Raid("raid_" + c.Index + "_" + c.Raids, at, c.Root.position, persians, 3);
            c.RaidCamp = camp; c.RaidSince = Time.time; c.RaidEnd = 0f; c.NoWitness = 0f;
            GetDown(c);
            F.Announce(persians ? "¡LOS PERSAS ATACAN UN CARRO EN EL CAMINO!" : "¡BANDIDOS ASALTAN UN CARRO EN EL CAMINO!", 4f);
            Debug.Log($"[CH1] a raid on the cart '{c.Road}' from {camp}: {(persians ? "Persians" : "bandits")} ({c.Raid.Foes.Count}), cart at {c.Root.position}");
        }

        /// <summary>The raid goes on until its men are beaten, or the carter is (they rob the cart and go), or nobody is
        /// near to see it; meanwhile the cart stands (its clock held back).</summary>
        void RunRaid(Cart c, float dt)
        {
            var F = Chapter1Foes.Instance;
            c.Delay += dt * Chapter1.MinutesPerSecond / 60f;
            if (c.RaidEnd > 0f)
            {
                if (Time.time < c.RaidEnd) return;
                if (F != null) F.EndRaid(c.Raid);
                c.Raid = null;
                if (c.Driver != null) { c.Driver.Health.Heal(c.Driver.Health.Max); Seat(c, c.Driver); }
                return;
            }
            bool beaten = c.Raid.Cleared || c.Raid.Foes.TrueForAll(f => f == null || !f.IsAlive);
            bool robbed = c.Driver != null && c.Driver.Health.Current <= 1.01f;
            c.NoWitness = NearestPlayer(c.Root.position) > 220f ? c.NoWitness + dt : 0f;
            if (beaten)
            {
                c.Saved++;
                F?.Announce("¡EL CARRETERO ESTA A SALVO! SIGUE SU CAMINO", 3f);
                c.RaidEnd = Time.time + 3f;
                Debug.Log($"[CH1] the raid on '{c.Road}' beaten off");
            }
            else if (robbed)
            {
                c.Robbed++;
                F?.Announce("SAQUEAN EL CARRO Y SE VAN", 3f);
                c.RaidEnd = Time.time + 6f;
                Debug.Log($"[CH1] the cart '{c.Road}' robbed");
            }
            else if (c.NoWitness > 20f || Time.time - c.RaidSince > 180f)
            {
                c.RaidEnd = Time.time + 0.1f;
                Debug.Log($"[CH1] the raid on '{c.Road}' over unseen");
            }
        }

        // ------------------------------------------------------------------ online: the host's carts' state for the others
        Gladiator.Net.NetSession hooked;
        float sendT;

        void Hook()
        {
            var ns = Gladiator.Net.NetSession.Instance;
            if (ns == hooked) return;
            if (hooked != null) hooked.GameMessage -= OnNet;
            hooked = ns;
            if (hooked != null) hooked.GameMessage += OnNet;
        }

        /// <summary>The host: how long each cart stood still, and whether its carter is down ("C1W").</summary>
        void SendState(float dt)
        {
            var ns = Gladiator.Net.NetSession.Instance;
            if (ns == null || !ns.InGame || (sendT -= dt) > 0f) return;
            sendT = 1f;
            var parts = new List<string>();
            foreach (var c in Carts) parts.Add(Gladiator.Net.NetSession.F(c.Delay) + ":" + (c.DriverDown ? 1 : 0));
            ns.Send("C1W", string.Join(";", parts));
        }

        void OnNet(int from, string type, string payload)
        {
            if (type != "C1W" || Chapter1Foes.Host) return;
            var parts = payload.Split(';');
            for (int i = 0; i < parts.Length && i < Carts.Count; i++)
            {
                var a = parts[i].Split(':');
                if (a.Length < 2) continue;
                var c = Carts[i];
                c.Delay = Gladiator.Net.NetSession.PF(a[0]);
                bool down = a[1] == "1";
                if (down && !c.DriverDown) GetDown(c);
                else if (!down && c.DriverDown && c.Driver != null) Seat(c, c.Driver);
            }
        }
    }
}
