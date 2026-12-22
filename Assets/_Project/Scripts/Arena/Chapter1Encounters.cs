using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// What one comes upon on chapter I's roads, away from the places (now and then, one at a time, never the same twice
    /// running): a shepherd with wolves round him, a traveller robbed by Persians, a carter who asks to be escorted (three
    /// bands of bandits on the way), two peasants at blows (one asks what is going on and settles it), a cart on its side
    /// by the road. And Filon the pedlar, who walks the middle road with his donkey and sells blades.
    /// Online only the host's game makes them (the people and the enemies go to the others as the host's); split screen:
    /// round either player.
    /// </summary>
    public class Chapter1Encounters : MonoBehaviour
    {
        public static Chapter1Encounters Instance { get; private set; }
        Fighter player; GameHUD hud; ArenaBootstrap boot;

        public const float CheckEvery = 18f, Chance = 0.45f, Ahead = 78f, FarFromPlaces = 105f, Forget = 230f;
        public static readonly string[] Kinds = { "wolves", "persians", "escort", "quarrel", "cart" };

        public class Enc
        {
            public string Kind;
            public Vector3 At, Dir;                 // where, and the way along the road
            public readonly List<Fighter> People = new List<Fighter>();
            public readonly List<Fighter> Foes = new List<Fighter>();
            public readonly List<GameObject> Props = new List<GameObject>();
            public int Stage, Wave, Story;
            public bool Done, Paid, Engaged;
            public float Since, DoneAt;
            // the escort: the cart and its way
            public Transform Cart; public readonly List<AnimalLife> Horses = new List<AnimalLife>(); public readonly List<Transform> Wheels = new List<Transform>();
            public readonly List<Vector3> Path = new List<Vector3>(); public float Along, Length;
            // the overturned cart
            public Transform Pivot; public bool Righting;
        }
        public Enc Current { get; private set; }
        float check = 8f;
        string lastKind;
        /// <summary>For the tests: how many began and how many were seen through, by kind.</summary>
        public readonly Dictionary<string, int> Begun = new Dictionary<string, int>(), Ended = new Dictionary<string, int>();
        /// <summary>The tests: force the next one (kind), and make it come at the next check.</summary>
        public string Force;

        public static Chapter1Encounters Attach(GameObject host, Fighter p, GameHUD h, ArenaBootstrap b)
        {
            var c = host.AddComponent<Chapter1Encounters>();
            c.player = p; c.hud = h; c.boot = b;
            Instance = c;
            c.MakePedlar();
            return c;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Current != null) Clear(Current);
            if (Pedlar != null) Destroy(Pedlar.gameObject);
            if (donkey != null) Destroy(donkey);
        }

        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        static bool Host => Net == null || Net.IsHost;

        List<Fighter> Players()
        {
            var l = new List<Fighter> { player };
            if (SplitScreen.Second != null) l.Add(SplitScreen.Second);
            var av = Gladiator.Net.NetAvatars.Instance;
            if (av != null && Net != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null) l.Add(r.Fighter);
            return l;
        }
        float NearestPlayer(Vector3 at, out Fighter who)
        {
            float best = 1e9f; who = null;
            foreach (var f in Players()) if (f != null && f.IsAlive) { float d = Flat(f.transform.position - at); if (d < best) { best = d; who = f; } }
            return best;
        }
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
        static Vector3 OnGround(Vector3 p) { p.y = Chapter1Land.HeightAt(p.x, p.z); return p; }

        // ------------------------------------------------------------------ when and where
        void Update()
        {
            if (player == null) return;
            Walk();
            if (!Host) return;
            if (Current != null) { Tick(Current); return; }
            if ((check -= Time.deltaTime) > 0f) return;
            check = CheckEvery;
            if ((Chapter1LastNight.Instance != null && Chapter1LastNight.Instance.Running) || Chapter1Crossings.Busy) return; // (the last night: nothing else)
            if (AmbushDue() && TryAmbush()) return; // (the King's hunters first: they do not wait for a road)
            if (Force == null && Random.value > Chance) return;
            TryBegin();
        }

        /// <summary>Begins one ahead of a player who walks a road far from the places (not in a fight, not under the ground).</summary>
        public bool TryBegin()
        {
            if (Current != null || Chapter1Foes.Inside != null || !player.IsAlive) return false;
            var dir = Chapter1Director.Instance; if (dir != null && dir.Down) return false;
            Vector3 p = player.transform.position;
            if (p.y < Chapter1Places.Under + 100f) return false;
            foreach (var e in boot.Enemies) if (e != null && e.IsAlive && e.isActiveAndEnabled && Flat(e.transform.position - p) < 55f) { var ai = e.GetComponent<EnemyAI>(); if (ai != null && ai.enabled) return false; }
            if (!RoadAhead(p, player.transform.forward, out Vector3 at, out Vector3 along, out List<Vector3> path)) { if (Force != null) Debug.Log("[ENC] no road ahead here"); return false; }
            string kind = Force;
            if (kind == null) { do kind = Kinds[Random.Range(0, Kinds.Length)]; while (kind == lastKind); }
            Force = null;
            lastKind = kind;
            var enc = new Enc { Kind = kind, At = at, Dir = along, Since = Time.time };
            switch (kind)
            {
                case "wolves": Wolves(enc); break;
                case "persians": Robbers(enc); break;
                case "escort": Escort(enc, path); break;
                case "quarrel": Quarrel(enc); break;
                case "cart": Overturned(enc); break;
            }
            Current = enc;
            Begun[kind] = (Begun.TryGetValue(kind, out int n) ? n : 0) + 1;
            var fresh = new List<Fighter>(enc.People); fresh.AddRange(enc.Foes);
            if (Net != null) Gladiator.Net.NetArena.Instance?.AddBots(fresh);
            Debug.Log($"[ENC] {kind} at {at.x:0},{at.z:0} ({Flat(at - p):0} m ahead): {enc.People.Count} people, {enc.Foes.Count} foes");
            return true;
        }

        // ------------------------------------------------------------------ the hunters (a Persian band sent to kill him)
        /// <summary>Once every three days from the second: four or five Persians come for the Spartan wherever he walks in
        /// the open (a fact "ambush_N" of the quests keeps each three days' one, saved with the chapter).</summary>
        public const int AmbushFirstDay = 2, AmbushEvery = 3;
        static readonly string[] HunterNames = { "Bagoas", "Datis", "Otanes", "Megabazo", "Artafernes" };

        /// <summary>The three days' turn now (-1 before the second day).</summary>
        public static int AmbushTurn => Chapter1.Day < AmbushFirstDay ? -1 : (Chapter1.Day - AmbushFirstDay) / AmbushEvery;

        /// <summary>Tests: is the band due now.</summary>
        public bool AmbushIsDue => AmbushDue();

        bool AmbushDue()
        {
            int k = AmbushTurn;
            var Q = Chapter1Quests.Instance;
            if (k < 0 || Q == null || Q.Has("ambush_" + k)) return false;
            // not at the turn's very start: some hour of its first day (from mid-morning), or any time on the next two
            int dayIn = (Chapter1.Day - AmbushFirstDay) % AmbushEvery;
            float hour = 9f + ((k * 7919) % 9);
            return dayIn > 0 || Chapter1.Hour >= hour;
        }

        /// <summary>The band comes out of the land round him (not near the places, not under the ground, not in a fight).</summary>
        public bool TryAmbush()
        {
            if (Current != null || Chapter1Foes.Inside != null || !player.IsAlive) return false;
            var dir = Chapter1Director.Instance; if (dir != null && dir.Down) return false;
            if ((ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen) || Gladiator.Core.GameInput.Paused) return false; // (not in the middle of a talk)
            Vector3 p = player.transform.position;
            if (p.y < Chapter1Places.Under + 100f || Chapter1Gen.PixelY(p.z) > 606f) return false;
            foreach (var pl in Chapter1Gen.Places) { var s = Chapter1Places.Spot(pl.Id); if (s != Vector3.zero && Flat(s - p) < 70f + pl.R * Chapter1Gen.Cell) return false; }
            foreach (var e in boot.Enemies) if (e != null && e.IsAlive && e.isActiveAndEnabled && Flat(e.transform.position - p) < 55f) { var ai = e.GetComponent<EnemyAI>(); if (ai != null && ai.enabled) return false; }
            int turn = AmbushTurn;
            Chapter1Quests.Instance?.Set("ambush_" + turn, false);
            var enc = new Enc { Kind = "hunters", At = p, Dir = player.transform.forward, Since = Time.time, Engaged = true, Story = turn };
            int n = 4 + (turn % 2 == 0 ? 0 : 1) + (turn >= 3 ? 1 : 0); // four or five, six once he is a legend
            int wave = Mathf.Min(4, 1 + turn); // (the first band: plain Persians, a sergeant at their head; the Immortals come later)
            Vector3 back = -player.transform.forward; back.y = 0f; back = back.sqrMagnitude > 1e-4f ? back.normalized : Vector3.back;
            for (int k = 0; k < n; k++)
            {
                // in a half ring behind him and to his sides, 20-28 m off
                float a = (k - (n - 1) * 0.5f) * 38f + Random.Range(-8f, 8f);
                Vector3 at = OnGround(p + Quaternion.Euler(0f, a, 0f) * back * Random.Range(20f, 28f)) + Vector3.up * 0.2f;
                bool leader = k == 0, archer = k == n - 1;
                var f = boot.SpawnPersian(at, wave, 130 + k + turn * 7, leader && turn >= 1);
                Chapter1Director.Put(f, at);
                if (archer) { f.UnequipAll(); f.Equip(WeaponFactory.Create(WeaponLibrary.PersianBow)); }
                f.DisplayName = leader ? HunterNames[turn % HunterNames.Length] + ", cazador del Rey" : archer ? "Arquero cazador" : "Cazador persa";
                if (leader) f.Health.SetMax(f.Health.Max * (turn == 0 ? 1.3f : 1.5f));
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.OnlyTarget = Net != null || SplitScreen.Second != null ? null : player;
                if (ai != null && turn == 0) { ai.Aggression *= 0.8f; ai.HeavyChance *= 0.6f; } // (on the second day he may still wear his tunic only)
                enc.Foes.Add(f);
            }
            Current = enc;
            Begun["hunters"] = (Begun.TryGetValue("hunters", out int nb) ? nb : 0) + 1;
            if (Net != null) Gladiator.Net.NetArena.Instance?.AddBots(new List<Fighter>(enc.Foes));
            Banner("¡EMBOSCADA!", "EL REY PERSA HA PUESTO PRECIO A TU CABEZA");
            Say("¡AHI ESTA EL ESPARTANO! ¡EL GRAN REY PAGA EN ORO SU CABEZA! ¡QUE NO ESCAPE!", 4f, enc.Foes[0]);
            Debug.Log($"[ENC] hunters: turn {turn} (day {Chapter1.Day} {Chapter1.Hour:0.0} h): {n} Persians, wave {wave}, round {p.x:0},{p.z:0}");
            return true;
        }

        /// <summary>A point of a road some way ahead of <paramref name="p"/> (the way he looks), far from the places; the
        /// road on from there (for the escort).</summary>
        static bool RoadAhead(Vector3 p, Vector3 fwd, out Vector3 at, out Vector3 along, out List<Vector3> path)
        {
            at = along = Vector3.zero; path = null;
            fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            float best = 32f; List<Vector3> line = null; int bi = -1;
            foreach (var r in Chapter1Gen.Roads)
            {
                if (!r.Main || r.Hidden || r.Id == "thebes") continue;
                var pts = new List<Vector3>();
                foreach (var q in Chapter1Gen.Line(r.Pts)) pts.Add(new Vector3(Chapter1Gen.WorldX(q[0]), 0f, Chapter1Gen.WorldZ(q[1])));
                for (int i = 0; i < pts.Count; i++) { float d = Flat(pts[i] - p); if (d < best) { best = d; line = pts; bi = i; } }
            }
            if (line == null) return false;
            // which way along it is ahead
            int step = 1;
            if (bi + 1 < line.Count && bi > 0) step = Vector3.Dot(line[bi + 1] - line[bi - 1], fwd) >= 0f ? 1 : -1;
            else if (bi + 1 >= line.Count) step = -1;
            float run = 0f; int k = bi;
            while (k + step >= 0 && k + step < line.Count && run < Ahead) { run += Flat(line[k + step] - line[k]); k += step; }
            if (run < Ahead * 0.8f) return false;
            Vector3 c = line[k];
            foreach (var pl in Chapter1Gen.Places) { var s = Chapter1Places.Spot(pl.Id); if (s != Vector3.zero && Flat(s - c) < FarFromPlaces + pl.R * Chapter1Gen.Cell) return false; }
            if (Chapter1Gen.PixelY(c.z) > 606f) return false; // (not by the wall)
            int k2 = Mathf.Clamp(k + step, 0, line.Count - 1);
            along = line[k2] - line[k]; along.y = 0f; along = along.sqrMagnitude > 1e-4f ? along.normalized : fwd;
            at = OnGround(c);
            path = new List<Vector3>();
            for (int i = k; i >= 0 && i < line.Count; i += step) path.Add(line[i]);
            return true;
        }

        // ------------------------------------------------------------------ people
        Fighter Person(string name, int seed, Vector3 at, Vector3 face, bool woman, Color cloth, bool beard = true, System.Action<CharacterAppearance> tweak = null)
        {
            var a = CharacterAppearance.Random(new System.Random(seed), false);
            a.Name = name; a.Helmet = false;
            a.Femininity = woman ? 1f : 0f;
            a.Outfit = woman ? 2 : 1; a.Shirt = 1 + seed % 3;
            a.ClothOverride = cloth * (0.85f + 0.05f * (seed % 4));
            if (!woman && beard) a.Beard = 2 + (seed & 1);
            tweak?.Invoke(a);
            at = OnGround(at) + Vector3.up * 0.1f;
            face.y = 0f; if (face.sqrMagnitude < 1e-4f) face = Vector3.forward;
            var f = CharacterFactory.Create(name, a, at, Quaternion.LookRotation(face), player.TeamId, ArmorSet.Empty);
            if (f == null) return null;
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            f.Health.Unkillable = true; f.Harmless = true;
            Portraits.Tag(f, woman ? "Aldeana" : "Aldeano");
            return f;
        }

        static Vector3 Side(Vector3 dir) => Vector3.Cross(Vector3.up, dir).normalized;

        void Point(Enc e, Fighter f)
        {
            foreach (var ai in f.GetComponents<EnemyAI>()) if (ai != null) ai.enabled = true;
        }

        // ------------------------------------------------------------------ the shepherd and the wolves
        void Wolves(Enc e)
        {
            Vector3 s = Side(e.Dir);
            Vector3 at = e.At + s * 7f;
            var man = Person("Pastor", 7100 + Random.Range(0, 900), at, -s, false, new Color(0.55f, 0.5f, 0.38f));
            man.Equip(WeaponFactory.Create(WeaponLibrary.Club));
            e.People.Add(man);
            for (int k = 0; k < 3; k++)
            {
                float a = k * 120f + Random.Range(-20f, 20f);
                Vector3 wp = OnGround(at + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 4.5f) + Vector3.up * 0.2f;
                var w = WolfBody.Spawn(boot, wp, 40 + k, 1);
                var ai = w.GetComponent<EnemyAI>(); if (ai != null) ai.OnlyTarget = man;
                e.Foes.Add(w);
            }
            for (int k = 0; k < 4; k++)
            {
                var sh = ModelProps.Spawn(null, "sheep", OnGround(at + s * Random.Range(6f, 12f) + e.Dir * Random.Range(-6f, 6f)), 0.9f, Random.Range(0f, 360f));
                if (sh != null) { AnimalLife.Add(sh, "sheep", AnimalLife.Kind.Grazer); e.Props.Add(sh); }
            }
            Hold(man);
        }

        // ------------------------------------------------------------------ the traveller and the Persians
        void Robbers(Enc e)
        {
            Vector3 s = Side(e.Dir);
            Vector3 at = e.At + s * 4f;
            var man = Person("Viajero", 7300 + Random.Range(0, 900), at, e.Dir, false, new Color(0.5f, 0.36f, 0.28f));
            e.People.Add(man);
            var mule = ModelProps.Spawn(null, "horse", OnGround(at + e.Dir * 3f + s * 1.5f), 1.7f, Random.Range(0f, 360f), new Color(0.45f, 0.4f, 0.36f));
            if (mule != null) { AnimalLife.Add(mule, "horse", AnimalLife.Kind.Tethered); e.Props.Add(mule); }
            var bag = ModelProps.Spawn(null, "crates_sacks", OnGround(at - e.Dir * 2.5f), 0.8f, Random.Range(0f, 360f));
            if (bag != null) e.Props.Add(bag);
            int n = Random.value < 0.5f ? 2 : 3;
            for (int k = 0; k < n; k++)
            {
                Vector3 pp = OnGround(at + Quaternion.Euler(0f, k * 360f / n + 30f, 0f) * Vector3.forward * 3.2f) + Vector3.up * 0.2f;
                var f = boot.SpawnPersian(pp, 1, 60 + k);
                Chapter1Director.Put(f, pp); // (made at the height of the arena's floor: onto the land)
                f.DisplayName = "Saqueador persa";
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.OnlyTarget = man;
                e.Foes.Add(f);
            }
            Hold(man);
        }

        /// <summary>The one set upon: crouched, his arms up, turning to whoever comes at him.</summary>
        void Hold(Fighter man)
        {
            if (man == null) return;
            man.Spectator = false; // (the enemies must see him)
            man.SetCrouch(true); man.SetBlock(true);
        }

        // ------------------------------------------------------------------ the escort
        void Escort(Enc e, List<Vector3> way)
        {
            Vector3 s = Side(e.Dir);
            // its way: the road on from here, some 300 m (less where the road ends)
            float run = 0f;
            for (int i = 0; i < way.Count; i++)
            {
                if (i > 0) run += Flat(way[i] - way[i - 1]);
                e.Path.Add(way[i]);
                if (run > 320f) break;
            }
            e.Length = run;
            e.Cart = Chapter1Carts.Rig("EscortCart", 1, new Color(0.55f, 0.44f, 0.34f), e.Horses, e.Wheels);
            foreach (var col in e.Cart.GetComponentsInChildren<Collider>()) Destroy(col);
            PlaceCart(e, 0f, true);
            foreach (var l in e.Horses) l.Drive(0f, 1f);
            e.Props.Add(e.Cart.gameObject);
            var man = Person("Carretero Damon", 7500 + Random.Range(0, 900), e.At - s * 2.4f + e.Dir * 0.5f, -e.Dir, false, new Color(0.5f, 0.46f, 0.36f));
            man.Spectator = true;
            e.People.Add(man);
        }

        void PlaceCart(Enc e, float s, bool snap)
        {
            if (e.Cart == null || e.Path.Count < 2) return;
            float run = 0f;
            for (int i = 1; i < e.Path.Count; i++)
            {
                float d = Flat(e.Path[i] - e.Path[i - 1]);
                if (run + d >= s || i == e.Path.Count - 1)
                {
                    float t = d > 1e-3f ? Mathf.Clamp01((s - run) / d) : 0f;
                    Vector3 p = OnGround(Vector3.Lerp(e.Path[i - 1], e.Path[i], t));
                    Vector3 dir = e.Path[i] - e.Path[i - 1]; dir.y = 0f;
                    float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    Quaternion r = Quaternion.Euler(0f, snap ? yaw : Mathf.MoveTowardsAngle(e.Cart.eulerAngles.y, yaw, 60f * Time.deltaTime), 0f);
                    e.Cart.SetPositionAndRotation(p + Side(dir.normalized) * 1.6f, r); // (on the right of the road)
                    return;
                }
                run += d;
            }
        }

        void SeatCarter(Enc e, bool up)
        {
            var f = e.People.Count > 0 ? e.People[0] : null;
            if (f == null || e.Cart == null) return;
            if (up)
            {
                if (f.Controller != null) f.Controller.enabled = false;
                f.SetCrouch(false); f.SetBlock(false);
                f.OnBench = true;
                f.transform.SetParent(e.Cart, false);
                var poser = f.GetComponentInChildren<HumanoidPoser>();
                float lift = Mathf.Max(0.2f, Chapter1Carts.BenchY - (poser != null ? poser.HipHeight : 0.95f));
                f.transform.localPosition = new Vector3(-0.3f, lift, Chapter1Carts.BenchZ);
                f.transform.localRotation = Quaternion.identity;
            }
            else
            {
                f.OnBench = false;
                f.transform.SetParent(null, true);
                Vector3 at = OnGround(e.Cart.position - e.Cart.right * 1.7f - e.Cart.forward * 0.6f) + Vector3.up * 0.05f;
                f.transform.SetPositionAndRotation(at, Quaternion.LookRotation(e.Cart.right));
                if (f.Controller != null) f.Controller.enabled = true;
                f.SetCrouch(true); f.SetBlock(true);
            }
        }

        static readonly float[] WaveAt = { 0.22f, 0.52f, 0.8f };
        static readonly int[] WaveSize = { 2, 3, 3 };

        void TickEscort(Enc e)
        {
            if (e.Stage == 0 || e.Done) return;
            // a band upon them: wait till it is down
            if (e.Foes.Count > 0)
            {
                bool any = false; foreach (var f in e.Foes) if (f != null && f.IsAlive) any = true;
                if (any) { foreach (var l in e.Horses) l?.Drive(0f, Time.deltaTime); return; }
                foreach (var f in e.Foes) if (f != null) Destroy(f.gameObject, 20f);
                e.Foes.Clear();
                Say("¡SE VAN! ¡SIGAMOS, ESPARTANO!", 2.5f, e.People[0]);
                SeatCarter(e, true);
            }
            if (e.Wave < WaveAt.Length && e.Along >= WaveAt[e.Wave] * e.Length) { Band(e); return; }
            // on, while a player keeps near the cart
            float near = NearestPlayer(e.Cart.position, out _);
            float speed = near < 32f ? Chapter1Carts.Pace : 0f;
            e.Along = Mathf.Min(e.Length, e.Along + speed * Time.deltaTime);
            PlaceCart(e, e.Along, false);
            foreach (var l in e.Horses) l?.Drive(speed, Time.deltaTime);
            foreach (var w in e.Wheels) if (w != null) w.Rotate(Vector3.right, speed * Time.deltaTime / Chapter1Carts.WheelR * Mathf.Rad2Deg, Space.Self);
            if (e.Along >= e.Length - 0.1f) { e.Done = true; Reward(e); }
        }

        /// <summary>Bandits out of the scrub ahead of the cart: the carter gets down behind it.</summary>
        void Band(Enc e)
        {
            int n = WaveSize[e.Wave];
            e.Wave++;
            Vector3 fwd = e.Cart.forward, s = Side(fwd);
            for (int k = 0; k < n; k++)
            {
                Vector3 at = OnGround(e.Cart.position + fwd * Random.Range(16f, 24f) + s * ((k % 2 == 0 ? 1f : -1f) * Random.Range(6f, 11f))) + Vector3.up * 0.2f;
                var f = boot.SpawnBandit(at, 70 + e.Wave * 5 + k, 2 + e.Wave / 2);
                Chapter1Director.Put(f, at);
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.OnlyTarget = Net != null || SplitScreen.Second != null ? null : player;
                e.Foes.Add(f);
            }
            if (Net != null) Gladiator.Net.NetArena.Instance?.AddBots(new List<Fighter>(e.Foes));
            SeatCarter(e, false);
            foreach (var l in e.Horses) l?.Drive(0f, 1f);
            Banner(e.Wave == WaveSize.Length ? "¡LA ULTIMA BANDA!" : "¡BANDIDOS!", "DEFIENDE EL CARRO (" + e.Wave + " DE " + WaveSize.Length + ")");
            Debug.Log($"[ENC] escort: band {e.Wave} of {WaveSize.Length} ({n} bandits) at {e.Along:0} of {e.Length:0} m");
        }

        // ------------------------------------------------------------------ the quarrel
        static readonly string[][] Stories =
        {
            new[] { "Demeas", "Pirro",
                "¡ESTE LADRON ME ROBO UNA CABRA, ESPARTANO! LA TIENE ATADA DETRAS DE SU CHOZA.",
                "¡MENTIRA! SU CABRA SE METIO EN MI CAMPO Y SE COMIO LA CEBADA DE TODO EL INVIERNO. ME LA QUEDO HASTA QUE ME LA PAGUE.",
                "LA CABRA ES DE DEMEAS: DEVUELVESELA.", "PIRRO TIENE RAZON: QUE DEMEAS PAGUE LA CEBADA.", "YO PAGO LA CEBADA (10 DRACMAS). FIN DE LA PELEA." },
            new[] { "Calias", "Nearco",
                "¡NEARCO ME VENDIO UN ASNO COJO POR SANO, ESPARTANO! ¡QUIERO MIS DRACMAS!",
                "¡EL ASNO ESTABA SANO CUANDO SE LO LLEVO! LO HABRA REVENTADO A PALOS. UN TRATO ES UN TRATO.",
                "NEARCO TE ENGAÑO: DEVUELVELE LAS DRACMAS.", "UN TRATO ES UN TRATO, CALIAS.", "YO OS DOY 10 DRACMAS Y OS DAIS LA MANO." },
        };

        void Quarrel(Enc e)
        {
            Vector3 s = Side(e.Dir);
            e.Story = Random.Range(0, Stories.Length);
            var st = Stories[e.Story];
            Vector3 c = e.At + s * 5f;
            var a = Person(st[0], 7700 + Random.Range(0, 900), c - e.Dir * 0.85f, e.Dir, false, new Color(0.6f, 0.52f, 0.4f));
            var b = Person(st[1], 7900 + Random.Range(0, 900), c + e.Dir * 0.85f, -e.Dir, false, new Color(0.46f, 0.42f, 0.5f));
            a.Spectator = false; b.Spectator = false;
            e.People.Add(a); e.People.Add(b);
            var goat = ModelProps.Spawn(null, e.Story == 0 ? "goat" : "horse", OnGround(c + s * 4f), e.Story == 0 ? 0.9f : 1.6f, Random.Range(0f, 360f), e.Story == 0 ? (Color?)null : new Color(0.5f, 0.45f, 0.4f));
            if (goat != null) { AnimalLife.Add(goat, e.Story == 0 ? "goat" : "horse", AnimalLife.Kind.Tethered); e.Props.Add(goat); }
        }

        float blowT;
        void TickQuarrel(Enc e)
        {
            if (e.Done || e.People.Count < 2) return;
            var a = e.People[0]; var b = e.People[1];
            if (a == null || b == null) return;
            if (Chapter1Things.Instance != null && Chapter1Things.Instance.TalkingWith != null && e.People.Contains(Chapter1Things.Instance.TalkingWith)) return; // (they stop while one talks to them)
            a.SetFacing(b.transform.position - a.transform.position); b.SetFacing(a.transform.position - b.transform.position);
            if ((blowT -= Time.deltaTime) > 0f) return;
            blowT = Random.Range(0.9f, 1.8f);
            var who = Random.value < 0.5f ? a : b;
            if (Flat(a.transform.position - b.transform.position) > 1.9f) { who.Move((who == a ? b : a).transform.position - who.transform.position); return; }
            who.TryAttack(Random.value < 0.2f ? AttackType.Kick : AttackType.Light);
        }

        // ------------------------------------------------------------------ the overturned cart
        void Overturned(Enc e)
        {
            Vector3 s = Side(e.Dir);
            Vector3 at = OnGround(e.At + s * 6.5f);
            float yaw = Mathf.Atan2(e.Dir.x, e.Dir.z) * Mathf.Rad2Deg + Random.Range(-15f, 15f);
            var shafted = new List<AnimalLife>();
            var cart = Chapter1Carts.Rig("OverturnedCart", 1, new Color(0.58f, 0.46f, 0.38f), shafted);
            foreach (var l in shafted) if (l != null) DestroyImmediate(l.gameObject); // (the horse is out of the shafts, beside it)
            foreach (var col in cart.GetComponentsInChildren<Collider>()) Destroy(col);
            var pivot = new GameObject("CartOverturned").transform;
            Quaternion yr = Quaternion.Euler(0f, yaw, 0f);
            pivot.SetPositionAndRotation(at + yr * new Vector3(0.75f, 0f, 0f), yr);
            cart.SetParent(pivot, false);
            cart.localPosition = new Vector3(-0.75f, 0f, 0f); cart.localRotation = Quaternion.identity;
            pivot.rotation = yr * Quaternion.Euler(0f, 0f, -82f); // on its side, its wheels to the road
            e.Pivot = pivot;
            e.Props.Add(pivot.gameObject);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = OnGround(at + yr * new Vector3(Random.Range(1.5f, 3.5f), 0f, Random.Range(-2f, 2f)));
                var go = i == 0 ? ModelProps.Spawn(null, "crates_sacks", p, 0.9f, Random.Range(0f, 360f)) : ModelProps.Spawn(null, "greek_amphora", p + Vector3.up * 0.25f, 0.65f, Random.Range(0f, 360f), null, false);
                if (go == null) continue;
                if (i > 0) go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 90f);
                e.Props.Add(go);
            }
            var horse = ModelProps.Spawn(null, "horse", OnGround(at - e.Dir * 6f), 2.05f, yaw + 70f, new Color(0.58f, 0.46f, 0.38f));
            if (horse != null) { AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered); e.Props.Add(horse); }
            var man = Person("Mercader Lisicles", 8100 + Random.Range(0, 900), at - s * 2.8f + e.Dir * 2f, s, false, new Color(0.62f, 0.3f, 0.22f));
            man.Spectator = true;
            e.People.Add(man);
        }

        IEnumerator RightCart(Enc e)
        {
            if (e.Righting || e.Pivot == null) yield break;
            e.Righting = true;
            busyTalk = true;
            Vector3 face = e.Pivot.position - player.transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) player.SetFacing(face);
            Vector3 stand = OnGround(e.Pivot.position - e.Pivot.right * 2.4f) + Vector3.up * 0.1f;
            if (player.Controller != null) { player.Controller.enabled = false; player.transform.position = stand; player.Controller.enabled = true; }
            hud?.ShowMessage("EMPUJAS CON TODAS TUS FUERZAS...", 2f);
            Quaternion from = e.Pivot.rotation, to = Quaternion.Euler(0f, from.eulerAngles.y, 0f);
            var man = e.People.Count > 0 ? e.People[0] : null;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
            {
                if (e.Pivot == null) { busyTalk = false; yield break; }
                player.Move(Vector3.zero);
                float k = t < 0.35f ? t * 0.35f : 0.12f + (t - 0.35f) / 0.65f * 0.88f; // a heave, and over it comes
                e.Pivot.rotation = Quaternion.Slerp(from, to, k * k * (3f - 2f * k));
                yield return null;
            }
            if (e.Pivot != null) e.Pivot.rotation = to;
            Gladiator.Audio.AudioManager.At3D("door_open", e.Pivot != null ? e.Pivot.position : player.transform.position, 0.7f);
            busyTalk = false;
            e.Done = true;
            Reward(e);
        }
        bool busyTalk;

        // ------------------------------------------------------------------ every frame
        void Tick(Enc e)
        {
            float near = NearestPlayer(e.At, out Fighter who);
            if (e.Kind == "escort" && e.Cart != null) near = Mathf.Min(near, NearestPlayer(e.Cart.position, out who));
            // gone far away: it is over (seen through or not)
            if (near > Forget || (e.Done && Time.time - e.DoneAt > 40f && near > 70f)) { Clear(e); Current = null; return; }
            // the ones set upon turn to the players once they come near (or strike)
            if (!e.Engaged && (e.Kind == "wolves" || e.Kind == "persians"))
            {
                bool hit = false; foreach (var f in e.Foes) if (f != null && f.Health.Current < f.Health.Max - 0.5f) hit = true;
                if (near < 16f || hit)
                {
                    e.Engaged = true;
                    foreach (var f in e.Foes) { var ai = f != null ? f.GetComponent<EnemyAI>() : null; if (ai != null) ai.OnlyTarget = Net != null || SplitScreen.Second != null ? null : player; }
                    var v = e.People.Count > 0 ? e.People[0] : null;
                    if (v != null) Say(e.Kind == "wolves" ? "¡AYUDA, ESPARTANO! ¡LOS LOBOS ME VAN A DESPEDAZAR EL REBAÑO!" : "¡ESPARTANO! ¡ESTOS PERROS PERSAS ME QUIEREN ROBAR TODO LO QUE TENGO!", 3f, v);
                }
            }
            if (!e.Done && (e.Kind == "wolves" || e.Kind == "persians" || e.Kind == "hunters") && e.Foes.Count > 0)
            {
                bool any = false; foreach (var f in e.Foes) if (f != null && f.IsAlive) any = true;
                if (!any) { e.Done = true; if (e.People.Count > 0 && e.People[0] != null) { e.People[0].SetCrouch(false); e.People[0].SetBlock(false); } if (near < 45f || e.Kind == "hunters") Reward(e); }
            }
            // the people look at whoever comes near
            if (!e.Done || Time.time - e.DoneAt < 40f)
                foreach (var f in e.People)
                {
                    if (f == null || f.OnBench || (e.Kind == "quarrel" && !e.Done) || who == null) continue;
                    if (!e.Done && (e.Kind == "wolves" || e.Kind == "persians")) continue;
                    Vector3 to = who.transform.position - f.transform.position; to.y = 0f;
                    if (to.magnitude < 25f && to.sqrMagnitude > 0.01f) f.SetFacing(to);
                }
            if (e.Kind == "escort") TickEscort(e);
            if (e.Kind == "quarrel") TickQuarrel(e);
        }

        void Reward(Enc e)
        {
            if (e.Paid) return;
            e.Paid = true; e.DoneAt = Time.time;
            Ended[e.Kind] = (Ended.TryGetValue(e.Kind, out int n) ? n : 0) + 1;
            var man = e.People.Count > 0 ? e.People[0] : null;
            int coins = 0, xp = 0; string line = null;
            switch (e.Kind)
            {
                case "wolves": coins = 3; xp = 30; line = "¡LOS DIOSES TE BENDIGAN, ESPARTANO! NO TENGO MUCHO, PERO TOMA ESTAS DRACMAS... Y ESTE QUESO, QUE DA FUERZAS."; player.Health.Heal(player.Health.Max * 0.2f); break;
                case "persians": coins = 3; xp = 35; line = "¡MALDITOS PERSAS! SIN TI ME HABRIAN DEJADO SIN NADA. ACEPTA ESTO, TE LO HAS GANADO."; break;
                case "escort": coins = 8; xp = 40; Supplies.Bandages += 2; line = "¡LLEGAMOS ENTEROS! NUNCA HABIA VISTO PELEAR ASI. AQUI TIENES LO PROMETIDO, Y QUE HERMES TE GUARDE EN EL CAMINO."; SeatCarter(e, true); break;
                case "hunters":
                {
                    coins = 6 + 2 * Mathf.Min(e.Story, 4); xp = 90 + 20 * Mathf.Min(e.Story, 4);
                    // the first leader to fall wears the King's scales (if he has neither room nor need, the next one)
                    string scales = null;
                    var Qh = Chapter1Quests.Instance;
                    if (Qh != null && !Qh.Has("hunter_scales"))
                    {
                        scales = Chapter1Loot.Give(player, "escamas_cazador");
                        if (scales != null) Qh.Set("hunter_scales", false);
                    }
                    Chapter1Loot.Drachmas += coins;
                    hud?.ShowMessage("EN EL CINTO DEL CAZADOR: UNA ORDEN CON EL SELLO DEL REY Y " + coins + " DARICOS (TIENES " + Chapter1Loot.Drachmas + ")" + (scales != null ? "\nY SU CORAZA DE ESCAMAS: " + scales : ""), 5f);
                    Debug.Log($"[ENC] hunters' leader: +{coins} darics, scales: {scales ?? "-"}");
                    coins = 0; // (already paid and told)
                    break;
                }
                case "cart": coins = 0; xp = 0; line = "¡DE UN SOLO EMPUJON! ERES FUERTE COMO UN BUEY, ESPARTANO. NO TENGO DRACMAS, PERO TOMA ESTA VENDA LIMPIA, POR SI ACASO."; Supplies.Bandages++; break;
            }
            if (coins > 0) Chapter1Loot.Drachmas += coins;
            if (xp > 0) Gladiator.Progression.Experience.Gain(xp, "encuentro en el camino: " + e.Kind);
            if (line != null && man != null) Say(line, 4.5f, man);
            string extra = e.Kind == "cart" ? "+1 VENDAJE" : e.Kind == "escort" ? "+2 VENDAJES" : "";
            if (coins > 0) hud?.ShowMessage("+" + coins + " DRACMAS (TIENES " + Chapter1Loot.Drachmas + ")" + (extra.Length > 0 ? "  " + extra : ""), 3.5f);
            else if (extra.Length > 0) hud?.ShowMessage(extra + "  (" + Supplies.BandageLabel + ")", 3.5f);
            Chapter1Saver.Instance?.Save();
            Debug.Log($"[ENC] {e.Kind} seen through: +{coins} drachmas, +{xp} xp");
        }

        void Clear(Enc e)
        {
            var gone = new List<Fighter>(e.People); gone.AddRange(e.Foes);
            if (Net != null) Gladiator.Net.NetArena.Instance?.RemoveBots(gone);
            foreach (var f in e.People) if (f != null) { if (f.OnBench) f.transform.SetParent(null, true); Destroy(f.gameObject); }
            foreach (var f in e.Foes) if (f != null) { boot.Enemies.Remove(f); Destroy(f.gameObject); }
            foreach (var g in e.Props) if (g != null) Destroy(g);
            Debug.Log($"[ENC] {e.Kind} gone (done={e.Done})");
        }

        void Say(string line, float secs, Fighter who)
        {
            string name = who != null ? who.DisplayName.ToUpperInvariant() : "";
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(name, line, secs); else hud?.ShowMessage(name + ": " + line, secs);
        }
        void Banner(string title, string sub)
        {
            hud?.ShowBanner(title, sub, new Color(1f, 0.55f, 0.3f));
            StartCoroutine(BannerOff());
        }
        IEnumerator BannerOff() { yield return new WaitForSeconds(3f); hud?.HideBanner(); }

        // ------------------------------------------------------------------ talking to them (Chapter1Things asks)
        /// <summary>The nearest one of these people one can talk to, nearer than <paramref name="reach"/>.</summary>
        public Fighter Talkable(Vector3 p, float reach)
        {
            Fighter best = null; float bd = reach;
            void Try(Fighter f) { if (f == null || !f.isActiveAndEnabled || f.OnBench) return; float d = Vector3.Distance(f.transform.position, p); if (d < bd) { bd = d; best = f; } }
            Try(Pedlar);
            if (Current != null && !busyTalk)
            {
                var e = Current;
                if ((e.Kind == "wolves" || e.Kind == "persians") && !e.Done) return best;
                foreach (var f in e.People) Try(f);
            }
            return best;
        }

        bool Mine(Fighter man) => man != null && (man == Pedlar || (Current != null && Current.People.Contains(man)));

        public bool Greet(Fighter man, out string hello)
        {
            hello = null;
            if (!Mine(man)) return false;
            if (man == Pedlar) { hello = Random.value < 0.5f ? "¡SALUD, HOPLITA! FILON EL BUHONERO, PARA SERVIRTE. ¿UNA CUCHILLA? ¿VENDAS? ¿UN ARCO? POCO, PERO BARATO." : "¡ESPARTANO! JUSTO A QUIEN BUSCABA. LLEVO COSAS QUE TE VAN A SERVIR EN EL CAMINO."; return true; }
            var e = Current;
            switch (e.Kind)
            {
                case "escort": hello = e.Stage == 0 ? "¡ESPARTANO! LOS DIOSES TE MANDAN. LLEVO ACEITE Y GRANO CAMINO ADELANTE, PERO DICEN QUE HAY BANDIDOS EMBOSCADOS. ¿ME ACOMPAÑARIAS? TE PAGARE BIEN." : e.Done ? "¡GRACIAS OTRA VEZ, ESPARTANO!" : "¡VAMOS, VAMOS! NO TE ALEJES DEL CARRO."; break;
                case "quarrel": hello = e.Done ? "YA ESTA, ESPARTANO. GRACIAS POR PONER PAZ." : "¡QUE NADIE SE META! ...AH, UN ESPARTANO. ¡TU DIRAS QUIEN TIENE RAZON!"; break;
                case "cart": hello = e.Done ? "¡GRACIAS, ESPARTANO! YA PUEDO SEGUIR MI CAMINO." : "¡AY, MI CARRO! UNA RUEDA SE METIO EN UN BACHE Y SE VOLCO. SOLO NO PUEDO LEVANTARLO... ¿ME AYUDAS?"; break;
                default: hello = "GRACIAS POR TODO, ESPARTANO. QUE LOS DIOSES TE ACOMPAÑEN."; break;
            }
            return true;
        }

        /// <summary>The menu of what one can say to one of these people (false: not one of them).</summary>
        public bool Converse(Fighter man, string said)
        {
            if (!Mine(man)) return false;
            var T = Chapter1Things.Instance;
            var opts = new List<ChoiceMenu.Option>();
            string title = man.DisplayName.ToUpperInvariant();
            System.Action bye = () => { };
            if (man == Pedlar)
            {
                System.Action home = () => T?.Converse(man, "¿ALGO MAS, HOPLITA?");
                opts.Add(new ChoiceMenu.Option { Label = "¿QUE VENDES?", OnChoose = () => T?.WareList(man, "NO LLEVO MUCHO, PERO TODO SIRVE: UNA CUCHILLA, VENDAS LIMPIAS, ALGUN REMEDIO Y UN ARCO DE CAZA.", PedlarWares, -1f, home) });
                opts.Add(new ChoiceMenu.Option { Label = "¿Y ESAS ARMAS PERSAS?", OnChoose = () => T?.WareList(man, "DE LOS MUERTOS DEL CAMINO, NO PREGUNTES. A LOS PERSAS NO LES VAN A HACER FALTA.", PedlarPersian, 1.15f, home) });
                opts.Add(new ChoiceMenu.Option { Label = "QUIERO VENDERTE ALGO.", OnChoose = () => T?.Selling(man, "A VER... TE DOY POCO, QUE CARGAR PESA.", home) });
                opts.Add(new ChoiceMenu.Option { Label = "¿QUE SE CUENTA POR LOS CAMINOS?", OnChoose = () => T?.Converse(man, PedlarNews[Random.Range(0, PedlarNews.Length)]) });
            }
            else
            {
                var e = Current;
                if (e.Kind == "escort" && e.Stage == 0)
                {
                    opts.Add(new ChoiceMenu.Option { Label = "TE ACOMPAÑO. EN MARCHA.", OnChoose = () => { e.Stage = 1; SeatCarter(e, true); hud?.ShowMessage("ESCOLTA EL CARRO: NO TE ALEJES DE EL", 3.5f); Say("¡GRACIAS! SON UNOS " + Mathf.RoundToInt(e.Length / 10f) * 10 + " PASOS. SI VIENEN, PROTEGE EL CARRO.", 3.5f, man); Debug.Log("[ENC] escort: on the way"); } });
                    opts.Add(new ChoiceMenu.Option { Label = "AHORA NO PUEDO.", OnChoose = () => T?.Converse(man, "LO ENTIENDO... ESPERARE A QUE PASE ALGUIEN MAS. O REZARE.") });
                }
                else if (e.Kind == "quarrel" && !e.Done)
                {
                    var st = Stories[e.Story];
                    opts.Add(new ChoiceMenu.Option { Label = "¿QUE SUCEDE AQUI?", OnChoose = () => { e.Stage = 1; T?.Converse(man, e.People[0].DisplayName.ToUpperInvariant() + ": " + st[2] + "  " + e.People[1].DisplayName.ToUpperInvariant() + ": " + st[3]); } });
                    if (e.Stage >= 1)
                    {
                        opts.Add(new ChoiceMenu.Option { Label = st[4], OnChoose = () => Settle(e, 0) });
                        opts.Add(new ChoiceMenu.Option { Label = st[5], OnChoose = () => Settle(e, 1) });
                        opts.Add(new ChoiceMenu.Option { Label = st[6], Enabled = Chapter1Loot.Drachmas >= 15, OnChoose = () => Settle(e, 2) });
                    }
                }
                else if (e.Kind == "cart" && !e.Done)
                    opts.Add(new ChoiceMenu.Option { Label = "TE AYUDO A ENDEREZARLO.", OnChoose = () => StartCoroutine(RightCart(e)) });
            }
            opts.Add(new ChoiceMenu.Option { Label = "ADIOS.", OnChoose = bye });
            ChoiceMenu.Ensure().Open(title, opts, bye, said);
            return true;
        }

        /// <summary>The quarrel settled: 0 for the first, 1 for the second, 2 the player pays and both are friends again.</summary>
        void Settle(Enc e, int how)
        {
            if (e.Done) return;
            e.Done = true; e.Paid = true; e.DoneAt = Time.time;
            Ended["quarrel"] = (Ended.TryGetValue("quarrel", out int n) ? n : 0) + 1;
            var a = e.People[0]; var b = e.People[1];
            var win = how == 1 ? b : a; var lose = how == 1 ? a : b;
            int coins = 0, xp = 25;
            if (how == 2)
            {
                Chapter1Loot.Drachmas -= 10; xp = 50; Supplies.Potions++;
                Say("¿PAGAS TU?... BUENO, ASI NADIE PIERDE. TOMA, ESPARTANO: UNA POCION DE MI MUJER, PARA LAS HERIDAS. Y TU, DAME LA MANO.", 5f, a);
                hud?.ShowMessage("-10 DRACMAS  +1 POCION DE VIDA  (QUEDAN CONTENTOS LOS DOS)", 3.5f);
            }
            else
            {
                coins = 5; Chapter1Loot.Drachmas += coins;
                Say("¡LO SABIA! LOS ESPARTANOS SON JUSTOS. TOMA, POR LA MOLESTIA.", 4f, win);
                StartCoroutine(Sulk(lose));
                hud?.ShowMessage("+" + coins + " DRACMAS (TIENES " + Chapter1Loot.Drachmas + ")", 3.5f);
            }
            foreach (var f in e.People) if (f != null) { f.SetCrouch(false); f.SetBlock(false); }
            Gladiator.Progression.Experience.Gain(xp, "la pelea del camino");
            Chapter1Saver.Instance?.Save();
            Debug.Log($"[ENC] quarrel settled ({how}): +{coins} drachmas, +{xp} xp");
        }

        IEnumerator Sulk(Fighter f)
        {
            yield return new WaitForSeconds(4.5f);
            if (f == null) yield break;
            Say("¡BAH! ¡ESPARTANOS! SIEMPRE DEL LADO DEL QUE MAS GRITA...", 3f, f);
            Vector3 away = f.transform.position - player.transform.position; away.y = 0f; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            for (float t = 0f; t < 9f && f != null; t += Time.deltaTime) { f.Move(away * 0.45f); f.SetFacing(away); yield return null; }
        }

        // ------------------------------------------------------------------ Filon the pedlar
        public Fighter Pedlar { get; private set; }
        GameObject donkey; AnimalLife donkeyLife;
        readonly List<Vector3> route = new List<Vector3>();
        float routeAt, routeLen; int routeDir = 1;
        public static readonly string[] PedlarWares = { "w:cuchillo", "w:garrote", "bandage", "potion", "w:arco_caza" };
        /// <summary>What he takes off the Persian dead (sold a bit above its worth: a pedlar's price).</summary>
        public static readonly string[] PedlarPersian = { "w:akinakes", "w:daga_persa", "w:lanza_persa", "w:maza_persa", "w:sagaris", "w:arco_persa", "w:arco_escita", "s:taka", "s:spara" };
        static readonly string[] PedlarNews =
        {
            "DICEN QUE EL HERRERO DEL CAMINO DEL CENTRO COMPRA TODO EL HIERRO QUE LE LLEVES. YO NO LE VENDO: ES MI COMPETENCIA.",
            "EN LA CASA DE PIEDRA SOBRE EL MIRADOR DEL ESTE VIVE UN FILOSOFO. HABLA CON LAS ESTRELLAS. A MI NO ME CONTESTA NI EL SALUDO.",
            "POR LOS CAMINOS HAY CARROS VOLCADOS, PASTORES CON LOBOS, PERSAS QUE ROBAN... ANDA CON LOS OJOS ABIERTOS, Y LA MANO EN LA ESPADA.",
            "LOS CARRETEROS PAGAN BIEN A QUIEN LOS ESCOLTA. SI ALGUNO TE PIDE COMPAÑIA, ACEPTA: ES DINERO FACIL... SI SOBREVIVES.",
        };
        public Vector3 PedlarAt => Pedlar != null ? Pedlar.transform.position : Vector3.zero;

        void MakePedlar()
        {
            foreach (var r in Chapter1Gen.Roads)
            {
                if (r.Id != "center") continue;
                foreach (var q in Chapter1Gen.Line(r.Pts)) if (q[1] >= 262f && q[1] <= 598f) route.Add(new Vector3(Chapter1Gen.WorldX(q[0]), 0f, Chapter1Gen.WorldZ(q[1])));
            }
            for (int i = 1; i < route.Count; i++) routeLen += Flat(route[i] - route[i - 1]);
            if (route.Count < 2) return;
            routeAt = routeLen * 0.35f;
            Vector3 at = RouteAt(routeAt, out Vector3 dir);
            Pedlar = Person("Filon el buhonero", 8800, at, dir, false, new Color(0.3f, 0.42f, 0.35f), true, a => { a.Beard = 3; a.HairStyle = 0; a.HairColor = 2; a.Fat = 0.45f; a.Muscle = 0.55f; a.Outfit = 2; a.Shirt = 2; });
            Portraits.Tag(Pedlar, "Buhonero");
            if (Pedlar == null) return;
            Pedlar.Spectator = true;
            Pedlar.MoveSpeed = 3.2f;
            donkey = ModelProps.Spawn(null, "horse", OnGround(at - dir * 2f), 1.55f, 0f, new Color(0.46f, 0.43f, 0.4f));
            if (donkey != null)
            {
                donkeyLife = AnimalLife.Add(donkey, "horse", AnimalLife.Kind.Tethered);
                donkeyLife.SetRidden(true);
                // the packs on its back
                var bags = ModelProps.Spawn(donkey.transform, "crates_sacks", donkey.transform.position + Vector3.up * 1.05f, 0.55f, 90f);
                if (bags != null) bags.transform.localPosition = new Vector3(0f, bags.transform.localPosition.y, 0f);
            }
            Debug.Log($"[ENC] Filon the pedlar walks the middle road ({routeLen:0} m)");
        }

        Vector3 RouteAt(float s, out Vector3 dir)
        {
            float run = 0f;
            for (int i = 1; i < route.Count; i++)
            {
                float d = Flat(route[i] - route[i - 1]);
                if (run + d >= s || i == route.Count - 1)
                {
                    float t = d > 1e-3f ? Mathf.Clamp01((s - run) / d) : 0f;
                    dir = route[i] - route[i - 1]; dir.y = 0f; dir = dir.normalized;
                    return OnGround(Vector3.Lerp(route[i - 1], route[i], t) + Side(dir) * 3.2f); // (by the road's edge, not in its middle)
                }
                run += d;
            }
            dir = Vector3.forward; return route[0];
        }

        float pauseT;
        /// <summary>He walks up and down the middle road, stops for anyone near him (and a while now and then).</summary>
        void Walk()
        {
            if (Pedlar == null) return;
            float near = NearestPlayer(Pedlar.transform.position, out Fighter who);
            bool talking = Chapter1Things.Instance != null && Chapter1Things.Instance.TalkingWith == Pedlar;
            bool far = near > 185f;
            if (far)
            {
                // out of the world while nobody is near: he goes on along the road all the same
                if (Pedlar.gameObject.activeSelf) { Pedlar.gameObject.SetActive(false); if (donkey != null) donkey.SetActive(false); }
                Advance(1.3f * Time.deltaTime);
                return;
            }
            if (!Pedlar.gameObject.activeSelf)
            {
                Vector3 at = RouteAt(routeAt, out Vector3 d0);
                if (Pedlar.Controller != null) Pedlar.Controller.enabled = false;
                Pedlar.transform.SetPositionAndRotation(at + Vector3.up * 0.1f, Quaternion.LookRotation(d0 * routeDir));
                if (Pedlar.Controller != null) Pedlar.Controller.enabled = true;
                Pedlar.gameObject.SetActive(true);
                if (donkey != null) { donkey.SetActive(true); donkey.transform.position = OnGround(at - d0 * routeDir * 2f); }
            }
            bool stop = near < 7f || talking || (pauseT -= Time.deltaTime) > 0f;
            if (pauseT < -60f) pauseT = Random.Range(6f, 14f); // a rest now and then
            Vector3 goal = RouteAt(Mathf.Clamp(routeAt + routeDir * 3f, 0f, routeLen), out _);
            Vector3 to = goal - Pedlar.transform.position; to.y = 0f;
            if (stop)
            {
                Pedlar.Move(Vector3.zero);
                if (who != null && near < 10f) { Vector3 l = who.transform.position - Pedlar.transform.position; l.y = 0f; if (l.sqrMagnitude > 0.01f) Pedlar.SetFacing(l); }
            }
            else
            {
                if (to.magnitude < 2.5f) Advance(3f);
                Pedlar.Move(to.normalized * 0.4f); Pedlar.SetFacing(to);
            }
            if (donkey != null)
            {
                Vector3 back = Pedlar.transform.position - Pedlar.transform.forward * 2.1f + Pedlar.transform.right * 0.5f;
                back = OnGround(back);
                Vector3 mv = back - donkey.transform.position; mv.y = 0f;
                float sp = stop ? 0f : Mathf.Min(mv.magnitude * 2f, 2f);
                donkey.transform.position = Vector3.Lerp(donkey.transform.position, back, Mathf.Clamp01(Time.deltaTime * 2.5f));
                Vector3 face = Pedlar.transform.position - donkey.transform.position; face.y = 0f;
                if (face.sqrMagnitude > 0.05f) donkey.transform.rotation = Quaternion.Slerp(donkey.transform.rotation, Quaternion.LookRotation(-face) , Time.deltaTime * 3f); // (the model faces its -z)
                donkeyLife?.Drive(sp, Time.deltaTime);
            }
        }

        void Advance(float by)
        {
            routeAt += by * routeDir;
            if (routeAt >= routeLen) { routeAt = routeLen; routeDir = -1; pauseT = Random.Range(8f, 16f); }
            else if (routeAt <= 0f) { routeAt = 0f; routeDir = 1; pauseT = Random.Range(8f, 16f); }
        }

        // ------------------------------------------------------------------ the tests
        /// <summary>Tests: the escort's cart straight to its next stop (its next band, or the end).</summary>
        public void SkipEscort()
        {
            var e = Current; if (e == null || e.Kind != "escort" || e.Stage == 0) return;
            float next = e.Wave < WaveAt.Length ? WaveAt[e.Wave] * e.Length : e.Length;
            e.Along = next; PlaceCart(e, e.Along, true);
        }
        public void ForceEnd() { if (Current != null) { Clear(Current); Current = null; } }
        public IEnumerator Right() { if (Current != null && Current.Kind == "cart") yield return RightCart(Current); }
        public void SettleNow(int how) { if (Current != null && Current.Kind == "quarrel") Settle(Current, how); }
    }
}
