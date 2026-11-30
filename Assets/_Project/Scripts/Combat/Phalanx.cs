using System;
using System.Collections.Generic;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// The phalanx: with V (LT on the pad) the hoplites near the player close up around him, shield to shield, two ranks
    /// deep, the player in the middle of the front rank. The formation turns with the player and marches with him (a
    /// little slower: in step), the shields hold far better and the spears strike at whatever stands in front. V again
    /// breaks it and the companions go back to their own way of fighting.
    /// Online the host's game drives the companions: another player asks it to form around his hoplite ("PHX") and the
    /// host tells everybody who leads ("PHXS").
    /// </summary>
    public class Phalanx : MonoBehaviour
    {
        public static Phalanx Instance { get; private set; }
        /// <summary>Who the formation forms around (null: no phalanx).</summary>
        public Fighter Leader { get; private set; }
        public bool Active => Leader != null;
        /// <summary>The local player leads the phalanx (in his own game: slower, told on screen).</summary>
        public bool LocalLeads { get; private set; }
        public IReadOnlyList<Fighter> Members => members;

        public const float RankGap = 1.45f, Reach = 18f, LeaderSpeedMul = 0.72f, HoldSpeedMul = 0.3f, PushCooldown = 2.2f;
        /// <summary>Shield to shield (the pass sets it a little closer) and how many men the front rank takes at most.</summary>
        public static float Spacing = 1.2f;
        public static int MaxFront = 7;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Spacing = 1.2f; MaxFront = 7; Cover = false; }
        /// <summary>Arrows are coming: every member keeps his shield up (the volley in the pass).</summary>
        public static bool Cover;

        /// <summary>The order "aguantar" is on: the line plants itself, the guards do not break.</summary>
        public bool Holding { get; private set; }
        /// <summary>Counters for the tests: shoves given and men thrown back by them.</summary>
        public int Pushes, Shoved;
        float pushReadyAt;

        Fighter local;
        GameHUD hud;
        Func<List<Fighter>> allies;
        readonly List<Fighter> members = new List<Fighter>();
        readonly List<Vector2> slots = new List<Vector2>(); // (to the right, forward) of the leader
        readonly Dictionary<Fighter, float> cooldown = new Dictionary<Fighter, float>();
        readonly Dictionary<Fighter, Vector2> savedBlock = new Dictionary<Fighter, Vector2>();
        Vector3 front = Vector3.right;
        int leaderId;
        float baseSpeed = -1f;
        Gladiator.Net.NetSession hooked;

        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }

        public void Init(Fighter player, GameHUD h, Func<List<Fighter>> companions)
        {
            Instance = this;
            local = player;
            hud = h;
            allies = companions;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (hooked != null) hooked.GameMessage -= OnNet;
        }

        public bool Has(Fighter f) => Active && f != null && members.Contains(f);
        /// <summary>The member stands in the front rank (copies the leader); false for the second rank.</summary>
        public bool InFront(Fighter f) { int i = members.IndexOf(f); return Active && i >= 0 && FrontRank(i); }

        /// <summary>Where member <paramref name="f"/> should stand now (for tests), or null.</summary>
        public Vector3? SlotOf(Fighter f)
        {
            int i = members.IndexOf(f);
            if (!Active || i < 0) return null;
            Vector3 right = Vector3.Cross(Vector3.up, front);
            return Leader.transform.position + right * slots[i].x + front * slots[i].y;
        }

        /// <summary>The player pressed the button: form around him, or break the phalanx he leads.</summary>
        public void Request(Fighter who)
        {
            var n = Net;
            if (n != null && !n.IsHost) { n.Send("PHX", LocalLeads ? "0" : "1"); return; } // the host's game decides
            int id = n != null ? n.LocalId : 0;
            if (Active && Leader == who) Break("FALANGE ROTA: ¡CADA UNO A LO SUYO!");
            else Form(who, id);
        }

        public const int OrderPush = 1, OrderHold = 2;

        /// <summary>The leader gives an order to his phalanx: 1 shove forward (othismos), 2 hold / march on. Online the host's game carries it out.</summary>
        public void Order(Fighter who, int order)
        {
            var n = Net;
            if (n != null && !n.IsHost) { if (LocalLeads) n.Send("PHXO", order.ToString()); return; }
            if (!Active || Leader != who) return;
            if (order == OrderPush) Push();
            else if (order == OrderHold) SetHold(!Holding);
        }

        /// <summary>Othismos: the whole line throws its weight forward behind the shields. The men in front of the front rank
        /// are thrown back (some off their feet, the ones at the cliff's edge over it), the line gains a step.</summary>
        public bool Push()
        {
            if (!Active || Time.time < pushReadyAt) return false;
            pushReadyAt = Time.time + PushCooldown;
            Pushes++;
            if (Holding) SetHold(false, false);
            var line = new List<Fighter> { Leader };
            for (int i = 0; i < members.Count; i++)
                if (members[i] != null && members[i].IsAlive && !members[i].KnockedOut) { members[i].Lunge(front * 5.5f); if (FrontRank(i)) line.Add(members[i]); }
            Leader.Lunge(front * 5.5f);
            var thrown = new HashSet<Fighter>();
            foreach (var e in Fighter.All)
            {
                if (e == null || !e.IsAlive || e.KnockedOut || e.TeamId == Leader.TeamId) continue;
                foreach (var s in line)
                {
                    Vector3 to = Flat(e.transform.position - s.transform.position);
                    float d = to.magnitude;
                    if (d > 2.6f || Vector3.Dot(to, front) < 0.2f) continue;
                    thrown.Add(e);
                    break;
                }
            }
            foreach (var e in thrown)
            {
                bool down = e.EquippedShield == null ? UnityEngine.Random.value < 0.45f : UnityEngine.Random.value < 0.2f;
                if (down) e.KnockDown(front, 1.6f);
                else e.Shove(front * 7.5f + Flat(UnityEngine.Random.insideUnitSphere) * 1.2f, 0.7f);
                Shoved++;
            }
            Announce(leaderId, thrown.Count > 0 ? "¡EMPUJAD!  " + thrown.Count + (thrown.Count == 1 ? " ENEMIGO" : " ENEMIGOS") + " ATRAS" : "¡EMPUJAD!");
            Debug.Log($"[PHALANX] push: {thrown.Count} thrown back");
            return true;
        }

        /// <summary>"Aguantar": the line stands, every shield up, nothing breaks it; the leader goes at a crawl. Again: march on.</summary>
        public void SetHold(bool on, bool tell = true)
        {
            if (!Active || Holding == on) return;
            Holding = on;
            var n = Net;
            if (n != null && n.IsHost) n.Send("PHXH", on ? "1" : "0");
            ApplySpeed();
            if (tell) Announce(leaderId, on ? "¡AGUANTAD!  ¡NI UN PASO ATRAS!" : "¡ADELANTE!  LA FALANGE MARCHA");
            Debug.Log("[PHALANX] hold " + on);
        }

        void ApplySpeed()
        {
            if (local == null || baseSpeed < 0f) return;
            local.MoveSpeed = LocalLeads ? baseSpeed * (Holding ? HoldSpeedMul : LeaderSpeedMul) : baseSpeed;
        }

        /// <summary>Where the formed phalanx faces.</summary>
        public Vector3 Front => front;

        public bool Form(Fighter who, int id)
        {
            if (who == null || !who.IsAlive || who.KnockedOut) return false;
            var near = new List<Fighter>();
            if (allies != null)
                foreach (var a in allies())
                    if (a != null && a.IsAlive && !a.KnockedOut && Flat(a.transform.position - who.transform.position).magnitude < Reach) near.Add(a);
            if (near.Count < 2) { Tell(id, "NO HAY COMPAÑEROS CERCA PARA FORMAR LA FALANGE"); return false; }
            if (Active) Release();
            Leader = who;
            leaderId = id;
            front = Flat(who.transform.forward);
            front = front.sqrMagnitude > 0.01f ? front.normalized : Vector3.right;
            Layout(near);
            // the ranks behind reach past the men in front (the long dory between the shields)
            for (int i = 0; i < members.Count; i++) members[i].ReachBonus = FrontRank(i) ? 0f : -slots[i].y + 0.2f;
            Holding = false;
            pending.Clear();
            leaderWasAttacking = who.IsAttacking;
            foreach (var f in Everyone())
            {
                if (f == null || savedBlock.ContainsKey(f)) continue;
                savedBlock[f] = new Vector2(f.BlockReductionLight, f.BlockReductionHeavy);
                f.BlockReductionLight = Mathf.Max(f.BlockReductionLight, 0.97f); // shield beside shield
                f.BlockReductionHeavy = Mathf.Max(f.BlockReductionHeavy, 0.85f);
            }
            Announce(id, "¡FALANGE!  " + (members.Count + 1) + " ESCUDOS   F/LB: EMPUJAR   T: AGUANTAR   V/LT: ROMPERLA");
            Debug.Log($"[PHALANX] formed by {who.DisplayName} with {members.Count} hoplites");
            return true;
        }

        public void Break(string why)
        {
            if (!Active) return;
            Release();
            Announce(0, why, true);
            Debug.Log("[PHALANX] broken: " + why);
        }

        void Release()
        {
            foreach (var kv in savedBlock)
                if (kv.Key != null) { kv.Key.BlockReductionLight = kv.Value.x; kv.Key.BlockReductionHeavy = kv.Value.y; kv.Key.SetBlock(false); kv.Key.HoldFast = false; }
            savedBlock.Clear();
            foreach (var m in members) if (m != null) m.ReachBonus = 0f;
            Holding = false;
            pending.Clear();
            members.Clear();
            slots.Clear();
            Leader = null;
            leaderId = 0;
        }

        IEnumerable<Fighter> Everyone() { yield return Leader; foreach (var m in members) yield return m; }

        /// <summary>The front rank (with the leader in it) as wide as half the men (at most <see cref="MaxFront"/>), the
        /// rest behind it in ranks as wide as the front one.</summary>
        void Layout(List<Fighter> near)
        {
            int total = near.Count + 1;
            int F = Mathf.Max(1, Mathf.Min(MaxFront, Mathf.CeilToInt(total / 2f))), R = total - F;
            int jl = F / 2;
            float xl = (jl - (F - 1) * 0.5f) * Spacing;
            var want = new List<Vector2>();
            for (int j = 0; j < F; j++) if (j != jl) want.Add(new Vector2((j - (F - 1) * 0.5f) * Spacing - xl, 0f));
            for (int k = 0; k < R; k++)
            {
                int rank = k / F, inRow = Mathf.Min(F, R - rank * F), col = k % F;
                want.Add(new Vector2((col - (inRow - 1) * 0.5f) * Spacing - xl, -RankGap * (1 + rank)));
            }
            // each place to the nearest man not placed yet (front rank first)
            Vector3 right = Vector3.Cross(Vector3.up, front), at = Leader.transform.position;
            var free = new List<Fighter>(near);
            members.Clear(); slots.Clear();
            foreach (var s in want)
            {
                if (free.Count == 0) break;
                Vector3 p = at + right * s.x + front * s.y;
                int best = 0; float bd = float.MaxValue;
                for (int i = 0; i < free.Count; i++) { float d = (free[i].transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
                members.Add(free[best]); slots.Add(s);
                free.RemoveAt(best);
            }
        }

        void Tell(int id, string msg)
        {
            var n = Net;
            if (n == null || id == n.LocalId || id == 0) hud?.ShowMessage(msg, 2f);
            else n.Send("PHXT", id + "|" + msg);
        }

        /// <summary>Everybody learns who leads now (0: nobody) and sees the message.</summary>
        void Announce(int id, string msg, bool broken = false)
        {
            var n = Net;
            if (n != null && n.IsHost) n.Send("PHXS", (broken ? 0 : id) + "|" + msg);
            OnLeader(broken ? -1 : id, msg);
        }

        void OnLeader(int id, string msg)
        {
            var n = Net;
            bool mine = id >= 0 && (n == null || id == n.LocalId);
            LocalLeads = mine;
            if (id < 0) Holding = false;
            if (local != null)
            {
                if (baseSpeed < 0f) baseSpeed = local.MoveSpeed;
                ApplySpeed(); // in step with the line
            }
            hud?.ShowMessage(msg, 2.2f);
        }

        void OnNet(int from, string type, string payload)
        {
            var n = Net;
            if (n == null) return;
            switch (type)
            {
                case "PHX": // host: a player asks to form around him / to break his phalanx
                {
                    if (!n.IsHost) return;
                    var av = FindAnyObjectByType<Gladiator.Net.NetAvatars>();
                    var rf = av != null ? av.Remote(from) : null;
                    if (rf == null) return;
                    if (payload == "0") { if (Active && leaderId == from) Break("FALANGE ROTA: ¡CADA UNO A LO SUYO!"); }
                    else Form(rf.Fighter, from);
                    break;
                }
                case "PHXS":
                {
                    if (n.IsHost) return;
                    var a = payload.Split(new[] { '|' }, 2);
                    int.TryParse(a[0], out int id);
                    OnLeader(id > 0 ? id : -1, a.Length > 1 ? a[1] : "");
                    break;
                }
                case "PHXO": // host: the leader (another player) gives an order
                {
                    if (!n.IsHost || !Active || leaderId != from) return;
                    int.TryParse(payload, out int o);
                    if (o == OrderPush) Push();
                    else if (o == OrderHold) SetHold(!Holding);
                    break;
                }
                case "PHXH":
                    if (n.IsHost) return;
                    Holding = payload == "1";
                    ApplySpeed();
                    break;
                case "PHXT":
                {
                    var a = payload.Split(new[] { '|' }, 2);
                    if (a.Length == 2 && int.TryParse(a[0], out int id) && id == n.LocalId) hud?.ShowMessage(a[1], 2f);
                    break;
                }
            }
        }

        void Update()
        {
            long t0 = Gladiator.Core.FramePerf.Begin();
            Tick();
            Gladiator.Core.FramePerf.End(Gladiator.Core.FramePerf.Slot.Phalanx, t0);
        }

        void Tick()
        {
            var n = Gladiator.Net.NetSession.Instance;
            if (n != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = n; if (n != null) n.GameMessage += OnNet; }
            if (local != null) local.HoldFast = LocalLeads && Holding;
            if (!Active) return;
            if (Leader == null || !Leader.IsAlive || Leader.KnockedOut) { Break("¡LA FALANGE SE ROMPE!"); return; }
            float dt = Time.deltaTime;
            // the line turns with its leader, slowly, as a body
            Vector3 want = Flat(Leader.transform.forward);
            if (want.sqrMagnitude > 0.01f) front = Vector3.RotateTowards(front, want.normalized, 100f * Mathf.Deg2Rad * dt, 0f).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, front);
            Vector3 lp = Leader.transform.position;
            ReadLeader();
            for (int i = 0; i < members.Count; i++)
            {
                var a = members[i];
                if (a == null || !a.IsAlive) continue;
                var ai = a.GetComponent<EnemyAI>();
                if (ai != null && ai.enabled) { ai.enabled = false; a.SetCharge(false); }
                a.HoldFast = Holding;
                if (a.KnockedOut) continue;
                Vector3 slot = lp + right * slots[i].x + front * slots[i].y;
                Vector3 to = Flat(slot - a.transform.position);
                float d = to.magnitude;
                if (d > 0.3f) a.Move(to / d * Mathf.Clamp(d / 1.2f, 0.3f, 1f));
                else a.Move(Vector3.zero);
                // the ranks at the back (fourth and on): out of reach of anybody; they follow, cover and push
                if (slots[i].y < -2.5f * RankGap)
                {
                    a.SetFacing(front);
                    if (!a.IsAttacking) a.SetBlock(leaderCovered || Holding || Cover);
                    continue;
                }
                // the man in front of the shields
                Fighter foe = null; float fd = 6f;
                foreach (var e in Fighter.All)
                {
                    if (e == null || e == a || !e.IsAlive || e.KnockedOut || e.TeamId == a.TeamId) continue;
                    Vector3 te = Flat(e.transform.position - a.transform.position);
                    float de = te.magnitude;
                    if (de < fd && Vector3.Angle(te, front) < 75f) { fd = de; foe = e; }
                }
                Vector3 face = front;
                if (foe != null) { Vector3 tf = Flat(foe.transform.position - a.transform.position); if (Vector3.Angle(tf, front) < 55f) face = tf; }
                a.SetFacing(face);
                if (FrontRank(i))
                {
                    // the front rank does what the leader does: covers when he covers, strikes when he strikes
                    if (leaderStarted) pending[a] = Time.time + UnityEngine.Random.Range(0.02f, 0.1f);
                    if (pending.TryGetValue(a, out float when) && Time.time >= when)
                    {
                        pending.Remove(a);
                        bool done = pendingThrust ? a.TryShieldThrust() : false;
                        if (!done) { a.SetBlock(false); a.TryAttack(pendingType); }
                        LineStrikes++;
                    }
                    else if (!a.IsAttacking) a.SetBlock(leaderCovered || Holding || Cover);
                    continue;
                }
                // the second rank: the spears go in over the shoulders of the front men at whatever comes in reach
                cooldown.TryGetValue(a, out float cd);
                cd -= dt;
                if (foe != null)
                {
                    float edge = fd - a.Radius - foe.Radius;
                    if (edge <= a.ActiveStats.Reach + a.ReachBonus + 0.4f && cd <= 0f && !a.IsAttacking)
                    {
                        if (a.TryShieldThrust() || a.TryAttack(AttackType.Light))
                        {
                            cd = UnityEngine.Random.Range(1.4f, 2.4f);
                            RearStrikes++;
                        }
                    }
                    else if (!a.IsAttacking) a.SetBlock(leaderCovered || Holding || Cover || fd < 4.5f);
                }
                else if (!a.IsAttacking) a.SetBlock(leaderCovered || Holding || Cover);
                cooldown[a] = cd;
            }
        }

        /// <summary>Counters for the tests: blows the front rank copied from the leader, blows the second rank struck.</summary>
        public int LineStrikes, RearStrikes;
        readonly Dictionary<Fighter, float> pending = new Dictionary<Fighter, float>();
        bool leaderWasAttacking, leaderStarted, leaderCovered, pendingThrust;
        AttackType pendingType;

        bool FrontRank(int i) => slots[i].y > -0.1f;

        /// <summary>Reads the leader once per frame: did he just start a blow (and which), is his shield up.</summary>
        void ReadLeader()
        {
            bool atk = Leader.IsAttacking;
            leaderStarted = atk && !leaderWasAttacking;
            leaderWasAttacking = atk;
            if (leaderStarted)
            {
                pendingThrust = Leader.ShieldThrust;
                pendingType = Leader.CurrentAttackType;
            }
            leaderCovered = Leader.State == FighterState.Blocking || (Leader.ShieldThrust && atk);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
