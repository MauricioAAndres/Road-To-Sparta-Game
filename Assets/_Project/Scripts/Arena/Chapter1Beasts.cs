using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// A beast that fights (a bear, a boar): a fighter like any other underneath (its life, its blows, its brain), drawn
    /// as a body of blocks on four legs that walk, run, lunge and fall on their side. The man under it is never seen.
    /// </summary>
    public class BeastBody : MonoBehaviour
    {
        public enum Kind { Bear, Boar }
        public Kind Is;
        Fighter f;
        Transform body, hips, head;
        readonly List<Transform> legs = new List<Transform>();
        float phase, lunge, hideClock, rear;
        bool dead, striking;

        public static Fighter Spawn(ArenaBootstrap boot, Vector3 pos, Kind kind, int k)
        {
            var look = CharacterAppearance.Random(new System.Random(7100 + k * 37 + (int)kind * 11), false);
            string name = kind == Kind.Bear ? "Oso pardo" : "Jabali";
            look.Name = name; look.Helmet = false;
            var f = CharacterFactory.Create(name, look, pos, Quaternion.LookRotation(Vector3.left), 1, ArmorSet.Empty);
            f.Equip(WeaponFactory.Create(WeaponLibrary.Gladius)); // the claws, the tusks
            f.VanishWeaponsOnDeath = true;
            f.DisarmResistance = 1f;
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.BlockChance = 0f; ai.DuckChance = 0f; ai.KickChance = 0f; ai.NoKicks = true; ai.TauntChance = 0f; ai.ComboChance = 0f; ai.PowerChargeChance = 0f;
            if (kind == Kind.Bear)
            {
                // slow, terrible: a great deal of life and blows that throw a man down
                Gladiator.Progression.StatEffects.ApplyToEnemy(f, 3, true);
                f.Health.SetMax(f.Health.Max * 1.6f, true);
                f.DamageMultiplier *= 1.9f;
                f.MoveSpeed *= 0.8f;
                ai.Aggression = 1.1f; ai.DodgeChance = 0.03f; ai.HeavyChance = 0.55f;
            }
            else
            {
                // quick and headlong: it charges straight at you (step aside in time)
                Gladiator.Progression.StatEffects.ApplyToEnemy(f, 2, true);
                f.Health.SetMax(f.Health.Max * 0.55f, true);
                f.DamageMultiplier *= 1.3f;
                f.MoveSpeed *= 1.25f;
                ai.Aggression = 1.55f; ai.DodgeChance = 0.08f; ai.HeavyChance = 0.35f;
            }
            var b = f.gameObject.AddComponent<BeastBody>();
            b.Is = kind;
            f.BodyKg = kind == Kind.Bear ? 250f : 60f; // a bear is too heavy to lift
            if (boot != null) boot.Enemies.Add(f);
            return f;
        }

        void Start()
        {
            f = GetComponent<Fighter>();
            Build();
            Hide();
            Gladiator.Audio.AudioManager.At3D("wolf_growl", transform.position, Is == Kind.Bear ? 1f : 0.6f);
        }

        static Material Fur(string key, Color c) => PS2Materials.Get("beast_" + key, PS2Textures.Cloth, c);

        Transform Part(Transform parent, string name, Vector3 size, Vector3 at, Material m, Quaternion? rot = null) =>
            PS2Spawn.Box(parent, name, size, at, m, rot).transform;

        Transform Pivot(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.localPosition = at;
            return t;
        }

        void Build()
        {
            body = new GameObject(Is + "Body").transform;
            body.SetParent(transform, false);
            bool bear = Is == Kind.Bear;
            Material fur = bear ? Fur("bear", new Color(0.3f, 0.21f, 0.14f)) : Fur("boar", new Color(0.3f, 0.25f, 0.21f));
            Material dark = bear ? Fur("bear_dark", new Color(0.18f, 0.12f, 0.08f)) : Fur("boar_dark", new Color(0.16f, 0.13f, 0.11f));
            Material nose = PS2Materials.Get("beast_nose", PS2Textures.White, new Color(0.08f, 0.07f, 0.07f));
            Material tusk = PS2Materials.Get("beast_tusk", PS2Textures.White, new Color(0.92f, 0.88f, 0.76f));
            float hipY = bear ? 0.82f : 0.46f, len = bear ? 1.85f : 1.15f, w = bear ? 0.95f : 0.55f, h = bear ? 0.95f : 0.6f;
            hips = Pivot(body, "Trunk", new Vector3(0f, hipY, 0f));
            Part(hips, "Torso", new Vector3(w, h, len), new Vector3(0f, h * 0.35f, 0f), fur);
            if (bear)
            {
                Part(hips, "Hump", new Vector3(w * 0.85f, 0.35f, 0.6f), new Vector3(0f, h * 0.85f, len * 0.22f), fur);
                Part(hips, "Rump", new Vector3(w * 0.92f, h * 0.9f, 0.5f), new Vector3(0f, h * 0.3f, -len * 0.42f), dark);
            }
            else
            {
                Part(hips, "Bristles", new Vector3(0.12f, 0.16f, len * 0.85f), new Vector3(0f, h * 0.88f, 0.05f), dark);
                Part(hips, "Shoulders", new Vector3(w * 1.08f, h * 1.1f, 0.45f), new Vector3(0f, h * 0.4f, len * 0.3f), fur);
                Part(hips, "Tail", new Vector3(0.05f, 0.24f, 0.05f), new Vector3(0f, h * 0.45f, -len * 0.52f), dark, Quaternion.Euler(-30f, 0f, 0f));
            }
            head = Pivot(hips, "Neck", new Vector3(0f, h * (bear ? 0.45f : 0.3f), len * 0.5f));
            if (bear)
            {
                Part(head, "Head", new Vector3(0.55f, 0.5f, 0.5f), new Vector3(0f, 0.05f, 0.25f), fur);
                Part(head, "Muzzle", new Vector3(0.3f, 0.26f, 0.3f), new Vector3(0f, -0.04f, 0.6f), dark);
                Part(head, "Nose", new Vector3(0.14f, 0.1f, 0.06f), new Vector3(0f, 0.04f, 0.76f), nose);
                foreach (float s in new[] { -1f, 1f }) Part(head, "Ear", new Vector3(0.14f, 0.14f, 0.08f), new Vector3(s * 0.2f, 0.34f, 0.18f), dark);
            }
            else
            {
                Part(head, "Head", new Vector3(0.4f, 0.42f, 0.5f), new Vector3(0f, -0.04f, 0.2f), fur, Quaternion.Euler(18f, 0f, 0f));
                Part(head, "Snout", new Vector3(0.22f, 0.2f, 0.25f), new Vector3(0f, -0.17f, 0.5f), dark, Quaternion.Euler(18f, 0f, 0f));
                Part(head, "Disc", new Vector3(0.2f, 0.18f, 0.04f), new Vector3(0f, -0.21f, 0.63f), nose, Quaternion.Euler(18f, 0f, 0f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Part(head, "Tusk", new Vector3(0.04f, 0.16f, 0.04f), new Vector3(s * 0.12f, -0.12f, 0.52f), tusk, Quaternion.Euler(-25f, 0f, s * 20f));
                    Part(head, "Ear", new Vector3(0.1f, 0.16f, 0.05f), new Vector3(s * 0.15f, 0.2f, 0.05f), dark, Quaternion.Euler(-20f, 0f, s * 25f));
                }
            }
            float legW = bear ? 0.3f : 0.13f, legH = hipY + 0.02f;
            foreach (var (x, z) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
            {
                var leg = Pivot(hips, "Leg", new Vector3(x * (w * 0.5f - legW * 0.5f), 0f, z * len * 0.36f));
                Part(leg, "Shank", new Vector3(legW, legH, legW), new Vector3(0f, -legH * 0.5f, 0f), z > 0f ? fur : dark);
                Part(leg, "Paw", new Vector3(legW * 1.1f, 0.08f, legW * 1.35f), new Vector3(0f, -legH + 0.04f, legW * 0.15f), bear ? dark : nose);
                legs.Add(leg);
            }
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void Hide()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (body == null || !r.transform.IsChildOf(body)) r.forceRenderingOff = true;
        }

        void LateUpdate()
        {
            if (body == null || f == null) return;
            float dt = Time.deltaTime;
            if ((hideClock -= dt) <= 0f) { hideClock = 0.5f; Hide(); }
            Vector3 dir = transform.forward; dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            dir.Normalize();
            Vector3 ground = transform.position;
            if (!f.IsAlive)
            {
                if (!dead) { dead = true; Gladiator.Audio.AudioManager.At3D("wolf_growl", transform.position, 0.5f); }
                if (f.HauledBy != null)
                {
                    // carried (a boar): across the shoulders, the belly on them, the legs hanging
                    Transform h = f.HauledBy.transform;
                    Vector3 hf = h.forward; hf.y = 0f; hf = hf.sqrMagnitude > 1e-4f ? hf.normalized : Vector3.forward;
                    float top = f.Rag != null && f.Rag.Hips != null ? f.Rag.Hips.position.y + 0.08f : h.position.y + 1.5f;
                    body.SetPositionAndRotation(new Vector3(h.position.x, top - 0.52f, h.position.z) - hf * 0.32f, Quaternion.LookRotation(Vector3.Cross(Vector3.up, hf)));
                    foreach (var lg in legs) lg.localRotation = Quaternion.identity;
                    return;
                }
                float lift = f.Rag != null && f.Rag.Active && f.Rag.Hips != null ? Mathf.Max(Is == Kind.Bear ? 0.35f : 0.2f, f.Rag.Hips.position.y - ground.y - 0.3f) : (Is == Kind.Bear ? 0.35f : 0.2f);
                body.SetPositionAndRotation(ground + Vector3.up * lift, Quaternion.AngleAxis(84f, dir) * Quaternion.LookRotation(dir));
                foreach (var lg in legs) lg.localRotation = Quaternion.Euler(20f, 0f, 0f);
                return;
            }
            float speed = 0f;
            if (f.Controller != null && f.Controller.enabled) { var v = f.Controller.velocity; v.y = 0f; speed = v.magnitude; }
            if (f.IsAttacking && !striking) Gladiator.Audio.AudioManager.At3D("wolf_growl", transform.position + Vector3.up * 0.8f, Is == Kind.Bear ? 1f : 0.7f);
            striking = f.IsAttacking;
            lunge = Mathf.MoveTowards(lunge, f.IsAttacking ? 1f : 0f, dt * (f.IsAttacking ? 6f : 3.5f));
            float l = Mathf.Sin(lunge * Mathf.PI * 0.5f);
            // the legs: the diagonals together, quicker and wider as it runs
            float gait = Mathf.Clamp01(speed / (Is == Kind.Bear ? 3.5f : 4.5f));
            phase += dt * (2.5f + speed * (Is == Kind.Bear ? 2.2f : 3.4f));
            float swing = 32f * gait;
            for (int i = 0; i < legs.Count; i++)
            {
                float p = phase + (i == 0 || i == 3 ? 0f : Mathf.PI);
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(p) * swing, 0f, 0f);
            }
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.06f * gait;
            // the bear rears up as it strikes; the boar drops its head and drives forward
            rear = Mathf.MoveTowards(rear, Is == Kind.Bear && f.IsAttacking ? 1f : 0f, dt * 3f);
            float pitch = Is == Kind.Bear ? -32f * rear : 8f * l;
            hips.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            head.localRotation = Quaternion.Euler(Is == Kind.Bear ? 10f * rear : 18f * l - 6f * gait, 0f, 0f);
            float push = Is == Kind.Boar ? 0.7f * l - 0.2f : 0.25f * l - 0.65f; // (its head where the man under it stands)
            body.SetPositionAndRotation(ground + dir * push + Vector3.up * bob, Quaternion.LookRotation(dir));
        }
    }

    /// <summary>
    /// The small life of chapter I's land, to look at: crows over the fields and the camps, vultures circling over the
    /// Persians' camps and the bandits', gulls along the shore and the port, hares in the meadows (they bolt from whoever
    /// comes), fish in the streams and the sea (one jumps now and then), and flocks of sheep and goats grazing (the
    /// village's own once it is rebuilt). All of it only moves near the camera.
    /// </summary>
    public class Chapter1Critters : MonoBehaviour
    {
        public static Chapter1Critters Instance { get; private set; }
        public enum Bird { Crow, Vulture, Gull }

        class Flock { public Bird Kind; public Vector3 Centre; public float Height, Radius; public readonly List<Transform> Birds = new List<Transform>(); public readonly List<Transform[]> Wings = new List<Transform[]>(); public float[] Phase, Speed, Lift; public GameObject Root; }
        class Hare { public Transform T; public Vector3 Home, Goal; public float Wait, Hop, Fled; public bool Running; }
        class Fish { public Transform T, Tail; public Vector3 A, B; public float Water, U, Speed, Jump, NextJump; public bool Sea; }

        readonly List<Flock> flocks = new List<Flock>();
        readonly List<Hare> hares = new List<Hare>();
        readonly List<Fish> fish = new List<Fish>();
        public int Birds { get; private set; }
        public int Hares => hares.Count;
        public int Fishes => fish.Count;
        public int Grazers { get; private set; }
        public int Jumps { get; private set; }
        public int Bolted { get; private set; }
        bool villageFlock;
        Transform root;
        Fighter player;
        System.Random rng;
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public static Chapter1Critters Attach(GameObject host, Fighter p)
        {
            var c = host.AddComponent<Chapter1Critters>();
            c.player = p;
            AnimalLife.GroundAt = (x, z) => Chapter1Land.HeightAt(x, z);
            Instance = c;
            c.Build();
            return c;
        }

        void OnDestroy() { if (Instance == this) Instance = null; AnimalLife.GroundAt = null; if (root != null) Destroy(root.gameObject); }

        static Vector3 Px(float px, float py) { float x = Chapter1Gen.WorldX(px), z = Chapter1Gen.WorldZ(py); return new Vector3(x, Chapter1Land.HeightAt(x, z), z); }

        void Build()
        {
            rng = new System.Random(5150);
            root = new GameObject("Critters").transform;
            // the birds
            foreach (var p in Chapter1Gen.Places)
            {
                if (p.Id.StartsWith("pcamp") || p.Id == "bandits") AddFlock(Bird.Vulture, Px(p.X, p.Y), 3 + rng.Next(2), 34f, 16f);
                else if (p.Id == "village" || p.Id == "camp" || p.Id == "hunters" || p.Id == "sanctuary" || p.Id == "refugees" || p.Id == "ruins") AddFlock(Bird.Crow, Px(p.X, p.Y) + new Vector3(R(-30f, 30f), 0f, R(-30f, 30f)), 4 + rng.Next(3), 18f, 12f);
                else if (p.Id == "port") { AddFlock(Bird.Gull, Px(p.X, p.Y) + new Vector3(30f, 0f, 0f), 6, 14f, 26f); AddFlock(Bird.Gull, Px(p.X, p.Y) + new Vector3(70f, 0f, -40f), 4, 18f, 30f); }
            }
            foreach (var (x, y) in new[] { (1040f, 330f), (1080f, 470f), (1050f, 600f), (985f, 690f), (1020f, 180f) }) AddFlock(Bird.Gull, Px(x, y), 4 + rng.Next(3), 16f, 30f);
            foreach (var (x, y) in new[] { (470f, 300f), (700f, 330f), (760f, 600f), (420f, 520f), (640f, 560f), (880f, 380f) }) AddFlock(Bird.Crow, Px(x, y), 3 + rng.Next(4), 16f, 22f);
            // the hares, in the meadows
            for (int i = 0, tries = 0; i < 34 && tries < 2000; tries++)
            {
                float px = R(160f, 1000f), py = R(200f, 600f);
                var at = Px(px, py);
                if (at.y < 3f || Chapter1Gen.CoastX(py) - px < 15f || Chapter1Gen.WallDist(px, py) < 8f) continue;
                bool near = false; foreach (var p in Chapter1Gen.Places) if ((p.X - px) * (p.X - px) + (p.Y - py) * (p.Y - py) < (p.R + 10f) * (p.R + 10f)) near = true;
                if (near) continue;
                AddHare(at); i++;
                if (rng.NextDouble() < 0.4) AddHare(at + new Vector3(R(-4f, 4f), 0f, R(-4f, 4f)));
            }
            // the fish: in the streams (up and down a stretch) and in the sea off the shore
            foreach (var s in Chapter1Gen.Streams)
            {
                if (s.Line == null || s.Level == null) continue;
                for (int q = 20; q < s.Line.Count - 10; q += 18)
                {
                    var a = Px(s.Line[q][0], s.Line[q][1]); var b = Px(s.Line[q + 6][0], s.Line[q + 6][1]);
                    float lv = s.Level[q];
                    if (lv < 0.2f) continue;
                    AddFish(new Vector3(a.x, lv, a.z), new Vector3(b.x, lv, b.z), lv, false);
                }
            }
            for (int k = 0; k < 40; k++)
            {
                float py = R(150f, 760f), cx = Chapter1Gen.CoastX(py), px = cx + R(12f, 60f);
                var a = new Vector3(Chapter1Gen.WorldX(px), 0f, Chapter1Gen.WorldZ(py));
                if (Chapter1Land.HeightAt(a.x, a.z) > -1.5f) continue;
                var b = a + Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward * R(10f, 25f);
                AddFish(a, b, 0f, true);
            }
            // the flocks: goats up the mountain, sheep on the slopes above the port (the village's once it is rebuilt)
            foreach (var (x, y, goats) in new[] { (300f, 290f, true), (205f, 470f, true), (330f, 400f, true), (430f, 250f, true), (905f, 250f, false), (845f, 300f, false), (620f, 320f, false) })
                Graze(Px(x, y), goats, 5 + rng.Next(4));
            Debug.Log($"[CH1] critters: {Birds} birds in {flocks.Count} flocks, {hares.Count} hares, {fish.Count} fish, {Grazers} sheep and goats");
        }

        static Material Mat(string key, Color c) => PS2Materials.Get("critter_" + key, PS2Textures.White, c);

        void AddFlock(Bird kind, Vector3 centre, int n, float height, float radius)
        {
            var fl = new Flock { Kind = kind, Centre = centre, Height = height, Radius = radius, Phase = new float[n], Speed = new float[n], Lift = new float[n] };
            fl.Root = new GameObject(kind + "Flock").gameObject; fl.Root.transform.SetParent(root, false);
            Color body = kind == Bird.Crow ? new Color(0.08f, 0.08f, 0.09f) : kind == Bird.Vulture ? new Color(0.24f, 0.18f, 0.13f) : new Color(0.94f, 0.94f, 0.92f);
            Color wing = kind == Bird.Gull ? new Color(0.62f, 0.65f, 0.7f) : body * 0.9f;
            float s = kind == Bird.Vulture ? 1.9f : kind == Bird.Gull ? 1.05f : 0.75f;
            for (int i = 0; i < n; i++)
            {
                var b = new GameObject("Bird").transform; b.SetParent(fl.Root.transform, false);
                PS2Spawn.Box(b, "Body", new Vector3(0.18f, 0.16f, 0.55f) * s, Vector3.zero, Mat(kind + "_b", body));
                PS2Spawn.Box(b, "Head", new Vector3(0.13f, 0.13f, 0.14f) * s, new Vector3(0f, 0.05f, 0.32f) * s, Mat(kind + (kind == Bird.Vulture ? "_neck" : "_b"), kind == Bird.Vulture ? new Color(0.75f, 0.6f, 0.55f) : body));
                PS2Spawn.Box(b, "Beak", new Vector3(0.05f, 0.05f, 0.12f) * s, new Vector3(0f, 0.03f, 0.44f) * s, Mat(kind == Bird.Gull ? "beak_y" : "beak_d", kind == Bird.Gull ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.15f, 0.13f, 0.1f)));
                var ws = new Transform[2];
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    var w = new GameObject("Wing").transform; w.SetParent(b, false); w.localPosition = new Vector3(side * 0.08f * s, 0.04f * s, 0.02f);
                    PS2Spawn.Box(w, "Feathers", new Vector3(0.62f, 0.03f, 0.3f) * s, new Vector3(side * 0.31f * s, 0f, 0f), Mat(kind + "_w", wing));
                    ws[k] = w;
                }
                fl.Birds.Add(b); fl.Wings.Add(ws);
                fl.Phase[i] = R(0f, 6.28f); fl.Speed[i] = R(0.18f, 0.32f) * (kind == Bird.Vulture ? 0.5f : 1f) * (rng.NextDouble() < 0.5 ? 1f : -1f); fl.Lift[i] = R(-3f, 3f);
                Birds++;
            }
            flocks.Add(fl);
        }

        void AddHare(Vector3 at)
        {
            var t = new GameObject("Hare").transform; t.SetParent(root, false); t.position = at;
            Material fur = Mat("hare", new Color(0.55f, 0.45f, 0.33f)), pale = Mat("hare_belly", new Color(0.85f, 0.8f, 0.72f));
            PS2Spawn.Box(t, "Body", new Vector3(0.2f, 0.2f, 0.38f), new Vector3(0f, 0.16f, 0f), fur);
            PS2Spawn.Box(t, "Head", new Vector3(0.14f, 0.14f, 0.16f), new Vector3(0f, 0.27f, 0.2f), fur);
            foreach (float s in new[] { -1f, 1f }) PS2Spawn.Box(t, "Ear", new Vector3(0.04f, 0.2f, 0.05f), new Vector3(s * 0.04f, 0.42f, 0.16f), fur, Quaternion.Euler(-15f, 0f, s * 8f));
            PS2Spawn.Box(t, "Tail", new Vector3(0.08f, 0.08f, 0.06f), new Vector3(0f, 0.2f, -0.2f), pale);
            hares.Add(new Hare { T = t, Home = at, Goal = at, Wait = R(0.5f, 4f) });
        }

        void AddFish(Vector3 a, Vector3 b, float water, bool sea)
        {
            var t = new GameObject("Fish").transform; t.SetParent(root, false);
            Material scale = Mat(sea ? "fish_sea" : "fish_river", sea ? new Color(0.6f, 0.68f, 0.75f) : new Color(0.55f, 0.58f, 0.45f));
            float s = sea ? R(0.9f, 1.4f) : R(0.6f, 0.9f);
            PS2Spawn.Box(t, "Body", new Vector3(0.1f, 0.16f, 0.42f) * s, Vector3.zero, scale);
            var tail = new GameObject("Tail").transform; tail.SetParent(t, false); tail.localPosition = new Vector3(0f, 0f, -0.21f * s);
            PS2Spawn.Box(tail, "Fin", new Vector3(0.03f, 0.18f, 0.14f) * s, new Vector3(0f, 0f, -0.07f * s), scale);
            fish.Add(new Fish { T = t, Tail = tail, A = a, B = b, Water = water, U = R(0f, 1f), Speed = R(0.08f, 0.16f) * (sea ? 0.6f : 1f), NextJump = Time.time + R(4f, 30f), Sea = sea });
        }

        void Graze(Vector3 c, bool goats, int n)
        {
            if (!ModelProps.Has(goats ? "goat" : "sheep")) return;
            float yaw0 = R(0f, 360f);
            for (int k = 0; k < n; k++)
            {
                float x = c.x + R(-6f, 6f), z = c.z + R(-5f, 5f), y = Chapter1Land.HeightAt(x, z);
                if (y < 1f) continue;
                var p = new Vector3(x, y, z);
                Color t = goats ? (rng.NextDouble() < 0.3 ? new Color(0.5f, 0.45f, 0.42f) : new Color(0.88f, 0.8f, 0.74f)) : (rng.NextDouble() < 0.12 ? new Color(0.45f, 0.4f, 0.36f) : Color.white);
                var go = ModelProps.Spawn(root, goats ? "goat" : "sheep", p, goats ? R(0.75f, 0.95f) : R(0.8f, 1f), yaw0 + R(-50f, 50f), t, false);
                if (AnimalLife.Add(go, goats ? "goat" : "sheep", AnimalLife.Kind.Grazer, 4f) != null) Grazers++;
            }
        }

        float farT;
        void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            float dt = Time.deltaTime, now = Time.time;
            if ((farT -= dt) <= 0f)
            {
                farT = 1f;
                foreach (var fl in flocks) { bool on = (fl.Centre - eye).sqrMagnitude < 320f * 320f; if (fl.Root.activeSelf != on) fl.Root.SetActive(on); }
                if (!villageFlock && Chapter1Village.Rebuilt)
                {
                    // the villagers bring their flock home with them
                    villageFlock = true;
                    var v = Chapter1Places.Spot("village");
                    Graze(v + new Vector3(-64f, 0f, 42f), false, 7);
                    Graze(v + new Vector3(62f, 0f, 56f), true, 5);
                    Debug.Log($"[CH1] the village's flock is home: {Grazers} sheep and goats now");
                }
            }
            // birds: round and round, rising and falling a little, wings beating (the vultures glide)
            foreach (var fl in flocks)
            {
                if (!fl.Root.activeSelf) continue;
                for (int i = 0; i < fl.Birds.Count; i++)
                {
                    fl.Phase[i] += fl.Speed[i] * dt * (30f / Mathf.Max(8f, fl.Radius));
                    float a = fl.Phase[i], r = fl.Radius * (0.75f + 0.25f * Mathf.Sin(a * 0.7f + i));
                    Vector3 p = fl.Centre + new Vector3(Mathf.Cos(a) * r, fl.Height + fl.Lift[i] + Mathf.Sin(a * 1.3f + i) * 2f, Mathf.Sin(a) * r);
                    Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(fl.Speed[i]);
                    fl.Birds[i].SetPositionAndRotation(p, Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, 0f, -18f * Mathf.Sign(fl.Speed[i])));
                    float beat = fl.Kind == Bird.Vulture ? Mathf.Sin(now * 1.2f + i) * 6f : Mathf.Sin(now * (fl.Kind == Bird.Crow ? 11f : 7f) + i * 1.7f) * 35f;
                    fl.Wings[i][0].localRotation = Quaternion.Euler(0f, 0f, beat); fl.Wings[i][1].localRotation = Quaternion.Euler(0f, 0f, -beat);
                }
            }
            // hares: a hop now and then about their spot; away at a run from whoever comes near, then back
            Vector3 pp = player != null ? player.transform.position : eye;
            foreach (var h in hares)
            {
                Vector3 d = h.T.position - pp; d.y = 0f;
                if (d.sqrMagnitude > 200f * 200f) continue;
                if (!h.Running && d.magnitude < 11f)
                {
                    h.Running = true; h.Fled = now; Bolted++;
                    Vector3 away = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
                    h.Goal = h.T.position + Quaternion.Euler(0f, R(-35f, 35f), 0f) * away * R(22f, 32f);
                }
                if (h.Running && now - h.Fled > 25f && d.magnitude > 40f) { h.Running = false; h.Goal = h.Home; }
                Vector3 to = h.Goal - h.T.position; to.y = 0f;
                if (to.magnitude < 0.3f)
                {
                    if ((h.Wait -= dt) > 0f) { Ground(h.T, 0f); continue; }
                    h.Wait = R(1.5f, 5f);
                    h.Goal = h.Running ? h.Goal : h.Home + new Vector3(R(-5f, 5f), 0f, R(-5f, 5f));
                    continue;
                }
                float sp = h.Running ? 9f : 1.3f;
                h.Hop += dt * (h.Running ? 9f : 5f);
                Vector3 step = to.normalized * Mathf.Min(to.magnitude, sp * dt);
                h.T.position += step;
                h.T.rotation = Quaternion.LookRotation(to);
                Ground(h.T, Mathf.Abs(Mathf.Sin(h.Hop)) * (h.Running ? 0.35f : 0.15f));
            }
            // fish: up and down their stretch under the water; now and then one leaps
            foreach (var f in fish)
            {
                Vector3 mid = (f.A + f.B) * 0.5f;
                if ((mid - eye).sqrMagnitude > 160f * 160f) { if (f.T.gameObject.activeSelf) f.T.gameObject.SetActive(false); continue; }
                if (!f.T.gameObject.activeSelf) f.T.gameObject.SetActive(true);
                f.U += f.Speed * dt;
                float u = Mathf.PingPong(f.U, 1f);
                bool back = Mathf.Repeat(f.U, 2f) > 1f;
                Vector3 p = Vector3.Lerp(f.A, f.B, u);
                // under the surface (the streams' runs 0.22 m under their level, over a bed 0.7 m under it; the sea at 0 swells)
                float surface = f.Sea ? 0f : f.Water - 0.22f, y = surface + (f.Sea ? -1.2f : -0.4f);
                if (now >= f.NextJump && f.Jump <= 0f) { f.Jump = 1f; Jumps++; f.NextJump = now + R(15f, 60f); }
                if (f.Jump > 0f)
                {
                    f.Jump -= dt * 1.4f;
                    float k = 1f - Mathf.Max(0f, f.Jump);
                    y = surface - 0.3f + Mathf.Sin(k * Mathf.PI) * (f.Sea ? 1.6f : 0.9f);
                }
                Vector3 fwd = (back ? f.A - f.B : f.B - f.A); fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                f.T.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.LookRotation(fwd.normalized) * Quaternion.Euler(f.Jump > 0f ? -40f * Mathf.Cos((1f - f.Jump) * Mathf.PI) : 0f, 0f, 0f));
                f.Tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(now * 9f + f.U * 50f) * 25f, 0f);
            }
        }

        static void Ground(Transform t, float lift)
        {
            var p = t.position;
            t.position = new Vector3(p.x, Chapter1Land.HeightAt(p.x, p.z) + lift, p.z);
        }
    }
}
