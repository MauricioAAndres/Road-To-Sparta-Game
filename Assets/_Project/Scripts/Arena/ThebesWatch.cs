using System.Collections.Generic;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The people of chapter II. The watch: Thebans in blue and Persians at the gates, the posts and the camp (they stand
    /// and look about) and in patrols along the roads and the streets (they walk their round by the clock, so every game
    /// of a party sees them in the same place without telling one another). At night, while the group goes in, they see:
    /// a man standing at 17 m (7.5 crouching; less among the vines, more by a fire), ahead of them only, if nothing is in
    /// between; the longer and closer, the surer, and when sure the group is found. Pantites and his three hoplites follow
    /// the first player (their leader) along his steps, crouching when he does. By day the city's people walk its streets.
    /// </summary>
    public class ThebesWatch : MonoBehaviour
    {
        public static ThebesWatch Instance { get; private set; }

        public class Guard
        {
            public Fighter F; public string Id; public bool Persian;
            public Vector3[] Path; public float[] Cum; public float Len, Speed, Offset;
            public Vector3 Post, Face; public bool Sentry;
            public float Suspicion; public Vector3 Looking;
            public bool Roused;
            public int Slot; // in its patrol's file
        }
        public readonly List<Guard> Guards = new List<Guard>();
        public readonly List<Fighter> Group = new List<Fighter>();   // Pantites and the three
        public readonly List<Fighter> Folk = new List<Fighter>();    // the city's people
        public Fighter Keeper { get; private set; }
        public static readonly string[] GroupNames = { "Pantites, el mensajero", "Maron", "Alfeo", "Eurito" };

        Fighter player; ArenaBootstrap boot;
        /// <summary>Is anybody watching for the group (the night they go in)?</summary>
        public bool Watching;
        /// <summary>The most suspicious guard's certainty (0..1) and who.</summary>
        public float Alert { get; private set; }
        public Guard AlertBy { get; private set; }
        public System.Action<Guard, Fighter> OnFound;
        public int Found { get; private set; }
        /// <summary>The group's trail: the leader's steps, newest last.</summary>
        readonly List<Vector3> trail = new List<Vector3>();
        public enum GroupMode { Outside, Follow, Tavern, Gone }
        public GroupMode Mode = GroupMode.Outside;

        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }

        public static ThebesWatch Attach(GameObject host, Fighter p, ArenaBootstrap b)
        {
            var w = host.AddComponent<ThebesWatch>();
            w.player = p; w.boot = b;
            Instance = w;
            w.Spawn();
            return w;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ who is there
        static Vector3 P(float X, float Y) => ThebesGen.At(X, Y, 0.1f);
        static Vector3[] Path(params float[] a) { var r = new Vector3[a.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = P(a[i * 2], a[i * 2 + 1]); return r; }

        void Spawn()
        {
            var M = ThebesCity.Marks;
            int n = 0;
            void Sentry(string mark, bool persian, string name = null)
            {
                if (!M.TryGetValue(mark, out var at)) return;
                var f = persian ? boot.SpawnPersian(at, 1 + n % 2, 200 + n) : boot.SpawnGreekFoe(at, 40 + n, 2);
                Tame(f, name ?? (persian ? "Centinela persa" : "Guardia tebano"));
                Place(f, at);
                var face = ThebesCity.Faces.TryGetValue(mark, out var fc) ? fc : Vector3.forward;
                Guards.Add(new Guard { F = f, Id = mark, Persian = persian, Post = at, Face = face, Sentry = true });
                n++;
            }
            foreach (var s in new[] { "g_boeotia0", "g_boeotia1", "g_proitide0", "g_proitide1", "g_neita0", "g_neita1", "g_homoloide0", "g_homoloide1", "g_electra_in0", "g_cadmea0", "g_cadmea1", "g_barracks0", "g_barracks1", "g_btower0", "g_btower1", "g_jail0", "g_jail1", "g_agora0", "g_agora1" }) Sentry(s, false);
            foreach (var s in new[] { "post1_0", "post1_1", "post2_0", "post2_1", "g_pcamp0", "g_pcamp1", "g_pcamp2", "g_pcamp3", "g_palace0", "g_palace1", "g_ctower0", "g_ctower1", "g_pcamp4", "g_pcamp5", "g_pcamp6", "g_pcamp7" }) Sentry(s, true, s.StartsWith("g_palace") ? "Inmortal" : null);
            // the patrols: (who, men, speed, the road, how far along it they start)
            Patrol("pa_north", false, 3, 1f, 0f, Path(700, 96, 704, 200, 692, 320, 712, 420, 734, 500, 745, 532));
            Patrol("pa_fields", true, 2, 0.9f, 120f, Path(430, 130, 560, 200, 700, 300, 820, 330, 980, 290, 1080, 262));
            Patrol("pa_east", true, 3, 0.95f, 60f, Path(1080, 272, 1150, 340, 1196, 395, 1100, 450, 1000, 470, 900, 482, 800, 478, 748, 470));
            Patrol("pa_west", false, 2, 0.85f, 0f, Path(300, 330, 420, 400, 520, 440, 690, 420));
            Patrol("pa_wall", false, 2, 0.9f, 40f, Path(580, 532, 745, 528, 960, 536, 1050, 562, 1110, 598));
            Patrol("pa_inner", false, 2, 0.8f, 30f, Path(760, 568, 830, 572, 900, 575, 990, 583));
            Patrol("pa_agora", false, 2, 0.9f, 0f, Path(640, 732, 830, 732, 830, 880, 640, 880, 640, 732));
            Patrol("pa_cadmea", true, 2, 0.8f, 20f, Path(700, 872, 692, 930, 672, 985));
            Patrol("pa_east_city", false, 2, 0.9f, 80f, Path(830, 808, 920, 820, 1040, 834, 1130, 842));
            // the group, outside the frontier wall at their fire
            for (int i = 0; i < GroupNames.Length; i++)
            {
                Vector3 at = M.TryGetValue("msg" + i, out var m) ? m : P(888 + i * 2, 46);
                var f = Man(GroupNames[i], 8800 + i * 41, at, i == 0);
                f.SetFacing(Vector3.back);
                Group.Add(f);
            }
            // Ismenias behind his counter
            if (M.TryGetValue("tavern_keeper", out var kp))
            {
                var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(777), false);
                look.Name = "Ismenias"; look.Helmet = false; look.Outfit = 1; look.Shirt = 2; look.ClothOverride = new Color(0.55f, 0.45f, 0.3f); look.Beard = 3;
                Keeper = CharacterFactory.Create("Ismenias, el tabernero", look, kp, Quaternion.LookRotation(Vector3.back), player.TeamId, Gladiator.Character.ArmorSet.Empty);
                Keeper.Health.Unkillable = true; Keeper.Harmless = true; Keeper.Spectator = true;
            }
            Debug.Log($"[TEB] the watch: {Guards.Count} guards ({Guards.FindAll(g => g.Sentry).Count} at their posts), the group of {Group.Count} outside the wall");
        }

        void Patrol(string id, bool persian, int men, float speed, float offset, Vector3[] path)
        {
            var cum = new float[path.Length];
            for (int i = 1; i < path.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(Flat(path[i]), Flat(path[i - 1]));
            for (int k = 0; k < men; k++)
            {
                var f = persian ? boot.SpawnPersian(path[0], 1 + k % 2, 260 + Guards.Count) : boot.SpawnGreekFoe(path[0], 60 + Guards.Count, 2);
                Tame(f, persian ? "Patrulla persa" : "Ronda tebana");
                var g = new Guard { F = f, Id = id, Persian = persian, Path = path, Cum = cum, Len = cum[cum.Length - 1], Speed = speed, Offset = offset - k * 1.9f, Slot = k };
                Guards.Add(g);
                Place(f, PatrolAt(g, Thebes.Clock, out _));
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>A guard that only watches (its fighting wits off until somebody strikes it).</summary>
        public static void Tame(Fighter f, string name)
        {
            f.DisplayName = name;
            var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false;
        }

        Fighter Man(string name, int seed, Vector3 at, bool messenger)
        {
            var look = Prologue.SpartanLook(name, seed);
            look.Helmet = false;
            look.ClothOverride = messenger ? new Color(0.42f, 0.36f, 0.3f) : new Color(0.36f, 0.35f, 0.33f) * (0.9f + 0.05f * (seed % 3));
            var f = CharacterFactory.Create(name, look, at, Quaternion.identity, player.TeamId, Gladiator.Character.ArmorSet.Empty);
            f.Equip(WeaponFactory.Create(WeaponLibrary.Kopis));
            f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
            if (boot != null) boot.BotLooks[f] = look; // (a fight online shows him in the other games)
            return f;
        }

        // ------------------------------------------------------------------ the rounds
        /// <summary>Where a patrolman is at this hour (there and back along its road; the hour is the whole party's).</summary>
        public static Vector3 PatrolAt(Guard g, double clock, out Vector3 dir)
        {
            // 1.4 m a real second walking: the clock runs 48 game seconds a real one
            float s = (float)((clock * 3600.0 / 48.0 * 1.25 * g.Speed + g.Offset) % (2.0 * g.Len));
            if (s < 0f) s += 2f * g.Len;
            bool back = s > g.Len;
            float u = back ? 2f * g.Len - s : s;
            int i = 1;
            while (i < g.Cum.Length - 1 && g.Cum[i] < u) i++;
            float t = Mathf.InverseLerp(g.Cum[i - 1], g.Cum[i], u);
            Vector3 p = Vector3.Lerp(g.Path[i - 1], g.Path[i], t);
            dir = Flat(g.Path[i] - g.Path[i - 1]).normalized * (back ? -1f : 1f);
            p.y = ThebesGen.HeightAt(p.x, p.z) + 0.1f;
            return p;
        }

        float lookT, folkT;
        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            double clock = Thebes.Clock;
            Vector3 me = player.transform.position;
            Share(dt);
            bool party = Net != null && ThebesDirector.Leads && Thebes.Director != null;
            for (int gi = 0; gi < Guards.Count; gi++)
            {
                var g = Guards[gi];
                var f = g.F;
                if (f == null || !f.IsAlive) continue;
                if (away.Contains(gi)) { if (f.gameObject.activeSelf) f.gameObject.SetActive(false); continue; } // the leader's game shows him
                // far off: asleep (they keep their round, and take it up again where it has got to)
                bool near = (f.transform.position - me).sqrMagnitude < 200f * 200f || (g.Path != null && (PatrolAt(g, clock, out _) - me).sqrMagnitude < 200f * 200f)
                            || (party && Thebes.Director.NearestPlayer(f.transform.position) < 200f); // (online: near any of the party)
                if (f.gameObject.activeSelf != near) f.gameObject.SetActive(near);
                if (!near) continue;
                if (g.Roused) continue; // fighting: its own wits
                if (f.KnockedOut) continue; // out cold where he fell (taken from behind)
                if (Takedown.Helping(f)) continue; // going to wake a comrade knocked out
                Vector3 target, face;
                if (g.Sentry)
                {
                    target = g.Post;
                    float sweep = Mathf.Sin(Time.time * 0.35f + g.Post.x * 0.13f) * 40f;
                    face = Quaternion.Euler(0f, sweep, 0f) * g.Face;
                }
                else target = PatrolAt(g, clock, out face);
                if (g.Suspicion > 0.35f && g.Looking != Vector3.zero) { face = g.Looking - f.transform.position; target = f.transform.position; }
                Vector3 to = target - f.transform.position; to.y = 0f;
                if (to.magnitude > 8f) { Place(f, target); to = Vector3.zero; }
                f.WalkMode = true;
                if (to.magnitude > 0.35f) { f.Move(to.normalized * Mathf.Clamp(to.magnitude / 1.2f, 0.35f, 1f)); f.SetFacing(to.magnitude > 1f ? to : face); }
                else { f.Move(Vector3.zero); f.SetFacing(face); }
            }
            Rouse();
            if ((lookT -= dt) <= 0f) { Look(0.1f); lookT = 0.1f; }
            Lead(dt);
            if ((folkT -= dt) <= 0f) { folkT = 0.25f; People(); }
            WalkFolk(dt);
        }

        public static void Place(Fighter f, Vector3 at)
        {
            if (f.InActivity) f.StopActivity();
            f.Controller.enabled = false;
            f.transform.position = at + Vector3.up * 0.1f;
            f.Controller.enabled = true;
        }

        // ------------------------------------------------------------------ the guards online
        // Calm, every game walks them by the clock and nobody needs telling. Roused, knocked out, dead or waking a comrade,
        // the leader's own is the one that counts: he is shown to the others as the co-op rivals are, and theirs is put
        // away ("TBG": which ones). The council's sentries are in it too (from SentryBase on).
        const int SentryBase = 1000;
        readonly HashSet<int> shared = new HashSet<int>(); // the leader's
        readonly HashSet<int> away = new HashSet<int>();   // the others'
        float shareT, tellT;
        public int SharedNow => shared.Count;
        public int AwayNow => away.Count;
        public bool SentryAway(int k) => away.Contains(SentryBase + k);

        Fighter ByIndex(int i)
        {
            if (i < SentryBase) return i >= 0 && i < Guards.Count ? Guards[i].F : null;
            var m = ThebesMain.Instance; int k = i - SentryBase;
            return m != null && k < m.Sentries.Count ? m.Sentries[k] : null;
        }
        public int IndexOf(Fighter f)
        {
            int i = Guards.FindIndex(g => g.F == f);
            if (i >= 0) return i;
            i = ThebesMain.Instance != null ? ThebesMain.Instance.Sentries.IndexOf(f) : -1;
            return i >= 0 ? SentryBase + i : -1;
        }

        void Share(float dt)
        {
            var na = Gladiator.Net.NetArena.Instance;
            if (Net == null || !ThebesDirector.Leads || na == null || (shareT -= dt) > 0f) return;
            shareT = 0.1f;
            bool news = false;
            int sentries = ThebesMain.Instance != null ? ThebesMain.Instance.Sentries.Count : 0;
            for (int n = 0; n < Guards.Count + sentries; n++)
            {
                int i = n < Guards.Count ? n : SentryBase + n - Guards.Count;
                var f = ByIndex(i);
                if (f == null) continue;
                bool hot = !f.IsAlive || f.KnockedOut || Takedown.Helping(f) || i < SentryBase && Guards[i].Roused;
                if (hot && shared.Add(i)) { na.AddBots(new List<Fighter> { f }); news = true; }
                else if (!hot && shared.Remove(i)) { na.RemoveBots(new List<Fighter> { f }); news = true; }
            }
            if ((tellT -= 0.1f) > 0f && !news) return;
            tellT = 2f;
            Net.Send("TBG", string.Join(",", shared));
        }

        public void OnAway(string list)
        {
            if (ThebesDirector.Leads) return;
            var now = new HashSet<int>();
            foreach (var s in list.Split(',')) if (int.TryParse(s, out int i)) now.Add(i);
            foreach (int i in away)
            {
                var f = now.Contains(i) ? null : ByIndex(i);
                if (f == null) continue;
                // calm again: back on his round here
                f.gameObject.SetActive(true);
                if (f.KnockedOut) f.WakeUp(0f);
                f.Health.Heal(f.Health.Max);
                if (i < SentryBase) Place(f, Guards[i].Sentry ? Guards[i].Post : PatrolAt(Guards[i], Thebes.Clock, out _));
            }
            away.Clear();
            foreach (int i in now) { away.Add(i); var f = ByIndex(i); if (f != null && f.gameObject.activeSelf) f.gameObject.SetActive(false); }
        }

        /// <summary>A guest takes a guard from behind: the leader's game does it to its own.</summary>
        public bool SendTakedown(Fighter f, bool kill, Vector3 dir)
        {
            int i = IndexOf(f);
            if (i < 0 || Net == null) return false;
            Net.Send("TBTKD", i + "|" + (kill ? 1 : 0) + "|" + Gladiator.Net.NetSession.F(dir.x) + "|" + Gladiator.Net.NetSession.F(dir.z));
            return true;
        }

        public void OnTakedown(int from, string payload)
        {
            var a = payload.Split('|');
            if (!ThebesDirector.Leads || a.Length < 4 || !int.TryParse(a[0], out int i)) return;
            var f = ByIndex(i);
            var r = Gladiator.Net.NetAvatars.Instance != null ? Gladiator.Net.NetAvatars.Instance.Remote(from) : null;
            if (f == null || r == null || !f.IsAlive || f.KnockedOut) return;
            if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
            Takedown.Apply(r.Fighter, f, a[1] == "1", new Vector3(Gladiator.Net.NetSession.PF(a[2]), 0f, Gladiator.Net.NetSession.PF(a[3])));
        }

        /// <summary>A guard struck (by day, as one of the city's men): those near turn on the striker.</summary>
        void Rouse()
        {
            if (!ThebesDirector.Leads)
            {
                // (the leader's game rouses them: ThebesAlarm.Raise told it)
                for (int i = 0; i < Guards.Count; i++) { var f = Guards[i].F; if (f != null && f.IsAlive && !away.Contains(i) && f.Health.Current < f.Health.Max - 0.01f) f.Health.Heal(f.Health.Max); }
                return;
            }
            foreach (var g in Guards)
            {
                if (g.Roused || g.F == null || !g.F.IsAlive || g.F.Health.Current >= g.F.Health.Max - 0.01f) continue;
                Vector3 at = g.F.transform.position;
                foreach (var o in Guards)
                {
                    if (o.Roused || o.F == null || !o.F.IsAlive || (o.F.transform.position - at).magnitude > 30f) continue;
                    o.Roused = true;
                    var ai = o.F.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = true;
                }
                Thebes.Director?.Say("¡A LAS ARMAS! ¡UN ESPIA!", 2.5f);
                Debug.Log($"[TEB] a guard was struck ({g.Id}): the watch near it fights");
            }
        }

        /// <summary>A man of the city struck here: the guards within <paramref name="r"/> m (on their feet) fight. Returns them.</summary>
        public List<Fighter> RouseNear(Vector3 at, float r)
        {
            var l = new List<Fighter>();
            foreach (var g in Guards)
            {
                var f = g.F;
                if (f == null || !f.IsAlive || f.KnockedOut || !f.gameObject.activeInHierarchy) continue;
                if ((f.transform.position - at).magnitude > r) continue;
                if (!g.Roused) { g.Roused = true; var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = true; }
                l.Add(f);
            }
            return l;
        }

        /// <summary>The hunt over: this guard back to his post or round, his wits off (lying beaten, he stays down).</summary>
        public void Settle(Fighter f)
        {
            var g = Guards.Find(o => o.F == f);
            if (g == null || f == null) return;
            g.Roused = false; g.Suspicion = 0f; g.Looking = Vector3.zero;
            var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false;
            if (f.IsAlive) f.Health.Heal(f.Health.Max); // (else, hurt and calm, it would cry out again)
        }

        /// <summary>Back to their posts and rounds, their wits off (after the group was found, or a fight).</summary>
        public void Calm()
        {
            foreach (var g in Guards)
            {
                g.Suspicion = 0f; g.Looking = Vector3.zero;
                if (g.F == null) continue;
                if (!g.F.IsAlive) continue;
                if (g.F.KnockedOut) g.F.WakeUp(0f);
                g.Roused = false;
                var ai = g.F.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false;
                g.F.Health.Heal(g.F.Health.Max);
                Place(g.F, g.Sentry ? g.Post : PatrolAt(g, Thebes.Clock, out _));
            }
            Alert = 0f; AlertBy = null;
        }

        // ------------------------------------------------------------------ seeing
        /// <summary>How far a guard sees this man now (0: not at all).</summary>
        public static float Range(Fighter t, bool night)
        {
            float r = night ? (t.Crouching ? 7.5f : 17f) : (t.Crouching ? 16f : 34f);
            Vector3 p = t.transform.position;
            if (t.Crouching && ThebesLand.InVines(p)) r *= 0.55f;
            if (night) { bool lit = false; foreach (var l in ThebesCity.Lights) if ((l - p).sqrMagnitude < 9f * 9f) { lit = true; break; }
                if (!lit) foreach (var l in ThebesCity.Torches) if ((l - p).sqrMagnitude < 6f * 6f) { lit = true; break; }
                if (lit) r *= 1.6f; }
            if (night && ThebesCity.InTavern(p)) r = 0f;
            return r;
        }

        readonly List<Fighter> watched = new List<Fighter>();
        void Look(float dt)
        {
            if (!Watching) { if (Alert > 0f) { Alert = 0f; AlertBy = null; foreach (var g in Guards) g.Suspicion = 0f; } return; }
            watched.Clear();
            if (player.IsAlive) watched.Add(player);
            var n = Net;
            if (Mode == GroupMode.Follow && (n == null || n.IsHost)) foreach (var f in Group) if (f != null && f.gameObject.activeSelf) watched.Add(f);
            bool night = Thebes.Night;
            float top = 0f; Guard topG = null;
            foreach (var g in Guards)
            {
                if (g.F == null || !g.F.IsAlive || !g.F.gameObject.activeSelf || g.Roused) continue;
                if (g.F.KnockedOut) { g.Suspicion = 0f; continue; } // out cold: sees nothing
                Vector3 eye = g.F.transform.position + Vector3.up * 1.6f, fw = g.F.transform.forward;
                bool seen = false;
                foreach (var t in watched)
                {
                    Vector3 tp = t.transform.position + Vector3.up * (t.Crouching ? 0.6f : 1.1f);
                    Vector3 d = tp - eye; float dist = new Vector3(d.x, 0f, d.z).magnitude;
                    float range = Range(t, night);
                    if (dist > range) continue;
                    float ang = Vector3.Angle(fw, new Vector3(d.x, 0f, d.z));
                    bool heard = dist < (t.Crouching ? 1.0f : 2.6f); // crouching, close behind him he still hears nothing (a takedown)
                    if (ang > 62f && !heard) continue;
                    if (!heard && Blocked(eye, tp, t)) continue;
                    seen = true;
                    g.Looking = t.transform.position;
                    g.Suspicion += dt * (0.9f + 3.2f * (1f - dist / Mathf.Max(0.1f, range))) * (heard ? 3f : 1f);
                    if (g.Suspicion >= 1f) { Found++; Debug.Log($"[TEB] {g.F.DisplayName} ({g.Id}) found {t.DisplayName} at {dist:0.0} m (range {range:0.0}, crouching {t.Crouching})"); g.Suspicion = 0f; OnFound?.Invoke(g, t); return; }
                    break;
                }
                if (!seen) g.Suspicion = Mathf.Max(0f, g.Suspicion - dt * 0.3f);
                if (g.Suspicion > top) { top = g.Suspicion; topG = g; }
            }
            Alert = top; AlertBy = topG;
        }

        static readonly RaycastHit[] hits = new RaycastHit[16];
        static bool Blocked(Vector3 a, Vector3 b, Fighter target)
        {
            Vector3 d = b - a; float len = d.magnitude;
            int c = Physics.RaycastNonAlloc(a, d / len, hits, len - 0.4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < c; i++)
            {
                var col = hits[i].collider;
                if (col is CharacterController || col.GetComponentInParent<Fighter>() != null) continue; // men do not hide men
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ the group
        /// <summary>Who they follow: the first player (the host online; on the others' games his copy).</summary>
        public Fighter Leader
        {
            get
            {
                var n = Net;
                if (n == null || n.IsHost) return player;
                var av = GetComponent<Gladiator.Net.NetAvatars>();
                if (av != null) foreach (var r in av.Remotes) if (r != null && r.PlayerId == 1 && r.Fighter != null) return r.Fighter;
                return player;
            }
        }

        /// <summary>All four at once to a place (the cuts), behind one another.</summary>
        public void PutGroup(Vector3 at, Vector3 behind)
        {
            behind.y = 0f; behind = behind.sqrMagnitude > 0.01f ? behind.normalized : Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, behind);
            for (int i = 0; i < Group.Count; i++)
            {
                var f = Group[i]; if (f == null) continue;
                if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
                Vector3 p = at + behind * (2f + i * 1.3f) + side * ((i % 2 == 0) ? 0.7f : -0.7f);
                p.y = ThebesGen.HeightAt(p.x, p.z) + 0.1f;
                if (ThebesCity.InTavern(at)) p.y = at.y;
                Place(f, p);
                f.SetCrouch(false);
                f.SetFacing(-behind);
            }
            trail.Clear();
        }

        /// <summary>Into the tavern: each to his seat at the tables.</summary>
        public void SeatGroup()
        {
            for (int i = 0; i < Group.Count; i++)
            {
                var f = Group[i]; if (f == null) continue;
                if (!ThebesCity.Marks.TryGetValue("tavern_seat" + i, out var s)) continue;
                f.SetCrouch(false);
                Place(f, s);
                f.SetFacing(ThebesCity.Faces.TryGetValue("tavern_seat" + i, out var fc) ? fc : Vector3.forward);
                f.TryActivity(Fighter.ActSitGround, true);
            }
        }

        void Lead(float dt)
        {
            if (ThebesMain.Instance != null && ThebesMain.Instance.InFight) return; // fighting: their own heads move them
            if (Mode != GroupMode.Follow) { foreach (var f in Group) if (f != null && !f.InActivity) f.Move(Vector3.zero); return; }
            var lead = Leader;
            if (lead == null) return;
            Vector3 lp = lead.transform.position;
            if (trail.Count == 0 || (trail[trail.Count - 1] - lp).sqrMagnitude > 0.6f * 0.6f) { trail.Add(lp); if (trail.Count > 120) trail.RemoveAt(0); }
            bool crouch = lead.Crouching;
            for (int i = 0; i < Group.Count; i++)
            {
                var f = Group[i]; if (f == null) continue;
                if (f.InActivity) f.StopActivity();
                // the point of his steps 2.4 m behind him, and 1.4 m more for each
                float want = 2.4f + i * 1.4f, run = 0f;
                Vector3 goal = trail.Count > 0 ? trail[0] : lp;
                for (int t = trail.Count - 1; t > 0; t--)
                {
                    run += Vector3.Distance(trail[t], trail[t - 1]);
                    if (run >= want) { goal = trail[t - 1]; break; }
                }
                Vector3 to = goal - f.transform.position; to.y = 0f;
                float far = (lp - f.transform.position).magnitude;
                if (far > 45f) { Place(f, goal); continue; }
                f.SetCrouch(crouch);
                f.WalkMode = !crouch && to.magnitude < 2.5f; // crouching is slow enough: walking on top of it they would lose him
                if (to.magnitude > 0.5f && far > 1.6f) { f.Move(to.normalized * Mathf.Clamp01(to.magnitude / 1.5f + 0.3f)); f.SetFacing(to); }
                else { f.Move(Vector3.zero); f.SetFacing(lp - f.transform.position); }
            }
        }

        // ------------------------------------------------------------------ the city's people (by day)
        class Walker { public Fighter F; public Vector3[] Path; public float At; public int Dir = 1; public float Pause; public bool Stall; }
        readonly List<Walker> walkers = new List<Walker>();
        bool folkOut;

        void People()
        {
            bool day = !Thebes.Night && Thebes.Director != null && Thebes.Director.Has("tavern");
            if (day == folkOut) return;
            folkOut = day;
            if (day && walkers.Count == 0) MakeFolk();
            foreach (var w in walkers) if (w.F != null) w.F.gameObject.SetActive(day);
            Debug.Log($"[TEB] the city's people {(day ? "out in the streets" : "at home")}: {walkers.Count}");
        }

        void MakeFolk()
        {
            var rng = new System.Random(55);
            Color[] cloth = { new Color(0.8f, 0.76f, 0.66f), new Color(0.6f, 0.5f, 0.36f), new Color(0.5f, 0.56f, 0.6f), new Color(0.7f, 0.45f, 0.3f), new Color(0.75f, 0.7f, 0.5f) };
            string[] names = { "Ciudadano", "Ciudadana", "Mercader", "Esclavo", "Aguador", "Alfarero" };
            int n = 0;
            void One(Vector3[] path, bool stall)
            {
                var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(900 + n * 13), rng.NextDouble() < 0.35);
                look.Helmet = false; look.Outfit = 1; look.Shirt = 1 + n % 3; look.ClothOverride = cloth[n % cloth.Length];
                string name = look.Femininity > 0.5f ? "Ciudadana" : names[n % names.Length];
                var f = CharacterFactory.Create(name, look, path[0], Quaternion.identity, 50, Gladiator.Character.ArmorSet.Empty);
                f.Health.Unkillable = true; f.Harmless = true; f.Civilian = true;
                walkers.Add(new Walker { F = f, Path = path, At = (float)rng.NextDouble() * (path.Length - 1), Stall = stall });
                Folk.Add(f);
                n++;
            }
            int wk = 0;
            if (!ThebesCrowd.Enabled) // (with the crowd, it walks the streets and the agora's aisles: only the keepers here)
            foreach (var r in ThebesGen.Roads)
            {
                if (!r.Paved) continue;
                // the alleys and every other street: no one walks them end to end
                if (r.Rank == 2 || (r.Rank == 1 && (wk++ % 2) == 1)) continue;
                int many = r.Width >= 7f ? 3 : 1;
                for (int i = 0; i < many; i++) { var pts = new Vector3[r.Pts.Length]; for (int k = 0; k < pts.Length; k++) pts[k] = P(r.Pts[k].x + (i - 1) * 1.6f, r.Pts[k].y); One(pts, false); }
            }
            // the agora's people walk its aisles (between the stalls, not through them)
            for (int wi = 0; wi < (ThebesCrowd.Enabled ? 0 : ThebesCity.AgoraWalks.Count); wi++)
            {
                var wpath = ThebesCity.AgoraWalks[wi];
                var pts = new Vector3[wpath.Length];
                for (int k = 0; k < pts.Length; k++) pts[k] = P(wpath[k].x, wpath[k].y);
                One(pts, false);
                if (wi < 4) One(pts, false); // the busiest aisles: two at a time
            }
            for (int i = 0; i < 14; i += 2) if (ThebesCity.Marks.TryGetValue("stall" + i, out var s)) One(new[] { s }, true);
            // a keeper behind one in three of the market's later stalls
            for (int i = 0; i < ThebesCity.MarketMoreStalls; i += 3) if (ThebesCity.Marks.TryGetValue("mstall" + i, out var s)) One(new[] { s }, true);
            // a keeper behind every other stall of the agora's
            for (int i = 0; i < ThebesCity.AgoraStalls; i += 2) if (ThebesCity.Marks.TryGetValue("astall" + i, out var s)) One(new[] { s }, true);
        }

        void WalkFolk(float dt)
        {
            if (!folkOut) return;
            Vector3 me = player.transform.position;
            foreach (var w in walkers)
            {
                var f = w.F; if (f == null || !f.gameObject.activeSelf) continue;
                if ((f.transform.position - me).sqrMagnitude > 150f * 150f) { f.Move(Vector3.zero); continue; }
                // a cart coming: out of its way till it has passed
                Vector3 fl = ThebesAlarm.Flee(f); // struck: away from whoever did it
                if (fl != Vector3.zero) { f.WalkMode = false; f.Move(fl); f.SetFacing(fl); continue; }
                var tr = ThebesTraffic.Instance;
                Vector3 dv = tr != null ? tr.Dodge(f) : Vector3.zero;
                if (dv != Vector3.zero) { f.WalkMode = false; f.Move(dv); f.SetFacing(-dv); continue; }
                if (w.Stall || w.Path.Length < 2) { f.Move(Vector3.zero); continue; }
                if (w.Pause > 0f) { w.Pause -= dt; f.Move(Vector3.zero); continue; }
                int next = Mathf.Clamp(Mathf.RoundToInt(w.At) + w.Dir, 0, w.Path.Length - 1);
                Vector3 to = w.Path[next] - f.transform.position; to.y = 0f;
                if (to.magnitude < 1.2f)
                {
                    w.At = next;
                    if (next == 0 || next == w.Path.Length - 1) { w.Dir = -w.Dir; w.Pause = Random.Range(2f, 7f); }
                    continue;
                }
                if (to.magnitude > 60f) { Place(f, w.Path[next]); continue; }
                f.WalkMode = true;
                f.Move(to.normalized); f.SetFacing(to);
            }
        }
    }
}
