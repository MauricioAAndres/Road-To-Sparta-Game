using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.Progression;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter III's main line. Out of Thebes at dawn with Pantites and his men, Artembares' cavalry after them: over the
    /// plain to Plataea, out of the riders' sight or through them. Plataea is leaving before it is burnt: by nightfall its
    /// last families are to be told, the wheat loaded, old Lacon talked round. By night the riders come with torches; the
    /// Spartan holds them while the column sets out by one of three ways. An ambush on the climb, a night round the fire,
    /// and at the Oak Heads the pass is made ready and held against Artembares himself. Then down to the gates of Megara.
    /// (Alone for now. The column's needs and its camps: Chapter3Camp.cs. What each way has, and what chapter II left:
    /// Chapter3Ways.cs.)
    /// </summary>
    public partial class Chapter3Main : MonoBehaviour
    {
        public static Chapter3Main Instance { get; private set; }
        /// <summary>Tests of the land: nobody on it.</summary>
        public static bool Off;
        Fighter player; GameHUD hud; Chapter3Director D; ArenaBootstrap boot;
        public Chapter3Cavalry Cavalry { get; private set; }
        public Chapter3Column Column { get; private set; }

        readonly HashSet<string> facts = new HashSet<string>();
        public bool Has(string f) => facts.Contains(f);
        public void Learn(string f) { if (!facts.Add(f)) return; Debug.Log($"[CH3] fact: {f}"); Net?.Send("C3F", f); }
        public string Facts { get { var l = new List<string>(facts); l.Sort(System.StringComparer.Ordinal); return string.Join(",", l); } }

        public bool InScene { get; private set; }
        public bool Fighting { get; private set; }
        bool talking, busy, readying;
        public bool Busy => claiming || talking || busy || InScene || ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen;
        public readonly List<Fighter> Group = new List<Fighter>(), Foes = new List<Fighter>(), Archers = new List<Fighter>();
        readonly List<HorseRide> foeHorses = new List<HorseRide>();
        readonly List<Vector3> trail = new List<Vector3>();
        public Fighter Captain { get; private set; }
        public const string CaptainName = "Artembares, capitan de la caballeria";
        public const float Dusk = 20f;

        // Plataea
        public readonly Fighter[] Families = new Fighter[3]; public Fighter Elder { get; private set; }
        static readonly string[] FamilyNames = { "Teodora", "Eutico el alfarero", "Leucipa" };
        Vector3 square, sacks; Transform props, sackPile, onBack; int loaded; bool carrying;
        public int Loaded => loaded; public bool Carrying => carrying; public Vector3 SacksAt => sacks;
        public int FamiliesTold { get { int n = 0; for (int i = 0; i < 3; i++) if (Has("fam" + i)) n++; return n; } }
        /// <summary>How many walk with him.</summary>
        public int People { get; private set; }
        public int Lost { get; private set; }
        public int Falls { get; private set; }
        // the pass
        public Vector3 LogsAt, StonesAt, PostsAt, HeadsAt; bool stonesGone; public int Rolled { get; private set; }
        public int Wave { get; private set; }
        public static readonly string[] Preps = { "prep_logs", "prep_stones", "prep_posts" };
        public int Prepared { get { int n = 0; foreach (var p in Preps) if (Has(p)) n++; return n; } }

        public static Chapter3Main Attach(GameObject host, Fighter p, GameHUD h, Chapter3Director d, ArenaBootstrap b)
        {
            var m = host.AddComponent<Chapter3Main>(); m.player = p; m.hud = h; m.D = d; m.boot = b; Instance = m; m.Begin(); return m;
        }
        void OnDestroy() { if (Instance == this) Instance = null; Pack.QuestSource = null; NetEnd(); }

        // ------------------------------------------------------------------ who and what is there
        void Begin()
        {
            ChapterSave.Ch3 s = Chapter3.Resume ? Chapter3.Saved() : null; if (Net == null) Chapter3.Id = s != null ? s.Id : ""; if (string.IsNullOrEmpty(Chapter3.Id)) Chapter3.Id = System.Guid.NewGuid().ToString("N");
            foreach (var f in Chapter3.Past) facts.Add(f);
            if (s != null)
            {
                foreach (var f in s.Facts) facts.Add(f); foreach (var f in s.Found) D.Found.Add(f);
                Chapter3.Day = s.Day; Chapter3.Hour = s.Hour; People = s.People; Lost = s.Lost; loaded = s.Loaded;
                Chapter1Loot.Drachmas = s.Drachmas;
            }
            var pack = s != null ? s.Pack : Chapter3.Kit;
            if (pack != null && pack.Count > 0) { Pack.Restore(pack); if (Pack.Wearing != Thebes.Cloth) Pack.WearClothes(player, Pack.Wearing); }
            Chapter3.Kit = null;
            props = new GameObject("Chapter3Main").transform;
            var pl = G3.Of("plataea"); square = Chapter3Land.At(pl.X, pl.Y);
            HeadsAt = Chapter3Land.At(334f, 577f); LogsAt = Chapter3Land.At(334.4f, 568f); StonesAt = Chapter3Land.At(334f, 573f) + Vector3.right * 3.2f; PostsAt = Chapter3Land.At(334.4f, 580f);
            // Pantites and his (Alfeo, if he did not stay at the Electra gate; Fanocles, if he was let out of jail)
            var names = new List<string> { "Pantites, el mensajero", "Maron" }; if (!Has("ch2_alfeo_dead")) names.Add("Alfeo"); names.Add("Eurito"); if (Has("ch2_res_prisoner")) names.Add("Fanocles");
            Vector3 at0 = player.transform.position;
            if (Leads) foreach (var n in names) // (online the leader's game runs them)
            {
                int i = System.Array.IndexOf(new[] { "Pantites, el mensajero", "Maron", "Alfeo", "Eurito", "Fanocles" }, n);
                var look = Prologue.SpartanLook(n, i == 4 ? 8990 : 8800 + i * 41); look.Helmet = false; look.Cape = 0; look.NoCrest = true; // (as they went into Thebes: nothing of Sparta to be seen)
                look.ClothOverride = i == 0 ? new Color(0.42f, 0.36f, 0.3f) : i == 4 ? new Color(0.45f, 0.4f, 0.28f) : new Color(0.36f, 0.35f, 0.33f) * (0.9f + 0.05f * i);
                var f = CharacterFactory.Create(n, look, at0, Quaternion.identity, player.TeamId, Gladiator.Character.ArmorSet.Empty);
                f.Equip(WeaponFactory.Create(WeaponLibrary.Kopis)); f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
                var ai = f.gameObject.AddComponent<EnemyAI>(); ai.Aggression = 0.7f; ai.BlockChance = 0.4f; ai.DodgeChance = 0.15f; ai.NoKicks = true; ai.enabled = false; Portraits.Tag(f, i == 4 ? "Hoplita" : "Espartano"); boot.BotLooks[f] = look;
                Group.Add(f);
            }
            GroupBeside();
            Column = Chapter3Column.Attach(gameObject, player); Column.SetWay(Way);
            if (Has("evac")) { if (s != null) Restore(s); else Provision(); }
            if (Leads)
            {
                Cavalry = Chapter3Cavalry.Attach(gameObject, player, boot, hud);
                Cavalry.OnFirstSight = _ => { if (!Has("taught") && !talking) StartCoroutine(Wide(Teach())); };
                if (Has("evac")) Cavalry.Leave();
            }
            Townsfolk();
            if (Has("evac"))
            {
                Burn(); Column.S = s != null ? s.S : 60f; Limits(); Column.Gather(FamiliesTold, Has("elder"), Way != "shepherds"); Joined(); Column.Halt = false;
                if (Has("prep_logs")) Logs(); if (Has("prep_stones")) Stones(); if (Has("prep_posts") && !Has("stand_won")) Posts();
            }
            else Column.Gather(FamiliesTold, Has("elder"), true);
            LifeBegin(s);
            Pack.QuestSource = Quests; NetBegin();
            if (s != null) Debug.Log($"[CH3] on from the save: day {Chapter3.Day} {Journey.Clock(Chapter3.Hour)}, {People} people, column at {Column.S:0}/{Column.Len:0} by the {Way}; {Facts}");
            else Debug.Log($"[CH3] the main line: {Group.Count} with him; from chapter II [{Facts}]");
            if (!Has("set_out")) StartCoroutine(Opening());
        }

        public string Way => Has("way_woods") ? "woods" : Has("way_shepherds") ? "shepherds" : "pass";
        static string WayName(string w) => w == "woods" ? "EL BOSQUE" : w == "shepherds" ? "EL SENDERO DE LOS PASTORES" : "EL PASO";
        void Limits() { Column.Limit = !Has("evac") ? 34f : !Has("camped") ? Column.CampS : !Has("stand_won") ? Column.HeadsS + 75f : !Has("noon") ? Column.NoonS : Column.Len - 7f; }

        void GroupBeside()
        {
            Vector3 back = -player.transform.forward, side = player.transform.right; trail.Clear();
            for (int i = 0; i < Group.Count; i++) { Vector3 p = player.transform.position + back * (2f + i / 2 * 1.6f) + side * (i % 2 == 0 ? 1.2f : -1.2f); p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.15f; Chapter3Director.Put(Group[i], p); Group[i].SetFacing(player.transform.forward); }
        }

        void Townsfolk()
        {
            if (Has("evac")) return;
            // three doors of Plataea, far from each other
            var doors = new List<(Vector3 at, Vector3 outw, float a)>();
            foreach (var h in Chapter1Places.PortHomes)
            {
                if (h == null || h.Floor != 0 || h.Door == null) continue; Vector3 c = h.Door.Center, d = c - square; d.y = 0f; if (d.magnitude > 118f) continue;
                Vector3 o = c - h.transform.position; o.y = 0f; o = Mathf.Abs(Vector3.Dot(o, h.transform.forward)) > Mathf.Abs(Vector3.Dot(o, h.transform.right)) ? h.transform.forward * Mathf.Sign(Vector3.Dot(o, h.transform.forward)) : h.transform.right * Mathf.Sign(Vector3.Dot(o, h.transform.right));
                doors.Add((c, o, Mathf.Atan2(d.x, d.z)));
            }
            doors.Sort((a, b) => a.a.CompareTo(b.a));
            for (int i = 0; i < 3 && doors.Count >= 3; i++)
            {
                if (Has("fam" + i)) continue; var d = doors[i * doors.Count / 3]; Vector3 p = d.at + d.outw * 2.4f + Vector3.Cross(Vector3.up, d.outw) * 1.5f; p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.15f;
                Families[i] = Chapter3Column.Person(FamilyNames[i], 4900 + i * 13, p, i != 1, player.TeamId); Chapter3Director.Put(Families[i], p); Families[i].SetFacing(d.outw); Asleep(Families[i]);
            }
            if (!Has("elder") && !Has("elder_stays"))
            {
                Vector3 p = square + new Vector3(-43f, 0f, 4f); p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.15f;
                Elder = Chapter3Column.Person("Lacon el viejo", 4790, p, false, player.TeamId, true); Chapter3Director.Put(Elder, p); Elder.SetFacing(Vector3.right); Asleep(Elder);
            }
            sacks = square + new Vector3(-22f, 0f, 25f); sacks.y = Chapter3Land.HeightAt(sacks.x, sacks.z);
            if (!Has("wheat")) { var go = ModelProps.Spawn(props, "crates_sacks", sacks, 1.5f, 40f); sackPile = go != null ? go.transform : null; }
        }
        // (the far ones stand still, switched off, until he comes near: the ground under them is not solid yet)
        void Asleep(Fighter f) { f.gameObject.SetActive(false); }
        void WakeNear(Fighter f) { if (f == null) return; bool on = (f.transform.position - player.transform.position).sqrMagnitude < 170f * 170f; if (f.gameObject.activeSelf != on) f.gameObject.SetActive(on); if (on) { f.Move(Vector3.zero); if ((f.transform.position - player.transform.position).sqrMagnitude < 36f) f.SetFacing(player.transform.position - f.transform.position); } }

        // ------------------------------------------------------------------ words
        IEnumerator Say(string who, string line)
        {
            float secs = Mathf.Clamp(line.Length * 0.055f, 2.6f, 7f);
            SayOut(who, line, secs);
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(who, line, secs, true); else hud?.ShowMessage(who + ": " + line, secs);
            yield return DialogueBox.Wait(hud != null ? hud.Dialogue : null, secs);
        }
        void Hush() { hud?.Dialogue?.Hide(); }
        void Banner(string a, string b, float secs, Color? c = null) { hud?.ShowBanner(a, b, c ?? Gold); D.BannerFor(secs); Net?.Send("C3BAN", F(secs) + "|" + (c != null ? 1 : 0) + "|" + a + "|" + b); }
        static readonly Color Red = new Color(1f, 0.42f, 0.3f);
        Image fade;
        IEnumerator Fade(float to, float secs)
        {
            var root = hud != null && hud.Compass != null ? hud.Compass.transform.parent as RectTransform : null;
            if (fade == null && root != null)
            {
                var go = new GameObject("Ch3Fade", typeof(RectTransform)); go.transform.SetParent(root, false); var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                fade = go.AddComponent<Image>(); fade.color = new Color(0f, 0f, 0f, 0f); fade.raycastTarget = false;
            }
            if (fade == null) yield break;
            fade.transform.SetAsLastSibling(); float from = fade.color.a;
            for (float t = 0f; t < secs; t += Time.deltaTime) { fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / secs)); yield return null; }
            fade.color = new Color(0f, 0f, 0f, to);
        }
        PlayerController Freeze() { Prompt(null); var pc = player.GetComponent<PlayerController>(); if (pc != null && pc.enabled) { pc.enabled = false; player.Move(Vector3.zero); player.SetBlock(false); return pc; } return null; }

        IEnumerator Opening()
        {
            InScene = true;
            yield return new WaitForSeconds(8f);
            talking = alone = true;
            yield return Say("PANTITES", "LO HICIMOS, HERMANO. TEBAS QUEDA ATRAS. MEGARA, LA PRIMERA CIUDAD QUE NO SE HA RENDIDO, ESTA DETRAS DE ESA MONTAÑA.");
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.5f);
            yield return Say("PANTITES", "¿OYES EL CUERNO? YA SABEN QUE FALTAMOS. ARTEMBARES, EL CAPITAN DE LA CABALLERIA, NO DEJA ESCAPAR A NADIE.");
            yield return Say("MARON", "A CABALLO NOS ALCANZAN EN CAMPO ABIERTO. PERO EL TRIGO ESTA ALTO: AGACHADOS AHI DENTRO NO NOS VEN.");
            yield return Say("PANTITES", "A PLATEA, ENTONCES. SON DE LOS NUESTROS DESDE MARATON. CRUZAD EL RIO POR EL PUENTE, O POR LOS VADOS SI LO VIGILAN.");
            Hush(); talking = alone = false; InScene = false; Learn("set_out");
            hud?.ShowMessage("LLEGA A PLATEA.  EN EL TRIGO, AGACHATE (" + InputBindings.Short(GameAction.Crouch) + ") Y LOS JINETES NO TE VERAN", 6f);
        }

        IEnumerator Teach()
        {
            Learn("taught"); talking = true;
            yield return Say("PANTITES", "¡JINETES! AL TRIGO Y AGACHADOS, O PREPARATE A PELEAR: UN BUEN GOLPE LOS TIRA DE LA SILLA.");
            Hush(); talking = false;
        }

        // ------------------------------------------------------------------ every frame
        string prompt; string Key => GameInput.UsingGamepad ? "(A) " : "[E] ";
        void Prompt(string t) { if (t == prompt) return; prompt = t; if (hud != null) hud.PromptOverride = t; }
        float aimT, statT, meadowT;
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < 3; i++) WakeNear(Families[i]); WakeNear(Elder);
            NetStep(dt); GroupUpdate(dt);
            if (D.Down && Net == null) { Prompt(null); return; } // (online the world goes on)
            LifeStep(dt);
            Progress(dt); if (D.Down) { Prompt(null); return; }
            if (Net != null && !InScene && Raise(dt)) return;
            if (Busy || GameInput.Paused || !player.IsAlive) { Prompt(null); return; }
            string want = null; System.Action act = null; What(ref want, ref act);
            Prompt(want != null ? Key + want : null);
            if (act != null && GameInput.InteractPressed) { Prompt(null); Do(want, act); }
        }

        /// <summary>What E does here (also for the tests).</summary>
        public void What(ref string want, ref System.Action act)
        {
            StoryWhat(ref want, ref act); if (want == null) LifeWhat(player.transform.position, ref want, ref act); // (the story's own first)
        }
        void StoryWhat(ref string want, ref System.Action act)
        {
            Vector3 p = player.transform.position;
            if (NearFight) { if (Has("prep_stones") && !stonesGone && Wave > 0 && Flat(p - StonesAt) < 3f) { want = "SOLTAR LAS PIEDRAS"; act = () => { Act("roll"); StartCoroutine(Roll(true)); }; } return; }
            if (player.Mounted != null || Chased) return;
            var chief = Column.Chief; bool byChief = chief != null && Flat(p - chief.transform.position) < 2.8f;
            if (!Has("evac"))
            {
                if (byChief) { want = "HABLAR CON ARIMNESTO"; act = () => { if (!Has("plataea_met")) StartCoroutine(Meet()); else if (Leads) StartCoroutine(Leave(false)); else LeaderOnly("POR DONDE SUBIR LO DECIDE EL LIDER, HABLANDO CON ARIMNESTO"); }; return; }
                if (!Has("plataea_met")) return;
                for (int i = 0; i < 3; i++) if (Families[i] != null && !Has("fam" + i) && Flat(p - Families[i].transform.position) < 2.6f) { int k = i; want = "AVISAR A " + FamilyNames[i].ToUpperInvariant(); act = () => StartCoroutine(Family(k)); return; }
                if (Elder != null && !Has("elder") && !Has("elder_stays") && Flat(p - Elder.transform.position) < 2.8f) { want = "HABLAR CON LACON EL VIEJO"; act = () => StartCoroutine(ElderTalk()); return; }
                if (!Has("wheat") && !carrying && loaded + Loads("sack") < 3 && hera == null && Flat(p - sacks) < 3f) { want = "CARGAR UN SACO DE TRIGO  (" + loaded + "/3)"; act = TakeSack; return; }
                if (carrying && Column.Wagon != null && Flat(p - Column.Wagon.position) < 4.2f) { want = "DEJAR EL SACO EN EL CARRO"; act = PutSack; }
                return;
            }
            if (AtCamp) { CampWhat(ref want, ref act); return; }
            if (WayWhat(p, byChief, ref want, ref act)) return;
            if (Straggler != null && Flat(p - Straggler.transform.position) < 2.8f) { want = "LEVANTAR A " + Straggler.DisplayName.ToUpperInvariant(); act = () => Fetch(true); return; }
            if (Has("meadow") && !Has("stand_won"))
            {
                if (!Has("prep_logs") && Flat(p - LogsAt) < 3f) { want = "CRUZAR TRONCOS EN EL CAMINO  (LOS JINETES TENDRAN QUE DESMONTAR)"; act = () => StartCoroutine(Prepare("prep_logs")); }
                else if (!Has("prep_stones") && Flat(p - StonesAt) < 3f) { want = "AMONTONAR PIEDRAS EN LA LADERA  (PARA SOLTARLAS EN LA PELEA)"; act = () => StartCoroutine(Prepare("prep_stones")); }
                else if (!Has("prep_posts") && Flat(p - PostsAt) < 3f) { want = "APOSTAR A DOS ARQUEROS PLATEOS"; act = () => StartCoroutine(Prepare("prep_posts")); }
                else if (Flat(p - HeadsAt) < 3f) { want = Column.S >= Column.HeadsS + 40f ? "ESPERAR A ARTEMBARES  (" + Prepared + "/3 PREPARADO)" : "LA COLUMNA AUN NO HA PASADO"; act = () => { if (Column.S < Column.HeadsS + 40f) return; if (Leads) StartCoroutine(Wide(Stand())); else Act("stand"); }; }
                if (want != null) return;
            }
            if (byChief && Has("rear_won") && !readying) { want = "HABLAR CON ARIMNESTO"; act = Orders; }
        }

        void Progress(float dt)
        {
            Vector3 p = player.transform.position;
            if ((statT -= dt) <= 0f) { statT = 0.5f; Limits(); }
            if (!Has("evac")) { if (!Has("river") && G3.PixelY(p.z) > 214f) { Learn("river"); if (!Busy) StartCoroutine(River()); } }
            if (!Leads) { GuestStep(dt); return; }
            // the night comes down on Plataea, ready or not
            if (!Has("evac") && !Busy && !Fighting && Has("plataea_met") && (Chapter3.Day > 0 || Chapter3.Hour >= Nightfall)) { StartCoroutine(Wide(Leave(true))); return; }
            if (!Has("rear_won") || InScene) return;
            if (Fighting) { NestStep(dt); return; }
            if (!AtCamp) { March(dt); WayStep(dt); if (Fighting) { Column.Halt = true; return; } } else Held = false;
            Column.Halt = AtCamp || Held || Cavalry != null && Cavalry.Chasing;
            if (scene) return;
            if (!Has("ambush") && Column.S >= Column.AmbushS) StartCoroutine(Wide(Ambush()));
            else if (!Has("camped") && Column.S >= Column.CampS - 0.5f && !Column.Sitting) StartCoroutine(Camp());
            else if (Has("camped") && !Has("meadow") && Column.S >= Column.MeadowS - 6f) StartCoroutine(Wide(Meadow()));
            else if (Has("meadow") && !Has("stand_won") && !readying && Column.S >= Column.HeadsS + 60f && !talking)
            {
                meadowT += dt; // (Artembares does not wait for ever)
                if (meadowT > 150f && NearestOf(HeadsAt) < 60f) StartCoroutine(Wide(Stand()));
            }
            else if (Has("stand_won") && !Has("noon") && Column.S >= Column.NoonS - 0.5f && !Column.Sitting) StartCoroutine(Camp());
            else if (Has("noon") && Column.S >= Column.Len - 9f && NearestOf(Column.At(Column.Len - 7f)) < 45f) StartCoroutine(Wide(End()));
        }

        // ------------------------------------------------------------------ Pantites and his
        public static bool Stands(Fighter f)
        {
            if (f == null || !f.IsAlive) return false;
            if (!f.KnockedOut) { floored.Remove(f); return true; }
            if (!floored.TryGetValue(f, out float t)) { floored[f] = Time.time; return true; }
            return Time.time - t < 5f; // thrown from the saddle he gets up again; put to sleep he does not
        }
        static readonly Dictionary<Fighter, float> floored = new Dictionary<Fighter, float>();
        readonly List<Fighter> awake = new List<Fighter>();
        /// <summary>Those who fight them now.</summary>
        public List<Fighter> Hostile { get { awake.Clear(); foreach (var f in Foes) if (f != null && f.IsAlive) awake.Add(f); Cavalry?.Awake(awake); return awake; } }

        void GroupUpdate(float dt)
        {
            if (!Leads) return;
            var foes = Hostile; Vector3 lp = player.transform.position; bool fight = false;
            foreach (var f in foes) if (Flat(f.transform.position - lp) < 45f && !Chapter3Cavalry.Hidden(player)) { fight = true; break; }
            if (fight)
            {
                if ((aimT -= dt) > 0f) return; aimT = 0.5f;
                foreach (var list in new[] { Group, Archers }) foreach (var o in list)
                {
                    if (o == null || !o.IsAlive) continue; var ai = o.GetComponent<EnemyAI>(); if (o.InActivity) { o.StopActivity(); continue; }
                    o.Harmless = false; o.Spectator = false; o.SetCrouch(false); o.WalkMode = false;
                    if (o.Health.Current <= 1.01f) o.Health.Heal(o.Health.Max * 0.25f);
                    Fighter best = null; float bd = 1e9f; foreach (var e in foes) if (!e.KnockedOut) { float d = (e.transform.position - o.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = e; } }
                    ai.OnlyTarget = best; ai.enabled = best != null && !o.KnockedOut; if (best == null) o.Move(Vector3.zero);
                }
                return;
            }
            foreach (var list in new[] { Group, Archers }) foreach (var o in list)
                if (o != null && !o.Harmless) { var ai = o.GetComponent<EnemyAI>(); ai.OnlyTarget = null; ai.enabled = false; if (o.KnockedOut) o.WakeUp(0f); o.Harmless = true; o.Spectator = true; o.SetBlock(false); o.Move(Vector3.zero); o.Health.Heal(o.Health.Max); }
            if (Column != null && Column.Sitting) { for (int i = 0; i < Group.Count; i++) { var o = Group[i]; if (o == null) continue; o.Move(Vector3.zero); if (i == 0 && !Has("camped") && !o.InActivity) o.TryActivity(Fighter.ActSitGround); } return; }
            // in his steps, crouching when he does
            if (trail.Count == 0 || (trail[trail.Count - 1] - lp).sqrMagnitude > 0.36f) { trail.Add(lp - Vector3.up * player.RideLift); if (trail.Count > 140) trail.RemoveAt(0); }
            for (int i = 0; i < Group.Count; i++)
            {
                var f = Group[i]; if (f == null) continue; if (f.InActivity) { f.StopActivity(); continue; }
                float want = 2.4f + i * 1.4f, run = 0f; Vector3 goal = trail[0];
                for (int t = trail.Count - 1; t > 0; t--) { run += Vector3.Distance(trail[t], trail[t - 1]); if (run >= want) { goal = trail[t - 1]; break; } }
                Vector3 to = goal - f.transform.position; to.y = 0f; float far = (lp - f.transform.position).magnitude;
                if (far > 48f || f.transform.position.y < Chapter3Land.HeightAt(f.transform.position.x, f.transform.position.z) - 3f) { Chapter3Director.Put(f, goal + Vector3.up * 0.15f); continue; }
                f.SetCrouch(player.Crouching); f.WalkMode = !player.Crouching && to.magnitude < 2.5f;
                if (to.magnitude > 0.5f && far > 1.6f) { f.Move(to.normalized * Mathf.Clamp01(to.magnitude / 1.5f + 0.3f)); f.SetFacing(to); } else { f.Move(Vector3.zero); f.SetFacing(lp - f.transform.position); }
            }
        }

        /// <summary>The Spartan is up again after a fall.</summary>
        public void OnRespawn() { Falls++; if (Net == null) { if (nest != null && nest.Awake) nest.Fell = true; Cavalry?.Reset(); } trail.Clear(); GroupBeside(); refight = true; }
        bool refight;

        // ------------------------------------------------------------------ fights
        Fighter Foe(Vector3 at, Vector3 face, int k, bool riding = false, bool captain = false)
        {
            at.y = Chapter3Land.HeightAt(at.x, at.z); Fighter f;
            if (riding) f = Chapter3Cavalry.Rider(boot, at, face, k, captain, foeHorses);
            else
            {
                Chapter3Land.Instance.Prepare(at); f = captain ? boot.SpawnPersianCommander(at) : boot.SpawnPersian(at, 1 + k % 2, 600 + k); if (f == null) return null;
                Chapter3Director.Put(f, at + Vector3.up * 0.15f); f.SetFacing(face);
            }
            if (f == null) return null;
            if (captain) { f.DisplayName = CaptainName; f.Health.SetMax(f.Health.Max * 1.15f, true); Captain = f; }
            Foes.Add(f); return f;
        }
        void ClearFoes()
        {
            Unshare(Foes);
            foreach (var f in Foes) if (f != null) { boot.Enemies.Remove(f); Destroy(f.gameObject); }
            foreach (var h in foeHorses) if (h != null && (h.Rider == null || h.Rider != player)) Destroy(h.gameObject);
            Foes.Clear(); foeHorses.Clear(); Captain = null;
        }

        /// <summary>Fought until none of them stands; if he falls, begun again when he is up. <paramref name="lose"/>:
        /// how many seconds a foe standing costs the column one of its people (0: none).</summary>
        IEnumerator Fight(System.Action spawn, float lose, Vector3? here = null)
        {
            Fighting = Scripted = true; int lost0 = 0; if (here != null) Muster(here.Value);
            while (true)
            {
                refight = false; ClearFoes(); spawn(); Share(Foes); foreach (var f in Foes) Chapter3Cavalry.Send(f, true); hud?.ResetEnemies(Foes); float t = 0f; bool fell = false;
                while (true)
                {
                    int left = 0; foreach (var f in Foes) if (Stands(f)) left++;
                    if (left == 0) break;
                    if (AllDown) { fell = true; break; }
                    if (lose > 0f && (t += Time.deltaTime) >= lose && lost0 < 4 && People > 8) { t = 0f; lost0++; Lose(1, "¡HAN COGIDO A UNO DE LA COLUMNA!"); }
                    yield return null;
                }
                if (!fell) break;
                foreach (var f in Foes) if (f != null) Chapter3Cavalry.Send(f, false);
                refight = false; if (Net != null) { yield return new WaitForSeconds(3.5f); Act("up"); D.Respawn(); }
                while (!refight) yield return null;
                ClearFoes(); yield return new WaitForSeconds(2.5f);
            }
            Fighting = Scripted = false; hud?.ResetEnemies(new List<Fighter>()); Act("won"); if (D.Down) D.GetUp();
        }
        void Lose(int n, string why) { n = Mathf.Min(n, People); People -= n; Lost += n; Cheer(-6f * n, "lost " + n); Tell(why + "  (QUEDAN " + People + ")", 3f); Debug.Log($"[CH3] {n} lost: {People} left"); }

        // ------------------------------------------------------------------ the plain, Plataea
        IEnumerator River()
        {
            talking = true; yield return Say("PANTITES", "EL ASOPOS A LA ESPALDA. DESDE AQUI SE VEN LAS MURALLAS DE PLATEA. UN ULTIMO ESFUERZO."); Hush(); talking = false; Save();
        }

        IEnumerator Meet()
        {
            talking = true; Learn("river");
            yield return Say("ARIMNESTO", "¿ESPARTANOS? CREI QUE NO QUEDABA NINGUNO A ESTE LADO DE LA MONTAÑA. SOY ARIMNESTO: MANDE A LOS DE PLATEA EN MARATON.");
            yield return Say("PANTITES", "LEONIDAS HA MUERTO. VAMOS A MEGARA... Y ARTEMBARES VIENE DETRAS.");
            yield return Say("ARIMNESTO", "ENTONCES ES ESTA NOCHE. NOS HAN JURADO FUEGO POR NO RENDIRNOS. LA CIUDAD SE VA CON VOSOTROS, PERO NO TODOS QUIEREN CREERLO.");
            if (Unmasked) yield return Say("PANTITES", "EUDORO YA NO PUEDE CONTARLES NADA. ARTEMBARES SIGUE REGISTRANDO TEBAS CASA POR CASA: TENEMOS MEDIO DIA MAS QUE EL.");
            yield return Say("ARIMNESTO", "QUEDAN TRES FAMILIAS EN SUS CASAS, EL TRIGO SIN CARGAR, Y LACON EL VIEJO SENTADO ANTE EL TEMPLO DE HERA. AYUDAME ANTES DE QUE ANOCHEZCA.");
            Hush(); talking = false; Learn("plataea_met"); if (People < 8) Grow(8 - People); Save();
            Banner("PLATEA SE MARCHA", (Unmasked ? "HASTA MEDIANOCHE" : "HASTA LA NOCHE") + ": AVISA A LAS TRES FAMILIAS, CARGA EL TRIGO, CONVENCE A LACON", 5.5f);
        }

        IEnumerator Family(int k)
        {
            talking = true; string who = FamilyNames[k].ToUpperInvariant();
            if (k == 0) { yield return Say(who, "MI MARIDO NO VOLVIO DE LAS TERMOPILAS... ¿TU LO VISTE? NO, NO ME LO DIGAS. COJO A LOS NIÑOS Y VAMOS."); yield return Say(who, "HABLA CON LACON, EL VIEJO. SOLO VIVE PARA CONTARLES A MIS HIJOS COMO ERA PLATEA."); }
            else if (k == 1) { yield return Say(who, "¿DEJAR EL HORNO ENCENDIDO? VEINTE AÑOS LLEVA SIN APAGARSE."); yield return Say(who, "...QUE LO APAGUEN ELLOS. LLEVO A MI MADRE A CUESTAS SI HACE FALTA."); }
            else { yield return Say(who, "ANOCHE SOÑE CON FUEGO. TENIA LA BOLSA HECHA DESDE ENTONCES."); yield return Say(who, "LACON CUIDO CABRAS EN EL CITERON CUANDO ERA MOZO. SI ALGUIEN CONOCE EL SENDERO DE ARRIBA, ES EL."); }
            Hush(); talking = false; Learn("fam" + k); Grow(7); Column.Gather(FamiliesTold, Has("elder"), true); if (Families[k] != null) Destroy(Families[k].gameObject, 6f);
            Done("AVISADA  (" + FamiliesTold + "/3 FAMILIAS)", "YA VAN HACIA LA PLAZA.  LA COLUMNA: " + People);
        }
        void Done(string a, string b) { Banner(a, b, 3.5f); Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f); Save(); }

        void TakeSack()
        {
            carrying = true; onBack = SackMade(player.transform); hud?.ShowMessage("LLEVALO AL CARRO DE LA PLAZA", 3f);
        }
        static Transform SackMade(Transform on)
        {
            var go = PS2Spawn.Box(on, "Sack", new Vector3(0.46f, 0.34f, 0.28f), Vector3.zero, PS2Materials.Get("ch3_sack", PS2Textures.Sand, new Color(0.72f, 0.6f, 0.42f)));
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c); go.transform.localPosition = new Vector3(0f, 1.42f, -0.3f); go.transform.localRotation = Quaternion.Euler(0f, 0f, 8f); return go.transform;
        }
        void PutSack()
        {
            carrying = false; if (onBack != null) Destroy(onBack.gameObject); loaded++; Worth3(0, 0, 0f, 0, 1);
            if (loaded >= 3) { Learn("wheat"); if (sackPile != null) Destroy(sackPile.gameObject); Done("EL TRIGO ESTA CARGADO", "CASI PARA DOS COMIDAS. LO QUE FALTE HABRA QUE BUSCARLO EN EL MONTE"); }
            else { hud?.ShowMessage("SACOS EN EL CARRO: " + loaded + "/3  (" + RationsPerSack + " RACIONES CADA UNO)", 2.5f); }
        }

        IEnumerator ElderTalk()
        {
            talking = true;
            yield return Say("LACON EL VIEJO", "NACI EN ESTA CIUDAD, MUCHACHO, Y NO PIENSO MORIR EN UN CAMINO. QUE VENGAN. HERA Y YO LOS ESPERAMOS.");
            Hush();
            var m = ChoiceMenu.Ensure();
            m.Open("LACON EL VIEJO", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "LOS NIÑOS TE NECESITAN", Blurb = "¿Quien les va a contar como era Platea?", OnChoose = () => StartCoroutine(ElderSays(true)) },
                new ChoiceMenu.Option { Label = "HERA NO PARA LAS LANZAS PERSAS", Blurb = "Las Termopilas estaban llenas de dioses.", OnChoose = () => StartCoroutine(ElderSays(false)) },
                new ChoiceMenu.Option { Label = "ESTORBAS. LEVANTATE", Blurb = "No hay tiempo para viejos.", OnChoose = () => StartCoroutine(ElderSays(false)) },
            }, null, "NO PIENSO MORIR EN UN CAMINO.");
            talking = false;
        }
        IEnumerator ElderSays(bool well)
        {
            talking = true;
            if (well) { yield return Say("LACON EL VIEJO", "...ESO ES JUGAR SUCIO, ESPARTANO. AYUDAME A LEVANTARME. Y ESCUCHA: YO CUIDE CABRAS AHI ARRIBA. CONOZCO EL SENDERO DE LOS PASTORES."); Learn("elder"); Grow(1); Column.Gather(FamiliesTold, true, true); if (Elder != null) Destroy(Elder.gameObject, 4f); }
            else { yield return Say("LACON EL VIEJO", "ANDA CON LOS VIVOS, SOLDADO. YO ME QUEDO CON MIS MUERTOS."); Learn("elder_stays"); }
            Hush(); talking = false;
            if (well) Done("LACON VIENE CON VOSOTROS", "Y CONOCE EL SENDERO DE LOS PASTORES"); else Done("LACON SE QUEDA", "HAY COSAS QUE NO SE PUEDEN MANDAR");
        }

        IEnumerator Leave(bool night)
        {
            talking = true;
            if (night) yield return Say("ARIMNESTO", "¡SE ACABO EL DIA! ¡ANTORCHAS EN LA LLANURA! NOS VAMOS CON LOS QUE ESTEN. ¿POR DONDE, ESPARTANO?");
            else if (FamiliesTold == 0) { yield return Say("ARIMNESTO", "NO PODEMOS IRNOS SIN AVISAR A NADIE. ESTAN EN SUS CASAS: BUSCA LAS PUERTAS ABIERTAS."); Hush(); talking = false; yield break; }
            else yield return Say("ARIMNESTO", FamiliesTold == 3 && Has("wheat") && (Has("elder") || Has("elder_stays")) ? "ESTAMOS TODOS. LA COLUMNA TARDARA HASTA LA NOCHE EN ESTAR EN PIE. ¿POR DONDE SUBIMOS?" : "TODAVIA FALTA GENTE O TRIGO. SI NOS VAMOS AHORA, SE QUEDAN. ¿POR DONDE SUBIMOS?");
            Hush();
            bool guide = Has("elder") || Has("ch2_res_prisoner"); bool chosen = false;
            void Go(string w) { chosen = true; if (w != "pass") Learn("way_" + w); StartCoroutine(Wide(Evacuate(w))); }
            var l = new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "EL PASO", Blurb = "El camino de carros. El mas corto y el mas vigilado: la caballeria lo conoce.", OnChoose = () => Go("pass") },
                new ChoiceMenu.Option { Label = "EL BOSQUE", Blurb = "Entre los abetos nadie os ve, salvo los que viven de robar a los que pasan.", OnChoose = () => Go("woods") },
                new ChoiceMenu.Option { Label = "EL SENDERO DE LOS PASTORES", Blurb = guide ? (Has("elder") ? "Lacon" : "Fanocles") + " os guia. Por arriba, sin carros. Hay lobos." : "Hace falta alguien que lo conozca.", Enabled = guide, OnChoose = () => Go("shepherds") },
            };
            if (!night) l.Add(new ChoiceMenu.Option { Label = "TODAVIA NO", Blurb = "Queda dia.", OnChoose = () => { chosen = true; talking = false; } });
            ChoiceMenu.Ensure().Open("¿POR DONDE SUBIMOS EL CITERON?", l, null, "LA COLUMNA: " + People + " PERSONAS");
            while (!chosen) { if (ChoiceMenu.Instance == null || !ChoiceMenu.Instance.IsOpen) { yield return null; if (!chosen) { talking = false; yield break; } } yield return null; }
        }

        void Burn()
        {
            int n = 0; foreach (var h in Chapter1Places.PortHomes)
            {
                if (h == null || h.Floor != 0) continue; Vector3 d = h.transform.position - square; d.y = 0f; if (d.magnitude > 118f || n >= 10) continue;
                Ch1Blaze.Make(props, h.transform.position + Vector3.up * 3.6f, 3.4f, n % 2 == 0); n++;
            }
            Ch1Blaze.Make(props, square + new Vector3(-64f, 8f, 4f), 5f, true);
        }

        IEnumerator Evacuate(string way)
        {
            talking = true; yield return Await(); Act("dark");
            InScene = true; var pc = Freeze();
            if (carrying) { carrying = false; if (onBack != null) Destroy(onBack.gameObject); }
            yield return Fade(1f, 1f);
            Cavalry.Leave(); Learn("evac"); if (Chapter3.Day == 0 && Chapter3.Hour < 20.4f) Chapter3.Hour = 20.4f;
            for (int i = 0; i < 3; i++) if (Families[i] != null) Destroy(Families[i].gameObject); if (Elder != null) Destroy(Elder.gameObject); LifeEnd();
            Column.SetWay(way); Column.S = 66f; Limits(); Column.Limit = 66f; Column.Halt = true; Column.Gather(FamiliesTold, Has("elder"), way != "shepherds"); Joined(); Column.Place(); Provision();
            Burn();
            if (player.Mounted != null) player.Dismount();
            Act("evac", way); SendState3(); Vector3 at = Column.At(18f, out var dir); Chapter3Director.Put(player, at + Vector3.up * 0.2f); player.SetFacing(-dir); player.transform.rotation = Quaternion.LookRotation(-dir); D.Rest(at); GroupBeside(); player.Health.Heal(player.Health.Max);
            Camera.main?.GetComponent<ArenaCamera>()?.SnapToTarget();
            Banner("PLATEA ARDE", "TU AGUANTAS LA PLAZA MIENTRAS LA COLUMNA SALE POR LA PUERTA", 5f, Red); Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.5f);
            Act("light", "1"); yield return Fade(0f, 1.2f);
            // Artembares himself, on his white horse at the other end of the square
            var hs = new List<HorseRide>(); Vector3 ca = Column.At(0f) - dir * 24f; ca.y = Chapter3Land.HeightAt(ca.x, ca.z); var cap = Chapter3Cavalry.Rider(boot, ca, dir, 0, true, hs);
            if (cap != null) { cap.DisplayName = CaptainName; cap.Harmless = true; cap.Spectator = true; cap.Health.Unkillable = true; Share(cap); StartCoroutine(RideOff(cap, hs, -dir)); }
            yield return Say("ARTEMBARES", "¡QUEMADLO TODO! ¡Y TRAEDME VIVO AL QUE LLEVA LA CARTA DE LEONIDAS!");
            if (Has("ch2_q_traitor") && !Unmasked) yield return Say("ARTEMBARES", "¡EUDORO TE MANDA RECUERDOS, ESPARTANO! ¡LE PAGUE BIEN POR TU NOMBRE!");
            Hush(); talking = false; InScene = false; if (pc != null) pc.enabled = true;
            yield return Rearguard();
        }
        IEnumerator RideOff(Fighter f, List<HorseRide> hs, Vector3 to)
        {
            while (talking) { if (f != null) f.Move(Vector3.zero); yield return null; }
            for (float t = 0f; t < 6f && f != null; t += Time.deltaTime) { f.Move(to); yield return null; }
            if (f != null) { boot.Enemies.Remove(f); Bury(f, 0f); } foreach (var h in hs) if (h != null && h.Rider != player) Destroy(h.gameObject);
        }
        IEnumerator Rearguard()
        {
            Vector3 b = Column.At(0f, out var dir), side = Vector3.Cross(Vector3.up, dir);
            yield return Fight(() => { for (int k = 0; k < 5 + Companions; k++) Foe(b - dir * (13f + k % 2 * 2f) + side * (k - 2) * 2.2f, dir, k); }, 0f, Column.At(18f));
            Learn("rear_won"); talking = true; yield return new WaitForSeconds(1f);
            yield return Say("PANTITES", "¡BASTA! VENDRAN MAS. CON LA COLUMNA, HERMANO: SI NOS QUEDAMOS ATRAS SE PIERDEN EN LA OSCURIDAD.");
            Hush(); talking = false; Column.Halt = false; Limits(); Save();
            Banner("LA COLUMNA DE PLATEA", People + " PERSONAS Y " + Food + " RACIONES SUBEN POR " + WayName(Way) + ".  ARIMNESTO ESPERA TUS ORDENES", 6f);
        }

        // ------------------------------------------------------------------ the climb
        IEnumerator Ambush()
        {
            ambushed = true; Learn("ambush"); Column.Halt = true; Column.Limit = Column.S; string w = Way; RestAt(player.transform.position);
            bool warned = Has("warned"); float S = Column.S; int lost = Lost; Vector3 mid = Column.At(S - 6f, 2.4f); if (Net != null) RestAt(mid); Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.35f);
            Banner(w == "woods" ? "¡BANDIDOS!" : w == "shepherds" ? "¡LOBOS!" : "¡JINETES EN LA CURVA!", warned ? "OS ESPERABAN... PERO TU A ELLOS TAMBIEN" : "CUANTO MAS TARDES, MAS GENTE PIERDE LA COLUMNA", 4f, Red);
            yield return Fight(() =>
            {
                int n = (w == "pass" ? 4 : 5) - (warned ? 1 : 0) + Companions;
                for (int k = 0; k < n; k++)
                {
                    float s = S - 4f - k * 5f; Vector3 p = Column.At(s, (k % 2 == 0 ? 1f : -1f) * (w == "pass" ? 9f : 13f)), c = Column.At(s); Vector3 face = c - p; face.y = 0f;
                    if (w == "pass") { p = Column.At(S - 40f - k * 4f, k % 2 == 0 ? 1.4f : -1.4f); face = c - p; face.y = 0f; Foe(p, face.normalized, k, k < 3); continue; }
                    Chapter3Land.Instance.Prepare(p); var f = w == "woods" ? boot.SpawnBandit(p, k, 2) : WolfBody.Spawn(boot, p, 60 + k, 2); if (f == null) continue;
                    Chapter3Director.Put(f, p + Vector3.up * 0.15f); f.SetFacing(face); Foes.Add(f);
                }
            }, warned ? 32f : 16f, mid);
            Hurt = Mathf.Clamp((warned ? 0 : 1) + Lost - lost, 0, 3); Cheer(6f, "the ambush beaten");
            Column.Halt = false; Limits(); talking = true; yield return new WaitForSeconds(1f);
            yield return Say("ARIMNESTO", Lost == 0 ? "TODOS EN PIE. LOS DIOSES TE PAGUEN ESTO, ESPARTANO." : "HEMOS PERDIDO GENTE... NO HAY TIEMPO DE ENTERRARLOS. SEGUID ANDANDO.");
            if (Has("ch2_at_thief")) yield return Say("PANTITES", "GLAUCO, EL ZORRO, SIEMPRE SE ENTERABA DE ESTAS COSAS. LASTIMA QUE ALGUIEN LO VENDIERA.");
            if (Hurt > 0) yield return Say("ARIMNESTO", (Hurt == 1 ? "HAY UN HERIDO" : "HAY " + Hurt + " HERIDOS") + ". EN EL CARRO AGUANTAN HASTA EL CAMPAMENTO; DESPUES, SI NADIE LOS VENDA, NO.".Replace("EN EL CARRO", Way == "shepherds" ? "A HOMBROS" : "EN EL CARRO"));
            Hush(); talking = ambushed = false; Save(); Tell("SIGUE CON LA COLUMNA HASTA EL CAMPAMENTO", 3.5f);
        }

        public bool AtCamp => Has("evac") && Column != null && Column.Sitting;
        Vector3 CampFire { get { if (Has("camped")) return NoonFire; var p = G3.Of(Way == "woods" ? "charcoal" : Way == "shepherds" ? "folds" : "halt"); Vector2 off = Way == "woods" ? new Vector2(3f, -4f) : Way == "shepherds" ? new Vector2(8f, -5f) : new Vector2(0f, 8f); Vector3 v = Chapter3Land.At(p.X, p.Y) + new Vector3(off.x, 0f, off.y); v.y = Chapter3Land.HeightAt(v.x, v.z); return v; } }
        public Vector3 CampAt => CampFire;
        IEnumerator CampTalk()
        {
            talking = true;
            yield return Say("PANTITES", "NO DUERMO. CIERRO LOS OJOS Y VEO A LOS TRESCIENTOS. YO DEBIA ESTAR ALLI. LEONIDAS ME MANDO CON UN MENSAJE A TESALIA... Y LLEGUE TARDE.");
            yield return Say("PANTITES", "EN ESPARTA NO PREGUNTARAN POR QUE. UN HOMBRE QUE VUELVE DE LAS TERMOPILAS ES UN COBARDE, Y YA ESTA.");
            bool alfeo = Has("ch2_alfeo_dead"), again = false;
            if (alfeo) yield return Say("PANTITES", "Y ALFEO SE QUEDO EN LA PUERTA ELECTRA PARA QUE YO SALIERA. OTRO MAS. YA NO SE CUANTOS LLEVO.");
            if (Sold) yield return Say("PANTITES", Has("damon_told") ? "TE HE OIDO CON DAMON. YO CARGO CON LOS QUE NO SALVE, Y TU CON LOS QUE VENDISTE. VAYA DOS." : "LO DE HIPIAS Y LOS DE LA CADMEA... FUISTE TU, ¿VERDAD? NO HACE FALTA QUE CONTESTES.");
            while (true)
            {
                Hush(); bool done = false, people = false; var l = new List<ChoiceMenu.Option>();
                if (!again) l.Add(new ChoiceMenu.Option { Label = "MIRA A ESTA GENTE. ESTAN VIVOS POR TI", Blurb = "Eso tambien lo contaran.", OnChoose = () => { done = people = true; } });
                l.Add(new ChoiceMenu.Option { Label = "YO TAMBIEN VUELVO. LO DIREMOS JUNTOS", Blurb = "Dos no son un cobarde.", OnChoose = () => { done = true; Learn("pan_hope"); } });
                l.Add(new ChoiceMenu.Option { Label = "ENTONCES MUERE BIEN, CUANDO TOQUE", Blurb = "Es lo que haria un espartano.", OnChoose = () => { done = true; Learn("pan_dark"); } });
                ChoiceMenu.Ensure().Open("PANTITES", l, () => done = true, "¿QUE LES DIRAS TU, ARISTODEMO?");
                while (!done) yield return null;
                if (people && alfeo) { again = true; yield return Say("PANTITES", "ALFEO TAMBIEN ESTARIA VIVO, SI NO FUERA POR MI. NO ME PIDAS QUE HAGA CUENTAS."); continue; }
                if (people) Learn("pan_hope"); break;
            }
            yield return Say("PANTITES", Has("pan_hope") ? "...PUEDE. SI QUIERES HAGO YO LA GUARDIA. HOY ME PESA MENOS." : Has("pan_dark") ? "SI. CUANDO TOQUE. DUERME, HERMANO." : "DEJALO. DUERME, HERMANO.");
            Hush(); Learn("camp_talk"); talking = false;
        }
        // ------------------------------------------------------------------ the pass
        IEnumerator Meadow()
        {
            bool early = Early; Learn("meadow"); talking = true; meadowT = 0f; RestAt(player.transform.position);
            yield return Say("ARIMNESTO", "¡POLVO EN LAS CURVAS DE ABAJO! ES ARTEMBARES, CON TODO LO QUE LE QUEDA. NOS ALCANZA ANTES DE MEGARA.");
            yield return Say("PANTITES", "NO SI SE QUEDA AQUI. MIRA ESAS ROCAS: LAS CABEZAS DE ROBLE. UN CAMINO, DOS PAREDES. YA HEMOS VISTO UN SITIO ASI, HERMANO.");
            if (early) { Learn("ahead"); yield return Say("ARIMNESTO", "Y LES HEMOS SACADO VENTAJA: SUS CABALLOS LLEGARAN REVENTADOS, Y ALGUNO NI LLEGARA."); }
            Hush(); talking = false; Save();
            Banner("PREPARA EL PASO", "TRONCOS, PIEDRAS Y ARQUEROS EN LAS CABEZAS DE ROBLE, MIENTRAS LA COLUMNA CRUZA", 5.5f);
        }

        IEnumerator Prepare(string what)
        {
            busy = true; var pc = Freeze(); float t = 0f; player.SetCrouch(true);
            hud?.ShowMessage(what == "prep_logs" ? "ARRASTRAIS LOS TRONCOS..." : what == "prep_stones" ? "AMONTONAIS LAS PIEDRAS..." : "LOS ARQUEROS OCUPAN SU SITIO...", 3f);
            while (t < 3.2f) { t += Time.deltaTime; yield return null; }
            player.SetCrouch(false); if (pc != null) pc.enabled = true; busy = false; Learn(what);
            if (what == "prep_logs") Logs(); else if (what == "prep_stones") Stones(); else Posts();
            Done("PREPARADO  (" + Prepared + "/3)", what == "prep_logs" ? "NINGUN CABALLO SALTARA ESO" : what == "prep_stones" ? "UN EMPUJON Y BAJAN: VUELVE AQUI EN PLENA PELEA" : "DOS ARCOS SOBRE EL CAMINO");
        }
        void Logs()
        {
            var m = PS2Materials.Get("wood", PS2Textures.Wood, Color.white); Vector3 c = LogsAt; // (a gap in the middle for a man on foot)
            for (int k = 0; k < 6; k++) { float s = k % 2 == 0 ? 1f : -1f; Vector3 p = c + new Vector3(s * (4.2f - k * 0.1f), 0f, k / 2 * 0.6f - 0.6f); p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.35f + k / 2 % 2 * 0.45f; var b = PS2Spawn.Box(props, "Log", new Vector3(4.8f, 0.5f, 0.5f), p, m); b.transform.rotation = Quaternion.Euler(0f, s * (6f + k * 4f), s * 5f); }
        }
        readonly List<Transform> heap = new List<Transform>();
        void Stones()
        {
            var m = PS2Materials.Get("stone", PS2Textures.Stone, Color.white); Vector3 c = StonesAt + Vector3.right * 1.7f;
            for (int k = 0; k < 9; k++) { Vector3 p = c + new Vector3(k % 3 * 0.3f, 0f, (k % 3 - 1) * 0.95f); p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.45f + k / 3 * 0.7f; float r = 0.65f + k % 4 * 0.1f; var b = PS2Spawn.Box(props, "RollStone", new Vector3(r, r * 0.9f, r), p, m); foreach (var q in b.GetComponentsInChildren<Collider>()) Destroy(q); b.transform.rotation = Quaternion.Euler(k * 37f, k * 71f, k * 19f); heap.Add(b.transform); }
        }
        void Posts()
        {
            if (!Leads) return; // (his: the others see them)
            for (int k = 0; k < 2; k++)
            {
                Vector3 p = PostsAt + new Vector3(k == 0 ? -3f : 3f, 0f, -3f); p.y = Chapter3Land.HeightAt(p.x, p.z) + 0.2f; Chapter3Land.Instance.Prepare(p);
                var f = Chapter3Column.Person(k == 0 ? "Dromo, arquero plateo" : "Aminias, arquero plateo", 4960 + k * 17, p, false, player.TeamId); f.Equip(WeaponFactory.Create(WeaponLibrary.GreekBow)); Portraits.Tag(f, "Hoplita");
                Chapter3Director.Put(f, p); f.SetFacing(Vector3.forward); var ai = f.GetComponent<EnemyAI>() ?? f.gameObject.AddComponent<EnemyAI>(); ai.NoKicks = true; ai.enabled = false; Archers.Add(f); Share(f);
            }
        }
        /// <summary>The heap comes down on the road before the pass: whoever is there is crushed or thrown.</summary>
        IEnumerator Roll(bool mine)
        {
            if (stonesGone) yield break; stonesGone = true; Gladiator.Audio.AudioManager.At3D("horse_neigh", StonesAt, 0.01f);
            Vector3 mouth = Column.At(Column.HeadsS - 38f); var from = heap.ConvertAll(h => h.position); var to = new List<Vector3>();
            for (int k = 0; k < heap.Count; k++) { Vector3 p = Column.At(Column.HeadsS - 24f - k * 3.4f, (k % 3 - 1) * 1.8f); p.y += 0.35f; to.Add(p); }
            bool hit = false; for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                float u = t / 1.6f; for (int k = 0; k < heap.Count; k++) { Vector3 p = Vector3.Lerp(from[k], to[k], u); p.y = Mathf.Max(p.y, Chapter3Land.HeightAt(p.x, p.z) + 0.35f); heap[k].position = p; heap[k].Rotate(520f * Time.deltaTime, 90f * Time.deltaTime, 0f, Space.World); }
                if (!hit && u > 0.55f) { hit = true; if (Leads) Crush(mouth); }
                yield return null;
            }
        }
        void Crush(Vector3 mouth)
        {
            foreach (var f in new List<Fighter>(Foes))
            {
                if (f == null || !f.IsAlive || Flat(f.transform.position - mouth) > 24f || f.transform.position.z < StonesAt.z - 4f) continue; Rolled++;
                Vector3 d = f.transform.position - StonesAt; d.y = 0f; if (f.Mounted != null) f.Dismount(true); f.Health.TakeDamage(f == Captain ? f.Health.Max * 0.35f : f.Health.Max * 0.8f); if (f.IsAlive) f.KnockDown(d.normalized, 2.2f);
            }
            Tell(Rolled > 0 ? "¡LAS PIEDRAS SE LLEVAN A " + Rolled + "!" : "LAS PIEDRAS BAJAN... Y NO HABIA NADIE", 3f); Debug.Log($"[CH3] the stones come down: {Rolled} under them");
        }

        IEnumerator Stand()
        {
            if (readying || Has("stand_won")) yield break; readying = true; talking = true;
            Vector3 back = Column.At(Column.HeadsS + 6f, out var south); RestAt(back);
            yield return Say("PANTITES", "ESCUDOS JUNTOS, COMO EN LAS TERMOPILAS. ESTA VEZ NO HAY SENDERO POR DETRAS.");
            Hush(); talking = false;
            Volunteer(); if (Volunteers > 0) Tell((Volunteers > 2 ? "CUATRO" : "DOS") + " PLATEOS COGEN SUS LANZAS Y SE PONEN A TU LADO", 3.5f);
            // three times they come up the road; Artembares with the last
            while (Wave < 3)
            {
                Wave++; int n = Wave; bool logs = Has("prep_logs"); Column.Halt = true;
                Banner(n == 3 ? "ARTEMBARES" : "¡YA SUBEN!  (" + n + "/3)", n == 3 ? "EL CAPITAN DE LA CABALLERIA VIENE A TERMINARLO EL MISMO" : n == 2 ? logs ? "LOS JINETES DESMONTAN ANTE LOS TRONCOS" : "LA CABALLERIA CARGA POR EL CAMINO" : "LA INFANTERIA, DELANTE", 3.5f, Red);
                Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.45f);
                yield return Fight(() =>
                {
                    int men = (n == 1 ? 5 : 4) - (Has("ahead") ? 1 : 0) + (Has("signal") && n < 3 ? 1 : 0) - (Has("horses_loose") && n == 2 ? 1 : 0) + Companions;
                    for (int k = 0; k < men; k++) { Vector3 p = Column.At(Column.HeadsS - 52f - k / 2 * 5f, k % 2 == 0 ? 1.5f : -1.5f); Vector3 face = Column.At(Column.HeadsS) - p; face.y = 0f; bool cap = n == 3 && k == 0; Foe(p, face.normalized, k + n * 7, !logs && (n == 2 && !(Has("horses_loose") && k > 1) || cap), cap); }
                }, 0f, back);
                player.Health.Heal(player.Health.Max * 0.25f); Act("heal", "0.25"); yield return new WaitForSeconds(2.5f);
            }
            Learn("stand_won"); Hurt = 3 - Prepared; Cheer(20f, "the pass held"); readying = false; Column.Halt = false; int coins = 40; Pay(coins, 300, "las Cabezas de Roble"); talking = true;
            yield return Say("PANTITES", Has("pan_hope") ? "SE ACABO. ...ESTOY EN PIE, HERMANO. Y POR PRIMERA VEZ ME ALEGRO." : "SE ACABO. HOY TAMPOCO TOCABA.");
            yield return Say("ARIMNESTO", "HE VISTO MARATON, ESPARTANO. ESTO NO ERA MENOS. BAJEMOS: DESDE AQUI YA SE VE EL MAR.");
            Hush(); talking = false; Limits(); foreach (var a in Archers) Bury(a, 20f); Archers.Clear(); Save();
            Banner("EL PASO ES VUESTRO", "UN ALTO AL PIE DE ELEUTERAS, Y DESPUES MEGARA  (+" + coins + " DRACMAS)", 5f);
        }

        public bool Finished { get; private set; }
        IEnumerator End()
        {
            if (InScene || Finished) yield break; InScene = true; yield return Await(); var pc = Freeze(); talking = true; int all = People + Lost;
            Vector3 gp = Column.At(Column.Len - 1f, 3f); var guard = Chapter3Column.Person("Guardia de Megara", 4999, gp, false, player.TeamId); guard.Equip(WeaponFactory.Create(WeaponLibrary.Dory)); Portraits.Tag(guard, "Hoplita"); Chapter3Director.Put(guard, gp + Vector3.up * 0.15f); guard.SetFacing(player.transform.position - gp); Share(guard); for (float w = 0f; w < 0.5f; w += Time.deltaTime) yield return null; // (standing at ease before his picture is taken)
            yield return Say("GUARDIA DE MEGARA", "¡ALTO! ¿QUIEN...? ¡POR APOLO, SON PLATEOS! ¡ABRID! ¡ABRID LAS PUERTAS!");
            yield return Say("ARIMNESTO", Lost == 0 ? "SALIMOS " + all + " Y LLEGAMOS " + People + ". NO SE CUANTOS REYES PUEDEN DECIR ESO." : "SALIMOS " + all + " Y LLEGAMOS " + People + ". A LOS OTROS LOS LLEVAMOS NOSOTROS. GRACIAS, ARISTODEMO.");
            yield return Say("ARIMNESTO", heart >= 70f ? "Y ESCUCHALOS: ENTRAN CANTANDO. CREERAN QUE HEMOS GANADO LA GUERRA." : heart >= 45f ? "ESTAN CANSADOS, PERO ESTAN EN PIE. MAÑANA PREGUNTARAN DONDE SE TRABAJA." : "NO HABLAN. DEJALOS DORMIR DOS DIAS. DESPUES YA VEREMOS QUE QUEDA DE PLATEA.");
            yield return Say("PANTITES", "MEGARA. Y DETRAS EL ISTMO, Y DETRAS... CASA. VEREMOS QUE NOS ESPERA.");
            Hush(); Act("dark"); yield return Fade(1f, 1.2f); Finished = true; Act("end", People.ToString(), all.ToString()); ChapterSave.Open(4); Pay(0, People * 10, "la columna de Platea en Megara");
            Debug.Log($"[CH3] the end: {People} of {all} at Megara, by the {Way}, heart {heart:0}, {Food} rations left; {Facts}");
            ScreenCard.Still("ch_end", "FIN DEL CAPITULO III", People + " DE LOS " + all + " DE PLATEA HAN CRUZADO EL CITERON. EL CAMINO SIGUE... PRONTO", "");
            if (HoldEnd) yield break;
            yield return new WaitForSecondsRealtime(5f); Chapter3.Active = false; if (Net != null) Net.BackToLobby(); else TitleScreen.BackToTitle();
        }
        /// <summary>Tests: stay at the end's card.</summary>
        public static bool HoldEnd;

        // ------------------------------------------------------------------ where to, the inventory's tasks
        public bool Target(out Vector3 at, out string name)
        {
            at = Vector3.zero; name = null; Vector3 p = player.transform.position;
            if (!Has("evac"))
            {
                if (LifeTarget(out at, out name)) return true;
                if (!Has("plataea_met")) { at = Column.Chief != null ? Column.Chief.transform.position : square; name = "PLATEA"; return true; }
                if (carrying && Column.Wagon != null) { at = Column.Wagon.position; name = "EL CARRO"; return true; }
                float bd = 1e9f; for (int i = 0; i < 3; i++) if (Families[i] != null && !Has("fam" + i)) { float d = Flat(Families[i].transform.position - p); if (d < bd) { bd = d; at = Families[i].transform.position; name = FamilyNames[i].ToUpperInvariant(); } }
                if (Elder != null && !Has("elder") && !Has("elder_stays") && Flat(Elder.transform.position - p) < bd) { bd = Flat(Elder.transform.position - p); at = Elder.transform.position; name = "LACON EL VIEJO"; }
                if (!Has("wheat") && Flat(sacks - p) < bd) { at = sacks; name = "EL TRIGO"; }
                if (name == null) { at = Column.Chief.transform.position; name = "ARIMNESTO"; }
                return true;
            }
            if (NearFight) { at = HeadsAt; name = null; return false; }
            if (AtCamp) { var n = Next; at = n != null ? n.At : CampFire; name = n != null ? SpotName(n.Id) ?? (Has("camped") ? "ARIMNESTO" : "PANTITES") : "EL FUEGO"; return true; }
            if (Straggler != null) { at = Straggler.transform.position; name = Straggler.DisplayName.ToUpperInvariant(); return true; }
            if (WayTarget(out at, out name)) return true;
            if (!Has("meadow")) { at = Column.At(Column.Limit); name = Has("camped") ? "LAS CABEZAS DE ROBLE" : "EL CAMPAMENTO"; return true; }
            if (!Has("stand_won")) { at = !Has("prep_logs") ? LogsAt : !Has("prep_stones") ? StonesAt : !Has("prep_posts") ? PostsAt : HeadsAt; name = "EL PASO"; return true; }
            if (!Has("noon")) { at = Column.At(Column.NoonS); name = "EL ALTO DE ELEUTERAS"; return true; }
            at = Column.At(Column.Len - 6f); name = "MEGARA"; return true;
        }
        public string Status => Has("plataea_met") ? "   COLUMNA: " + People + (Has("evac") ? "   RACIONES: " + Food + "   ANIMO: " + HeartName : "") : "";

        List<KeyValuePair<string, string>> Quests()
        {
            var l = new List<KeyValuePair<string, string>>(); void Q(string a, string b) => l.Add(new KeyValuePair<string, string>(a, b));
            if (Has("rear_won") && !AtCamp) WayQuests(Q);
            if (!Has("plataea_met")) Q("Llegar a Platea", "La caballeria de Artembares recorre la llanura. Agachado en el trigo no te ven. El puente del Asopos esta vigilado; al este y al oeste hay vados.");
            else if (!Has("evac"))
            {
                Q("Las familias  (" + FamiliesTold + "/3)", "Tres familias siguen en sus casas de Platea. Cada una que avises son siete personas mas en la columna.");
                if (!Has("wheat")) Q("El trigo  (" + loaded + "/3)", "Los sacos estan junto al portico. Llevalos al carro de la plaza.");
                if (!Has("elder") && !Has("elder_stays")) Q("Lacon el viejo", "Sentado ante el templo de Hera. No quiere irse. Los vecinos quiza sepan que le importa.");
                Q("Partir", "Habla con Arimnesto cuando esteis listos. Al anochecer hay que irse con lo que haya.");
            }
            else if (AtCamp)
            {
                WayQuests(Q); if (!fed) Q("Dar de comer", "Hay " + Food + " raciones para " + People + " personas. Por los alrededores se puede recoger algo mas.");
                if (Lying > 0) Q("Los heridos  (" + Lying + ")", "Quien no este vendado al levantar el campo no seguira.");
                Q(Has("camped") ? "Levantar el campo" : "Dormir", Has("camped") ? "Cuando esten listos, a Megara." : Has("camp_talk") ? "Alguien tiene que hacer la guardia." : "Pantites esta junto al fuego y quiere hablar.");
            }
            else if (!Has("camped")) Q("La columna de Platea", People + " personas. Suben por " + WayName(Way).ToLowerInvariant() + ". Si te alejas, se paran. Raciones: " + Food + ". Animo: " + HeartName.ToLowerInvariant() + ". Con el animo bajo, alguno se sentara en el camino. Habla con Arimnesto para dar ordenes.");
            else if (!Has("stand_won")) Q("Las Cabezas de Roble" + (Has("meadow") ? "  (" + Prepared + "/3)" : ""), Has("meadow") ? "Artembares sube. Prepara el paso con troncos, piedras y arqueros, y esperalo en el centro." : "Lleva la columna hasta la pradera, bajo el paso.");
            else Q("Megara", (Has("noon") ? "Baja con la columna hasta las puertas de la ciudad." : "El paso es vuestro. Un alto al pie de Eleuteras, y despues la ciudad.") + " Raciones: " + Food + ". Animo: " + HeartName.ToLowerInvariant() + ".");
            if (!AtCamp) LifeQuests(Q);
            return l;
        }

        // ------------------------------------------------------------------ the save
        public void Save()
        {
            if (Off) return; if (!Leads) { Act("save"); return; } // (the leader's game keeps it)
            Vector3 at = Has("evac") ? Column.At(Column.S - 6f, 2.4f) : player.transform.position - Vector3.up * player.RideLift;
            var s = new ChapterSave.Ch3 { Id = Chapter3.Id, Day = Chapter3.Day, Hour = Chapter3.Hour, People = People, Lost = Lost, Loaded = loaded, S = Column.S, Food = Has("evac") ? Food : -1, Hurt = Hurt, Heart = heart, Held = heldH, Pos = at, HasPos = true, Drachmas = Chapter1Loot.Drachmas, Pack = Pack.Save() };
            foreach (var f in facts) if (!f.StartsWith("tmp_")) s.Facts.Add(f); s.Found.AddRange(D.Found); s.Loot = Chapter1Loot.Saved(); ChapterSave.StoreChapter3(s); Net?.Send("C3SAVE", "1"); Debug.Log($"[CH3] saved: day {s.Day} {Journey.Clock(s.Hour)}, {facts.Count} facts, column {s.S:0}");
        }
        /// <summary>The pause's GUARDAR PARTIDA (null when saved, else why not).</summary>
        public string SaveHere()
        {
            if (!Leads) return "LA PARTIDA LA GUARDA EL LIDER (Y CON ELLA LO TUYO)";
            if (!Has("set_out")) return "AHORA NO SE PUEDE GUARDAR";
            if (D.Down || Fighting || readying || Cavalry != null && Cavalry.Chasing) return "NO SE PUEDE GUARDAR EN PLENA PELEA";
            if (Busy || AtCamp) return AtCamp ? Has("camped") ? "SE GUARDA AL LEVANTAR EL CAMPO" : "DUERME JUNTO AL FUEGO: SE GUARDA AL ALBA" : "AHORA NO SE PUEDE GUARDAR";
            Save(); return null;
        }

        // ------------------------------------------------------------------ the tests
        public void DebugFact(string f) => Learn(f);
        public void DebugHour(float h) => Chapter3.Hour = h;
        public void DebugColumn(float s) { Column.S = s; Column.Place(); }
    }
}
