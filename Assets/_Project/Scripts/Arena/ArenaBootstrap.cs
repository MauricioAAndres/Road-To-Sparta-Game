using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiator.Arena
{
    /// <summary>
    /// Builds the whole Arena scene at runtime from procedural low-poly geometry:
    /// sand floor, stone wall, stepped stands with a vertex-coloured crowd, columns, torches,
    /// sky dome, fog, camera + PS2 output, the gladiators and the HUD.
    /// Everything uses PS2_Lit and 64-128px procedural textures.
    /// </summary>
    public class ArenaBootstrap : MonoBehaviour
    {
        [Header("Shaders (assigned by the scene builder so they're included in builds)")]
        public Shader PS2LitShader;
        public Shader PS2PostShader;

        [Header("Encounter")]
        public EncounterType Encounter = EncounterType.Duel;
        [Tooltip("Take the encounter chosen at the ludus gate (off = use the field above).")]
        public bool UseDayCycleEncounter = true;
        public float ArenaRadius = 14f;
        public int Seed = 0;

        public static readonly Color FogColor = new Color(0.80f, 0.68f, 0.54f);
        public static readonly Color SkyTop = new Color(0.40f, 0.52f, 0.68f);
        static readonly Color AmbientSky = new Color(0.48f, 0.46f, 0.52f);
        static readonly Color AmbientGround = new Color(0.30f, 0.22f, 0.15f);
        const int Segments = 32;
        static readonly string[] OpponentNames = { "Murmillo", "Tracio", "Secutor", "Hoplomachus", "Dimachaerus" };
        static readonly Color[] EnemyTunics = { new Color(0.78f, 0.12f, 0.1f), new Color(0.2f, 0.32f, 0.62f), new Color(0.25f, 0.5f, 0.2f) };

        public Fighter Player { get; private set; }
        public List<Fighter> Enemies { get; } = new List<Fighter>();
        public ArenaManager Manager { get; private set; }
        public Weapon SpareWeapon { get; private set; }
        /// <summary>Weapons lying by the rack at the start (autotest).</summary>
        public List<Weapon> RackWeapons { get; } = new List<Weapon>();
        /// <summary>"Name: weapon + second weapon/shield" per opponent (autotest log).</summary>
        public List<string> EnemyLoadouts { get; } = new List<string>();

        /// <summary>Online arena (MP2): the players fight each other, no AI rivals, no rewards.</summary>
        public bool Online { get; private set; }
        /// <summary>Online co-op (MP3): the players together against AI rivals, which only the host's game runs.</summary>
        public bool OnlineCoop { get; private set; }
        /// <summary>The body each AI rival was built with (the host sends it to the others).</summary>
        public readonly Dictionary<Fighter, Gladiator.Character.CharacterAppearance> BotLooks = new Dictionary<Fighter, Gladiator.Character.CharacterAppearance>();
        /// <summary>Wave sizes are multiplied by this (online co-op: more players, more rivals).</summary>
        public float WaveScale = 1f;
        /// <summary>The campaign's prologue: the pass of Thermopylae instead of the arena, Spartans beside the player.</summary>
        public bool Pass { get; private set; }
        /// <summary>The campaign's chapter I: the long road to Sparta instead of the arena, an escort of hoplites.</summary>
        public bool Road { get; private set; }
        /// <summary>The Spartans fighting in the line with the player (the prologue).</summary>
        public List<Fighter> Allies { get; } = new List<Fighter>();
        /// <summary>Each Spartan's place in the line (they go back to it between waves).</summary>
        public List<Vector3> AllyPosts { get; } = new List<Vector3>();
        /// <summary>Each Spartan's rank in the line (0: the front; the pass has three).</summary>
        public List<int> AllyRanks { get; } = new List<int>();
        /// <summary>The prologue: the last wave of Persians sent into the pass.</summary>
        public int PassWave { get; private set; }
        /// <summary>The waves of this fight (the arena's, or the prologue's Persians).</summary>
        public static int[] WaveSizesNow => Prologue.Active ? Prologue.Waves : WaveSizes;

        /// <summary>
        /// The body a player fights with online: their gladiator in a tunic of their colour; with upgrades their own
        /// armour, without them no armour (everybody equal).
        /// </summary>
        public static (Gladiator.Character.CharacterAppearance look, Gladiator.Character.ArmorSet armor) OnlineLook(
            Gladiator.Character.CharacterAppearance baseLook, Gladiator.Character.ArmorSet armor, int color, bool upgrades)
        {
            var a = JsonUtility.FromJson<Gladiator.Character.CharacterAppearance>(JsonUtility.ToJson(baseLook));
            a.Name = baseLook.Name;
            Color c = Gladiator.Net.NetSession.TeamColors[Mathf.Clamp(color, 0, Gladiator.Net.NetSession.TeamColors.Length - 1)];
            a.ClothOverride = c;
            a.CrestOverride = c;
            if (a.Outfit == 0) a.Outfit = 1; // a tunic, so the colour shows
            return (a, upgrades ? armor : Gladiator.Character.ArmorSet.Empty);
        }

        void Awake()
        {
            Time.timeScale = 1f;
            var gm = GameManager.Ensure();
            var net = Gladiator.Net.NetSession.Instance;
            Online = net != null && net.InGame && net.Phase == Gladiator.Net.NetSession.PhaseArena;
            OnlineCoop = Online && net.ArenaCoop;
            if (Online)
            {
                Prologue.Active = net.ArenaMode == Gladiator.Net.NetSession.ModePrologue;
                Journey.Active = net.ArenaMode == Gladiator.Net.NetSession.ModeRoad;
                if (Journey.Active) Journey.Checkpoint = Mathf.Clamp(net.ArenaStage, 0, Journey.Stops.Length - 1);
                // chapter I together: the open land from the pass to Thebes (the host's game runs its enemies)
                Chapter1.Active = OnlineCoop && net.ArenaMode == Gladiator.Net.NetSession.ModeChapter1;
                if (Chapter1.Active) { Chapter1.Hour = Chapter1.SetOutHour; Chapter1.Day = 0; }
                // chapter II together: Thebes from the wall (the way the host took over it)
                Thebes.Active = OnlineCoop && net.ArenaMode == Gladiator.Net.NetSession.ModeChapter2;
                if (Thebes.Active) { Thebes.Way = Thebes.Ways[Mathf.Clamp(net.ArenaStage, 0, Thebes.Ways.Length - 1)]; Thebes.Day = 1; Thebes.Hour = Thebes.ArriveHour; Thebes.JoinCampaign(net.Campaign); }
            }
            // chapter III together: Cithaeron, from the Electra gate or from the leader's save
            if (Online) { Chapter3.Active = OnlineCoop && net.ArenaMode == Gladiator.Net.NetSession.ModeChapter3; if (Chapter3.Active) Chapter3.JoinCampaign(net.Campaign); }
            if (Chapter3.Active) Thebes.Active = false;
            if (Thebes.Active || Chapter3.Active) Chapter1.Active = false;
            if (Chapter1.Active || Thebes.Active || Chapter3.Active) { Prologue.Active = false; Journey.Active = false; }
            if (Journey.Active) Prologue.Active = false;
            Pass = Prologue.Active && (!Online || OnlineCoop);
            Road = Journey.Active && (!Online || OnlineCoop);
            Open = Chapter1.Active || Thebes.Active || Chapter3.Active;
            bool hoplite = Pass || Road || Open;
            // two players on one screen (the title's PANTALLA DIVIDIDA): the arena, or chapter I together
            bool split = SplitScreen.Active && !Online && (SplitScreen.Campaign ? Chapter1.Active && !Thebes.Active : !hoplite);
            if (SplitScreen.Campaign && !split) SplitScreen.Stop(); // past chapter I (Thebes): one player again
            Fighter.HillStick = Open ? 0.75f : 0f;
            if (!Online && !(split && !Open)) gm.DayCycle.NotifySceneStarted(DayPhase.Arena);
            if (Seed != 0) Random.InitState(Seed);
            PS2Materials.Init(PS2LitShader);
            SetupRenderSettings();

            var env = new GameObject("Environment");
            BuildLighting(env.transform);
            if (Open)
            {
                if (Thebes.Active) Thebes.Build(env.transform); else if (Chapter3.Active) Chapter3.Build(env.transform); else Chapter1.Build(env.transform);
                RenderSettings.fogStartDistance = Thebes.Active ? 140f : 320f;
                RenderSettings.fogEndDistance = Thebes.Active ? 1500f : 2900f;
            }
            else if (Road)
            {
                RoadBuilder.Build(env.transform);
                RenderSettings.fogStartDistance = 45f;
                RenderSettings.fogEndDistance = 165f;
            }
            else if (Online && VersusField.PassMap(net))
            {
                // online versus in the pass of Thermopylae, closed at both ends
                VersusField.BuildPass(env.transform);
                RenderSettings.fogStartDistance = 28f;
                RenderSettings.fogEndDistance = 95f;
            }
            else if (Pass)
            {
                PassBuilder.Build(env.transform);
                RenderSettings.fogStartDistance = 28f;
                RenderSettings.fogEndDistance = 95f;
            }
            else
            {
                BuildArena(env.transform);
                BuildObstacles(env.transform);
            }
            BuildSky(env.transform);
            var dayNight = Gladiator.PS2Style.DayNightCycle.Attach(env.transform); // dawn / day / dusk / night from the town clock, clouds
            if (dayNight != null) dayNight.FollowCamera = Road || Open; // the long road, the open land: the sky goes along
            Camera cam = BuildCamera();

            // ----- fighters
            var profile = gm.Profile;
            int day = gm.DayCycle.Day;
            if (UseDayCycleEncounter) Encounter = gm.DayCycle.NextEncounter;
            if (hoplite) Encounter = EncounterType.Waves;
            if (split && !Open) { Encounter = SplitScreen.Encounter; if (SplitScreen.Coop) WaveScale = 1.6f; } // two against the waves: more of them
            bool ffa = Encounter == EncounterType.FreeForAll;

            if (Online)
            {
                // our gladiator in our colour, at our place around the sand; with upgrades our gear and stats, else a gladius
                var me = net.Local;
                int slot = net.SlotOf(net.LocalId);
                var lk = OnlineLook(profile.Appearance, profile.ArmorSet, net.ClothColorOf(me), net.ArenaUpgrades);
                Vector3 at = Pass ? Prologue.PlayerSpot(slot)
                           : Road ? Journey.StartPos(Journey.Checkpoint) + new Vector3(0f, 0f, (slot - (net.Players.Count - 1) * 0.5f) * 1.8f)
                           : Open ? OpenStart + new Vector3((slot - (net.Players.Count - 1) * 0.5f) * 1.8f, 0f, 0f)
                                  : OnlineCoop && !VersusField.PassMap(net) ? Gladiator.Net.NetArena.SpawnFor(slot, net.Players.Count, true) : VersusField.StartSpot(net, me);
                if (hoplite) lk = (SpartanBody(profile.Appearance, me != null ? (Color?)Gladiator.Net.NetSession.TeamColors[Mathf.Clamp(me.Color, 0, Gladiator.Net.NetSession.TeamColors.Length - 1)] : null), Prologue.SpartanArmor());
                if (Cloaked) lk = (Thebes.Disguise(profile.Appearance, me != null ? (Color?)Gladiator.Net.NetSession.TeamColors[Mathf.Clamp(me.Color, 0, Gladiator.Net.NetSession.TeamColors.Length - 1)] : null), Gladiator.Character.ArmorSet.Empty);
                Player = CharacterFactory.Create(profile.Name, lk.look, at, Open ? Quaternion.LookRotation(OpenFacing) : hoplite ? Quaternion.LookRotation(Vector3.right) : OnlineCoop && !VersusField.PassMap(net) ? Quaternion.LookRotation(-new Vector3(at.x, 0f, at.z)) : VersusField.StartFacing(net, at), 0, lk.armor);
                Player.TeamId = me != null ? Gladiator.Net.NetArena.TeamOf(net, me) : 100;
            }
            else if (hoplite && Road)
            {
                // on the road the hoplite carries his own kit (what he bought in Corinth, or the gear of the pass)
                var kit = Corinth.Kit;
                Player = CharacterFactory.Create(profile.Name, kit.Appearance, Journey.StartPos(Journey.Checkpoint), Quaternion.LookRotation(Vector3.right), 0, kit.ArmorSet);
            }
            else if (hoplite)
                Player = CharacterFactory.Create(profile.Name, Cloaked ? Thebes.Disguise(profile.Appearance) : SpartanBody(profile.Appearance, null), Open ? OpenStart : Prologue.PlayerStart,
                                                 Quaternion.LookRotation(Open ? OpenFacing : Vector3.right), 0, Cloaked ? Gladiator.Character.ArmorSet.Empty : Prologue.SpartanArmor());
            else
                Player = CharacterFactory.Create(profile.Name, profile.Appearance,
                    new Vector3(0, 0.05f, ffa ? -7f : -5f), Quaternion.identity, 0, profile.ArmorSet);
            if (hoplite && Road && !Online)
            {
                Corinth.Arm(Player, Corinth.Kit);
                StatEffects.ApplyToPlayer(Player, profile);
            }
            else if (Cloaked)
            {
                // over the wall in sellsword clothes: a kopis under the cloak, no spear or shield
                Player.Equip(WeaponFactory.Create(WeaponLibrary.Kopis));
                StatEffects.ApplyToPlayer(Player, profile);
            }
            else if (hoplite)
            {
                // a hoplite: the spear (dory) and the round bronze shield (aspis)
                Player.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
                WeaponSwap.Give(Player, WeaponFactory.Create(WeaponLibrary.XiphosSparta)); // Q: the short sword
                var aspis = ShieldLibrary.AspisSparta;
                if (aspis != null) Shield.Attach(Player, aspis, new Color(0.6f, 0.08f, 0.06f), Prologue.AspisSize);
                StatEffects.ApplyToPlayer(Player, profile);            }
            else if (!Online || net.ArenaUpgrades)
            {
                // Loadout chosen at the mercator: right hand, then a second weapon or a shield.
                Player.Equip(WeaponFactory.Create(WeaponLibrary.ByName(profile.MainHand) ?? WeaponLibrary.Gladius));
                var off = WeaponLibrary.ByName(profile.OffHand);
                if (off != null) Player.EquipOff(WeaponFactory.Create(off));
                StatEffects.ApplyToPlayer(Player, profile);
                Boons.ApplyArena(Player); // fresh from the baths
                var playerShield = ShieldLibrary.ById(profile.ShieldId);
                if (playerShield != null) Shield.Attach(Player, playerShield, profile.Appearance.ShieldTint);
            }
            else Player.Equip(WeaponFactory.Create(WeaponLibrary.Gladius)); // all equal: a gladius, base stats
            var pc = Player.gameObject.AddComponent<PlayerController>();
            pc.AimCamera = cam;
            // the clothes he starts in (the inventory's ROPA); over the wall of Boeotia, Kleandros's are on him
            Gladiator.Combat.Pack.Wearing = Cloaked ? Thebes.Cloth : hoplite ? "tunica_espartana" : "propia";
            if (Cloaked) { Gladiator.Combat.Pack.Items.Remove("c:ropa_mercenario"); Gladiator.Combat.Pack.Items.Remove("c:ropa_aldeano"); }
            if (!Open) Gladiator.Combat.Pack.QuestSource = null;

            day0 = day;
            switch (Online ? (EncounterType)(-1) : Open ? (EncounterType)(-3) : Road ? (EncounterType)(-2) : split && !SplitScreen.Coop ? (EncounterType)(-4) : Encounter)
            {
                case EncounterType.FreeForAll:
                    // The other three corners of a square (player at the south one); every gladiator its own team.
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = i * 90f * Mathf.Deg2Rad;
                        SpawnEnemy(new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 7f, i + 1, true);
                    }
                    break;
                case EncounterType.TwoVsOne:
                    SpawnEnemy(new Vector3(-2.2f, 0, 5.5f), 1, true);
                    SpawnEnemy(new Vector3(2.2f, 0, 5.5f), 1, true);
                    break;
                case EncounterType.Champion:
                    SpawnChampion(new Vector3(0, 0, 6f));
                    break;
                case EncounterType.Waves:
                    if (Pass) SpawnAllies(Online ? Mathf.Max(1, net.Players.Count) : 1);
                    SpawnWave(1);
                    break;
                case (EncounterType)(-4):
                    break; // the split screen's duel: the rival is the second player (SplitScreen.Setup)
                case (EncounterType)(-3):
                    break; // chapter I: the open land, nobody in it yet
                case (EncounterType)(-2):
                    SpawnEscort(); // the road: the encounters come along the way (JourneyDirector)
                    break;
                case (EncounterType)(-1):
                    if (OnlineCoop && net.IsHost) SpawnCoop(net); // online co-op: only the host runs the rivals
                    break; // online PvP: the rivals are the other players
                default:
                    SpawnEnemy(new Vector3(0, 0, 5f), 1, false);
                    break;
            }

            // Armamentarium: a rack by the west wall with three weapons in the sand (the first one is always a spatha,
            // the other two random from the whole arsenal). Not in the pass.
            if (!hoplite) {
            BuildRack(env.transform);
            SpareWeapon = WeaponFactory.Create(WeaponLibrary.Spatha);
            SpareWeapon.transform.SetPositionAndRotation(new Vector3(-6f, 0.4f, -2f), Quaternion.Euler(0, 70f, 0));
            SpareWeapon.Drop(Vector3.zero);
            RackWeapons.Add(SpareWeapon);
            var arsenal = WeaponLibrary.Arsenal;
            Vector3[] spots = { new Vector3(-6.7f, 0.4f, -0.6f), new Vector3(-5.2f, 0.4f, -3.3f) };
            foreach (var spot in spots)
            {
                var w = WeaponFactory.Create(arsenal[Random.Range(0, arsenal.Length)]);
                w.transform.SetPositionAndRotation(spot, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                w.Drop(Vector3.zero);
                RackWeapons.Add(w);
            }
            }

            var camCtl = cam.GetComponent<ArenaCamera>();
            camCtl.Player = Player;
            camCtl.SnapToTarget();
            if (split) SplitScreen.Setup(this, cam, pc, Enemies, profile); // the second player, his camera and his half

            // ----- HUD + rules
            var hud = new GameObject("HUD", typeof(RectTransform)).AddComponent<GameHUD>();
            hud.Init(cam, Player, pc, Enemies);
            if (split) SplitScreen.SetFirstHud(hud);
            Manager = new GameObject("ArenaManager").AddComponent<ArenaManager>();
            Manager.Online = Online;
            Manager.Begin(Encounter, Player, Enemies, hud, this);
            if (Online)
            {
                // the other players: copies in their colours and teams; the blows go to their owners (NetArena)
                var nav = gameObject.AddComponent<Gladiator.Net.NetAvatars>();
                nav.SceneCode = 2;
                nav.TeamFor = pl => Gladiator.Net.NetArena.TeamOf(net, pl);
                if (hoplite) nav.LookFor = pl => Cloaked ? (Thebes.Disguise(pl.G.Appearance(), Gladiator.Net.NetSession.TeamColors[Mathf.Clamp(pl.Color, 0, Gladiator.Net.NetSession.TeamColors.Length - 1)]), Gladiator.Character.ArmorSet.Empty) : (SpartanBody(pl.G.Appearance(), null), Prologue.SpartanArmor()); // the others are hoplites too
                else nav.LookFor = pl => OnlineLook(pl.G.Appearance(), pl.G.ArmorSet, net.ClothColorOf(pl), net.ArenaUpgrades);
                nav.Init(Player, cam, slotIdx => Open ? OpenStart + new Vector3((slotIdx - (net.Players.Count - 1) * 0.5f) * 1.8f, 0f, 0f) : OnlineCoop && !VersusField.PassMap(net) ? Gladiator.Net.NetArena.SpawnFor(slotIdx, net.Players.Count, true) : VersusField.StartSpot(net, slotIdx < net.Players.Count ? net.Players[slotIdx] : null), msg => hud.ShowMessage(msg, 2.5f));
                gameObject.AddComponent<Gladiator.Net.NetArena>().Init(Player, nav, hud, this);
            }
            else if (!hoplite)
                new GameObject("TownCrowd").AddComponent<Gladiator.Town.ArenaCrowdManager>().Init(Manager, hud);
            if (Pass) gameObject.AddComponent<PrologueDirector>().Init(Player, hud);
            if (Road) gameObject.AddComponent<JourneyDirector>().Init(Player, hud);
            if (Open && Thebes.Active) gameObject.AddComponent<ThebesDirector>().Init(Player, hud);
            else if (Open && Chapter3.Active) gameObject.AddComponent<Chapter3Director>().Init(Player, hud);
            else if (Open) gameObject.AddComponent<Chapter1Director>().Init(Player, hud);
            // the pass: the phalanx closes it from the cliff to the sea (ten shields a rank); the road: up to seven
            Phalanx.Spacing = Pass ? Prologue.LineSpacing : 1.2f;
            Phalanx.MaxFront = Pass ? Prologue.LineFiles : 7;
            if (hoplite) gameObject.AddComponent<Phalanx>().Init(Player, hud, () => Allies); // V / LT: shield to shield with the companions

            if (!Online && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") >= 0)
                gameObject.AddComponent<AutoTestRunner>().Init(this, pc);
        }

        // ------------------------------------------------------------------ setup
        /// <summary>The open maps' start: chapter I's camp, or chapter II's place inside the wall.</summary>
        static Vector3 OpenStart => Thebes.Active ? Thebes.StartPos : Chapter3.Active ? Chapter3.StartPos : Chapter1.StartPos;
        /// <summary>In the clothes and with the blade he had in Thebes (chapters II and III).</summary>
        static bool Cloaked => Thebes.Active || Chapter3.Active;
        static Vector3 OpenFacing => Thebes.Active ? Thebes.StartFacing : Vector3.back;

        void SetupRenderSettings()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 52f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = AmbientSky;
            RenderSettings.skybox = null;
            QualitySettings.antiAliasing = 0;
        }

        internal Camera BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = Open ? 4200f : 300f;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            go.AddComponent<ArenaCamera>();
            var ps2 = go.AddComponent<PS2RenderSetup>();
            ps2.PostShader = PS2PostShader;
            return cam;
        }

        void BuildLighting(Transform parent)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9f, 0.74f);
            sun.intensity = 0.85f;
            sun.shadows = LightShadows.None;
            RenderSettings.sun = sun;

            // Torches around the wall: point lights evaluated per vertex.
            Material wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            Material iron = PS2Materials.Get("iron", PS2Textures.Metal, new Color(0.45f, 0.42f, 0.4f));
            Material flame = PS2Materials.Flat(new Color(1f, 0.62f, 0.15f), 0.3f);
            Material flameCore = PS2Materials.Flat(new Color(1f, 0.92f, 0.55f), 0.3f);
            int torches = Pass || Journey.Active || Open ? 0 : 6; // the pass has its own light (the camp fire)
            for (int i = 0; i < torches; i++)
            {
                float a = (i + 0.5f) / torches * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (ArenaRadius - 0.5f);
                var t = new GameObject("Torch" + i).transform;
                t.SetParent(parent, false);
                t.position = pos;
                Spawn(t, "Pole", LowPolyMesh.Cylinder(0.07f, 2.3f, 6), Vector3.zero, wood);
                Spawn(t, "Bowl", LowPolyMesh.Cylinder(0.22f, 0.18f, 6), new Vector3(0, 2.3f, 0), iron);
                var flameRoot = new GameObject("Flame").transform;
                flameRoot.SetParent(t, false);
                flameRoot.localPosition = new Vector3(0, 2.45f, 0);
                Spawn(flameRoot, "F1", LowPolyMesh.Box(new Vector3(0.24f, 0.4f, 0.24f), new Vector3(0, 0.2f, 0)), Vector3.zero, flame).transform.localRotation = Quaternion.Euler(0, 45f, 0);
                Spawn(flameRoot, "F2", LowPolyMesh.Box(new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0, 0.15f, 0)), Vector3.zero, flameCore);

                var lgo = new GameObject("TorchLight");
                lgo.transform.SetParent(t, false);
                lgo.transform.localPosition = new Vector3(0, 2.8f, 0) - pos.normalized * 0.6f;
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 9f;
                l.color = new Color(1f, 0.55f, 0.22f);
                l.intensity = 2.2f;
                l.shadows = LightShadows.None;
                var fl = t.gameObject.AddComponent<TorchFlicker>();
                fl.Light = l; fl.Flame = flameRoot; fl.BaseIntensity = l.intensity;
                LowPolyMesh.BakeAmbient(t.Find("Pole").gameObject, AmbientSky, AmbientGround);
                LowPolyMesh.BakeAmbient(t.Find("Bowl").gameObject, AmbientSky, AmbientGround);
            }
        }

        void BuildArena(Transform parent)
        {
            float R = ArenaRadius;
            Material sand = PS2Materials.Get("sand", PS2Textures.Sand, Color.white);
            Material stone = PS2Materials.Get("stone", PS2Textures.Stone, Color.white);
            Material stoneDark = PS2Materials.Get("stone_dark", PS2Textures.Stone, new Color(0.72f, 0.66f, 0.6f));
            Material banner = PS2Materials.Get("banner", PS2Textures.Cloth, new Color(0.62f, 0.1f, 0.08f));
            Material crowdMat = PS2Materials.Get("crowd", PS2Textures.Cloth, Color.white);
            Material gateMat = PS2Materials.Get("gate", PS2Textures.Wood, new Color(0.55f, 0.5f, 0.45f));

            // Floor: subdivided polar disc so torches light it per vertex; darkened near the wall (baked AO).
            var floorB = new MeshBuilder();
            floorB.AddPolarDisc(R, 8, Segments, 0f, Color.white, 1f / 3.5f);
            Mesh floorMesh = floorB.Build("ArenaFloor");
            var fcols = floorMesh.colors;
            var fverts = floorMesh.vertices;
            for (int i = 0; i < fverts.Length; i++)
            {
                float r = new Vector2(fverts[i].x, fverts[i].z).magnitude / R;
                float ao = Mathf.Lerp(1f, 0.55f, Mathf.SmoothStep(0.7f, 1f, r));
                fcols[i] = new Color(ao, ao, ao, 1f);
            }
            floorMesh.colors = fcols;
            var floor = Spawn(parent, "Floor", floorMesh, Vector3.zero, sand);

            // Wall (inward facing) + top + red banner band.
            var wallB = new MeshBuilder();
            float circumference = 2f * Mathf.PI * R;
            wallB.AddLathe(new[] { new MeshBuilder.Ring(R, 0f, 1, 0), new MeshBuilder.Ring(R, 1.5f, 1, 0), new MeshBuilder.Ring(R, 3f, 1, 0) },
                           Segments, Vector3.zero, Color.white, true, circumference / 3f, 1f / 3f);
            wallB.AddAnnulus(R, R + 0.7f, 3f, Segments, Color.white, 1f / 3f);
            var wall = Spawn(parent, "Wall", wallB.Build("ArenaWall"), Vector3.zero, stone);

            var bannerB = new MeshBuilder();
            bannerB.AddLathe(new[] { new MeshBuilder.Ring(R - 0.03f, 2.2f, 1, 0), new MeshBuilder.Ring(R - 0.03f, 2.75f, 1, 0) },
                             Segments, Vector3.zero, Color.white, true, Segments, 0f);
            var bannerGo = Spawn(parent, "BannerBand", bannerB.Build("Banner"), Vector3.zero, banner);

            // Townsfolk who come to watch (phase 4): their seats are planned first so the painted crowd leaves them free.
            if (Online) Gladiator.Town.ArenaCrowdManager.ClearPlan(); // online: just the painted crowd
            else Gladiator.Town.ArenaCrowdManager.Plan(R);

            // Stepped stands + crowd (one combined mesh, colours baked per vertex).
            var standB = new MeshBuilder();
            var crowdB = new MeshBuilder();
            float rr = R + 0.7f, y = 3f;
            Color[] clothes = {
                new Color(0.75f, 0.7f, 0.6f), new Color(0.55f, 0.18f, 0.12f), new Color(0.3f, 0.35f, 0.55f),
                new Color(0.85f, 0.82f, 0.75f), new Color(0.45f, 0.4f, 0.25f), new Color(0.6f, 0.45f, 0.3f)
            };
            for (int k = 0; k < 7; k++)
            {
                float y2 = y + 1.1f;
                standB.AddLathe(new[] { new MeshBuilder.Ring(rr, y, 1, 0), new MeshBuilder.Ring(rr, y2, 1, 0) },
                                Segments + k * 4, Vector3.zero, Color.white, true, (2f * Mathf.PI * rr) / 3f, 1f / 3f);
                standB.AddAnnulus(rr, rr + 1.6f, y2, Segments + k * 4, Color.white, 1f / 3f);

                int people = 44 + k * 8;
                for (int p = 0; p < people; p++)
                {
                    if (Random.value < 0.18f) continue;
                    float a = (p + Random.Range(-0.25f, 0.25f)) / people * Mathf.PI * 2f;
                    // Leave gaps behind the two gates.
                    float deg = a * Mathf.Rad2Deg % 360f;
                    if (Mathf.Abs(deg - 90f) < 8f || Mathf.Abs(deg - 270f) < 8f) continue;
                    if (Gladiator.Town.ArenaCrowdManager.Reserved(k, a, rr + 0.8f)) continue; // a real townsperson sits here
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 c = d * (rr + 0.8f) + Vector3.up * (y2 + 0.35f);
                    Quaternion face = Quaternion.LookRotation(-d);
                    Color cloth = clothes[Random.Range(0, clothes.Length)] * Random.Range(0.8f, 1.1f);
                    cloth.a = 1f;
                    crowdB.AddBox(c, new Vector3(0.38f, 0.7f, 0.3f), face, cloth);
                    crowdB.AddBox(c + Vector3.up * 0.47f, new Vector3(0.2f, 0.22f, 0.2f), face, new Color(0.8f, 0.6f, 0.45f));
                }
                rr += 1.6f;
                y = y2;
            }
            var stands = Spawn(parent, "Stands", standB.Build("Stands"), Vector3.zero, stoneDark);
            var crowd = Spawn(parent, "Crowd", crowdB.Build("Crowd"), Vector3.zero, crowdMat);
            crowd.AddComponent<CrowdBob>();

            // Columns ring on the top tier.
            var cols = new GameObject("Columns");
            cols.transform.SetParent(parent, false);
            const int columnCount = 20;
            Mesh colMesh = LowPolyMesh.Cylinder(0.45f, 6f, 8, true, false, 2f, 1f / 3f);
            for (int i = 0; i < columnCount; i++)
            {
                float a = i / (float)columnCount * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (rr + 0.6f) + Vector3.up * y;
                Spawn(cols.transform, "Column" + i, Object.Instantiate(colMesh), p, stone);
            }
            var lintelB = new MeshBuilder();
            lintelB.AddLathe(new[] { new MeshBuilder.Ring(rr - 0.1f, y + 6f, 1, 0), new MeshBuilder.Ring(rr - 0.1f, y + 6.8f, 1, 0) },
                             columnCount * 2, Vector3.zero, Color.white, true, columnCount * 2, 0f);
            Spawn(cols.transform, "Lintel", lintelB.Build("Lintel"), Vector3.zero, stone);

            // Gates (decorative) north & south.
            foreach (float z in new[] { R - 0.05f, -(R - 0.05f) })
            {
                var g = Spawn(parent, "Gate", LowPolyMesh.Box(new Vector3(3.2f, 2.7f, 0.3f), Vector3.zero, 0.8f), new Vector3(0, 1.35f, z), gateMat);
                for (int b = -3; b <= 3; b++)
                    Spawn(g.transform, "Bar", LowPolyMesh.Box(new Vector3(0.07f, 2.7f, 0.12f)), new Vector3(b * 0.42f, 0, -Mathf.Sign(z) * 0.2f),
                         PS2Materials.Get("iron", PS2Textures.Metal, new Color(0.45f, 0.42f, 0.4f)));
            }

            foreach (var go in new[] { floor, wall, bannerGo, stands, crowd, cols })
                LowPolyMesh.BakeAmbient(go, AmbientSky, AmbientGround);
            foreach (Transform t in parent) if (t.name == "Gate") LowPolyMesh.BakeAmbient(t.gameObject, AmbientSky * 0.8f, AmbientGround * 0.8f);

            // ----- colliders (simple boxes)
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(parent, false);
            var floorCol = colliders.AddComponent<BoxCollider>();
            floorCol.center = new Vector3(0, -0.5f, 0);
            floorCol.size = new Vector3(R * 2f + 6f, 1f, R * 2f + 6f);
            for (int i = 0; i < Segments; i++)
            {
                float a = (i + 0.5f) / Segments * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var wc = new GameObject("WallCol" + i);
                wc.transform.SetParent(colliders.transform, false);
                wc.transform.SetPositionAndRotation(d * (R + 0.3f) + Vector3.up * 2.5f, Quaternion.LookRotation(-d));
                var bc = wc.AddComponent<BoxCollider>();
                bc.size = new Vector3(circumference / Segments + 0.4f, 5f, 0.6f);
            }
        }

        /// <summary>Stone blocks to vault onto (0.9 m) and platforms to climb (2.3 m), on the diagonals away from the spawns.</summary>
        void BuildObstacles(Transform parent)
        {
            Material stone = PS2Materials.Get("stone", PS2Textures.Stone, Color.white);
            Material block = PS2Materials.Get("stone_block", PS2Textures.Stone, new Color(0.85f, 0.78f, 0.68f));
            var root = new GameObject("Obstacles");
            root.transform.SetParent(parent, false);
            void Make(string name, Vector3 pos, float yaw, Vector3 size, Material mat)
            {
                var go = Spawn(root.transform, name, LowPolyMesh.Box(size, new Vector3(0, size.y * 0.5f, 0), 1f / 1.2f), pos, mat);
                go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
                bc.center = new Vector3(0, size.y * 0.5f, 0);
                LowPolyMesh.BakeAmbient(go, AmbientSky, AmbientGround);
                Obstacles.Add(go.transform);
            }
            Make("BlockNE", new Vector3(6f, 0f, 6f), 45f, new Vector3(2.4f, 0.9f, 1.4f), block);
            Make("BlockSW", new Vector3(-6f, 0f, -6f), 45f, new Vector3(2.4f, 0.9f, 1.4f), block);
            Make("PlatformNW", new Vector3(-6.8f, 0f, 6.8f), 45f, new Vector3(3.2f, 2.3f, 3.2f), stone);
            Make("PlatformSE", new Vector3(6.8f, 0f, -6.8f), 45f, new Vector3(3.2f, 2.3f, 3.2f), stone);
        }

        int day0, spawned;

        /// <summary>One opponent: random body, weapon from the day's pool, armour by day, maybe a second weapon or a shield.</summary>
        public Fighter SpawnEnemy(Vector3 pos, int team, bool many) => SpawnEnemy(pos, team, many, false);

        public Fighter SpawnEnemy(Vector3 pos, int team, bool many, bool fodder)
        {
            int i = spawned++;
            int day = day0;
            pos.y = 0.05f;
            string name = OpponentNames[(day - 1 + i) % OpponentNames.Length] + (i >= OpponentNames.Length ? " " + Roman(i / OpponentNames.Length + 1) : "");
            var tunic = EnemyTunics[i % EnemyTunics.Length];
            var look = new GladiatorLook { Tunic = tunic, Skin = new Color(0.9f, 0.82f, 0.75f), Helmet = false, Crest = tunic };
            // Wave fodder never wears armour; the others follow the day rules.
            var enemyArmor = fodder ? Gladiator.Character.ArmorSet.Empty
                                    : Gladiator.Character.ArmorSet.RandomForDay(day, new System.Random(Random.Range(0, int.MaxValue)));
            Vector3 face = -pos; face.y = 0f;
            var app = CharacterFactory.FromLook(look, name);
            var enemy = CharacterFactory.Create(name, app, pos, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.back), team, enemyArmor);
            BotLooks[enemy] = app;
            var pool = WeaponLibrary.PoolForDay(day);
            var ws = pool[Random.Range(0, pool.Length)];
            enemy.Equip(WeaponFactory.Create(ws));
            StatEffects.ApplyToEnemy(enemy, day, many);
            if (fodder) StatEffects.ApplyToWaveEnemy(enemy, day);
            if (!fodder && day >= 2 && ws.CanDualWield && Random.value < 0.3f)
            {
                WeaponStats second;
                do second = pool[Random.Range(0, pool.Length)]; while (!second.CanDualWield);
                enemy.EquipOff(WeaponFactory.Create(second));
            }
            else if (!fodder && day >= 2 && !ws.IsBow && Random.value < 0.45f)
                Shield.Attach(enemy, ShieldLibrary.All[Random.Range(0, ShieldLibrary.All.Length)], new Color(0.25f, 0.3f, 0.5f));
            EnemyLoadouts.Add(enemy.DisplayName + $" [{enemyArmor.Count} piezas {enemyArmor.Weight:0.#}kg]: " + ws.Name + (enemy.OffWeapon != null ? " + " + enemy.OffWeapon.Stats.Name : "") +
                              (enemy.EquippedShield != null ? " + " + enemy.EquippedShield.Stats.Name + (enemy.EquippedShield.OnBack ? " (espalda)" : "") : ""));
            var eai = enemy.gameObject.AddComponent<EnemyAI>();
            if (fodder) { eai.Aggression = 0.7f; eai.BlockChance = 0.15f; eai.DodgeChance = 0.05f; eai.DuckChance = 0.05f; eai.KickChance = 0.05f; }
            Enemies.Add(enemy);
            return enemy;
        }

        static string Roman(int n) => n <= 1 ? "" : n == 2 ? "II" : n == 3 ? "III" : n == 4 ? "IV" : "V";

        /// <summary>
        /// The champion: gold full plate, a trident in both hands, and an AI that blocks, dodges and ducks far more than
        /// the others.
        /// </summary>
        public Fighter SpawnChampion(Vector3 pos)
        {
            pos.y = 0.05f;
            var look = CharacterFactory.FromLook(new GladiatorLook
            {
                Tunic = new Color(0.45f, 0.12f, 0.45f), Skin = new Color(0.85f, 0.7f, 0.55f), Helmet = false, Crest = new Color(0.95f, 0.8f, 0.2f)
            }, "Carpophorus");
            look.Metal = 2; // gold
            look.Muscle = 0.9f; look.Height = 0.85f; look.Shoulders = 0.8f; look.Fat = 0.1f; look.Femininity = 0f;
            look.Shirt = 1; look.Pants = 3; look.Shoes = 1;
            var armor = Gladiator.Character.ArmorSet.Champion();
            var champ = CharacterFactory.Create("Carpophorus el Campeon", look, pos, Quaternion.LookRotation(-new Vector3(pos.x, 0, pos.z)), 1, armor);
            BotLooks[champ] = look;
            champ.Equip(WeaponFactory.Create(WeaponLibrary.Trident));
            StatEffects.ApplyToChampion(champ, day0);
            var ai = champ.gameObject.AddComponent<EnemyAI>();
            ai.BlockChance = 0.75f;
            ai.DodgeChance = 0.35f;
            ai.DuckChance = 0.25f;
            ai.Aggression = 1.3f;
            ai.HeavyChance = 0.4f;
            ai.KickChance = 0.2f;
            EnemyLoadouts.Add(champ.DisplayName + $" [campeon, {armor.Count} piezas de oro {armor.Weight:0.#}kg]: Tridente");
            Enemies.Add(champ);
            return champ;
        }

        /// <summary>
        /// Online co-op, on the host: the rivals for the chosen mode on the north half of the sand (the players start on
        /// the south one). Duel: one per player; double: two per player; the champion, tougher the more players; waves:
        /// the first wave, bigger the more players.
        /// </summary>
        void SpawnCoop(Gladiator.Net.NetSession net)
        {
            int players = Mathf.Max(1, net.Players.Count);
            switch (net.ArenaMode)
            {
                case Gladiator.Net.NetSession.ModeChampion:
                {
                    var c = SpawnChampion(new Vector3(0, 0, 6f));
                    float hp = c.Health.Max * (1f + 0.75f * (players - 1));
                    c.Health.SetMax(hp, true);
                    break;
                }
                case Gladiator.Net.NetSession.ModeWaves:
                    WaveScale = 1f + 0.5f * (players - 1);
                    SpawnWave(1);
                    break;
                case Gladiator.Net.NetSession.ModePrologue:
                    WaveScale = 1f + 0.5f * (players - 1);
                    SpawnAllies(players);
                    SpawnWave(1);
                    break;
                case Gladiator.Net.NetSession.ModeRoad:
                    WaveScale = 1f + 0.5f * (players - 1); // the encounters are bigger the more players
                    SpawnEscort();
                    break;
                case Gladiator.Net.NetSession.ModeChapter1:
                case Gladiator.Net.NetSession.ModeChapter2:
                case Gladiator.Net.NetSession.ModeChapter3:
                    break; // the land's enemies come with its places (Chapter1Foes)
                default:
                {
                    int n = players * (net.ArenaMode == Gladiator.Net.NetSession.ModeDouble ? 2 : 1);
                    for (int k = 0; k < n; k++)
                    {
                        float x = (k - (n - 1) * 0.5f) * 2.2f;
                        SpawnEnemy(new Vector3(x, 0, 5.5f + (k % 2) * 1.2f), 1, n > 1);
                    }
                    break;
                }
            }
            Debug.Log($"[NETARENA] host spawned {Enemies.Count} rivals for mode {net.ArenaMode} ({players} players)");
        }

        /// <summary>Wave mode: 1, 2, 4, 6, 8 and 10 opponents.</summary>
        public static readonly int[] WaveSizes = { 1, 2, 4, 6, 8, 10 };

        /// <summary>Spawns wave n (1-based) around the arena, away from the player; returns the new opponents.</summary>
        public List<Fighter> SpawnWave(int n)
        {
            var netW = Gladiator.Net.NetSession.Instance;
            if (Online && VersusField.Endless(netW)) return SpawnEndlessWave(n, netW);
            var list = new List<Fighter>();
            var sizes = WaveSizesNow;
            int count = Mathf.Min(Pass ? 40 : 14, Mathf.CeilToInt(sizes[Mathf.Clamp(n - 1, 0, sizes.Length - 1)] * WaveScale));
            if (Pass)
            {
                // the host's front: rows of four standing ready, the first one sent in front; the director sends them
                // one row at a time and brings up new rows from the army behind
                PassWave = n;
                Prologue.Rows.Clear();
                for (int r = 0; r < Prologue.ReserveRows; r++) list.AddRange(SpawnPersianRow(Prologue.RowX(r), 1));
                Prologue.LeftInHost = Prologue.StreamTotalNow(WaveScale) - list.Count;
                return list;
            }
            Vector3 p = Player != null ? Player.transform.position : Vector3.zero;
            float baseAng = Mathf.Atan2(-p.z, -p.x); // opposite side of the arena from the player
            for (int k = 0; k < count; k++)
            {
                float spread = count == 1 ? 0f : Mathf.Lerp(-1.4f, 1.4f, k / (float)(count - 1));
                float ang = baseAng + spread;
                float r = 9.5f + (k % 2) * 1.5f;
                list.Add(SpawnEnemy(new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r, 1, true, true));
            }
            return list;
        }

        /// <summary>
        /// The room's endless waves (online, the host): wave n's soldiers, archers (a bow, they keep their distance)
        /// and champions, at the far end of the pass or on the other side of the sand from the players.
        /// </summary>
        List<Fighter> SpawnEndlessWave(int n, Gladiator.Net.NetSession net)
        {
            var list = new List<Fighter>();
            int players = Mathf.Max(1, net.Players.Count);
            var plan = VersusField.WavePlan(n, players);
            int count = plan.soldiers + plan.archers + plan.bosses;
            Vector3 p = Player != null ? Player.transform.position : Vector3.zero;
            float away = Mathf.Atan2(-p.z, -p.x);
            int k = 0;
            for (int i = 0; i < plan.bosses; i++, k++)
            {
                var c = SpawnChampion(VersusField.WaveSpot(net, k, count, away));
                c.Health.SetMax(c.Health.Max * (1f + 0.75f * (players - 1)), true); // tougher the more players
                list.Add(c);
            }
            for (int i = 0; i < plan.soldiers; i++, k++) list.Add(SpawnEnemy(VersusField.WaveSpot(net, k, count, away), 1, true, true));
            for (int i = 0; i < plan.archers; i++, k++)
            {
                var a = SpawnEnemy(VersusField.WaveSpot(net, k, count, away), 1, true, true);
                a.UnequipAll();
                a.Equip(WeaponFactory.Create(WeaponLibrary.Bow));
                list.Add(a);
            }
            Debug.Log($"[WAVES] wave {n}: {plan.soldiers} soldiers, {plan.archers} archers, {plan.bosses} champions ({players} players)");
            return list;
        }

        // ------------------------------------------------------------------ the prologue's people
        /// <summary>The player's own face and build, dressed as a Spartan (online: the crest in the player's colour).</summary>
        public static Gladiator.Character.CharacterAppearance SpartanBody(Gladiator.Character.CharacterAppearance own, Color? crest)
        {
            var a = JsonUtility.FromJson<Gladiator.Character.CharacterAppearance>(JsonUtility.ToJson(own));
            a.Name = own.Name;
            a.Outfit = 1; a.Shirt = 1; a.Pants = 0;
            a.ClothOverride = new Color(0.6f, 0.08f, 0.06f);
            a.CrestOverride = crest ?? new Color(0.75f, 0.1f, 0.08f);
            a.NoCrest = true; // only Leonidas wears the plume
            a.Helmet = true;
            a.Cape = 1;      // and the red cloak to the ankles
            return a;
        }

        static readonly string[] SpartanNames = { "Dienekes", "Alfeo", "Maron", "Eurito", "Leonte", "Pantites", "Olimpiodoro", "Teleklos",
            "Agis", "Brasidas", "Kleandro", "Lisandro" };

        /// <summary>
        /// A wave broke: Leonidas relieves the line, as he did, by turns. The wounded get their breath back and the fallen
        /// are replaced by fresh men from the camp, who walk up to the empty places. Returns the new men (online the
        /// host tells the others about them).
        /// </summary>
        public List<Fighter> RestAllies()
        {
            var fresh = new List<Fighter>();
            for (int i = 0; i < Allies.Count; i++)
            {
                var a = Allies[i];
                if (a != null && a.IsAlive) { a.Health.Heal(a.Health.Max); continue; }
                var f = MakeSpartan(i + 10 * (++reliefs), new Vector3(-9f + Random.Range(-1f, 1f), 0.05f, Random.Range(-4f, 4f)));
                Allies[i] = f;
                fresh.Add(f);
            }
            return fresh;
        }
        int reliefs;

        Fighter MakeSpartan(int i, Vector3 pos)
        {
            string name = SpartanNames[i % SpartanNames.Length];
            var look = Prologue.SpartanLook(name, 300 + i * 17);
            look.NoCrest = true;
            var f = CharacterFactory.Create(name, look, pos, Quaternion.LookRotation(Vector3.right), Player.TeamId, Prologue.SpartanArmor());
            BotLooks[f] = look;
            f.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
            var aspis = ShieldLibrary.AspisSparta;
            if (aspis != null) Shield.Attach(f, aspis, new Color(0.6f, 0.08f, 0.06f), Prologue.AspisSize);
            f.Health.SetMax(f.Health.Max * 1.25f, true);
            f.Health.Unkillable = true; // the line does not fall in the prologue
            f.UsesStamina = false; // and its shield wall does not tire (it holds the pass)
            f.DisarmResistance = 1f;
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.Aggression = 0.85f; ai.BlockChance = 0.6f; ai.TauntChance = 0.05f;
            return f;
        }

        /// <summary>The road: the hoplites Leonidas sent with the messenger, behind him in two files.</summary>
        public void SpawnEscort(int n = 6)
        {
            Vector3 at = Journey.StartPos(Journey.Checkpoint), fwd = Journey.Tangent(at.x), right = Vector3.Cross(Vector3.up, fwd);
            Vector3 mp = at + fwd * 4f; mp.y = 0.05f;
            SpawnMessenger(mp, fwd);
            for (int i = 0; i < n; i++)
            {
                var pos = mp + EscortSlot(i, fwd, right);
                pos.y = 0.05f;
                var f = MakeSpartan(i, pos);
                Allies.Add(f);
                AllyPosts.Add(pos);
            }
        }

        /// <summary>Where escort man <paramref name="i"/> walks around the messenger: two before him, two beside, two behind.</summary>
        public static Vector3 EscortSlot(int i, Vector3 fwd, Vector3 right)
        {
            float f = (i / 2) == 0 ? 2.6f : (i / 2) == 1 ? 0f : -2.6f;
            float s = (i / 2) == 1 ? 1.9f : 1.4f;
            return fwd * f + right * (i % 2 == 0 ? -s : s);
        }

        /// <summary>The road: Aristodemus, who carries Leonidas' letter. The players and the escort keep him alive.</summary>
        public Fighter Messenger { get; private set; }
        public const string MessengerName = "Aristodemo";

        void SpawnMessenger(Vector3 pos, Vector3 fwd)
        {
            var look = Prologue.SpartanLook(MessengerName, 4242);
            look.NoCrest = true;
            look.Helmet = false; // bareheaded, the letter-case on him: the one to find in the crowd
            look.HairColor = 2; look.Beard = 2;
            look.ClothOverride = new Color(0.85f, 0.7f, 0.35f);
            var f = CharacterFactory.Create(MessengerName, look, pos, Quaternion.LookRotation(fwd), Player.TeamId, Prologue.SpartanArmor());
            BotLooks[f] = look;
            f.Equip(WeaponFactory.Create(WeaponLibrary.XiphosSparta));
            var aspis = ShieldLibrary.AspisSparta;
            if (aspis != null) Shield.Attach(f, aspis, new Color(0.6f, 0.08f, 0.06f), Prologue.AspisSize);
            f.Health.SetMax(f.Health.Max * 2.4f, true);
            f.DisarmResistance = 1f;
            f.BlockReductionLight = 0.6f; f.BlockReductionHeavy = 0.3f; // a runner, not a man of the line
            Messenger = f;
        }

        static readonly string[] GreekNames = { "Tebano", "Hoplita tebano", "Tebano" };
        static readonly string[] BanditNames = { "Bandido", "Salteador", "Desertor" };

        /// <summary>A Greek hoplite on the Persians' side (the Thebans who went over): spear, round shield in black and blue, bronze helmet.</summary>
        public Fighter SpawnGreekFoe(Vector3 pos, int k, int strength)
        {
            int i = spawned++;
            pos.y = 0.05f;
            string name = GreekNames[k % GreekNames.Length];
            var look = Prologue.SpartanLook(name, 2000 + i * 23);
            look.ClothOverride = new Color(0.16f, 0.2f, 0.4f);
            look.CrestOverride = new Color(0.08f, 0.08f, 0.1f);
            look.CapeOverride = new Color(0.13f, 0.2f, 0.5f); // the Thebans' blue cloak (not the Spartan red)
            var f = CharacterFactory.Create(name, look, pos, Quaternion.LookRotation(Vector3.left), 1, Prologue.SpartanArmor());
            BotLooks[f] = look; Gladiator.UI.Portraits.Tag(f, "Tebano");
            f.Equip(WeaponFactory.Create(k % 4 == 3 ? WeaponLibrary.Xiphos : WeaponLibrary.Dory));
            var sh = ShieldLibrary.Aspis;
            if (sh != null) Shield.Attach(f, sh, new Color(0.12f, 0.14f, 0.3f), 1.3f);
            StatEffects.ApplyToEnemy(f, strength, true);
            f.Health.SetMax(f.Health.Max * 0.6f, true);
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.Aggression = 0.8f; ai.BlockChance = 0.45f;
            Enemies.Add(f);
            return f;
        }

        /// <summary>A bandit of the mountains: no armour, a sword or a spear, quick to come and quick to fall.</summary>
        static readonly WeaponStats[] BanditArms = { WeaponLibrary.Club, WeaponLibrary.HuntingSpear, WeaponLibrary.BanditAxe, WeaponLibrary.BanditHatchet, WeaponLibrary.ShortSword, WeaponLibrary.CommonSpear };
        public Fighter SpawnBandit(Vector3 pos, int k, int strength)
        {
            int i = spawned++;
            pos.y = 0.05f;
            string name = BanditNames[k % BanditNames.Length];
            var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(3000 + i * 41), false);
            look.Name = name;
            look.Helmet = false;
            look.Outfit = 1; look.Shirt = 1 + (i % 3);
            look.ClothOverride = new Color(0.42f, 0.36f, 0.26f) * (0.8f + 0.1f * (i % 4));
            look.Beard = 2 + (i & 1);
            var f = CharacterFactory.Create(name, look, pos, Quaternion.LookRotation(Vector3.left), 1, Gladiator.Character.ArmorSet.Empty);
            BotLooks[f] = look; Gladiator.UI.Portraits.Tag(f, "Bandido");
            // their own arms: a nailed club, a woodcutter's axe, a hunting spear, a hatchet, a short sword; a blade at the belt if they lose it
            var main = BanditArms[((k % BanditArms.Length) + BanditArms.Length) % BanditArms.Length];
            f.Equip(WeaponFactory.Create(main));
            Sidearm.Give(f, (k & 1) == 0 ? WeaponLibrary.Knife : WeaponLibrary.BanditDagger);
            StatEffects.ApplyToEnemy(f, strength, true);
            f.Health.SetMax(f.Health.Max * 0.45f, true);
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.Aggression = 1.05f; ai.BlockChance = 0.1f; ai.DodgeChance = 0.25f;
            Enemies.Add(f);
            return f;
        }


        static readonly string[] MercNames = { "Mercenario", "Mercenario cretense", "Mercenario arcadio" };

        /// <summary>A sellsword (neutral in chapter I: it fights only who strikes it): odd pieces of armour, a dull grey
        /// cloak, sword or spear, a round shield painted black.</summary>
        public Fighter SpawnMercenary(Vector3 pos, int k, int strength)
        {
            int i = spawned++;
            pos.y = 0.05f;
            string name = MercNames[k % MercNames.Length];
            var look = Prologue.SpartanLook(name, 4000 + i * 29);
            look.ClothOverride = new Color(0.36f, 0.35f, 0.33f) * (0.85f + 0.08f * (i % 3));
            look.CrestOverride = new Color(0.2f, 0.18f, 0.16f);
            look.Helmet = k % 3 != 1;
            var f = CharacterFactory.Create(name, look, pos, Quaternion.LookRotation(Vector3.left), 1, Prologue.SpartanArmor());
            BotLooks[f] = look; Gladiator.UI.Portraits.Tag(f, "Mercenario");
            f.Equip(WeaponFactory.Create(k % 3 == 0 ? WeaponLibrary.MercSpear : k % 3 == 1 ? WeaponLibrary.Kopis : WeaponLibrary.Machaira));
            var sh = ShieldLibrary.Aspis;
            if (sh != null) Shield.Attach(f, sh, new Color(0.1f, 0.1f, 0.11f), 1.25f);
            StatEffects.ApplyToEnemy(f, strength, true);
            f.Health.SetMax(f.Health.Max * 0.6f, true);
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.Aggression = 0.9f; ai.BlockChance = 0.4f; ai.DodgeChance = 0.2f;
            Enemies.Add(f);
            return f;
        }
        /// <summary>The chief of the mountain bandits: the arena champion's strength and guile, but in leather and rags,
        /// with a war axe in both hands.</summary>
        public Fighter SpawnBanditChief(Vector3 pos)
        {
            pos.y = 0.05f;
            var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(7703), false);
            look.Name = "Lykos";
            look.Helmet = false;
            look.Outfit = 1; look.Shirt = 2;
            look.ClothOverride = new Color(0.3f, 0.24f, 0.17f);
            look.Beard = 3;
            look.Muscle = 0.95f; look.Height = 0.9f; look.Shoulders = 0.85f; look.Fat = 0.1f; look.Femininity = 0f;
            look.Metal = 0;
            var armor = Gladiator.Character.ArmorSet.FromIds(new[] { "pectoral_cuero", "hombreras_cuero", "manica_lino", "guantes_cuero", "musleras_cuero", "tobilleras_cuero", "botas_cuero" });
            var chief = CharacterFactory.Create("Lykos, jefe de los bandidos", look, pos, Quaternion.LookRotation(Vector3.left), 1, armor);
            BotLooks[chief] = look;
            chief.Equip(WeaponFactory.Create(WeaponLibrary.GreatWarAxe));
            StatEffects.ApplyToChampion(chief, day0);
            chief.Health.SetMax(chief.Health.Max * 1.3f, true); // less iron on him than on the champion: more of him to cut through
            var ai = chief.gameObject.AddComponent<EnemyAI>();
            ai.BlockChance = 0.7f;
            ai.DodgeChance = 0.35f;
            ai.DuckChance = 0.25f;
            ai.Aggression = 1.3f;
            ai.HeavyChance = 0.45f;
            ai.KickChance = 0.2f;
            Enemies.Add(chief);
            return chief;
        }

        /// <summary>The captain of the Persians' great camp: an Immortal's purple, iron on his shoulders and arms, the
        /// akinakes and a wicker shield; a champion's strength.</summary>
        public Fighter SpawnPersianCommander(Vector3 pos)
        {
            pos.y = 0.05f;
            var look = Prologue.PersianLook("Arsames", 7911);
            look.ClothOverride = new Color(0.32f, 0.08f, 0.45f);
            look.Muscle = 0.9f; look.Height = 0.85f; look.Shoulders = 0.8f; look.Fat = 0.15f; look.Femininity = 0f; look.Beard = 3;
            var armor = Gladiator.Character.ArmorSet.FromIds(new[] { "pectoral_cuero", "hombreras_hierro", "manica_hierro", "grebas", "botas_cuero" });
            var f = CharacterFactory.Create("Arsames, capitan de los Inmortales", look, pos, Quaternion.LookRotation(Vector3.left), 1, armor);
            BotLooks[f] = look; Gladiator.UI.Portraits.Tag(f, "Inmortal");
            f.Equip(WeaponFactory.Create(WeaponLibrary.Akinakes));
            Sidearm.Give(f, WeaponLibrary.PersianMace);
            var wicker = ShieldLibrary.Taka;
            if (wicker != null) Shield.Attach(f, wicker, new Color(0.55f, 0.42f, 0.12f), 1.3f);
            StatEffects.ApplyToChampion(f, day0);
            f.Health.SetMax(f.Health.Max * 1.5f, true);
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.BlockChance = 0.6f; ai.DodgeChance = 0.3f; ai.DuckChance = 0.2f;
            ai.Aggression = 1.2f; ai.HeavyChance = 0.5f; ai.KickChance = 0.15f;
            Enemies.Add(f);
            return f;
        }

        /// <summary>The temple robber of the catacombs: a bandit chief's strength, the stolen trident of Poseidon in his hands.</summary>
        public Fighter SpawnTridentChief(Vector3 pos)
        {
            pos.y = 0.05f;
            var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(5517), false);
            look.Name = "Dexipo";
            look.Helmet = false;
            look.Outfit = 1; look.Shirt = 3;
            look.ClothOverride = new Color(0.2f, 0.28f, 0.34f);
            look.Beard = 2; look.HairColor = 1;
            look.Muscle = 0.85f; look.Height = 0.8f; look.Shoulders = 0.8f; look.Fat = 0.15f; look.Femininity = 0f;
            var armor = Gladiator.Character.ArmorSet.FromIds(new[] { "pectoral_cuero", "manica_lino", "guantes_cuero", "botas_cuero" });
            var chief = CharacterFactory.Create("Dexipo, el saqueador de templos", look, pos, Quaternion.LookRotation(Vector3.left), 1, armor);
            BotLooks[chief] = look;
            var w = WeaponFactory.Create(WeaponLibrary.PoseidonTrident);
            w.Relic = true;
            chief.Equip(w);
            Sidearm.Give(chief, WeaponLibrary.Knife);
            StatEffects.ApplyToChampion(chief, day0);
            var ai = chief.gameObject.AddComponent<EnemyAI>();
            ai.BlockChance = 0.55f; ai.DodgeChance = 0.3f; ai.Aggression = 1.2f; ai.HeavyChance = 0.4f; ai.KickChance = 0.15f;
            Enemies.Add(chief);
            return chief;
        }

        /// <summary>The lord of the Mycenaean fort, risen from his tomb: the arena champion's strength in a hoplite's
        /// bronze (spear and great shield), but slow, his blows coming late enough to be dodged.</summary>
        public Fighter SpawnMycenaeanLord(Vector3 pos)
        {
            pos.y = 0.05f;
            var look = Prologue.SpartanLook("El Señor de Micenas", 9091);
            look.CrestOverride = new Color(0.95f, 0.8f, 0.3f);
            look.Muscle = 1f; look.Height = 1f; look.Shoulders = 0.95f; look.Fat = 0.15f; look.Femininity = 0f;
            look.Metal = 1;
            var armor = Gladiator.Character.ArmorSet.Champion();
            var lord = CharacterFactory.Create("El Señor de Micenas", look, pos, Quaternion.LookRotation(Vector3.back), 1, armor);
            BotLooks[lord] = look;
            lord.Equip(WeaponFactory.Create(WeaponLibrary.Dory));
            var sh = ShieldLibrary.Aspis;
            if (sh != null) Shield.Attach(lord, sh, new Color(0.7f, 0.55f, 0.25f), 1.35f);
            StatEffects.ApplyToChampion(lord, day0);
            lord.Health.SetMax(lord.Health.Max * 1.5f, true);
            lord.DamageMultiplier *= 1.35f;     // a blow that lands hurts
            lord.AttackSpeedMultiplier *= 0.55f; // but it comes slowly: there is time to dodge it
            lord.MoveSpeed *= 0.72f;
            var ai = lord.gameObject.AddComponent<EnemyAI>();
            ai.BlockChance = 0.55f;
            ai.DodgeChance = 0.05f;
            ai.DuckChance = 0f;
            ai.Aggression = 1.05f;
            ai.HeavyChance = 0.6f;
            ai.KickChance = 0.15f;
            Enemies.Add(lord);
            return lord;
        }

        /// <summary>The hoplites holding the gap in the wall with the player: spear, aspis, bronze helmet, greaves.</summary>
        /// <summary>Three ranks of ten across the whole pass, from the cliff to the sea; the players' files in the middle
        /// stay free (their place in the front rank and the lane behind it).</summary>
        public void SpawnAllies(int players = 1)
        {
            Prologue.Waiting.Clear(); Prologue.Rows.Clear(); // (a battle started again: the last one's host is gone)
            var taken = new HashSet<int>();
            for (int s = 0; s < Mathf.Min(players, Prologue.PlayerFiles.Length); s++) taken.Add(Prologue.PlayerFiles[s]);
            int i = 0;
            for (int rank = 0; rank < Prologue.LineRanks; rank++)
                for (int file = 0; file < Prologue.LineFiles; file++)
                {
                    if (taken.Contains(file)) continue; // (behind a player the ranks leave a lane: he can step back and go to the camp)
                    var pos = Prologue.LineSlot(rank, file);
                    var f = MakeSpartan(i++, pos);
                    Allies.Add(f);
                    AllyPosts.Add(pos);
                    AllyRanks.Add(rank);
                }
            // the files open for a comrade: a hoplite shoved out of his place slips back through the ranks instead of
            // being walled off by the men standing at theirs (the Persians still meet a solid line)
            for (int a = 0; a < Allies.Count; a++)
                for (int b = a + 1; b < Allies.Count; b++)
                    if (Allies[a].Controller != null && Allies[b].Controller != null)
                        Physics.IgnoreCollision(Allies[a].Controller, Allies[b].Controller, true);
        }

        /// <summary>
        /// A Persian of wave <paramref name="wave"/>: infantry only. Some carry the spear, some the short sword; most
        /// have the wicker shield, some none. From the third wave a few Immortals (gold robe, leather cuirass) come too.
        /// They fall quicker than arena gladiators: there are many of them.
        /// </summary>
        public List<Fighter> SpawnPersianRow(float x, int strength)
        {
            // a row of four shoulder to shoulder somewhere across the pass, waiting (AI off) until it is sent
            var row = new List<Fighter>();
            float half = (Prologue.RowSize - 1) * 0.5f * Prologue.RowGap;
            float zc = Random.Range(Prologue.CliffZ + 1.3f + half, Prologue.HalfWidth - 1.2f - half);
            for (int k = 0; k < Prologue.RowSize; k++)
            {
                var f = SpawnPersian(new Vector3(x + Random.Range(-0.12f, 0.12f), 0f, zc - half + k * Prologue.RowGap), strength, rowCount * Prologue.RowSize + k);
                f.SetFacing(Vector3.left);
                var ai = f.GetComponent<EnemyAI>();
                if (ai != null) ai.enabled = false;
                Prologue.Waiting.Add(f);
                row.Add(f);
            }
            rowCount++;
            Prologue.Rows.Add(row);
            return row;
        }
        int rowCount;

        public Fighter SpawnPersian(Vector3 pos, int wave, int k, bool forceImmortal = false)
        {
            int i = spawned++;
            bool immortal = forceImmortal || (wave >= 3 && k % 6 == 0);
            int kind = (k * 7 + wave * 3 + i) % 5; // 0,1: spear + shield, 2: sword + shield, 3: sword alone, 4: spear alone
            bool spear = immortal || kind == 0 || kind == 1 || kind == 4;
            bool shield = immortal || kind <= 2;
            string name = immortal ? "Inmortal" : spear ? "Lancero persa" : "Espadachin persa";
            pos.y = 0.05f;
            var look = Prologue.PersianLook(name, 1000 + i * 31);
            if (immortal) look.ClothOverride = new Color(0.28f, 0.1f, 0.42f); // the Immortals: the king's deep purple
            var f = CharacterFactory.Create(name, look, pos, Quaternion.LookRotation(Vector3.left), 1,
                                            immortal ? Gladiator.Character.ArmorSet.FromIds(new[] { "pectoral_cuero" }) : Gladiator.Character.ArmorSet.Empty);
            BotLooks[f] = look; Gladiator.UI.Portraits.Tag(f, immortal ? "Inmortal" : "Persa");
            // their own arms: the Persian spear with its bronze apple, the akinakes, and a dagger at the belt
            f.Equip(WeaponFactory.Create(spear ? WeaponLibrary.PersianSpear : WeaponLibrary.Akinakes));
            Sidearm.Give(f, WeaponLibrary.PersianDagger);
            if (shield)
            {
                var wicker = spear && !immortal ? ShieldLibrary.Spara : ShieldLibrary.Taka; // (the spearmen's tall wicker spara; the Immortals' and the swordsmen's small taka)
                if (wicker != null) Shield.Attach(f, wicker, new Color(0.62f, 0.5f, 0.3f), wicker == ShieldLibrary.Spara ? 0.95f : immortal ? 1.25f : 1.1f);
            }
            StatEffects.ApplyToEnemy(f, immortal ? 4 : 1 + wave, !immortal);
            f.Health.SetMax(f.Health.Max * (immortal ? 1.5f : 1.25f), true); // many of them, and they go down quicker (but they hold a while at the shields)
            var ai = f.gameObject.AddComponent<EnemyAI>();
            ai.Aggression = immortal ? 0.95f : 0.7f + 0.05f * wave;
            ai.BlockChance = immortal ? 0.4f : shield ? 0.2f : 0.08f;
            // no kicks in the pass (they broke the shield wall far too easily); heavier blows instead
            ai.NoKicks = true; ai.KickChance = 0f;
            ai.HeavyChance = immortal ? 0.5f : 0.4f;
            // the cliff's edge does not stop them: pushed over it, they fall into the sea
            if (PassBuilder.EdgeWall != null && f.Controller != null) Physics.IgnoreCollision(PassBuilder.EdgeWall, f.Controller);
            Enemies.Add(f);
            return f;
        }

        /// <summary>A simple wooden weapon rack by the west wall, behind the weapons lying in the sand.</summary>
        void BuildRack(Transform parent)
        {
            Material wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            var rack = new GameObject("Armamentarium").transform;
            rack.SetParent(parent, false);
            rack.SetPositionAndRotation(new Vector3(-7.6f, 0f, -2f), Quaternion.Euler(0, 60f, 0));
            PS2Spawn.Box(rack, "PostL", new Vector3(0.12f, 1.4f, 0.12f), new Vector3(-0.9f, 0.7f, 0), wood);
            PS2Spawn.Box(rack, "PostR", new Vector3(0.12f, 1.4f, 0.12f), new Vector3(0.9f, 0.7f, 0), wood);
            PS2Spawn.Box(rack, "BarTop", new Vector3(1.95f, 0.1f, 0.14f), new Vector3(0, 1.3f, 0), wood);
            PS2Spawn.Box(rack, "BarLow", new Vector3(1.95f, 0.08f, 0.12f), new Vector3(0, 0.45f, 0), wood);
            for (int i = 0; i < 4; i++)
                PS2Spawn.Box(rack, "Peg" + i, new Vector3(0.04f, 0.04f, 0.25f), new Vector3(-0.6f + i * 0.4f, 1.2f, 0.12f), wood);
            LowPolyMesh.BakeAmbient(rack.gameObject, AmbientSky, AmbientGround);
            var col = rack.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.7f, 0);
            col.size = new Vector3(2f, 1.4f, 0.3f);
        }

        /// <summary>Vault blocks and climbing platforms (for the autotest).</summary>
        public List<Transform> Obstacles { get; } = new List<Transform>();

        /// <summary>Chapter I: the open land.</summary>
        public bool Open { get; private set; }
        float SkyR => Open ? 3700f : 200f;

        void BuildSky(Transform parent)
        {
            var b = new MeshBuilder();
            const int rings = 8;
            var prof = new List<MeshBuilder.Ring>();
            for (int k = 0; k <= rings; k++)
            {
                float t = Mathf.Lerp(-20f, 90f, k / (float)rings) * Mathf.Deg2Rad;
                prof.Add(new MeshBuilder.Ring(Mathf.Cos(t) * SkyR, Mathf.Sin(t) * SkyR, Mathf.Cos(t), Mathf.Sin(t)));
            }
            b.AddLathe(prof, 16, Vector3.zero, Color.white, true);
            Mesh m = b.Build("SkyDome");
            var v = m.vertices;
            var c = new Color[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float h = Mathf.Clamp01(v[i].y / SkyR);
                c[i] = Color.Lerp(FogColor, SkyTop, Mathf.Pow(h, 0.6f));
            }
            m.colors = c;
            var mat = PS2Materials.Get("sky", PS2Textures.White, Color.white, 0f, 0f, null, CullMode.Off);
            Spawn(parent, "SkyDome", m, Vector3.zero, mat);
        }

        static GameObject Spawn(Transform parent, string name, Mesh mesh, Vector3 localPos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On; // PS3 look only (unlit things clip themselves out of the shadow pass)
            mr.receiveShadows = false;
            return go;
        }
    }

    /// <summary>Cheap crowd "animation": the whole crowd mesh bobs a few cm.</summary>
    public class CrowdBob : MonoBehaviour
    {
        void Update()
        {
            float t = Time.time;
            transform.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(t * 5f)) * 0.06f, 0);
        }
    }
}
