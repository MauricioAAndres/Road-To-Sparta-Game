using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The law of Thebes, once the group is in the tavern:
    /// - two guards at every crossing of the city's streets (none in the people's quarter);
    /// - strike one of the city's people or a guard and the watch is on you: those near fight, and from the barracks
    ///   come 2 more guards after 20 seconds, 2 more 10 seconds later and 4 more 10 seconds after that. Run 100 m from
    ///   where it began, or beat every one of them, and they lose your trail;
    /// - beaten by the guards: 4 hours in the jail, then out of its door. Online a companion still on his feet can raise
    ///   you (E held 10 s); if they beat all of you, all of you go to the jail.
    /// Online the host's game runs the hunt (the guards it sends reach the others as the co-op rivals do).
    /// </summary>
    public class ThebesAlarm : MonoBehaviour
    {
        public static ThebesAlarm Instance { get; private set; }
        public static readonly float[] WaveAt = { 20f, 30f, 40f };
        public static readonly int[] WaveMen = { 2, 2, 4 };
        public const float LoseAt = 100f, ReviveSeconds = 10f;

        Fighter player; ThebesWatch watch; ThebesDirector D; ArenaBootstrap boot; GameHUD hud;
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        Gladiator.Net.NetSession hooked;

        public static ThebesAlarm Attach(GameObject host, Fighter p, ThebesDirector d, ThebesWatch w, GameHUD h)
        {
            var a = host.AddComponent<ThebesAlarm>();
            a.player = p; a.D = d; a.watch = w; a.hud = h; a.boot = host.GetComponent<ArenaBootstrap>();
            Instance = a;
            Fighter.AnyHitResolved += a.OnHit;
            return a;
        }

        void OnDestroy()
        {
            Fighter.AnyHitResolved -= OnHit;
            if (hooked != null) hooked.GameMessage -= OnNet;
            if (Instance == this) Instance = null;
            fleeing.Clear();
        }

        // ------------------------------------------------------------------ the guards at the crossings
        /// <summary>The guards at the crossings of the main streets: off while the streets are laid out anew.</summary>
        public static bool CornerGuardsOn = false;
        public readonly List<ThebesWatch.Guard> CornerGuards = new List<ThebesWatch.Guard>();
        public readonly List<Vector3> Crossings = new List<Vector3>();
        bool cornersMade;

        /// <summary>Where the city's main streets meet (plan points), but in the people's quarter and by the gates.</summary>
        public static List<Vector2> FindCrossings()
        {
            var raw = new List<Vector2>();
            var paved = new List<ThebesGen.Line>();
            foreach (var r in ThebesGen.Roads) if (r.Paved && r.Rank == 0) paved.Add(r);
            foreach (var a in paved)
                foreach (var e in new[] { a.Pts[0], a.Pts[a.Pts.Length - 1] })
                    foreach (var b in paved)
                        if (b != a && ThebesGen.DistTo(b.Pts, e.x, e.y, out _) < b.Width * 0.5f + 3f) raw.Add(e);
            for (int i = 0; i < paved.Count; i++)
                for (int j = i + 1; j < paved.Count; j++)
                    for (int s = 0; s + 1 < paved[i].Pts.Length; s++)
                        for (int t = 0; t + 1 < paved[j].Pts.Length; t++)
                            if (Cross(paved[i].Pts[s], paved[i].Pts[s + 1], paved[j].Pts[t], paved[j].Pts[t + 1], out var x)) raw.Add(x);
            var keep = new List<Vector2>();
            foreach (var p in raw)
            {
                if (keep.Exists(q => (q - p).magnitude < 25f)) continue;
                if (ThebesGen.CityDepth(p.x, p.y) < 6f) continue;
                if (Popular(p)) continue;
                bool gate = false;
                foreach (var g in ThebesGen.Gates) if ((g.At - p).magnitude < 25f) gate = true;
                if (gate) continue;
                keep.Add(p);
            }
            return keep;
        }

        /// <summary>In the people's quarter (or right at its edge).</summary>
        public static bool Popular(Vector2 p)
        {
            if (ThebesGen.Inside(ThebesGen.Popular, p.x, p.y)) return true;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                if (ThebesGen.Inside(ThebesGen.Popular, p.x + Mathf.Cos(a) * 18f, p.y + Mathf.Sin(a) * 18f)) return true;
            }
            return false;
        }

        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 x)
        {
            x = Vector2.zero;
            Vector2 r = b - a, s = d - c;
            float den = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(den) < 1e-4f) return false;
            Vector2 ac = c - a;
            float t = (ac.x * s.y - ac.y * s.x) / den, u = (ac.x * r.y - ac.y * r.x) / den;
            if (t < 0.02f || t > 0.98f || u < 0.02f || u > 0.98f) return false;
            x = a + r * t;
            return true;
        }

        /// <summary>A spot at the street's edge, near the crossing, clear to stand on.</summary>
        static bool Stand(Vector2 at, float r, float ang, out Vector3 w)
        {
            w = Vector3.zero;
            Vector2 P = at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
            float rd = ThebesGen.RoadDist(P.x, P.y, out _, true);
            if (rd < 0.5f || rd > 4f) return false;
            if (ThebesGen.CityDepth(P.x, P.y) < 4f) return false;
            w = ThebesGen.At(P.x, P.y, 0.1f);
            return !Physics.CheckCapsule(w + Vector3.up * 0.5f, w + Vector3.up * 1.7f, 0.4f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore);
        }

        void MakeCorners()
        {
            cornersMade = true;
            if (boot == null) return;
            int n = 0;
            foreach (var c in FindCrossings())
            {
                Vector3 mid = ThebesGen.At(c.x, c.y, 0.1f);
                var got = new List<(Vector3 at, float ang)>();
                for (float r = 5f; r <= 10f && got.Count < 2; r += 1.5f)
                    for (int k = 0; k < 24 && got.Count < 2; k++)
                    {
                        float ang = k * Mathf.PI * 2f / 24f;
                        if (got.Count == 1 && Mathf.Abs(Mathf.DeltaAngle(got[0].ang * Mathf.Rad2Deg, ang * Mathf.Rad2Deg)) < 100f) continue;
                        if (Stand(c, r, ang, out var w)) got.Add((w, ang));
                    }
                if (got.Count == 0) continue;
                Crossings.Add(mid);
                foreach (var s in got)
                {
                    var f = boot.SpawnGreekFoe(s.at, 90 + n, 2);
                    ThebesWatch.Tame(f, "Guardia tebano");
                    ThebesWatch.Place(f, s.at);
                    Vector3 face = mid - s.at; face.y = 0f;
                    if (face.sqrMagnitude < 0.01f) face = Vector3.forward;
                    var g = new ThebesWatch.Guard { F = f, Id = "corner" + Crossings.Count + "_" + n, Post = s.at, Face = face.normalized, Sentry = true };
                    watch.Guards.Add(g);
                    CornerGuards.Add(g);
                    f.SetFacing(face);
                    n++;
                }
            }
            Debug.Log($"[TEB] guards at the crossings: {CornerGuards.Count} at {Crossings.Count} crossings (none in the people's quarter)");
        }

        // ------------------------------------------------------------------ the hunt
        public bool Hunting { get; private set; }
        public Vector3 Origin { get; private set; }
        public float HuntT { get; private set; }
        public int Wave { get; private set; }
        public int Alarms { get; private set; }
        public int LostRunning { get; private set; }
        public int LostBeating { get; private set; }
        /// <summary>The guards sent at the alarm (alive, down or gone back).</summary>
        public readonly List<Fighter> Hunters = new List<Fighter>();
        /// <summary>Everybody on the trail now: the guards who were near and those sent.</summary>
        public readonly HashSet<Fighter> Pursuers = new HashSet<Fighter>();
        readonly List<(Fighter f, float until)> leaving = new List<(Fighter, float)>();
        int sent;

        static readonly Dictionary<Fighter, (Vector3 from, float until)> fleeing = new Dictionary<Fighter, (Vector3, float)>();

        /// <summary>One of the city's people struck (or near one who was): which way he runs (zero: he does not).</summary>
        public static Vector3 Flee(Fighter f)
        {
            if (f == null || !fleeing.TryGetValue(f, out var v)) return Vector3.zero;
            if (Time.time > v.until) { fleeing.Remove(f); return Vector3.zero; }
            Vector3 d = f.transform.position - v.from; d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : f.transform.forward;
        }

        bool Ours(Fighter f) => f == player || f.GetComponent<Gladiator.Net.RemoteFighter>() != null;
        bool IsGuard(Fighter f)
        {
            if (Hunters.Contains(f) || watch.Guards.Exists(g => g.F == f)) return true;
            // on a guest's game: the leader's guards, shown here (not the tomb's robbers)
            var rf = f.GetComponent<Gladiator.Net.RemoteFighter>();
            return rf != null && rf.PlayerId >= Gladiator.Net.NetArena.BotIdBase && f.TeamId != player.TeamId && !f.DisplayName.StartsWith("Saqueador");
        }

        void OnHit(HitResult r)
        {
            if (Takedown.Silent || r.Attacker == null || r.Target == null || D == null || D.InScene || D.Leaving || ThebesMain.Instance != null && ThebesMain.Instance.InFight) return;
            if (!Ours(r.Attacker)) return;
            bool civ = r.Target.Civilian;
            if (!civ && !IsGuard(r.Target)) return;
            Vector3 at = r.Target.transform.position;
            if (civ)
            {
                // he runs, and so do those who saw it
                Vector3 from = r.Attacker.transform.position;
                foreach (var f in watch.Folk) if (f != null && f.gameObject.activeInHierarchy && (f.transform.position - at).sqrMagnitude < 14f * 14f) fleeing[f] = (from, Time.time + 9f);
                fleeing[r.Target] = (from, Time.time + 9f);
            }
            Raise(at, civ ? "civilian" : "guard");
        }

        /// <summary>Somebody of ours struck a man of the city here: the watch is on us.</summary>
        public void Raise(Vector3 at, string why)
        {
            var n = Net;
            if (n != null && !n.IsHost) { n.Send("TBALM", Gladiator.Net.NetSession.F(at.x) + "|" + Gladiator.Net.NetSession.F(at.y) + "|" + Gladiator.Net.NetSession.F(at.z)); return; }
            Origin = at;
            foreach (var f in watch.RouseNear(at, 30f)) Pursuers.Add(f);
            if (Hunting) return;
            Hunting = true; HuntT = 0f; Wave = 0; Alarms++;
            Tell("¡ALTO! ¡LA GUARDIA VIENE A POR TI!", 3f);
            Debug.Log($"[TEB] the alarm ({why}) at {at}: {Pursuers.Count} guards near fight; more come in {WaveAt[0]:0} s");
        }

        void Tell(string line, float secs)
        {
            D?.Say(line, secs);
            var n = Net; if (n != null && n.IsHost) n.Send("TBSAY", Gladiator.Net.NetSession.F(secs) + "|" + line);
        }

        Vector3 Nearest(out float far)
        {
            Vector3 best = player.transform.position; far = Flat(best - Origin);
            var av = GetComponent<Gladiator.Net.NetAvatars>();
            if (av != null && Net != null)
                foreach (var r in av.Remotes)
                {
                    if (r == null || r.Fighter == null || downIds.Contains(r.PlayerId)) continue;
                    float d = Flat(r.Fighter.transform.position - Origin);
                    if (d < far) { far = d; best = r.Fighter.transform.position; }
                }
            if (Down && av != null) { /* lying: the others decide */ }
            return best;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        void Hunt(float dt)
        {
            if (!Hunting) return;
            if (D.InScene) return;
            HuntT += dt;
            while (Wave < WaveAt.Length && HuntT >= WaveAt[Wave]) { Send(WaveMen[Wave]); Wave++; }
            Pursuers.RemoveWhere(f => f == null);
            Nearest(out float far);
            if (far > LoseAt) { LostRunning++; End("TE HAN PERDIDO EL RASTRO", $"ran {far:0} m from the place"); return; }
            if (Pursuers.Count == 0) return;
            foreach (var f in Pursuers) if (f.IsAlive && !f.KnockedOut && f.gameObject.activeInHierarchy) return;
            LostBeating++;
            End("¡LOS HAS ABATIDO A TODOS! NADIE TE SIGUE", $"all {Pursuers.Count} beaten");
        }

        /// <summary>A few more guards, out of sight some 35 m off, straight at us.</summary>
        void Send(int men)
        {
            Vector3 p = Nearest(out _);
            var fresh = new List<Fighter>();
            for (int i = 0; i < men; i++)
            {
                Vector3 at = Spawn(p, i);
                var f = boot != null ? boot.SpawnGreekFoe(at, 140 + sent, 2) : null;
                if (f == null) continue;
                sent++;
                f.DisplayName = "Guardia tebano";
                ThebesWatch.Place(f, at);
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = true;
                Hunters.Add(f); Pursuers.Add(f); fresh.Add(f);
            }
            if (fresh.Count > 0) Gladiator.Net.NetArena.Instance?.AddBots(fresh);
            Tell("¡LLEGAN " + fresh.Count + " GUARDIAS MAS!", 2.5f);
            Debug.Log($"[TEB] the alarm, {HuntT:0} s: {fresh.Count} more guards come ({Hunters.Count} sent in all)");
        }

        Vector3 Spawn(Vector3 p, int i)
        {
            Vector3 eye = p + Vector3.up * 1.6f;
            Vector3 fallback = Vector3.zero; bool any = false;
            float start = Random.value * 360f;
            for (int k = 0; k < 24; k++)
            {
                float a = (start + k * 15f + i * 7f) * Mathf.Deg2Rad, r = 32f + (k % 3) * 4f;
                Vector3 q = p + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                float X = ThebesGen.PX(q.x), Y = ThebesGen.PY(q.z);
                if (ThebesGen.InCity(p) && ThebesGen.CityDepth(X, Y) < 3f) continue;
                q.y = ThebesGen.HeightAt(q.x, q.z) + 0.1f;
                if (Physics.CheckCapsule(q + Vector3.up * 0.5f, q + Vector3.up * 1.7f, 0.45f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                if (!any) { fallback = q; any = true; }
                if (Physics.Linecast(eye, q + Vector3.up * 1.4f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) return q; // out of sight
            }
            if (any) return fallback;
            Vector3 back = p - player.transform.forward * 20f; back.y = ThebesGen.HeightAt(back.x, back.z) + 0.1f;
            return back;
        }

        /// <summary>The hunt over: the guards sent go back, those who were near back to their posts.</summary>
        public void End(string line, string why)
        {
            if (!Hunting) return;
            Hunting = false;
            foreach (var f in Pursuers)
            {
                if (f == null) continue;
                if (Hunters.Contains(f))
                {
                    var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false;
                    if (f.IsAlive && !f.KnockedOut) leaving.Add((f, Time.time + 20f));
                }
                else watch.Settle(f);
            }
            Pursuers.Clear();
            if (line != null) Tell(line, 3f);
            Debug.Log($"[TEB] the alarm over: {why}");
        }

        /// <summary>The guards sent walk off and are gone once out of sight (or after a while); those lying there, once far.</summary>
        void Leave(float dt)
        {
            Vector3 me = player.transform.position;
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var (f, until) = leaving[i];
                if (f == null) { leaving.RemoveAt(i); continue; }
                Vector3 away = f.transform.position - me; away.y = 0f;
                if (Time.time > until || away.magnitude > 60f || !f.IsAlive || f.KnockedOut)
                {
                    leaving.RemoveAt(i);
                    if (f.IsAlive && !f.KnockedOut) Gone(f);
                    continue;
                }
                f.WalkMode = true; f.Move(away.normalized); f.SetFacing(away);
            }
            if (!Hunting && Hunters.Count > 0 && Time.frameCount % 30 == 0)
                for (int i = Hunters.Count - 1; i >= 0; i--)
                {
                    var f = Hunters[i];
                    if (f == null) { Hunters.RemoveAt(i); continue; }
                    if (leaving.Exists(l => l.f == f)) continue;
                    if ((f.transform.position - me).sqrMagnitude > 150f * 150f) Gone(f);
                }
        }

        void Gone(Fighter f)
        {
            Hunters.Remove(f);
            Gladiator.Net.NetArena.Instance?.RemoveBots(new List<Fighter> { f });
            Destroy(f.gameObject);
        }

        /// <summary>Everything stops at once (a reset, the jail): the guards sent vanish.</summary>
        public void Stop()
        {
            Hunting = false;
            foreach (var f in Pursuers) if (f != null && !Hunters.Contains(f)) watch.Settle(f);
            Pursuers.Clear();
            foreach (var f in Hunters.ToArray()) if (f != null) Gone(f);
            Hunters.Clear(); leaving.Clear();
        }

        // ------------------------------------------------------------------ beaten
        /// <summary>Lying beaten, waiting for a companion (online).</summary>
        public bool Down { get; private set; }
        readonly HashSet<int> downIds = new HashSet<int>();
        float reviveT; bool revivePrompt;
        public int Raised { get; private set; }

        /// <summary>Was he beaten by the city's guards (else the old way: to the tavern)?</summary>
        public bool ByGuards(Fighter f) => f != null && f.LastAttacker != null && IsGuard(f.LastAttacker);

        /// <summary>Beaten by the guards: to the jail, unless a companion is still on his feet to raise him.</summary>
        public void Beaten()
        {
            var n = Net;
            int others = n != null ? n.Players.Count - 1 : 0;
            if (others <= 0) { D.ToJail(); return; }
            if (Down) return;
            Fall();
            AllDown();
        }

        /// <summary>Down online, until a companion raises him (or, in the raid and the ambush, the fight is over).</summary>
        public void Fall()
        {
            var n = Net;
            if (Down || n == null) return;
            Down = true;
            if (player.Mounted != null) player.Dismount();
            if (!player.KnockDown(-player.transform.forward, 1e5f)) player.StayDown(1e5f);
            hud?.ShowBanner("HAS CAIDO", "ESPERA A QUE UN COMPAÑERO TE LEVANTE (MANTENIENDO E 10 SEGUNDOS)", new Color(1f, 0.4f, 0.3f));
            n.Send("TBDN", "1");
            Debug.Log("[TEB] the player is down");
        }

        /// <summary>This player and all his companions lie beaten.</summary>
        public bool EverybodyDown
        {
            get
            {
                var n = Net;
                if (!Down) return false;
                if (n != null) foreach (var p in n.Players) if (p.Id != n.LocalId && !downIds.Contains(p.Id)) return false;
                return true;
            }
        }

        void AllDown()
        {
            var n = Net;
            if (n == null || !EverybodyDown || ThebesMain.Instance != null && ThebesMain.Instance.InFight) return;
            n.Send("TBJAIL", "1");
            Debug.Log("[TEB] all beaten: to the jail");
            D.ToJail();
        }

        /// <summary>After the jail (or a reset): on his feet, nobody down.</summary>
        public void Clear()
        {
            Down = false; downIds.Clear(); reviveT = 0f;
            if (revivePrompt) { revivePrompt = false; if (hud != null) hud.PromptOverride = null; }
        }

        /// <summary>The copies of the fallen stay on the ground here until their player is up again.</summary>
        void KeepDown()
        {
            if (Down && player.IsAlive && !player.KnockedOut && !player.Ragdolled) player.KnockDown(-player.transform.forward, 1e5f);
            var av = GetComponent<Gladiator.Net.NetAvatars>();
            if (av == null) return;
            foreach (var r in av.Remotes)
            {
                if (r == null || r.Fighter == null || !r.Fighter.IsAlive) continue;
                bool lies = downIds.Contains(r.PlayerId);
                if (lies && r.Fighter.KnockedOut && held.Add(r.PlayerId)) r.Fighter.StayDown(1e5f); // (he fell for a moment first: a blow's knock-down)
                else if (lies && !r.Fighter.KnockedOut && !r.Fighter.Ragdolled) { r.Fighter.KnockDown(-r.Fighter.transform.forward, 1e5f); held.Add(r.PlayerId); }
                else if (!lies && held.Remove(r.PlayerId)) r.Fighter.WakeUp(0.6f);
            }
        }
        readonly HashSet<int> held = new HashSet<int>();

        public void GetUp()
        {
            if (!Down) return;
            player.WakeUp(0.6f);
            player.Health.Heal(player.Health.Max * 0.3f);
            player.UntouchableUntil = Time.time + 3f; // time to get his bearings
            Down = false;
            hud?.HideBanner();
            Net?.Send("TBDN", "0");
        }

        void Raise(float dt)
        {
            var n = Net;
            var av = n != null ? GetComponent<Gladiator.Net.NetAvatars>() : null;
            Gladiator.Net.RemoteFighter near = null;
            if (av != null && player.IsAlive && !player.KnockedOut && !Down)
                foreach (var r in av.Remotes)
                    if (r != null && r.Fighter != null && downIds.Contains(r.PlayerId) && (r.Fighter.transform.position - player.transform.position).magnitude < 2.4f) { near = r; break; }
            if (near == null)
            {
                reviveT = 0f;
                if (revivePrompt) { revivePrompt = false; if (hud != null) hud.PromptOverride = null; }
                return;
            }
            string key = GameInput.UsingGamepad ? "(A)" : "E";
            if (GameInput.InteractHeld && !GameInput.Paused) reviveT += dt; else reviveT = 0f;
            string who = near.Fighter.DisplayName.ToUpperInvariant();
            if (hud != null) { hud.PromptOverride = reviveT > 0f ? "LEVANTANDO A " + who + "...  " + Mathf.FloorToInt(reviveT / ReviveSeconds * 100f) + "%" : "MANTEN " + key + " PARA LEVANTAR A " + who; revivePrompt = true; }
            if (reviveT < ReviveSeconds) return;
            reviveT = 0f;
            n.Send("TBREV", near.PlayerId.ToString());
            downIds.Remove(near.PlayerId);
            hud?.ShowMessage("¡HAS LEVANTADO A " + who + "!", 2.5f);
        }

        bool toldHunt; float huntT;

        void OnNet(int from, string type, string payload)
        {
            var n = Net;
            if (n == null) return;
            if (type == "TBHUNT") { if (!n.IsHost) Hunting = payload == "1"; return; }
            if (type == "TBALM" && n.IsHost)
            {
                var a = payload.Split('|');
                if (a.Length == 3) Raise(new Vector3(Gladiator.Net.NetSession.PF(a[0]), Gladiator.Net.NetSession.PF(a[1]), Gladiator.Net.NetSession.PF(a[2])), "a companion");
            }
            else if (type == "TBSAY") { int bar = payload.IndexOf('|'); if (bar > 0) D?.Say(payload.Substring(bar + 1), Gladiator.Net.NetSession.PF(payload.Substring(0, bar))); }
            else if (type == "TBDN") { if (payload == "1") { downIds.Add(from); AllDown(); } else downIds.Remove(from); }
            else if (type == "TBREV")
            {
                if (int.TryParse(payload, out int who) && who == n.LocalId && Down)
                {
                    var by = n.Get(from);
                    GetUp(); Raised++;
                    hud?.ShowMessage("¡" + (by != null ? by.G.Name.ToUpperInvariant() : "UN COMPAÑERO") + " TE HA LEVANTADO!", 3f);
                }
            }
            else if (type == "TBJAIL") D.ToJail();
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            if (player == null || D == null) return;
            float dt = Time.deltaTime;
            var n = Net;
            if (n != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = n; if (n != null) n.GameMessage += OnNet; }
            if (!cornersMade && CornerGuardsOn && D.Has("tavern")) MakeCorners();
            if (n == null || n.IsHost) Hunt(dt);
            // the others know whether they are being hunted
            if (n != null && n.IsHost && (toldHunt != Hunting || (huntT -= dt) <= 0f)) { toldHunt = Hunting; huntT = 1f; n.Send("TBHUNT", Hunting ? "1" : "0"); }
            Leave(dt);
            if (n != null) { Raise(dt); KeepDown(); }
        }

        // ------------------------------------------------------------------ tests
        public void DebugEndQuiet() => Stop();
        public string DebugRaise => $"held {reviveT:0.0} s, down [{string.Join(",", downIds)}], me down {Down}";
    }
}
