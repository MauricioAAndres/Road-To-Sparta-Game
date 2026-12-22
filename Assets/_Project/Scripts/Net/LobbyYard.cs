using System.Collections.Generic;
using Gladiator.Arena;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.Training;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Net
{
    /// <summary>
    /// The online room as a place: while a room has not started, everybody in it walks about a small training yard
    /// (the old ludus' scene, "Training") with his own character. The table by the gate opens the room's choices
    /// (<see cref="WaitingRoom"/>); at the gate one says he is ready (the leader's starts the countdown). Meanwhile:
    /// benches round a fire, a trough to drink from, wooden shields, the three training stations and the arm-wrestling
    /// barrel (<see cref="YardWrestle"/>; no stat is won here, the room keeps the records: "MG" what one does at a
    /// station, "MR" his bests) and duels between two players with wooden swords (<see cref="NetDuel"/>: nobody dies).
    /// The copies of the others are the game's own (<see cref="NetAvatars"/>); here only the blows of a duel travel
    /// besides ("LHT" target|damage|type|dir, "LHP" health). The room closed, or we were sent away: the title.
    /// </summary>
    public class LobbyYard : MonoBehaviour
    {
        public static LobbyYard Instance { get; private set; }
        /// <summary>We are walking about the room's yard.</summary>
        public static bool Here => Instance != null;
        /// <summary>The yard's scene is on its way (the title must not come up meanwhile).</summary>
        public static bool Loading;
        /// <summary>The "Training" scene is to be the room's yard (a room open, not started).</summary>
        public static bool Wanted
        {
            get { var n = NetSession.Instance; return n != null && n.Active && n.LocalId > 0 && n.Phase == NetSession.PhaseLobby; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Loading = false; }

        enum Kind { None, Bench, Fire, Trough, Rack, Table, Gate, Station, Barrel }
        struct Spot { public Kind K; public Vector3 At, Face; public float Within; public TrainingMinigame Station; }

        public Fighter Player { get; private set; }
        public string Prompt { get; private set; } = "";
        public int HitsSent { get; private set; }
        public int HitsTaken { get; private set; }

        /// <summary>The arm-wrestling barrel.</summary>
        public YardWrestle Wrestle { get; private set; }

        PlayerController pc;
        TrainingHUD hud;
        TrainingManager manager;
        NetAvatars avatars;
        NetSession session;
        readonly List<Spot> spots = new List<Spot>();
        readonly Dictionary<int, string> tags = new Dictionary<int, string>();
        Text status;
        float hpClock, lastHp = -1f;
        bool leaving, shield;
        static readonly Vector3 FireAt = new Vector3(6.2f, 0f, 3.4f);

        /// <summary>Where each player comes in (roster order): a row of eight in the south of the yard.</summary>
        public static Vector3 SpawnFor(int slot) => new Vector3(-3.6f + 1.05f * Mathf.Clamp(slot, 0, 7), 0.05f, -7.6f);

        public void Init(Transform env, Fighter player, PlayerController controller, TrainingHUD h, TrainingManager m, Camera cam)
        {
            Instance = this;
            Loading = false;
            Player = player; pc = controller; hud = h; manager = m;
            session = NetSession.Instance;
            session.GameMessage += OnGame;
            Fighter.AnyHitResolved += OnHit;
            Player.Health.Unkillable = true; // nobody dies in the yard
            Dress(env);
            foreach (var s in m.Stations) spots.Add(new Spot { K = Kind.Station, At = s.InteractPoint, Within = 1.5f, Station = s });
            foreach (var s in m.Stations) { var st = s; st.Told += what => session.Send("MG", st.Id + "|" + what); }
            m.Finished += OnStationDone;
            Wrestle = gameObject.AddComponent<YardWrestle>();
            Wrestle.Init(this, env, player, controller);
            spots.Add(new Spot { K = Kind.Barrel, At = YardWrestle.At, Within = 1.7f });
            avatars = gameObject.AddComponent<NetAvatars>();
            avatars.SceneCode = 3;
            avatars.Init(player, cam, SpawnFor, null); // (the room's notices are on the screen already)
            foreach (var st in hud.GetComponentsInChildren<StatsPanel>(true)) st.gameObject.SetActive(false); // (nothing is won here)
            hud.TrackHealth(player);
            hud.SetHint(Keys);
            BuildStatus();
            GameInput.Paused = (PauseMenu.Instance != null && PauseMenu.Instance.IsOpen) || WaitingRoom.Open;
            hud.ShowMessage(session.IsHost ? "TU PATIO: EN LA MESA ELIGES LA PARTIDA, EN LA PUERTA LA EMPIEZAS" : "EL PATIO DE LA SALA: CUANDO QUIERAS JUGAR, A LA PUERTA: LISTO", 5f);
            Debug.Log("[YARD] in the room's yard as " + session.LocalId + ", players=" + session.Players.Count);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (session != null) session.GameMessage -= OnGame;
            Fighter.AnyHitResolved -= OnHit;
            DayNightCycle.ForcedHour = null;
        }

        // ------------------------------------------------------------------ the games' records (while the room lasts)
        // "MR" game=value,... : each player says his own bests now and then (whoever comes late learns them)
        static readonly Dictionary<string, float> mine = new Dictionary<string, float>();
        static readonly Dictionary<int, Dictionary<string, float>> theirs = new Dictionary<int, Dictionary<string, float>>();
        float recordClock;
        bool playingWas;
        const string Keys = "E usar / retar   T gestos   X acciones   MESA: elegir la partida   PUERTA: listo   ESC menu";

        /// <summary>The room is over: its records too.</summary>
        public static void ForgetRecords() { mine.Clear(); theirs.Clear(); }

        /// <summary>We did this in a game of the yard (kept if it is our best).</summary>
        public void Record(string game, float value)
        {
            if (value <= 0f || (mine.TryGetValue(game, out float had) && had >= value)) return;
            float best = Best(game, out _);
            mine[game] = value;
            SendRecords();
            if (value > best) hud.ShowMessage("¡RECORD DE LA SALA! " + Worded(game, value), 3.5f);
        }

        void SendRecords()
        {
            recordClock = 4f;
            if (mine.Count == 0) return;
            var sb = new System.Text.StringBuilder();
            foreach (var kv in mine) sb.Append(sb.Length > 0 ? "|" : "").Append(kv.Key).Append('=').Append(NetSession.F(kv.Value));
            session.Send("MR", sb.ToString());
        }

        /// <summary>The room's best at a game, and whose it is (the player's id; 0: nobody yet).</summary>
        public float Best(string game, out int who)
        {
            who = 0; float b = 0f;
            if (mine.TryGetValue(game, out float m)) { b = m; who = session.LocalId; }
            foreach (var kv in theirs) if (session.Get(kv.Key) != null && kv.Value.TryGetValue(game, out float v) && v > b) { b = v; who = kv.Key; }
            return b;
        }

        static string Worded(string game, float v) => game == "esquiva" ? "RACHA DE " + Mathf.RoundToInt(v) : game == "pulso" ? Mathf.RoundToInt(v) + (Mathf.RoundToInt(v) == 1 ? " VICTORIA" : " VICTORIAS") : Mathf.RoundToInt(v * 100f) + "%";

        string BestWords(string game)
        {
            float b = Best(game, out int who);
            var p = who > 0 ? session.Get(who) : null;
            return p == null || p.G == null ? "" : "   RECORD: " + p.G.Name.ToUpperInvariant() + ", " + Worded(game, b);
        }

        void OnStationDone(TrainingMinigame s)
        {
            float v = s is DodgeMinigame d ? d.BestStreak : s.LastScore;
            Debug.Log($"[YARD] {s.Id}: {v:0.00}");
            hud.ShowResult(s.Title, Worded(s.Id, v), 2.5f);
            Record(s.Id, v);
        }

        /// <summary>A line on the yard's screen (the duels' words).</summary>
        public void Say(string s, float t) { if (hud != null) hud.ShowMessage(s, t); }

        // ------------------------------------------------------------------ the place
        void Dress(Transform env)
        {
            Material wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            Material dark = PS2Materials.Get("wood_dark", PS2Textures.Wood, new Color(0.6f, 0.5f, 0.42f));
            Material stone = PS2Materials.Get("stone", PS2Textures.Stone, Color.white);
            Material flame = PS2Materials.Flat(new Color(1f, 0.45f, 0.08f), 0f), bright = PS2Materials.Flat(new Color(1f, 0.82f, 0.3f), 0f);
            Material paper = PS2Materials.Get("yard_scroll", PS2Textures.Cloth, new Color(0.92f, 0.84f, 0.64f));
            Material round = PS2Materials.Get("yard_shield", PS2Textures.Wood, new Color(0.85f, 0.65f, 0.45f));
            var root = new GameObject("RoomYard").transform;
            root.SetParent(env, false);

            // the fire and four benches round it (a man at each end of a bench)
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                PS2Spawn.Box(root, "Stone", new Vector3(0.42f, 0.24f, 0.28f), FireAt + new Vector3(Mathf.Cos(a) * 0.62f, 0.12f, Mathf.Sin(a) * 0.62f), stone, Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f));
            }
            for (int i = 0; i < 3; i++)
                PS2Spawn.Box(root, "Log", new Vector3(0.14f, 0.14f, 0.9f), FireAt + Vector3.up * (0.12f + i * 0.05f), dark, Quaternion.Euler(0f, i * 60f, 0f));
            PS2Spawn.BoxCollider(root, FireAt + Vector3.up * 0.3f, new Vector3(1.2f, 0.6f, 1.2f));
            var fire = new GameObject("Fire").transform;
            fire.SetParent(root, false);
            fire.localPosition = FireAt + Vector3.up * 0.2f;
            var fl = new GameObject("Flame").transform;
            fl.SetParent(fire, false);
            // tongues of fire: a tall yellow one, orange ones leaning round it
            for (int i = 0; i < 6; i++)
            {
                var fb = new MeshBuilder();
                float tall = i == 0 ? 0.85f : 0.42f + 0.09f * (i % 3), fat = i == 0 ? 0.15f : 0.12f;
                fb.AddLathe(new[] { new MeshBuilder.Ring(fat * 0.6f, 0f, 1, 0), new MeshBuilder.Ring(fat, tall * 0.25f, 1, 0), new MeshBuilder.Ring(fat * 0.55f, tall * 0.65f, 1, 0), new MeshBuilder.Ring(0.005f, tall, 1, 0) }, 6, Vector3.zero, Color.white, false, 1f, 0f);
                var qt = Quaternion.Euler(0f, i * 72f, 0f);
                PS2Spawn.Mesh(fl, "Tongue", fb.Build("Tongue"), i == 0 ? Vector3.zero : qt * Vector3.forward * 0.17f, i == 0 ? bright : flame, i == 0 ? Quaternion.identity : qt * Quaternion.Euler(9f, 0f, 0f));
            }
            var l = new GameObject("FireLight").AddComponent<Light>();
            l.transform.SetParent(fire, false);
            l.transform.localPosition = Vector3.up * 1f;
            l.type = LightType.Point; l.range = 8f; l.intensity = 1.7f; l.color = new Color(1f, 0.55f, 0.22f); l.shadows = LightShadows.None;
            var tf = fire.gameObject.AddComponent<TorchFlicker>();
            tf.Light = l; tf.Flame = fl; tf.BaseIntensity = l.intensity;
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                Vector3 outw = q * Vector3.forward, side = q * Vector3.right, c = FireAt + outw * 2.5f;
                PS2Spawn.Box(root, "BenchTop", new Vector3(1.9f, 0.09f, 0.46f), c + Vector3.up * 0.4f, wood, q);
                foreach (float x in new[] { -0.75f, 0.75f }) PS2Spawn.Box(root, "BenchLeg", new Vector3(0.12f, 0.36f, 0.4f), c + side * x + Vector3.up * 0.18f, dark, q);
                var col = new GameObject("BenchCol").AddComponent<BoxCollider>();
                col.transform.SetParent(root, false);
                col.transform.SetPositionAndRotation(c + Vector3.up * 0.22f, q);
                col.size = new Vector3(1.9f, 0.44f, 0.46f);
                foreach (float x in new[] { -0.48f, 0.48f }) spots.Add(new Spot { K = Kind.Bench, At = c + side * x, Face = -outw, Within = 1.15f });
                // between two benches: standing, the hands to the fire
                var qf = Quaternion.Euler(0f, i * 90f, 0f);
                spots.Add(new Spot { K = Kind.Fire, At = FireAt + qf * Vector3.forward * 1.3f, Face = -(qf * Vector3.forward), Within = 0.9f });
            }

            // the ring for the duels
            var rb = new MeshBuilder();
            rb.AddAnnulus(3.0f, 3.2f, 0.02f, 32, Color.white, 1f);
            PS2Spawn.Mesh(root, "Ring", rb.Build("Ring"), new Vector3(0f, 0f, 1.6f), PS2Materials.Flat(new Color(0.75f, 0.2f, 0.12f), 0.6f));

            // the room's table, by the gate: a scroll and the pieces of the plan on it
            Vector3 t = new Vector3(4.6f, 0f, 9.4f);
            PS2Spawn.Box(root, "Table", new Vector3(2f, 0.1f, 1f), t + Vector3.up * 0.88f, wood);
            foreach (float x in new[] { -0.85f, 0.85f }) foreach (float z in new[] { -0.38f, 0.38f }) PS2Spawn.Box(root, "Leg", new Vector3(0.1f, 0.84f, 0.1f), t + new Vector3(x, 0.42f, z), dark);
            PS2Spawn.Box(root, "Scroll", new Vector3(1.1f, 0.02f, 0.65f), t + new Vector3(-0.1f, 0.945f, 0f), paper, Quaternion.Euler(0f, 6f, 0f));
            PS2Spawn.Box(root, "PieceA", new Vector3(0.1f, 0.12f, 0.1f), t + new Vector3(-0.3f, 1f, 0.1f), PS2Materials.Flat(NetSession.TeamColors[0], 0.6f));
            PS2Spawn.Box(root, "PieceB", new Vector3(0.1f, 0.12f, 0.1f), t + new Vector3(0.15f, 1f, -0.1f), PS2Materials.Flat(NetSession.TeamColors[2], 0.6f));
            PS2Spawn.BoxCollider(root, t + Vector3.up * 0.47f, new Vector3(2f, 0.94f, 1f));
            spots.Add(new Spot { K = Kind.Table, At = t + Vector3.back * 0.9f, Face = Vector3.forward, Within = 1.6f });

            // two wooden shields hung on the arms' rack, the trough, the gate (all three are the yard's)
            foreach (float x in new[] { -9.1f, -7f }) PS2Spawn.Box(root, "Parma", new Vector3(0.62f, 0.62f, 0.06f), new Vector3(x, 1.25f, 10.2f), round, Quaternion.Euler(8f, 0f, 45f));
            spots.Add(new Spot { K = Kind.Rack, At = new Vector3(-8f, 0f, 9.6f), Face = Vector3.forward, Within = 1.7f });
            spots.Add(new Spot { K = Kind.Trough, At = new Vector3(-3.5f, 0f, 9.45f), Face = Vector3.forward, Within = 1.3f });
            spots.Add(new Spot { K = Kind.Gate, At = new Vector3(0f, 0f, 9.6f), Face = Vector3.forward, Within = 1.9f });
            LowPolyMesh.BakeAmbient(root.gameObject, TrainingBootstrap.AmbientSky, TrainingBootstrap.AmbientGround);
        }

        void BuildStatus()
        {
            var go = new GameObject("YardStatus", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 896);
            scaler.matchWidthOrHeight = 1f;
            var bg = PS2UI.Anchored(PS2UI.Rect(go.transform, "Bg", new Color(0.06f, 0.04f, 0.03f, 0.7f)), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(760f, 50f));
            status = PS2UI.Text(bg, "", 17, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 46f), PS2UI.Gold);
        }

        // ------------------------------------------------------------------ each frame
        void Update()
        {
            if (leaving) return;
            if (session == null || !session.Active)
            {
                // the room closed, we left it or were sent away (the notice says which): back to the title
                leaving = true;
                Debug.Log("[YARD] the room is over: to the title");
                TitleScreen.BackToTitle();
                return;
            }
            if (Player == null || session.Phase != NetSession.PhaseLobby) return; // the game is loading
            Status();
            Tags();
            // a game on: its panel alone at the bottom, no life bar nor keys over it
            bool playing = manager.Busy || Wrestle.Busy;
            if (playing != playingWas) { playingWas = playing; hud.TrackHealth(playing ? null : Player); hud.SetHint(playing ? "" : Keys); }
            if ((recordClock -= Time.unscaledDeltaTime) <= 0f) SendRecords();
            if ((hpClock -= Time.unscaledDeltaTime) <= 0f || !Mathf.Approximately(lastHp, Player.Health.Current))
            {
                hpClock = 2f; lastHp = Player.Health.Current;
                session.Send("LHP", NetSession.F(lastHp) + "|" + NetSession.F(Player.Health.Max));
            }
            Prompt = Offer(out var use);
            hud.SetPrompt(Prompt.Length > 0 ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + Prompt : "");
            if (use != null && !GameInput.Paused && GameInput.InteractPressed) use();
        }

        /// <summary>Tests: E here and now.</summary>
        public void DebugUse() { Offer(out var use); use?.Invoke(); }

        void Status()
        {
            var r = session.Room;
            int ready = 0; foreach (var p in session.Players) if (p.Ready) ready++;
            string game = RoomSettings.ModeNames[r.Mode] + "  -  " + (r.Mode == RoomSettings.Campaign ? RoomSettings.ChapterNames[r.Chapter]
                        : r.Mode == RoomSettings.Versus ? RoomSettings.KindNames[r.Kind] + "  -  " + RoomSettings.MapNames[r.Map] : RoomSettings.MapNames[r.Map]);
            var duel = NetDuel.Instance;
            string second;
            if (duel != null && duel.Foe > 0)
            {
                var foe = avatars.Remote(duel.Foe);
                second = "DUELO CONTRA " + duel.NameOf(duel.Foe) + (foe != null ? ":  LE QUEDA " + Mathf.CeilToInt(foe.Fighter.Health.Normalized * 100f) + "%" : "");
            }
            else if (session.CountingDown) second = "EMPIEZA EN " + Mathf.CeilToInt(session.CountdownLeft) + " s   (" + ready + "/" + session.Players.Count + " LISTOS)";
            else second = session.IsHost ? session.StartBlocker() ?? "CUANDO QUIERAS: LISTO EN LA PUERTA" : "EL LIDER TODAVIA NO HA EMPEZADO";
            status.text = "SALA " + session.Players.Count + "/" + NetSession.MaxPlayers + "   " + game + "\n" + second;
        }

        /// <summary>The name over each of the others: his team (by teams) and whether he is ready.</summary>
        void Tags()
        {
            foreach (var r in avatars.Remotes)
            {
                if (r == null) continue;
                var p = session.Get(r.PlayerId);
                if (p == null || p.G == null) continue;
                string t = p.G.Name + (session.Room.ByTeams && p.Team >= 0 ? "  (" + (p.Team == 0 ? "A" : "B") + ")" : "") + (p.Ready ? "  LISTO" : "");
                if (tags.TryGetValue(r.PlayerId, out var had) && had == t) continue;
                tags[r.PlayerId] = t;
                r.SetName(t);
                r.TagScale(0.35f); // (the others are right beside us here)
            }
        }

        static float FlatD(Vector3 a, Vector3 b) { a.y = b.y = 0f; return (a - b).magnitude; }

        bool Taken(Vector3 at, float within)
        {
            foreach (var r in avatars.Remotes) if (r != null && r.Present && FlatD(r.transform.position, at) < within) return true;
            return false;
        }

        /// <summary>What E does here: the words, and the doing (null: nothing to do).</summary>
        string Offer(out System.Action use)
        {
            use = null;
            var duel = NetDuel.Instance;
            if (manager.Busy || Wrestle.Busy || (duel != null && duel.Foe > 0) || (ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen)) return "";
            if (Wrestle.Waiting) return Wrestle.Offer(out use);
            if (Player.InActivity)
            {
                if (Player.ActivityLeaving) return "";
                use = () => Player.StopActivity();
                return "LEVANTARSE";
            }
            if (Player.State != FighterState.Idle || Player.IsAttacking) return "";

            Vector3 p = Player.transform.position;
            Spot best = default; float bd = float.MaxValue;
            foreach (var s in spots)
            {
                float d = FlatD(s.At, p);
                if (d > s.Within || d >= bd) continue;
                if ((s.K == Kind.Bench || s.K == Kind.Fire) && Taken(s.At, 0.5f)) continue;
                bd = d; best = s;
            }
            // another player beside us, away from all of it (the gate, a bench or the table with people round it stay usable)
            RemoteFighter other = null; bd = float.MaxValue;
            if (best.K == Kind.None) foreach (var r in avatars.Remotes)
            {
                if (r == null || !r.Present) continue;
                float d = FlatD(r.transform.position, p);
                if (d < 2f && d < bd) { bd = d; other = r; }
            }
            if (duel != null && duel.ChallengeFrom > 0 && best.K == Kind.None)
            {
                use = duel.Accept;
                return "ACEPTAR EL DUELO DE " + duel.NameOf(duel.ChallengeFrom);
            }
            if (other != null && duel != null)
            {
                int id = other.PlayerId;
                if (duel.ChallengeTo == id) return ""; // asked already: it is his answer
                use = () => duel.Challenge(id);
                return "RETAR A DUELO A " + duel.NameOf(id);
            }
            var b = best;
            switch (b.K)
            {
                case Kind.Bench:
                    use = () => Player.TryActivityAt(Fighter.ActChair, new Pose(b.At, Quaternion.LookRotation(b.Face)), b.At + b.Face * 0.6f);
                    return "SENTARSE JUNTO AL FUEGO";
                case Kind.Fire:
                    use = () => Player.TryActivityAt(Fighter.ActWarm, new Pose(b.At, Quaternion.LookRotation(b.Face)), b.At);
                    return "CALENTARSE LAS MANOS";
                case Kind.Trough:
                    use = () => Player.TryActivityAt(Fighter.ActDrink, new Pose(b.At, Quaternion.LookRotation(b.Face)), b.At);
                    return "BEBER";
                case Kind.Rack:
                    use = SwapShield;
                    return shield ? "DEJAR EL ESCUDO DE MADERA" : "TOMAR UN ESCUDO DE MADERA";
                case Kind.Table:
                    use = () => WaitingRoom.Show();
                    return session.IsHost ? "LA MESA: ELEGIR LA PARTIDA Y LOS EQUIPOS" : "LA MESA: VER LA PARTIDA, TU EQUIPO O COLOR";
                case Kind.Gate:
                {
                    var me = session.Local;
                    if (session.IsHost)
                    {
                        use = () => session.SetReady(!session.CountingDown);
                        return session.CountingDown ? "CANCELAR LA CUENTA ATRAS" : "LISTO: EMPEZAR LA PARTIDA";
                    }
                    use = () => { var m = session.Local; if (m != null) session.SetReady(!m.Ready); };
                    return me != null && me.Ready ? "YA NO ESTOY LISTO" : "LISTO";
                }
                case Kind.Station:
                {
                    bool dodge = b.Station is DodgeMinigame; // (as long as one likes: the best streak counts; the others, a set of rounds)
                    if (Taken(b.At, dodge ? 2.3f : 1f)) return b.Station.Title + "  (OCUPADO)";
                    use = () => manager.StartStation(b.Station, dodge);
                    return b.Station.Title + BestWords(b.Station.Id);
                }
                case Kind.Barrel:
                {
                    string words = Wrestle.Offer(out use);
                    return use != null ? words + BestWords("pulso") : words;
                }
            }
            return "";
        }

        /// <summary>The rack: the wooden sword alone, or with a wooden shield.</summary>
        void SwapShield()
        {
            shield = !shield;
            Player.UnequipAll();
            Player.Equip(WeaponFactory.Create(WeaponLibrary.Rudis));
            if (shield) Shield.Attach(Player, ShieldLibrary.Wood, GameManager.Ensure().Profile.Appearance.ShieldTint, 1f);
        }

        // ------------------------------------------------------------------ the duels' blows
        void OnHit(HitResult r)
        {
            if (Player == null || r.Attacker != Player || r.Target == null) return;
            var rf = r.Target.GetComponent<RemoteFighter>();
            var duel = NetDuel.Instance;
            if (rf == null || duel == null || rf.PlayerId != duel.Foe) return;
            Vector3 d = r.Target.transform.position - Player.transform.position; d.y = 0f;
            d = d.sqrMagnitude > 0.01f ? d.normalized : Player.transform.forward;
            session.Send("LHT", rf.PlayerId + "|" + NetSession.F(r.Target.LastRawDamage) + "|" + (int)r.Type + "|" + NetSession.F(d.x) + "|" + NetSession.F(d.z));
            HitsSent++;
        }

        void OnGame(int from, string type, string payload)
        {
            if (Player == null) return;
            string[] a = payload.Split('|');
            if (type == "AW" || type == "AWP") { Wrestle.OnGame(from, type, a); return; }
            if (type == "MR")
            {
                var d = new Dictionary<string, float>();
                foreach (var e in a) { int q = e.IndexOf('='); if (q > 0) d[e.Substring(0, q)] = NetSession.PF(e.Substring(q + 1)); }
                theirs[from] = d;
                return;
            }
            var rf = avatars != null ? avatars.Remote(from) : null;
            if (type == "MG")
            {
                // what he does at a station, shown on ours
                if (rf == null || a.Length < 2) return;
                foreach (var s in manager.Stations) if (s.Id == a[0] && TrainingMinigame.PlayerRunning != s) s.Watch(rf.Fighter, a[1]);
                return;
            }
            if (type != "LHT" && type != "LHP") return;
            if (type == "LHP")
            {
                if (rf != null && a.Length > 1) rf.Fighter.Health.SetNet(NetSession.PF(a[0]), NetSession.PF(a[1]));
                return;
            }
            // only the one we are duelling hurts us
            if (a.Length < 5 || !int.TryParse(a[0], out int target) || target != session.LocalId || NetDuel.Instance == null || NetDuel.Instance.Foe != from) return;
            Vector3 dir = new Vector3(NetSession.PF(a[3]), 0f, NetSession.PF(a[4]));
            Player.ReceiveHit(rf != null ? rf.Fighter : null, NetSession.PF(a[1]), (AttackType)Mathf.Clamp(int.TryParse(a[2], out int t) ? t : 0, 0, 2),
                              dir.sqrMagnitude > 0.01f ? dir.normalized : -Player.transform.forward);
            HitsTaken++;
        }
    }
}
