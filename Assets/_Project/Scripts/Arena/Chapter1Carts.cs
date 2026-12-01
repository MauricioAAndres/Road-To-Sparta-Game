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
            c.Root = Rig("Cart_" + d.Road, d.Horses, d.Coat, c.Horses);
            // nothing to bump into or to climb on: it pushes men aside by itself
            foreach (var col in c.Root.GetComponentsInChildren<Collider>()) Destroy(col);
            Carts.Add(c);
            Place(c, Chapter1.Clock, true);
        }

        /// <summary>A cart and its horse(s) in the shafts: the cart behind, the horses in front (the root faces where it
        /// goes, +z, and stands on the ground at the cart's middle).</summary>
        static Transform Rig(string name, int horses, Color coat, List<AnimalLife> lives)
        {
            var root = new GameObject(name).transform;
            var cart = ModelProps.Spawn(root, "supply_cart", Vector3.zero, 1.9f, 0f);
            if (cart != null) { cart.transform.localPosition = new Vector3(0f, 0f, -1.4f); cart.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); } // its own tongue towards the horses
            for (int h = 0; h < horses; h++)
            {
                float x = horses == 1 ? 0f : (h == 0 ? -0.6f : 0.6f);
                var horse = ModelProps.Spawn(root, "horse", Vector3.zero, 2.05f, 0f, coat * (h == 0 ? 1f : 0.9f));
                if (horse == null) continue;
                horse.transform.localPosition = new Vector3(x, 0f, 2.3f);
                horse.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the model faces its -z
                var life = AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered);
                life.SetRidden(true); // it does not wander: the cart's walk poses it
                lives?.Add(life);
            }
            // the shafts from the cart to the horses' flanks
            var wood = PS2Materials.Get("cart_shaft", null, new Color(0.42f, 0.3f, 0.2f));
            float half = horses == 1 ? 0.45f : 1.05f;
            for (int s = -1; s <= 1; s += 2)
                PS2Spawn.Box(root, "Shaft", new Vector3(0.08f, 0.08f, 2.4f), new Vector3(s * half, 0.95f, 1.1f), wood);
            return root;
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
            CampCart = Rig("Cart_camp", 2, new Color(0.5f, 0.38f, 0.3f), lives);
            CampCart.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f)); // the horses towards the gate
            foreach (var l in lives) l.Drive(0f, 1f); // standing
            // solid to walk into (the horses keep theirs; one box for the cart)
            var box = new GameObject("CartBlock").AddComponent<BoxCollider>();
            box.transform.SetParent(CampCart, false);
            box.center = new Vector3(0f, 0.8f, -1.4f); box.size = new Vector3(1.8f, 1.6f, 2.4f);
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
            // a bridge over a stream: its deck, not the bed under it
            if (Physics.Raycast(new Vector3(p.x, h + 6f, p.z), Vector3.down, out var hit, 9f, Ragdoll.WorldMask, QueryTriggerInteraction.Ignore) && hit.point.y < h + 4f && hit.normal.y > 0.6f)
                return Mathf.Max(h, hit.point.y);
            return h;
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
