using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Gladiator.Character;
using Gladiator.Core;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gladiator.Net
{
    public enum NetRole { None, Host, Client }

    /// <summary>What each player brings to a multiplayer game: their saved gladiator (look, gear, stats).</summary>
    [Serializable]
    public class NetGladiator
    {
        public string Name;
        public string Look;          // CharacterAppearance as JSON
        public string[] Armor;
        public int[] Sides;
        public string Main, Off, Shield;
        public int Str, Agi, Res;
        /// <summary>Co-op rivals: the side a host's AI fighter is on (the Spartans fight with the players).</summary>
        public int Team = 1;
        /// <summary>Co-op rivals: lying knocked out.</summary>
        public bool Down;

        public static NetGladiator FromProfile(PlayerProfile p)
        {
            return new NetGladiator
            {
                Name = string.IsNullOrEmpty(p.Name) ? "Gladiador" : p.Name,
                Look = JsonUtility.ToJson(p.Appearance),
                Armor = (string[])p.Armor.Clone(),
                Sides = (int[])p.ArmorSides.Clone(),
                Main = p.MainHand, Off = p.OffHand, Shield = p.ShieldId,
                Str = p.Strength, Agi = p.Agility, Res = p.Resistance,
            };
        }

        public CharacterAppearance Appearance()
        {
            CharacterAppearance a = null;
            try { a = JsonUtility.FromJson<CharacterAppearance>(Look); } catch { }
            if (a == null) a = new CharacterAppearance();
            a.Name = Name;
            return a;
        }

        public ArmorSet ArmorSet => ArmorSet.FromIds(Armor ?? new string[8], Sides);
        public string LookSignature => Look + "|" + string.Join(",", Armor ?? new string[0]) + "|" + string.Join(",", Sides ?? new int[0]);
    }

    [Serializable]
    public class NetPlayer
    {
        public int Id;
        public bool Host;
        public string Address;
        public NetGladiator G;
        /// <summary>Own colour chosen in the room (see NetSession.ColorNames): his clothes when there are no teams.</summary>
        public int Color;
        /// <summary>Waiting room, by teams: 0 team A, 1 team B, -1 not placed yet.</summary>
        public int Team = -1;
        /// <summary>Waiting room: pressed LISTO.</summary>
        public bool Ready;
        /// <summary>Versus by kills: how many this player has brought down in this match.</summary>
        public int Kills;
    }

    /// <summary>The leader's campaign as it starts, for everybody: a new one (the room's CAPITULO I / II), or his saved one
    /// (CONTINUAR): what is done in it, its clock and the place he left it at, so that all go on together from there.</summary>
    [Serializable]
    public class NetCampaign
    {
        public bool Fresh, Resume, HasPos, Villager;
        /// <summary>Whose game it is, from save to save: each guest keeps his own things of it by this.</summary>
        public string Id = "";
        public int Day;
        public float Hour;
        public Vector3 Pos, Rest;
        public bool HasRest;
        public List<string> Facts = new List<string>(), Found = new List<string>();
        /// <summary>Chapter III going on: the leader's save (without his own things), as it was written.</summary>
        public string Ch3 = "";

        public static NetCampaign From(ChapterSave.Ch1 c) => c == null ? new NetCampaign() : new NetCampaign
        { Resume = true, HasPos = c.HasPos || c.HasRest, Pos = c.HasPos ? c.Pos : c.Rest, HasRest = c.HasRest, Rest = c.Rest, Day = c.Day, Hour = c.Hour, Facts = c.Facts };
        public static NetCampaign From(ChapterSave.Ch2 c) => c == null ? new NetCampaign() : new NetCampaign
        { Resume = true, Id = c.Id, Day = c.Day, Hour = c.Hour, Villager = c.Villager, Facts = c.Facts, Found = c.Found };
        public static NetCampaign From(ChapterSave.Ch3 c)
        {
            if (c == null) return new NetCampaign { Fresh = true };
            c.Pack = new List<string>(); c.Loot = new List<string>(); c.Drachmas = -1;
            return new NetCampaign { Resume = true, Id = c.Id, Day = c.Day, Hour = c.Hour, HasPos = c.HasPos, Pos = c.Pos, Ch3 = JsonUtility.ToJson(c) };
        }
    }

    /// <summary>
    /// The waiting room's choices (the leader, the host, makes them; everybody sees them):
    /// VERSUS (by rounds between two teams, everybody against everybody, or by kills between two teams),
    /// OLEADAS (together against endless waves), CAMPAÑA (a chapter together); the map, the upgrades, the target.
    /// </summary>
    [Serializable]
    public class RoomSettings
    {
        public const int Versus = 0, Waves = 1, Campaign = 2;
        public static readonly string[] ModeNames = { "VERSUS", "OLEADAS", "CAMPAÑA" };
        /// <summary>Versus kinds: rounds won by the team left standing; deathmatch alone; deathmatch by teams.</summary>
        public const int Rounds = 0, DeathmatchSolo = 1, DeathmatchTeams = 2;
        public static readonly string[] KindNames = { "RONDAS POR EQUIPOS", "TODOS CONTRA TODOS", "BAJAS POR EQUIPOS" };
        public const int MapArena = 0, MapPass = 1;
        public static readonly string[] MapNames = { "LA ARENA", "EL PASO DE LAS TERMOPILAS" };
        public static readonly string[] ChapterNames = { "CONTINUAR", "CAPITULO I: EL CAMINO A TEBAS", "CAPITULO II: TEBAS", "CAPITULO III: EL CITERON", "PROLOGO: LAS TERMOPILAS" };
        /// <summary>The campaign's choices: the leader's saved game, or a chapter from its beginning.</summary>
        public const int Continue = 0, ChapterOne = 1, ChapterTwo = 2, ChapterThree = 3, ChapterPrologue = 4;
        /// <summary>What CONTINUAR goes on with (the leader's last save, in words; "" when he has none).</summary>
        public string Saved = "";
        public string ChapterLabel => Chapter == Continue ? "CONTINUAR" + (string.IsNullOrEmpty(Saved) ? "" : ": " + Saved) : ChapterNames[Mathf.Clamp(Chapter, 0, ChapterNames.Length - 1)] + (Chapter == ChapterPrologue ? "" : " (DE CERO)");

        public int Mode = Versus;
        public int Kind = Rounds;
        public int Map = MapArena;
        /// <summary>Rounds to win (by rounds) or kills to win (deathmatch).</summary>
        public int Target = 3;
        public bool Upgrades = true;
        public int Chapter;
        public string[] TeamNames = { "ESPARTANOS", "PERSAS" };
        public int[] TeamColors = { 0, 2 };

        /// <summary>Players go into team A or B (and nobody may be left unplaced to start).</summary>
        public bool ByTeams => Mode == Versus && (Kind == Rounds || Kind == DeathmatchTeams);
        public string TargetLabel => Kind == Rounds ? "RONDAS PARA GANAR" : "BAJAS PARA GANAR";
        public static int TargetMax(int kind) => kind == Rounds ? 9 : 50;
    }

    [Serializable]
    class RosterMsg
    {
        public string Phase;
        public List<NetPlayer> Players = new List<NetPlayer>();
        public bool Teams, Upgrades;
        public int Mode;
        public int Seed;
        public int TownSeed;
        public int Stage;
        public RoomSettings Room;
        public NetCampaign Campaign;
        /// <summary>The start's countdown: seconds left (-1: not counting).</summary>
        public float Countdown = -1f;
        public int RoundsA, RoundsB, Round;
    }

    /// <summary>One TCP connection: length-prefixed UTF-8 messages, read on a background thread into a queue.</summary>
    class NetConn
    {
        public readonly TcpClient Tcp;
        readonly NetworkStream stream;
        readonly object sendLock = new object();
        public readonly ConcurrentQueue<string> Inbox = new ConcurrentQueue<string>();
        volatile bool closed;
        public bool Closed => closed;
        public int Id;
        public bool Welcomed;
        public float Since;
        public string Address;

        public NetConn(TcpClient tcp)
        {
            Tcp = tcp;
            tcp.NoDelay = true;
            tcp.SendTimeout = 3000;
            stream = tcp.GetStream();
            try { Address = (tcp.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString(); } catch { Address = "?"; }
            new Thread(ReadLoop) { IsBackground = true, Name = "NetRead" }.Start();
        }

        void ReadLoop()
        {
            var head = new byte[4];
            try
            {
                while (!closed)
                {
                    if (!ReadExact(head, 4)) break;
                    int len = BitConverter.ToInt32(head, 0);
                    if (len < 0 || len > (1 << 20)) break;
                    var buf = new byte[len];
                    if (!ReadExact(buf, len)) break;
                    Inbox.Enqueue(Encoding.UTF8.GetString(buf));
                }
            }
            catch { }
            closed = true;
        }

        bool ReadExact(byte[] b, int n)
        {
            int got = 0;
            while (got < n)
            {
                int r = stream.Read(b, got, n - got);
                if (r <= 0) return false;
                got += r;
            }
            return true;
        }

        public void Send(string msg)
        {
            if (closed) return;
            byte[] body = Encoding.UTF8.GetBytes(msg);
            var pkt = new byte[body.Length + 4];
            BitConverter.GetBytes(body.Length).CopyTo(pkt, 0);
            body.CopyTo(pkt, 4);
            try { lock (sendLock) stream.Write(pkt, 0, pkt.Length); }
            catch { closed = true; }
        }

        public void Close()
        {
            closed = true;
            try { Tcp.Close(); } catch { }
        }
    }

    /// <summary>
    /// Multiplayer session over LAN / direct IP (TCP 7787), up to 4 players. The host keeps the roster, accepts and
    /// kicks players, starts the game and relays every game message to the others; each client only talks to the host.
    /// Games on the same network announce themselves by UDP broadcast (7788), so they show up in the join list.
    /// Game messages ("G") carry the sender id: Send(type, payload) -> GameMessage(fromId, type, payload) everywhere else.
    /// Lives on its own DontDestroyOnLoad object.
    /// </summary>
    public class NetSession : MonoBehaviour
    {
        public const int DefaultPort = 7787, DiscoveryPort = 7788, MaxPlayers = 8;
        public const string Version = "SPARTA-MP2";
        public const string PhaseLobby = "lobby", PhaseLudus = "ludus", PhaseArena = "arena";
        public static readonly string[] ColorNames = { "ROJO", "VERDE", "AZUL", "GRIS", "NEGRO", "BLANCO", "AMARILLO", "VIOLETA" };
        public static readonly Color[] TeamColors =
        {
            new Color(0.78f, 0.12f, 0.1f), new Color(0.2f, 0.55f, 0.2f), new Color(0.2f, 0.32f, 0.72f), new Color(0.52f, 0.52f, 0.55f),
            new Color(0.09f, 0.08f, 0.08f), new Color(0.92f, 0.9f, 0.84f), new Color(0.9f, 0.76f, 0.16f), new Color(0.48f, 0.22f, 0.66f),
        };

        // ------------------------------------------------------------------ the waiting room
        /// <summary>The leader's choices for the next game (sent to everybody with the roster).</summary>
        public RoomSettings Room { get; private set; } = new RoomSettings();
        /// <summary>Seconds left before the game starts anyway (-1: the leader has not pressed LISTO).</summary>
        public float CountdownLeft => countdownEnd < 0f ? -1f : Mathf.Max(0f, countdownEnd - Time.unscaledTime);
        public bool CountingDown => countdownEnd >= 0f;
        public const float ReadyWait = 30f;
        float countdownEnd = -1f;

        /// <summary>The colour of a player's clothes in the game: his team's by teams, else his own.</summary>
        public int ClothColorOf(NetPlayer p)
        {
            if (p == null) return 0;
            if (Room.ByTeams && p.Team >= 0 && p.Team <= 1) return Room.TeamColors[p.Team];
            return p.Color;
        }

        /// <summary>Why the leader cannot start yet (null: he can).</summary>
        public string StartBlocker()
        {
            if (Room.Mode == RoomSettings.Versus && Players.Count < 2) return "HACEN FALTA AL MENOS 2 JUGADORES PARA UN VERSUS";
            if (Room.Mode == RoomSettings.Campaign && Room.Chapter != RoomSettings.ChapterPrologue && Players.Count > 4) return "LA CAMPAÑA ES PARA 4 JUGADORES COMO MUCHO";
            if (Room.Mode == RoomSettings.Campaign && Room.Chapter == RoomSettings.Continue && ChapterSave.Last == 0) return "EL LIDER NO TIENE PARTIDA GUARDADA: ELEGID EL CAPITULO I";
            if (Room.ByTeams)
            {
                if (Players.Exists(p => p.Team < 0)) return "HAY JUGADORES SIN EQUIPO: TODOS TIENEN QUE ESTAR EN A O EN B";
                if (!Players.Exists(p => p.Team == 0) || !Players.Exists(p => p.Team == 1)) return "LOS DOS EQUIPOS NECESITAN AL MENOS UN JUGADOR";
            }
            return null;
        }

        /// <summary>Leader: change the room's choices (any change calls off a countdown).</summary>
        public void SetRoom(Action<RoomSettings> change)
        {
            if (!IsHost || Phase != PhaseLobby) return;
            int modeWas = Room.Mode, chapterWas = Room.Chapter;
            change(Room);
            Room.Saved = ChapterSave.LastLabel;
            if (Room.Mode == RoomSettings.Campaign && modeWas != Room.Mode && Room.Chapter == chapterWas) Room.Chapter = ChapterSave.Last > 0 ? RoomSettings.Continue : RoomSettings.ChapterOne;
            Room.Target = Mathf.Clamp(Room.Target, 1, RoomSettings.TargetMax(Room.Kind));
            for (int t = 0; t < 2; t++)
            {
                Room.TeamColors[t] = (Room.TeamColors[t] % ColorNames.Length + ColorNames.Length) % ColorNames.Length;
                if (string.IsNullOrWhiteSpace(Room.TeamNames[t])) Room.TeamNames[t] = t == 0 ? "EQUIPO A" : "EQUIPO B";
            }
            if (Room.TeamColors[0] == Room.TeamColors[1]) Room.TeamColors[1] = (Room.TeamColors[1] + 1) % ColorNames.Length;
            CancelCountdown(false);
            BroadcastRoster();
        }

        /// <summary>Move a player to team A (0), B (1) or unplaced (-1): oneself, or anybody if leader.</summary>
        public void SetTeam(int id, int team)
        {
            team = Mathf.Clamp(team, -1, 1);
            if (IsHost)
            {
                var p = Get(id);
                if (p == null || Phase != PhaseLobby) return;
                p.Team = team;
                CancelCountdown(false);
                BroadcastRoster();
            }
            else if (id == LocalId) hostConn?.Send("TEAM\n" + team);
        }

        /// <summary>LISTO: the leader's starts the 30 seconds; the others' says they are ready.</summary>
        public void SetReady(bool ready)
        {
            if (!Active || LocalId <= 0 || Phase != PhaseLobby) return;
            if (IsHost)
            {
                if (!ready) { CancelCountdown(true); return; }
                string why = StartBlocker();
                if (why != null) { if (!WaitingRoom.Open) Say(why); return; } // the waiting room shows it in its own note
                var me = Local; if (me != null) me.Ready = true;
                countdownEnd = Time.unscaledTime + ReadyWait;
                Debug.Log("[ROOM] the leader is ready: " + ReadyWait + " s");
                BroadcastRoster();
                CheckLaunch();
            }
            else hostConn?.Send("RDY\n" + (ready ? 1 : 0));
        }

        void CancelCountdown(bool tell)
        {
            if (countdownEnd < 0f) return;
            countdownEnd = -1f;
            foreach (var p in Players) p.Ready = false;
            if (tell) Say("CUENTA ATRAS CANCELADA");
            Debug.Log("[ROOM] countdown called off");
            BroadcastRoster();
        }

        /// <summary>Leader: everybody ready, or the 30 seconds over: the game starts.</summary>
        void CheckLaunch()
        {
            if (!IsHost || countdownEnd < 0f || Phase != PhaseLobby) return;
            bool all = Players.TrueForAll(p => p.Ready);
            if (!all && Time.unscaledTime < countdownEnd) return;
            string why = StartBlocker();
            if (why != null) { Say(why); CancelCountdown(false); return; }
            countdownEnd = -1f;
            foreach (var p in Players) p.Ready = false;
            Debug.Log($"[ROOM] launch ({(all ? "all ready" : "time up")}): mode={RoomSettings.ModeNames[Room.Mode]} kind={Room.Kind} map={Room.Map} target={Room.Target} upgrades={Room.Upgrades} players={Players.Count}");
            ResetScore();
            Launched?.Invoke();
            var r = Room;
            if (r.Mode == RoomSettings.Versus) StartArena(r.Kind != RoomSettings.DeathmatchSolo, r.Upgrades, ModePvP);
            else if (r.Mode == RoomSettings.Waves) StartArena(false, r.Upgrades, ModeWaves);
            else if (r.Chapter == RoomSettings.ChapterPrologue) StartArena(false, true, ModePrologue);
            else if (r.Chapter == RoomSettings.ChapterOne) StartArena(false, true, ModeChapter1, 0, new NetCampaign { Fresh = true });
            else if (r.Chapter == RoomSettings.ChapterTwo) StartArena(false, true, ModeChapter2, 0, new NetCampaign { Fresh = true }); // from the wall, by the rope
            else if (r.Chapter == RoomSettings.ChapterThree) StartArena(false, true, ModeChapter3, 0, Gladiator.Arena.Chapter3.FreshCampaign());
            else if (ChapterSave.Last == 3) StartArena(false, true, ModeChapter3, 0, NetCampaign.From(ChapterSave.LoadChapter3()));
            else if (ChapterSave.Last == 2)
            {
                var c2 = ChapterSave.LoadChapter2();
                StartArena(false, true, ModeChapter2, Mathf.Max(0, Array.IndexOf(Gladiator.Arena.Thebes.Ways, c2.Way)), NetCampaign.From(c2));
            }
            else StartArena(false, true, ModeChapter1, 0, NetCampaign.From(ChapterSave.LoadChapter1()));
        }

        /// <summary>The game is starting (the waiting room closes).</summary>
        public event Action Launched;

        // ------------------------------------------------------------------ the versus' score (the host keeps it)
        /// <summary>Rounds won by team A and team B in this match.</summary>
        public readonly int[] RoundWins = new int[2];
        /// <summary>The round being fought (1..); 0 before the first.</summary>
        public int Round { get; private set; }

        /// <summary>This match's game, as the room set it: everybody against everybody, or by kills.</summary>
        public bool VersusRounds => ArenaMode == ModePvP && Room.Mode == RoomSettings.Versus && Room.Kind == RoomSettings.Rounds;
        public bool VersusKills => ArenaMode == ModePvP && Room.Mode == RoomSettings.Versus && Room.Kind != RoomSettings.Rounds;

        void ResetScore()
        {
            RoundWins[0] = RoundWins[1] = 0;
            Round = 1;
            foreach (var p in Players) p.Kills = 0;
        }

        /// <summary>Host: a kill for this player (and his team).</summary>
        public void AddKill(int killerId)
        {
            if (!IsHost) return;
            var p = Get(killerId);
            if (p == null) return;
            p.Kills++;
            BroadcastRoster();
        }

        /// <summary>Kills of a team (0 A, 1 B), or of one player when nobody is in teams.</summary>
        public int TeamKills(int team) { int k = 0; foreach (var p in Players) if (p.Team == team) k += p.Kills; return k; }

        /// <summary>Host: the round goes to this team (0 A, 1 B, -1 nobody: everybody fell at once).</summary>
        public void WinRound(int team)
        {
            if (!IsHost) return;
            if (team == 0 || team == 1) RoundWins[team]++;
            BroadcastRoster();
        }

        /// <summary>Host: the same match again for the next round (everybody back on their feet at their places).</summary>
        public void NextRound()
        {
            if (!IsHost || Phase != PhaseArena) return;
            Round++;
            Debug.Log($"[ROOM] round {Round}: {RoundWins[0]} - {RoundWins[1]}");
            StartArena(ArenaTeams, ArenaUpgrades, ArenaMode, ArenaStage);
        }

        /// <summary>Online arena settings (MP2): by teams of colour or everyone for himself; own upgrades or all equal.</summary>
        public bool ArenaTeams { get; private set; }
        public bool ArenaUpgrades { get; private set; }
        /// <summary>
        /// Online arena kind: 0 players against each other; co-op against the host's AI rivals: 1 duel (one rival per
        /// player), 2 waves, 3 the champion, 4 double (two rivals per player).
        /// </summary>
        public int ArenaMode { get; private set; }
        public const int ModePvP = 0, ModeDuel = 1, ModeWaves = 2, ModeChampion = 3, ModeDouble = 4, ModePrologue = 5, ModeRoad = 6, ModeChapter1 = 7, ModeChapter2 = 8, ModeChapter3 = 9;
        public static readonly string[] ModeNames = { "JUGADORES", "DUELO CONTRA BOTS", "OLEADAS", "CONTRA EL CAMPEON", "DOBLE DE RIVALES", "CAMPAÑA: TERMOPILAS", "CAMPAÑA: CAMINO A ESPARTA", "CAPITULO I: EL CAMINO A TEBAS", "CAPITULO II: TEBAS", "CAPITULO III: EL CITERON" };
        public bool ArenaCoop => ArenaMode != ModePvP;
        public int ArenaSeed { get; private set; }
        /// <summary>The campaign road: the city the journey starts from (0 = the pass).</summary>
        public int ArenaStage { get; private set; }
        /// <summary>The campaign under way, as its leader started it.</summary>
        public NetCampaign Campaign { get; private set; } = new NetCampaign();
        /// <summary>The host's town (everybody in the game walks the same streets with the same people).</summary>
        public int TownSeed { get; private set; }

        public static NetSession Instance { get; private set; }

        public NetRole Role { get; private set; }
        public bool Active => Role != NetRole.None;
        public bool IsHost => Role == NetRole.Host;
        /// <summary>Client still waiting for the host's welcome.</summary>
        public bool Connecting { get; private set; }
        public string ConnectTarget { get; private set; }
        public int LocalId { get; private set; }
        public string Phase { get; private set; } = PhaseLobby;
        /// <summary>Connected and the host has started (everybody is in the shared ludus).</summary>
        public bool InGame => Active && LocalId > 0 && Phase != PhaseLobby;
        /// <summary>In one place with the others: a game on, or walking about the room's yard before it (LobbyYard).</summary>
        public bool Together => InGame || (Active && LocalId > 0 && LobbyYard.Here);
        public readonly List<NetPlayer> Players = new List<NetPlayer>();
        public int Port { get; private set; } = DefaultPort;

        public event Action RosterChanged;
        /// <summary>fromId, type, payload.</summary>
        public event Action<int, string, string> GameMessage;
        /// <summary>Something to tell the player (kicked, host left, could not connect...).</summary>
        public event Action<string> Notice;

        TcpListener listener;
        readonly ConcurrentQueue<TcpClient> accepted = new ConcurrentQueue<TcpClient>();
        readonly List<NetConn> conns = new List<NetConn>();
        NetConn hostConn;
        int nextId = 2;
        volatile bool stopping;
        float broadcastTimer;
        UdpClient broadcaster;
        float netRefresh;
        List<IPEndPoint> netBroadcasts = new List<IPEndPoint>();

        static List<IPEndPoint> DirectedBroadcasts()
        {
            var list = new List<IPEndPoint>();
            foreach (var n in Interfaces())
            {
                byte[] ip = n.Ip.GetAddressBytes(), m = n.Mask.GetAddressBytes(), bc = new byte[4];
                for (int i = 0; i < 4; i++) bc[i] = (byte)(ip[i] | ~m[i]);
                var ep = new IPEndPoint(new IPAddress(bc), DiscoveryPort);
                if (!list.Exists(e => e.Address.Equals(ep.Address))) list.Add(ep);
            }
            return list;
        }

        // Client connect runs on a thread so the menu never freezes.
        TcpClient connecting;
        volatile int connectResult; // 0 waiting, 1 ok, -1 failed

        public static NetSession Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("NetSession");
            DontDestroyOnLoad(go);
            return go.AddComponent<NetSession>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildToast();
        }

        void OnDestroy()
        {
            if (Instance == this) { Leave(true); Instance = null; }
            StopBrowsing();
        }

        void OnApplicationQuit() { Leave(true); StopBrowsing(); }

        public NetPlayer Get(int id) => Players.Find(p => p.Id == id);
        public NetPlayer Local => Get(LocalId);
        /// <summary>Order in the roster (0 = host): spawn slot and colour order.</summary>
        public int SlotOf(int id) { int i = Players.FindIndex(p => p.Id == id); return i < 0 ? 0 : i; }

        static NetGladiator LocalGladiator()
        {
            var gm = GameManager.Ensure();
            return NetGladiator.FromProfile(gm.Profile);
        }

        // ------------------------------------------------------------------ host
        /// <summary>"-netport N": rooms on another port (several tests at once).</summary>
        static int PortOr(int port) { if (port != DefaultPort) return port; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-netport"); return i > 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int p) ? p : port; }
        public bool Host(int port = DefaultPort)
        {
            port = PortOr(port);
            if (Active) Leave();
            try
            {
                listener = new TcpListener(IPAddress.Any, port);
                listener.Start();
            }
            catch (Exception e)
            {
                listener = null;
                Say("NO SE PUDO CREAR LA PARTIDA: el puerto " + port + " esta ocupado");
                Debug.LogWarning("[NET] host failed: " + e.Message);
                return false;
            }
            stopping = false;
            Port = port;
            Role = NetRole.Host;
            LocalId = 1;
            nextId = 2;
            Phase = PhaseLobby;
            Players.Clear();
            Players.Add(new NetPlayer { Id = 1, Host = true, Address = "", G = LocalGladiator(), Color = 0 });
            countdownEnd = -1f;
            TownSeed = Gladiator.Town.TownBootstrap.LocalSeed();
            var l = listener;
            new Thread(() =>
            {
                while (!stopping)
                {
                    try { accepted.Enqueue(l.AcceptTcpClient()); }
                    catch { if (stopping) break; Thread.Sleep(50); }
                }
            }) { IsBackground = true, Name = "NetAccept" }.Start();
            try { broadcaster = new UdpClient { EnableBroadcast = true }; } catch { broadcaster = null; }
            Debug.Log("[NET] hosting on port " + port + "  ips=" + string.Join(",", LocalAddresses()));
            RosterChanged?.Invoke();
            LoadPhase(); // into the room's yard
            return true;
        }

        public void StartGame()
        {
            if (!IsHost) return;
            Phase = PhaseLudus;
            BroadcastRoster();
            Broadcast("START\n" + Phase);
            Debug.Log("[NET] start " + Phase + " players=" + Players.Count);
            LoadPhase();
        }

        /// <summary>Host: a chapter is over (or given up): everybody back to the room's yard, where the
        /// host picks the next one. Replaces the coliseum's shared ludus.</summary>
        public void BackToLobby()
        {
            if (!IsHost) return;
            Phase = PhaseLobby;
            countdownEnd = -1f;
            foreach (var p in Players) p.Ready = false;
            BroadcastRoster();
            Broadcast("START\n" + Phase);
            Debug.Log("[NET] back to the room, players=" + Players.Count);
            LoadPhase();
        }

        /// <summary>Host: everybody to the arena (MP2). Teams = by colour; upgrades = each with their own stats and gear.</summary>
        public void StartArena(bool teams, bool upgrades, int mode = ModePvP, int stage = 0, NetCampaign campaign = null)
        {
            if (!IsHost) return;
            // chapter I from elsewhere (the prologue's end): on from the leader's save, if he has one
            if (campaign == null && mode == ModeChapter1 && (!ScreenCard.ScriptedTest || ChapterSave.TestKeeps)) campaign = NetCampaign.From(ChapterSave.LoadChapter1());
            Campaign = campaign ?? new NetCampaign();
            if ((mode == ModeChapter2 || mode == ModeChapter3) && string.IsNullOrEmpty(Campaign.Id)) Campaign.Id = Guid.NewGuid().ToString("N");
            ArenaStage = stage;
            ArenaMode = Mathf.Clamp(mode, 0, ModeNames.Length - 1);
            ArenaTeams = teams && ArenaMode == ModePvP;
            ArenaUpgrades = upgrades;
            ArenaSeed = UnityEngine.Random.Range(1, 1000000);
            Phase = PhaseArena;
            BroadcastRoster();
            Broadcast("START\n" + Phase);
            Debug.Log($"[NET] start arena mode={ArenaMode} teams={ArenaTeams} upgrades={upgrades} players={Players.Count}");
            LoadPhase();
        }

        /// <summary>Choose your colour (the team in the arena by teams).</summary>
        public void SetColor(int color)
        {
            if (!Active || LocalId <= 0) return;
            color = Mathf.Clamp(color, 0, ColorNames.Length - 1);
            if (IsHost) { var me = Local; if (me != null) me.Color = color; BroadcastRoster(); }
            else hostConn?.Send("COL\n" + color);
        }

        int FreeColor()
        {
            for (int c = 0; c < ColorNames.Length; c++) if (!Players.Exists(p => p.Color == c)) return c;
            return Players.Count % ColorNames.Length;
        }

        /// <summary>Different colours in the room (an arena by teams needs at least two).</summary>
        public int ColorsInUse { get { var set = new HashSet<int>(); foreach (var p in Players) set.Add(p.Color); return set.Count; } }

        public void Kick(int id)
        {
            if (!IsHost || id == LocalId) return;
            var c = conns.Find(x => x.Id == id);
            var p = Get(id);
            if (c != null) { c.Send("KICK\nEl anfitrion te expulso de la sala"); c.Close(); conns.Remove(c); }
            if (p != null)
            {
                Players.Remove(p);
                Say(p.G.Name.ToUpperInvariant() + " FUE EXPULSADO");
                Debug.Log("[NET] kicked " + id + " " + p.G.Name);
            }
            BroadcastRoster();
        }

        void HostUpdate()
        {
            while (accepted.TryDequeue(out var tcp))
            {
                try { conns.Add(new NetConn(tcp) { Since = Time.unscaledTime }); }
                catch { try { tcp.Close(); } catch { } }
            }

            for (int i = conns.Count - 1; i >= 0; i--)
            {
                var c = conns[i];
                while (c.Inbox.TryDequeue(out string msg)) HostHandle(c, msg);
                bool stale = !c.Welcomed && Time.unscaledTime - c.Since > 8f;
                if (c.Closed || stale)
                {
                    c.Close();
                    conns.RemoveAt(i);
                    var p = Get(c.Id);
                    if (c.Welcomed && p != null)
                    {
                        Players.Remove(p);
                        Say(p.G.Name.ToUpperInvariant() + " SALIO DE LA PARTIDA");
                        Debug.Log("[NET] player left " + c.Id);
                        BroadcastRoster();
                    }
                }
            }

            broadcastTimer -= Time.unscaledDeltaTime;
            if (broadcastTimer <= 0f && broadcaster != null)
            {
                broadcastTimer = 1f;
                try
                {
                    string name = Players.Count > 0 ? Players[0].G.Name : "Partida";
                    byte[] b = Encoding.UTF8.GetBytes("COLISEO|" + Version + "|" + name.Replace("|", " ") + "|" + Port + "|" + Players.Count + "|" + Phase);
                    broadcaster.Send(b, b.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
                    // Also to every network's own broadcast address, so the game shows up over Radmin VPN / ZeroTier too.
                    if (Time.unscaledTime >= netRefresh) { netRefresh = Time.unscaledTime + 10f; netBroadcasts = DirectedBroadcasts(); }
                    foreach (var ep in netBroadcasts) { try { broadcaster.Send(b, b.Length, ep); } catch { } }
                }
                catch { }
            }
        }

        void HostHandle(NetConn c, string msg)
        {
            Split(msg, out string type, out string body);
            if (!c.Welcomed)
            {
                if (type != "HELLO") return;
                Split(body, out string version, out string json);
                if (version != Version) { Reject(c, "version distinta del juego (" + version + ")"); return; }
                if (Players.Count >= MaxPlayers) { Reject(c, "la sala esta llena (" + MaxPlayers + " jugadores)"); return; }
                NetGladiator g = null;
                try { g = JsonUtility.FromJson<NetGladiator>(json); } catch { }
                if (g == null) { Reject(c, "datos del gladiador invalidos"); return; }
                c.Id = nextId++;
                c.Welcomed = true;
                Players.Add(new NetPlayer { Id = c.Id, Address = c.Address, G = g, Color = FreeColor() });
                c.Send("WELCOME\n" + c.Id);
                BroadcastRoster();
                if (Phase != PhaseLobby) c.Send("START\n" + Phase);
                Say(g.Name.ToUpperInvariant() + " SE UNIO A LA PARTIDA");
                Debug.Log("[NET] player joined " + c.Id + " " + g.Name + " from " + c.Address);
                return;
            }
            switch (type)
            {
                case "PROFILE":
                    NetGladiator g = null;
                    try { g = JsonUtility.FromJson<NetGladiator>(body); } catch { }
                    var p = Get(c.Id);
                    if (g != null && p != null) { p.G = g; BroadcastRoster(); }
                    break;
                case "G":
                    Split(body, out string gt, out string gp);
                    GameMessage?.Invoke(c.Id, gt, gp);
                    string relay = "G\n" + c.Id + "\n" + gt + "\n" + gp;
                    foreach (var o in conns) if (o != c && o.Welcomed) o.Send(relay);
                    break;
                case "BYE":
                    c.Close();
                    break;
                case "TEAM":
                    if (int.TryParse(body, out int team)) SetTeam(c.Id, team);
                    break;
                case "RDY":
                    var pr = Get(c.Id);
                    if (pr != null && Phase == PhaseLobby) { pr.Ready = body == "1"; Debug.Log("[ROOM] " + pr.G.Name + (pr.Ready ? " ready" : " not ready")); BroadcastRoster(); CheckLaunch(); }
                    break;
                case "COL":
                    var pc = Get(c.Id);
                    if (pc != null && int.TryParse(body, out int col)) { pc.Color = Mathf.Clamp(col, 0, ColorNames.Length - 1); BroadcastRoster(); }
                    break;
            }
        }

        void Reject(NetConn c, string reason)
        {
            c.Send("REJECT\n" + reason);
            c.Close();
            Debug.Log("[NET] rejected " + c.Address + ": " + reason);
        }

        void Broadcast(string msg)
        {
            foreach (var c in conns) if (c.Welcomed) c.Send(msg);
        }

        void BroadcastRoster()
        {
            var r = new RosterMsg { Phase = Phase, Players = Players, Teams = ArenaTeams, Upgrades = ArenaUpgrades, Mode = ArenaMode, Seed = ArenaSeed, TownSeed = TownSeed, Stage = ArenaStage, Room = Room, Campaign = Campaign, Countdown = CountdownLeft, RoundsA = RoundWins[0], RoundsB = RoundWins[1], Round = Round };
            Broadcast("ROSTER\n" + JsonUtility.ToJson(r));
            RosterChanged?.Invoke();
        }

        // ------------------------------------------------------------------ client
        public void Join(string address, int port = DefaultPort)
        {
            port = PortOr(port);
            if (Active) Leave();
            address = (address ?? "").Trim();
            int colon = address.LastIndexOf(':');
            if (colon > 0 && int.TryParse(address.Substring(colon + 1), out int p2)) { port = p2; address = address.Substring(0, colon); }
            Role = NetRole.Client;
            Connecting = true;
            cameIn = false;
            ConnectTarget = address;
            LocalId = 0;
            Phase = PhaseLobby;
            Players.Clear();
            connectResult = 0;
            var tcp = new TcpClient();
            connecting = tcp;
            string a = address; int pt = port;
            new Thread(() =>
            {
                try
                {
                    var ar = tcp.BeginConnect(a, pt, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(6000)) connectResult = -1; // nobody answered
                    else { tcp.EndConnect(ar); connectResult = tcp.Connected ? 1 : -1; }
                }
                catch (SocketException se)
                {
                    connectResult = se.SocketErrorCode == SocketError.ConnectionRefused ? -2
                        : se.SocketErrorCode == SocketError.HostNotFound || se.SocketErrorCode == SocketError.NoData ? -3 : -1;
                }
                catch { connectResult = -3; }
            }) { IsBackground = true, Name = "NetConnect" }.Start();
            Debug.Log("[NET] connecting to " + address + ":" + port);
            RosterChanged?.Invoke();
        }

        bool cameIn;

        void ClientUpdate()
        {
            if (connecting != null)
            {
                if (connectResult == 0) return;
                var tcp = connecting;
                connecting = null;
                if (connectResult < 0)
                {
                    try { tcp.Close(); } catch { }
                    ExplainFailure(connectResult);
                    return;
                }
                hostConn = new NetConn(tcp);
                hostConn.Send("HELLO\n" + Version + "\n" + JsonUtility.ToJson(LocalGladiator()));
            }
            if (hostConn == null) return;
            while (hostConn != null && hostConn.Inbox.TryDequeue(out string msg)) ClientHandle(msg);
            if (hostConn != null && hostConn.Closed)
                Fail(LocalId > 0 ? "SE PERDIO LA CONEXION CON EL ANFITRION" : "EL ANFITRION NO RESPONDE");
        }

        void ClientHandle(string msg)
        {
            Split(msg, out string type, out string body);
            switch (type)
            {
                case "WELCOME":
                    int.TryParse(body, out int id);
                    LocalId = id;
                    Connecting = false;
                    Debug.Log("[NET] welcome id=" + id);
                    RosterChanged?.Invoke();
                    break;
                case "REJECT":
                    Fail("NO PUDISTE UNIRTE: " + body);
                    break;
                case "KICK":
                    Fail(string.IsNullOrEmpty(body) ? "TE EXPULSARON DE LA SALA" : body.ToUpperInvariant());
                    break;
                case "CLOSE":
                    Fail("EL ANFITRION CERRO LA PARTIDA");
                    break;
                case "ROSTER":
                    RosterMsg r = null;
                    try { r = JsonUtility.FromJson<RosterMsg>(body); } catch { }
                    if (r == null) break;
                    Players.Clear();
                    if (r.Players != null) Players.AddRange(r.Players);
                    Phase = string.IsNullOrEmpty(r.Phase) ? PhaseLobby : r.Phase;
                    ArenaTeams = r.Teams; ArenaUpgrades = r.Upgrades; ArenaMode = r.Mode; ArenaSeed = r.Seed; TownSeed = r.TownSeed; ArenaStage = r.Stage;
                    if (r.Room != null) Room = r.Room;
                    Campaign = r.Campaign ?? new NetCampaign();
                    RoundWins[0] = r.RoundsA; RoundWins[1] = r.RoundsB; Round = r.Round;
                    countdownEnd = r.Countdown < 0f ? -1f : Time.unscaledTime + r.Countdown;
                    RosterChanged?.Invoke();
                    // the first word of the room: into its yard (a game already on sends its own START)
                    if (!cameIn) { cameIn = true; if (Phase == PhaseLobby) LoadPhase(); }
                    break;
                case "START":
                    Phase = body;
                    Debug.Log("[NET] start " + body);
                    LoadPhase();
                    break;
                case "G":
                    Split(body, out string from, out string rest);
                    Split(rest, out string gt, out string gp);
                    int.TryParse(from, out int fid);
                    GameMessage?.Invoke(fid, gt, gp);
                    break;
            }
        }

        /// <summary>Longer explanation of the last failed connection (the MULTIJUGADOR page shows it).</summary>
        public string LastHelp { get; private set; }
        public float LastHelpTime { get; private set; } = -999f;

        void Help(string text) { LastHelp = text; LastHelpTime = Time.unscaledTime; }

        /// <summary>Tells the player why joining failed and what to do about it.</summary>
        void ExplainFailure(int code)
        {
            string ip = ConnectTarget;
            var mine = LocalAddresses();
            if (mine.Contains(ip))
            {
                Help("Esa IP es la de TU ordenador. Escribe la que le sale al ANFITRION en su SALA (ESC > MULTIJUGADOR).");
                Fail("ESA IP ES LA TUYA: ESCRIBE LA DEL ANFITRION");
                return;
            }
            if (code == -3)
            {
                Help("La direccion no es valida. Escribe solo numeros y puntos, por ejemplo 26.14.120.7");
                Fail("DIRECCION NO VALIDA: " + ip);
                return;
            }
            if (code == -2)
            {
                Help("Ese ordenador responde, pero no tiene una partida abierta: el anfitrion debe pulsar CREAR PARTIDA y quedarse en la sala.");
                Fail("EN " + ip + " NO HAY NINGUNA PARTIDA ABIERTA");
                return;
            }
            if (IsLanAddress(ip) && !SameSubnetAsMe(ip))
                Help(ip + " es una IP de RED LOCAL: solo sirve si estais en la misma Wi-Fi. Por internet: instalad los dos Radmin VPN, " +
                     "entrad en la misma red y usad la IP de Radmin del anfitrion (empieza por 26.). Y el anfitrion debe permitir el juego en el cortafuegos.");
            else
                Help("Nadie responde en " + ip + ". Revisad: 1) que esteis en la misma red (Wi-Fi o Radmin VPN), 2) que el anfitrion haya permitido " +
                     "el juego en el cortafuegos de Windows (redes PRIVADAS y PUBLICAS: Radmin cuenta como publica; o ejecutad permitir_cortafuegos.bat), " +
                     "3) que la IP sea la que le sale al anfitrion en su SALA.");
            Fail("NO RESPONDE " + ip + " (MIRA LA AYUDA EN MULTIJUGADOR)");
        }

        static bool IsLanAddress(string ip)
        {
            if (!IPAddress.TryParse(ip, out var a) || a.AddressFamily != AddressFamily.InterNetwork) return false;
            byte[] b = a.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }

        static bool SameSubnetAsMe(string ip)
        {
            if (!IPAddress.TryParse(ip, out var target)) return false;
            byte[] t = target.GetAddressBytes();
            foreach (var n in Interfaces())
            {
                byte[] m = n.Mask.GetAddressBytes(), me = n.Ip.GetAddressBytes();
                bool same = true;
                for (int i = 0; i < 4; i++) if ((t[i] & m[i]) != (me[i] & m[i])) { same = false; break; }
                if (same) return true;
            }
            return false;
        }

        /// <summary>Public internet IP, asked on demand from the room (null until known; "?" if it failed).</summary>
        public string PublicIp { get; private set; }
        public bool FetchingPublicIp { get; private set; }

        public void FetchPublicIp()
        {
            if (FetchingPublicIp) return;
            StartCoroutine(FetchPublicIpRoutine());
        }

        System.Collections.IEnumerator FetchPublicIpRoutine()
        {
            FetchingPublicIp = true;
            using (var req = UnityEngine.Networking.UnityWebRequest.Get("https://api.ipify.org"))
            {
                req.timeout = 6;
                yield return req.SendWebRequest();
                string t = req.result == UnityEngine.Networking.UnityWebRequest.Result.Success ? req.downloadHandler.text.Trim() : "";
                PublicIp = IPAddress.TryParse(t, out _) ? t : "?";
            }
            FetchingPublicIp = false;
            RosterChanged?.Invoke();
        }

        void Fail(string reason)
        {
            Debug.Log("[NET] session ended: " + reason);
            Leave(true);
            Say(reason);
        }

        // ------------------------------------------------------------------ common
        /// <summary>Sends a game message to everybody else (through the host).</summary>
        public void Send(string type, string payload)
        {
            if (!Active || LocalId <= 0) return;
            if (IsHost) Broadcast("G\n" + LocalId + "\n" + type + "\n" + payload);
            else hostConn?.Send("G\n" + type + "\n" + payload);
        }

        /// <summary>The local gladiator changed (mercator): tell the others.</summary>
        public void UpdateProfile()
        {
            if (!Active || LocalId <= 0) return;
            var g = LocalGladiator();
            if (IsHost)
            {
                var me = Local;
                if (me != null) me.G = g;
                BroadcastRoster();
            }
            else hostConn?.Send("PROFILE\n" + JsonUtility.ToJson(g));
        }

        /// <summary>Leaves the game (a client) or closes it for everybody (the host). Single player carries on.</summary>
        public void Leave(bool silent = false)
        {
            if (!Active) return;
            if (IsHost)
            {
                Broadcast("CLOSE\n");
                stopping = true;
                try { listener?.Stop(); } catch { }
                listener = null;
                foreach (var c in conns) c.Close();
                conns.Clear();
                try { broadcaster?.Close(); } catch { }
                broadcaster = null;
            }
            else
            {
                hostConn?.Send("BYE\n");
                hostConn?.Close();
                hostConn = null;
                if (connecting != null) { try { connecting.Close(); } catch { } connecting = null; }
            }
            Role = NetRole.None;
            Connecting = false;
            TownSeed = 0;
            LobbyYard.ForgetRecords();
            LocalId = 0;
            Phase = PhaseLobby;
            Players.Clear();
            if (!silent) Say("SALISTE DE LA PARTIDA MULTIJUGADOR");
            RosterChanged?.Invoke();
        }

        /// <summary>Into the room's yard (a room open, not started).</summary>
        public void EnterYard() { if (LobbyYard.Wanted) LoadPhase(); }

        void LoadPhase()
        {
            if (PauseMenu.Instance != null && PauseMenu.Instance.IsOpen) PauseMenu.Instance.Close();
            if (ChoiceMenu.Instance != null) ChoiceMenu.Instance.Close();
            Time.timeScale = 1f;
            if (Phase == PhaseLobby)
            {
                // the room's yard: whatever chapter was on is over
                Gladiator.Arena.Chapter1.Active = false; Gladiator.Arena.Thebes.Active = false; Gladiator.Arena.Chapter3.Active = false; Gladiator.Arena.Prologue.Active = false; Gladiator.Arena.Journey.Active = false;
                Gladiator.Arena.SplitScreen.Stop();
                LobbyYard.Loading = true;
                SceneManager.LoadScene("Training");
            }
            else if (Phase == PhaseLudus) SceneManager.LoadScene("Town"); // the ludus is inside the town (the coliseum's; unused)
            else if (Phase == PhaseArena) SceneManager.LoadScene("Arena");
        }

        void Update()
        {
            if (Role == NetRole.Host) { HostUpdate(); CheckLaunch(); }
            else if (Role == NetRole.Client) ClientUpdate();
            UpdateToast();
        }

        static void Split(string s, out string head, out string rest)
        {
            int i = s.IndexOf('\n');
            if (i < 0) { head = s; rest = ""; return; }
            head = s.Substring(0, i);
            rest = s.Substring(i + 1);
        }

        public static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        public static float PF(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;

        public struct NetIf { public IPAddress Ip, Mask; public string Kind; }

        /// <summary>Usable IPv4 networks of this PC, labelled: RADMIN VPN, ZEROTIER, HAMACHI, TAILSCALE, MISMA WI-FI / RED.
        /// Virtual adapters of other programs (Hyper-V, WSL, VirtualBox, VMware) are left out: nobody can join through them.</summary>
        public static List<NetIf> Interfaces()
        {
            var list = new List<NetIf>();
            try
            {
                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                    string desc = ((ni.Description ?? "") + " " + (ni.Name ?? "")).ToLowerInvariant();
                    if (desc.Contains("hyper-v") || desc.Contains("vethernet") || desc.Contains("wsl") || desc.Contains("virtualbox") ||
                        desc.Contains("vmware") || desc.Contains("vboxnet")) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ua.Address)) continue;
                        string s = ua.Address.ToString();
                        if (s.StartsWith("169.254.")) continue;
                        byte[] b = ua.Address.GetAddressBytes();
                        string kind;
                        if (desc.Contains("radmin") || b[0] == 26) kind = "RADMIN VPN";
                        else if (desc.Contains("zerotier")) kind = "ZEROTIER";
                        else if (desc.Contains("hamachi") || b[0] == 25) kind = "HAMACHI";
                        else if (desc.Contains("tailscale") || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)) kind = "TAILSCALE";
                        else if (IsLanAddress(s)) kind = "MISMA WI-FI / RED";
                        else kind = "OTRA RED";
                        IPAddress mask = ua.IPv4Mask;
                        if (mask == null || mask.Equals(IPAddress.Any)) mask = IPAddress.Parse("255.255.255.0");
                        list.Add(new NetIf { Ip = ua.Address, Mask = mask, Kind = kind });
                    }
                }
            }
            catch { }
            return list;
        }

        /// <summary>"MISMA WI-FI / RED: 192.168.1.45" lines for the room, VPNs first.</summary>
        public static List<string> AddressLines()
        {
            var lines = new List<string>();
            var ifs = Interfaces();
            ifs.Sort((a, b) => (a.Kind.StartsWith("MISMA") ? 1 : 0).CompareTo(b.Kind.StartsWith("MISMA") ? 1 : 0));
            foreach (var n in ifs) lines.Add(n.Kind + ": " + n.Ip);
            return lines;
        }

        /// <summary>This machine's IPv4 addresses on the local network (what the others type to join).</summary>
        public static List<string> LocalAddresses()
        {
            var list = new List<string>();
            foreach (var n in Interfaces()) if (!list.Contains(n.Ip.ToString())) list.Add(n.Ip.ToString());
            if (list.Count > 0) return list;
            try
            {
                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                        if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                        {
                            string s = ua.Address.ToString();
                            if (!s.StartsWith("169.254.") && !list.Contains(s)) list.Add(s);
                        }
                }
            }
            catch { }
            if (list.Count == 0)
            {
                try
                {
                    foreach (var a in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                        if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) list.Add(a.ToString());
                }
                catch { }
            }
            return list;
        }

        // ------------------------------------------------------------------ LAN discovery (join list)
        public class FoundGame
        {
            public string Address, HostName, Phase;
            public int Port, Count;
            public float Seen;
        }

        readonly Dictionary<string, FoundGame> found = new Dictionary<string, FoundGame>();
        readonly ConcurrentQueue<KeyValuePair<string, string>> discovered = new ConcurrentQueue<KeyValuePair<string, string>>();
        UdpClient browser;
        volatile bool browsing;

        public bool Browsing => browsing;

        public void StartBrowsing()
        {
            if (browsing) return;
            try
            {
                var u = new UdpClient();
                u.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                u.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                u.Client.ReceiveTimeout = 500;
                browser = u;
            }
            catch (Exception e) { Debug.LogWarning("[NET] discovery unavailable: " + e.Message); return; }
            browsing = true;
            var b = browser;
            new Thread(() =>
            {
                while (browsing)
                {
                    try
                    {
                        var ep = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = b.Receive(ref ep);
                        discovered.Enqueue(new KeyValuePair<string, string>(ep.Address.ToString(), Encoding.UTF8.GetString(data)));
                    }
                    catch { }
                }
            }) { IsBackground = true, Name = "NetDiscovery" }.Start();
        }

        public void StopBrowsing()
        {
            browsing = false;
            try { browser?.Close(); } catch { }
            browser = null;
        }

        /// <summary>Games announced on the network in the last 3 seconds (not our own).</summary>
        public List<FoundGame> FoundGames()
        {
            while (discovered.TryDequeue(out var kv))
            {
                string[] f = kv.Value.Split('|');
                if (f.Length < 6 || f[0] != "COLISEO" || f[1] != Version) continue;
                int.TryParse(f[3], out int port);
                int.TryParse(f[4], out int count);
                string key = kv.Key + ":" + port;
                found[key] = new FoundGame { Address = kv.Key, HostName = f[2], Port = port, Count = count, Phase = f[5], Seen = Time.unscaledTime };
            }
            var list = new List<FoundGame>();
            var mine = IsHost ? LocalAddresses() : null;
            foreach (var g in found.Values)
            {
                if (Time.unscaledTime - g.Seen > 3f) continue;
                if (mine != null && mine.Contains(g.Address) && g.Port == Port) continue;
                list.Add(g);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.Address, b.Address));
            return list;
        }

        // ------------------------------------------------------------------ toast (notices on any scene)
        Text toastText;
        GameObject toastRoot;
        float toastTimer;
        public string LastNotice { get; private set; }

        void Say(string s)
        {
            LastNotice = s;
            Notice?.Invoke(s);
            if (toastText == null) return;
            toastText.text = s;
            toastTimer = 4f;
            toastRoot.SetActive(true);
        }

        void BuildToast()
        {
            var canvasGo = new GameObject("NetToast", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 896);
            scaler.matchWidthOrHeight = 1f;
            var bg = PS2UI.Anchored(PS2UI.Rect(canvasGo.transform, "Bg", new Color(0.06f, 0.04f, 0.03f, 0.85f)), new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(900, 40));
            toastText = PS2UI.Text(bg, "", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 30), PS2UI.Gold);
            toastRoot = canvasGo;
            toastRoot.SetActive(false);
        }

        void UpdateToast()
        {
            if (toastTimer <= 0f) return;
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f) toastRoot.SetActive(false);
        }
    }
}
