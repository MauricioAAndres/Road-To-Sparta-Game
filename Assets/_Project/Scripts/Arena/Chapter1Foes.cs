using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Arena
{
    /// <summary>
    /// The enemies of chapter I's western side: the ghosts of the Mycenaean ruins (they leave one alone until struck) and
    /// the guardians of the crypt under them, the wolves of the cave under the mountain and their alpha, the bandits'
    /// camp (the gate, the camp, two more, then their chief) and the Persians' camps beside the mountain road.
    /// They come when a player draws near and stand or sit (no AI) until woken: by coming close, or by a blow.
    /// The cave and the crypt are built far under the land; their doors take one down and up again (a short fade).
    /// Online (up to four players) only the host's game makes them and runs them: they go to the others as the co-op
    /// rivals do (NetArena), and what the host's game says about them ("more bandits!") is said in every game.
    /// Each one remembers its post: it follows a player up to 100 m from it, and gives up (and walks back, its wounds
    /// closing) when it cannot reach anyone. The fallen lie there, with their blood and their arms, for 24 hours of the
    /// day; a place whose enemies were cut down fills again at the next 8 in the morning after those 24 hours, when
    /// nobody is near (its bosses too; the chests they guard stay empty).
    /// </summary>
    public class Chapter1Foes : MonoBehaviour
    {
        public static Chapter1Foes Instance { get; private set; }
        /// <summary>"cave", "crypt", or null out in the open.</summary>
        public static string Inside;
        public static string InsideName => Inside == "cave" ? "LA CUEVA DE LOS LOBOS" : Inside == "crypt" ? "EL FUERTE BAJO LAS RUINAS" : Inside == "cata" ? "LAS CATACUMBAS" : Inside == "mine" ? "LA MINA ABANDONADA" : null;

        public const float SpawnRange = 175f, HideRange = 245f, Leash = 100f, FallenHours = 24f;

        public class Group
        {
            public string Id;
            public readonly List<Fighter> Foes = new List<Fighter>();
            public Vector3 Anchor;
            public float WakeRange, NearRange;  // from the anchor, from any of them
            public bool Awake, Cleared, Ghost, Shown = true;
            /// <summary>Men fallen on a cart (Chapter1Carts): their post is the cart; they do not wait for a player to come near.</summary>
            public bool Raid;
            /// <summary>Leaves alone who leaves it alone: coming near does not wake it, only a blow (the mercenaries).</summary>
            public bool Neutral;
            public System.Action OnCleared;
            public string Site;        // the place it belongs to (it fills again with it)
            public float CalmUntil;    // just back home: coming near does not wake it at once
        }

        /// <summary>One enemy's post and what it is doing: fighting, walking back to its post, or there.</summary>
        class Life { public Group G; public Vector3 Home, Face; public bool Back, Idle; public float Best = 1e9f, NoGain, Stuck; public Vector3 Last; }
        readonly Dictionary<Fighter, Life> lives = new Dictionary<Fighter, Life>();
        /// <summary>The fallen: when, where, what lies with them.</summary>
        class Fallen { public Fighter F; public float At; public string Site; public Vector3 Pos; public readonly List<Weapon> Arms = new List<Weapon>(); }
        readonly List<Fallen> fallen = new List<Fallen>();
        readonly Dictionary<string, float> lastDeath = new Dictionary<string, float>();
        string building;
        Coroutine banditRoutine;
        /// <summary>Where <paramref name="f"/> stands guard (for the tests).</summary>
        public Vector3 HomeOf(Fighter f) => lives.TryGetValue(f, out var L) ? L.Home : f.transform.position;
        public int Returned { get; private set; }   // enemies that gave up and went back to their posts (for the tests)
        public int Revived { get; private set; }    // places that filled again (for the tests)
        public Fighter Lord { get; private set; }
        public readonly List<Group> Groups = new List<Group>();
        readonly HashSet<string> sites = new HashSet<string>();
        readonly HashSet<Fighter> sitters = new HashSet<Fighter>();
        readonly Dictionary<Fighter, float> hp = new Dictionary<Fighter, float>();
        ArenaBootstrap boot; Fighter player; GameHUD hud; ArenaCamera cam;
        Gladiator.Net.NetSession hooked;
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        public static bool Online => Net != null;
        public static bool Host => Net == null || Net.IsHost;
        readonly List<Fighter> fresh = new List<Fighter>();
        readonly List<Fighter> players = new List<Fighter>();
        float othersT;

        /// <summary>The players: the local one and (online) the others' hoplites.</summary>
        List<Fighter> Players()
        {
            players.Clear();
            players.Add(player);
            if (SplitScreen.Second != null) players.Add(SplitScreen.Second); // split screen: the second player
            var av = Online ? GetComponent<Gladiator.Net.NetAvatars>() : null;
            if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null) players.Add(r.Fighter);
            return players;
        }

        /// <summary>How far the nearest player is (3D: the ones in a cave are far from the ones above it).</summary>
        float Nearest(Vector3 at, bool flat = false)
        {
            float best = 1e9f;
            foreach (var f in Players()) if (f != null && f.IsAlive) best = Mathf.Min(best, flat ? Flat(f.transform.position, at) : (f.transform.position - at).magnitude);
            return best;
        }

        // what the host's game says, said in every game
        void Banner(string title, string sub, Color c, float secs = 3.5f)
        {
            hud?.ShowBanner(title, sub, c);
            StartCoroutine(BannerOff(secs));
            Net?.Send("C1B", title + "|" + sub + "|" + NetCol(c) + "|" + Gladiator.Net.NetSession.F(secs));
        }
        void Say(string msg, float secs = 3f)
        {
            hud?.ShowMessage(msg, secs);
            Net?.Send("C1N", msg + "|" + Gladiator.Net.NetSession.F(secs));
        }
        static string NetCol(Color c) => Gladiator.Net.NetSession.F(c.r) + "," + Gladiator.Net.NetSession.F(c.g) + "," + Gladiator.Net.NetSession.F(c.b);
        void OnNet(int from, string type, string payload)
        {
            var a = payload.Split('|');
            if (type == "C1B" && a.Length >= 4)
            {
                var c = a[2].Split(',');
                hud?.ShowBanner(a[0], a[1], c.Length == 3 ? new Color(Gladiator.Net.NetSession.PF(c[0]), Gladiator.Net.NetSession.PF(c[1]), Gladiator.Net.NetSession.PF(c[2])) : Color.white);
                StartCoroutine(BannerOff(Gladiator.Net.NetSession.PF(a[3])));
            }
            else if (type == "C1N" && a.Length >= 2) hud?.ShowMessage(a[0], Gladiator.Net.NetSession.PF(a[1]));
        }
        float think, cool;
        bool travelling, horseSaid;
        Color amb0;
        public int Waves { get; private set; }   // the bandits: 0 the camp, 1 the two more, 2 the chief, 3 all down
        public Fighter Chief { get; private set; }
        public Fighter Alpha { get; private set; }
        public Fighter TridentChief { get; private set; }
        /// <summary>What the trident of Poseidon does to the ghosts more than to the living.</summary>
        public const float GhostBane = 1.5f;

        class Door { public string Id, Name; public Vector3 Out, OutStand, In, InStand; public bool Collapsible; public float Wide; } // Wide: a broad mouth (half its width): anywhere across it, a few steps into its dark
        readonly List<Door> doors = new List<Door>();

        public static Chapter1Foes Attach(GameObject host, ArenaBootstrap b, Fighter p, GameHUD h)
        {
            var c = host.AddComponent<Chapter1Foes>();
            c.boot = b; c.player = p; c.hud = h;
            Instance = c;
            Inside = null;
            var M = Chapter1Places.Marks;
            if (M.ContainsKey("cave_door")) c.doors.Add(new Door { Id = "cave", Name = "LA CUEVA DE LOS LOBOS", Out = M["cave_door"], OutStand = M["cave_out"], In = M["cave_exit"], InStand = M["cave_in"], Wide = 3f });
            if (M.ContainsKey("mine_door")) c.doors.Add(new Door { Id = "mine", Name = "LA MINA ABANDONADA", Out = M["mine_door"], OutStand = M["mine_out"], In = M["mine_exit"], InStand = M["mine_in"], Wide = 1.5f });
            if (M.ContainsKey("cataA_door")) c.doors.Add(new Door { Id = "cata", Name = "LAS CATACUMBAS", Out = M["cataA_door"], OutStand = M["cataA_out"], In = M["cataA_exit"], InStand = M["cataA_in"] });
            if (M.ContainsKey("cataB_door")) c.doors.Add(new Door { Id = "cata", Name = "LAS CATACUMBAS", Out = M["cataB_door"], OutStand = M["cataB_out"], In = M["cataB_exit"], InStand = M["cataB_in"] });
            if (M.ContainsKey("crypt_door")) c.doors.Add(new Door { Id = "crypt", Name = "EL FUERTE BAJO LAS RUINAS", Out = M["crypt_door"], OutStand = M["crypt_out"], In = M["crypt_exit"], InStand = M["crypt_in"], Collapsible = true });
            if (M.ContainsKey("crypt2_door") && M.ContainsKey("crypt_exit2")) c.doors.Add(new Door { Id = "crypt", Name = "EL FUERTE BAJO LAS RUINAS", Out = M["crypt2_door"], OutStand = M["crypt2_out"], In = M["crypt_exit2"], InStand = M["crypt_in2"] });
            Fighter.AnyDied += c.OnDied;
            Weapon.SafetyY = Chapter1Places.Under - 60f; // the weapons dropped under the ground stay there
            MarkPatrols();
            MarkWolves();
            MarkBeasts();
            MarkSkirmishes();
            Fighter.HitScale = (a, t) => t.GetComponent<Ghost>() != null && a.CurrentWeapon != null && a.CurrentWeapon.Stats == WeaponLibrary.PoseidonTrident ? GhostBane : 1f;
            if (Net != null) { c.hooked = Net; c.hooked.GameMessage += c.OnNet; }
            return c;
        }

        void OnDestroy()
        {
            Fighter.AnyDied -= OnDied;
            Weapon.SafetyY = -5f;
            Fighter.HitScale = null;
            if (hooked != null) hooked.GameMessage -= OnNet;
            if (Instance == this) Instance = null;
            Inside = null;
            DayNightCycle.Underground = false;
            if (fade != null) Destroy(fade.canvas.gameObject);
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
        static Vector3 OnGround(float x, float z, float up = 0.6f) => new Vector3(x, Chapter1Land.HeightAt(x, z) + up, z);

        static void Set(Fighter f, Vector3 at, Vector3 face)
        {
            f.Controller.enabled = false;
            face.y = 0f;
            f.transform.SetPositionAndRotation(at, face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face) : f.transform.rotation);
            f.Controller.enabled = true;
        }

        Group Add(string id, Vector3 anchor, float wake, float near)
        {
            var g = new Group { Id = id, Anchor = anchor, WakeRange = wake, NearRange = near, Site = building };
            Groups.Add(g);
            return g;
        }

        void Join(Group g, Fighter f, Vector3 at, Vector3 face, bool sleeping = true)
        {
            Set(f, at, face);
            var ai = f.GetComponent<EnemyAI>();
            if (ai != null) { ai.OnlyTarget = Online || SplitScreen.Second != null ? null : player; ai.enabled = !sleeping; }
            g.Foes.Add(f);
            hp[f] = f.Health.Current;
            lives[f] = new Life { G = g, Home = at, Face = face, Idle = sleeping, Last = at };
            if (Online) fresh.Add(f);
        }

        // ------------------------------------------------------------------ the sites
        void Ghosts()
        {
            var M = Chapter1Places.Marks;
            Vector3 c = M["ruins"];
            for (int k = 0; k < 7; k++)
            {
                if (!M.TryGetValue("ghost" + k, out var at)) continue;
                var f = boot.SpawnGreekFoe(at, k, 2);
                f.DisplayName = "Espectro micenico";
                var g = Add("ghost" + k, at, 0f, 0f);
                g.Ghost = true;
                Join(g, f, at, at - c);
                Ghost.Make(f, at, true);
            }
            Debug.Log("[CH1] the ruins: 7 ghosts wander among the stones");
        }

        void CryptGuards()
        {
            var M = Chapter1Places.Marks;
            var hall = Add("crypt_hall", M["guard0"], 0f, 11f);
            var room = Add("crypt_room", M["tomb"], 10f, 9f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 at = M["guard" + k];
                var f = boot.SpawnGreekFoe(at, k + 3, 3);
                f.DisplayName = "Guardian del fuerte";
                var g = k == 0 ? hall : room;
                Join(g, f, at, Vector3.back);
                g.Ghost = true;
                Ghost.Make(f, at, false);
            }
            room.OnCleared = () => { Chapter1Quests.Instance?.Set("guards_down"); StartCoroutine(LordRises()); };
            Debug.Log("[CH1] the crypt: 4 guardians");
        }

        /// <summary>The guardians down: the lord of the fort rises from his tomb.</summary>
        IEnumerator LordRises()
        {
            Say("LA LOSA DE LA TUMBA SE MUEVE...");
            yield return new WaitForSeconds(3f);
            var M = Chapter1Places.Marks;
            building = "crypt_in";
            var g = Add("crypt_lord", M["lord"], 0f, 0f);
            g.Ghost = true;
            Lord = boot.SpawnMycenaeanLord(M["lord"]); BossStomp.Make(Lord);
            Join(g, Lord, M["lord"], Vector3.back, false);
            Ghost.Make(Lord, M["lord"], false, Ghost.LordTint);
            Wake(g);
            Banner("EL SEÑOR DE MICENAS SE ALZA", "LENTO Y TERRIBLE: ESQUIVA SUS GOLPES", new Color(0.65f, 0.85f, 1f));
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.4f);
            g.OnCleared = () => { Banner("EL FUERTE QUEDA EN SILENCIO", "EL SEÑOR DE MICENAS DESCANSA DE NUEVO", new Color(0.6f, 0.8f, 1f)); Chapter1Quests.Instance?.Set("lord_down"); };
            Debug.Log($"[CH1] the lord of the fort rises: hp {Lord.Health.Max:0}, attack speed x{Lord.AttackSpeedMultiplier:0.00}, move {Lord.MoveSpeed:0.0}");
        }

        void Wolves()
        {
            var M = Chapter1Places.Marks;
            var pack = Add("pack", M["pack"], 11f, 12f);
            for (int k = 0; k < 5; k++)
            {
                Vector3 at = M["wolf" + k];
                var f = WolfBody.Spawn(boot, at, k, 1);
                Join(pack, f, at, Vector3.back);
            }
            var lead = Add("alpha", M["alpha"], 0f, 11f);
            Alpha = WolfBody.Spawn(boot, M["alpha"], 9, 1, true);
            Join(lead, Alpha, M["alpha"], Vector3.back);
            pack.OnCleared = () => { if (!lead.Awake) { Say("UN AULLIDO AL FONDO DE LA CUEVA..."); Wake(lead); } };
            lead.OnCleared = () => { Banner("EL LOBO ALFA HA CAIDO", "LA CUEVA ES VUESTRA", new Color(1f, 0.8f, 0.25f)); Chapter1Quests.Instance?.Set("alpha_down"); };
            Debug.Log($"[CH1] the cave: {pack.Foes.Count} wolves and the alpha (hp {Alpha.Health.Max:0}, bite x{Alpha.DamageMultiplier:0.0})");
        }

        Vector3 banditGate, banditOut, banditIn;
        Group bGate, bCamp;

        void Bandits()
        {
            Vector3 c = Chapter1Places.Marks["bandits"];
            Vector3 dir = new Vector3(Mathf.Sin(60f * Mathf.Deg2Rad), 0f, Mathf.Cos(60f * Mathf.Deg2Rad)), side = Vector3.Cross(Vector3.up, dir);
            Vector3 P(Vector3 v) => OnGround(c.x + v.x, c.z + v.z);
            banditGate = P(dir * 42f); banditOut = P(dir * 48f); banditIn = P(dir * 33f);
            bGate = Add("bandit_gate", banditOut, 22f, 12f);
            for (int k = 0; k < 2; k++)
            {
                Vector3 at = P(dir * 47f + side * (k == 0 ? -3.6f : 3.6f));
                Join(bGate, boot.SpawnBandit(at, k, 2), at, dir);
            }
            bCamp = Add("bandit_camp", c, 38f, 10f);
            for (int k = 0; k < 8; k++)
            {
                Vector3 at;
                bool sit = k < 4;
                if (sit) { float a = (k + 0.5f) / 4f * Mathf.PI * 2f; at = P(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.6f); }
                else { float a = (165f + (k - 4) * 48f) * Mathf.Deg2Rad; at = P(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 19f); }
                var f = boot.SpawnBandit(at, k + 2, 2);
                Join(bCamp, f, at, sit ? c - at : at - c);
                if (sit) sitters.Add(f);
            }
            bGate.OnCleared = CheckBandits;
            bCamp.OnCleared = CheckBandits;
            StartCoroutine(SitDown());
            Debug.Log("[CH1] the bandits: 2 at the gate, 8 in the camp");
        }

        void CheckBandits()
        {
            if (Waves == 0 && bGate.Cleared && bCamp.Cleared) banditRoutine = StartCoroutine(BanditsComeBack());
        }

        IEnumerator BanditsComeBack()
        {
            Waves = 1;
            yield return new WaitForSeconds(3f);
            Say("¡LLEGAN MAS BANDIDOS POR LA PUERTA!");
            building = "bandits";
            var more = Add("bandit_more", banditIn, 0f, 0f);
            Vector3 side = Vector3.Cross(Vector3.up, (banditOut - banditIn).normalized);
            for (int k = 0; k < 2; k++)
            {
                Vector3 at = banditIn + side * (k == 0 ? -2.2f : 2.2f) + Vector3.up * 0.4f;
                Join(more, boot.SpawnBandit(at, k + 11, 3), at, banditIn - banditOut, false);
            }
            Wake(more);
            bool done = false;
            more.OnCleared = () => done = true;
            while (!done) yield return null;
            Waves = 2;
            yield return new WaitForSeconds(3.5f);
            building = "bandits";
            var boss = Add("bandit_chief", banditIn, 0f, 0f);
            Chief = boot.SpawnBanditChief(banditIn); BossStomp.Make(Chief);
            Join(boss, Chief, banditIn + Vector3.up * 0.4f, banditIn - banditOut, false);
            Wake(boss);
            Banner("LYKOS, JEFE DE LOS BANDIDOS", "HA VENIDO A VENGAR A LOS SUYOS", new Color(1f, 0.45f, 0.3f));
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.4f);
            Debug.Log($"[CH1] the bandits' chief comes: hp {Chief.Health.Max:0}");
            done = false;
            boss.OnCleared = () => done = true;
            while (!done) yield return null;
            Waves = 3;
            Chapter1Quests.Instance?.Set("chief_down");
            Banner("CAMPAMENTO DE BANDIDOS LIBERADO", "EL CAMINO DE LA MONTAÑA ES MAS SEGURO", new Color(1f, 0.8f, 0.25f), 4f);
            Debug.Log("[CH1] the bandits' camp is free");
        }

        void Persians(string id)
        {
            Vector3 c = Chapter1Places.Marks[id];
            bool big = id == "pcampbig"; // the big camp: eight round two fires, an Immortal over them (their naphtha with them)
            int n = big ? 8 : id == "pcamp2" || id == "pcamp5" || id == "pcamp7" ? 4 : 3;
            var g = Add(id, c, 18f, 9f);
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.5f) / n * Mathf.PI * 2f + 0.4f;
                Vector3 at = OnGround(c.x + Mathf.Cos(a) * (big ? 3.6f : 2.5f), c.z + Mathf.Sin(a) * (big ? 3.6f : 2.5f));
                var f = boot.SpawnPersian(at, big ? 2 : 1 + k % 2, k + (id == "pcamp3" ? 6 : id == "pcamp4" ? 12 : id == "pcamp5" ? 16 : id == "pcamp6" ? 50 : id == "pcamp7" ? 54 : id == "pcamp8" ? 58 : big ? 70 : 0), (id == "pcamp3" || big) && k == 0);
                Join(g, f, at, c - at);
                sitters.Add(f);
            }
            g.OnCleared = () => Say("CAMPAMENTO PERSA DESTRUIDO", 3f);
            StartCoroutine(SitDown());
            Debug.Log($"[CH1] a Persian camp ({id}): {n} by the fire");
        }

        // ------------------------------------------------------------------ the Persians' great camp
        /// <summary>Arsames, captain of the great camp (null till a player comes near it, or once he fell).</summary>
        public Fighter FortLord { get; private set; }
        /// <summary>The two Immortals he calls out of his tent when his blood runs (for the tests).</summary>
        public bool FortCalled { get; private set; }
        bool fortAlarm;
        /// <summary>Nobody in the great camp has raised a hand yet (no horn, nobody awake): unseen so far.</summary>
        public bool FortQuiet
        {
            get
            {
                if (fortAlarm) return false;
                foreach (var g in Groups) if ((System.Array.IndexOf(FortGroups, g.Id) >= 0 || g.Id == "pfort_more") && g.Awake) return false;
                return true;
            }
        }
        /// <summary>No Persian of that camp is still standing (or none was ever put there).</summary>
        public bool CampClear(string id)
        {
            foreach (var g in Groups) if (g.Id == id) foreach (var f in g.Foes) if (f != null && f.IsAlive && f.gameObject.activeInHierarchy) return false;
            return true;
        }
        public static bool Night => Chapter1.Hour < 5.5f || Chapter1.Hour > 21f;
        static readonly string[] FortGroups = { "pfort_gate", "pfort_arch", "pfort_yard", "pfort_guard" };

        /// <summary>The great camp: four spearmen before the gate, four archers on the watch posts, ten in the yard (round
        /// the fires, and three standing), Arsames and three Immortals before his tent. By day a fight anywhere in it
        /// raises the whole camp; by night the men by the fires sleep, the gate dozes and nobody sounds the alarm, so
        /// the breach by the cliffs lets one in to the naphtha unseen.</summary>
        void PersianFort()
        {
            var M = Chapter1Places.Marks;
            Vector3 c = M["pfort"];
            bool night = Night;
            fortAlarm = false; FortCalled = false;
            var gate = Add("pfort_gate", M["pfort_gate"], night ? 12f : 26f, night ? 5f : 12f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 at = M["pfort_g" + k];
                var f = boot.SpawnPersian(at, 2, 80 + k);
                Join(gate, f, at, at - c);
                if (night) sitters.Add(f);
            }
            var arch = Add("pfort_arch", c, night ? 26f : 46f, night ? 14f : 30f);
            for (int k = 0; k < 4; k++)
            {
                if (!M.TryGetValue("pfort_a" + k, out var at)) continue;
                at += Vector3.up * 0.15f;
                var f = boot.SpawnPersian(at, 2, 84 + k);
                f.UnequipAll();
                f.Equip(WeaponFactory.Create(WeaponLibrary.PersianBow));
                f.DisplayName = "Arquero persa";
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) { ai.Rooted = true; ai.DodgeChance = 0f; ai.DuckChance = 0f; }
                Vector3 out_ = at - c; out_.y = 0f;
                Join(arch, f, at, out_);
            }
            var yard = Add("pfort_yard", c, night ? 14f : 34f, night ? 5f : 10f);
            for (int k = 0; k < 7; k++)
            {
                int fire = k < 3 ? 0 : k < 5 ? 1 : 2, nth = k < 3 ? k : k < 5 ? k - 3 : k - 5, of = k < 3 ? 3 : 2;
                Vector3 f0 = M["pfort_f" + fire];
                float a = (nth + 0.5f) / of * Mathf.PI * 2f + fire;
                Vector3 at = OnGround(f0.x + Mathf.Cos(a) * 2.5f, f0.z + Mathf.Sin(a) * 2.5f);
                var f = boot.SpawnPersian(at, 2, 88 + k);
                Join(yard, f, at, f0 - at);
                sitters.Add(f);
            }
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = M["pfort_s" + k];
                var f = boot.SpawnPersian(at, 2, 95 + k);
                Join(yard, f, at, at - c);
            }
            var guard = Add("pfort_guard", M["pfort_lord"], night ? 10f : 18f, night ? 5f : 9f);
            Vector3 front = M["pfort_lord"] - M["pfort_door"];
            FortLord = boot.SpawnPersianCommander(M["pfort_lord"]); BossStomp.Make(FortLord);
            Join(guard, FortLord, M["pfort_lord"], front);
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = M["pfort_i" + k];
                var f = boot.SpawnPersian(at, 3, 100 + k, true);
                Join(guard, f, at, front);
            }
            StartCoroutine(SitDown());
            StartCoroutine(FortLordWatch(FortLord));
            Debug.Log($"[CH1] the great Persian camp ({(night ? "night" : "day")}): 4 at the gate, 4 archers, 10 in the yard, Arsames and 3 Immortals");
        }

        /// <summary>By day: a fight in any part of the camp brings all of it (once, with a horn).</summary>
        void FortTick()
        {
            if (fortAlarm || Night) return;
            Group any = null;
            foreach (var g in Groups) if (System.Array.IndexOf(FortGroups, g.Id) >= 0 && g.Awake) { any = g; break; }
            if (any == null) return;
            fortAlarm = true;
            foreach (var g in Groups) if (System.Array.IndexOf(FortGroups, g.Id) >= 0 && !g.Cleared) Wake(g);
            Say("¡ALARMA! ¡TODO EL CAMPAMENTO PERSA SE LEVANTA!", 3f);
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.35f);
        }

        // ------------------------------------------------------------------ Kleandros's four, with the player to the great camp
        /// <summary>The four sellswords Kleandros sends with the player (the great camp, the loud way). They may fall: it
        /// is their trade. Till the plunder is in Kleandros's hands they keep with the player, and fight whoever is
        /// awake and close; then they stay at their camp.</summary>
        public readonly List<Fighter> Band = new List<Fighter>();
        public int BandLost { get; private set; }
        bool bandCalled, bandDone;
        float bandT;
        readonly Dictionary<Fighter, Fighter> bandOn = new Dictionary<Fighter, Fighter>();

        public void CallBand()
        {
            if (bandCalled || player == null || boot == null || !Host) return;
            bandCalled = true;
            Vector3 p = player.transform.position, back = -player.transform.forward; back.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, back.normalized);
            for (int k = 0; k < 4; k++)
            {
                Vector3 at = p + back.normalized * (2.5f + (k / 2) * 1.6f) + side * (k % 2 == 0 ? -1.3f : 1.3f);
                at = OnGround(at.x, at.z);
                var f = boot.SpawnMercenary(at, 7 + k * 5, 3);
                boot.Enemies.Remove(f);
                f.Controller.enabled = false; f.transform.position = at; f.Controller.enabled = true; // (made at the height of the arena floor)
                f.TeamId = player.TeamId;
                f.Health.SetMax(f.Health.Max * 1.6f, true);
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) { ai.enabled = false; ai.Aggression = 1.1f; }
                Band.Add(f);
            }
            Say("CUATRO MERCENARIOS DE KLEANDROS VAN CONTIGO", 3f);
            Debug.Log("[CH1] Kleandros's four go with the player");
        }

        /// <summary>The plunder delivered: the four (those still standing) stay at their camp.</summary>
        public void DismissBand()
        {
            bandDone = true;
            foreach (var f in Band)
            {
                if (f == null || !f.IsAlive) continue;
                var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false;
                f.Move(Vector3.zero); f.SetBlock(false); f.SetCrouch(false); f.Harmless = true;
            }
            Debug.Log($"[CH1] Kleandros's four back at their camp: {BandAlive} standing, {BandLost} fell");
        }
        public int BandAlive { get { int n = 0; foreach (var f in Band) if (f != null && f.IsAlive) n++; return n; } }

        void BandTick(float dt)
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null || player == null || !Host) return;
            // a game loaded on the way there: they come again
            if (!bandCalled && Q.Has("fort_band") && !Q.Has("naphtha_taught")) CallBand();
            if (Band.Count == 0 || bandDone) return;
            bool look = (bandT -= dt) <= 0f;
            if (look) bandT = 0.4f;
            int k = 0;
            for (int i = Band.Count - 1; i >= 0; i--)
            {
                var f = Band[i];
                if (f == null) { Band.RemoveAt(i); continue; }
                if (!f.IsAlive)
                {
                    if (!bandOn.ContainsKey(f) || bandOn[f] != f) { bandOn[f] = f; BandLost++; Say(f.DisplayName.ToUpperInvariant() + ", UNO DE LOS HOMBRES DE KLEANDROS, HA CAIDO", 3f); }
                    continue;
                }
                var ai = f.GetComponent<EnemyAI>();
                if (look)
                {
                    // the nearest enemy awake, close to him or to the player
                    Fighter best = null; float bd = 26f * 26f;
                    foreach (var g in Groups)
                    {
                        if (!g.Awake || g.Neutral || g.Cleared) continue;
                        foreach (var e in g.Foes)
                        {
                            if (e == null || !e.IsAlive || e.KnockedOut || !e.gameObject.activeInHierarchy || e.TeamId == player.TeamId) continue;
                            float d = Mathf.Min((e.transform.position - f.transform.position).sqrMagnitude, (e.transform.position - player.transform.position).sqrMagnitude);
                            if (d < bd) { bd = d; best = e; }
                        }
                    }
                    bandOn[f] = best;
                    if (ai != null) { ai.OnlyTarget = best; if (ai.enabled != (best != null)) ai.enabled = best != null; }
                }
                if (ai != null && ai.enabled) continue;
                // with the player: a few steps behind, crouching when he does
                Vector3 to = player.transform.position - f.transform.position; to.y = 0f;
                float keep = 2.8f + k * 1.3f; k++;
                f.SetCrouch(player.Crouching);
                if (to.magnitude > 70f)
                {
                    Vector3 s = OnGround(player.transform.position.x - to.normalized.x * keep, player.transform.position.z - to.normalized.z * keep, 0.1f);
                    f.Controller.enabled = false; f.transform.position = s; f.Controller.enabled = true;
                }
                else if (to.magnitude > keep) { f.WalkMode = to.magnitude < keep + 4f || player.Crouching; f.Move(to.normalized); f.SetFacing(to); }
                else { f.Move(Vector3.zero); f.SetBlock(false); }
            }
        }

        IEnumerator FortLordWatch(Fighter lord)
        {
            var M = Chapter1Places.Marks;
            while (lord != null && lord.IsAlive)
            {
                if (!FortCalled && lord.Health.Current < lord.Health.Max * 0.5f)
                {
                    FortCalled = true;
                    Banner("¡LA GUARDIA DE ARSAMES!", "DOS INMORTALES SALEN DE SU TIENDA", new Color(0.75f, 0.45f, 1f));
                    building = "pfort";
                    var more = Add("pfort_more", M["pfort_door"], 0f, 0f);
                    Vector3 door = M["pfort_door"], fwd = M["pfort_lord"] - door; fwd.y = 0f; fwd.Normalize();
                    Vector3 side = Vector3.Cross(Vector3.up, fwd);
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 at = door + side * (k == 0 ? -1.4f : 1.4f);
                        var f = boot.SpawnPersian(at, 3, 104 + k, true);
                        Join(more, f, at, fwd, false);
                    }
                    Wake(more);
                }
                yield return new WaitForSeconds(0.25f);
            }
            if (lord == null) yield break; // the camp filled again: he is a new man
            Banner("ARSAMES HA CAIDO", "EL CAPITAN DE LOS INMORTALES YACE ANTE SU TIENDA", new Color(1f, 0.8f, 0.25f), 4.5f);
            Chapter1Quests.Instance?.Set("fort_lord_down");
            Debug.Log("[CH1] Arsames is down");
        }

        // ------------------------------------------------------------------ raids on the carts (Chapter1Carts asks)
        /// <summary>Men of a camp (<paramref name="persians"/>, or bandits) run out from <paramref name="camp"/> at a cart
        /// near <paramref name="cart"/>: awake at once, they go for whoever is nearest of the other side (the carter
        /// sheltering by it, or the players who come).</summary>
        public Group Raid(string id, Vector3 camp, Vector3 cart, bool persians, int n)
        {
            building = id;
            Vector3 dir = cart - camp; dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            var g = Add(id, cart, 0f, 0f);
            g.Raid = true;
            // they come from the camp's side, out of the trees some way off the cart (not all the way from the fire)
            float off = Mathf.Min(18f, Mathf.Max(10f, new Vector2(cart.x - camp.x, cart.z - camp.z).magnitude - 8f));
            for (int k = 0; k < n; k++)
            {
                Vector3 p = cart - dir * off + side * ((k - (n - 1) * 0.5f) * 1.8f);
                Vector3 at = OnGround(p.x, p.z);
                var f = persians ? boot.SpawnPersian(at, 1 + k % 2, 40 + k) : boot.SpawnBandit(at, 30 + k, 2);
                f.DisplayName = persians ? "Saqueador persa" : "Salteador";
                Join(g, f, at, dir, false);
                if (lives.TryGetValue(f, out var L)) L.Home = cart; // the leash from the cart
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) ai.OnlyTarget = null; // the carter as much as the players
            }
            Wake(g);
            return g;
        }

        /// <summary>A raid over: its men still standing go (the fallen lie where they fell, as any).</summary>
        public void EndRaid(Group g)
        {
            if (g == null) return;
            var gone = new List<Fighter>();
            foreach (var f in g.Foes) if (f != null && f.IsAlive) gone.Add(f);
            Gladiator.Net.NetArena.Instance?.RemoveBots(gone);
            foreach (var f in gone) { lives.Remove(f); hp.Remove(f); Destroy(f.gameObject); }
            Groups.Remove(g);
        }

        /// <summary>Its men cut down (and not yet back): no raid comes from it.</summary>
        public bool CampCleared(string id) => Groups.Exists(g => g.Id == id && g.Cleared);

        /// <summary>A line for everybody (online too).</summary>
        public void Announce(string msg, float secs = 3f) => Say(msg, secs);

        /// <summary>A small bandits' camp by the mountain road: 3 or 4 round the fire.</summary>
        void SmallBandits(string id)
        {
            Vector3 c = Chapter1Places.Marks[id];
            int n = id == "bcamp2" || id == "bcamp4" || id == "bcamp6" ? 4 : 3;
            var g = Add(id, c, 18f, 9f);
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.5f) / n * Mathf.PI * 2f + 1.1f;
                Vector3 at = OnGround(c.x + Mathf.Cos(a) * 2.5f, c.z + Mathf.Sin(a) * 2.5f);
                var f = boot.SpawnBandit(at, k + (id == "bcamp2" ? 20 : id == "bcamp3" ? 44 : id == "bcamp4" ? 48 : id == "bcamp5" ? 52 : id == "bcamp6" ? 56 : 14), 2);
                Join(g, f, at, c - at);
                sitters.Add(f);
            }
            g.OnCleared = () => Say("CAMPAMENTO DE BANDIDOS DESTRUIDO");
            StartCoroutine(SitDown());
            Debug.Log($"[CH1] a bandits' camp ({id}): {n} by the fire");
        }


        /// <summary>Sellswords round their fire (3 or 4; the old refugees' camp, 5): neutral, they wake only when struck.</summary>
        void Mercs(string id, Vector3 c, int n)
        {
            var g = Add(id, c, 0f, 0f);
            g.Neutral = true;
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.5f) / n * Mathf.PI * 2f + 0.7f;
                Vector3 at = OnGround(c.x + Mathf.Cos(a) * 2.6f, c.z + Mathf.Sin(a) * 2.6f);
                var f = boot.SpawnMercenary(at, k + id.Length * 3, 2);
                if (id == "mcamp2" && k == 0) f.DisplayName = "Kleandros, jefe de mercenarios";
                Join(g, f, at, c - at);
                if (k < n - 1) sitters.Add(f); // one stands watch
            }
            g.OnCleared = () => Say("MERCENARIOS ABATIDOS");
            StartCoroutine(SitDown());
            Debug.Log($"[CH1] mercenaries ({id}): {n}, neutral");
        }

        /// <summary>Two or three wolves about the land (the drawn plan's green crosses).</summary>
        void WolfPack(int i)
        {
            Vector3 c = Chapter1Places.Marks["wolves" + i];
            int n = i % 2 == 0 ? 3 : 2;
            var g = Add("wolves" + i, c, 22f, 12f);
            for (int k = 0; k < n; k++)
            {
                float a = k * 2.3f + i;
                Vector3 at = OnGround(c.x + Mathf.Cos(a) * 2.2f, c.z + Mathf.Sin(a) * 2.2f);
                var f = WolfBody.Spawn(boot, at, 20 + i * 3 + k, 1);
                Join(g, f, at, new Vector3(Mathf.Cos(a + 1f), 0f, Mathf.Sin(a + 1f)));
            }
            Debug.Log($"[CH1] a pack of {n} wolves (wolves{i})");
        }

        /// <summary>The wolves' places: where each pack lies (on the ground, out of the water).</summary>
        static void MarkWolves()
        {
            for (int i = 0; i < Chapter1Gen.WolfPacks.Length / 2; i++)
            {
                float x = Chapter1Gen.WorldX(Chapter1Gen.WolfPacks[i * 2]), z = Chapter1Gen.WorldZ(Chapter1Gen.WolfPacks[i * 2 + 1]);
                // out of a stream's bed: the first dry spot round it
                for (int r = 0; r < 6 && Chapter1Land.HeightAt(x, z) < 1.5f; r++) { x += 6f; z += 4f; }
                Chapter1Places.Marks["wolves" + i] = OnGround(x, z, 0f);
            }
        }
        public static int WolfPackCount => Chapter1Gen.WolfPacks.Length / 2;

        /// <summary>The bears' dens and the boars' woods (marks "bear{i}", "boar{i}").</summary>
        static void MarkBeasts()
        {
            for (int i = 0; i < Chapter1Gen.BearDens.Length / 2; i++) Chapter1Places.Marks["bear" + i] = OnGround(Chapter1Gen.WorldX(Chapter1Gen.BearDens[i * 2]), Chapter1Gen.WorldZ(Chapter1Gen.BearDens[i * 2 + 1]), 0f);
            for (int i = 0; i < Chapter1Gen.BoarSpots.Length / 2; i++) Chapter1Places.Marks["boar" + i] = OnGround(Chapter1Gen.WorldX(Chapter1Gen.BoarSpots[i * 2]), Chapter1Gen.WorldZ(Chapter1Gen.BoarSpots[i * 2 + 1]), 0f);
        }

        /// <summary>A bear alone in its wood, or one or two boars rooting.</summary>
        void Beast(string id, BeastBody.Kind kind, int n)
        {
            Vector3 c = Chapter1Places.Marks[id];
            // the bear leaves alone who leaves it alone; a boar goes for whoever comes within 5 m of it
            var g = Add(id, c, 0f, kind == BeastBody.Kind.Bear ? 0f : 5f);
            g.Neutral = kind == BeastBody.Kind.Bear;
            for (int k = 0; k < n; k++)
            {
                Vector3 at = OnGround(c.x + k * 2.5f, c.z + k * 1.5f);
                var f = BeastBody.Spawn(boot, at, kind, id.Length * 7 + (int)id[id.Length - 1] + k);
                Join(g, f, at, new Vector3(Mathf.Sin(k + id.Length), 0f, Mathf.Cos(k + id.Length)));
            }
            if (kind == BeastBody.Kind.Bear) g.OnCleared = () => Say("EL OSO HA CAIDO");
            Debug.Log($"[CH1] {(kind == BeastBody.Kind.Bear ? "a bear" : n + " boars")} ({id})");
        }

        /// <summary>Theban guards on the frontier wall: four before the shut gates, two at the foot of each watchtower.
        /// Hostile: whoever comes near the wall is driven off.</summary>
        void Thebans(string id)
        {
            var M = Chapter1Places.Marks;
            var spots = new List<Vector3>();
            for (int k = 0; k < 4; k++) if (M.TryGetValue(id + "_" + k, out var at)) spots.Add(at);
            var g = Add(id, M[id], 24f, 12f);
            Vector3 face = M.TryGetValue(id + "_face", out var fc) ? fc : Vector3.forward;
            for (int k = 0; k < spots.Count; k++)
            {
                var f = boot.SpawnGreekFoe(spots[k], k + id.Length, 2);
                f.DisplayName = id == "tgate" ? "Guardia de la puerta" : "Guardia tebano";
                Join(g, f, spots[k], face);
            }
            g.OnCleared = () => Say(id == "tgate" ? "LOS GUARDIAS DE LA PUERTA HAN CAIDO. PERO LA PUERTA SIGUE CERRADA." : "GUARDIAS TEBANOS ABATIDOS");
            Debug.Log($"[CH1] Theban guards ({id}): {spots.Count}");
        }

        // ------------------------------------------------------------------ the Persians in the village
        public readonly List<Fighter> VillageRaiders = new List<Fighter>();
        public int VillageDown { get; private set; }
        public const int VillagePairs = 5;

        void VillageRaid()
        {
            var M = Chapter1Places.Marks;
            building = "village_raid"; // driven out, they do not come back
            for (int k = 0; k < VillagePairs; k++)
            {
                if (!M.TryGetValue("vpa" + k, out var anchor)) continue;
                var g = Add("vraid" + k, anchor, 14f, 7f);
                Vector3 look = M["vpf" + k];
                for (int j = 0; j < 2; j++)
                {
                    Vector3 at = M["vp" + (k * 2 + j)];
                    var f = boot.SpawnPersian(at, 1 + (k + j) % 2, 62 + k * 2 + j);
                    Join(g, f, at, look - at);
                    VillageRaiders.Add(f);
                    strikeAt[f] = look;
                    strikeT[f] = Time.time + 0.4f + k * 0.41f + j * 0.8f;
                }
                g.OnCleared = VillagePairDown;
            }
            Debug.Log($"[CH1] the village: {VillageRaiders.Count} Persians in {VillagePairs} pairs, burning it");
        }

        void VillagePairDown()
        {
            foreach (var g in Groups) if (g.Id.StartsWith("vraid") && !g.Cleared) return;
            Chapter1Quests.Instance?.Set("village_free");
            Banner("LA ALDEA ES LIBRE", "VUELVE AL CAMPO DE REFUGIADOS: NICIAS DEBE SABERLO", new Color(1f, 0.8f, 0.25f), 4f);
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.35f);
            Debug.Log("[CH1] the village is free");
        }

        // ------------------------------------------------------------------ mercenaries against Persians
        /// <summary>A skirmish by the road: three sellswords and three Persians at it, pair against pair, all show (nobody
        /// bleeds) until a player strikes one of them: then it is for real, and the side he did not strike fights with him.</summary>
        public class Skirmish { public int Index; public Group Mercs, Persians; public readonly List<(Fighter a, Fighter b)> Pairs = new List<(Fighter, Fighter)>(); public bool Broken; public string Sided; public float Next; }
        public readonly List<Skirmish> Skirmishes = new List<Skirmish>();
        readonly Dictionary<Fighter, float> bite = new Dictionary<Fighter, float>();

        static void MarkSkirmishes()
        {
            for (int i = 0; i < Chapter1Gen.Skirmishes.Length / 2; i++)
                Chapter1Places.Marks["skirm" + i] = OnGround(Chapter1Gen.WorldX(Chapter1Gen.Skirmishes[i * 2]), Chapter1Gen.WorldZ(Chapter1Gen.Skirmishes[i * 2 + 1]), 0f);
        }

        void SpawnSkirmish(int i)
        {
            Vector3 c = Chapter1Places.Marks["skirm" + i];
            Vector3 fw = Quaternion.Euler(0f, 35f + i * 70f, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, fw);
            var sk = new Skirmish { Index = i };
            sk.Mercs = Add("skm" + i, c, 0f, 0f); sk.Mercs.Neutral = true;
            sk.Persians = Add("skp" + i, c, 0f, 0f); sk.Persians.Neutral = true;
            for (int k = 0; k < 3; k++)
            {
                Vector3 m = OnGround(c.x + side.x * (k - 1) * 3.2f - fw.x * 1.1f, c.z + side.z * (k - 1) * 3.2f - fw.z * 1.1f);
                Vector3 p = OnGround(c.x + side.x * (k - 1) * 3.2f + fw.x * 1.1f, c.z + side.z * (k - 1) * 3.2f + fw.z * 1.1f);
                var a = boot.SpawnMercenary(m, 10 + k + i * 3, 2);
                var b = boot.SpawnPersian(p, 1 + k % 2, 80 + k + i * 3);
                Join(sk.Mercs, a, m, fw); Join(sk.Persians, b, p, -fw);
                bite[a] = a.DamageMultiplier; bite[b] = b.DamageMultiplier; a.DamageMultiplier = 0f; b.DamageMultiplier = 0f; // their blows land, but they hurt nobody (yet)
                sk.Pairs.Add((a, b));
            }
            Skirmishes.Add(sk);
            Debug.Log($"[CH1] a skirmish (skirm{i}): 3 mercenaries against 3 Persians, harmless till someone steps in");
        }

        /// <summary>The skirmishes: the show goes on (a blow, a parry); a player's blow breaks it (host).</summary>
        void Skirmishes_Tick()
        {
            foreach (var sk in Skirmishes)
            {
                if (sk.Broken) { EndSkirmish(sk); continue; }
                Fighter struck = null;
                foreach (var (a, b) in sk.Pairs)
                    foreach (var f in new[] { a, b })
                        if (f != null && (!f.IsAlive || (hp.TryGetValue(f, out float h0) && f.Health.Current < h0 - 0.01f))) struck = f;
                if (struck != null) { Break(sk, sk.Mercs.Foes.Contains(struck)); continue; }
                if (Time.time < sk.Next) continue;
                sk.Next = Time.time + 0.35f;
                foreach (var (a, b) in sk.Pairs)
                {
                    if (a == null || b == null || !a.isActiveAndEnabled || !b.isActiveAndEnabled) continue;
                    Vector3 ab = b.transform.position - a.transform.position; ab.y = 0f;
                    if (ab.sqrMagnitude > 0.01f) { a.SetFacing(ab); b.SetFacing(-ab); }
                    // keep them at a sword's length
                    float d = ab.magnitude;
                    if (d > 2.6f) { a.Move(ab.normalized * 0.6f); b.Move(-ab.normalized * 0.6f); } else { a.Move(Vector3.zero); b.Move(Vector3.zero); }
                    var (hit, guard) = Random.value < 0.5f ? (a, b) : (b, a);
                    if (Random.value < 0.45f) { guard.SetBlock(Random.value < 0.6f); hit.TryAttack(Random.value < 0.3f ? AttackType.Heavy : AttackType.Light); }
                    else guard.SetBlock(false);
                }
            }
        }

        /// <summary>A player struck one side: it is a real fight now, and the other side fights with him.</summary>
        void Break(Skirmish sk, bool mercStruck)
        {
            sk.Broken = true;
            var foes = mercStruck ? sk.Mercs : sk.Persians;
            var friends = mercStruck ? sk.Persians : sk.Mercs;
            sk.Sided = mercStruck ? "persians" : "mercs";
            foreach (var (a, b) in sk.Pairs) foreach (var x in new[] { a, b }) if (x != null) { if (bite.TryGetValue(x, out float m)) x.DamageMultiplier = m; x.SetBlock(false); }
            foreach (var f in friends.Foes) if (f != null) { f.TeamId = player.TeamId; }
            foes.Neutral = false; friends.Neutral = false;
            Wake(foes); Wake(friends);
            foreach (var g in new[] { foes, friends }) foreach (var f in g.Foes) { var ai = f != null ? f.GetComponent<EnemyAI>() : null; if (ai != null) ai.OnlyTarget = null; }
            Say(mercStruck ? "¡LOS PERSAS PELEAN A TU LADO CONTRA LOS MERCENARIOS!" : "¡LOS MERCENARIOS PELEAN A TU LADO CONTRA LOS PERSAS!", 3f);
            Debug.Log($"[CH1] skirm{sk.Index} broken: the player struck the {(mercStruck ? "mercenaries" : "Persians")}");
        }

        /// <summary>The fight over (one side all down): the other stands down, friendly (they owe the player).</summary>
        void EndSkirmish(Skirmish sk)
        {
            if (sk.Sided == null) return;
            var foes = sk.Sided == "mercs" ? sk.Persians : sk.Mercs;
            var friends = sk.Sided == "mercs" ? sk.Mercs : sk.Persians;
            if (!foes.Foes.TrueForAll(f => f == null || !f.IsAlive)) return;
            foreach (var f in friends.Foes) if (f != null && f.IsAlive) { f.Harmless = true; var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false; f.Move(Vector3.zero); f.SetBlock(false); }
            friends.Awake = false; friends.Neutral = true; friends.Cleared = true; // (they are no foes any more)
            Say(sk.Sided == "mercs" ? "LOS MERCENARIOS: \"¡BUEN BRAZO, ESPARTANO! TE DEBEMOS UNA.\"" : "LOS PERSAS TE MIRAN CON RECELO... Y SE VAN.", 3.5f);
            if (Chapter1Quests.Instance != null) Chapter1Quests.Instance.Set("skirm" + sk.Index + "_" + sk.Sided);
            // Kleandros's men: they send one to him (the quest, if he had not given it yet)
            if (sk.Index == 0 && sk.Sided == "mercs" && Chapter1Quests.Instance != null && !Chapter1Quests.Instance.Has("mercs_paid"))
            {
                Chapter1Quests.Instance.Set("q_mercs");
                hud?.Dialogue?.Say("UN MERCENARIO", "NUESTRO JEFE, KLEANDROS, PAGA SUS DEUDAS. BUSCALO EN NUESTRO CAMPAMENTO, EN LAS COLINAS AL OESTE DEL CAMINO.", 5f);
            }
            sk.Sided = null;
        }

        /// <summary>The mercenaries one can talk with (neutral, at peace, near <paramref name="p"/>).</summary>
        public Fighter TalkableMerc(Vector3 p, float reach)
        {
            Fighter best = null; float bd = reach;
            foreach (var g in Groups)
            {
                if (!g.Neutral || g.Awake) continue;
                foreach (var f in g.Foes)
                {
                    if (f == null || !f.IsAlive || !f.isActiveAndEnabled || f.GetComponent<BeastBody>() != null || !(f.DisplayName.StartsWith("Mercenario") || f.DisplayName.StartsWith("Kleandros"))) continue;
                    float d = Vector3.Distance(f.transform.position, p);
                    if (d < bd) { bd = d; best = f; }
                }
            }
            return best;
        }
        // ------------------------------------------------------------------ the Persians' patrols on the roads
        public class PatrolDef { public string Id, Road; public int From, To, Men; }
        /// <summary>3 or 4 Persians walking up and down a stretch of road (points of the drawing's road, from..to).</summary>
        public static readonly PatrolDef[] PatrolDefs =
        {
            new PatrolDef { Id = "patrol1", Road = "west", From = 3, To = 19, Men = 3 },
            new PatrolDef { Id = "patrol2", Road = "west", From = 22, To = 39, Men = 4 },
            new PatrolDef { Id = "patrol3", Road = "center", From = 9, To = 20, Men = 3 },
            new PatrolDef { Id = "patrol4", Road = "east", From = 3, To = 18, Men = 4 },
        };

        public class Patrol { public PatrolDef Def; public Group G; public readonly List<Vector3> Path = new List<Vector3>(); public int I, Dir = 1; public float Pause; }
        public readonly List<Patrol> Patrols = new List<Patrol>();

        /// <summary>The stretch of road a patrol walks (world points on the ground).</summary>
        public static List<Vector3> PatrolPath(PatrolDef d)
        {
            var path = new List<Vector3>();
            foreach (var r in Chapter1Gen.Roads)
            {
                if (r.Id != d.Road) continue;
                int n = r.Pts.Length / 2;
                for (int i = Mathf.Clamp(d.From, 0, n - 1); i <= Mathf.Clamp(d.To, 0, n - 1); i++)
                {
                    float x = Chapter1Gen.WorldX(r.Pts[i * 2]), z = Chapter1Gen.WorldZ(r.Pts[i * 2 + 1]);
                    path.Add(new Vector3(x, Chapter1Land.HeightAt(x, z), z));
                }
            }
            return path;
        }

        /// <summary>Where each patrol sets out from (it comes when a player draws near there).</summary>
        static void MarkPatrols()
        {
            foreach (var d in PatrolDefs) { var p = PatrolPath(d); if (p.Count > 1) Chapter1Places.Marks[d.Id] = p[0]; }
        }

        void SpawnPatrol(PatrolDef d)
        {
            var path = PatrolPath(d);
            if (path.Count < 2) return;
            Vector3 start = path[0], fw = (path[1] - path[0]); fw.y = 0f; fw.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fw);
            var g = Add(d.Id, start, 16f, 9f);
            var pt = new Patrol { Def = d, G = g, I = 1 };
            pt.Path.AddRange(path);
            for (int k = 0; k < d.Men; k++)
            {
                Vector3 at = start - fw * (1.8f * k) + side * (k % 2 == 0 ? 0.6f : -0.6f);
                at = OnGround(at.x, at.z);
                var f = boot.SpawnPersian(at, 1 + k % 2, 30 + k + Patrols.Count * 5);
                f.DisplayName = "Patrulla persa";
                Join(g, f, at, fw);
            }
            g.OnCleared = () => Say("PATRULLA PERSA ABATIDA");
            Patrols.Add(pt);
            Debug.Log($"[CH1] a Persian patrol ({d.Id}): {d.Men} men on the road '{d.Road}', {path.Count} points");
        }

        /// <summary>The patrols walk their road while nobody has roused them (the first leads, the others in file).</summary>
        void WalkPatrols(float dt)
        {
            foreach (var pt in Patrols)
            {
                var g = pt.G;
                if (g.Awake || g.Cleared || !g.Shown) continue;
                Fighter lead = null;
                bool resting = false;
                foreach (var f in g.Foes)
                {
                    if (f == null || !f.IsAlive || !f.isActiveAndEnabled) continue;
                    if (lives.TryGetValue(f, out var L) && L.Back) resting = true; // one still walking back after a fight
                    if (lead == null) lead = f;
                }
                if (lead == null || resting) continue;
                if (pt.Pause > 0f) { pt.Pause -= dt; foreach (var f in g.Foes) if (f != null) f.Move(Vector3.zero); continue; }
                Vector3 target = pt.Path[pt.I];
                Vector3 to = target - lead.transform.position; to.y = 0f;
                if (to.magnitude < 2f)
                {
                    pt.I += pt.Dir;
                    if (pt.I >= pt.Path.Count || pt.I < 0) { pt.Dir = -pt.Dir; pt.I = Mathf.Clamp(pt.I + pt.Dir * 2, 0, pt.Path.Count - 1); pt.Pause = 4f; }
                    continue;
                }
                Vector3 dir = to.normalized, side = Vector3.Cross(Vector3.up, dir);
                lead.WalkMode = true;
                lead.Move(dir); lead.SetFacing(dir);
                int k = 0;
                foreach (var f in g.Foes)
                {
                    if (f == null || !f.IsAlive || !f.isActiveAndEnabled) continue;
                    if (lives.TryGetValue(f, out var L)) { L.Home = f.transform.position; L.Face = f.transform.forward; L.Last = f.transform.position; }
                    if (f == lead) { k++; continue; }
                    Vector3 slot = lead.transform.position - dir * (1.8f * k) + side * (k % 2 == 0 ? 0.6f : -0.6f);
                    Vector3 d = slot - f.transform.position; d.y = 0f;
                    f.WalkMode = d.magnitude < 4f;
                    if (d.magnitude > 0.5f) { f.Move(d.normalized); f.SetFacing(d.magnitude > 1.5f ? d : dir); } else { f.Move(Vector3.zero); f.SetFacing(dir); }
                    k++;
                }
                g.Anchor = lead.transform.position;
            }
        }

        // ------------------------------------------------------------------ the catacombs between the towers
        /// <summary>Bandits hiding in the catacombs: two in the ossuary, three in the dungeon (two at their dice), four in
        /// their den (three by the fire).</summary>
        void CataBandits()
        {
            var M = Chapter1Places.Marks;
            (string id, string anchor, int from, int to, float wake, float near)[] rooms = { ("cata_bones", "cata_b", 0, 2, 9f, 6f), ("cata_jail", "cata_c", 2, 5, 10f, 6f), ("cata_den", "cata_d", 5, 9, 11f, 7f) };
            int n = 0;
            foreach (var r in rooms)
            {
                if (!M.TryGetValue(r.anchor, out var c)) continue;
                var g = Add(r.id, c, r.wake, r.near);
                for (int k = r.from; k < r.to; k++)
                {
                    if (!M.TryGetValue("cb" + k, out var at)) continue;
                    var f = boot.SpawnBandit(at, 30 + k, 2);
                    bool sit = k == 2 || k == 3 || (k >= 5 && k <= 7);
                    Join(g, f, at, sit ? c - at : (k % 2 == 0 ? Vector3.forward : Vector3.left));
                    if (sit) sitters.Add(f);
                    n++;
                }
            }
            // the temple robber with the trident of Poseidon (only while the trident is not back in the world already)
            bool loose = false;
            foreach (var w in FindObjectsByType<Weapon>(FindObjectsSortMode.None)) if (w != null && w.Stats == WeaponLibrary.PoseidonTrident) loose = true;
            var Qt = Chapter1Quests.Instance;
            if (!loose && (Qt == null || !Qt.Has("trident_taken")) && M.TryGetValue("cb_boss", out var bat) && M.TryGetValue("cata_e", out var be))
            {
                var g = Add("cata_boss", be, 9f, 7f);
                TridentChief = boot.SpawnTridentChief(bat); BossStomp.Make(TridentChief);
                Join(g, TridentChief, bat, Vector3.back);
                g.OnCleared = () => Say("DEXIPO HA CAIDO. ALGO BRILLA EN EL SUELO, JUNTO A EL...", 3.5f);
                Debug.Log($"[CH1] the temple robber with the trident: hp {TridentChief.Health.Max:0}");
            }
            StartCoroutine(SitDown());
            Debug.Log($"[CH1] the catacombs: {n} bandits");
        }

        // ------------------------------------------------------------------ the raid on the fishing port
        /// <summary>The Persians raiding the port (12, in pairs apart from each other).</summary>
        public readonly List<Fighter> Raiders = new List<Fighter>();
        public int RaidersDown { get; private set; }
        readonly Dictionary<Fighter, float> strikeT = new Dictionary<Fighter, float>();
        readonly Dictionary<Fighter, Vector3> strikeAt = new Dictionary<Fighter, Vector3>();
        public const int PortPairs = 6;

        void PortRaid()
        {
            var M = Chapter1Places.Marks;
            building = "port_raid"; // no mark of that name: once driven out, they do not come back
            for (int k = 0; k < PortPairs; k++)
            {
                if (!M.TryGetValue("ppa" + k, out var anchor)) continue;
                var g = Add("port" + k, anchor, 13f, 6.5f);
                Vector3 look = M["ppf" + k];
                for (int j = 0; j < 2; j++)
                {
                    Vector3 at = M["pp" + (k * 2 + j)];
                    var f = boot.SpawnPersian(at, 1 + (k + j) % 2, 20 + k * 2 + j);
                    Join(g, f, at, look - at);
                    Raiders.Add(f);
                    strikeAt[f] = look;
                    strikeT[f] = Time.time + 0.6f + k * 0.37f + j * 0.9f;
                }
                g.OnCleared = PortPairDown;
            }
            Debug.Log($"[CH1] the port: {Raiders.Count} Persians in {PortPairs} pairs, breaking in");
        }

        void PortPairDown()
        {
            foreach (var g in Groups) if (g.Id.StartsWith("port") && !g.Cleared) return;
            Chapter1Quests.Instance?.Set("port_free");
            Banner("EL PUERTO PESQUERO ES LIBRE", "LOS PESCADORES SALEN DE SUS CASAS", new Color(1f, 0.8f, 0.25f), 4f);
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.35f);
            Debug.Log("[CH1] the port is free");
        }

        /// <summary>The raiders still at their work: they hack at the doors (and at the stalls, the boats).</summary>
        void Strike()
        {
            foreach (var list in new[] { Raiders, VillageRaiders }) foreach (var f in list)
            {
                if (f == null || !f.IsAlive || !f.isActiveAndEnabled || !lives.TryGetValue(f, out var L) || !L.Idle || L.Back || L.G.Awake) continue;
                if (!strikeT.TryGetValue(f, out float t) || Time.time < t) continue;
                strikeT[f] = Time.time + Random.Range(1.4f, 2.8f);
                Vector3 to = strikeAt[f] - f.transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f) f.SetFacing(to);
                f.TryAttack(Random.value < 0.25f ? AttackType.Heavy : AttackType.Light);
            }
        }

        /// <summary>The ones by a fire sit down once they stand on the ground.</summary>
        IEnumerator SitDown()
        {
            for (int tries = 0; tries < 40; tries++)
            {
                bool all = true;
                foreach (var f in sitters)
                    if (f != null && f.IsAlive && f.isActiveAndEnabled && !f.InActivity && !AwakeOf(f)) { if (!f.TryActivity(Fighter.ActSitGround)) all = false; }
                if (all) yield break;
                yield return new WaitForSeconds(0.1f);
            }
        }

        bool AwakeOf(Fighter f) { foreach (var g in Groups) if (g.Foes.Contains(f)) return g.Awake; return false; }

        // ------------------------------------------------------------------ waking
        public void Wake(Group g)
        {
            if (g.Awake) return;
            g.Awake = true;
            foreach (var f in g.Foes)
            {
                if (f == null || !f.IsAlive) continue;
                if (f.InActivity) f.StopActivity();
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) { ai.OnlyTarget = Online || g.Raid || SplitScreen.Second != null ? null : player; ai.enabled = true; } // raiders: the carter as much as the players
                var gh = f.GetComponent<Ghost>();
                if (gh != null) gh.Rouse(true);
                f.WalkMode = false; // a patrol walked: it runs to fight
                if (lives.TryGetValue(f, out var L)) { L.Back = false; L.Idle = false; L.Best = 1e9f; L.NoGain = 0f; }
                hp[f] = f.Health.Current; // the blow that woke it is counted
            }
            Debug.Log($"[CH1] {g.Id} wakes ({g.Foes.Count})");
        }

        void Calm(Group g)
        {
            g.Awake = false;
            foreach (var f in g.Foes)
            {
                if (f == null || !f.IsAlive) continue;
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) ai.enabled = false;
                f.Move(Vector3.zero); f.SetBlock(false);
                var gh = f.GetComponent<Ghost>();
                if (gh != null) gh.Rouse(false);
                hp[f] = f.Health.Current;
            }
            Debug.Log($"[CH1] {g.Id} calms down");
        }

        void OnDied(Fighter f)
        {
            if (f == player) return;
            if (Raiders.Contains(f)) { RaidersDown++; if (RaidersDown < Raiders.Count) Say("PERSAS ABATIDOS EN EL PUERTO: " + RaidersDown + " / " + Raiders.Count, 2.2f); }
            if (VillageRaiders.Contains(f)) { VillageDown++; if (VillageDown < VillageRaiders.Count) Say("PERSAS ABATIDOS EN LA ALDEA: " + VillageDown + " / " + VillageRaiders.Count, 2.2f); }
            if (f.TeamId != player.TeamId && !Players().Contains(f) && (Chapter1Things.Instance == null || !Chapter1Things.Instance.Folk.Contains(f)))
            {
                string site = null;
                if (lives.TryGetValue(f, out var L)) site = L.G.Site;
                var d = new Fallen { F = f, At = Chapter1.Clock, Site = site, Pos = f.transform.position };
                fallen.Add(d);
                if (site != null) lastDeath[site] = d.At;
                StartCoroutine(ArmsOf(d));
            }
            foreach (var g in Groups)
            {
                if (!g.Foes.Contains(f) || g.Cleared) continue;
                bool all = true;
                foreach (var e in g.Foes) if (e != null && e.IsAlive) all = false;
                if (all) { g.Cleared = true; Debug.Log($"[CH1] {g.Id} cleared"); g.OnCleared?.Invoke(); }
            }
        }

        // ------------------------------------------------------------------ the fort under the ruins: the way in breaks
        float shutSaid;
        bool collapseShown, slabDown;
        public static bool Collapsed => Chapter1Quests.Instance != null && Chapter1Quests.Instance.Has("crypt_collapsed");

        /// <summary>Where a point is in the fort's own frame (its first room at the origin, the way on to +z).</summary>
        static Vector3 InFort(Vector3 p) { var M = Chapter1Places.Marks; return M.TryGetValue("crypt_origin", out var o) ? p - o : new Vector3(0f, 1e4f, -1e4f); }

        /// <summary>Fallen at <paramref name="at"/>: inside the fort under the ruins once its way in has broken, he comes
        /// back just inside the fallen stones (no way out of it but forward); else null.</summary>
        public Vector3? TrappedSpot(Vector3 at)
        {
            if (!Collapsed || Inside != "crypt") return null;
            Vector3 r = InFort(at);
            if (Mathf.Abs(r.y) > 30f || r.z < -5f || r.z > 200f || r.x < -30f || r.x > 80f) return null;
            return Chapter1Places.Marks["crypt_origin"] + new Vector3(0f, 0.25f, 19.5f);
        }

        /// <summary>Host: once every player is down in the fort and past its first room, the way in falls behind them.</summary>
        void WatchCollapse()
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null || Collapsed) return;
            int n = 0;
            foreach (var f in Players())
            {
                if (f == null || !f.IsAlive) continue;
                Vector3 r = InFort(f.transform.position);
                if (!(Mathf.Abs(r.y) < 30f && r.z > 18f && r.z < 200f && r.x > -30f && r.x < 80f)) return;
                n++;
            }
            if (n == 0) return;
            Q.Set("crypt_collapsed");
            Debug.Log($"[CH1] the way into the fort falls behind the {n} players");
        }

        /// <summary>Every game: the fallen stones where the fact says, the rumble for those down there; the slab behind
        /// the tomb sinks once its lord has fallen.</summary>
        void ShowCollapse()
        {
            var Q = Chapter1Quests.Instance; if (Q == null) return;
            if (!collapseShown && Collapsed)
            {
                collapseShown = true;
                if (Chapter1Places.CryptRubbleIn != null) Chapter1Places.CryptRubbleIn.SetActive(true);
                if (Chapter1Places.CryptRubbleOut != null) Chapter1Places.CryptRubbleOut.SetActive(true);
                Vector3 r = InFort(player.transform.position);
                if (Mathf.Abs(r.x) < 3f && r.z > 12f && r.z < 17.5f && Mathf.Abs(r.y) < 30f) Chapter1Director.Put(player, player.transform.position + Vector3.forward * (19f - r.z));
                if (Inside == "crypt") StartCoroutine(Quake());
            }
            if (!slabDown && Q.Has("lord_down") && Chapter1Places.CryptSlab != null) { slabDown = true; StartCoroutine(Slab()); }
        }

        IEnumerator Quake()
        {
            Gladiator.Audio.AudioManager.Flat2D("gate_crash", 0.9f);
            hud?.ShowBanner("¡EL TECHO SE DERRUMBA!", "LA ENTRADA HA QUEDADO SEPULTADA: TENDREIS QUE BUSCAR OTRA SALIDA", new Color(0.9f, 0.7f, 0.5f));
            StartCoroutine(BannerOff(4.5f));
            yield return Fade(0.7f, 0.12f);
            yield return Fade(0.15f, 0.35f);
            Gladiator.Audio.AudioManager.Flat2D("gate_crash", 0.6f);
            yield return Fade(0.5f, 0.15f);
            yield return Fade(0f, 0.6f);
        }

        IEnumerator Slab()
        {
            var s = Chapter1Places.CryptSlab;
            if (Inside == "crypt") { Gladiator.Audio.AudioManager.Flat2D("gate_crash", 0.45f); Say("TRAS LA TUMBA, UNA LOSA SE HUNDE EN EL SUELO: HAY UN CAMINO MAS ALLA", 4f); }
            Vector3 a = s.position, b = a + Vector3.down * 5.1f;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 3f) { s.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, k)); yield return null; }
            s.position = b;
            if (Chapter1Places.CryptSlabCol != null) Chapter1Places.CryptSlabCol.enabled = false;
            Debug.Log("[CH1] the slab behind the tomb is down");
        }

        /// <summary>The ghosts of the deep fort: three in the hall of pillars, two in the barracks.</summary>
        void DeepGhosts()
        {
            var M = Chapter1Places.Marks;
            (string id, string anchor, int from, int to)[] rooms = { ("crypt_hall2", "crypt_hall2", 0, 3), ("crypt_barracks", "crypt_deep_in", 3, 5) };
            foreach (var r in rooms)
            {
                if (!M.TryGetValue(r.anchor, out var c)) continue;
                var g = Add(r.id, c, 12f, 7f);
                g.Ghost = true;
                for (int k = r.from; k < r.to; k++)
                {
                    if (!M.TryGetValue("cg" + k, out var at)) continue;
                    var f = boot.SpawnGreekFoe(at, k + 9, 3);
                    f.DisplayName = "Espectro de la guarnicion";
                    Join(g, f, at, c - at);
                    Ghost.Make(f, at, false);
                }
            }
            Debug.Log("[CH1] the deep fort: 5 ghosts of its garrison");
        }

        /// <summary>The old mine's galleries: a miner's ghost in each of its far dead ends (each wakes when one comes close).</summary>
        void MineSpectres()
        {
            var M = Chapter1Places.Marks;
            int n = 0;
            for (int k = 0; k < 12; k++)
            {
                if (!M.TryGetValue("mghost" + k, out var at)) continue;
                var g = Add("mghost" + k, at, 8f, 5.5f);
                g.Ghost = true;
                var f = boot.SpawnGreekFoe(at, k + 31, 2);
                f.DisplayName = "Espectro de minero";
                Join(g, f, at, Vector3.back);
                Ghost.Make(f, at, false);
                n++;
            }
            Debug.Log($"[CH1] the old mine: {n} miners' ghosts in its galleries");
        }

        IEnumerator BannerOff(float s) { yield return new WaitForSeconds(s); hud?.HideBanner(); }

        /// <summary>What a fallen one dropped (found once it lies still): it goes with the body.</summary>
        IEnumerator ArmsOf(Fallen d)
        {
            yield return new WaitForSeconds(2f);
            if (d.F == null) yield break;
            d.Pos = d.F.transform.position;
            foreach (var w in Weapon.GroundWeapons) if (w != null && w.OnGround && (w.transform.position - d.Pos).magnitude < 4f) d.Arms.Add(w);
        }

        /// <summary>The body, its blood and the arms left by it go (24 hours after it fell, or when its place fills again).</summary>
        void Bury(Fallen d)
        {
            foreach (var w in d.Arms) if (w != null && w.OnGround && !w.Relic) Destroy(w.gameObject);
            var pools = new List<BloodPool>();
            foreach (var b in BloodPool.Live) if (b != null && b.Body == d.F) pools.Add(b);
            foreach (var b in pools) Destroy(b.gameObject);
            if (d.F != null) { lives.Remove(d.F); hp.Remove(d.F); sitters.Remove(d.F); Destroy(d.F.gameObject); }
        }

        /// <summary>Each 1/4 s: the fallen that lay there 24 hours go; a place whose 24 hours are over fills again at
        /// 8 in the morning (host), when nobody is within 200 m of it.</summary>
        void Seasons()
        {
            float now = Chapter1.Clock;
            // the arms of the enemies (also what a disarmed one let fall): 24 hours on the ground, then gone
            foreach (var f in lives.Keys)
                if (f != null) foreach (var w in new[] { f.CurrentWeapon, f.OffWeapon }) if (w != null && !w.Relic && w.GetComponent<FoeArm>() == null) w.gameObject.AddComponent<FoeArm>();
            FoeArm.Sweep(now, FallenHours);
            for (int i = fallen.Count - 1; i >= 0; i--)
                if (fallen[i].F == null || now - fallen[i].At >= FallenHours) { Bury(fallen[i]); fallen.RemoveAt(i); }
            if (!Host) return;
            foreach (var site in new List<string>(lastDeath.Keys))
            {
                float due = lastDeath[site] + FallenHours, day = Mathf.Floor(due / 24f), at8 = day * 24f + 8f;
                if (due > at8) at8 += 24f;
                if (now < at8) continue;
                bool fighting = false;
                foreach (var g in Groups) if (g.Site == site && g.Awake && !g.Cleared) fighting = true;
                if (fighting || !Chapter1Places.Marks.TryGetValue(site, out var at)) continue;
                bool under = site.EndsWith("_in");
                if (Nearest(at, !under) < 200f || (under && Nearest(new Vector3(at.x, Chapter1Land.HeightAt(at.x, at.z), at.z), true) < 200f)) continue;
                Refill(site);
            }
        }

        /// <summary>The place as it was: everybody of it gone (the living and the dead), its enemies come again when a
        /// player draws near.</summary>
        void Refill(string site)
        {
            var gone = new List<Fighter>();
            foreach (var g in Groups) if (g.Site == site) foreach (var f in g.Foes) if (f != null) gone.Add(f);
            Gladiator.Net.NetArena.Instance?.RemoveBots(gone);
            for (int i = fallen.Count - 1; i >= 0; i--) if (fallen[i].Site == site) { Bury(fallen[i]); fallen.RemoveAt(i); }
            foreach (var f in gone) if (f != null) { lives.Remove(f); hp.Remove(f); sitters.Remove(f); Destroy(f.gameObject); }
            Groups.RemoveAll(g => g.Site == site);
            Patrols.RemoveAll(p => p.G.Site == site);
            sites.Remove(site);
            lastDeath.Remove(site);
            if (site == "bandits") { if (banditRoutine != null) StopCoroutine(banditRoutine); banditRoutine = null; Waves = 0; Chief = null; }
            if (site == "pfort") { fortAlarm = false; FortCalled = false; FortLord = null; }
            if (site == "cave_in") Alpha = null;
            if (site == "crypt_in") Lord = null;
            Revived++;
            Debug.Log($"[CH1] {site} fills again at {Journey.Clock(Chapter1.Hour)} of day {Chapter1.Day}");
        }

        // ------------------------------------------------------------------ the leash
        /// <summary>The awake: they fight while a player is within reach of their post; else they walk back.</summary>
        void Tend(Group g, float dt)
        {
            bool busy = false;
            foreach (var f in g.Foes)
            {
                if (f == null || !f.IsAlive || !lives.TryGetValue(f, out var L)) continue;
                var ai = f.GetComponent<EnemyAI>();
                float toPlayer = Nearest(f.transform.position);
                bool hurt = hp.TryGetValue(f, out float h0) && f.Health.Current < h0 - 0.01f;
                if (L.Back || L.Idle)
                {
                    // a player close by again, or a blow: back to the fight
                    if ((!g.Neutral && toPlayer < (g.NearRange > 0f && g.NearRange < 6f ? g.NearRange : Mathf.Max(10f, g.NearRange)) && Nearest(L.Home) < Leash * 0.8f) || hurt)
                    {
                        L.Back = false; L.Idle = false; L.Best = 1e9f; L.NoGain = 0f;
                        hp[f] = f.Health.Current;
                        if (ai != null) ai.enabled = true;
                        var gh0 = f.GetComponent<Ghost>(); if (gh0 != null) gh0.Rouse(true);
                        busy = true;
                    }
                    else if (L.Back) busy = true;
                    continue;
                }
                busy = true;
                if (toPlayer < L.Best - 0.5f) { L.Best = toPlayer; L.NoGain = 0f; } else L.NoGain += dt;
                float fromHome = (f.transform.position - L.Home).magnitude;
                bool cannot = toPlayer > 5f && L.NoGain > 10f;
                if (fromHome > Leash || (!L.G.Raid && Nearest(L.Home) > Leash) || cannot) GoBack(f, L, ai); // (raiders keep at the cart, seen or not)
            }
            if (!busy)
            {
                g.Awake = false;
                g.CalmUntil = Time.time + 8f;
                Debug.Log($"[CH1] {g.Id}: back at their posts");
            }
        }

        void GoBack(Fighter f, Life L, EnemyAI ai)
        {
            if (ai != null) ai.enabled = false;
            f.SetBlock(false);
            f.Move(Vector3.zero);
            L.Stuck = 0f; L.Last = f.transform.position;
            hp[f] = f.Health.Current; // from here a new blow wakes it again
            Returned++;
            var gh = f.GetComponent<Ghost>();
            if (gh != null) gh.Rouse(false);
            if (gh != null && gh.Wanders) { L.Idle = true; return; } // a ghost of the ruins drifts back among its stones by itself
            L.Back = true;
            Debug.Log($"[CH1] {f.DisplayName} gives up and goes back to its post ({(f.transform.position - L.Home).magnitude:0} m)");
        }

        /// <summary>Every frame: the ones going back walk to their posts, their wounds closing as they go; at the post
        /// they stop (and sit down again by their fire).</summary>
        void WalkBack(float dt)
        {
            foreach (var kv in lives)
            {
                var f = kv.Key; var L = kv.Value;
                if (f == null || !f.IsAlive || !f.isActiveAndEnabled) continue;
                // the wounds close (what is healed counts as no blow: a blow is still seen)
                if ((L.Back || L.Idle) && f.Health.Current < f.Health.Max) { float before = f.Health.Current; f.Health.Heal(f.Health.Max * 0.05f * dt); if (hp.ContainsKey(f)) hp[f] += f.Health.Current - before; }
                if (!L.Back) continue;
                Vector3 d = L.Home - f.transform.position; d.y = 0f;
                if (d.magnitude < 1.2f)
                {
                    L.Back = false; L.Idle = true;
                    f.Move(Vector3.zero);
                    if (L.Face.sqrMagnitude > 0.01f) f.SetFacing(L.Face);
                    if (sitters.Contains(f)) f.TryActivity(Fighter.ActSitGround);
                    continue;
                }
                f.Move(d.normalized); f.SetFacing(d);
                Vector3 m = f.transform.position - L.Last; m.y = 0f;
                if (m.magnitude < 0.6f * dt) L.Stuck += dt; else L.Stuck = 0f;
                L.Last = f.transform.position;
                if (L.Stuck > 6f && Nearest(f.transform.position) > 50f) { Set(f, L.Home, L.Face); L.Stuck = 0f; }
            }
        }

        void Update()
        {
            if (player == null || boot == null || Chapter1Crossings.Busy) return;
            Vector3 p = player.transform.position;
            Doors(p);
            ShowCollapse();
            if (Host) { WalkBack(Time.deltaTime); WalkPatrols(Time.deltaTime); }
            if ((think -= Time.deltaTime) > 0f) return;
            think = 0.25f;
            Seasons();
            if (!Host) { Bars(p); return; } // the host's game runs them
            var M = Chapter1Places.Marks;
            Site("ruins", SpawnRange, Ghosts);
            Site("bandits", SpawnRange, Bandits);
            Site("pfort", SpawnRange, PersianFort);
            FortTick();
            BandTick(Time.deltaTime);
            foreach (var pl in Chapter1Gen.Places)
            {
                string id = pl.Id;
                if (id.StartsWith("pcamp")) Site(id, SpawnRange - 15f, () => Persians(id));
                else if (id.StartsWith("bcamp")) Site(id, SpawnRange - 15f, () => SmallBandits(id));
                else if (id.StartsWith("mcamp")) Site(id, SpawnRange - 15f, () => Mercs(id, M[id], id == "mcamp2" || id == "mcamp4" ? 4 : 3));
            }
            for (int i = 0; i < WolfPackCount; i++) { int w = i; Site("wolves" + w, SpawnRange - 15f, () => WolfPack(w)); }
            for (int i = 0; i < Chapter1Gen.BearDens.Length / 2; i++) { string b = "bear" + i; Site(b, SpawnRange - 25f, () => Beast(b, BeastBody.Kind.Bear, 1)); }
            for (int i = 0; i < Chapter1Gen.BoarSpots.Length / 2; i++) { string b = "boar" + i; int n = i % 3 == 0 ? 2 : 1; Site(b, SpawnRange - 25f, () => Beast(b, BeastBody.Kind.Boar, n)); }
            for (int i = 0; i < Chapter1Gen.Skirmishes.Length / 2; i++) { int s = i; Site("skirm" + s, SpawnRange - 25f, () => SpawnSkirmish(s)); }
            Skirmishes_Tick();
            Site("tgate", SpawnRange, () => Thebans("tgate"));
            for (int i = 0; i < Chapter1Gen.WallTowers.Length / 2; i++) { string t = "wtower" + i; Site(t, SpawnRange - 25f, () => Thebans(t)); }
            if (Chapter1Quests.Instance == null || !Chapter1Quests.Instance.Has("village_free")) Site("village", SpawnRange, VillageRaid);
            if (Chapter1Village.Rebuilt && M.TryGetValue("refugees", out var rf)) Site("refugees", SpawnRange, () => Mercs("refugees", rf + new Vector3(8f, 0f, 6f), 5));
            foreach (var pd in PatrolDefs) Site(pd.Id, SpawnRange, () => SpawnPatrol(pd));
            if (Chapter1Quests.Instance == null || !Chapter1Quests.Instance.Has("port_free")) Site("port", SpawnRange, PortRaid);
            Strike();
            Site("cave_in", 90f, Wolves, false);
            Site("crypt_in", 90f, CryptGuards, false);
            Site("cata_in", 95f, CataBandits, false);
            Site("crypt_deep_in", 90f, DeepGhosts, false);
            Site("mine_in", 95f, MineSpectres, false);
            WatchCollapse();
            // online: the others' copies of them, and the ground under them where the other players are
            if (fresh.Count > 0) { Gladiator.Net.NetArena.Instance?.AddBots(new List<Fighter>(fresh)); fresh.Clear(); }
            if ((Online || SplitScreen.Second != null) && (othersT -= 0.25f) <= 0f && Chapter1Land.Instance != null)
            {
                othersT = 1f;
                Chapter1Land.Instance.Others.Clear();
                foreach (var f in Players()) if (f != null && f != player) Chapter1Land.Instance.Others.Add(f.transform);
            }
            foreach (var g in Groups)
            {
                float near = Nearest(g.Anchor);
                bool show = near < (g.Shown ? HideRange : HideRange - 25f);
                if (show != g.Shown)
                {
                    g.Shown = show;
                    foreach (var f in g.Foes) if (f != null && (f.IsAlive || !g.Ghost)) f.gameObject.SetActive(show);
                    if (show && !g.Awake) StartCoroutine(SitDown());
                }
                if (!show || g.Cleared) continue;
                if (!g.Awake)
                {
                    bool close = Time.time >= g.CalmUntil;
                    bool wake = close && !g.Neutral && g.WakeRange > 0f && near < g.WakeRange;
                    foreach (var f in g.Foes)
                    {
                        if (f == null) continue;
                        if (!f.IsAlive || (hp.TryGetValue(f, out float h0) && f.Health.Current < h0 - 0.01f)) wake = true;
                        if (close && !g.Neutral && g.NearRange > 0f && f.IsAlive && Nearest(f.transform.position) < g.NearRange) wake = true;
                    }
                    if (wake && near < 1e8f)
                    {
                        Wake(g);
                        // struck, a ghost calls the ones near it
                        if (g.Ghost && g.Id.StartsWith("ghost"))
                            foreach (var o in Groups)
                                if (o != g && !o.Awake && o.Id.StartsWith("ghost") && o.Foes.Count > 0 && o.Foes[0] != null && o.Foes[0].IsAlive && g.Foes[0] != null
                                    && (o.Foes[0].transform.position - g.Foes[0].transform.position).magnitude < 16f) Wake(o);
                    }
                }
                else Tend(g, 0.25f);
            }
            Bars(p);
        }

        /// <summary>The enemies of a place come when a player draws near it (flat: the places in the open; else the
        /// cave and the crypt, far under them).</summary>
        void Site(string id, float range, System.Action spawn, bool flat = true)
        {
            if (sites.Contains(id) || !Chapter1Places.Marks.TryGetValue(id, out var at) || Nearest(at, flat) > range) return;
            if (flat) foreach (var f in Players()) if (f != null && f.IsAlive && Flat(f.transform.position, at) <= range && f.transform.position.y < Chapter1Places.Under + 100f) return; // not from under the ground
            sites.Add(id);
            building = id;
            spawn();
        }

        // the health bars of the ones fighting the player close by
        readonly List<Fighter> shown = new List<Fighter>();
        void Bars(Vector3 p)
        {
            var now = new List<Fighter>();
            if (!Host)
            {
                var na = Gladiator.Net.NetArena.Instance;
                if (na != null) foreach (var f in na.Rivals) if (f != null && f.IsAlive && (f.transform.position - p).magnitude < 26f) now.Add(f);
            }
            else foreach (var g in Groups)
                if (g.Awake && g.Shown)
                    foreach (var f in g.Foes)
                        if (f != null && f.IsAlive && f.isActiveAndEnabled && (f.transform.position - p).magnitude < (f == Chief || f == Alpha || f == Lord ? 45f : 26f)) now.Add(f);
            float Key(Fighter f) => (f == Chief || f == Alpha || f == Lord ? -1e6f : 0f) + (f.transform.position - p).sqrMagnitude;
            now.Sort((a, b) => Key(a).CompareTo(Key(b)));
            if (now.Count > 5) now.RemoveRange(5, now.Count - 5);
            bool same = now.Count == shown.Count && now.TrueForAll(shown.Contains); // the same ones (in whatever order): the bars stay
            if (same || hud == null) return;
            shown.Clear(); shown.AddRange(now);
            hud.ResetEnemies(now);
        }

        // ------------------------------------------------------------------ the doors down
        void Doors(Vector3 p)
        {
            if (travelling || !player.IsAlive) return;
            if ((cool -= Time.deltaTime) > 0f) return;
            foreach (var d in doors)
            {
                bool outside = Inside == null && (Flat(p, d.Out) < 1.7f || d.Wide > 0f && InMouth(d, p)) && Mathf.Abs(p.y - player.RideLift - d.Out.y) < 2.6f;
                bool within = Inside == d.Id && Flat(p, d.In) < 1.6f && Mathf.Abs(p.y - d.In.y) < 2.6f;
                if (d.Collapsible && Collapsed) { if (outside && Time.time > shutSaid) { shutSaid = Time.time + 4f; hud?.ShowMessage("LA ENTRADA SE HA DERRUMBADO: LAS PIEDRAS LA TAPAN", 2.5f); } continue; }
                if (outside && player.Mounted != null) { if (!horseSaid) { horseSaid = true; hud?.ShowMessage("BAJA DEL CABALLO PARA ENTRAR", 2.5f); } continue; }
                if (outside || within) { StartCoroutine(Go(d, outside)); return; }
            }
            horseSaid = horseSaid && Inside == null && doors.Exists(d => Flat(p, d.Out) < 6f);
            // fell out of the cave somehow: back to its way in
            if (Inside != null && p.y < Chapter1Places.Under - 25f)
                foreach (var d in doors) if (d.Id == Inside) Chapter1Director.Put(player, d.InStand);
        }

        /// <summary>Within a broad mouth: across it, from a step before it to the back of its dark.</summary>
        static bool InMouth(Door d, Vector3 p)
        {
            Vector3 inw = d.Out - d.OutStand; inw.y = 0f; if (inw.sqrMagnitude < 1e-4f) return false; inw.Normalize();
            Vector3 v = p - d.Out; v.y = 0f;
            float along = Vector3.Dot(v, inw), across = Mathf.Abs(Vector3.Dot(v, Vector3.Cross(Vector3.up, inw)));
            return along > -0.8f && along < 4.5f && across < d.Wide;
        }

        public IEnumerator FadeTo(float to, float time) => Fade(to, time);

        /// <summary>The enemies standing within <paramref name="range"/> of <paramref name="p"/> (the host knows its groups;
        /// a companion's game knows the copies the host sends it).</summary>
        public void Hostiles(Vector3 p, float range, List<Vector3> into)
        {
            float r2 = range * range;
            if (Host)
            {
                foreach (var g in Groups)
                    foreach (var f in g.Foes)
                        if (f != null && f.IsAlive && f.gameObject.activeInHierarchy && (f.transform.position - p).sqrMagnitude < r2) into.Add(f.transform.position);
                return;
            }
            var na = Gladiator.Net.NetArena.Instance;
            if (na != null) foreach (var f in na.Rivals) if (f != null && f.IsAlive && (f.transform.position - p).sqrMagnitude < r2) into.Add(f.transform.position);
        }

        /// <summary>An enemy awake and close to <paramref name="p"/>: no resting now.</summary>
        public bool Threat(Vector3 p)
        {
            if (Host)
            {
                foreach (var g in Groups)
                    if (g.Awake)
                        foreach (var f in g.Foes)
                            if (f != null && f.IsAlive && lives.TryGetValue(f, out var L) && !L.Idle && (f.transform.position - p).magnitude < 35f) return true;
                return false;
            }
            var na = Gladiator.Net.NetArena.Instance;
            if (na != null) foreach (var f in na.Rivals) if (f != null && f.IsAlive && (f.transform.position - p).magnitude < 20f) return true;
            return false;
        }

        /// <summary>Under the ground (the cave, the crypt) or out in the open again, without going through a door (a
        /// player who comes back to a resting place below).</summary>
        public void SetUnder(Vector3 at)
        {
            string id = null;
            if (at.y < Chapter1Places.Under + 100f)
            {
                float best = 1e9f;
                foreach (var d in doors) { float k = Flat(at, d.InStand); if (k < best) { best = k; id = d.Id; } }
            }
            if (id == Inside) return;
            if (id != null && Inside == null) { amb0 = RenderSettings.ambientLight; RenderSettings.ambientLight = amb0 * 0.35f; DayNightCycle.Underground = true; RenderSettings.fogStartDistance = 3f; RenderSettings.fogEndDistance = 36f; }
            else if (id == null) { RenderSettings.ambientLight = amb0; DayNightCycle.Underground = false; }
            Inside = id;
            DayNightCycle.Refresh();
        }
        Image fade;
        IEnumerator Fade(float to, float time)
        {
            if (fade == null)
            {
                var cv = new GameObject("Ch1Fade").AddComponent<Canvas>();
                cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 900;
                fade = new GameObject("Black").AddComponent<Image>();
                fade.transform.SetParent(cv.transform, false);
                fade.rectTransform.anchorMin = Vector2.zero; fade.rectTransform.anchorMax = Vector2.one;
                fade.rectTransform.offsetMin = fade.rectTransform.offsetMax = Vector2.zero;
                fade.raycastTarget = false;
                fade.color = new Color(0f, 0f, 0f, 0f);
            }
            float from = fade.color.a;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime) { fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time)); yield return null; }
            fade.color = new Color(0f, 0f, 0f, to);
        }

        IEnumerator Go(Door d, bool down)
        {
            travelling = true;
            player.Move(Vector3.zero);
            yield return Fade(1f, 0.3f);
            if (down)
            {
                Inside = d.Id;
                amb0 = RenderSettings.ambientLight;
                RenderSettings.ambientLight = amb0 * 0.35f;
                DayNightCycle.Underground = true;
                RenderSettings.fogStartDistance = 3f; RenderSettings.fogEndDistance = 36f;
                Chapter1Director.Put(player, d.InStand);
                player.SetFacing(Vector3.forward);
            }
            else
            {
                Inside = null;
                RenderSettings.ambientLight = amb0;
                DayNightCycle.Underground = false;
                Chapter1Director.Put(player, d.OutStand);
                player.SetFacing(Vector3.back);
            }
            DayNightCycle.Refresh();
            if (cam == null) cam = FindAnyObjectByType<ArenaCamera>();
            if (cam != null) cam.SnapToTarget();
            Debug.Log($"[CH1] {(down ? "down into" : "up out of")} {d.Id} at {player.transform.position}");
            yield return new WaitForSecondsRealtime(0.25f);
            if (down) hud?.ShowMessage(d.Name, 2.5f);
            yield return Fade(0f, 0.4f);
            cool = 1.2f;
            travelling = false;
        }
    }

    /// <summary>A ghost: the same body as the living, seen through (pale and blue). The ones of the ruins drift about
    /// among the stones while nobody troubles them; when they fall they fade away.</summary>
    public class Ghost : MonoBehaviour
    {
        public static readonly Color Pale = new Color(0.62f, 0.82f, 1f, 0.38f), LordTint = new Color(0.78f, 0.88f, 1f, 0.62f);
        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
        Color tint = Pale;
        Material mat;
        Fighter f;
        Vector3 home, goal;
        bool wander, roused;
        float paint, wait, toGoal, speed0, gone = -1f;

        public static void Make(Fighter f, Vector3 home, bool wander, Color? tint = null)
        {
            var g = f.gameObject.AddComponent<Ghost>();
            g.home = home; g.goal = home; g.wander = wander;
            if (tint.HasValue) g.tint = tint.Value;
            // (its arms fall from it when it falls, to be picked up: it is the body that fades, not what it held)
            f.BloodColor = new Color(0.45f, 0.72f, 1f); // a ghost bleeds pale blue
            // its arms are of the dead too: taken out of the ruins, they fade away
            foreach (var w in new[] { f.CurrentWeapon, f.OffWeapon }) if (w != null && w.GetComponent<SpectralWeapon>() == null) w.gameObject.AddComponent<SpectralWeapon>();
        }

        Material Mat()
        {
            if (mat != null) return mat;
            if (mats.TryGetValue(tint, out mat) && mat != null) return mat;
            var sh = Shader.Find("Gladiator/PS2_Glass");
            mat = sh != null ? new Material(sh) { name = "PS2_ghost" } : PS2Materials.Flat(new Color(tint.r, tint.g, tint.b));
            if (sh != null) mat.SetColor("_BaseColor", tint);
            mats[tint] = mat;
            return mat;
        }

        void Start()
        {
            f = GetComponent<Fighter>();
            speed0 = f.MoveSpeed;
            if (wander) f.MoveSpeed = speed0 * 0.28f;
            Paint();
        }

        void Paint()
        {
            var m = Mat();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                var ms = r.sharedMaterials;
                bool same = true;
                for (int i = 0; i < ms.Length; i++) if (ms[i] != m) { ms[i] = m; same = false; }
                if (!same) r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public bool Wanders => wander;

        /// <summary>Struck (on), or let be again (off).</summary>
        public void Rouse(bool on)
        {
            roused = on;
            if (f == null) return;
            f.MoveSpeed = on || !wander ? speed0 : speed0 * 0.28f;
            if (!on) { goal = transform.position; wait = 1f; }
        }

        void Update()
        {
            if (f == null) return;
            float dt = Time.deltaTime;
            if ((paint -= dt) <= 0f) { paint = 0.4f; Paint(); }
            if (!f.IsAlive)
            {
                // it does not lie there: it fades
                if (gone < 0f) gone = Time.time + 2.2f;
                else if (Time.time > gone) gameObject.SetActive(false);
                return;
            }
            if (roused || !wander || f.InActivity) return;
            Vector3 d = goal - transform.position; d.y = 0f;
            if (wait > 0f) { wait -= dt; f.Move(Vector3.zero); return; }
            toGoal += dt;
            if (d.magnitude < 0.8f || toGoal > 9f)
            {
                toGoal = 0f; wait = Random.Range(2f, 6f);
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(2f, 11f);
                goal = home + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                f.Move(Vector3.zero);
                return;
            }
            f.Move(d.normalized); f.SetFacing(d);
        }
    }

    /// <summary>A weapon of the dead (dropped by a ghost of the ruins): it can be used among the ruins and in the crypt
    /// under them, but carried out of the ruins' wall it fades away.</summary>
    public class SpectralWeapon : MonoBehaviour
    {
        public const float Reach = 72f;
        Weapon w;
        float check;
        static GameHUD hud;

        void Start() { w = GetComponent<Weapon>(); }

        void Update()
        {
            if ((check -= Time.deltaTime) > 0f || w == null) return;
            check = 0.5f;
            if (!Chapter1Places.Marks.TryGetValue("ruins", out var ruins)) return;
            var holder = w.Holder;
            if (holder != null && holder.GetComponent<Ghost>() != null) return; // in its own dead hand
            if (transform.position.y < Chapter1Places.Under + 60f) return;      // anywhere in the fort under the ground
            Vector3 d = transform.position - ruins; d.y = 0f;
            if (d.magnitude < Reach) return;
            if (hud == null) hud = FindAnyObjectByType<GameHUD>();
            if (holder != null)
            {
                if (holder.GetComponent<PlayerController>() != null) hud?.ShowMessage("EL ARMA DEL ESPECTRO SE DESVANECE EN TUS MANOS", 3f);
                Debug.Log($"[CH1] a ghost's {w.Stats.Name} fades in {holder.DisplayName}'s hands, {d.magnitude:0} m from the ruins");
                holder.ForgetWeapon(w);
            }
            else Destroy(gameObject);
        }
    }

    /// <summary>A weapon an enemy carried: once it lies on the ground (its owner fell or was disarmed) it stays there
    /// 24 hours of the day, then it is gone, unless somebody picked it up.</summary>
    public class FoeArm : MonoBehaviour
    {
        static readonly List<FoeArm> all = new List<FoeArm>();
        Weapon w;
        float since = -1f;
        void Awake() { w = GetComponent<Weapon>(); all.Add(this); }
        void OnDestroy() { all.Remove(this); }

        public static void Sweep(float now, float hours)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var a = all[i];
                if (a == null || a.w == null) continue;
                if (a.w.Holder != null)
                {
                    if (a.w.Holder.GetComponent<PlayerController>() != null || Players(a.w.Holder)) { all.RemoveAt(i); Destroy(a); continue; } // the player's now
                    a.since = -1f;
                    continue;
                }
                if (a.since < 0f) a.since = now;
                else if (now - a.since >= hours) Destroy(a.gameObject);
            }
        }
        static bool Players(Fighter f) => f.GetComponent<Gladiator.Net.RemoteFighter>() != null && f.TeamId >= 100;
    }
}
