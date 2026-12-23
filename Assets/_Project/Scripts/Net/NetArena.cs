using System.Collections.Generic;
using Gladiator.Arena;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Net
{
    /// <summary>
    /// Online arena.
    /// PvP (MP2): every player for himself, or teams by colour. Each game is the referee of its own gladiator: when you
    /// hit someone's copy, your game sends the blow ("HT") to that player, whose game applies it and tells everybody
    /// their health ("HP") and, if it comes to that, their death ("DIE").
    /// Co-op (MP3): all the players on one side against AI rivals (duel, waves, the champion, double). Only the host's
    /// game runs the rivals: it tells the others who they are ("BSP"), where they are and their health ("BST", 10 times a
    /// second), what they do ("BAT" attacks, "BMV" moves, "BEQ" gear) and when they fall ("BDIE"). The other games show
    /// harmless copies of them; a blow a player lands on a copy goes to the host ("BH"), and a blow a rival lands on a
    /// player's copy in the host's game goes to that player ("HT" with the rival's id).
    /// The host decides the end ("AEND") and takes everybody back to the ludus. Nothing here touches the campaign.
    /// </summary>
    public class NetArena : MonoBehaviour
    {
        public static NetArena Instance { get; private set; }
        public const float BackToLudusSeconds = 7f;
        /// <summary>Ids of AI rivals start here (players are 1..).</summary>
        public const int BotIdBase = 1000;

        NetSession session;
        NetAvatars avatars;
        ArenaBootstrap boot;
        Fighter local;
        GameHUD hud;
        readonly HashSet<int> dead = new HashSet<int>();
        float lastHp = -1f, hpTimer, endAt = -1f;
        bool ended;
        bool coop;

        // co-op, host: the real rivals; others: the copies
        readonly Dictionary<int, Fighter> bots = new Dictionary<int, Fighter>();
        readonly Dictionary<Fighter, int> botIds = new Dictionary<Fighter, int>();
        readonly Dictionary<int, Vector3> botLastPos = new Dictionary<int, Vector3>();
        readonly Dictionary<int, string> botEquip = new Dictionary<int, string>();
        readonly Dictionary<int, RemoteFighter> copies = new Dictionary<int, RemoteFighter>();
        int nextBotId = BotIdBase, wave, waveTotal;
        float stateTimer, equipTimer, requestTimer, nextWaveAt = -1f;
        bool gotBots;

        public bool Ended => ended;
        public bool Coop => coop;
        public string Winner { get; private set; }
        /// <summary>The match's purse and this player's part of it (0 when today's arena was paid already).</summary>
        public int Purse { get; private set; }
        public int Share { get; private set; }
        public int HitsSent { get; private set; }
        public int HitsTaken { get; private set; }
        /// <summary>Co-op: blows landed on rivals (sent to the host, or applied by the host) and rival states received.</summary>
        public int BotHitsSent { get; private set; }
        public int BotHitsApplied { get; private set; }
        public int BotStatesReceived { get; private set; }
        public int Wave => wave;
        public bool IsDead(int id) => dead.Contains(id);
        /// <summary>The rivals as this game sees them: the real ones (host) or their copies.</summary>
        public List<Fighter> Rivals
        {
            get
            {
                var l = new List<Fighter>();
                int mine = local != null ? local.TeamId : -1;
                if (session != null && session.IsHost) foreach (var b in bots.Values) { if (b != null && b.TeamId != mine) l.Add(b); }
                else foreach (var c in copies.Values) if (c != null && c.Fighter.TeamId != mine) l.Add(c.Fighter);
                return l;
            }
        }

        /// <summary>Team id in the arena: the colour (teams), the player (everyone for himself), or all one side (co-op).</summary>
        public static int TeamOf(NetSession s, NetPlayer p) => s.ArenaCoop ? 100 : s.ArenaTeams ? 100 + (s.Room.ByTeams && p.Team >= 0 ? s.Room.TeamColors[p.Team] : p.Color) : 100 + p.Id;
        /// <summary>A team's name in the words of the end: the waiting room's name for it, or its colour.</summary>
        public static string TeamLabel(NetSession s, NetPlayer p) =>
            s.Room.ByTeams && p.Team >= 0 ? "EL EQUIPO " + s.Room.TeamNames[p.Team].ToUpperInvariant() : "EL EQUIPO " + NetSession.ColorNames[p.Color];

        /// <summary>Where each player starts: around the sand facing the centre; co-op side by side on the south half.</summary>
        public static Vector3 SpawnFor(int slot, int count, bool coop = false)
        {
            if (coop) return new Vector3((slot - (count - 1) * 0.5f) * 1.8f, 0.05f, -5.5f);
            float a = (270f + 360f * slot / Mathf.Max(2, count)) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 7f + Vector3.up * 0.05f;
        }

        bool WaveMode => session != null && (session.ArenaMode == NetSession.ModeWaves || session.ArenaMode == NetSession.ModePrologue);
        bool prologueWon;
        /// <summary>The campaign road: rivals come in encounters along the way (the director spawns them), no end here.</summary>
        /// <summary>The road and chapter I: open land, their directors show the rivals at hand and there is no match to end.</summary>
        bool RoadMode => session != null && (session.ArenaMode == NetSession.ModeRoad || session.ArenaMode == NetSession.ModeChapter1 || session.ArenaMode == NetSession.ModeChapter2 || session.ArenaMode == NetSession.ModeChapter3);

        /// <summary>Host: new rivals or companions (a road encounter): everybody gets their copies.</summary>
        public void AddBots(IEnumerable<Fighter> list)
        {
            if (!coop || session == null || !session.IsHost) return;
            foreach (var f in list) { if (f == null || botIds.ContainsKey(f)) continue; RegisterBot(f); SendSpawn(botIds[f]); }
            RefreshBars();
        }

        public void Init(Fighter localFighter, NetAvatars netAvatars, GameHUD gameHud, ArenaBootstrap bootstrap = null)
        {
            Instance = this;
            session = NetSession.Instance;
            local = localFighter;
            avatars = netAvatars;
            hud = gameHud;
            boot = bootstrap;
            coop = session.ArenaCoop;
            session.GameMessage += OnGame;
            session.RosterChanged += OnRoster;
            Fighter.AnyHitResolved += OnHit;
            Fighter.AnyDied += OnDied;
            Fighter.AnyAttackStarted += OnAttackStarted;
            Fighter.AnyMove += OnMoveAny;
            avatars.RemoteSpawned += _ => RefreshBars();
            string mode = coop ? "CONTRA BOTS: " + NetSession.ModeNames[session.ArenaMode]
                               : session.ArenaTeams ? "POR EQUIPOS" : "TODOS CONTRA TODOS";
            if (session.VersusRounds) mode = "RONDA " + session.Round + "  -  GANA QUIEN SE LLEVE " + session.Room.Target;
            if (VersusField.Endless(session)) mode = "OLEADAS SIN FIN  -  AGUANTAD TODO LO QUE PODAIS";
            else if (session.VersusKills) { mode = "POR BAJAS  -  GANA QUIEN LLEGUE A " + session.Room.Target; local.Health.Unkillable = true; } // a fall is not the end: back on one's feet
            hud?.ShowMessage("ARENA ONLINE  -  " + mode + (session.ArenaUpgrades ? "  -  CON MEJORAS" : "  -  SIN MEJORAS (TODOS IGUALES)"), 3.5f);
            if (coop && session.IsHost && boot != null)
            {
                foreach (var e in boot.Enemies) RegisterBot(e);
                foreach (var e in boot.Allies) RegisterBot(e); // the Spartans: on the players' side
                if (WaveMode) { wave = 1; waveTotal = VersusField.Endless(session) ? 0 : ArenaBootstrap.WaveSizesNow.Length; } // 0: endless
                foreach (var id in bots.Keys) SendSpawn(id);
                RefreshBars();
                UpdateCoopStatus();
            }
            UpdateVersusStatus();
            Debug.Log($"[NETARENA] start mode={session.ArenaMode} teams={session.ArenaTeams} upgrades={session.ArenaUpgrades} me={session.LocalId} team={local.TeamId} hp={local.Health.Max:0} bots={bots.Count}");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (session != null) { session.GameMessage -= OnGame; session.RosterChanged -= OnRoster; }
            Fighter.AnyHitResolved -= OnHit;
            Fighter.AnyDied -= OnDied;
            Fighter.AnyAttackStarted -= OnAttackStarted;
            Fighter.AnyMove -= OnMoveAny;
        }

        /// <summary>Health bars on the right: the rivals (co-op), or the other players / colours.</summary>
        void RefreshBars()
        {
            if (hud == null || avatars == null) return;
            if (RoadMode) return; // the road's director shows the rivals of the encounter at hand
            if (session != null && session.ArenaMode == NetSession.ModePrologue) { hud.ResetEnemies(new List<Fighter>()); return; } // an army: no bars
            if (coop) { hud.ResetEnemies(Rivals); return; }
            var rivals = new List<Fighter>();
            foreach (var r in avatars.Remotes) if (r != null && r.Fighter.TeamId != local.TeamId) rivals.Add(r.Fighter);
            hud.ResetEnemies(rivals);
        }

        /// <summary>The pass (host): a new row came out of the Persian host; everybody gets it.</summary>
        public void AddBots(List<Fighter> fresh)
        {
            if (session == null || !session.IsHost) return;
            foreach (var f in fresh) { if (f == null) continue; RegisterBot(f); SendSpawn(botIds[f]); }
            UpdateCoopStatus();
        }

        /// <summary>Host: these rivals are gone for good (a place of chapter I filled again): everybody forgets them.</summary>
        public void RemoveBots(List<Fighter> gone)
        {
            if (session == null || !session.IsHost) return;
            foreach (var f in gone)
            {
                if (f == null || !botIds.TryGetValue(f, out int id)) continue;
                botIds.Remove(f); bots.Remove(id); botLastPos.Remove(id); botEquip.Remove(id);
                session.Send("BRM", id.ToString());
            }
        }

        // ------------------------------------------------------------------ co-op rivals: the host's side
        void RegisterBot(Fighter f)
        {
            if (f == null || botIds.ContainsKey(f)) return;
            int id = nextBotId++;
            bots[id] = f;
            botIds[f] = id;
            botLastPos[id] = f.transform.position;
            botEquip[id] = Equip(f);
        }

        static string Equip(Fighter f) =>
            (f.CurrentWeapon != null ? f.CurrentWeapon.Stats.Id : "") + "|" + (f.OffWeapon != null ? f.OffWeapon.Stats.Id : "") + "|" +
            (f.EquippedShield != null ? f.EquippedShield.Stats.Id : "");

        /// <summary>Tells everybody who rival <paramref name="id"/> is: body, armour, gear, where, health.</summary>
        void SendSpawn(int id)
        {
            if (!bots.TryGetValue(id, out var f) || f == null) return;
            var g = new NetGladiator { Name = f.DisplayName, Armor = new string[8], Sides = new int[8] };
            if (boot != null && boot.BotLooks.TryGetValue(f, out var app)) g.Look = JsonUtility.ToJson(app);
            var arm = f.Armor;
            if (arm != null)
                for (int i = 0; i < 8; i++) { g.Armor[i] = arm.Pieces[i] != null ? arm.Pieces[i].Id : null; g.Sides[i] = (int)arm.Sides[i]; }
            g.Main = f.CurrentWeapon != null ? f.CurrentWeapon.Stats.Id : "";
            g.Off = f.OffWeapon != null ? f.OffWeapon.Stats.Id : "";
            g.Shield = f.EquippedShield != null ? f.EquippedShield.Stats.Id : "";
            g.Team = f.TeamId;
            g.Down = f.KnockedOut;
            Vector3 p = f.transform.position;
            session.Send("BSP", id + "|" + NetSession.F(p.x) + "|" + NetSession.F(p.y) + "|" + NetSession.F(p.z) + "|" +
                                NetSession.F(f.transform.eulerAngles.y) + "|" + NetSession.F(f.Health.Current) + "|" + NetSession.F(f.Health.Max) + "|" +
                                JsonUtility.ToJson(g));
            if (Chapter3.Active)
            {
                if (f.Mounted != null) session.Send("BMV", id + "|ride|0|" + PosYaw(f));
                else if (f.InActivity) session.Send("BMV", id + "|activity|" + f.ActivityKind + "|" + PosYaw(f));
            }
        }

        /// <summary>The copy (or, for the leader, the one himself) of a companion the leader's game runs, by the start of his name.</summary>
        public Fighter Named(string start)
        {
            foreach (var b in bots.Values) if (b != null && b.DisplayName.StartsWith(start)) return b;
            foreach (var c in copies.Values) if (c != null && c.Fighter.DisplayName.StartsWith(start)) return c.Fighter;
            return null;
        }

        /// <summary>Host: where every rival is, how it moves and its health, in one message.</summary>
        void SendBotStates()
        {
            if (bots.Count == 0) return;
            var sb = new System.Text.StringBuilder();
            foreach (var kv in bots)
            {
                var f = kv.Value;
                if (f == null || !f.IsAlive) continue; // the fallen were told once (BDIE)
                Vector3 p = f.transform.position;
                Vector3 v = (p - botLastPos[kv.Key]) / Mathf.Max(0.01f, stateIntervalUsed);
                v.y = 0f;
                if (v.magnitude > 12f) v = Vector3.zero;
                botLastPos[kv.Key] = p;
                int flags = (f.State == FighterState.Blocking ? 1 : 0) | (f.Crouching ? 2 : 0) | (f.MeleeCharging || f.Charging ? 4 : 0) | (f.KnockedOut ? 8 : 0);
                if (sb.Length > 0) sb.Append(';');
                sb.Append(kv.Key).Append(',').Append(NetSession.F(p.x)).Append(',').Append(NetSession.F(p.y)).Append(',').Append(NetSession.F(p.z)).Append(',')
                  .Append(NetSession.F(f.transform.eulerAngles.y)).Append(',').Append(NetSession.F(v.x)).Append(',').Append(NetSession.F(v.z)).Append(',')
                  .Append(flags).Append(',').Append(NetSession.F(f.Health.Current)).Append(',').Append(NetSession.F(f.Health.Max));
            }
            session.Send("BST", sb.ToString());
        }

        float stateIntervalUsed = 0.1f;

        void OnAttackStarted(Fighter f, AttackType type)
        {
            if (!coop || session == null || !session.IsHost || !botIds.TryGetValue(f, out int id)) return;
            session.Send("BAT", id + "|" + (f.ShieldThrust ? 3 : (int)type) + "|" + PosYaw(f));
        }

        void OnMoveAny(Fighter f, string kind)
        {
            if (!coop || session == null || !session.IsHost || !botIds.TryGetValue(f, out int id)) return;
            switch (kind)
            {
                case "jump": case "vault": case "climb": case "dodge": case "dodge_back": case "taunt": case "cheer": case "gesture": case "knockdown":
                    session.Send("BMV", id + "|" + kind + "|" + f.TauntKind + "|" + PosYaw(f));
                    break;
                case "ride": case "unride": case "activity": case "activity_end": // (chapter III: riders, and who sits down)
                    if (Chapter3.Active) session.Send("BMV", id + "|" + kind + "|" + f.ActivityKind + "|" + PosYaw(f));
                    break;
            }
        }

        static string PosYaw(Fighter f)
        {
            Vector3 p = f.transform.position;
            return NetSession.F(p.x) + "|" + NetSession.F(p.y) + "|" + NetSession.F(p.z) + "|" + NetSession.F(f.transform.eulerAngles.y);
        }

        // ------------------------------------------------------------------ co-op rivals: the other games' copies
        void SpawnCopy(int id, Vector3 pos, float yaw, float hp, float max, NetGladiator g)
        {
            if (copies.TryGetValue(id, out var have) && have != null) { have.Fighter.Health.SetNet(hp, max); return; }
            var look = g.Appearance();
            if ((Prologue.Active || Journey.Active) && g.Team != 1) look.NoCrest = true; // the hoplites of the line wear no plume
            var f = CharacterFactory.Create(g.Name, look, pos, Quaternion.Euler(0f, yaw, 0f), g.Team, g.ArmorSet);
            f.Harmless = true; // the host's game decides what it does and what happens to it
            f.DisarmResistance = 1f;
            f.Health.SetMax(max, true);
            var r = f.gameObject.AddComponent<RemoteFighter>();
            r.Init(id, f, Camera.main, g.Name, new Color(0.25f, 0.3f, 0.5f));
            r.OnEquip(g.Main, g.Off, g.Shield);
            r.HideTag();
            r.OnState(pos, yaw, Vector3.zero, 0);
            copies[id] = r;
            // chapter I: the ghosts are seen through, the wolves are wolves
            if (g.Name == "Espectro micenico" || g.Name == "Guardian del fuerte") Gladiator.Arena.Ghost.Make(f, pos, false);
            else if (g.Name == "El Señor de Micenas") Gladiator.Arena.Ghost.Make(f, pos, false, Gladiator.Arena.Ghost.LordTint);
            else if (g.Name == "Lobo" || g.Name == "Lobo alfa") { var wb = f.gameObject.AddComponent<Gladiator.Arena.WolfBody>(); if (g.Name == "Lobo alfa") wb.Size = 1.45f; }
            gotBots = true;
            if (hp <= 0f) KillCopy(r);
            else { f.Health.SetNet(hp, max); if (g.Down) f.KnockDown(-f.transform.forward, 1e5f); }
            RefreshBars();
            UpdateCoopStatus();
            Debug.Log($"[NETARENA] rival copy {id} {g.Name} hp={hp:0}/{max:0} weapon={g.Main}");
        }

        static void KillCopy(RemoteFighter r)
        {
            if (r == null || !r.Fighter.IsAlive) return;
            r.Fighter.Health.SetNet(1f, r.Fighter.Health.Max);
            r.Fighter.Health.TakeDamage(10f);
        }

        void OnBotStates(string payload)
        {
            foreach (var e in payload.Split(';'))
            {
                var a = e.Split(',');
                if (a.Length < 10 || !int.TryParse(a[0], out int id) || !copies.TryGetValue(id, out var r) || r == null) continue;
                BotStatesReceived++;
                if (!r.Fighter.IsAlive) continue;
                if (Chapter3.Active && local != null) // (the mountain is big: who is far is not shown, there is no ground under him here)
                {
                    float fx = NetSession.PF(a[1]) - local.transform.position.x, fz = NetSession.PF(a[3]) - local.transform.position.z; bool near = fx * fx + fz * fz < 240f * 240f;
                    r.ShowHorse(near); if (!near) { r.OnState(Vector3.zero, 0f, Vector3.zero, 0, false); continue; }
                }
                r.OnState(new Vector3(NetSession.PF(a[1]), NetSession.PF(a[2]), NetSession.PF(a[3])), NetSession.PF(a[4]),
                          new Vector3(NetSession.PF(a[5]), 0f, NetSession.PF(a[6])), int.TryParse(a[7], out int fl) ? fl : 0);
                // knocked out: he lies here as long as he does in the host's game
                var rb = r.Fighter;
                if (rb.HauledBy == null)
                {
                    if ((fl & 8) != 0) { if (!rb.KnockedOut && !rb.Ragdolled) rb.KnockDown(-rb.transform.forward, 1e5f); }
                    else if (rb.KnockedOut) rb.WakeUp(0.6f);
                }
                float hp = NetSession.PF(a[8]);
                if (hp > 0f) r.Fighter.Health.SetNet(hp, NetSession.PF(a[9]));
            }
        }

        // ------------------------------------------------------------------ blows
        void OnHit(HitResult r)
        {
            if (ended || r.Target == null) return;
            // We hit someone's copy: their game (or, for a rival, the host's) applies it.
            if (r.Attacker == local)
            {
                var rf = r.Target.GetComponent<RemoteFighter>();
                if (rf == null) return;
                Vector3 d = r.Target.transform.position - local.transform.position; d.y = 0f;
                d = d.sqrMagnitude > 0.01f ? d.normalized : local.transform.forward;
                if (rf.PlayerId >= BotIdBase)
                {
                    if (!r.Target.IsAlive) return;
                    session.Send("BH", rf.PlayerId + "|" + NetSession.F(r.Target.LastRawDamage) + "|" + (int)r.Type + "|" + NetSession.F(d.x) + "|" + NetSession.F(d.z));
                    BotHitsSent++;
                    return;
                }
                if (dead.Contains(rf.PlayerId) || (coop && !local.IsFoe(rf.Fighter))) return;
                session.Send("HT", rf.PlayerId + "|" + NetSession.F(r.Target.LastRawDamage) + "|" + (int)r.Type + "|" + NetSession.F(d.x) + "|" + NetSession.F(d.z));
                HitsSent++;
                return;
            }
            // Co-op, host: a rival hit a player's copy here: that player's game applies it.
            if (coop && session.IsHost && r.Attacker != null && botIds.TryGetValue(r.Attacker, out int botId))
            {
                var rf = r.Target.GetComponent<RemoteFighter>();
                if (rf == null || rf.PlayerId >= BotIdBase || dead.Contains(rf.PlayerId)) return;
                Vector3 d = r.Target.transform.position - r.Attacker.transform.position; d.y = 0f;
                d = d.sqrMagnitude > 0.01f ? d.normalized : r.Attacker.transform.forward;
                session.Send("HT", rf.PlayerId + "|" + NetSession.F(r.Target.LastRawDamage) + "|" + (int)r.Type + "|" + NetSession.F(d.x) + "|" + NetSession.F(d.z) + "|" + botId);
            }
        }

        void OnDied(Fighter f)
        {
            if (coop && session != null && session.IsHost && botIds.TryGetValue(f, out int bid))
            {
                session.Send("BDIE", bid.ToString());
                Debug.Log("[NETARENA] rival " + bid + " " + f.DisplayName + " fell");
                UpdateCoopStatus();
                CheckEnd();
                return;
            }
            if (f != local || dead.Contains(session.LocalId)) return;
            dead.Add(session.LocalId);
            int killer = local.LastAttacker != null && local.LastAttacker.GetComponent<RemoteFighter>() != null
                ? local.LastAttacker.GetComponent<RemoteFighter>().PlayerId : 0;
            session.Send("DIE", killer.ToString());
            SendHp(true);
            string by = killer > 0 && killer < BotIdBase && session.Get(killer) != null ? "  -  TE VENCIO " + session.Get(killer).G.Name.ToUpperInvariant()
                      : local.LastAttacker != null && coop ? "  -  TE VENCIO " + local.LastAttacker.DisplayName.ToUpperInvariant() : "";
            hud?.ShowMessage("HAS CAIDO" + by + (coop ? "  -  TUS COMPAÑEROS SIGUEN" : ""), 3f);
            Debug.Log("[NETARENA] I died, killer=" + killer);
            CheckEnd();
        }

        void OnGame(int from, string type, string payload)
        {
            string[] a = payload.Split('|');
            switch (type)
            {
                case "HT":
                {
                    if (a.Length < 5 || !int.TryParse(a[0], out int target) || target != session.LocalId || ended || !local.IsAlive) return;
                    Fighter attacker = null;
                    if (a.Length > 5 && int.TryParse(a[5], out int bid) && copies.TryGetValue(bid, out var bc) && bc != null) attacker = bc.Fighter;
                    else { var rf = avatars != null ? avatars.Remote(from) : null; attacker = rf != null ? rf.Fighter : null; }
                    Vector3 dir = new Vector3(NetSession.PF(a[3]), 0f, NetSession.PF(a[4]));
                    var type2 = (AttackType)Mathf.Clamp(int.TryParse(a[2], out int t) ? t : 0, 0, 2);
                    local.ReceiveHit(attacker, NetSession.PF(a[1]), type2, dir.sqrMagnitude > 0.01f ? dir.normalized : -local.transform.forward);
                    HitsTaken++;
                    SendHp(true);
                    break;
                }
                case "HP":
                {
                    if (a.Length < 2) return;
                    var rf = avatars != null ? avatars.Remote(from) : null;
                    if (rf != null) rf.Fighter.Health.SetNet(NetSession.PF(a[0]), NetSession.PF(a[1]));
                    break;
                }
                case "DIE":
                {
                    if (dead.Contains(from)) return;
                    dead.Add(from);
                    var rf = avatars != null ? avatars.Remote(from) : null;
                    if (rf != null && rf.Fighter.IsAlive) { rf.Fighter.Health.SetNet(1f, rf.Fighter.Health.Max); rf.Fighter.Health.TakeDamage(10f); }
                    var p = session.Get(from);
                    int.TryParse(payload, out int killer);
                    string who = p != null ? p.G.Name.ToUpperInvariant() : "UN GLADIADOR";
                    string by = killer == session.LocalId ? "  -  ¡LO HAS VENCIDO TU!" : killer > 0 && session.Get(killer) != null ? "  -  LO VENCIO " + session.Get(killer).G.Name.ToUpperInvariant() : "";
                    hud?.ShowMessage("¡" + who + " CAE!" + by, 2.5f);
                    Debug.Log("[NETARENA] player " + from + " died, killer=" + killer);
                    CheckEnd();
                    break;
                }
                case "AEND":
                    ShowEnd(payload);
                    break;
                case "RND": // the host: a round is over
                    ShowRound(payload);
                    break;
                case "DMK": // a match by kills: a player fell (and comes back in a moment)
                {
                    int.TryParse(payload, out int killer);
                    if (session.IsHost) session.AddKill(killer);
                    var p = session.Get(from);
                    string who = p != null ? p.G.Name.ToUpperInvariant() : "UN GLADIADOR";
                    string by = killer == session.LocalId ? "  -  ¡LO HAS VENCIDO TU!" : killer > 0 && session.Get(killer) != null ? "  -  LO VENCIO " + session.Get(killer).G.Name.ToUpperInvariant() : "";
                    hud?.ShowMessage("¡" + who + " CAE!" + by, 2.5f);
                    Debug.Log("[NETARENA] player " + from + " down (kills), killer=" + killer);
                    break;
                }

                // ---- co-op rivals
                case "PLW": // the host: the last Persian wave broke
                    if (!session.IsHost) { prologueWon = true; PrologueDirector.Instance?.AfterBattle(); }
                    break;
                case "BREQ": // a game that just loaded the arena asks for the rivals
                    if (coop && session.IsHost)
                    {
                        foreach (var id in bots.Keys) SendSpawn(id);
                        if (wave > 0) session.Send("BWV", wave + "|" + waveTotal);
                    }
                    break;
                case "BSP":
                {
                    if (session.IsHost) return;
                    var b = payload.Split(new[] { '|' }, 8);
                    if (b.Length < 8 || !int.TryParse(b[0], out int id)) return;
                    NetGladiator g = null;
                    try { g = JsonUtility.FromJson<NetGladiator>(b[7]); } catch { }
                    if (g == null) return;
                    SpawnCopy(id, new Vector3(NetSession.PF(b[1]), NetSession.PF(b[2]), NetSession.PF(b[3])), NetSession.PF(b[4]),
                              NetSession.PF(b[5]), NetSession.PF(b[6]), g);
                    break;
                }
                case "BST":
                    if (!session.IsHost) OnBotStates(payload);
                    break;
                case "BAT":
                {
                    if (session.IsHost || a.Length < 6 || !int.TryParse(a[0], out int id) || !copies.TryGetValue(id, out var r) || r == null || !r.Fighter.IsAlive) return;
                    r.OnAttack((AttackType)Mathf.Clamp(int.TryParse(a[1], out int t) ? t : 0, 0, 3),
                               new Vector3(NetSession.PF(a[2]), NetSession.PF(a[3]), NetSession.PF(a[4])), NetSession.PF(a[5]));
                    break;
                }
                case "BMV":
                {
                    if (session.IsHost || a.Length < 7 || !int.TryParse(a[0], out int id) || !copies.TryGetValue(id, out var r) || r == null || !r.Fighter.IsAlive) return;
                    r.OnMove(a[1], int.TryParse(a[2], out int k) ? k : 0,
                             new Vector3(NetSession.PF(a[3]), NetSession.PF(a[4]), NetSession.PF(a[5])), NetSession.PF(a[6]));
                    break;
                }
                case "BEQ":
                {
                    if (session.IsHost || a.Length < 4 || !int.TryParse(a[0], out int id) || !copies.TryGetValue(id, out var r) || r == null) return;
                    r.OnEquip(a[1], a[2], a[3]);
                    break;
                }
                case "BDIE":
                {
                    if (session.IsHost || !int.TryParse(payload, out int id) || !copies.TryGetValue(id, out var r)) return;
                    KillCopy(r);
                    UpdateCoopStatus();
                    break;
                }
                case "BWV":
                {
                    if (session.IsHost || a.Length < 2) return;
                    int.TryParse(a[0], out int w); int.TryParse(a[1], out waveTotal);
                    if (w > wave && w > 1) hud?.ShowMessage(waveTotal == 0 ? WaveLine(w, 0) : $"OLEADA {w}  -  ¡MAS RIVALES!", 2.5f);
                    wave = w;
                    UpdateCoopStatus();
                    break;
                }
                case "CRY": // a player lifts, puts down or throws a fallen body
                    OnCarry(from, a);
                    break;
                case "BRM": // a rival gone for good (its place filled again)
                    if (int.TryParse(payload, out int gone) && copies.TryGetValue(gone, out var rc)) { copies.Remove(gone); if (rc != null) Destroy(rc.gameObject); RefreshBars(); }
                    break;
                case "BH": // host: a player hit the copy of a rival in their game
                {
                    if (!session.IsHost || a.Length < 5 || !int.TryParse(a[0], out int id) || !bots.TryGetValue(id, out var bot) || bot == null || !bot.IsAlive || ended) return;
                    var rf = avatars != null ? avatars.Remote(from) : null;
                    Vector3 dir = new Vector3(NetSession.PF(a[3]), 0f, NetSession.PF(a[4]));
                    bot.ReceiveHit(rf != null ? rf.Fighter : null, NetSession.PF(a[1]), (AttackType)Mathf.Clamp(int.TryParse(a[2], out int t) ? t : 0, 0, 2),
                                   dir.sqrMagnitude > 0.01f ? dir.normalized : -bot.transform.forward);
                    BotHitsApplied++;
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ the fallen carried on a shoulder (BodyCarry)
        /// <summary>The id every game knows this body by (a rival or a companion the host runs), or -1.</summary>
        public int CarryId(Fighter f)
        {
            if (f == null || session == null || !coop) return -1;
            if (session.IsHost) return botIds.TryGetValue(f, out int id) ? id : -1;
            var rf = f.GetComponent<RemoteFighter>();
            return rf != null && copies.TryGetValue(rf.PlayerId, out var c) && c == rf ? rf.PlayerId : -1;
        }

        Fighter BodyById(int id) =>
            session.IsHost ? (bots.TryGetValue(id, out var b) ? b : null) : (copies.TryGetValue(id, out var r) && r != null ? r.Fighter : null);

        /// <summary>This player lifts ("pick"), puts down ("drop") or throws ("throw") a body: the other games do the same with their copy.</summary>
        public void SendCarry(string kind, Fighter body, Vector3 v)
        {
            int id = CarryId(body);
            if (id < 0 || session == null) return;
            // and where the body is as it leaves (the others start it from there: their copy of this player may lag)
            Vector3 at = body.Rag != null && body.Rag.Hips != null ? body.Rag.Hips.position : body.transform.position;
            session.Send("CRY", kind + "|" + id + "|" + NetSession.F(v.x) + "|" + NetSession.F(v.y) + "|" + NetSession.F(v.z) + "|" +
                                NetSession.F(at.x) + "|" + NetSession.F(at.y) + "|" + NetSession.F(at.z));
            CarrySent++;
        }

        public int CarrySent { get; private set; }
        public int CarryReceived { get; private set; }

        void OnCarry(int from, string[] a)
        {
            if (a.Length < 5 || !int.TryParse(a[1], out int id)) return;
            var rf = avatars != null ? avatars.Remote(from) : null;
            var by = rf != null ? rf.Fighter : null;
            var body = BodyById(id);
            if (by == null || body == null) { Debug.Log($"[NETARENA] carry {a[0]} from {from}: no {(by == null ? "player" : "body " + id)} here"); return; }
            CarryReceived++;
            Vector3 v = new Vector3(NetSession.PF(a[2]), NetSession.PF(a[3]), NetSession.PF(a[4]));
            switch (a[0])
            {
                case "pick":
                {
                    var holder = body.HauledBy;
                    if (holder != null && holder != by)
                    {
                        // two took it at once: the lower player id keeps it, in every game alike
                        var hr = holder.GetComponent<RemoteFighter>();
                        int holderId = hr != null ? hr.PlayerId : session.LocalId;
                        if (holderId < from) return;
                        if (holder == local) hud?.ShowMessage(by.DisplayName.ToUpperInvariant() + " LO HA LEVANTADO ANTES", 2f);
                        BodyCarry.Lose(holder, false);
                    }
                    BodyCarry.Attach(by, body);
                    break;
                }
                case "drop":
                case "throw":
                    if (by.Hauling != body) break;
                    if (a.Length >= 8 && body.Rag != null && body.Rag.Hips != null)
                    {
                        Vector3 at = new Vector3(NetSession.PF(a[5]), NetSession.PF(a[6]), NetSession.PF(a[7]));
                        Vector3 d = at - body.Rag.Hips.position;
                        BodyCarry.Release(by, v, a[0] == "throw");
                        if (d.magnitude < 4f) body.Rag.Shift(d);
                    }
                    else BodyCarry.Release(by, v, a[0] == "throw");
                    break;
            }
        }

        void OnRoster() { if (!ended) { CheckEnd(); CheckKills(); } UpdateVersusStatus(); } // somebody left: they are out

        void SendHp(bool force)
        {
            float hp = local.Health.Current;
            if (!force && Mathf.Approximately(hp, lastHp)) return;
            lastHp = hp;
            session.Send("HP", NetSession.F(hp) + "|" + NetSession.F(local.Health.Max));
        }

        void UpdateCoopStatus()
        {
            if (!coop || hud == null || RoadMode) return;
            int alive = 0, total = 0;
            foreach (var f in Rivals) { total++; if (f.IsAlive) alive++; }
            if (session.ArenaMode == NetSession.ModePrologue && prologueWon) return; // the director's objective now
            if (session.ArenaMode == NetSession.ModePrologue) { hud.SetStatus($"PERSAS EN PIE {alive}    CAIDOS {total - alive}"); return; }
            hud.SetStatus((wave > 0 ? (waveTotal > 0 ? $"OLEADA {wave}/{waveTotal}    " : $"OLEADA {wave}    ") : "") + (session.ArenaMode == NetSession.ModePrologue ? "PERSAS EN PIE " : "RIVALES EN PIE ") + (waveTotal == 0 && wave > 0 ? alive.ToString() : $"{alive}/{total}"));
        }

        // ------------------------------------------------------------------ the end (the host decides)
        void CheckEnd()
        {
            if (ended || roundOver || session == null || !session.IsHost || RoadMode) return; // the road has no end here
            var standing = new List<NetPlayer>();
            foreach (var p in session.Players) if (!dead.Contains(p.Id)) standing.Add(p);
            string text;
            if (coop)
            {
                if (standing.Count == 0) text = waveTotal == 0 && wave > 0 ? "DERROTA  -  CAISTEIS EN LA OLEADA " + wave : "DERROTA  -  LOS RIVALES GANAN";
                else
                {
                    foreach (var b in bots.Values) if (b != null && b.IsAlive && b.TeamId != local.TeamId) return;
                    if (WaveMode && (waveTotal == 0 || wave < waveTotal))
                    {
                        if (nextWaveAt < 0f)
                        {
                            nextWaveAt = Time.time + (session.ArenaMode == NetSession.ModePrologue ? Gladiator.Arena.Prologue.WavePause : 3.5f);
                            if (session.ArenaMode == NetSession.ModePrologue && boot != null)
                                foreach (var f in boot.RestAllies()) { RegisterBot(f); SendSpawn(botIds[f]); } // the fresh men, for everybody
                            string msg = $"¡OLEADA {wave} SUPERADA!";
                            hud?.ShowMessage(msg, 3f);
                        }
                        return;
                    }
                    if (session.ArenaMode == NetSession.ModePrologue)
                    {
                        if (Gladiator.Arena.Prologue.LeftInHost > 0) return; // the host still sends rows
                        // the pass held: the story goes on for everybody (Leonidas, the letter, the road)
                        if (!prologueWon) { prologueWon = true; session.Send("PLW", "1"); PrologueDirector.Instance?.AfterBattle(); }
                        return;
                    }
                    text = "VICTORIA  -  " + (session.ArenaMode == NetSession.ModeChampion ? "¡EL CAMPEON HA CAIDO!" :
                                              session.ArenaMode == NetSession.ModeWaves ? "¡TODAS LAS OLEADAS SUPERADAS!" : "¡TODOS LOS RIVALES HAN CAIDO!");
                }
            }
            else
            {
                var sides = new HashSet<int>();
                foreach (var p in standing) sides.Add(TeamOf(session, p));
                if (sides.Count > 1) return;
                if (session.VersusRounds && session.Players.Count > 1 && BothTeamsHere())
                {
                    // a round: to the side left standing; the match goes on until one has won enough of them
                    roundOver = true; // first: the score's roster comes back here (OnRoster)
                    int team = standing.Count > 0 ? standing[0].Team : -1;
                    session.WinRound(team);
                    int wa = session.RoundWins[0], wb = session.RoundWins[1];
                    string score = $"{session.Room.TeamNames[0]} {wa} - {wb} {session.Room.TeamNames[1]}";
                    if (team < 0 || (wa < session.Room.Target && wb < session.Room.Target))
                    {
                        string line = (team < 0 ? "RONDA " + session.Round + " NULA: CAEN TODOS" : "RONDA " + session.Round + " PARA " + TeamLabel(session, standing[0])) + "|" + score;
                        session.Send("RND", line);
                        ShowRound(line);
                        return;
                    }
                    text = "GANA " + TeamLabel(session, standing[0]) + "  (" + score + ")";
                    session.Send("AEND", text);
                    ShowEnd(text);
                    return;
                }
                if (standing.Count == 0) text = "EMPATE";
                else if (session.ArenaTeams) text = "GANA " + TeamLabel(session, standing[0]);
                else text = "GANA " + standing[0].G.Name.ToUpperInvariant();
            }
            session.Send("AEND", text);
            ShowEnd(text);
        }

        /// <summary>The words for a new wave: how many, and the archers and champions in it (endless waves).</summary>
        string WaveLine(int w, int count)
        {
            if (waveTotal > 0) return $"OLEADA {w}  -  {count} RIVALES";
            var plan = VersusField.WavePlan(w, session != null ? session.Players.Count : 1);
            string s = $"OLEADA {w}  -  {plan.soldiers + plan.archers + plan.bosses} RIVALES";
            if (plan.archers > 0) s += $"  -  {plan.archers} ARQUEROS";
            if (plan.bosses > 0) s += plan.bosses == 1 ? "  -  ¡UN CAMPEON!" : $"  -  ¡{plan.bosses} CAMPEONES!";
            return s;
        }

        // ------------------------------------------------------------------ the versus: rounds and kills
        public const float RoundPause = 4.5f, RespawnSeconds = 3f;
        float nextRoundAt = -1f, respawnAt = -1f, statusTimer;
        bool roundOver, roundShown, down;
        /// <summary>A match by kills: times this player fell and came back (tests).</summary>
        public int Respawns { get; private set; }

        bool BothTeamsHere() => session.Players.Exists(p => p.Team == 0) && session.Players.Exists(p => p.Team == 1);

        /// <summary>"what happened|the score": the banner between rounds (the host loads the next one).</summary>
        void ShowRound(string line)
        {
            if (roundShown || ended) return;
            roundShown = true;
            roundOver = true;
            var parts = line.Split('|');
            bool mine = session.Local != null && parts[0].Contains(TeamLabel(session, session.Local));
            hud?.ShowBanner(parts[0], (parts.Length > 1 ? parts[1] + "   " : "") + "SIGUIENTE RONDA EN UNOS SEGUNDOS",
                            mine ? new Color(1f, 0.8f, 0.25f) : new Color(0.85f, 0.15f, 0.1f));
            if (session.IsHost) nextRoundAt = Time.unscaledTime + RoundPause;
            Debug.Log("[NETARENA] round over: " + line.Replace('|', ' '));
        }

        /// <summary>A match by kills: fallen (one's health down to the last point): on the ground a moment, the kill to whoever did it.</summary>
        void GoDown()
        {
            down = true;
            respawnAt = Time.time + RespawnSeconds;
            local.KnockDown(local.LastAttacker != null ? local.transform.position - local.LastAttacker.transform.position : -local.transform.forward, RespawnSeconds + 1f);
            var rf = local.LastAttacker != null ? local.LastAttacker.GetComponent<RemoteFighter>() : null;
            int killer = rf != null && rf.PlayerId < BotIdBase ? rf.PlayerId : 0;
            session.Send("DMK", killer.ToString());
            if (session.IsHost) session.AddKill(killer);
            var kp = session.Get(killer);
            hud?.ShowMessage("HAS CAIDO" + (kp != null ? "  -  TE VENCIO " + kp.G.Name.ToUpperInvariant() : "") + "  -  VUELVES EN " + (int)RespawnSeconds + " s", 2.5f);
            Debug.Log("[NETARENA] down (kills), killer=" + killer);
            SendHp(true);
        }

        /// <summary>Back on one's feet, whole, at the place farthest from the foes.</summary>
        void Respawn()
        {
            down = false;
            respawnAt = -1f;
            local.WakeUp(0f);
            Vector3 at = VersusField.RespawnSpot(session, local);
            var cc = local.Controller;
            if (cc != null) cc.enabled = false;
            local.transform.SetPositionAndRotation(at, VersusField.StartFacing(session, at));
            if (cc != null) cc.enabled = true;
            local.Health.Heal(local.Health.Max);
            Respawns++;
            SendHp(true);
            Debug.Log($"[NETARENA] respawn at {at}");
        }

        /// <summary>Host: someone reached the kills: the match is over.</summary>
        void CheckKills()
        {
            if (ended || session == null || !session.IsHost || !session.VersusKills) return;
            int n = session.Room.Target;
            string text = null;
            if (session.Room.Kind == RoomSettings.DeathmatchTeams)
            {
                int a = session.TeamKills(0), b = session.TeamKills(1);
                string score = $"{session.Room.TeamNames[0]} {a} - {b} {session.Room.TeamNames[1]}";
                var best = session.Players.Find(p => p.Team == (a >= b ? 0 : 1));
                if ((a >= n || b >= n) && best != null) text = "GANA " + TeamLabel(session, best) + "  (" + score + ")";
            }
            else
            {
                NetPlayer best = null;
                foreach (var p in session.Players) if (best == null || p.Kills > best.Kills) best = p;
                if (best != null && best.Kills >= n) text = "GANA " + best.G.Name.ToUpperInvariant() + "  (" + best.Kills + " BAJAS)";
            }
            if (text == null) return;
            session.Send("AEND", text);
            ShowEnd(text);
        }

        /// <summary>The score in the HUD's status line.</summary>
        void UpdateVersusStatus()
        {
            if (hud == null || coop || session == null) return;
            var r = session.Room;
            if (session.VersusRounds)
                hud.SetStatus($"RONDA {session.Round}    {r.TeamNames[0]} {session.RoundWins[0]} - {session.RoundWins[1]} {r.TeamNames[1]}    (A {r.Target})");
            else if (session.VersusKills && r.Kind == RoomSettings.DeathmatchTeams)
                hud.SetStatus($"BAJAS    {r.TeamNames[0]} {session.TeamKills(0)} - {session.TeamKills(1)} {r.TeamNames[1]}    (A {r.Target})");
            else if (session.VersusKills)
            {
                NetPlayer best = null;
                foreach (var p in session.Players) if (best == null || p.Kills > best.Kills) best = p;
                var me = session.Local;
                hud.SetStatus($"TUS BAJAS {(me != null ? me.Kills : 0)}    PRIMERO: {(best != null ? best.G.Name.ToUpperInvariant() + " " + best.Kills : "-")}    (A {r.Target})");
            }
        }

        void UpdateVersus()
        {
            if (coop || session == null) return;
            statusTimer -= Time.unscaledDeltaTime;
            if (statusTimer <= 0f) { statusTimer = 0.5f; UpdateVersusStatus(); }
            if (session.VersusKills && !ended && local != null)
            {
                if (!down && local.IsAlive && local.Health.Current <= 1.01f) GoDown();
                else if (down && Time.time >= respawnAt) Respawn();
            }
            if (session.IsHost && nextRoundAt > 0f && Time.unscaledTime >= nextRoundAt && !ended)
            {
                nextRoundAt = -1f;
                session.NextRound();
            }
        }

        void ShowEnd(string text)
        {
            if (ended) return;
            ended = true;
            Winner = text;
            endAt = Time.unscaledTime + BackToLudusSeconds;
            if (session.ArenaMode == NetSession.ModePrologue)
            {
                hud?.ShowBanner("HABEIS CAIDO EN LAS TERMOPILAS", session.IsHost ? "VOLVEIS A LA LINEA EN UNOS SEGUNDOS" : "EL ANFITRION OS DEVOLVERA A LA LINEA",
                                new Color(0.85f, 0.15f, 0.1f));
                return;
            }
            Debug.Log("[NETARENA] end: " + text);
            bool iWon = coop ? text.StartsWith("VICTORIA")
                             : text.Contains(session.ArenaTeams && session.Local != null ? TeamLabel(session, session.Local)
                                                                                        : (session.Local != null ? session.Local.G.Name.ToUpperInvariant() : "#"));
            // the purse: one for the whole match, split between the players (co-op: everybody; versus: the winners
            // collect their part, the rest a consolation). Only the first arena of the day pays.
            int players = 0; foreach (var pl in session.Players) players++;
            players = Mathf.Max(1, players);
            var gm = Gladiator.Core.GameManager.Instance;
            int day = gm != null ? gm.DayCycle.Day : 1;
            int purse = session.ArenaMode == NetSession.ModeChampion ? 250 + 20 * day
                      : session.ArenaMode == NetSession.ModeWaves ? 350 + 10 * day
                      : 100 + 25 * day;
            bool paid = gm != null && !gm.DayCycle.FoughtToday;
            Purse = purse; Share = 0;
            if (paid)
            {
                Share = coop ? (iWon ? purse / players : Mathf.Max(5, purse / players / 6))
                             : (iWon ? purse / players : 10);
                gm.Profile.AddDenarii(Share);
                gm.Profile.RecordFight(iWon);
                gm.DayCycle.LastReward = Share;
                gm.DayCycle.MarkFought();
            }
            if (gm != null) Gladiator.Progression.Boons.SettleArena(gm.Profile, iWon);
            // the games fill the day: back in town it is 20:00 (the host's clock is everybody's)
            var simT = Gladiator.Town.TownSimulation.Instance;
            if (simT != null && session.IsHost) simT.AdvanceTo(Gladiator.Progression.DayCycleManager.ArenaCloses);
            Debug.Log($"[NETARENA] purse={purse} players={players} share={Share} paid={paid} won={iWon}");
            string money = paid ? "+" + Share + " DENARIOS (bolsa de " + purse + " entre " + players + ")   " : "AMISTOSO: HOY YA COBRASTE   ";
            hud?.ShowBanner(text, money + (session.IsHost ? "VOLVEIS A LA SALA EN UNOS SEGUNDOS" : "EL ANFITRION OS LLEVARA A LA SALA"),
                            iWon ? new Color(1f, 0.8f, 0.25f) : new Color(0.85f, 0.15f, 0.1f));
        }

        /// <summary>Autotest: the host brings every rival down at once.</summary>
        public void DebugKillAllBots()
        {
            if (!session.IsHost) return;
            foreach (var b in new List<Fighter>(bots.Values)) if (b != null && b.IsAlive) b.Health.TakeDamage(99999f);
        }

        void Update()
        {
            if (session == null || !session.Active) return;
            UpdateVersus();
            hpTimer -= Time.deltaTime;
            if (hpTimer <= 0f) { hpTimer = 1f; SendHp(true); } // also tells late joiners
            else SendHp(false);

            if (coop)
            {
                if (session.IsHost)
                {
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f) { stateIntervalUsed = Mathf.Max(0.02f, 0.1f - stateTimer); stateTimer = 0.1f; SendBotStates(); }
                    equipTimer -= Time.deltaTime;
                    if (equipTimer <= 0f)
                    {
                        equipTimer = 0.4f;
                        foreach (var kv in bots)
                        {
                            if (kv.Value == null) continue;
                            string eq = Equip(kv.Value);
                            if (botEquip[kv.Key] != eq) { botEquip[kv.Key] = eq; session.Send("BEQ", kv.Key + "|" + eq); }
                        }
                    }
                    if (!ended && nextWaveAt > 0f && Time.time >= nextWaveAt && boot != null)
                    {
                        nextWaveAt = -1f;
                        wave++;
                        var fresh = boot.SpawnWave(wave);
                        foreach (var f in fresh) { RegisterBot(f); SendSpawn(botIds[f]); }
                        session.Send("BWV", wave + "|" + waveTotal);
                        hud?.ShowMessage(WaveLine(wave, fresh.Count), 2.5f);
                        RefreshBars();
                        UpdateCoopStatus();
                        Debug.Log($"[NETARENA] wave {wave}: {fresh.Count} rivals");
                    }
                }
                else if (!gotBots)
                {
                    requestTimer -= Time.unscaledDeltaTime;
                    if (requestTimer <= 0f) { requestTimer = 1f; session.Send("BREQ", ""); }
                }
            }

            if (ended && session.IsHost && endAt > 0f && Time.unscaledTime >= endAt)
            {
                endAt = -1f;
                if (session.ArenaMode == NetSession.ModePrologue) session.StartArena(false, false, NetSession.ModePrologue); // the battle again
                else session.BackToLobby();
            }
        }
    }
}
