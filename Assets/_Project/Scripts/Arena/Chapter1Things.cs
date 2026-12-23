using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// What one does with E in chapter I: open a chest (empty for now: the loot comes later), lie down on a bed in a tent of
    /// the camp to sleep (the hours go by and the wounds close), sit on a bench, talk with the men of Leonidas' camp. It
    /// also puts those men there: Spartans by the fires, at the gate and before Leonidas' tent, and allied Thespians.
    /// </summary>
    public class Chapter1Things : MonoBehaviour
    {
        public static Chapter1Things Instance { get; private set; }
        public const float Reach = 1.7f, TalkReach = 2.6f;
        Fighter player; GameHUD hud;
        bool online, prompted, busy;
        public readonly List<Fighter> Folk = new List<Fighter>();
        readonly Dictionary<Fighter, string> said = new Dictionary<Fighter, string>();
        readonly Dictionary<Fighter, string> kinds = new Dictionary<Fighter, string>();
        /// <summary>What kind of person ("spartan", "refugee", "fisher"...) one of the map's people is.</summary>
        public string KindOf(Fighter f) => f != null && kinds.TryGetValue(f, out var k) ? k : "-";
        /// <summary>Lysias, the hunter the wolves dragged into their cave (lying there, for the quest).</summary>
        public Fighter Body { get; private set; }
        public int Slept { get; private set; }

        static readonly string[] SpartanLines =
        {
            "QUE LOS DIOSES GUIEN TU CAMINO, ESPARTANO.",
            "TEBAS ESTA AL SUR. TRES CAMINOS LLEVAN A ELLA: LA MONTAÑA, LAS COLINAS Y LA COSTA.",
            "NO TE FIES DEL CAMINO DE LA MONTAÑA: HAY BANDIDOS, Y PERSAS ACAMPADOS JUNTO A EL.",
            "DICEN QUE EN LAS RUINAS MICENICAS VAGAN LAS SOMBRAS DE LOS ANTIGUOS. NO LAS GOLPEES SI NO QUIERES QUE TE SIGAN.",
            "UNOS CAZADORES ACAMPAN JUNTO AL CAMINO DE LA MONTAÑA, BAJANDO DEL PASO. PARECIAN PREOCUPADOS.",
            "EN LAS COLINAS DEL SUR HAY UN CAMPO DE REFUGIADOS. HUYEN DE LOS BANDIDOS DE LA MONTAÑA.",
            "EN LA CUEVA BAJO EL MONTE AULLAN LOBOS. UNO DE ELLOS ES MAS GRANDE QUE UN TERNERO.",
            "SI ESTAS HERIDO, DUERME EN UNA TIENDA. MAÑANA SERA OTRO DIA.",
            "HAY CABALLOS JUNTO A LA ENTRADA. LLEGARAS ANTES A TEBAS.",
        };
        static readonly string[] AllyLines =
        {
            "LOS TESPIOS NOS QUEDAMOS CON LEONIDAS. LO QUE EL DECIDA, LO DECIDIMOS NOSOTROS.",
            "SETECIENTOS HEMOS VENIDO DE TESPIAS. NINGUNO SE IRA.",
            "VE CON CUIDADO, ESPARTANO. LOS CAMINOS ESTAN LLENOS DE PERSAS.",
        };

        public static Chapter1Things Attach(GameObject host, Fighter p, GameHUD h, bool online)
        {
            var c = host.AddComponent<Chapter1Things>();
            c.player = p; c.hud = h; c.online = online;
            Instance = c;
            c.MakeFolk();
            return c;
        }

        void OnDestroy() { if (Instance == this) Instance = null; OnDestroyNet(); }

        void MakeFolk()
        {
            int k = 0;
            foreach (var m in Chapter1Places.Folk)
            {
                Fighter f;
                if (m.Kind == "hunter" || m.Kind == "refugee" || m.Kind == "villager" || m.Kind == "fisher" || m.Kind == "priestess" || m.Kind == "acolyte" || m.Kind == "smith" || m.Kind == "sage") f = Civilian(m.Name, m.Kind, 6100 + k * 37, m.At, Quaternion.LookRotation(m.Face));
                else
                {
                    var look = Prologue.SpartanLook(m.Name, 6100 + k * 37);
                    if (m.Ally) { look.ClothOverride = new Color(0.34f, 0.22f, 0.46f); look.CrestOverride = new Color(0.85f, 0.82f, 0.75f); }
                    Color shieldC = m.Ally ? new Color(0.3f, 0.2f, 0.42f) : new Color(0.6f, 0.08f, 0.06f);
                    bool merc = m.Kind == "ally_mercs";
                    if (m.Kind != null && m.Kind.StartsWith("ally_")) // the allied Greeks, each city in its colours (and Bulis, a Thracian sellsword)
                    {
                        var (cloth, crest, shield) = Chapter1Allies.Colours(m.Kind);
                        look.ClothOverride = cloth; look.CrestOverride = crest; look.CapeOverride = cloth * 0.8f; shieldC = shield;
                        if (merc) { look.Helmet = false; look.Cape = 0; look.Beard = 3; look.Muscle = 1f; }
                    }
                    f = CharacterFactory.Create(m.Name, look, m.At, Quaternion.LookRotation(m.Face), player.TeamId, merc ? Gladiator.Character.ArmorSet.Empty : Prologue.SpartanArmor());
                    f.Equip(WeaponFactory.Create(merc ? WeaponLibrary.SpikedMace : WeaponLibrary.Dory));
                    var sh = m.Kind != null && m.Kind.StartsWith("ally_") ? ShieldLibrary.Aspis : ShieldLibrary.AspisSparta;
                    if (sh != null && !merc) Shield.Attach(f, sh, shieldC, Prologue.AspisSize);
                }
                f.Health.Unkillable = true;
                f.Harmless = true; f.Spectator = true;
                Folk.Add(f);
                kinds[f] = m.Kind ?? "spartan";
                Portraits.Tag(f, PortraitKind(f, m.Kind));
                if (m.Kind == "fisher" || m.Kind == "villager" || m.Kind == "messenger" || m.Kind == "escort") f.gameObject.SetActive(false); // hidden in their houses while the Persians are in the port (the villagers: in the refugees' camp till they go home)
                k++;
            }
            // Lysias, lying at the back of the wolves' cave
            if (Chapter1Places.Marks.TryGetValue("hunter_body", out var at))
            {
                Body = Civilian("Lisias", "hunter", 6999, at, Quaternion.Euler(0f, 200f, 0f));
                Body.Health.Unkillable = true; Body.Harmless = true; Body.Spectator = true;
            }
            Stream();
            StartCoroutine(SitDown());
            Debug.Log($"[CH1] the camp: {Folk.Count} men");
        }

        /// <summary>A hunter (a hide-coloured tunic, a hunting spear) or one of the refugees (plain clothes, no arms).</summary>
        /// <summary>Which kind's portrait a man of the camp, the village, the port shows (without one of his own).</summary>
        public static string PortraitKind(Fighter f, string kind)
        {
            var rig = f != null ? f.GetComponentInChildren<Gladiator.Character.HumanoidRig>() : null;
            bool woman = rig != null && rig.Appearance != null && rig.Appearance.IsWoman;
            switch (kind)
            {
                case "villager": case "refugee": return woman ? "Aldeana" : "Aldeano";
                case "fisher": return woman ? "Aldeana" : "Pescador";
                case "hunter": return "Cazador";
                case "priestess": case "acolyte": return "Sacerdotisa";
                case "smith": return "Herrero";
                case "sage": return "Sabio";
                case "ally_mercs": return "Mercenario";
                case null: case "spartan": case "messenger": case "escort": return "Espartano";
                default: return kind.StartsWith("ally_") ? "Hoplita" : woman ? "Aldeana" : "Aldeano";
            }
        }

        Fighter Civilian(string name, string kind, int seed, Vector3 at, Quaternion rot)
        {
            var a = Gladiator.Character.CharacterAppearance.Random(new System.Random(seed), false);
            a.Name = name;
            a.Helmet = false;
            bool woman = ((kind == "refugee" || kind == "fisher" || kind == "villager") && name.EndsWith("a")) || kind == "priestess" || kind == "acolyte" || name.StartsWith("Dorcas") || name == "Eunice" || name == "Filis";
            a.Femininity = woman ? 1f : 0f;
            if (kind == "smith") { a.Outfit = 1; a.Shirt = 3; a.ClothOverride = new Color(0.3f, 0.22f, 0.15f); a.Beard = 3; a.Muscle = 1f; a.HairColor = 0; }
            else if (kind == "sage") { a.Outfit = 2; a.Shirt = 1; a.ClothOverride = new Color(0.9f, 0.88f, 0.82f); a.Beard = 3; a.HairColor = 4; a.Muscle = 0.2f; }
            else if (kind == "hunter") { a.Outfit = 1; a.Shirt = 2; a.ClothOverride = new Color(0.36f, 0.38f, 0.22f) * (0.85f + 0.05f * (seed % 4)); a.Beard = 2 + (seed & 1); }
            else if (kind == "priestess" || kind == "acolyte") { a.Outfit = 2; a.Shirt = 1; a.ClothOverride = kind == "priestess" ? new Color(0.93f, 0.91f, 0.86f) : new Color(0.86f, 0.6f, 0.22f); a.HairColor = kind == "priestess" ? 3 : seed % 3; }
            else { a.Outfit = woman ? 2 : 1; a.Shirt = 1 + seed % 3; a.ClothOverride = kind == "fisher" ? (seed % 3 == 0 ? new Color(0.36f, 0.46f, 0.58f) : seed % 3 == 1 ? new Color(0.7f, 0.66f, 0.56f) : new Color(0.55f, 0.38f, 0.3f)) * (0.8f + 0.06f * (seed % 4)) : new Color(0.62f, 0.56f, 0.46f) * (0.75f + 0.08f * (seed % 4)); if (!woman) a.Beard = name.Contains("anciano") ? 3 : 1 + (seed & 1); if (name.Contains("anciano")) a.HairColor = 4; }
            var f = CharacterFactory.Create(name, a, at, rot, player.TeamId, Gladiator.Character.ArmorSet.Empty);
            if (kind == "hunter") f.Equip(WeaponFactory.Create(WeaponLibrary.HuntingSpear));
            if (kind == "smith") f.Equip(WeaponFactory.Create(WeaponLibrary.Hammer)); // his hammer
            return f;
        }

        float nearT;
        /// <summary>The people far from every player wait out of the world (the ground under them is not there yet); when
        /// one comes near they stand again where they live, and sit down if they sit.</summary>
        void Stream()
        {
            var pts = new List<Vector3> { player.transform.position };
            if (SplitScreen.Second != null) pts.Add(SplitScreen.Second.transform.position);
            var av = online ? GetComponent<Gladiator.Net.NetAvatars>() : null;
            if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null) pts.Add(r.Fighter.transform.position);
            bool sit = false;
            for (int i = 0; i < Folk.Count && i < Chapter1Places.Folk.Count; i++)
            {
                var f = Folk[i]; if (f == null) continue;
                if (Chapter1Crossings.Holds(f)) continue; // (in the crossing seen: a boat, a cart)
                var m = Chapter1Places.Folk[i];
                if (m.Kind == "fisher" && !portOut) continue; // still hiding (or coming out)
                if (m.Kind == "villager" && !Chapter1Village.Rebuilt) { if (f.gameObject.activeSelf) f.gameObject.SetActive(false); continue; } // still in the refugees' camp
                if (m.Kind == "messenger" || m.Kind == "escort")
                {
                    var Qm = Chapter1Quests.Instance;
                    if (Qm == null || !Qm.Has("q_main") || Qm.Has("thebes_in")) { if (f.gameObject.activeSelf) f.gameObject.SetActive(false); continue; } // on the road still (or gone into Thebes)
                    if (Qm.Has("wall_crossed")) continue; // with the Spartan, past the wall (Chapter1Main leads them)
                }
                if (m.Kind == "refugee" && Chapter1Village.Rebuilt) { if (f.gameObject.activeSelf) f.gameObject.SetActive(false); continue; }  // gone home to the village
                float d = 1e9f; foreach (var p in pts) { Vector3 q = p - m.At; q.y = 0f; d = Mathf.Min(d, q.magnitude); }
                bool on = f.gameObject.activeSelf;
                if (on && d > 190f) f.gameObject.SetActive(false);
                else if (!on && d < 150f)
                {
                    f.Controller.enabled = false;
                    f.transform.SetPositionAndRotation(m.At, Quaternion.LookRotation(m.Face));
                    f.Controller.enabled = true;
                    f.gameObject.SetActive(true);
                    if (m.Sit) sit = true;
                }
            }
            if (sit) StartCoroutine(SitDown());
        }

        IEnumerator SitDown()
        {
            for (int tries = 0; tries < 50; tries++)
            {
                bool all = true;
                for (int i = 0; i < Folk.Count; i++)
                {
                    var f = Folk[i];
                    if (f == null || !f.gameObject.activeInHierarchy || !Chapter1Places.Folk[i].Sit || f.InActivity) continue;
                    if (!f.TryActivity(Fighter.ActSitGround)) all = false;
                }
                if (all) yield break;
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ------------------------------------------------------------------ resting
        // Alone: a fire gives an hour of rest (half the life back); a bed as many hours as one chooses (1 to 12, all of
        // it back). Together: everybody must be lying in a bed or sitting at a fire; then the host chooses the hours.
        public const int FireHours = 1;
        enum Rest { None, Choosing, Waiting }
        Rest rest;
        Ch1Thing restAt;
        int hours = 8;
        float restSince;
        Gladiator.Net.NetSession hooked;
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        readonly HashSet<int> resting = new HashSet<int>();   // host: the others who rest
        public bool Resting => rest != Rest.None;
        public int Hours => hours;

        /// <summary>What is within reach of the player and what E would do with it.</summary>
        public (Ch1Thing thing, Fighter man, string label) Near()
        {
            Vector3 p = player.transform.position;
            Ch1Thing best = null; float bd = 1e9f, braw = 1e9f;
            var Qs = Chapter1Quests.Instance;
            foreach (var t in Chapter1Places.Things)
            {
                if (t.Kind == "statue" && (Qs == null || Qs.Has("statue_taken"))) continue;
                if (t.Kind == "pedestal" && (Qs == null || !((Qs.Has("statue_taken") && !Qs.Has("statue_back")) || (Qs.Has("statue_back") && Qs.Has("head_found") && !Qs.Has("head_back"))))) continue;
                if (t.Kind == "head" && (Qs == null || Qs.Has("head_found"))) continue;
                if (t.Kind == "allyloot" && (Chapter1Allies.Instance == null || !Chapter1Allies.Instance.Takeable(t))) continue;
                if ((t.Kind == "bar" || t.Kind == "barred") && (Qs == null || Qs.Has("tower2_open"))) continue;
                if (t.Kind == "naphtha" && (Qs == null || Qs.Has("naphtha"))) continue;
                // the grate: the jars put against it (once Kleandros has said how), and once burnt, the way under it
                if (t.Kind == "grate" && (Qs == null || Qs.Has("wall_crossed") || busy || !(Qs.Has("way_grate") || (Qs.Has("naphtha_taught") && !Qs.Has("naphtha_placed"))))) continue;
                if (t.Kind == "rope" && (Qs == null || !Qs.Has("wall_crossed") || Qs.Has("thebes_in"))) continue;
                if (t.Kind == "chest" && t.Open && Weapon.FindNearestGround(p, Fighter.PickupRadius) != null) continue; // what it held lies there: E picks it up
                Vector3 d = t.Pos - p; float dy = d.y; d.y = 0f;
                float reach = t.Kind == "fire" ? 2.8f : Reach;
                if (Mathf.Abs(dy) > 1.6f || d.magnitude > reach) continue;
                float score = d.magnitude - (t.Kind == "fire" ? 1.2f : 0f);
                if (score < bd) { bd = score; best = t; braw = d.magnitude; }
            }
            Fighter man = null; float md = TalkReach;
            { var mf = Chapter1Foes.Instance != null ? Chapter1Foes.Instance.TalkableMerc(p, TalkReach) : null; if (mf != null) { man = mf; md = Vector3.Distance(mf.transform.position, p); kinds[mf] = "merc"; } }
            { var ef = Chapter1Encounters.Instance != null ? Chapter1Encounters.Instance.Talkable(p, md) : null; if (ef != null) { man = ef; md = Vector3.Distance(ef.transform.position, p); } }
            foreach (var f in Folk) { if (f == null || !f.gameObject.activeInHierarchy) continue; float d = Vector3.Distance(f.transform.position, p); if (d < md) { md = d; man = f; } }
            if (man != null && (best == null || md < braw || best.Kind == "fire")) return (null, man, "HABLAR CON " + man.DisplayName.ToUpperInvariant()); // (someone by the fire: talking first)
            if (best == null) return (null, null, null);
            switch (best.Kind)
            {
                case "chest": return (best, null, best.Open ? "CERRAR EL COFRE" : "ABRIR EL COFRE");
                case "body": return (best, null, "EXAMINAR EL CUERPO");
                case "statue": return (best, null, "CARGAR CON LA ESTATUA DE ARTEMISA");
                case "pedestal": return (best, null, Qs != null && Qs.Has("statue_back") ? "PONER LA CABEZA A LA ESTATUA" : "DEVOLVER LA ESTATUA A SU PEDESTAL");
                case "head": return (best, null, "COGER LO QUE HAY ENVUELTO EN EL TRAPO");
                case "allyloot": return (best, null, Chapter1Allies.Instance != null ? Chapter1Allies.Instance.TakeLabel(best) : "COGERLO");
                case "bar": return (best, null, "QUITAR LA TRANCA DE LA PUERTA");
                case "barred": return (best, null, "ABRIR LA PUERTA");
                case "naphtha": return (best, null, "COGER LAS VASIJAS DE NAFTA");
                case "grate": return (best, null, Qs != null && Qs.Has("way_grate") ? "CRUZAR POR EL RIO, BAJO LA REJA QUEMADA" : "PONER LAS VASIJAS DE NAFTA CONTRA LA REJA");
                case "rope": return (best, null, "LANZAR LA SOGA Y SUBIR LA MURALLA");
                case "bed": return (best, null, online ? "ACOSTARSE A DORMIR" : "DORMIR (ELIGE LAS HORAS)");
                case "fire": return (best, null, online ? "DESCANSAR JUNTO AL FUEGO" : "DESCANSAR JUNTO AL FUEGO (1 HORA)");
                default: return (best, null, "SENTARSE");
            }
        }

        void Update()
        {
            if (player == null || hud == null) return;
            if (Body != null && !Body.KnockedOut) Body.KnockDown(Vector3.forward, 1e5f);
            if ((nearT -= Time.deltaTime) <= 0f) { nearT = 0.5f; Stream(); Port(); Sanctuary(); Trident(); Elders(); GrateGone(); JarsShown(); }
            StrikeJars();
            var n = Net;
            if (n != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = n; if (n != null) n.GameMessage += OnNet; }
            KeepTalk();
            PortHomes();
            if ((ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen) || (Chapter1Allies.Instance != null && Chapter1Allies.Instance.Wrestling)) { if (prompted && hud.PromptOverride != null) { hud.PromptOverride = null; prompted = false; } return; }
            string key = GameInput.UsingGamepad ? "(A) " : "[E] ";
            string label = null;
            Ch1Thing thing = null; Fighter man = null;
            bool seated = player.InActivity;
            var dir = Chapter1Director.Instance;
            bool down = dir != null && dir.Down;
            if (rest != Rest.None && (!player.InActivity || down)) EndRest(false); // got up (or was struck down)
            if (busy || down) label = null;
            else if (rest == Rest.Choosing)
            {
                if (GameInput.StepLeftPressed) hours = Mathf.Max(1, hours - 1);
                if (GameInput.StepRightPressed) hours = Mathf.Min(12, hours + 1);
                string who = online ? "TODOS DESCANSAN.  " : "";
                hud.PromptOverride = who + "DORMIR  < " + hours + (hours == 1 ? " HORA" : " HORAS") + " >    A/D CAMBIAR    " + key.Trim() + " DORMIR    Q CANCELAR";
                prompted = true;
                if (GameInput.Paused) return;
                if (GameInput.BackPressed) { player.StopActivity(); EndRest(true); return; }
                if (GameInput.InteractPressed && Time.time - restSince > 0.3f) { if (online) { Net?.Send("C1SLP", hours.ToString()); } StartCoroutine(Sleep(hours)); }
                return;
            }
            else if (rest == Rest.Waiting)
            {
                // together: the others are not all resting yet (or the host chooses)
                label = "LEVANTARSE";
                bool all = Net != null && Net.IsHost && resting.Count >= Net.Players.Count - 1;
                if (all) { rest = Rest.Choosing; restSince = Time.time; return; }
                hud.PromptOverride = (Net != null && Net.IsHost ? "ESPERANDO A QUE TODOS DESCANSEN (" + (resting.Count + 1) + "/" + Net.Players.Count + ")" : "DESCANSANDO: EL ANFITRION ELEGIRA LAS HORAS CUANDO TODOS DESCANSEN") + "    " + key.Trim() + " LEVANTARSE";
                prompted = true;
                if (!GameInput.Paused && GameInput.InteractPressed && Time.time - restSince > 0.3f) { player.StopActivity(); EndRest(true); }
                return;
            }
            else if (seated) label = "LEVANTARSE";
            else if (!Chapter1Crossings.Busy && player.IsAlive && !player.KnockedOut && player.Mounted == null && player.DismountAnim >= 1f && !(hud.InfoOpen || GameHUD.ForceInfo || GameHUD.MapOpen)) (thing, man, label) = Near();
            if (label != null) { hud.PromptOverride = key + label; prompted = true; }
            else if (prompted) { prompted = false; if (hud.PromptOverride != null && (hud.PromptOverride.StartsWith(key) || hud.PromptOverride.Contains("DORMIR") || hud.PromptOverride.Contains("DESCANSA"))) hud.PromptOverride = null; }
            if (label == null || busy || GameInput.Paused || !GameInput.InteractPressed) return;
            if (seated) { player.StopActivity(); return; }
            if (man != null) { OpenTalk(man); return; }
            Use(thing);
        }

        /// <summary>Does what E does with <paramref name="t"/> (public for the tests).</summary>
        public void Use(Ch1Thing t)
        {
            if (t == null) return;
            switch (t.Kind)
            {
                case "chest": StartCoroutine(Lid(t)); break;
                case "body": Examine(); break;
                case "statue": TakeStatue(); break;
                case "pedestal": { var Qp = Chapter1Quests.Instance; if (Qp != null && Qp.Has("statue_back")) HeadBack(); else StatueBack(); } break;
                case "head": TakeHead(); break;
                case "allyloot": Chapter1Allies.Instance?.Take(t); break;
                case "bar": Chapter1Quests.Instance?.Set("tower2_open"); hud?.ShowMessage("QUITAS LA TRANCA: LA PUERTA DE LA TORRE SE ABRE", 2.5f); Debug.Log("[CH1] the cliff tower's door unbarred"); break;
                case "barred": hud?.ShowMessage("LA PUERTA NO CEDE: ESTA ATRANCADA POR DENTRO", 2.5f); Gladiator.Audio.AudioManager.At3D("door_open", t.Pos, 0.3f); break;
                case "naphtha": { var Qn = Chapter1Quests.Instance; bool quiet = Chapter1Foes.Instance != null && Chapter1Foes.Instance.FortQuiet; if (quiet && Qn != null && Qn.Has("fort_stealth")) Qn.Set("fort_unseen"); Qn?.Set("q_naphtha"); Qn?.Set("naphtha"); hud?.ShowMessage("CARGAS CON EL BOTIN DE ARSAMES: PLATA PERSA Y DOS VASIJAS DE NAFTA QUE HUELEN A BREA Y A AZUFRE" + (quiet ? ". NADIE TE HA VISTO... TODAVIA" : ""), 3.5f); Debug.Log($"[CH1] the naphtha taken (unseen {quiet})"); } break;
                case "grate":
                {
                    var Qg = Chapter1Quests.Instance;
                    if (Qg != null && Qg.Has("way_grate")) Chapter1Main.Instance?.Offer("grate", "LA REJA DEL RIO", "LA REJA QUEMADA DEJA PASO BAJO LA MURALLA, CON EL AGUA AL PECHO.");
                    else PlaceJars();
                }
                break;
                case "rope": { var mm = Chapter1Main.Instance; string no = mm != null ? mm.RopeBlock() : "AHORA NO"; if (no != null) hud?.ShowMessage(no, 3f); else StartCoroutine(mm.Climb()); } break;
                case "bed":
                case "fire":
                    StartRest(t);
                    break;
                default:
                    if (!player.TryActivityAt(Fighter.ActChair, t.Seat, t.Stand)) hud?.ShowMessage("AHORA NO", 1.2f);
                    break;
            }
        }

        void StartRest(Ch1Thing t)
        {
            var foes = Chapter1Foes.Instance;
            if (foes != null && foes.Threat(player.transform.position)) { hud?.ShowMessage("NO PUEDES DESCANSAR CON ENEMIGOS CERCA", 2f); return; }
            bool ok;
            if (t.Kind == "bed") ok = player.TryActivityAt(Fighter.ActLie, t.Seat, t.Stand);
            else
            {
                Vector3 to = t.Pos - player.transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f) player.SetFacing(to);
                ok = player.TryActivity(Fighter.ActSitGround);
            }
            if (!ok) { hud?.ShowMessage("AHORA NO", 1.2f); return; }
            restAt = t;
            restSince = Time.time;
            var dir = Chapter1Director.Instance;
            if (dir != null) dir.RestSpot = t.Kind == "bed" ? t.Stand + Vector3.up * 0.2f : player.transform.position + Vector3.up * 0.2f; // where one comes back after a fall
            if (online)
            {
                rest = Rest.Waiting;
                Net?.Send("C1RST", "1");
                Debug.Log($"[CH1] resting ({t.Kind} in {t.Where}): waiting for the others");
            }
            else if (t.Kind == "bed") { rest = Rest.Choosing; hours = Mathf.Clamp(hours, 1, 12); }
            else StartCoroutine(Sleep(FireHours));
        }

        void EndRest(bool tell)
        {
            if (rest == Rest.None) return;
            rest = Rest.None;
            restAt = null;
            if (prompted && hud != null) { hud.PromptOverride = null; prompted = false; }
            if (tell && online) Net?.Send("C1RST", "0");
        }

        void OnNet(int from, string type, string payload)
        {
            if (type == "C1RST") { if (payload == "1") resting.Add(from); else resting.Remove(from); }
            else if (type == "C1SLP" && int.TryParse(payload, out int h) && rest != Rest.None) StartCoroutine(Sleep(h));
        }

        void OnDestroyNet() { if (hooked != null) hooked.GameMessage -= OnNet; }

        /// <summary>For the tests: chooses <paramref name="h"/> hours in the bed's chooser (as A/D and E would).</summary>
        public void DebugSleep(int h) { if (rest == Rest.Choosing) { hours = h; StartCoroutine(Sleep(h)); } }
        public bool Choosing => rest == Rest.Choosing;

        /// <summary>A Persian camp's chest opened with none of them standing there: plundered (for Kleandros).</summary>
        void Plunder(Ch1Thing t)
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null || t.Where == null || System.Array.IndexOf(Chapter1Quests.PersianCamps, t.Where) < 0 || Q.Has("raided_" + t.Where)) return;
            if (Chapter1Foes.Instance != null && !Chapter1Foes.Instance.CampClear(t.Where))
            {
                if (Q.Active("raids")) StartCoroutine(Later(2.4f, () => hud?.ShowMessage("QUEDAN PERSAS EN PIE: ACABA CON ELLOS PARA QUE CUENTE EL SAQUEO", 3f)));
                return;
            }
            if (Q.Active("raids")) StartCoroutine(Later(2.4f, () => Q.Plundered(t.Where))); else Q.Plundered(t.Where);
        }
        IEnumerator Later(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        /// <summary>The chest's window: what it holds, one line each; take a thing, or all; closing leaves the rest in it.</summary>
        public void ChestWindow(Ch1Thing t, string said) => ShowChest(t, said, player, hud);
        /// <summary>(Chapter III's chests too.)</summary>
        public static void ShowChest(Ch1Thing t, string said, Fighter player, GameHUD hud)
        {
            var inside = Chapter1Loot.Look(t);
            var opts = new List<ChoiceMenu.Option>();
            foreach (var e0 in inside)
            {
                var e = e0;
                opts.Add(new ChoiceMenu.Option { Label = Chapter1Loot.Label(e), Blurb = Chapter1Loot.Blurb(e), OnChoose = () =>
                {
                    int sel = ChoiceMenu.Instance != null ? ChoiceMenu.Instance.Selected : 0;
                    string got = Chapter1Loot.Take(t, player, e);
                    ShowChest(t, got ?? "NO TE CABE EN LA MOCHILA: DEJA ALGO O EQUIPATELO (I).", player, hud);
                    ChoiceMenu.Instance?.Select(sel);
                } });
            }
            if (inside.Count > 1)
                opts.Add(new ChoiceMenu.Option { Label = "TOMAR TODO", OnChoose = () =>
                {
                    var got = new List<string>(); int left = 0, d0 = Chapter1Loot.Drachmas;
                    foreach (var e in new List<string>(inside)) { var g = Chapter1Loot.Take(t, player, e); if (g != null) got.Add(g.Split(new[] { "   (TIENES" }, System.StringSplitOptions.None)[0]); else left++; }
                    if (left == 0) { ChoiceMenu.Instance?.Close(); hud?.ShowMessage("TOMAS " + (got.Count == 1 ? "UNA COSA" : got.Count + " COSAS") + (Chapter1Loot.Drachmas > d0 ? "   +" + (Chapter1Loot.Drachmas - d0) + " DRACMAS (TIENES " + Chapter1Loot.Drachmas + ")" : ""), 3.5f); }
                    else ShowChest(t, "TOMAS: " + string.Join(", ", got) + ". LO DEMAS NO TE CABE.", player, hud);
                } });
            opts.Add(new ChoiceMenu.Option { Label = "CERRAR", OnChoose = () => ChoiceMenu.Instance?.Close() });
            if (inside.Count == 0 && said == null) said = "EL COFRE ESTA VACIO.";
            ChoiceMenu.Ensure().Open("COFRE   (TIENES " + Chapter1Loot.Drachmas + " DRACMAS)", opts, () => { }, said);
            Debug.Log($"[CH1] chest window {t.Key}: {string.Join(", ", inside)}");
        }

        IEnumerator Lid(Ch1Thing t)
        {
            busy = true;
            bool open = !t.Open;
            t.Open = open;
            Gladiator.Audio.AudioManager.At3D("door_open", t.Pos, 0.7f);
            float a0 = open ? 0f : -105f, a1 = open ? -105f : 0f;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f) { if (t.Lid != null) t.Lid.localRotation = Quaternion.Euler(Mathf.Lerp(a0, a1, Mathf.SmoothStep(0f, 1f, k)), 0f, 0f); yield return null; }
            if (t.Lid != null) t.Lid.localRotation = Quaternion.Euler(a1, 0f, 0f);
            if (open) { ChestWindow(t, null); Plunder(t); }
            Debug.Log($"[CH1] chest in {t.Where} {(open ? "opened" : "closed")}");
            busy = false;
        }

        /// <summary>The hours go by: a fade, the clock forward, the wounds closed (a bed: all of them; a fire: half).</summary>
        IEnumerator Sleep(int h)
        {
            busy = true;
            bool bed = restAt != null && restAt.Kind == "bed";
            if (prompted && hud != null) { hud.PromptOverride = null; prompted = false; }
            var foes = Chapter1Foes.Instance;
            if (foes != null) yield return foes.FadeTo(1f, 0.6f);
            float before = player.Health.Current;
            player.Health.Heal(bed ? player.Health.Max : player.Health.Max * 0.5f);
            Chapter1.Advance(h);
            Slept++;
            yield return new WaitForSecondsRealtime(0.8f);
            if (foes != null) yield return foes.FadeTo(0f, 0.8f);
            Chapter1Saver.Instance?.Save();
            hud?.ShowMessage((bed ? "HAS DORMIDO " : "HAS DESCANSADO ") + h + (h == 1 ? " HORA" : " HORAS") + " (" + Journey.Clock(Chapter1.Hour) + ")" + (bed ? ": TUS HERIDAS SE HAN CERRADO" : ": RECUPERAS PARTE DE TUS FUERZAS") + (Chapter1Saver.Instance != null ? "   -   PARTIDA GUARDADA" : ""), 3.5f);
            Debug.Log($"[CH1] {(bed ? "slept" : "rested by the fire")} {h} h: hp {before:0} -> {player.Health.Current:0}/{player.Health.Max:0}, hour {Chapter1.Hour:0.0} day {Chapter1.Day}");
            // rested: still lying (or sitting) there; E to get up
            rest = Rest.None;
            if (online) { resting.Clear(); Net?.Send("C1RST", "0"); }
            busy = false;
        }

        // ------------------------------------------------------------------ talking (and the side quests)
        public const string RuinsAsk = "¿LAS RUINAS DEL OESTE? CUENTAN LOS VIEJOS QUE BAJO LA FORTALEZA DE MICENAS DUERME UN REY CON SU ESPADA: LA ESPADA DE MICENAS, QUE NADIE HA VUELTO A VER.";
        static readonly string[] FriendAsk =
        {
            "MI VIEJO AMIGO EUMEO VIVE EN EL PUERTO PESQUERO, AL ESTE, DONDE EL CAMINO DE LA COSTA LLEGA AL MAR. SIEMPRE NOS MANDABA PESCADO SALADO...",
            "HACE DIAS QUE NO SE NADA DE EL, Y DICEN QUE HAY PERSAS POR LA COSTA. SI PASAS POR ALLI, ESPARTANO, VE A VERLO. HAZLO POR MI.",
        };
        static readonly string[] MercLines =
        {
            "PELEAMOS PARA QUIEN PAGA. HOY NO PAGA NADIE, ASI QUE DESCANSAMOS.",
            "LOS PERSAS PAGAN EN ORO, PERO TRATAN A LOS SUYOS COMO A PERROS. LOS GRIEGOS PAGAN POCO Y TARDE.",
            "EN TEBAS NO DEJAN ENTRAR A NADIE CON PINTA DE ESPARTANO. A NOSOTROS, SI: UN MERCENARIO NO ES DE NADIE.",
        };
        static readonly string[] EscortLines =
        {
            "LLEVAMOS TRES DIAS DE CAMINO. TEBAS NO PUEDE ESTAR MUY LEJOS.",
            "SI TEBAS SE HA VENDIDO A JERJES, MAS NOS VALE QUE NO NOS RECONOZCAN.",
            "LEONIDAS CONFIA EN PANTITES. Y PANTITES CONFIA EN TI. NO LO DEFRAUDES.",
        };
        static readonly string[] HunterAsk =
        {
            "ESPARTANO, AYUDANOS. NUESTRO HERMANO LISIAS SALIO TRAS UN LOBO HERIDO Y NO HA VUELTO.",
            "UN PASTOR LO VIO POR ULTIMA VEZ JUNTO AL ALTAR DE HERMES, EN EL CAMINO DE LA MONTAÑA, AL SUR DEL MIRADOR DE LA CORNISA. SI ESTA HERIDO, HABRA DEJADO RASTRO.",
        };
        static readonly string[] HunterWait =
        {
            "EL ALTAR DE HERMES ESTA JUNTO AL CAMINO DE LA MONTAÑA, AL SUR DEL MIRADOR DE LA CORNISA. DESDE ALLI, SIGUE SU RASTRO.",
            "LISIAS ES TERCO COMO UNA MULA. NO DEJARIA ESCAPAR A UN LOBO HERIDO.",
            "SI LO ENCUENTRAS, DILE QUE VUELVA. LA CENA SE ENFRIA.",
        };
        static readonly string[] HunterAfter =
        {
            "LO ENTERRAREMOS COMO MERECE. QUE HERMES GUIE SU SOMBRA.",
            "ESOS LOBOS... SI ACABAS CON EL GRANDE, LISIAS DESCANSARA MEJOR.",
            "GRACIAS, ESPARTANO. AL MENOS SABEMOS DONDE ESTA.",
        };
        static readonly string[] RefugeeAsk =
        {
            "LOS BANDIDOS DE LYKOS QUEMARON NUESTRAS GRANJAS. SU CAMPAMENTO ESTA AL SUR DEL CAMINO DE LA MONTAÑA. ACABA CON ELLOS, TE LO RUEGO.",
            "ME LO QUITARON TODO: EL GANADO, LA COSECHA, LA CASA. SU JEFE SE LLAMA LYKOS. MATALO, ESPARTANO.",
            "MI MARIDO MURIO DEFENDIENDO NUESTRA CASA. LOS BANDIDOS SIGUEN AHI, EN LA MONTAÑA. ELIMINALOS, POR LOS DIOSES.",
            "NO PODEMOS VOLVER A NUESTRAS TIERRAS MIENTRAS LYKOS Y LOS SUYOS SIGAN EN LA MONTAÑA. AYUDANOS.",
        };
        static readonly string[] RefugeeAfter =
        {
            "GRACIAS A TI PODREMOS VOLVER A CASA, ESPARTANO.",
            "QUE LOS DIOSES TE LO PAGUEN. NOSOTROS NO TENEMOS CON QUE.",
            "SEMBRAREMOS OTRA VEZ. Y NOS ACORDAREMOS DE TU NOMBRE.",
        };

        /// <summary>Says <paramref name="lines"/> one after the other in the dialogue box.</summary>
        IEnumerator Speak(string who, string[] lines)
        {
            foreach (var l in lines)
            {
                float secs = Mathf.Clamp(l.Length * 0.06f, 3.5f, 7f);
                if (hud.Dialogue != null) hud.Dialogue.Say(who, l, secs); else hud.ShowMessage(who + ": " + l, secs);
                yield return new WaitForSeconds(secs);
            }
        }

        string Pick(Fighter man, string[] lines)
        {
            said.TryGetValue(man, out string last);
            string line = lines[Random.Range(0, lines.Length)];
            for (int k = 0; k < 6 && line == last && lines.Length > 1; k++) line = lines[Random.Range(0, lines.Length)];
            said[man] = line;
            return line;
        }

        /// <summary>Talks about the quests with one of the people of the map, at once (the tests): his lines are said
        /// in the dialogue box.</summary>
        public void Talk(Fighter man)
        {
            var say = Answer(man);
            if (say != null) talking = StartCoroutine(Speak(man.DisplayName.ToUpperInvariant(), say));
            Talks++;
        }

        /// <summary>What one of the people of the map answers about the quests (and what it sets going); null when it
        /// is a scene of its own (the rite, the thanks, the trident given back).</summary>
        string[] Answer(Fighter man)
        {
            kinds.TryGetValue(man, out string kind);
            var Q = Chapter1Quests.Instance;
            Vector3 to = player.transform.position - man.transform.position; to.y = 0f;
            if (!man.InActivity && to.sqrMagnitude > 0.01f) man.SetFacing(to);
            string[] say = null;
            if (talking != null) StopCoroutine(talking);
            switch (kind)
            {
                case "sage":
                    if (Q != null && !Q.Has("sage_met"))
                    {
                        Q.Set("sage_met");
                        say = new[]
                        {
                            "SOY EUDORO. HACE AÑOS ENSEÑABA EN TEBAS, HASTA QUE A LOS SEÑORES DE LA CIUDAD DEJARON DE GUSTARLES MIS PREGUNTAS. AHORA LE PREGUNTO A LAS ESTRELLAS: CONTESTAN MENOS, PERO NO MIENTEN.",
                            "VUELVE A VERME DE VEZ EN CUANDO, ESPARTANO. ESTOY TRABAJANDO EN ALGO EN LO QUE UN BRAZO COMO EL TUYO ME VENDRIA BIEN... PERO TODAVIA NO ES EL MOMENTO.",
                        };
                    }
                    else say = new[] { Pick(man, SageLines) };
                    break;
                case "hunter":
                    if (Q == null) { say = new[] { Pick(man, HunterWait) }; break; }
                    if (!Q.Has("q_hunter")) { say = HunterAsk; Q.Set("q_hunter"); }
                    else if (Q.Stage("hunter") == 3) { say = new[] { "¿MUERTO? ¿EN LA CUEVA DE LOS LOBOS?... ASI QUE FUERON ELLOS.", "GRACIAS, ESPARTANO. NO LO OLVIDAREMOS. TOMA ESTO PARA EL CAMINO: ES CARNE SECA, NO TENEMOS OTRA COSA." }; Q.Set("hunters_told"); player.Health.Heal(player.Health.Max * 0.25f); }
                    else say = new[] { Pick(man, Q.Done("hunter") ? HunterAfter : HunterWait) };
                    break;
                case "refugee":
                case "villager":
                    // Lykos dead: whoever of them one tells first (Nicias too, whom the quest sends one back to) thanks him
                    if (Q != null && Q.Stage("bandits") == 2 && kind == "refugee") { say = new[] { "¿LYKOS HA MUERTO? ¡LOS DIOSES TE BENDIGAN, ESPARTANO!", "PODREMOS VOLVER A NUESTRAS CASAS. CONTAREMOS A NUESTROS HIJOS LO QUE HICISTE." }; Q.Set("refugees_told"); break; }
                    if (IsNicias(man) && NiciasTopic() != null) return NiciasAnswer(man);
                    if (man.DisplayName == "Cleon" && Q != null && Q.Has("village_rebuilt") && !Q.Has("wall_crossed"))
                    {
                        if (!Q.Has("way_cart")) Q.Set("way_cart");
                        Chapter1Main.Instance?.Offer("cart", "CLEON", "LLEVO TRIGO A TEBAS CADA POCOS DIAS, Y LOS GUARDIAS YA NI MIRAN LA CARGA. AL ANOCHECER TE ESCONDO BAJO LA PAJA Y CRUZAMOS LAS PUERTAS COMO SI NADA. TUS AMIGOS NO CABEN: QUE ESPEREN FUERA TU SOGA.");
                        return null;
                    }
                    if (Q == null) { say = new[] { Pick(man, RefugeeAsk) }; break; }
                    if (Q.Stage("bandits") == 2) { say = new[] { "¿LYKOS HA MUERTO? ¡LOS DIOSES TE BENDIGAN, ESPARTANO!", "PODREMOS VOLVER A NUESTRAS CASAS. CONTAREMOS A NUESTROS HIJOS LO QUE HICISTE." }; Q.Set("refugees_told"); }
                    else if (Q.Done("bandits")) say = Chat(man, RefugeeAfter);
                    else
                    {
                        // whoever one asks, they all want the same: the bandits gone
                        int i = Folk.IndexOf(man);
                        say = new[] { RefugeeAsk[Mathf.Abs(i) % RefugeeAsk.Length] };
                        Q.Set("q_bandits");
                    }
                    break;
                case "priestess":
                    if (Q == null) { say = new[] { Pick(man, AcolyteLines) }; break; }
                    if (!Q.Has("q_artemis")) { say = PriestessAsk; Q.Set("q_artemis"); }
                    else if (Q.Stage("artemis") == 0) say = new[] { Pick(man, PriestessWait) };
                    else if (Q.Stage("artemis") == 1) say = new[] { "¡LA TRAES! ¡LOS DIOSES SEAN ALABADOS! PONLA EN SU PEDESTAL, ENTRE LAS COLUMNAS DEL TEMPLO." };
                    else if (Q.Stage("artemis") == 2) say = new[] { Pick(man, PriestessHead) };
                    else if (Q.Stage("artemis") == 3) say = new[] { "¡SU CABEZA! ¡LA HAS ENCONTRADO! PONSELA, ESPARTANO: QUE LA DIOSA VUELVA A MIRARNOS." };
                    else if (Q.Stage("artemis") == 4) { if (!riting) StartCoroutine(Rite()); return null; }
                    else say = new[] { Pick(man, PriestessAfter) };
                    break;
                case "acolyte":
                    say = Chat(man, Q != null && Q.Done("artemis") ? PriestessAfter : AcolyteLines);
                    break;
                case "fisher":
                    if (man.DisplayName == "Teon" && Q != null && Q.Has("trident_back") && !Q.Has("wall_crossed"))
                    {
                        if (!Q.Has("way_boat")) Q.Set("way_boat");
                        Chapter1Main.Instance?.Offer("boat", "TEON", "LA MEJOR BARCA DEL PUERTO, ESPARTANO: TE LA DEBEMOS, TRAJISTE DE VUELTA EL TRIDENTE. LA MURALLA DE BEOCIA ACABA EN EL MAR: DE NOCHE, CON LOS REMOS ENVUELTOS EN TRAPOS, TE DEJO EN LA PLAYA DEL OTRO LADO.");
                        return null;
                    }
                    if (man == Elder && Q != null && Q.Has("port_free") && !Q.Has("port_thanked")) { if (!thanking) StartCoroutine(Thanks()); return null; }
                    if (man == Elder && Q != null && Q.Has("port_thanked"))
                    {
                        if (!Q.Has("q_trident")) { say = TridentAsk; Q.Set("q_trident"); break; }
                        if (Q.Stage("trident") == 0) { say = new[] { Pick(man, TridentWait) }; break; }
                        if (Q.Stage("trident") == 1) { if (HoldsTrident) { StartCoroutine(TridentBack()); return null; } say = new[] { "¿Y EL TRIDENTE, ESPARTANO? TRAEMELO EN TUS MANOS." }; break; }
                    }
                    say = Q != null && Q.Has("port_free") ? Chat(man, FisherAfter) : new[] { Pick(man, FisherAfter) };
                    break;
                case "merc":
                    if (man.DisplayName.StartsWith("Kleandros") && Q != null && KleandrosTopic(Q) != null) { var ka = KleandrosAnswer(man); if (ka != null) return ka; }
                    say = new[] { Pick(man, MercLines) };
                    break;
                case "messenger":
                    return MessengerAnswer(man);
                case "escort":
                    say = new[] { Pick(man, EscortLines) };
                    break;
                default:
                    bool ally = kind == "ally";
                    if (Q != null && man.DisplayName.StartsWith("Dienekes") && !Q.Has("q_ruins")) { say = new[] { RuinsAsk, "DICEN QUE QUIEN LA ENCUENTRE NO CONOCERA LA DERROTA. SI VAS HACIA EL OESTE, NO PIERDES NADA POR MIRAR." }; Q.Set("q_ruins"); }
                    else if (Q != null && man.DisplayName.StartsWith("Agis") && !Q.Has("q_friend")) { say = FriendAsk; Q.Set("q_friend"); }
                    else if (Q != null && Q.Active("ruins") && Random.value < 0.5f) say = new[] { "LAS RUINAS ESTAN AL OESTE, SUBIENDO POR EL CAMINO DE LA MONTAÑA. TEN CUIDADO CON LAS SOMBRAS." };
                    else if (Q != null && Q.Done("lord") && Random.value < 0.4f) say = new[] { "¿HAS VENCIDO AL SEÑOR DE MICENAS? LOS DIOSES TE SONRIEN, ESPARTANO." };
                    else say = Chat(man, ally ? AllyLines : SpartanLines);
                    break;
            }
            return say;
        }
        Coroutine talking;

        /// <summary>What the Spartan can bring up with Kleandros now (null: nothing).</summary>
        static string KleandrosTopic(Chapter1Quests Q)
        {
            if (Q.Has("naphtha") && !Q.Has("naphtha_taught")) return "TRAIGO EL BOTIN DE ARSAMES.";
            if (Q.Has("skirm0_persians") && !Q.Has("mercs_paid")) return "¿TIENES TRABAJO PARA UN ESPARTANO?";
            if (!Q.Has("q_mercs")) return "¿TIENES TRABAJO PARA UN ESPARTANO?";
            if (!Q.Has("skirm0_mercs")) return "SOBRE TUS HOMBRES...";
            if (!Q.Has("mercs_paid")) return "TUS HOMBRES ESTAN A SALVO, KLEANDROS.";
            if (!Q.Has("q_raids")) return "¿QUE TRABAJO TIENES PARA MI?";
            if (!Q.Has("raids_paid")) return Q.Has("raid3") ? "TRES CAMPAMENTOS PERSAS SAQUEADOS." : "SOBRE LOS CAMPAMENTOS PERSAS...";
            if (!Q.Has("naphtha")) return "SOBRE EL GRAN CAMPAMENTO PERSA...";
            return null;
        }

        /// <summary>Kleandros waits to hear how the Spartan will go to the great camp (alone or with four of his).</summary>
        public static bool KleandrosAsks(Chapter1Quests Q) => Q != null && Q.Has("raids_paid") && !Q.Has("naphtha") && !Q.Has("fort_stealth") && !Q.Has("fort_band");

        static readonly string FortBrief = "LOS PERSAS GUARDAN SU BOTIN EN SU GRAN CAMPAMENTO: UNA EMPALIZADA ENTRE LA TORRE VIGIA Y LA MURALLA, TE LA MARCO EN EL MAPA. LA MANDA ARSAMES, UN CAPITAN DE LOS INMORTALES. Y ENTRE EL BOTIN HAY NAFTA, FUEGO PERSA: DERRITE EL HIERRO... COMO EL DE LA REJA DEL RIO, BAJO LA MURALLA. AYUDAME A QUITARSELO.";

        /// <summary>Kleandros, the mercenaries' chief, and his three tasks: his men in a fight by the road (his camp, and
        /// his word that there is more work); three Persian camps plundered (his men's sword and bow); the great camp's
        /// plunder, alone and unseen or with four of his men (his clothes, the naphtha and how to use it).</summary>
        string[] KleandrosAnswer(Fighter man)
        {
            var Q = Chapter1Quests.Instance;
            var foes = Chapter1Foes.Instance;
            // the third: the plunder brought
            if (Q.Has("naphtha") && !Q.Has("naphtha_taught"))
            {
                bool unseen = Q.Has("fort_unseen"), band = foes != null && foes.Band.Count > 0;
                int alive = band ? foes.BandAlive : 0;
                foes?.DismissBand();
                bool clothes = !Q.Has("disguise");
                Q.Set("naphtha_taught");
                if (clothes) Q.Set("disguise");
                Gladiator.Progression.Experience.Gain(unseen ? 220 : 160, unseen ? "el botin de Arsames, sin que te vieran" : "el botin de Arsames");
                Debug.Log($"[CH1] Kleandros got the plunder (unseen={unseen}, his men back {alive}/{(band ? 4 : 0)}) and taught the naphtha");
                var l = new List<string> { "¡EL BOTIN DE ARSAMES! LO HAS SACADO DE SU PROPIO CAMPAMENTO, BAJO SUS BARBAS." };
                if (unseen) l.Add("¿Y NADIE TE VIO? NI UN CUERNO, NI UN GRITO... ERES UNA SOMBRA, ESPARTANO.");
                else if (band) l.Add(alive == 4 ? "Y ME DEVUELVES A MIS CUATRO HOMBRES ENTEROS. NO ES POCA COSA." : alive > 0 ? "VUELVEN " + alive + " DE LOS MIOS. LOS OTROS SABIAN A LO QUE IBAN: ES EL OFICIO." : "NINGUNO DE LOS MIOS HA VUELTO... SABIAN A LO QUE IBAN. ES EL OFICIO.");
                l.Add(clothes ? "LA PLATA, PARA MIS HOMBRES. LA NAFTA, PARA TI. Y TOMA ESTO: CAPAS GRISES Y TUNICAS REMENDADAS, PARA TI Y PARA ESOS CUATRO QUE TE ESPERAN. CON ESO, EN TEBAS NADIE OS MIRARA DOS VECES."
                              : "LA PLATA, PARA MIS HOMBRES. LA NAFTA, PARA TI.");
                l.Add("AHORA ESCUCHA, QUE ESTO NO SE APRENDE DOS VECES: VE A LA REJA DEL RIO, BAJO LA MURALLA, Y PON LAS VASIJAS CONTRA LOS BARROTES (" + (GameInput.UsingGamepad ? "A" : "E") + "). APARTATE UN PASO Y ROMPELAS DE UN GOLPE CON TU ARMA: LA CHISPA DEL HIERRO HACE EL RESTO. NADA DE ANTORCHAS, QUE ARDES TU CON ELLA.");
                return l.ToArray();
            }
            // sided with the Persians against his men: no work, only the clothes, for money
            if (Q.Has("skirm0_persians") && !Q.Has("mercs_paid"))
                return new[] { "¿TE ATREVES A VOLVER? PELEASTE CON LOS PERSAS CONTRA MIS HOMBRES. NO TENGO TRABAJO PARA TI, NI ROPA DE LOS NUESTROS: ESA NO SE VENDE, SE GANA. SI QUIERES ALGO, MIRA LO QUE VENDO." };
            // the first: his men by the road
            if (!Q.Has("q_mercs"))
            {
                Q.Set("q_mercs");
                if (Q.Has("skirm0_mercs")) return FirstPaid();
                return new[] { "¿UN ESPARTANO PIDIENDO TRABAJO A UN MERCENARIO? LOS TIEMPOS CAMBIAN.", "TRES DE MIS HOMBRES ANDAN A GOLPES CON UNOS PERSAS JUNTO AL CAMINO DEL CENTRO, AL SUR. AYUDALOS, Y HABLAREMOS DE TRABAJO." };
            }
            if (!Q.Has("skirm0_mercs")) return new[] { "MIS HOMBRES SIGUEN PELEANDO JUNTO AL CAMINO DEL CENTRO. VE, ESPARTANO." };
            if (!Q.Has("mercs_paid")) return FirstPaid();
            // the second: three Persian camps
            if (!Q.Has("q_raids"))
            {
                Q.Set("q_raids");
                Debug.Log($"[CH1] Kleandros asked for three Persian camps ({Q.Raided} already)");
                return new[] { "LOS PERSAS HAN SEMBRADO CAMPAMENTOS POR TODA ESTA TIERRA: TIENDAS ROJAS, UN FUEGO, Y LO QUE ROBAN A LOS GRIEGOS GUARDADO EN UN COFRE.",
                               "TE LOS HE MARCADO EN EL MAPA. ARRASA TRES, VACIA SUS COFRES Y VUELVE. LO QUE HAYA EN ELLOS ES TUYO; Y LO QUE TE DE YO, TAMBIEN." };
            }
            if (!Q.Has("raids_paid"))
            {
                if (!Q.Has("raid3")) return new[] { "LLEVAS " + Q.Raided + " DE TRES. ACABA CON TODOS LOS DE UN CAMPAMENTO Y VACIA SU COFRE: ESO CUENTA. ESTAN EN TU MAPA, LAS TIENDAS ROJAS." };
                Q.Set("raids_paid");
                Gladiator.Progression.Experience.Gain(120, "tres campamentos persas");
                Chapter1Loot.Drachmas += 40; hud?.ShowMessage("+40 DRACMAS (TIENES " + Chapter1Loot.Drachmas + ")", 3.5f);
                string got = Give(WeaponLibrary.MercSword, man) + " Y " + Give(WeaponLibrary.MercBow, man);
                Q.Set("q_naphtha");
                Debug.Log($"[CH1] Kleandros paid the three camps: {got}");
                return new[] { "¡TRES CAMPAMENTOS! LOS PERSAS YA HABLAN DE UN DEMONIO ESPARTANO EN LAS COLINAS.",
                               "TOMA: UNA ESPADA Y UN ARCO DE LOS NUESTROS, LOS MEJORES QUE TENEMOS. " + got + ".",
                               "Y AHORA, LO GRANDE. " + FortBrief, "¿COMO QUIERES HACERLO? ¿SOLO, EN SILENCIO, O CON CUATRO DE MIS HOMBRES?" };
            }
            if (KleandrosAsks(Q)) return new[] { FortBrief, "¿COMO QUIERES HACERLO? ¿SOLO, EN SILENCIO, O CON CUATRO DE MIS HOMBRES?" };
            if (!Q.Has("naphtha")) return new[] { Q.Has("fort_band") ? "MIS CUATRO VAN CONTIGO. EL GRAN CAMPAMENTO ESTA ENTRE LA TORRE VIGIA Y LA MURALLA: ENTRAD POR LA PUERTA Y QUE NO QUEDE UN PERSA EN PIE." : "DE NOCHE, ESPARTANO: LOS DE LA PUERTA DUERMEN SENTADOS JUNTO AL FUEGO, Y POR EL ESTE HAY UNA BRECHA EN LA EMPALIZADA. AGACHADO, Y LA DAGA POR LA ESPALDA." };
            return null;

            string[] FirstPaid()
            {
                Q.Set("mercs_paid");
                Gladiator.Progression.Experience.Gain(80, "los mercenarios de Kleandros");
                Chapter1Loot.Drachmas += 20; hud?.ShowMessage("+20 DRACMAS (TIENES " + Chapter1Loot.Drachmas + ")", 3.5f);
                Debug.Log("[CH1] Kleandros paid his debt: his camp on the map, more work to come");
                return new[] { "ME HAN CONTADO COMO PELEASTE. UN ESPARTANO QUE AYUDA A UNOS MERCENARIOS... LOS DIOSES SE RIEN.",
                               "TE DEBO UNA, Y KLEANDROS PAGA SUS DEUDAS. ESTE CAMPAMENTO ES TU CASA: TE LO MARCO EN EL MAPA.",
                               "Y VUELVE A VERME: TENGO MAS TRABAJO PARA UN BRAZO COMO EL TUYO, Y LO PAGO BIEN." };
            }
        }

        /// <summary>One of Kleandros's arms: into the backpack, or at his feet if it does not fit.</summary>
        string Give(WeaponStats ws, Fighter man)
        {
            string key = Pack.KeyOf(ws);
            if (Pack.Receive(key)) return ws.Name.ToUpperInvariant() + " (A TU MOCHILA)";
            var w = WeaponFactory.Create(ws);
            Vector3 at = player.transform.position + player.transform.forward * 1.2f + Vector3.up * 0.4f;
            w.transform.position = at; w.gameObject.SetActive(true); w.Drop(Vector3.zero);
            return ws.Name.ToUpperInvariant() + " (A TUS PIES)";
        }

        /// <summary>The Spartan's answer about the great camp: alone, unseen (a dagger if he has none), or with four of his.</summary>
        string ChooseFort(bool band)
        {
            var Q = Chapter1Quests.Instance;
            if (band)
            {
                Q.Set("fort_band");
                Chapter1Foes.Instance?.CallBand();
                return "CUATRO DE LOS MIOS IRAN CONTIGO. SON BUENOS, Y SABEN A LO QUE VAN: SI ALGUNO CAE, ES SU OFICIO. ENTRAD POR LA PUERTA, DE DIA O DE NOCHE, Y QUE NO QUEDE UN PERSA EN PIE.";
            }
            Q.Set("fort_stealth");
            string dagger = "";
            if (!Takedown.HasDagger(player)) dagger = " TOMA ESTA DAGA (" + Give(WeaponLibrary.Encheiridion, null) + "): AGACHADO Y POR LA ESPALDA, [E] LOS DUERME.";
            return "BIEN PENSADO. ENTRA DE NOCHE: LOS DE LA PUERTA DUERMEN SENTADOS JUNTO AL FUEGO, Y POR EL ESTE HAY UNA BRECHA EN LA EMPALIZADA. AGACHATE, Y SI ALGUIEN SE CRUZA, LA DAGA POR LA ESPALDA. DE DIA, SI SUENA EL CUERNO, SE LEVANTA TODO EL CAMPAMENTO." + dagger;
        }

        /// <summary>Where the jars go: against the grate's bars, on the north side (where one stands to use it).</summary>
        Vector3 JarSpot()
        {
            var t = Chapter1Places.Things.Find(x => x.Kind == "grate");
            Vector3 g = Chapter1Places.Marks.TryGetValue("wall_grate0", out var g0) ? g0 : (t != null ? t.Pos : player.transform.position);
            Vector3 p = t != null ? Vector3.Lerp(t.Pos, g, 0.55f) : g;
            p.y = Chapter1Land.HeightAt(p.x, p.z);
            return p;
        }

        readonly List<GameObject> jars = new List<GameObject>();
        /// <summary>The jars of naphtha against the grate (here, or in a game where another put them).</summary>
        void JarsShown()
        {
            var Q = Chapter1Quests.Instance;
            bool want = Q != null && Q.Has("naphtha_placed") && !Q.Has("way_grate") && !busy;
            if (want == jars.Count > 0) return;
            foreach (var j in jars) if (j != null) Destroy(j);
            jars.Clear();
            if (!want) return;
            Vector3 c = JarSpot();
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = c + new Vector3((k - 1) * 0.75f, 0f, (k % 2) * 0.3f);
                at.y = Chapter1Land.HeightAt(at.x, at.z);
                var go = ModelProps.Spawn(null, "greek_amphora", at, 0.85f, k * 70f, new Color(0.35f, 0.3f, 0.28f));
                if (go != null) jars.Add(go);
            }
        }

        /// <summary>E at the grate with Kleandros's lesson: the jars set against its bars.</summary>
        void PlaceJars()
        {
            var Q = Chapter1Quests.Instance; if (Q == null) return;
            Q.Set("naphtha_placed");
            JarsShown();
            hud?.ShowMessage("PONES LAS VASIJAS DE NAFTA CONTRA LOS BARROTES. AHORA, UN GOLPE CON EL ARMA: LA CHISPA DEL HIERRO LA ENCENDERA", 4.5f);
            Debug.Log("[CH1] the naphtha against the grate");
        }

        /// <summary>The jars struck with a weapon, close to them: they break and the naphtha takes fire.</summary>
        void StrikeJars()
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null || busy || jars.Count == 0 || !Q.Has("naphtha_placed") || Q.Has("way_grate")) return;
            var st = player.State;
            if (st != FighterState.Active || player.CurrentWeapon == null || player.Sheathed) return;
            Vector3 d = JarSpot() - player.transform.position; d.y = 0f;
            if (d.magnitude > 2.6f) return;
            StartCoroutine(BurnGrate());
        }
        public int JarsCount => jars.Count;

        /// <summary>The naphtha fired: it burns white, the iron glows and gives; the way under the wall is open.</summary>
        IEnumerator BurnGrate()
        {
            busy = true;
            var Q = Chapter1Quests.Instance;
            Vector3 at = Chapter1Places.Marks.TryGetValue("wall_grate0", out var g) ? g : player.transform.position;
            foreach (var j in jars) if (j != null) Destroy(j);
            jars.Clear();
            Gladiator.Audio.AudioManager.At3D("guard_break", JarSpot(), 0.9f);
            hud?.ShowMessage("¡LAS VASIJAS ESTALLAN! LA NAFTA PRENDE CON UN RESPLANDOR BLANCO Y TREPA POR LOS BARROTES...", 3.5f);
            var fires = new List<GameObject>();
            for (int k = -1; k <= 1; k++) fires.Add(Ch1Blaze.Make(null, at + new Vector3(k * 2.2f, 0.4f, 0.6f), 1.5f, k == 0).gameObject);
            Gladiator.Audio.AudioManager.At3D("gate_crash", at, 0.5f);
            yield return new WaitForSeconds(4f);
            if (Chapter1Places.Grate != null) Chapter1Places.Grate.SetActive(false);
            foreach (var c in Chapter1Places.GrateCols) if (c != null) c.enabled = false;
            Gladiator.Audio.AudioManager.At3D("gate_crash", at, 0.9f);
            hud?.ShowMessage("¡LA REJA CEDE Y CAE AL AGUA! EL RIO PASA AHORA BAJO LA MURALLA... Y TU TAMBIEN PODRAS", 4f);
            Q?.Set("way_grate");
            yield return new WaitForSeconds(4.5f);
            hud?.ShowMessage("PARA CRUZAR POR EL RIO, " + (GameInput.UsingGamepad ? "(A)" : "[E]") + " JUNTO A LA REJA", 3.5f);
            yield return new WaitForSeconds(0.5f);
            foreach (var fgo in fires) if (fgo != null) Destroy(fgo);
            busy = false;
            Debug.Log("[CH1] the river's grate burnt open");
        }
        /// <summary>A grate burnt open in another game (or a saved one): gone here too.</summary>
        void GrateGone()
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null || !Q.Has("way_grate") || Chapter1Places.Grate == null || !Chapter1Places.Grate.activeSelf || busy) return;
            Chapter1Places.Grate.SetActive(false);
            foreach (var c in Chapter1Places.GrateCols) if (c != null) c.enabled = false;
        }

        // ------------------------------------------------------------------ Pantites, the mercenaries' wares
        /// <summary>Pantites at his camp: the news of Thebes and what they need; what is missing; the choice of the way over.</summary>
        string[] MessengerAnswer(Fighter man)
        {
            var Q = Chapter1Quests.Instance; if (Q == null) return null;
            if (!Q.Has("main_met"))
            {
                Q.Set("main_met"); Q.Set("rope");
                hud?.ShowMessage("PANTITES TE DA UNA SOGA LARGA, CON UN GANCHO DE BRONCE", 3.5f);
                return new[]
                {
                    "TEBAS SE HA PASADO A LOS PERSAS, ESPARTANO. SUS GUARDIAS VIGILAN LAS PUERTAS Y REGISTRAN A TODO EL QUE ENTRA O SALE. A UNOS ESPARTANOS LOS COLGARIAN DE LA MURALLA.",
                    "LO PRIMERO, ROPA: VESTIDOS DE ESPARTANOS NOS DESCUBRIRIAN AL PRIMER VISTAZO. ROPA DE MERCENARIO O DE ALDEANO, PARA LOS CINCO: KLEANDROS Y SUS MERCENARIOS ACAMPAN EN LAS COLINAS, Y LA GENTE DE LA ALDEA... SI ALGUIEN LES DEVOLVIERA SU ALDEA, TE DARIAN HASTA LA TUNICA. TRAEMELA AQUI.",
                    "Y LUEGO, UNA FORMA DE CRUZAR LA MURALLA SIN PASAR POR LAS PUERTAS: LOS PESCADORES DEL PUERTO TIENEN BARCAS, LOS DE LA ALDEA LLEVAN CARROS A TEBAS, Y DICEN QUE LOS MERCENARIOS SABEN COMO QUEMAR LA REJA DEL RIO. TOMA ESTA SOGA: AL OTRO LADO LA NECESITARAS.",
                };
            }
            if (Q.Has("wall_crossed")) return new[] { "A LA MURALLA, AL OESTE DE LA PUERTA. AGACHADO, Y DE NOCHE: LANZA LA SOGA Y SUBIMOS." };
            if (!Q.Has("clothes_given"))
            {
                if (Q.Has("clothes_got"))
                {
                    Q.Set("clothes_given");
                    bool merc = Q.Has("disguise");
                    hud?.ShowMessage("LE DAS A PANTITES LA ROPA " + (merc ? "DE MERCENARIO" : "DE ALDEANO") + " PARA EL Y SUS TRES HOPLITAS", 3.5f);
                    Debug.Log($"[CH1] the clothes given to Pantites ({(merc ? "mercenary" : "villager")})");
                    var l = new List<string>
                    {
                        merc ? "¡CAPAS GRISES DE MERCENARIO! BIEN HECHO, ESPARTANO: NOS CAMBIAMOS AHORA MISMO." : "¡ROPA DE ALDEANO! BIEN HECHO, ESPARTANO: CON ESTO PARECEREMOS LABRADORES QUE VAN AL MERCADO.",
                        "CINCO NO PASAMOS POR EL MISMO SITIO SIN QUE NOS VEAN: CRUZA TU SOLO. NOSOTROS IREMOS POR FUERA, AL PIE DE LA MURALLA, JUNTO A LA TORRE DE LA ESCALERA. DE NOCHE, SUBE AL ADARVE Y TIRANOS LA SOGA.",
                    };
                    l.Add(Q.Has("way_found") ? "Y YA SABES POR DONDE CRUZAR. CUANDO LO HAGAS, NO HABRA VUELTA ATRAS: PIENSALO BIEN ANTES." : "AHORA SOLO TE FALTA UNA FORMA DE CRUZAR: UNA BARCA, UN CARRO O LA REJA DEL RIO.");
                    return l.ToArray();
                }
                return new[] { "SIN ROPA NO VAMOS A NINGUNA PARTE, ESPARTANO: DE MERCENARIO (KLEANDROS, EN LAS COLINAS) O DE ALDEANO (LA GENTE DE LA ALDEA QUEMADA). TRAEMELA AQUI." + (Q.Has("way_found") ? " POR DONDE CRUZAR YA LO TIENES." : "") };
            }
            if (!Q.Has("way_found"))
                return new[] { "YA TENEMOS ROPA. NOS FALTA UNA FORMA DE CRUZAR: UNA BARCA (DEVUELVELES A LOS PESCADORES LO QUE PERDIERON), UN CARRO (LOS DE LA ALDEA, SI TUVIERAN ALDEA) O LA REJA DEL RIO (LOS MERCENARIOS SABEN DE ESO)." };
            var ways = Chapter1Main.Ways();
            var names = new List<string>();
            foreach (var w in ways) names.Add(w.label);
            return new[] { "LO TIENES TODO, ESPARTANO. CRUZA CUANDO QUIERAS: " + string.Join("; O ", names) + ". NOSOTROS TE ESPERAREMOS AL PIE DE LA MURALLA, AL OTRO LADO. CUANDO CRUCES NO HABRA VUELTA ATRAS: TERMINA ANTES LO QUE TENGAS QUE HACER AQUI." };
        }

        /// <summary>What the mercenaries sell: their own clothes (to pass for one of them), and what a soldier needs.</summary>
        void TradeMerc(Fighter man, string said)
        {
            talkWith = man;
            var Q = Chapter1Quests.Instance;
            var opts = new List<ChoiceMenu.Option>();
            // (his clothes are not for sale: only the great camp's plunder earns them)
            // the dagger: what a takedown from behind needs (crouching, E)
            if (!Takedown.HasDagger(player))
                opts.Add(new ChoiceMenu.Option { Label = "DAGA - " + DaggerPrice + " DRACMAS", OnChoose = () => TradeMerc(man, BuyDagger()) });
            opts.Add(new ChoiceMenu.Option { Label = "VENDAJE - 12 DRACMAS", OnChoose = () => TradeMerc(man, Buy("bandage", "VENDAJE", 12)) });
            opts.Add(new ChoiceMenu.Option { Label = "NADA MAS.", OnChoose = () => Converse(man, "COMO QUIERAS.") });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant() + "   (TIENES " + Chapter1Loot.Drachmas + " DRACMAS)", opts, () => Converse(man, "COMO QUIERAS."), said);
        }

        // ------------------------------------------------------------------ the village (Nicias, Dorcas)
        static readonly string[] VillageAsk =
        {
            "NUESTRA ALDEA, ESPARTANO... LOS PERSAS LLEGARON AL ALBA. NOS ECHARON DE NUESTRAS CASAS Y LES PRENDIERON FUEGO.",
            "SIGUEN ALLI, SAQUEANDO LO POCO QUE QUEDA. LA ALDEA ESTA AL ESTE, CRUZANDO EL CAMINO DE LAS COLINAS. ECHALOS, TE LO RUEGO, Y VOLVEREMOS A LEVANTARLA.",
        };
        static readonly string[] VillageWait =
        {
            "DESDE AQUI SE VE EL HUMO. CADA HORA QUE PASA ARDE OTRA CASA.",
            "SON MUCHOS, ESPARTANO. NO TE CONFIES: VAN DE DOS EN DOS, ROMPIENDO PUERTAS.",
            "LA ALDEA ESTA AL ESTE DE AQUI, SIGUIENDO EL CAMINO QUE CRUZA LAS COLINAS.",
        };
        static readonly string[] VillagerLines =
        {
            "TODAVIA HUELE A HUMO, PERO LAS CASAS SIGUEN EN PIE.",
            "MI HIJO DORMIRA ESTA NOCHE BAJO SU TECHO. GRACIAS, ESPARTANO.",
            "EL POZO ESTA LIMPIO Y LOS CAMPOS ESPERAN. SALDREMOS ADELANTE.",
            "SI VUELVEN LOS PERSAS, ESTA VEZ NO NOS ENCONTRARAN DURMIENDO.",
        };

        static bool IsNicias(Fighter man) => man != null && man.DisplayName.StartsWith("Nicias");
        static bool IsMerchant(Fighter man) => man != null && man.DisplayName.StartsWith("Dorcas");

        /// <summary>What the player can bring up with Nicias about the village (null: nothing left).</summary>
        static string NiciasTopic()
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null || Q.Done("village")) return null;
            if (!Q.Has("q_village")) return Q.Has("village_free") ? "HE ECHADO A LOS PERSAS DE VUESTRA ALDEA." : "¿QUE LE HA PASADO A VUESTRA ALDEA?";
            switch (Q.Stage("village")) { case 0: return "SOBRE VUESTRA ALDEA..."; case 1: return "LA ALDEA ESTA LIBRE, NICIAS."; case 2: return "VAMOS A LA ALDEA."; }
            return null;
        }

        string[] NiciasAnswer(Fighter man)
        {
            var Q = Chapter1Quests.Instance;
            if (!Q.Has("q_village"))
            {
                Q.Set("q_village");
                if (!Q.Has("village_free")) return VillageAsk;
                Q.Set("village_told");
                return new[] { "¿LOS PERSAS SE HAN IDO DE LA ALDEA? ¿LOS ECHASTE TU, ESPARTANO?", "¡LOS DIOSES TE ENVIAN! VOLVAMOS: AYUDANOS A LEVANTAR LO QUE QUEMARON." };
            }
            switch (Q.Stage("village"))
            {
                case 0: return new[] { Pick(man, VillageWait) };
                case 1:
                    Q.Set("village_told");
                    return new[] { "¿LIBRE? ¿DE VERDAD SE HAN IDO?... ¡GENTE, RECOGED LAS COSAS: VOLVEMOS A CASA!", "ACOMPAÑANOS, ESPARTANO. CONTIGO A NUESTRO LADO NADIE SE ATREVERA A CORTARNOS EL PASO." };
                case 2:
                    if (Chapter1Village.Instance != null && !Chapter1Village.Instance.InScene) StartCoroutine(HomeScene());
                    return null;
            }
            return new[] { Pick(man, VillagerLines) };
        }

        /// <summary>Online: another player has taken the villagers home. This one goes too, wherever he is (the same cut,
        /// the elder's thanks and his own reward); a fallen one only sees the village put right.</summary>
        public void HomeFromAfar()
        {
            var v = Chapter1Village.Instance;
            if (v == null || v.InScene || player == null || !player.IsAlive) return;
            Debug.Log("[CH1] the villagers went home with another player: this one goes with them");
            StartCoroutine(HomeScene());
        }

        /// <summary>Back to the village with its people (the cut), then the elder's thanks and the reward.</summary>
        IEnumerator HomeScene()
        {
            busy = true;
            ChoiceMenu.Instance?.Close();
            talkWith = null;
            yield return Chapter1Village.Instance.GoHome();
            busy = false;
            Fighter nic = null;
            for (int i = 0; i < Folk.Count && i < Chapter1Places.Folk.Count; i++) if (Chapter1Places.Folk[i].Kind == "villager" && IsNicias(Folk[i])) nic = Folk[i];
            Chapter1Loot.Drachmas += Chapter1Village.Reward;
            Chapter1Saver.Instance?.Save();
            if (nic != null) { Vector3 to = player.transform.position - nic.transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) nic.SetFacing(to); }
            hud?.ShowMessage("RECIBES " + Chapter1Village.Reward + " DRACMAS (TIENES " + Chapter1Loot.Drachmas + ")", 3.5f);
            yield return Speak(nic != null ? nic.DisplayName.ToUpperInvariant() : "NICIAS", new[]
            {
                "MIRA, ESPARTANO: EL HUMO SE HA IDO Y LAS CASAS VUELVEN A TENER TEJADO. NUNCA PODREMOS PAGARTE LO QUE HAS HECHO.",
                "TOMA ESTAS " + Chapter1Village.Reward + " DRACMAS: ES LO QUE PUDIMOS SALVAR. Y DORCAS VUELVE A ABRIR SU PUESTO EN LA PLAZA: COMPRALE LO QUE NECESITES.",
                "Y ESTA ROPA DE ALDEANO, PARA TI Y PARA LOS QUE VAN CONTIGO: EN TEBAS NADIE MIRA A UN LABRADOR. CLEON LLEVA TRIGO A LA CIUDAD: TE PUEDE PASAR POR LAS PUERTAS ESCONDIDO EN SU CARRO. HABLA CON EL.",
            });
            var Qv = Chapter1Quests.Instance;
            Qv?.Set("disguise_v");
            Qv?.Set("way_cart");
            Debug.Log($"[CH1] the village: Nicias thanked the Spartan, {Chapter1Village.Reward} drachmas (now {Chapter1Loot.Drachmas})");
        }

        /// <summary>The villagers at home (the cut): out of the refugees' camp, at their doors and the market.</summary>
        public void VillageHome()
        {
            for (int i = 0; i < Folk.Count && i < Chapter1Places.Folk.Count; i++)
            {
                var m = Chapter1Places.Folk[i]; var f = Folk[i];
                if (f == null) continue;
                if (m.Kind == "refugee") { if (f.InActivity) f.StopActivity(); f.gameObject.SetActive(false); }
                else if (m.Kind == "villager")
                {
                    f.Controller.enabled = false; f.transform.SetPositionAndRotation(m.At, Quaternion.LookRotation(m.Face)); f.Controller.enabled = true;
                    f.gameObject.SetActive(true);
                }
            }
        }

        /// <summary>Where Nicias is now (the refugees' camp, or the village), for the compass.</summary>
        void Elders()
        {
            foreach (var f in Folk)
                if (f != null && f.gameObject.activeInHierarchy && IsNicias(f)) { Chapter1Places.Marks["nicias"] = f.transform.position; return; }
            if (!Chapter1Places.Marks.ContainsKey("nicias") || Chapter1Village.Rebuilt)
                Chapter1Places.Marks["nicias"] = Chapter1Village.Rebuilt && Chapter1Places.Marks.TryGetValue("village_elder", out var e) ? e : Chapter1Places.Spot("refugees");
        }

        /// <summary>What Dorcas sells: what one buys is his at once (a weapon at his feet).</summary>
        public static readonly (string label, string id, int price)[] Wares =
        {
            ("POCION DE VIDA", "potion", 35), ("VENDAJE", "bandage", 10), ("PAN, QUESO Y VINO", "food", 4),
            ("ARCO COMUN", "arco_comun", 60), ("XIPHOS GRIEGO", "xiphos", 80), ("LANZA COMUN", "lanza_comun", 60),
        };

        void Trade(Fighter man, string said)
        {
            talkWith = man;
            var opts = new List<ChoiceMenu.Option>();
            foreach (var w in Wares)
            {
                var ware = w;
                if (ware.id != "potion" && ware.id != "bandage" && ware.id != "food" && WeaponLibrary.ByName(ware.id) == null) continue;
                opts.Add(new ChoiceMenu.Option { Label = ware.label + " - " + ware.price + " DRACMAS", OnChoose = () => Trade(man, Buy(ware.id, ware.label, ware.price)) });
            }
            opts.Add(new ChoiceMenu.Option { Label = "NADA MAS, GRACIAS.", OnChoose = () => Converse(man, "VUELVE CUANDO QUIERAS, ESPARTANO.") });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant() + "   (TIENES " + Chapter1Loot.Drachmas + " DRACMAS)", opts, () => Converse(man, "VUELVE CUANDO QUIERAS, ESPARTANO."), said);
        }

        /// <summary>Buys one of Dorcas' wares (public for the tests): what she says.</summary>
        public string Buy(string id, string label, int price)
        {
            if (Chapter1Loot.Drachmas < price) return "NO TE ALCANZA, ESPARTANO. TE FALTAN " + (price - Chapter1Loot.Drachmas) + " DRACMAS.";
            switch (id)
            {
                case "potion": Supplies.Potions++; break;
                case "bandage": Supplies.Bandages++; break;
                case "food": player.Health.Heal(player.Health.Max * 0.25f); break;
                default:
                {
                    var ws = WeaponLibrary.ByName(id);
                    if (ws == null) return "ESO YA NO LO TENGO.";
                    var w = WeaponFactory.Create(ws);
                    w.transform.position = player.transform.position + player.transform.forward * 0.8f + Vector3.up * 0.4f;
                    w.transform.rotation = Quaternion.LookRotation(player.transform.right, Vector3.up);
                    w.gameObject.SetActive(true);
                    w.Drop(Vector3.zero);
                    break;
                }
            }
            Chapter1Loot.Drachmas -= price;
            Bought++;
            Debug.Log($"[CH1] bought {label} for {price} drachmas (left {Chapter1Loot.Drachmas})");
            return id == "food" ? "BUEN PROVECHO. (RECUPERAS FUERZAS)" : id == "potion" || id == "bandage" ? "AQUI TIENES: " + label + ". (" + Supplies.PotionLabel + ", " + Supplies.BandageLabel + ")" : "AHI LO TIENES, A TUS PIES: " + label + ".";
        }
        public int Bought { get; private set; }

        public const int DaggerPrice = 40;
        /// <summary>The mercenaries' dagger, into the pack (or at the feet when it does not fit).</summary>
        public string BuyDagger()
        {
            if (Chapter1Loot.Drachmas < DaggerPrice) return "SIN DRACMAS NO HAY DAGA, ESPARTANO. TE FALTAN " + (DaggerPrice - Chapter1Loot.Drachmas) + ".";
            string key = Pack.KeyOf(WeaponLibrary.Encheiridion);
            string why = Pack.CannotTake(key);
            if (why != null) return "NO TE CABE EN LA MOCHILA (" + why + "). HAZ SITIO Y VUELVE.";
            Pack.Receive(key);
            Chapter1Loot.Drachmas -= DaggerPrice;
            Bought++;
            Debug.Log($"[CH1] bought the dagger for {DaggerPrice} drachmas (left {Chapter1Loot.Drachmas})");
            return "UNA BUENA DAGA, CORTA Y SILENCIOSA. VA EN TU MOCHILA. AGACHADO (" + InputBindings.Short(GameAction.Crouch) + ") Y POR LA ESPALDA: [E] LOS DUERME, Y [E] MANTENIDO NO SE LEVANTAN MAS.";
        }

        static readonly string[] SageLines =
        {
            "DICEN QUE EL PERSA TRAE MAS HOMBRES QUE ESTRELLAS HAY EN EL CIELO. YO LAS HE CONTADO: NO TIENE TANTOS.",
            "TODAVIA NO, ESPARTANO. MIS CALCULOS NO ESTAN TERMINADOS. VUELVE MAS ADELANTE Y TE CONTARE.",
            "DESDE EL MIRADOR SE VE TODA LA TIERRA HASTA EL MAR. UN BUEN SITIO PARA PENSAR... Y PARA VER VENIR A LOS PERSAS.",
            "EL VALOR SIN JUICIO ES SOLO RUIDO, ESPARTANO. EL JUICIO SIN VALOR, SILENCIO. LEONIDAS TIENE LAS DOS COSAS: POR ESO LE TEMEN.",
            "TENGO UNOS ESCRITOS QUE HABLAN DE ESTAS TIERRAS ANTES DE MICENAS. ALGUN DIA NECESITARE QUE ALGUIEN VAYA A BUSCAR LO QUE CUENTAN.",
        };

        // ------------------------------------------------------------------ buying and selling (the smith, the pedlar)
        /// <summary>The smith's arms, and his armour and shields (pack keys; "potion" and "bandage" are supplies).</summary>
        // (the whole Greek arsenal, and the hunter's things: the hunting spear, bow and knife, the woodcutter's axe)
        public static readonly string[] SmithSwords = { "w:espada_corta", "w:espada_comun", "w:xiphos", "w:xiphos_esparta", "w:xiphos_tebano", "w:kopis", "w:majaira", "w:rhomfaia" };
        public static readonly string[] SmithSpears = { "w:jabalina", "w:venablo", "w:lanza_comun", "w:dory", "w:xyston", "w:lanza_mercenario", "w:tridente_pesca" };
        public static readonly string[] SmithShields = { "s:escudo_mimbre", "s:pelta", "s:aspis", "s:escudo_beocio", "s:aspis_esparta", "s:escudo_pesado" };
        public static readonly string[] SmithAxes = { "w:hacha_lena", "w:hacha_guerra_1m", "w:hacha_guerra_2m", "w:labrys" };
        public static readonly string[] SmithMaces = { "w:martillo", "w:maza_bronce", "w:maza_pinchos", "w:pico", "w:martillo_guerra", "w:maza_dos_manos" };
        public static readonly string[] SmithBows = { "w:arco_caza", "w:arco_comun", "w:arco_griego", "w:arco_guerra", "w:arco_cretense", "w:arco_pesado" };
        public static readonly string[] SmithDaggers = { "w:daga_caza", "w:encheiridion", "w:daga_mercenario" };
        /// <summary>The plain armour, the leather one finds about too.</summary>
        public static readonly string[] SmithArmour = { "a:galea_cuero", "a:pectoral_cuero", "a:hombreras_cuero", "a:manica_lino", "a:guantes_cuero", "a:musleras_cuero", "a:tobilleras_cuero", "a:botas_cuero" };
        public static readonly string[] SmithPanoply = { "a:casco_corintio", "a:linotorax", "a:coraza_bronce", "a:cnemides" };
        /// <summary>What some sellers ask for a thing whatever it is worth (the pedlar: cheap, and little).</summary>
        public static readonly Dictionary<string, int> FixedPrices = new Dictionary<string, int> { { "w:cuchillo", 10 }, { "bandage", 5 }, { "w:arco_caza", 40 }, { "potion", 40 }, { "w:garrote", 15 } };

        /// <summary>The price of a ware (what it is worth; a pedlar asks a bit more), and its name.</summary>
        public static int WarePrice(string key, float markup = 1f)
        {
            if (markup < 0f) return FixedPrices.TryGetValue(key, out int fp) ? fp : 0; // (a seller of fixed prices)
            if (key == "whetstone") return WeaponWear.StonePrice;
            if (key == "potion") return Mathf.RoundToInt(35 * markup);
            if (key == "bandage") return Mathf.RoundToInt(10 * markup);
            int p = Pack.PriceOf(key);
            if (p <= 0 && key.StartsWith("w:")) p = KnownPrice(key.Substring(2));
            return p <= 0 ? 0 : Mathf.Max(5, Mathf.RoundToInt(p * markup / 5f) * 5); // (what it is worth: nothing is cheap in a war)
        }
        /// <summary>What the arms the shops of the arena never sold are worth (the campaign's own, the first ones).</summary>
        static int KnownPrice(string id)
        {
            switch (id)
            {
                case "gladius": return 80; case "kopis": return 90; case "akinakes": return 80; case "cuchillo": return 30; case "venablo": return 60;
                case "daga_persa": return 45; case "garrote": return 20; case "hacha_lena": return 40; case "lanza_persa": return 70;
                case "espada_mercenario": return 120; case "arco_mercenario": return 140; // (the unique arms have no price: never sold)
                default: return 0;
            }
        }
        public static string WareName(string key) => key == "potion" ? "POCION DE VIDA" : key == "bandage" ? "VENDAJE" : key == "whetstone" ? "PIEDRA DE AFILAR" : Pack.NameOf(key).ToUpperInvariant();
        /// <summary>What one gets for a thing of the pack.</summary>
        public static int SellPrice(string key)
        {
            int v = Mathf.Max(1, Mathf.RoundToInt(WarePrice(key) * 0.2f)); // (a fifth: the seller has to live too, and silver is scarce in a war)
            if (FixedPrices.TryGetValue(key, out int fp)) v = Mathf.Min(v, Mathf.Max(1, fp / 2)); // (never more than half what the pedlar asks)
            return v;
        }

        /// <summary>Buys a ware: into the pack (a weapon that does not fit: at his feet); what the seller says.</summary>
        public string BuyWare(string key, int price)
        {
            if (Chapter1Loot.Drachmas < price) return "NO TE ALCANZA. TE FALTAN " + (price - Chapter1Loot.Drachmas) + " DRACMAS.";
            string name = WareName(key);
            if (key == "potion") Supplies.Potions++;
            else if (key == "bandage") Supplies.Bandages++;
            else if (key == "whetstone") Supplies.Whetstones++;
            else
            {
                string why = Pack.CannotTake(key);
                if (why != null)
                {
                    var ws = Pack.WeaponOf(key);
                    if (ws == null) return "NO TE CABE EN LA MOCHILA (" + why + "). VENDEME ALGO O HAZ SITIO.";
                    var w = WeaponFactory.Create(ws);
                    w.transform.position = player.transform.position + player.transform.forward * 0.8f + Vector3.up * 0.4f;
                    w.transform.rotation = Quaternion.LookRotation(player.transform.right, Vector3.up);
                    w.gameObject.SetActive(true);
                    w.Drop(Vector3.zero);
                    Chapter1Loot.Drachmas -= price; Bought++;
                    Debug.Log($"[CH1] bought {key} for {price} (at the feet: the pack is full; left {Chapter1Loot.Drachmas})");
                    return "NO TE CABE EN LA MOCHILA: AHI LO TIENES, A TUS PIES: " + name + ".";
                }
                Pack.Receive(key);
            }
            Chapter1Loot.Drachmas -= price; Bought++;
            Debug.Log($"[CH1] bought {key} for {price} drachmas (left {Chapter1Loot.Drachmas})");
            if (key == "whetstone") return "UNA BUENA PIEDRA DE NAXOS. PASALA POR EL FILO CUANDO LO NOTES ROMO (V). (TIENES " + Supplies.Whetstones + ")";
            return key == "potion" || key == "bandage" ? "AQUI TIENES: " + name + ". (" + Supplies.PotionLabel + ", " + Supplies.BandageLabel + ")" : name + ", A TU MOCHILA. (TE QUEDAN " + Chapter1Loot.Drachmas + " DRACMAS)";
        }

        /// <summary>The smith puts the edge back on a weapon he holds (15 drachmas): what he says.</summary>
        public string Repair(Weapon w)
        {
            if (w == null) return "¿QUE QUIERES QUE ARREGLE? NO LLEVAS ESA ARMA.";
            if (w.Edge >= 0.995f) return "ESA ESTA COMO NUEVA. NO TE VOY A COBRAR POR NADA.";
            if (Chapter1Loot.Drachmas < WeaponWear.RepairPrice) return "NO TE ALCANZA. SON " + WeaponWear.RepairPrice + " DRACMAS.";
            Chapter1Loot.Drachmas -= WeaponWear.RepairPrice; Repaired++;
            float before = w.Edge; w.Edge = 1f;
            Gladiator.Audio.AudioManager.At3D("hammer", player.transform.position, 0.8f);
            Debug.Log($"[CH1] smith repaired {w.Stats.Name}: {before:0.00} -> 1 (left {Chapter1Loot.Drachmas} drachmas)");
            return "UN POCO DE FUEGO, EL YUNQUE, LA MUELA... LISTO: " + w.Stats.Name.ToUpperInvariant() + " COMO RECIEN FORJADA. (TE QUEDAN " + Chapter1Loot.Drachmas + " DRACMAS)";
        }
        public int Repaired { get; private set; }

        /// <summary>Sells a thing of the pack: what the buyer says.</summary>
        public string SellWare(string key)
        {
            if (SoldToday >= SellPerDay) return "YA TE COMPRE BASTANTE HOY, ESPARTANO. NO ME SOBRA LA PLATA: VUELVE MAÑANA.";
            if (!Pack.Items.Remove(key)) return "ESO YA NO LO TIENES.";
            Pack.TakeEdge(key);
            int v = SellPrice(key);
            Chapter1Loot.Drachmas += v; Sold++;
            if (soldDay != Chapter1.Day) { soldDay = Chapter1.Day; soldToday = 0; }
            soldToday++;
            Debug.Log($"[CH1] sold {key} for {v} drachmas (now {Chapter1Loot.Drachmas})");
            return "TRATO HECHO: " + v + " DRACMAS POR " + WareName(key) + ". (TIENES " + Chapter1Loot.Drachmas + ")";
        }
        public int Sold { get; private set; }
        /// <summary>The sellers buy only so much a day (silver is scarce in a war): the Persians' arms, picked up from
        /// the camps that fill again each day, are not a mine to dig without end.</summary>
        public const int SellPerDay = 5;
        int soldDay = -1, soldToday;
        public int SoldToday => soldDay == Chapter1.Day ? soldToday : 0;

        /// <summary>A list of wares to buy (at most six, and "back"): <paramref name="back"/> is where "back" goes.</summary>
        public void WareList(Fighter man, string said, string[] wares, float markup, System.Action back)
        {
            talkWith = man;
            var opts = new List<ChoiceMenu.Option>();
            foreach (var k in wares)
            {
                var key = k; int price = WarePrice(key, markup);
                if (key == "whetstone" && price > 0) { opts.Add(new ChoiceMenu.Option { Label = WareName(key) + " - " + price + " DRACMAS   (TIENES " + Supplies.Whetstones + ")", Blurb = "Recupera la mitad del filo perdido del arma que tengas en la mano. Se usa con V.", OnChoose = () => { int sel = ChoiceMenu.Instance != null ? ChoiceMenu.Instance.Selected : 0; WareList(man, BuyWare(key, price), wares, markup, back); ChoiceMenu.Instance?.Select(sel); } }); continue; }
                if (price <= 0 || (key.StartsWith("w:") && Pack.WeaponOf(key) == null)) continue;
                opts.Add(new ChoiceMenu.Option { Label = WareName(key) + " - " + price + " DRACMAS", Blurb = key.Length > 2 && key[1] == ':' ? Pack.DescOf(key) : null, OnChoose = () => { int sel = ChoiceMenu.Instance != null ? ChoiceMenu.Instance.Selected : 0; WareList(man, BuyWare(key, price), wares, markup, back); ChoiceMenu.Instance?.Select(sel); } });
            }
            opts.Add(new ChoiceMenu.Option { Label = "VOLVER", OnChoose = back });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant() + "   (TIENES " + Chapter1Loot.Drachmas + " DRACMAS)", opts, back, said);
        }

        /// <summary>What of the pack one can sell (six at most at a time), and "back".</summary>
        public void Selling(Fighter man, string said, System.Action back)
        {
            talkWith = man;
            var opts = new List<ChoiceMenu.Option>();
            foreach (var k in Pack.Items)
            {
                if (opts.Count >= 6) break;
                var key = k;
                if (Pack.KindOf(key) == Pack.Kind.Clothes || WarePrice(key) <= 0 || (Pack.WeaponOf(key)?.Unique ?? false)) continue;
                opts.Add(new ChoiceMenu.Option { Label = WareName(key) + " - " + SellPrice(key) + " DRACMAS", OnChoose = () => Selling(man, SellWare(key), back) });
            }
            if (SoldToday >= SellPerDay) { opts.Clear(); said = "YA TE COMPRE BASTANTE HOY, ESPARTANO. NO ME SOBRA LA PLATA: VUELVE MAÑANA."; }
            else if (opts.Count == 0) said = (said != null ? said + " " : "") + "NO LLEVAS NADA QUE ME INTERESE EN LA MOCHILA.";
            else said = (said != null ? said + " " : "") + "(HOY TE COMPRO " + (SellPerDay - SoldToday) + " COSAS MAS.)";
            opts.Add(new ChoiceMenu.Option { Label = "VOLVER", OnChoose = back });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant() + "   (TIENES " + Chapter1Loot.Drachmas + " DRACMAS)", opts, back, said);
        }

        /// <summary>The smith: his arms, his armour and shields, and he buys what one carries.</summary>
        public void Smithy(Fighter man, string said)
        {
            talkWith = man;
            System.Action home = () => Smithy(man, "¿ALGO MAS?");
            var opts = new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "VER ESPADAS", OnChoose = () => WareList(man, "TODAS FORJADAS AQUI MISMO, EN ESTE YUNQUE.", SmithSwords, 1f, home) },
                new ChoiceMenu.Option { Label = "VER LANZAS", OnChoose = () => WareList(man, "FRESNO BIEN SECO Y PUNTAS DE HIERRO. NINGUNA SE TE VA A PARTIR.", SmithSpears, 1f, home) },
                new ChoiceMenu.Option { Label = "VER HACHAS", OnChoose = () => WareList(man, "DESDE LA DEL LEÑADOR HASTA EL HACHA DOBLE DE CRETA. ESA LA FORJE UNA SOLA VEZ.", SmithAxes, 1f, home) },
                new ChoiceMenu.Option { Label = "VER MAZAS Y MARTILLOS", OnChoose = () => WareList(man, "PARA LOS QUE PREFIEREN ROMPER A CORTAR.", SmithMaces, 1f, home) },
                new ChoiceMenu.Option { Label = "VER ARCOS", OnChoose = () => WareList(man, "TEJO, CUERNO Y TENDON. EL CRETENSE ES EL MEJOR QUE VAS A TENSAR EN TU VIDA.", SmithBows, 1f, home) },
                new ChoiceMenu.Option { Label = "VER DAGAS", OnChoose = () => WareList(man, "CORTAS Y BIEN AFILADAS. PARA LO QUE NO SE HACE DE FRENTE.", SmithDaggers, 1f, home) },
                new ChoiceMenu.Option { Label = "VER ESCUDOS", OnChoose = () => WareList(man, "BRONCE, MADERA Y CUERO. EL ASPIS DE HIERRO NO LO LEVANTA CUALQUIERA.", SmithShields, 1f, home) },
                new ChoiceMenu.Option { Label = "VER ARMADURA", OnChoose = () => WareList(man, "CUERO BUENO, CURTIDO AQUI AL LADO. NO COMO LO QUE LLEVAN LOS PERSAS.", SmithArmour, 1f, home) },
                new ChoiceMenu.Option { Label = "VER LA PANOPLIA DEL HOPLITA", OnChoose = () => WareList(man, "BRONCE BATIDO A MANO, COMO EN LOS TIEMPOS DE TUS ABUELOS. CARO, PERO TE VA A DEVOLVER A CASA.", SmithPanoply, 1f, home) },
                new ChoiceMenu.Option { Label = "PIEDRA DE AFILAR - " + WeaponWear.StonePrice + " DRACMAS   (TIENES " + Supplies.Whetstones + ")", Blurb = "Recupera la mitad del filo perdido del arma que tengas en la mano. Se usa con V.", OnChoose = () => Smithy(man, BuyWare("whetstone", WeaponWear.StonePrice)) },
            };
            foreach (var w in new[] { player.CurrentWeapon, Pack.Second(player) })
            {
                if (!WeaponWear.Wears(w) || w.Edge >= 0.995f) continue; // (only what has lost its edge)
                var ww = w;
                opts.Add(new ChoiceMenu.Option { Label = "REPARAR " + w.Stats.Name.ToUpperInvariant() + " (FILO " + WeaponWear.Percent(w) + ") - " + WeaponWear.RepairPrice + " DRACMAS", Blurb = "La deja con todo su filo.", OnChoose = () => Smithy(man, Repair(ww)) });
            }
            opts.Add(new ChoiceMenu.Option { Label = "VENDER LO QUE LLEVO", OnChoose = () => Selling(man, "A VER QUE TRAES...", home) });
            opts.Add(new ChoiceMenu.Option { Label = "NADA MAS.", OnChoose = () => Converse(man, "QUE HEFESTO GUIE TU BRAZO, ESPARTANO.") });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant() + "   (TIENES " + Chapter1Loot.Drachmas + " DRACMAS)", opts, () => Converse(man, "QUE HEFESTO GUIE TU BRAZO, ESPARTANO."), said);
        }

        // ------------------------------------------------------------------ the conversation (a menu of things to say)
        Fighter talkWith;
        float talkHp;
        /// <summary>Who the player is talking with now (the menu of things to say is open).</summary>
        public Fighter TalkingWith => talkWith != null && ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen ? talkWith : null;

        /// <summary>E by one of the people of the map: a greeting, and what the player can say to them (his
        /// business with them first, if he has any; rumours; the bandits; the Persians; where a place is; how they are;
        /// goodbye). Each answer shows above the same choices, until he says goodbye or walks off.</summary>
        public void OpenTalk(Fighter man)
        {
            if (man == null) return;
            Vector3 to = player.transform.position - man.transform.position; to.y = 0f;
            if (!man.InActivity && to.sqrMagnitude > 0.01f) man.SetFacing(to);
            if (talking != null) { StopCoroutine(talking); talking = null; }
            talkWith = man; talkHp = player.Health.Current;
            Talks++;
            if (Chapter1Encounters.Instance != null && Chapter1Encounters.Instance.Greet(man, out string hello)) { Converse(man, hello); return; }
            if (Chapter1Allies.Instance != null && kinds.TryGetValue(man, out string ak) && Chapter1Allies.Instance.Greet(man, ak, out string ahello)) { Converse(man, ahello); return; }
            Converse(man, Greeting(man));
        }

        /// <summary>For the tests: what the conversation menu offers now.</summary>
        public static string MenuText => ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen ? ChoiceMenu.Instance.Describe() : "";

        /// <summary>What one can say to somebody: three things at most (their business with the player, or a sale, or a
        /// rumour; and the way to one of the places they know), and goodbye.</summary>
        public void Converse(Fighter man, string said)
        {
            if (Chapter1Encounters.Instance != null && Chapter1Encounters.Instance.Converse(man, said)) { talkWith = man; return; }
            if (Chapter1Allies.Instance != null && kinds.TryGetValue(man, out string akind) && Chapter1Allies.Instance.Converse(man, akind, said)) { talkWith = man; return; }
            talkWith = man;
            kinds.TryGetValue(man, out string kind);
            var opts = new List<ChoiceMenu.Option>();
            bool seller = (IsMerchant(man) && Chapter1Village.Rebuilt) || kind == "merc" || kind == "smith";
            if (seller) opts.Add(new ChoiceMenu.Option { Label = kind == "smith" ? "QUIERO COMERCIAR." : "¿QUE VENDES?", OnChoose = () => { if (kind == "merc") TradeMerc(man, "MIRA, PERO NO TOQUES."); else if (kind == "smith") Smithy(man, "EL MEJOR HIERRO DE ESTE LADO DE LA MURALLA. ¿COMPRAS O VENDES?"); else Trade(man, "MIRA LO QUE TENGO."); } });
            string topic = QuestTopic(man);
            // Kleandros waits for an answer: how the Spartan goes to the great camp
            if (kind == "merc" && man.DisplayName.StartsWith("Kleandros") && KleandrosAsks(Chapter1Quests.Instance))
            {
                opts.Add(new ChoiceMenu.Option { Label = "IRE SOLO, EN SILENCIO.", OnChoose = () => Converse(man, ChooseFort(false)) });
                opts.Add(new ChoiceMenu.Option { Label = "IRE CON TUS HOMBRES.", OnChoose = () => Converse(man, ChooseFort(true)) });
                topic = null; seller = true;
            }
            else if (topic != null || !seller)
                opts.Add(new ChoiceMenu.Option { Label = topic ?? "¿HAY ALGUNA MISION?", OnChoose = () =>
                {
                    if (topic == null) { Converse(man, MissionHint(man)); return; }
                    var say = Answer(man);
                    if (say == null) { talkWith = null; return; } // a scene of its own (the rite, the thanks, the trident given back...)
                    Converse(man, string.Join(" ", say));
                } });
            if (opts.Count < 2) opts.Add(new ChoiceMenu.Option { Label = "¿HAY ALGUN RUMOR?", OnChoose = () => Converse(man, Rumor(man)) });
            opts.Add(new ChoiceMenu.Option { Label = "¿COMO LLEGO A...?", OnChoose = () => Where(man) });
            opts.Add(new ChoiceMenu.Option { Label = "ADIOS.", OnChoose = () => { talkWith = null; } });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant(), opts, () => talkWith = null, said);
        }

        /// <summary>The places one can ask the way to, and how to get there by the roads.</summary>
        static readonly string[,] AskPlaces =
        {
            { "camp", "EL CAMPAMENTO DE LEONIDAS", "SUBE POR EL CAMINO DEL CENTRO HACIA EL NORTE, HASTA EL PASO: EL CAMPAMENTO ESTA ARRIBA DE LA CUESTA, TRAS SU EMPALIZADA." },
            { "ruins", "LAS RUINAS DE MICENAS", "TOMA EL SENDERO DE LA MONTAÑA HACIA EL OESTE Y SUBE HASTA EL FINAL: LAS RUINAS ESTAN EN LO ALTO, ENTRE ROCAS GRISES." },
            { "caves", "LA CUEVA DE LOS LOBOS", "BAJA POR EL SENDERO DE LA MONTAÑA HASTA EL ALTAR DE HERMES Y METETE EN EL MONTE HACIA EL OESTE. SIGUE LOS AULLIDOS." },
            { "altar", "EL ALTAR DE HERMES", "EN EL SENDERO DE LA MONTAÑA, BAJANDO HACIA EL SUR, PASADO EL MIRADOR DE LA CORNISA. UNA PIEDRA CON UNA CABEZA BARBUDA." },
            { "hunters", "LOS CAZADORES", "AL PIE DEL PASO, DONDE EL SENDERO DE LA MONTAÑA SE SEPARA DEL CAMINO DEL CENTRO: SIGUELO UN TRECHO HACIA EL OESTE." },
            { "bandits", "EL CAMPAMENTO DE LOS BANDIDOS", "BAJA POR EL SENDERO DE LA MONTAÑA HACIA EL SUR Y TOMA LA SENDA QUE SALE AL OESTE ENTRE LAS ROCAS. TIENEN EMPALIZADA." },
            { "refugees", "EL CAMPO DE REFUGIADOS", "BAJA POR EL CAMINO DEL CENTRO HACIA EL SUR Y, ANTES DE LAS PUERTAS, SAL HACIA EL OESTE POR LAS COLINAS." },
            { "village", "LA ALDEA", "BAJA POR EL CAMINO DEL CENTRO HACIA EL SUR Y, A MITAD DE LAS COLINAS, TOMA LA SENDA QUE SALE HACIA EL ESTE." },
            { "port", "EL PUERTO PESQUERO", "AL PIE DEL PASO TOMA EL CAMINO DE LA COSTA HACIA EL ESTE: EL PUERTO ESTA DONDE EL CAMINO LLEGA AL MAR." },
            { "sanctuary", "EL SANTUARIO DE ARTEMISA", "AL PIE DEL PASO SALE UNA SENDA DEL CAMINO DEL CENTRO HACIA EL ESTE: SIGUELA HASTA LAS COLUMNAS." },
            { "tower1", "LA TORRE VIGIA", "SIGUE EL CAMINO EMPEDRADO DE LA COSTA HACIA EL SUR Y, A LA ALTURA DE LA ALDEA, TOMA LA SENDA AL ESTE, HACIA EL MAR." },
            { "tower2", "LA TORRE DEL ACANTILADO", "DESDE LA TORRE VIGIA, LA SENDA SIGUE HACIA EL NORESTE HASTA EL BORDE DEL ACANTILADO." },
            { "thebes", "TEBAS", "TODOS LOS CAMINOS BAJAN AL SUR, HASTA LAS PUERTAS DE BEOCIA. TEBAS ESTA DETRAS DE LA MURALLA, EN LA LLANURA." },
        };

        /// <summary>The (one or two) places this one knows the way to: the nearest, but where they stand.</summary>
        List<int> Knows(Fighter man)
        {
            var l = new List<(int i, float d)>();
            Vector3 me = man.transform.position;
            for (int i = 0; i < AskPlaces.GetLength(0); i++)
            {
                Vector3 at = AskPlaces[i, 0] == "thebes" ? Chapter1Places.ThebesGate : Chapter1Places.Spot(AskPlaces[i, 0]);
                if (at == Vector3.zero) continue;
                float d = new Vector2(at.x - me.x, at.z - me.z).magnitude;
                if (d < 70f) continue; // (where they are)
                l.Add((i, d));
            }
            l.Sort((a, b) => a.d.CompareTo(b.d));
            int n = Mathf.Abs(man.DisplayName.GetHashCode()) % 2 == 0 ? 2 : 1; // some know two places, some one
            var r = new List<int>();
            for (int k = 0; k < l.Count && r.Count < n; k++) r.Add(l[k].i);
            return r;
        }

        void Where(Fighter man)
        {
            var opts = new List<ChoiceMenu.Option>();
            foreach (int i in Knows(man))
            {
                string id = AskPlaces[i, 0], name = AskPlaces[i, 1], route = AskPlaces[i, 2];
                Vector3 at = id == "thebes" ? Chapter1Places.ThebesGate : Chapter1Places.Spot(id);
                opts.Add(new ChoiceMenu.Option { Label = name, OnChoose = () => Converse(man, Way(man, name, at) + " " + route) });
            }
            opts.Add(new ChoiceMenu.Option { Label = "NADA, DEJALO.", OnChoose = () => Converse(man, "COMO QUIERAS.") });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant(), opts, () => Converse(man, "COMO QUIERAS."), "DE ESTOS SITIOS SE EL CAMINO. DE OTROS, PREGUNTA A OTRA GENTE.");
        }

        static readonly string[] Dirs = { "AL NORTE", "AL NORESTE", "AL ESTE", "AL SURESTE", "AL SUR", "AL SUROESTE", "AL OESTE", "AL NOROESTE" };
        /// <summary>The way to a place from where <paramref name="man"/> stands: the wind it lies towards, and how far.</summary>
        public static string Way(Fighter man, string name, Vector3 at)
        {
            Vector3 d = at - man.transform.position; d.y = 0f;
            float m = d.magnitude;
            if (m < 45f) return name + "... ¡ESTAS EN ELLO, ESPARTANO! MIRA A TU ALREDEDOR.";
            float bearing = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f);
            string dir = Dirs[Mathf.RoundToInt(bearing / 45f) % 8];
            string far = m < 400f ? "A UNOS " + (Mathf.Round(m / 50f) * 50f).ToString("0") + " PASOS" : m < 1500f ? "A UNOS " + (Mathf.Round(m / 100f) * 100f).ToString("0") + " PASOS" : "LEJOS, A MAS DE MEDIA JORNADA";
            return name + " QUEDA " + dir + ", " + far + ".";
        }

        string Greeting(Fighter man)
        {
            kinds.TryGetValue(man, out string kind);
            var Q = Chapter1Quests.Instance;
            switch (kind)
            {
                case "hunter": return Q != null && Q.Done("hunter") ? "ESPARTANO. GRACIAS OTRA VEZ POR LO DE LISIAS." : Q != null && Q.Has("q_hunter") ? "¿HAS SABIDO ALGO DE LISIAS?" : "ESPARTANO... ¿TIENES UN MOMENTO?";
                case "villager": return IsMerchant(man) ? "¿VIENES A COMPRAR, ESPARTANO? TENGO DE TODO UN POCO." : "¡BIENVENIDO A NUESTRA ALDEA, ESPARTANO! GRACIAS A TI TENEMOS TECHO.";
                case "refugee": return Q != null && Q.Done("bandits") ? "¡EL ESPARTANO QUE NOS LIBRO DE LYKOS! BIENVENIDO." : "QUE LOS DIOSES TE GUARDEN, FORASTERO. AQUI NO NOS QUEDA NADA QUE OFRECERTE.";
                case "priestess": return "LA PAZ DE ARTEMISA SEA CONTIGO, ESPARTANO.";
                case "acolyte": return "BIENVENIDO AL SANTUARIO DE LA CAZADORA.";
                case "fisher": return Q != null && Q.Has("port_free") ? "¡EL ESPARTANO! SIEMPRE HABRA PESCADO PARA TI EN ESTE PUERTO." : "¡AYUDA! ¡LOS PERSAS ESTAN POR TODAS PARTES!";
                case "ally": return "SALUD, ESPARTANO. LOS DE TESPIAS ESTAMOS CONTIGO.";
                case "smith": return Random.value < 0.5f ? "¡CUIDADO CON LAS CHISPAS, ESPARTANO! ¿VIENES A COMPRAR HIERRO O A VENDERMELO?" : "UN ESPARTANO EN MI HERRERIA... TRAES UNA LANZA QUE AFILAR O DRACMAS QUE GASTAR, SUPONGO.";
                case "sage": return Q != null && Q.Has("sage_met") ? "AH, EL ESPARTANO. SIENTATE SI QUIERES: EL SOL TODAVIA NO HA TERMINADO SU CAMINO." : "UN HOPLITA SUBIENDO HASTA AQUI... ¿TE TRAE LA CURIOSIDAD O EL CANSANCIO, ESPARTANO?";
                case "merc": return Random.value < 0.5f ? "¿QUE QUIERES, ESPARTANO? AQUI NADIE HABLA GRATIS." : "UN ESPARTANO... NO SE VEN MUCHOS POR AQUI. ¿BUSCAS TRABAJO O PROBLEMAS?";
                case "messenger": return Q != null && Q.Has("wall_crossed") ? "SILENCIO, ESPARTANO. LA MURALLA DE TEBAS NOS ESPERA." : Q != null && Q.Has("main_met") ? "¿COMO VA ESO, ESPARTANO? NO TENEMOS TODA LA VIDA." : "¡POR FIN, ESPARTANO! SIENTATE: HAY NOTICIAS DE TEBAS, Y NO SON BUENAS.";
                case "escort": return "PANTITES ES QUIEN MANDA. NOSOTROS LE GUARDAMOS LA ESPALDA.";
                default: return Random.value < 0.5f ? "ESPARTANO. ¿QUE NECESITAS?" : "SALUD, HERMANO. ¿QUE TE TRAE POR AQUI?";
            }
        }

        /// <summary>What the player can bring up with this one about a quest (null: nothing).</summary>
        string QuestTopic(Fighter man)
        {
            kinds.TryGetValue(man, out string kind);
            var Q = Chapter1Quests.Instance; if (Q == null) return null;
            switch (kind)
            {
                case "hunter": return !Q.Has("q_hunter") ? "PARECES PREOCUPADO. ¿QUE OCURRE?" : Q.Stage("hunter") == 3 ? "HE ENCONTRADO A LISIAS..." : Q.Done("hunter") ? null : "SOBRE LISIAS...";
                case "villager":
                case "refugee":
                    if (man.DisplayName == "Cleon" && Q.Has("village_rebuilt") && !Q.Has("wall_crossed")) return "LLEVAME AL OTRO LADO DE LAS PUERTAS, CLEON.";
                    if (IsNicias(man) && NiciasTopic() != null) return NiciasTopic();
                    return Q.Stage("bandits") == 2 ? "LYKOS HA MUERTO." : Q.Done("bandits") ? null : !Q.Has("q_bandits") ? "¿QUE OS HA PASADO?" : "SOBRE LOS BANDIDOS DE LYKOS...";
                case "priestess":
                    if (!Q.Has("q_artemis")) return "¿QUE HA PASADO EN EL SANTUARIO?";
                    switch (Q.Stage("artemis")) { case 0: return "SOBRE LA ESTATUA DE LA DIOSA..."; case 1: return "HE TRAIDO LA ESTATUA."; case 2: return "¿Y LA CABEZA DE LA DIOSA?"; case 3: return "HE ENCONTRADO SU CABEZA."; case 4: return "ESTOY LISTO PARA EL RITO."; }
                    return null;
                case "fisher":
                    if (man.DisplayName == "Teon" && Q.Has("trident_back") && !Q.Has("wall_crossed")) return "LLEVAME EN TU BARCA AL OTRO LADO DE LA MURALLA, TEON.";
                    if (man != Elder) return null;
                    if (Q.Has("port_free") && !Q.Has("port_thanked")) return "EL PUERTO ESTA LIBRE, ANCIANO.";
                    if (!Q.Has("port_thanked")) return null;
                    if (!Q.Has("q_trident")) return "¿PUEDO HACER ALGO MAS POR VOSOTROS?";
                    if (Q.Stage("trident") == 0) return "SOBRE EL TRIDENTE...";
                    if (Q.Stage("trident") == 1) return "TRAIGO EL TRIDENTE DE POSEIDON.";
                    return null;
                case "acolyte": return null;
                case "smith": return null;
                case "sage": return !Q.Has("sage_met") ? "¿QUIEN ERES, ANCIANO?" : "¿QUE ESTUDIAS AHORA, EUDORO?";
                case "merc":
                    return man.DisplayName.StartsWith("Kleandros") ? KleandrosTopic(Q) : null;
                case "messenger":
                    if (!Q.Has("main_met")) return "¿QUE NOTICIAS HAY DE TEBAS?";
                    if (Q.Has("thebes_in")) return null;
                    if (Q.Has("wall_crossed")) return "¿Y AHORA?";
                    if (Q.Has("clothes_got") && !Q.Has("clothes_given")) return "TRAIGO ROPA PARA LOS CINCO.";
                    if (Q.Has("clothes_given") && Q.Has("way_found")) return "¿Y AHORA, PANTITES?";
                    return "¿QUE NOS FALTA PARA CRUZAR?";
                case "escort": return null;
                default:
                    if (man.DisplayName.StartsWith("Dienekes")) return !Q.Has("q_ruins") ? "¿QUE SE CUENTA DE LAS RUINAS DEL OESTE?" : null;
                    if (man.DisplayName.StartsWith("Agis")) return !Q.Has("q_friend") ? "TE VEO PREOCUPADO, AGIS." : null;
                    return null;
            }
        }

        /// <summary>Asked for work by one who has none: who does need help (a quest not yet given), and where they are.</summary>
        string MissionHint(Fighter man)
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null) return "NO, NADA. TU CAMINO LLEVA A TEBAS, ESPARTANO.";
            var l = new List<string>();
            if (!Q.Has("q_ruins")) l.Add("LEONIDAS QUERIA SABER QUE HAY EN LAS RUINAS DE MICENAS. PREGUNTA EN EL CAMPAMENTO.");
            if (!Q.Has("q_hunter")) l.Add("YO NO, PERO UNOS CAZADORES BUSCAN A UNO DE LOS SUYOS. " + Way(man, "SU CAMPAMENTO", Chapter1Places.Spot("hunters")));
            if (!Q.Has("q_bandits")) l.Add("LOS REFUGIADOS ESTAN DESESPERADOS POR CULPA DE UNOS BANDIDOS. " + Way(man, "SU CAMPO", Chapter1Places.Spot("refugees")));
            if (!Q.Has("q_artemis")) l.Add("LA SACERDOTISA DE ARTEMISA NECESITA A ALGUIEN VALIENTE. " + Way(man, "EL SANTUARIO", Chapter1Places.Spot("sanctuary")));
            if (!Q.Has("q_port")) l.Add("DICEN QUE EN EL PUERTO PESQUERO PIDEN AYUDA A GRITOS. " + Way(man, "EL PUERTO", Chapter1Places.Spot("port")));
            if (!Q.Has("q_village")) l.Add("LOS PERSAS HAN QUEMADO LA ALDEA. SU GENTE ESTA EN EL CAMPO DE REFUGIADOS: HABLA CON NICIAS, SU ANCIANO. " + Way(man, "EL CAMPO", Chapter1Places.Spot("refugees")));
            if (Q.Stage("village") == 1 || Q.Stage("village") == 2) l.Add("NICIAS QUERIA VOLVER A LA ALDEA CONTIGO. ESTA EN EL CAMPO DE REFUGIADOS.");
            if (Q.Has("port_thanked") && !Q.Has("q_trident")) l.Add("EUMEO, EL ANCIANO DEL PUERTO, QUERIA HABLAR CONTIGO OTRA VEZ.");
            if (Q.Has("main_met") && !Q.Has("q_mercs") && !Q.Has("disguise")) l.Add("¿ROPA QUE NO SEA ESPARTANA? KLEANDROS, EL JEFE DE LOS MERCENARIOS, ACAMPA EN LAS COLINAS, AL NORTE DE LAS ALDEAS. " + Way(man, "SU CAMPAMENTO", Chapter1Places.Spot("mcamp2")));
            if (l.Count == 0) return "NO, NADA. YA HAS HECHO MUCHO POR ESTA TIERRA. TU CAMINO LLEVA A TEBAS, ESPARTANO.";
            return l[Random.Range(0, l.Count)];
        }

        /// <summary>A rumour the player has not heard from this one yet (or one again, when there is no other).</summary>
        string Rumor(Fighter man)
        {
            var r = Rumors();
            if (r.Count == 0) return "NO HE OIDO NADA QUE TU NO SEPAS YA, ESPARTANO.";
            RumorsTold++;
            rumorsHeard.TryGetValue(man, out var heard);
            if (heard == null) rumorsHeard[man] = heard = new HashSet<string>();
            var fresh = r.FindAll(x => !heard.Contains(x));
            if (fresh.Count == 0) return "YA TE CONTE LO QUE SE: " + r[Random.Range(0, r.Count)];
            string rumor = fresh[Random.Range(0, fresh.Count)];
            heard.Add(rumor);
            Debug.Log("[CH1] a rumour: " + rumor);
            return RumorStart[Random.Range(0, RumorStart.Length)] + rumor;
        }
        readonly Dictionary<Fighter, HashSet<string>> rumorsHeard = new Dictionary<Fighter, HashSet<string>>();

        string AboutBandits(Fighter man)
        {
            var Q = Chapter1Quests.Instance;
            string s = Q != null && Q.Has("chief_down")
                ? "DICEN QUE ACABASTE CON LYKOS Y QUE SUS HOMBRES SE HAN DISPERSADO POR EL MONTE. YA ERA HORA."
                : "LYKOS Y SU BANDA TIENEN SU CAMPAMENTO TRAS UNA EMPALIZADA, AL SUR DEL CAMINO DE LA MONTAÑA. ASALTAN A LOS QUE HUYEN DE LOS PERSAS Y QUEMAN LAS GRANJAS. " + Way(man, "SU CAMPAMENTO", Chapter1Places.Spot("bandits"));
            s += Q != null && Q.Has("trident_taken")
                ? " Y LOS DE LAS TORRES YA NO ROBARAN MAS TEMPLOS."
                : " HAY OTROS EN LAS TORRES DEL ESTE: SE ESCONDEN BAJO TIERRA, EN UNAS CATACUMBAS. SU JEFE ES UN LADRON DE TEMPLOS.";
            return s;
        }

        string AboutPersians()
        {
            var Q = Chapter1Quests.Instance;
            string s = "EL REY JERJES HA TRAIDO MAS HOMBRES DE LOS QUE SE PUEDEN CONTAR. MIENTRAS LEONIDAS LOS FRENA EN EL PASO, SUS PARTIDAS SAQUEAN TODO LO QUE ENCUENTRAN. TIENEN TRES CAMPAMENTOS AL SUR DEL CAMINO DE LA MONTAÑA.";
            if (Q != null && Q.Has("q_port") && !Q.Has("port_free")) s += " AHORA MISMO ESTAN ARRASANDO EL PUERTO PESQUERO.";
            if (Q != null && !Q.Has("statue_taken")) s += " EN EL CAMPAMENTO MAS AL SUR GUARDAN LO QUE ROBARON DEL SANTUARIO DE ARTEMISA.";
            if (Q != null && Q.Has("port_free") && Q.Has("statue_taken")) s += " PERO DICEN QUE UN ESPARTANO LES ESTA DANDO MAS DE UN DISGUSTO.";
            return s;
        }

        /// <summary>What this one says of himself and his own (the old idle lines).</summary>
        string[] OwnLines(Fighter man)
        {
            kinds.TryGetValue(man, out string kind);
            var Q = Chapter1Quests.Instance;
            switch (kind)
            {
                case "hunter": return Q != null && Q.Done("hunter") ? HunterAfter : HunterWait;
                case "villager": return VillagerLines;
                case "refugee": return Q != null && Q.Done("bandits") ? RefugeeAfter : RefugeeAsk;
                case "priestess": return Q != null && Q.Done("artemis") ? PriestessAfter : PriestessWait;
                case "acolyte": return Q != null && Q.Done("artemis") ? PriestessAfter : AcolyteLines;
                case "fisher": return FisherAfter;
                case "ally": return AllyLines;
                case "merc": return MercLines;
                case "messenger": case "escort": return EscortLines;
                default: return SpartanLines;
            }
        }

        /// <summary>While talking: walking off, being struck or falling ends the talk.</summary>
        void KeepTalk()
        {
            if (talkWith == null) return;
            var menu = ChoiceMenu.Instance;
            if (menu == null || !menu.IsOpen) { talkWith = null; return; }
            Vector3 d = talkWith.transform.position - player.transform.position; d.y = 0f;
            if (!player.IsAlive || !talkWith.IsAlive || d.magnitude > 6f || player.Health.Current < talkHp - 0.5f) { menu.Close(); talkWith = null; }
        }

        public int Talks { get; private set; }
        public int RumorsTold { get; private set; }

        /// <summary>What people say when they have nothing to ask: now and then a rumour about something one has not found
        /// yet (where the statue's head went, the way into the barred tower, the trident, the mouth on the mountain, the
        /// bandits' hoard); otherwise their own words.</summary>
        string[] Chat(Fighter man, string[] lines)
        {
            var r = Rumors();
            if (r.Count > 0 && (ForceRumor || Random.value < 0.45f))
            {
                RumorsTold++;
                string rumor = r[Random.Range(0, r.Count)];
                Debug.Log("[CH1] a rumour: " + rumor);
                return new[] { RumorStart[Random.Range(0, RumorStart.Length)] + rumor };
            }
            return new[] { Pick(man, lines) };
        }
        /// <summary>For the tests: every chat is a rumour.</summary>
        public static bool ForceRumor;
        static readonly string[] RumorStart = { "HE OIDO UNA COSA... ", "DICEN POR AHI QUE ", "NO SE SI ES VERDAD, PERO ", "UN PASTOR CONTABA QUE " };

        /// <summary>The rumours that still help (none about what is already found or done).</summary>
        public List<string> Rumors()
        {
            var l = new List<string>();
            var Q = Chapter1Quests.Instance; if (Q == null) return l;
            if (!Q.Has("q_port")) l.Add("LOS PESCADORES DEL PUERTO PIDEN AYUDA: LOS PERSAS HAN CAIDO SOBRE SUS CASAS.");
            if (!Q.Has("q_village")) l.Add("LOS PERSAS HAN TOMADO LA ALDEA Y LA ESTAN QUEMANDO. SUS VECINOS HUYERON AL CAMPO DE REFUGIADOS.");
            if (Chapter1Village.Rebuilt) l.Add("EN EL VIEJO CAMPO DE REFUGIADOS AHORA ACAMPAN MERCENARIOS. NO BUSCAN PELEA... SALVO QUE SE LA BUSQUEN.");
            if (!Q.Has("q_artemis")) l.Add("LA SACERDOTISA DEL SANTUARIO DE ARTEMISA BUSCA A ALGUIEN VALIENTE: LOS PERSAS LE ROBARON ALGO MUY QUERIDO.");
            if (Q.Has("q_artemis") && !Q.Has("head_found")) l.Add("VIERON A UNOS BANDIDOS SUBIR ALGO ENVUELTO EN UN TRAPO A LO MAS ALTO DE LA TORRE DEL ACANTILADO. ALGO PESADO, COMO DE PIEDRA.");
            if (!Q.Has("tower2_open")) l.Add("LA TORRE DEL ACANTILADO ESTA ATRANCADA POR DENTRO. LOS VIEJOS DICEN QUE BAJO LA TORRE VIGIA HAY UNA ESCALERA A UNAS CATACUMBAS QUE LLEGAN HASTA ELLA.");
            if (Q.Has("q_trident") && !Q.Has("trident_taken")) l.Add("EL JEFE DE LOS BANDIDOS DE LAS TORRES PELEA CON UN TRIDENTE DE BRONCE. VIVE ABAJO, EN LAS CATACUMBAS.");
            if (Q.Has("q_ruins") && !Q.Has("crypt_collapsed")) l.Add("EN LA LADERA DE LA MONTAÑA, MAS ARRIBA DE LAS RUINAS, HAY UNA BOCA EN LA ROCA DE LA QUE SALE UN AIRE FRIO. NADIE SABE ADONDE LLEVA.");
            if (!Chapter1Loot.LootedAny("catacombs")) l.Add("LOS BANDIDOS DE LAS TORRES GUARDAN SU BOTIN BAJO TIERRA, EN UNA GUARIDA MAS ALLA DEL CALABOZO.");
            if (!Chapter1Loot.LootedAny("ruins_under") && !Q.Has("lord_down")) l.Add("BAJO LAS RUINAS DE MICENAS DUERME UN SEÑOR ANTIGUO CON SU ORO. LAS SOMBRAS LO GUARDAN.");
            if (!Q.Has("mine_found") && Q.Has("main_met")) l.Add("MI ABUELO CAVABA PLATA EN UNA MINA AL OESTE, AL PIE DE LOS MONTES, CERCA DE LA MURALLA. LA CERRARON CUANDO SE DERRUMBO SOBRE LOS MINEROS... DICEN QUE SUS GALERIAS PASAN BAJO LA FRONTERA, Y QUE LOS MUERTOS AUN CAVAN EN ELLAS.");
            return l;
        }

        // ------------------------------------------------------------------ the sanctuary of Artemis
        static readonly string[] PriestessAsk =
        {
            "ESPARTANO... LOS PERSAS PROFANARON EL SANTUARIO. ROMPIERON LAS OFRENDAS Y SE LLEVARON LA ESTATUA DE LA DIOSA.",
            "LA TIENEN EN SU CAMPAMENTO MAS AL SUR, JUNTO AL CAMINO DE LA MONTAÑA. LA GUARDA UNO DE ESOS INMORTALES. DEVUELVELA A SU PEDESTAL Y ARTEMISA SABRA PAGARTELO.",
        };
        static readonly string[] PriestessWait =
        {
            "EL CAMPAMENTO PERSA MAS AL SUR DEL CAMINO DE LA MONTAÑA. ALLI ESTA LA DIOSA, TIRADA EN EL SUELO COMO UN SACO.",
            "TEN CUIDADO CON EL INMORTAL. DICEN QUE ESOS NO SIENTEN EL MIEDO.",
            "SIN SU IMAGEN, EL TEMPLO ES SOLO PIEDRA. TRAELA DE VUELTA, TE LO RUEGO.",
        };
        static readonly string[] PriestessHead =
        {
            "SIN SU ROSTRO LA DIOSA NO PUEDE VERNOS. NO PODEMOS HACER EL RITO ASI.",
            "NO SE DONDE ESCONDIERON SU CABEZA. LOS PERSAS NO LA TENIAN... ALGUIEN SE LA LLEVO ANTES.",
            "BUSCALA, ESPARTANO. LA DIOSA GUIARA TUS PASOS.",
        };
        static readonly string[] PriestessAfter =
        {
            "LA CAZADORA VELA POR TI, ESPARTANO. CORRE COMO SUS CIERVAS.",
            "CADA NOCHE ENCENDEMOS LOS BRASEROS EN TU NOMBRE.",
            "ARTEMISA PROTEGE A LOS CAZADORES Y A LOS QUE ANDAN POR LOS BOSQUES. NO TE PERDERAS.",
        };
        static readonly string[] AcolyteLines =
        {
            "LA SACERDOTISA CALIRROE ESTA JUNTO AL ALTAR. HABLA CON ELLA.",
            "LOS PERSAS SE RIERON MIENTRAS SE LA LLEVABAN. LA DIOSA NO OLVIDA.",
            "DE NIÑAS SERVIMOS A ARTEMISA. NOS LLAMAN SUS OSAS.",
        };
        GameObject statueUp, statueDown, statueHead;
        Mesh statueFull, statueHeadless;
        bool doorOpened;
        Light statueGlow;
        bool statueMaking, riting;
        public bool Blessed => Gladiator.Progression.Blessings.Artemis;
        public GameObject StatueUp => statueUp;
        public GameObject StatueDown => statueDown;
        public GameObject StatueHead => statueHead;
        public bool FullStatue => statueUp != null && statueUp.GetComponent<MeshFilter>().sharedMesh == statueFull;
        public Fighter Priestess { get; private set; }

        /// <summary>The statue, the braziers and the blessing as the facts say (the facts are shared: online too).</summary>
        void Sanctuary()
        {
            var Q = Chapter1Quests.Instance;
            if (Priestess == null) foreach (var f in Folk) if (f != null && kinds.TryGetValue(f, out var k) && k == "priestess") Priestess = f;
            if (statueUp == null && !statueMaking) { statueMaking = true; StartCoroutine(MakeStatue()); return; }
            if (statueUp == null || Q == null) return;
            bool back = Q.Has("statue_back"), taken = Q.Has("statue_taken");
            if (statueUp.activeSelf != back) statueUp.SetActive(back);
            var want = Q.Has("head_back") ? statueFull : statueHeadless;
            var smf = statueUp.GetComponent<MeshFilter>(); if (smf.sharedMesh != want) smf.sharedMesh = want;
            if (statueHead != null && statueHead.activeSelf == Q.Has("head_found")) statueHead.SetActive(!Q.Has("head_found"));
            // the cliff tower's door: unbarred from inside, it swings open
            if (!doorOpened && Q.Has("tower2_open") && Chapter1Places.CliffDoor != null)
            {
                doorOpened = true;
                if (Chapter1Places.CliffDoorCol != null) Chapter1Places.CliffDoorCol.enabled = false;
                if (Chapter1Places.CliffBar != null) Chapter1Places.CliffBar.gameObject.SetActive(false);
                StartCoroutine(Door(Chapter1Places.CliffDoor));
            }
            if (statueDown.activeSelf == taken) statueDown.SetActive(!taken);
            foreach (var g in Chapter1Places.SanctuaryFlames) if (g != null && g.activeSelf != back) g.SetActive(back);
            if (Q.Has("rite_done") && !Gladiator.Progression.Blessings.Artemis)
            {
                Gladiator.Progression.Blessings.GrantArtemis(player);
                StartCoroutine(BlessedSay());
            }
        }

        IEnumerator BlessedSay() { yield return new WaitForSeconds(4.2f); hud?.ShowMessage("BENDICION DE ARTEMISA: +20% DE VIDA Y +8% DE VELOCIDAD, PARA SIEMPRE", 5f); }

        /// <summary>The goddess' image: a woman of the people of the game (a huntress, her bow in her hand), turned to
        /// marble: her shape is taken once, standing, and the woman is gone.</summary>
        IEnumerator MakeStatue()
        {
            var a = Gladiator.Character.CharacterAppearance.Random(new System.Random(8181), false);
            a.Name = "Artemisa"; a.Helmet = false; a.Femininity = 1f; a.Outfit = 2; a.Shirt = 1; a.Height = 0.75f; a.Muscle = 0.45f; a.Fat = 0.1f; a.HairStyle = 2; a.Beard = 0;
            var f = CharacterFactory.Create("Artemisa", a, new Vector3(0f, -900f, 0f), Quaternion.identity, player.TeamId, Gladiator.Character.ArmorSet.Empty);
            f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
            f.Equip(WeaponFactory.Create(WeaponLibrary.Bow));
            if (f.Controller != null) f.Controller.enabled = false;
            for (int k = 0; k < 6; k++) yield return null;
            var root = f.transform;
            Matrix4x4 inv = root.worldToLocalMatrix;
            var parts = new List<CombineInstance>();
            var temp = new List<Mesh>();
            foreach (var smr in f.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || smr.sharedMesh == null) continue;
                var m = new Mesh(); smr.BakeMesh(m, true); temp.Add(m);
                for (int s = 0; s < m.subMeshCount; s++) parts.Add(new CombineInstance { mesh = m, subMeshIndex = s, transform = inv * Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one) });
            }
            foreach (var mf in f.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) parts.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = inv * mf.transform.localToWorldMatrix });
            }
            var mesh = new Mesh { name = "artemis_statue", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            var col = new Color[mesh.vertexCount]; for (int i = 0; i < col.Length; i++) col[i] = Color.white; mesh.colors = col;
            mesh.RecalculateBounds();
            foreach (var m in temp) Destroy(m);
            // the same, without the head (the Persians' plunder: someone took her head away), and the head alone
            {
                float neck = mesh.bounds.min.y + mesh.bounds.size.y * 0.855f;
                var v = mesh.vertices; var body = new List<int>(); var head = new List<int>();
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var tr = mesh.GetTriangles(s);
                    for (int i = 0; i < tr.Length; i += 3) { float cy = (v[tr[i]].y + v[tr[i + 1]].y + v[tr[i + 2]].y) / 3f; (cy < neck ? body : head).AddRange(new[] { tr[i], tr[i + 1], tr[i + 2] }); }
                }
                Mesh Part(string n, List<int> tri) { var m = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.vertices = v; m.normals = mesh.normals; m.uv = mesh.uv; m.colors = mesh.colors; m.SetTriangles(tri, 0); m.RecalculateBounds(); return m; }
                statueFull = mesh; statueHeadless = Part("artemis_headless", body);
                var headMesh = Part("artemis_head", head);
                statueHead = new GameObject("ArtemisHead");
                statueHead.AddComponent<MeshFilter>().sharedMesh = headMesh;
                statueHead.AddComponent<MeshRenderer>().sharedMaterial = PS2Materials.Get("artemis_marble", Texture2D.whiteTexture, new Color(0.9f, 0.88f, 0.84f));
                float sc = 2.2f / Mathf.Max(0.5f, mesh.bounds.size.y);
                statueHead.transform.localScale = Vector3.one * sc;
                if (Chapter1Places.Marks.TryGetValue("head_spot", out var hs)) statueHead.transform.SetPositionAndRotation(hs - Vector3.up * (neck - 0.02f) * sc, Quaternion.Euler(0f, 200f, 0f));
                Debug.Log($"[CH1] the statue's head: {head.Count / 3} triangles, the body {body.Count / 3}");
            }
            Destroy(f.gameObject);
            float tall = mesh.bounds.size.y;
            var mat = PS2Materials.Get("artemis_marble", Texture2D.whiteTexture, new Color(0.9f, 0.88f, 0.84f));
            GameObject Make(string n)
            {
                var go = new GameObject(n);
                go.AddComponent<MeshFilter>().sharedMesh = statueHeadless;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.transform.localScale = Vector3.one * (2.2f / Mathf.Max(0.5f, tall));
                return go;
            }
            var M = Chapter1Places.Marks;
            statueUp = Make("ArtemisOnPedestal");
            if (M.TryGetValue("artemis_pedestal", out var ped))
            {
                Vector3 face = M.TryGetValue("sanctuary", out var front) ? front - ped : Vector3.forward; face.y = 0f;
                statueUp.transform.SetPositionAndRotation(ped, Quaternion.LookRotation(face));
            }
            statueGlow = new GameObject("ArtemisGlow").AddComponent<Light>();
            statueGlow.transform.SetParent(statueUp.transform, false); statueGlow.transform.localPosition = new Vector3(0f, tall * 0.6f, 0.8f);
            statueGlow.type = LightType.Point; statueGlow.range = 9f; statueGlow.intensity = 0f; statueGlow.color = new Color(0.7f, 0.82f, 1f); statueGlow.shadows = LightShadows.None;
            statueUp.SetActive(false);
            statueDown = Make("ArtemisStolen");
            if (M.TryGetValue("statue_loot", out var loot))
            {
                Vector3 d = M.TryGetValue("statue_loot_dir", out var ld) ? ld - loot : Vector3.forward; d.y = 0f;
                // lying on her back on the cloth, her feet towards the cart
                statueDown.transform.SetPositionAndRotation(loot + Vector3.up * 0.22f + d.normalized * 1.1f, Quaternion.LookRotation(d) * Quaternion.Euler(-90f, 0f, 0f));
            }
            Debug.Log($"[CH1] the statue of Artemis: {mesh.vertexCount} verts from {parts.Count} parts, {tall:0.00} m made 2,2 m");
        }

        // ------------------------------------------------------------------ what he carries
        // The statue (without her head) lies across his arms, the head is held in both hands before his chest, while his
        // weapons are put away; with a weapon drawn they go on his back (the statue) or at his belt (the head). Online,
        // only the one who took them carries them.
        // Online, each player's game tells the others the armour he wears and what he carries (NetAvatars "XS":
        // "id,id,...;statue|head|both|"), and his copy there is dressed and loaded the same.
        class Kit { public GameObject Statue, Head; public Transform HugAt; public Gladiator.Character.HumanoidRig Rig; public float Chest; }
        readonly Kit mine = new Kit();
        readonly Dictionary<Gladiator.Net.RemoteFighter, Kit> theirs = new Dictionary<Gladiator.Net.RemoteFighter, Kit>();
        readonly Dictionary<Gladiator.Net.RemoteFighter, string> theirArmor = new Dictionary<Gladiator.Net.RemoteFighter, string>();
        bool tookStatue, tookHead;
        public float CarryChest => mine.Chest;
        /// <summary>"statue", "head", "both" or null.</summary>
        public string Carrying { get; private set; }
        public Transform CarryShown => Shown(mine);
        static Transform Shown(Kit k) => k.Statue != null && k.Statue.activeSelf ? k.Statue.transform : k.Head != null && k.Head.activeSelf ? k.Head.transform : null;
        /// <summary>For the tests: what a companion's copy shows in our game (null: nothing), and the armour it wears.</summary>
        public Transform RemoteCarryShown(Gladiator.Net.RemoteFighter r) => r != null && theirs.TryGetValue(r, out var k) ? Shown(k) : null;
        public static string ArmorKey(IEnumerable<string> ids) { var l = new List<string>(ids); l.Sort(System.StringComparer.Ordinal); return string.Join(",", l); }

        /// <summary>For the tests: as if this player had picked them up himself.</summary>
        public void TestTook(bool statue, bool head) { tookStatue |= statue; tookHead |= head; }

        void LateUpdate()
        {
            Carry();
            Companions();
        }

        string MyExtra() => ArmorKey(Chapter1Loot.Worn(player)) + ";" + (Carrying ?? "");

        void Companions()
        {
            if (!online || player == null) return;
            var av = GetComponent<Gladiator.Net.NetAvatars>();
            if (av == null) return;
            if (av.LocalExtra == null) av.LocalExtra = MyExtra;
            foreach (var r in av.Remotes)
            {
                if (r == null || r.Fighter == null) continue;
                if (!theirs.TryGetValue(r, out var k)) theirs[r] = k = new Kit();
                string x = r.Extra;
                if (x == null) { CarryOn(r.Fighter, k, false, false); continue; }
                int semi = x.IndexOf(';');
                string armor = semi >= 0 ? x.Substring(0, semi) : x, carry = semi >= 0 ? x.Substring(semi + 1) : "";
                // dressed again when he changes it (or when his body was made anew from his profile)
                if (!r.Fighter.Ragdolled && ArmorKey(Chapter1Loot.Worn(r.Fighter)) != armor)
                {
                    var ids = new List<string>();
                    foreach (var s in armor.Split(',')) if (s.Length > 0) ids.Add(s);
                    Chapter1Loot.Dress(r.Fighter, ids);
                    k.Rig = null;
                    if (!theirArmor.TryGetValue(r, out var was) || was != armor) Debug.Log($"[CH1] {r.Fighter.DisplayName} now wears: {(armor.Length > 0 ? armor : "nothing")}");
                    theirArmor[r] = armor;
                }
                CarryOn(r.Fighter, k, carry == "statue" || carry == "both", carry == "head" || carry == "both");
            }
            List<Gladiator.Net.RemoteFighter> gone = null;
            foreach (var kv in theirs) if (kv.Key == null) (gone ??= new List<Gladiator.Net.RemoteFighter>()).Add(kv.Key);
            if (gone != null) foreach (var g in gone) { var k = theirs[g]; if (k.Statue != null) Destroy(k.Statue); if (k.Head != null) Destroy(k.Head); if (k.HugAt != null) Destroy(k.HugAt.gameObject); theirs.Remove(g); theirArmor.Remove(g); }
        }

        GameObject CarryPart(string n, Mesh m)
        {
            var go = new GameObject(n);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = PS2Materials.Get("artemis_marble", Texture2D.whiteTexture, new Color(0.9f, 0.88f, 0.84f));
            go.SetActive(false);
            return go;
        }

        void Hold(GameObject go, Transform body, Vector3 at, Quaternion rot, float sc)
        {
            if (go.transform.parent != body) go.transform.SetParent(body, false);
            if (!go.activeSelf) go.SetActive(true);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            go.transform.localScale = Vector3.one * sc;
            go.transform.localRotation = rot;
            go.transform.localPosition = at - rot * (Middle(m) * sc);
        }

        /// <summary>The middle of what a mesh shows (the head and the headless body share all the statue's vertices,
        /// so their bounds are the whole statue's).</summary>
        readonly Dictionary<Mesh, Vector3> middles = new Dictionary<Mesh, Vector3>();
        Vector3 Middle(Mesh m)
        {
            if (middles.TryGetValue(m, out var c)) return c;
            var v = m.vertices; var t = m.triangles;
            Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            foreach (int i in t) { lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); }
            c = t.Length > 0 ? (lo + hi) * 0.5f : m.bounds.center;
            middles[m] = c;
            return c;
        }

        void Carry()
        {
            if (player == null || statueHeadless == null || statueHead == null) return;
            var Q = Chapter1Quests.Instance;
            bool st = Q != null && Q.Has("statue_taken") && !Q.Has("statue_back") && (!online || tookStatue);
            bool hd = Q != null && Q.Has("head_found") && !Q.Has("head_back") && (!online || tookHead);
            Carrying = st && hd ? "both" : st ? "statue" : hd ? "head" : null;
            CarryOn(player, mine, st, hd);
        }

        /// <summary>The statue and / or the head on this fighter (ours, or a companion's copy).</summary>
        void CarryOn(Fighter f, Kit k, bool st, bool hd)
        {
            if (f == null || statueHeadless == null || statueHead == null) return;
            bool show = (st || hd) && f.gameObject.activeInHierarchy && f.IsAlive && !f.InActivity && !f.Ragdolled;
            if (k.Statue == null)
            {
                if (!show) return;
                k.Statue = CarryPart("CarriedStatue", statueHeadless);
                k.Head = CarryPart("CarriedHead", statueHead.GetComponent<MeshFilter>().sharedMesh);
                k.HugAt = new GameObject("HugAt").transform;
            }
            if (!show || !st) { if (k.Statue.activeSelf) k.Statue.SetActive(false); }
            if (!show || !hd) { if (k.Head.activeSelf) k.Head.SetActive(false); }
            if (!show) { if (f.Hug == k.HugAt) f.Hug = null; return; }
            Transform body = f.BodyRoot != null ? f.BodyRoot : f.transform;
            if (k.HugAt.parent != body) k.HugAt.SetParent(body, false);
            float sc = 2.2f / Mathf.Max(0.5f, statueFull.bounds.size.y);
            bool arms = f.Sheathed && f.Mounted == null;
            Vector3 hug = default;
            // the height of his chest now (crouching, it goes down with him)
            if (k.Rig == null) k.Rig = f.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            float chest = k.Rig != null ? body.InverseTransformPoint(k.Rig.Bones[Gladiator.Character.SomaSkeleton.Chest].position).y : 1.21f;
            k.Chest = chest;
            float lift = chest - 1.21f; // 1.21: his chest standing
            if (st)
            {
                // across the forearms, her face up; or lying across the shoulders, behind
                if (arms) { hug = new Vector3(0f, 1.02f + lift, 0.4f); Hold(k.Statue, body, hug, Quaternion.LookRotation(Vector3.up, Vector3.right), sc); hug += Vector3.down * 0.1f; f.HugHalf = 0.3f; }
                else Hold(k.Statue, body, new Vector3(0f, 1.22f + lift, -0.34f), Quaternion.LookRotation(Vector3.up, Vector3.left), sc);
            }
            if (hd)
            {
                // in both hands before the chest (when the arms are free), or at the belt
                if (arms && !st) { hug = new Vector3(0f, 1.12f + lift, 0.36f); Hold(k.Head, body, hug, Quaternion.identity, sc); hug += Vector3.down * 0.02f; f.HugHalf = 0.13f; }
                else Hold(k.Head, body, new Vector3(-0.26f, 0.92f + lift, 0.04f), Quaternion.Euler(0f, -90f, 0f), sc);
            }
            k.HugAt.localPosition = hug; k.HugAt.localRotation = Quaternion.identity;
            f.Hug = arms ? k.HugAt : null;
        }

        void TakeHead()
        {
            tookHead = true;
            var Q = Chapter1Quests.Instance; if (Q == null) return;
            Q.Set("head_found");
            hud?.ShowMessage(Q.Has("q_artemis") ? "BAJO EL TRAPO HAY UNA CABEZA DE MARMOL: ES LA DE ARTEMISA" : "BAJO EL TRAPO HAY UNA CABEZA DE MUJER, DE MARMOL. TE LA LLEVAS", 4f);
            Debug.Log("[CH1] the statue's head found on top of the cliff tower");
        }

        void HeadBack()
        {
            var Q = Chapter1Quests.Instance; if (Q == null) return;
            Q.Set("head_back");
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f);
            hud?.ShowMessage("LA DIOSA VUELVE A TENER SU ROSTRO", 3f);
            if (Priestess != null) StartCoroutine(Speak(Priestess.DisplayName.ToUpperInvariant(), new[] { "¡YA ESTA ENTERA! ESTA NOCHE, BAJO LA LUNA, HAREMOS EL RITO. HABLA CONMIGO AL ANOCHECER." }));
            Debug.Log("[CH1] the statue of Artemis has her head again");
        }

        void TakeStatue()
        {
            tookStatue = true;
            var Q = Chapter1Quests.Instance; if (Q == null) return;
            if (!Q.Has("q_artemis")) Q.Set("q_artemis");
            Q.Set("statue_taken");
            Gladiator.Audio.AudioManager.At3D("door_open", player.transform.position, 0.5f);
            hud?.ShowMessage("CARGAS CON LA ESTATUA DE ARTEMISA: LLEVALA A SU SANTUARIO", 3.5f);
            Debug.Log("[CH1] the statue of Artemis taken from the Persians");
        }

        void StatueBack()
        {
            var Q = Chapter1Quests.Instance; if (Q == null) return;
            Q.Set("statue_back");
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f);
            hud?.ShowMessage("LA DIOSA VUELVE A SU CASA... PERO SIN CABEZA", 3.5f);
            if (Priestess != null && hud?.Dialogue != null) StartCoroutine(Speak(Priestess.DisplayName.ToUpperInvariant(), Q.Has("head_found")
                ? new[] { "¡Y TRAES TAMBIEN SU CABEZA! PONSELA, ESPARTANO." }
                : new[] { "PERO... ¡LE FALTA LA CABEZA! SE LA ARRANCARON. SIN SU ROSTRO NO PODEMOS HACER EL RITO.", "LOS PERSAS NO LA TENIAN. NO SE DONDE PUEDE ESTAR... BUSCALA, TE LO RUEGO." }));
            Debug.Log("[CH1] the statue of Artemis is back on her pedestal");
        }

        static bool Night => Chapter1.Hour >= 20f || Chapter1.Hour < 5f;

        /// <summary>Under the moon: the priestess and her girls pray before the goddess, the statue shines silver, and
        /// the Spartan has her blessing. By day she offers to wait with him for the night (alone; together the night
        /// comes by itself).</summary>
        IEnumerator Rite()
        {
            riting = true;
            string who = Priestess != null ? Priestess.DisplayName.ToUpperInvariant() : "LA SACERDOTISA";
            if (!Night)
            {
                if (online) { yield return Speak(who, new[] { "EL RITO SE HACE BAJO LA LUNA. VUELVE CUANDO ANOCHEZCA (DESDE LAS 20:00)." }); riting = false; yield break; }
                yield return Speak(who, new[] { "EL RITO SE HACE BAJO LA LUNA. QUEDATE CONMIGO JUNTO AL ALTAR HASTA QUE ANOCHEZCA." });
                var foes = Chapter1Foes.Instance;
                if (foes != null) yield return foes.FadeTo(1f, 0.6f);
                Chapter1.Advance((21f - Chapter1.Hour + 24f) % 24f);
                yield return new WaitForSecondsRealtime(0.8f);
                if (foes != null) yield return foes.FadeTo(0f, 0.8f);
            }
            // they kneel before the goddess
            Vector3 ped = Chapter1Places.Marks.TryGetValue("artemis_pedestal", out var pp) ? pp : player.transform.position;
            foreach (var f in Folk)
                if (f != null && f.gameObject.activeInHierarchy && kinds.TryGetValue(f, out var k) && (k == "priestess" || k == "acolyte"))
                {
                    Vector3 to = ped - f.transform.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.01f) f.SetFacing(to);
                    f.TryActivity(Fighter.ActPray);
                }
            yield return Speak(who, new[]
            {
                "ARTEMISA, SEÑORA DE LAS FIERAS, HIJA DE LETO, HERMANA DEL QUE HIERE DE LEJOS: TU IMAGEN HA VUELTO A SU CASA.",
                "MIRA A ESTE HOMBRE QUE TE LA DEVOLVIO. QUE CORRA COMO TUS CIERVAS Y AGUANTE COMO TUS ROBLES.",
            });
            // the goddess answers: silver light on her
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.35f);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) { if (statueGlow != null) statueGlow.intensity = Mathf.Sin(Mathf.Clamp01(t / 2.5f) * Mathf.PI) * 6f; yield return null; }
            if (statueGlow != null) statueGlow.intensity = 0.8f;
            Chapter1Quests.Instance?.Set("rite_done");
            Sanctuary();
            yield return Speak(who, new[] { "LA DIOSA TE HA OIDO, ESPARTANO. VE CON ELLA. Y CUANDO CACES, DEJALE SU PARTE." });
            foreach (var f in Folk) if (f != null && f.InActivity && kinds.TryGetValue(f, out var k) && (k == "priestess" || k == "acolyte")) f.StopActivity();
            Debug.Log($"[CH1] the rite of Artemis at {Journey.Clock(Chapter1.Hour)}: blessed={Gladiator.Progression.Blessings.Artemis}");
            riting = false;
        }

        // ------------------------------------------------------------------ the trident of Poseidon
        static readonly string[] TridentAsk =
        {
            "ESPARTANO, AUN TE PEDIRE ALGO MAS. HACE UNA LUNA UNOS SAQUEADORES ENTRARON EN EL SANTUARIO DEL PUERTO Y SE LLEVARON EL TRIDENTE DE POSEIDON.",
            "ES NUESTRA RELIQUIA: CON EL BENDECIMOS LAS BARCAS ANTES DE SALIR AL MAR. DICEN LOS PASTORES QUE SU JEFE SE ESCONDE EN LAS TORRES. TRAENOSLO Y EL MAR VOLVERA A SERNOS PROPICIO.",
        };
        static readonly string[] TridentWait =
        {
            "EL TRIDENTE ESTA EN ALGUNA PARTE DE LAS TORRES. LO TIENE EL JEFE DE ESOS SAQUEADORES.",
            "DESDE QUE NO ESTA EL TRIDENTE, LAS REDES SALEN VACIAS. POSEIDON ESTA ENFADADO.",
            "SI LO ENCUENTRAS, USALO SIN MIEDO: POSEIDON PREFIERE VERLO EN MANOS DE UN VALIENTE QUE EN LAS DE UN LADRON.",
        };
        GameObject tridentShown;
        WeaponStats lastArm;
        bool tridentSaid;
        static bool IsTrident(Weapon w) => w != null && w.Stats == WeaponLibrary.PoseidonTrident;
        public bool HoldsTrident => player != null && (IsTrident(player.CurrentWeapon) || IsTrident(player.OffWeapon));
        public GameObject TridentShown => tridentShown;

        /// <summary>The trident in the Spartan's hands (the quest's step), the weapon he had before (given back at the
        /// end), and the trident on the shrine of the port once it is back.</summary>
        void Trident()
        {
            var Q = Chapter1Quests.Instance; if (Q == null || player == null) return;
            if (HoldsTrident)
            {
                if (!Q.Has("trident_taken")) Q.Set("trident_taken");
                if (!tridentSaid) { tridentSaid = true; hud?.ShowMessage("EL TRIDENTE DE POSEIDON: PUEDES LUCHAR CON EL HASTA DEVOLVERLO AL PUERTO", 4f); }
            }
            else if (player.CurrentWeapon != null && player.CurrentWeapon.Stats != null) lastArm = player.CurrentWeapon.Stats;
            if (Q.Has("trident_back") && tridentShown == null && Chapter1Places.Marks.TryGetValue("poseidon_shrine", out var at))
            {
                var w = WeaponFactory.Create(WeaponLibrary.PoseidonTrident);
                w.Relic = true;
                w.enabled = false;
                tridentShown = w.gameObject;
                tridentShown.name = "PoseidonTridentOnShrine";
                tridentShown.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.Euler(0f, 0f, 0f));
                // laid on the rest between the posts, its prongs to one side
                // standing between the posts, its prongs up
                tridentShown.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                var rs = tridentShown.GetComponentsInChildren<Renderer>(); Bounds bb = rs.Length > 0 ? rs[0].bounds : new Bounds(at, Vector3.zero); foreach (var r in rs) bb.Encapsulate(r.bounds);
                tridentShown.transform.position += new Vector3(at.x - bb.center.x, at.y + 0.02f - bb.min.y, at.z - bb.center.z);
            }
        }

        /// <summary>The trident given back: out of the Spartan's hands (his own weapon in them again), onto its shrine.</summary>
        IEnumerator TridentBack()
        {
            var Q = Chapter1Quests.Instance;
            var w = IsTrident(player.CurrentWeapon) ? player.CurrentWeapon : null;
            if (w != null) { player.DropWeapon(Vector3.zero); Destroy(w.gameObject); }
            player.Equip(WeaponFactory.Create(lastArm != null && lastArm != WeaponLibrary.PoseidonTrident ? lastArm : WeaponLibrary.Dory));
            Q?.Set("trident_back");
            Gladiator.Progression.Experience.Gain(150, "el tridente de Poseidon");
            player.Health.Heal(player.Health.Max);
            Trident();
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.3f);
            string who = Elder != null ? Elder.DisplayName.ToUpperInvariant() : "EUMEO";
            yield return Speak(who, new[]
            {
                "¡EL TRIDENTE! ¡HA VUELTO A CASA! MIRAD TODOS: EL ESPARTANO NOS LO HA DEVUELTO.",
                "LO PONDREMOS EN SU SITIO, EN EL SANTUARIO DE LA PLAZA. MAÑANA LAS BARCAS SALDRAN BENDECIDAS. POSEIDON TE GUARDE EN EL MAR, HIJO DE ESPARTA.",
                "Y ESCUCHA: SI QUIERES PASAR AL OTRO LADO DE LA MURALLA, TEON TE LLEVARA EN SU BARCA, DE NOCHE, BORDEANDO LA COSTA. HABLA CON EL CUANDO ESTES LISTO.",
            });
            Q?.Set("way_boat");
            Debug.Log("[CH1] the trident of Poseidon is back in the port");
        }

        // ------------------------------------------------------------------ the fishing port
        static readonly string[] FisherAfter =
        {
            "GRACIAS, ESPARTANO. CREIAMOS QUE NO SALDRIAMOS VIVOS DE CASA.",
            "QUE POSEIDON TE GUARDE EN EL MAR Y EN LA TIERRA.",
            "ROMPIERON LAS REDES Y SE LLEVARON EL PESCADO... PERO ESTAMOS VIVOS. GRACIAS A TI.",
            "SI VAS HACIA TEBAS POR LA COSTA, EL CAMINO SIGUE AL SUR, JUNTO AL MAR.",
            "MI MARIDO QUERIA SALIR A PELEAR CON UN REMO. MENOS MAL QUE LLEGASTE TU.",
            "ESOS PERSAS VINIERON EN UNA BARCA DESDE SUS NAVES. VOLVERAN, PERO HOY NO.",
        };
        /// <summary>The people of the port are out of their houses (after the Persians were driven out).</summary>
        bool portOut, portComing, thanking;
        public bool PortOut => portOut;
        public Fighter Elder { get; private set; }
        public int CameOut { get; private set; }

        void Port()
        {
            if (Elder == null) for (int i = 0; i < Folk.Count && i < Chapter1Places.Folk.Count; i++) if (Chapter1Places.Folk[i].Kind == "fisher" && Folk[i] != null && Folk[i].DisplayName.Contains("anciano")) Elder = Folk[i];
            var Q = Chapter1Quests.Instance;
            if (!portComing && Q != null && Q.Has("port_thanked")) { portComing = true; Settled(); }
            if (!portComing && Q != null && Q.Has("port_free")) { portComing = true; StartCoroutine(ComeOut()); }
            if (Elder != null && Elder.gameObject.activeInHierarchy) Chapter1Places.Marks["port_elder"] = Elder.transform.position;
        }

        /// <summary>A saved game: the people of the port out already, their doors open, standing where they stand.</summary>
        void Settled()
        {
            foreach (var d in Chapter1Places.PortDoors)
            {
                if (d == null) continue;
                var td = d.GetComponent<Gladiator.Town.TownDoor>();
                if (td != null) { td.SetOpen(true); portOpen.Add(td); } else d.rotation = d.rotation * Quaternion.Euler(0f, -100f, 0f);
            }
            for (int i = 0; i < Folk.Count && i < Chapter1Places.Folk.Count; i++)
            {
                var m = Chapter1Places.Folk[i]; var f = Folk[i];
                if (m.Kind != "fisher" || f == null) continue;
                f.Controller.enabled = false; f.transform.SetPositionAndRotation(m.At, Quaternion.LookRotation(m.Face)); f.Controller.enabled = true;
                f.gameObject.SetActive(true);
                CameOut++;
            }
            portOut = true;
        }

        // ------------------------------------------------------------------ the fishermen's homes
        readonly HashSet<Gladiator.Town.TownDoor> portOpen = new HashSet<Gladiator.Town.TownDoor>();
        Gladiator.Town.HouseInterior homeIn;
        /// <summary>The home the player is in now (its roof hidden), for the tests.</summary>
        public Gladiator.Town.HouseInterior HomeIn => homeIn;

        /// <summary>The port's homes: a door opens as one comes up to it (and shuts behind him, unless its people came
        /// out of it); inside a storey (or at its door) its roof and the storeys above it hide, and its hearth is lit.</summary>
        void PortHomes()
        {
            var homes = Chapter1Places.PortHomes;
            if (homes.Count == 0 || player == null) return;
            Vector3 p = player.transform.position;
            bool nearPort = !Chapter1Places.Marks.TryGetValue("port", out var port) || (new Vector3(p.x - port.x, 0f, p.z - port.z)).sqrMagnitude < 120f * 120f;
            bool nearVillage = Chapter1Places.Marks.TryGetValue("village", out var vil) && (new Vector3(p.x - vil.x, 0f, p.z - vil.z)).sqrMagnitude < 110f * 110f;
            if (!nearPort && !nearVillage)
            { if (homeIn != null) { homeIn.ShowUpper(true); homeIn.SetLights(false); homeIn = null; } return; }
            Gladiator.Town.HouseInterior inside = null;
            foreach (var h in homes)
            {
                if (h == null) continue;
                if (h.Contains(p)) inside = h;
                var dr = h.Door;
                if (dr == null) continue;
                Vector3 c = dr.Center; float dd = (new Vector3(p.x - c.x, 0f, p.z - c.z)).magnitude, dy = Mathf.Abs(p.y - c.y);
                if (dd < 1.9f && dy < 1.6f && !dr.IsOpen) dr.SetOpen(true);
                else if (dr.IsOpen && dd > 4.5f && !portOpen.Contains(dr)) dr.SetOpen(false);
                if (inside == null && dd < 2.4f && dy < 1.6f) inside = h;
            }
            if (inside == homeIn) return;
            if (homeIn != null) { homeIn.ShowUpper(true); homeIn.SetLights(false); }
            homeIn = inside;
            if (homeIn != null) { homeIn.ShowUpper(false); homeIn.SetLights(true); }
        }

        IEnumerator Door(Transform d)
        {
            if (d == null) yield break;
            var td = d.GetComponent<Gladiator.Town.TownDoor>();
            if (td != null) { td.SetOpen(true); portOpen.Add(td); yield break; } // a home's door: it swings by itself
            Gladiator.Audio.AudioManager.At3D("door_open", d.position, 0.8f);
            Quaternion a = d.rotation, b = a * Quaternion.Euler(0f, -100f, 0f);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.7f) { d.rotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, k)); yield return null; }
            d.rotation = b;
        }

        /// <summary>The Persians gone: the doors open one after another, the people come out, look about, and the
        /// elder comes to thank the Spartan.</summary>
        IEnumerator ComeOut()
        {
            yield return new WaitForSeconds(2.5f);
            var opened = new HashSet<int>();
            var walking = new List<int>();
            for (int i = 0; i < Folk.Count && i < Chapter1Places.Folk.Count; i++)
            {
                var m = Chapter1Places.Folk[i]; var f = Folk[i];
                if (m.Kind != "fisher" || f == null) continue;
                if (opened.Add(m.Door) && m.Door >= 0 && m.Door < Chapter1Places.PortDoors.Count) { StartCoroutine(Door(Chapter1Places.PortDoors[m.Door])); yield return new WaitForSeconds(0.3f); }
                f.Controller.enabled = false;
                f.transform.SetPositionAndRotation(m.From, Quaternion.LookRotation(m.Face));
                f.Controller.enabled = true;
                f.gameObject.SetActive(true);
                walking.Add(i);
                CameOut++;
                yield return new WaitForSeconds(0.2f);
            }
            portOut = true;
            Debug.Log($"[CH1] the port: {CameOut} people come out of {opened.Count} houses");
            // out to where they stand, then they look at the Spartan
            for (float t = 0f; t < 9f && walking.Count > 0; t += Time.deltaTime)
            {
                for (int w = walking.Count - 1; w >= 0; w--)
                {
                    var f = Folk[walking[w]]; var m = Chapter1Places.Folk[walking[w]];
                    if (f == null || !f.gameObject.activeInHierarchy) { walking.RemoveAt(w); continue; }
                    Vector3 d = m.At - f.transform.position; d.y = 0f;
                    if (d.magnitude < 0.5f || t > 8.5f) { f.Move(Vector3.zero); Vector3 to = player.transform.position - f.transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) f.SetFacing(to); walking.RemoveAt(w); continue; }
                    f.Move(d.normalized * 0.55f); f.SetFacing(d);
                }
                yield return null;
            }
            // the elder comes to the Spartan (when he is about) and thanks him
            if (Elder != null && !Chapter1Quests.Instance.Has("port_thanked"))
            {
                for (float t = 0f; t < 18f; t += Time.deltaTime)
                {
                    Vector3 d = player.transform.position - Elder.transform.position; d.y = 0f;
                    if (d.magnitude > 45f) break;           // he is gone: the elder waits for him
                    if (d.magnitude < 2.4f) break;
                    Elder.Move(d.normalized * 0.6f); Elder.SetFacing(d);
                    yield return null;
                }
                Elder.Move(Vector3.zero);
                Vector3 e = player.transform.position - Elder.transform.position; e.y = 0f;
                if (e.magnitude < 6f && !thanking) yield return Thanks();
            }
        }

        /// <summary>The elder's thanks (and the people's gift): the quest done.</summary>
        IEnumerator Thanks()
        {
            thanking = true;
            Vector3 to = player.transform.position - Elder.transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) Elder.SetFacing(to);
            foreach (var f in Folk) if (f != null && f != Elder && f.gameObject.activeInHierarchy && kinds.TryGetValue(f, out var k) && k == "fisher") { Vector3 q = player.transform.position - f.transform.position; q.y = 0f; if (q.magnitude < 30f && q.sqrMagnitude > 0.01f) f.SetFacing(q); }
            if (talking != null) StopCoroutine(talking);
            string who = Elder.DisplayName.ToUpperInvariant();
            Chapter1Quests.Instance?.Set("port_thanked");
            player.Health.Heal(player.Health.Max);
            hud?.ShowMessage("LOS PESCADORES: ¡GRACIAS, ESPARTANO! ¡GRACIAS!", 3f);
            yield return Speak(who, new[]
            {
                "¡SE HAN IDO! SALID, SALID TODOS: EL ESPARTANO HA ECHADO A LOS PERSAS DEL PUERTO.",
                "GRACIAS, HIJO DE ESPARTA. SI NO LLEGAS A VENIR, NOS HABRIAN QUEMADO LAS CASAS CON NOSOTROS DENTRO.",
            });
            yield return Speak(who, new[] { "NO TENEMOS ORO, PERO TOMA PESCADO SALADO Y VINO PARA EL CAMINO. QUE POSEIDON TE GUARDE." });
            hud?.ShowMessage("LOS PESCADORES TE DAN PESCADO Y VINO: RECUPERAS TODAS TUS FUERZAS", 3f);
            Debug.Log("[CH1] the port: the elder thanked the Spartan");
            thanking = false;
        }

        /// <summary>E by the hunter's body in the cave.</summary>
        void Examine()
        {
            hud?.Dialogue?.Say("LISIAS EL CAZADOR", "ES LISIAS. TIENE MORDISCOS POR TODO EL CUERPO: LOS LOBOS LO ARRASTRARON HASTA AQUI. SU LANZA ESTA ROTA A SU LADO.", 6f);
            Chapter1Quests.Instance?.Set("body");
        }

    }
}
