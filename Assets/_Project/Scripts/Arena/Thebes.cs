using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter II: Thebes. Over the frontier wall by the way chosen in chapter I (Teon's boat, Cleon's cart, the river under
    /// the burnt grate), alone, at night: up the wall's steps to throw the rope to Pantites and his three hoplites, waiting
    /// outside. Then, crouching and out of the watch's sight, across the fields and in by the postern Ismenias left open,
    /// to his tavern: if the watch finds them, back to the foot of the wall. From the tavern two days in the city (its own
    /// errands, later), and out by the Electra gate before the third night: the Persians close the city then.
    /// </summary>
    public static class Thebes
    {
        public static bool Active;
        /// <summary>How they came over the wall: "cart", "grate", "boat" or "mine".</summary>
        public static string Way = "cart";
        public static readonly string[] Ways = { "cart", "grate", "boat", "mine" };
        /// <summary>In villagers' clothes (the village's), not in the mercenaries'.</summary>
        public static bool Villager;
        /// <summary>What chapter I left behind that Thebes hears of ("village": Nicias's village rebuilt; "kleandros": his
        /// three jobs done; "persians": fought on the Persians' side). Taken at chapter I's end, kept in the facts as "ch1_x".</summary>
        public static readonly HashSet<string> Past = new HashSet<string>();
        public static void TakePast(Chapter1Quests q)
        {
            Past.Clear();
            if (q == null) return;
            if (q.Has("village_rebuilt")) Past.Add("village");
            if (q.Has("clothes_given")) Past.Add("kleandros");
            if (q.Has("skirm0_persians")) Past.Add("persians");
            Debug.Log($"[TEB] from chapter I: [{string.Join(", ", Past)}]");
        }
        public static int Day = 1;
        public static float Hour = ArriveHour;
        public const float ArriveHour = 22f;
        public static double Clock => Day * 24.0 + Hour;
        /// <summary>The third night: two days after they came over the wall.</summary>
        public const double Deadline = 1 * 24.0 + ArriveHour + 48.0;
        public static bool Night => Hour >= 20.5f || Hour < 5.5f;
        /// <summary>Going on from the save (else from the wall).</summary>
        public static bool Resume;
        /// <summary>From the menu's "CAPITULO II": on the wall walk by the rope, Pantites and his three below it.</summary>
        public static bool FromWall;
        public static ThebesDirector Director => ThebesDirector.Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Day = 1; Hour = ArriveHour; Way = "cart"; Resume = false; Villager = false; FromWall = false; }
        /// <summary>The clothes over the wall, as the inventory calls them.</summary>
        public static string Cloth => Villager ? "ropa_aldeano" : "ropa_mercenario";
        /// <summary>Teon's boat and the river under the grate: Pantites and his three came over with him (no rope to
        /// throw); the cart and the mine: he came alone, and they wait outside the wall.</summary>
        /// <summary>Where the four stand when they came over with him: in a file at his right hand (not between him
        /// and the camera behind him).</summary>
        public static Vector3 GroupSide { get { Vector3 f = StartFacing; f.y = 0f; return Vector3.Cross(Vector3.up, f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward); } }
        public static bool Together => !FromWall && (Way == "boat" || Way == "grate");

        public static void Advance(float hours) { Hour += hours; while (Hour >= 24f) { Hour -= 24f; Day++; } }
        public static void SetClock(double c) { Day = (int)(c / 24.0); Hour = (float)(c - Day * 24.0); }

        /// <summary>Offline: chapter II from the wall (the way chosen), or from its save.</summary>
        public static void StartOffline(string way, bool resume = false, bool fromWall = false)
        {
            Prologue.Active = false; Journey.Active = false; Chapter1.Active = false; Chapter3.Active = false;
            Active = true;
            Way = System.Array.IndexOf(Ways, way) >= 0 ? way : "cart";
            Day = 1; Hour = ArriveHour;
            Resume = resume;
            FromWall = fromWall && !resume;
            GameManager.Ensure().DayCycle.GoToArena(EncounterType.Waves);
        }

        /// <summary>The title's and the pause's "chapter II": on from its save, or from the wall (the way of chapter I's end).</summary>
        public static void Continue()
        {
            var s = ChapterSave.LoadChapter2();
            if (s != null) Villager = s.Villager;
            StartOffline(s != null ? s.Way : "cart", s != null);
        }

        /// <summary>The menu's "CAPITULO II" (to try it out): a new chapter II from the wall walk, the rope about to go down
        /// to Pantites and his three; mercenaries' clothes, and the mercenaries' dagger in the pack. A game of it saved is
        /// wiped.</summary>
        public static void FromMenu()
        {
            ChapterSave.ClearChapter2();
            NewKit();
            Debug.Log("[TEB] chapter II from the menu: on the wall by the rope");
            StartOffline("cart", false, true);
        }

        /// <summary>What one has on starting chapter II by itself.</summary>
        internal static void NewKit()
        {
            Villager = false; Past.Clear();
            Gladiator.Combat.Pack.Reset();
            Gladiator.Combat.Pack.Receive(Gladiator.Combat.Pack.KeyOf(Gladiator.Combat.WeaponLibrary.Encheiridion));
            Chapter1Loot.Drachmas = 40; // a purse to try the taverns and the pit with
        }

        /// <summary>Online, before the city is built: a new chapter II from the wall (the room's CAPITULO II), the leader's
        /// saved one (CONTINUAR), or straight on from chapter I.</summary>
        public static void JoinCampaign(Gladiator.Net.NetCampaign c)
        {
            FromWall = c.Fresh; Resume = c.Resume;
            var net = Gladiator.Net.NetSession.Instance;
            if (c.Fresh || (c.Resume && !net.IsHost)) NewKit(); // (who joins a saved one for the first time comes with a dagger and a purse; again, with what he had: Saved)
            if (c.Resume) Villager = c.Villager;
            Debug.Log($"[TEB] together: {(c.Fresh ? "a new chapter II, from the wall" : c.Resume ? "on from the leader's save, " + c.Facts.Count + " facts" : "on from chapter I, by " + Way)}");
        }

        /// <summary>The game to go on with: one's own save, or (joining another's) what the leader sent of his.</summary>
        public static ChapterSave.Ch2 Saved()
        {
            var net = Gladiator.Net.NetSession.Instance;
            if (net == null || !net.InGame || net.IsHost) return ChapterSave.LoadChapter2();
            var c = net.Campaign;
            if (!c.Resume) return null;
            var s = new ChapterSave.Ch2 { Way = Way, Villager = c.Villager, Facts = c.Facts, Found = c.Found, Day = c.Day, Hour = c.Hour };
            var k = ChapterSave.LoadGuest(c.Id);
            if (k != null) { s.Drachmas = k.Drachmas; s.Pack = k.Pack; }
            return s;
        }

        /// <summary>This game's name, from save to save.</summary>
        public static string Id = "";

        public static Vector3 StartPos
        {
            get
            {
                var M = ThebesCity.Marks;
                if (FromWall && M.TryGetValue("rope", out var r)) return r;
                if (Resume) { var s = Saved(); if (s != null && s.Facts.Contains("tavern") && M.TryGetValue("tavern_in", out var t)) return t; }
                return M.TryGetValue("arrive_" + Way, out var a) ? a : ThebesGen.At(652f, 196f, 0.2f);
            }
        }
        public static Vector3 StartFacing => FromWall ? Vector3.forward : ThebesCity.Faces.TryGetValue("arrive_" + Way, out var f) ? f : Vector3.forward;

        public static void Build(Transform parent)
        {
            ThebesMapFile.Load(); // the roads: the map file's, if there is one
            ThebesLand.Build(parent);
            ThebesCity.Build(parent);
            Physics.SyncTransforms();
        }

        /// <summary>The clothes over the wall: a grey cloak and a patched tunic, bare-headed (a sellsword, not a Spartan); or
        /// the village's undyed wool (a farmer going to market).</summary>
        public static Gladiator.Character.CharacterAppearance Disguise(Gladiator.Character.CharacterAppearance own, Color? tint = null) => DisguiseAs(own, Villager, tint);

        public static Gladiator.Character.CharacterAppearance DisguiseAs(Gladiator.Character.CharacterAppearance own, bool villager, Color? tint = null)
        {
            var a = JsonUtility.FromJson<Gladiator.Character.CharacterAppearance>(JsonUtility.ToJson(own));
            a.Name = own.Name;
            a.Outfit = 1; a.Shirt = villager ? 1 : 2; a.Pants = 0;
            Color c = villager ? new Color(0.66f, 0.58f, 0.44f) : new Color(0.4f, 0.38f, 0.35f);
            a.ClothOverride = tint.HasValue ? Color.Lerp(c, tint.Value, 0.25f) : c;
            a.Helmet = false; a.NoCrest = true; a.Cape = 0;
            return a;
        }

        public static string Remaining()
        {
            double left = Deadline - Clock;
            if (left <= 0) return "SE ACABO EL TIEMPO";
            int d = (int)(left / 24.0), h = (int)(left - d * 24.0);
            return "QUEDAN " + (d > 0 ? d + (d == 1 ? " DIA " : " DIAS ") : "") + h + " H";
        }
    }

    /// <summary>Runs chapter II: the clock, the night in (the rope, the watch, the tavern), the days in the city, the
    /// way out, its save; online the host's clock and each player's doings go to all.</summary>
    public class ThebesDirector : MonoBehaviour
    {
        public static ThebesDirector Instance { get; private set; }
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        Gladiator.Net.NetSession hooked;
        Fighter player; GameHUD hud; ThebesWatch watch;
        readonly HashSet<string> facts = new HashSet<string>();
        public bool Has(string f) => facts.Contains(f);
        public bool InScene { get; private set; }
        public int Caught { get; private set; }
        public int Resets { get; private set; }
        public int Sleeps { get; private set; }
        public int TimeUps { get; private set; }
        public bool Leaving { get; private set; }
        public readonly HashSet<string> Found = new HashSet<string>();
        /// <summary>Tests: everything stands still (the clock, the dawn, the watch's doings).</summary>
        public static bool Hold;
        Vector3 safe; float safeT, syncT, placeT, bannerOff, warnT;
        string inPlace = "", prompt;
        RectTransform hudRoot; Image fade;

        public void Init(Fighter p, GameHUD h)
        {
            Instance = this;
            player = p; hud = h;
            safe = p.transform.position;
            hudRoot = h != null && h.Compass != null ? h.Compass.transform.parent as RectTransform : null;
            if (hud != null && hud.Compass != null) { hud.Compass.gameObject.SetActive(true); hud.Compass.Viewer = Camera.main != null ? Camera.main.transform : null; hud.Compass.Owner = p; }
            p.Health.Unkillable = true;
            p.SetFacing(Thebes.StartFacing);
            watch = ThebesWatch.Attach(gameObject, p, GetComponent<ArenaBootstrap>());
            ThebesTraffic.Attach(gameObject, p, this, watch); // the carts, the horses and the people of the streets (once in the tavern)
            ThebesAlarm.Attach(gameObject, p, this, watch, h); // the guards at the crossings, the hunt, the jail
            ThebesHomes.Attach(gameObject, p); // the homes you walk into
            ThebesInnLife.Attach(gameObject, p, h, this); // the two taverns more, the boxers' pit
            ThebesMain.Attach(gameObject, p, h, this, GetComponent<ArenaBootstrap>()); // the main line: the seal, the cart, the watch
            ThebesPlazaLife.Attach(gameObject, p); // neighbours on the benches by the fountains, children at play
            ThebesBarracksLife.Attach(gameObject, p); // the soldiers training in the barracks' yard, by day
            ThebesHens.Attach(gameObject, p); // hens before the doors (and the ground for the goats, dogs and horses)
            ThebesWellLife.Attach(gameObject, p); // women at the wells with their jars
            ThebesSmoke.Attach(gameObject); // smoke from the chimneys nearest the eye
            if (ThebesCrowd.Enabled) ThebesCrowd.Attach(gameObject, p); // the crowd: the city's passers-by ("-nocrowd": the walkers of before)
            ThebesAmbience.Attach(gameObject); // what the city sounds like, place by place
            watch.OnFound = (g, who) => { if (!InScene && !Leaving) { Net?.Send("TBSEEN", g.F.DisplayName); StartCoroutine(Reset("¡OS HAN DESCUBIERTO!", g.F.DisplayName.ToUpperInvariant() + " DA LA VOZ DE ALARMA", false)); } };
            ThebesMap.Attach(gameObject, h);
            ThebesEditor.Attach(gameObject, p); // F2: the map editor
            // the inventory's MISION: the rope until it is thrown over the wall
            Gladiator.Combat.Pack.QuestSource = () =>
            {
                var l = new List<KeyValuePair<string, string>>();
                if (!Has("rope")) l.Add(new KeyValuePair<string, string>("Soga", "Una soga larga y fuerte. Desde el adarve, junto a la torre de la escalera, tirasela a Pantites."));
                ThebesMain.Instance?.Quests(l);
                return l;
            };
            Thebes.Id = Net != null ? Net.Campaign.Id : Thebes.Resume ? Thebes.Saved()?.Id : "";
            if (string.IsNullOrEmpty(Thebes.Id)) Thebes.Id = System.Guid.NewGuid().ToString("N");
            if (!Thebes.Resume) foreach (var pa in Thebes.Past) facts.Add("ch1_" + pa);
            // from the save: the facts, the clock; in the tavern with the four at their tables
            if (Thebes.Resume)
            {
                var s = Thebes.Saved();
                if (s != null)
                {
                    foreach (var f in s.Facts) facts.Add(f);
                    Thebes.Day = s.Day; Thebes.Hour = s.Hour;
                    foreach (var f in s.Found) Found.Add(f);
                    if (s.Drachmas >= 0) Chapter1Loot.Drachmas = s.Drachmas;
                    if (s.Pack != null && s.Pack.Count > 0)
                    {
                        Gladiator.Combat.Pack.Restore(s.Pack);
                        if (Gladiator.Combat.Pack.Wearing != Thebes.Cloth) Gladiator.Combat.Pack.WearClothes(p, Gladiator.Combat.Pack.Wearing);
                    }
                    Debug.Log($"[TEB] on from the save: {facts.Count} facts, day {s.Day} {Journey.Clock(s.Hour)}");
                }
            }
            if (Has("tavern")) { watch.Mode = ThebesWatch.GroupMode.Tavern; watch.SeatGroup(); }
            StartCoroutine(Opening());
        }

        void OnDestroy()
        {
            if (hooked != null) hooked.GameMessage -= OnNet;
            if (Instance == this) Instance = null;
            DayNightCycle.ForcedHour = null;
            ThebesSight.On(false);
        }

        public void Say(string line, float secs) => hud?.ShowMessage(line, secs);
        /// <summary>Said in every game of the party.</summary>
        public void SayAll(string line, float secs) { Say(line, secs); Net?.Send("TBSAY", Gladiator.Net.NetSession.F(secs) + "|" + line); }

        /// <summary>Alone, or the leader: this game keeps the clock, the save, the guards.</summary>
        public static bool Leads { get { var n = Net; return n == null || n.IsHost; } }

        /// <summary>How far the nearest player of the party is from here.</summary>
        public float NearestPlayer(Vector3 at)
        {
            float d = Flat(player.transform.position - at);
            var av = Net != null ? Gladiator.Net.NetAvatars.Instance : null;
            if (av != null) foreach (var r in av.Remotes) if (r != null && r.Fighter != null && r.gameObject.activeInHierarchy) d = Mathf.Min(d, Flat(r.Fighter.transform.position - at));
            return d;
        }

        IEnumerator Talk(string who, string line)
        {
            float secs = Mathf.Clamp(line.Length * 0.055f, 3.5f, 7f);
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(who, line, secs); else hud?.ShowMessage(who + ": " + line, secs);
            yield return new WaitForSeconds(secs);
        }

        IEnumerator Opening()
        {
            // from the menu: straight to the rope, on the wall walk
            if (Thebes.FromWall && !Has("rope")) { yield return new WaitForSeconds(0.4f); if (!Has("rope") && !InScene) yield return RopeScene(); yield break; }
            yield return new WaitForSeconds(1.2f);
            if (Has("tavern"))
            {
                hud?.ShowBanner("CAPITULO II:  TEBAS", "EN LA TABERNA DE ISMENIAS.  " + Thebes.Remaining(), new Color(1f, 0.8f, 0.25f));
                bannerOff = Time.time + 5f;
                yield break;
            }
            if (Thebes.Together && !Has("rope")) { yield return TogetherScene(); yield break; }
            // not chapter II yet: that begins once the four are over the wall too (the rope)
            string sub = Thebes.Way == "boat" ? "TEON TE HA DEJADO EN LA PLAYA, AL SUR DE LA MURALLA"
                       : Thebes.Way == "grate" ? "HAS PASADO BAJO LA REJA QUEMADA, CON EL AGUA AL PECHO"
                       : Thebes.Way == "mine" ? "SALES DE LA MINA POR UNA GRIETA ENTRE LAS ROCAS, YA AL SUR DE LA MURALLA"
                       : "BAJAS DEL CARRO DE CLEON, YA AL SUR DE LAS PUERTAS";
            hud?.ShowBanner("AL OTRO LADO DE LA MURALLA", sub, new Color(0.75f, 0.8f, 1f));
            bannerOff = Time.time + 5.5f;
            yield return new WaitForSeconds(6f);
            if (!Hold) hud?.ShowMessage("PANTITES Y SUS HOPLITAS ESPERAN FUERA DE LA MURALLA", 4f);
            yield return new WaitForSeconds(4.3f);
            if (!Hold) hud?.ShowMessage("SUBE POR LA ESCALERA DE LA TORRE Y TIRALES LA SOGA", 4f);
            yield return new WaitForSeconds(4.3f);
            if (!Hold) hud?.ShowMessage("DE PIE LA GUARDIA TE VE DE LEJOS: AGACHATE (" + InputBindings.Short(GameAction.Crouch) + ")", 4f);
            yield return new WaitForSeconds(4.3f);
            if (!Hold) hud?.ShowMessage("Y NO TE ACERQUES A LAS ANTORCHAS", 3.5f);
        }

        void Update()
        {
            if (player == null) return;
            ThebesSight.On(true);
            if (Hold) { DayNightCycle.ForcedHour = Thebes.Hour; return; }
            float dt = Time.deltaTime;
            var nt = Net;
            if (!InScene) Thebes.Advance(dt * Chapter1.MinutesPerSecond / 60.6f);
            if (nt != null && nt.IsHost && (syncT -= dt) <= 0f) { syncT = 2f; nt.Send("TBT", Thebes.Day + "|" + Gladiator.Net.NetSession.F(Thebes.Hour)); }
            DayNightCycle.ForcedHour = Thebes.Hour;
            if (bannerOff > 0f && Time.time > bannerOff) { bannerOff = 0f; hud?.HideBanner(); }
            watch.Watching = !Has("tavern") && !InScene && !Leaving;
            Fog(dt);
            if (!InScene && !Leaving)
            {
                // the night in: dawn finds them outside
                // (online the leader's clock says when, for everybody)
                if (Leads && !Has("tavern") && !Thebes.Night) { nt?.Send("TBACT", "dawn"); Run("dawn"); }
                else if (Leads && Has("tavern") && Thebes.Clock >= Thebes.Deadline) { nt?.Send("TBACT", "timeup"); Run("timeup"); }
                else if (ThebesMain.Instance != null && ThebesMain.Instance.InFight) { } // the raid, the ambush: they see to the fallen themselves
                else if (!ThebesInnLife.Busy && player.IsAlive && player.Health.Current <= 1.01f && Has("tavern") && ThebesAlarm.Instance != null && ThebesAlarm.Instance.ByGuards(player)) { if (!ThebesAlarm.Instance.Down) ThebesAlarm.Instance.Beaten(); }
                else if (!ThebesInnLife.Busy && player.IsAlive && player.Health.Current <= 1.01f && (ThebesAlarm.Instance == null || !ThebesAlarm.Instance.Down)) StartCoroutine(Reset("HAS CAIDO", Has("tavern") ? "TE LLEVAN A RASTRAS A LA TABERNA" : "VUELVES A LA MURALLA", false));
                Bounds(dt);
                Tavern();
                Prompts();
            }
            if ((placeT -= dt) <= 0f) { placeT = 0.4f; Places(); }
            if (hud != null && Time.frameCount % 20 == 0)
                hud.SetStatus("DIA " + Thebes.Day + "  " + Journey.Clock(Thebes.Hour) + "   " + Region(player.transform.position) + (Has("tavern") ? "   " + Thebes.Remaining() : ""));
            Compass();
            // a guard is on to them
            if (watch.Alert > 0.3f && (warnT -= dt) <= 0f && watch.AlertBy != null) { warnT = 0.8f; hud?.ShowMessage("¡CUIDADO! " + watch.AlertBy.F.DisplayName.ToUpperInvariant() + " SOSPECHA  (" + Mathf.RoundToInt(watch.Alert * 100f) + "%)", 0.9f); }
            if (nt != hooked) { if (hooked != null) hooked.GameMessage -= OnNet; hooked = nt; if (nt != null) nt.GameMessage += OnNet; }
        }

        void Fog(float dt)
        {
            bool night = Thebes.Night;
            RenderSettings.fogStartDistance = Mathf.MoveTowards(RenderSettings.fogStartDistance, night ? 60f : 220f, dt * 40f);
            RenderSettings.fogEndDistance = Mathf.MoveTowards(RenderSettings.fogEndDistance, night ? 650f : 1800f, dt * 200f);
        }

        void Compass()
        {
            if (hud == null || hud.Compass == null) return;
            var M = ThebesCity.Marks;
            string key, name;
            if (!Has("rope")) { key = "rope"; name = "LA SOGA"; }
            else if (!Has("tavern")) { bool inCity = ThebesGen.InCity(player.transform.position); key = inCity ? "tavern_door" : "poterna_out"; name = inCity ? "LA TABERNA" : "LA POTERNA"; }
            else if (ThebesMain.Instance != null && ThebesMain.Instance.Target(out var mt, out var mn)) { hud.Compass.Target = mt; hud.Compass.TargetName = mn; return; }
            else { key = "electra_in"; name = "PUERTA ELECTRA"; }
            if (M.TryGetValue(key, out var at)) { hud.Compass.Target = at; hud.Compass.TargetName = name; }
        }

        /// <summary>Where the player is, by name.</summary>
        public static string Region(Vector3 p)
        {
            float X = ThebesGen.PX(p.x), Y = ThebesGen.PY(p.z);
            if (ThebesGen.InLot(X, Y, 0f, out var lot)) return lot.Name;
            if (ThebesGen.CityDepth(X, Y) > 0f)
            {
                if (ThebesGen.Inside(ThebesGen.Popular, X, Y)) return "EL BARRIO POPULAR";
                if (ThebesGen.Inside(ThebesGen.Noble, X, Y)) return "EL BARRIO NOBLE";
                return "TEBAS";
            }
            foreach (var pl in ThebesGen.Places) if (pl.R > 0f && (new Vector2(X, Y) - new Vector2(pl.X, pl.Y)).magnitude < pl.R) return pl.Name;
            if (Y < ThebesGen.BoeotiaY + 30f) return "LA MURALLA DE BEOCIA";
            return "LA LLANURA DE TEBAS";
        }

        void Places()
        {
            string now = Region(player.transform.position);
            if (now == inPlace) return;
            inPlace = now;
            if (now == "LA LLANURA DE TEBAS" || now == "LA MURALLA DE BEOCIA" || now == "TEBAS" && Found.Contains(now)) return;
            bool first = Found.Add(now);
            if (!first || InScene || ThebesMain.Instance != null && ThebesMain.Instance.InFight) return;
            hud?.ShowBanner(now, "LUGAR DESCUBIERTO  (" + Found.Count + ")", new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 3f;
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.3f);
            ThebesMap.Instance?.Rebuild();
            Debug.Log($"[TEB] reached {now}");
        }

        /// <summary>Into the sea, out over the hills, through the ground: back to firm ground.</summary>
        public static bool Off(Vector3 p)
        {
            float X = ThebesGen.PX(p.x), Y = ThebesGen.PY(p.z);
            if (X < -40f || X > 1640f || Y < ThebesGen.BoeotiaY - 3f || Y > 1560f) return true;
            if (X > ThebesGen.CoastX(Y) + 25f) return true;
            return p.y < ThebesGen.HeightAt(p.x, p.z) - 3f;
        }

        void Bounds(float dt)
        {
            if (!player.IsAlive) return;
            Vector3 feet = player.transform.position - Vector3.up * player.RideLift;
            if (Off(feet))
            {
                hud?.ShowMessage("POR AHI NO SE PUEDE SEGUIR", 2f);
                Put(player, safe);
                return;
            }
            if ((safeT -= dt) > 0f) return;
            safeT = 1f;
            if (player.IsGrounded) safe = feet + Vector3.up * 0.2f;
        }

        public static void Put(Fighter f, Vector3 at)
        {
            if (f.InActivity) f.StopActivity();
            if (f.Mounted != null) f.Dismount();
            f.Controller.enabled = false;
            f.transform.position = at + Vector3.up * 0.1f;
            f.Controller.enabled = true;
        }

        // ------------------------------------------------------------------ what E does here
        void Prompts()
        {
            var M = ThebesCity.Marks;
            Vector3 p = player.transform.position;
            string want = null; System.Action act = null;
            if (!Has("rope") && M.TryGetValue("rope", out var rope) && Flat(p - rope) < 2.6f && Mathf.Abs(p.y - rope.y) < 1.6f)
            { want = "TIRAR LA SOGA A PANTITES"; act = () => Act("rope"); }
            else if (Has("tavern") && M.TryGetValue("electra_in", out var ex) && Flat(p - ex) < 9f)
            {
                var mm = ThebesMain.Instance;
                if (mm == null || mm.Ready && ThebesMain.Dawn) { want = "SALIR DE TEBAS POR LA PUERTA ELECTRA (FIN DEL CAPITULO)"; act = () => Act(mm != null && mm.AmbushDue ? "ambush" : "exit"); if (mm != null && (mm.Ambushing || mm.Raiding)) { want = null; act = null; } }
                else if (mm.Ready) { want = "PUERTA ELECTRA"; act = () => hud?.ShowMessage("LOS CARROS SALEN AL ALBA: DUERME EN LA TABERNA Y VEN AL AMANECER", 4f); }
                else { want = "PUERTA ELECTRA"; act = () => hud?.ShowMessage("LOS PERSAS REVISAN A TODO EL QUE SALE. TE FALTA: " + mm.Missing(), 5f); }
            }
            else if (Has("tavern") && M.TryGetValue("tavern_sleep", out var bed) && Flat(p - bed) < 4.5f && ThebesCity.InTavern(p) && !(ThebesMain.Instance != null && (ThebesMain.Instance.Raiding || ThebesMain.Instance.RaidDue)))
            {
                bool late = Thebes.Hour >= 19f || Thebes.Hour < 5f;
                want = late ? "DORMIR HASTA EL AMANECER" : "DESCANSAR HASTA LA NOCHE";
                act = () => Act("sleep");
            }
            if (want == null && Has("tavern")) ThebesMain.Instance?.Offer(p, ref want, ref act);
            if (want == null && Has("tavern")) ThebesInnLife.Instance?.Offer(p, ref want, ref act); // the taverns' keepers, the pit
            if (want == null || ThebesUses.Doing != ThebesUses.Kind.None) { string w2 = null; System.Action a2 = null; ThebesUses.Offer(player, hud, p, ref w2, ref a2); if (w2 != null) { want = w2; act = a2; } }
            ThebesUses.Tick(player, Time.deltaTime);
            string text = want != null ? (GameInput.UsingGamepad ? "(A) " : "[E] ") + want : null;
            if (text != prompt) { prompt = text; if (hud != null) hud.PromptOverride = text; }
            if (act != null && GameInput.InteractPressed && !GameInput.Paused) { prompt = null; if (hud != null) hud.PromptOverride = null; act(); }
        }
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        /// <summary>A doing of this player's: in every game of the party.</summary>
        public void Act(string what)
        {
            if (Leaving || InScene && !what.StartsWith("m_")) return; // (a step done counts even if somebody just went to sleep)
            Net?.Send("TBACT", what);
            Run(what);
        }

        void Run(string what)
        {
            switch (what)
            {
                case "rope": StartCoroutine(RopeScene()); break;
                case "tavern": StartCoroutine(TavernScene()); break;
                case "sleep": StartCoroutine(Sleep()); break;
                case "exit": StartCoroutine(Exit()); break;
                case "dawn": StartCoroutine(Reset("AMANECE", "A PLENA LUZ OS VERIAN: VOLVEIS A LA MURALLA Y ESPERAIS A LA NOCHE", true)); break;
                case "timeup": if (!InScene) StartCoroutine(TimeUp()); break;
                case "raid": case "ambush": ThebesMain.Instance?.RunScene(what); break;
                default: if (what.StartsWith("m_")) ThebesMain.Instance?.Done(what.Substring(2)); break;
            }
        }

        void Tavern()
        {
            if (!Has("rope") || Has("tavern")) return;
            // the mission is done when Pantites is in the tavern
            var pan = watch.Group.Count > 0 ? watch.Group[0] : null;
            if (pan != null && ThebesCity.InTavern(pan.transform.position)) { Act("tavern"); return; }
            if (ThebesCity.InTavern(player.transform.position)) { if ((warnT -= Time.deltaTime) <= 0f) { warnT = 2f; hud?.ShowMessage("ESPERA A PANTITES Y A LOS SUYOS", 1.8f); } }
        }

        // ------------------------------------------------------------------ the scenes
        IEnumerator Fade(float to, float secs)
        {
            if (fade == null && hudRoot != null)
            {
                var go = new GameObject("TebFade", typeof(RectTransform));
                go.transform.SetParent(hudRoot, false);
                var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                fade = go.AddComponent<Image>(); fade.color = new Color(0f, 0f, 0f, 0f); fade.raycastTarget = false;
            }
            if (fade == null) yield break;
            fade.transform.SetAsLastSibling();
            float from = fade.color.a;
            for (float t = 0f; t < secs; t += Time.deltaTime) { fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / secs)); yield return null; }
            fade.color = new Color(0f, 0f, 0f, to);
        }

        PlayerController Freeze() { prompt = null; if (hud != null) hud.PromptOverride = null; var pc = player.GetComponent<PlayerController>(); if (pc != null && pc.enabled) { pc.enabled = false; player.Move(Vector3.zero); return pc; } return null; }

        /// <summary>Found, fallen or caught by the dawn: back to the last firm point (the wall's foot before the tavern,
        /// the tavern after it); at night again if the dawn came.</summary>
        IEnumerator Reset(string title, string sub, bool night)
        {
            if (InScene) yield break;
            InScene = true;
            Resets++;
            if (title.StartsWith("¡OS")) Caught++;
            var pc = Freeze();
            hud?.ShowBanner(title, sub, new Color(1f, 0.4f, 0.3f));
            yield return Fade(1f, 1f);
            if (player.KnockedOut || !player.IsAlive || player.Health.Current <= 1.01f) player.WakeUp(0f);
            player.Health.Heal(player.Health.Max);
            var M = ThebesCity.Marks;
            int slot = SlotOffset();
            if (Has("tavern"))
            {
                Put(player, M["tavern_in"] + Vector3.right * slot * 1.2f);
            }
            else if (Has("rope") && Thebes.Together)
            {
                // the boat, the river: back where they came ashore, the four with him
                Vector3 at = Thebes.StartPos + Vector3.right * slot * 1.4f;
                Put(player, at);
                player.SetFacing(Thebes.StartFacing);
                watch.PutGroup(at, Thebes.GroupSide);
            }
            else if (Has("rope"))
            {
                Vector3 foot = M["rope_foot"] + Vector3.right * slot * 1.4f;
                Put(player, foot);
                player.SetFacing(Vector3.back);
                watch.PutGroup(foot, Vector3.right);
            }
            else Put(player, Thebes.StartPos + Vector3.right * slot * 1.4f);
            // before the tavern the same night again (the time in the city counts from there)
            ThebesAlarm.Instance?.Stop(); ThebesAlarm.Instance?.Clear();
            if (!Has("tavern")) { Thebes.Day = 1; Thebes.Hour = 22.5f; }
            watch.Calm();
            yield return new WaitForSeconds(1.6f);
            yield return Fade(0f, 0.8f);
            hud?.HideBanner();
            if (pc != null) pc.enabled = true;
            InScene = false;
            Debug.Log($"[TEB] reset ({title}): back at {player.transform.position}, day {Thebes.Day} {Journey.Clock(Thebes.Hour)}");
        }

        public int Jailed { get; private set; }
        /// <summary>Beaten by the guards (all of the party, online): to the jail, 4 hours, out of its door.</summary>
        public void ToJail() { if (!InScene) StartCoroutine(Jail()); }

        IEnumerator Jail()
        {
            InScene = true;
            Jailed++;
            var pc = Freeze();
            hud?.ShowBanner("TE HAN ABATIDO LOS GUARDIAS", "TE LLEVAN A RASTRAS A LA CARCEL", new Color(1f, 0.4f, 0.3f));
            yield return Fade(1f, 1f);
            ThebesAlarm.Instance?.Stop();
            ThebesAlarm.Instance?.Clear();
            if (player.KnockedOut || !player.IsAlive || player.Health.Current <= 1.01f) player.WakeUp(0.6f);
            player.Health.Heal(player.Health.Max);
            var n = Net;
            if (n == null || n.IsHost) { Thebes.Advance(4f); syncT = 0f; }
            Vector3 door = ThebesCity.Marks.TryGetValue("jail", out var j) ? j : player.transform.position;
            Put(player, door + Vector3.right * SlotOffset() * 1.2f);
            player.SetFacing(ThebesCity.Faces.TryGetValue("jail", out var fc) ? fc : Vector3.back);
            watch.Calm();
            hud?.ShowBanner("LA CARCEL", "PASAS 4 HORAS ENCERRADO.  DIA " + Thebes.Day + "  " + Journey.Clock(Thebes.Hour) + ":  TE ECHAN A LA CALLE", new Color(1f, 0.8f, 0.25f));
            yield return new WaitForSeconds(2.5f);
            yield return Fade(0f, 0.8f);
            hud?.HideBanner();
            if (pc != null) pc.enabled = true;
            InScene = false;
            Debug.Log($"[TEB] the jail ({Jailed}): out at {player.transform.position}, day {Thebes.Day} {Journey.Clock(Thebes.Hour)}");
        }

        /// <summary>The boat, the river: the five are over the wall already. No rope: Pantites at his side, the contact
        /// in the city, and chapter II begins.</summary>
        IEnumerator TogetherScene()
        {
            InScene = true;
            var pc = Freeze();
            facts.Add("rope");
            watch.PutGroup(player.transform.position, Thebes.GroupSide);
            watch.Mode = ThebesWatch.GroupMode.Follow;
            string sub = Thebes.Way == "boat" ? "TEON OS HA DEJADO EN LA PLAYA, AL SUR DE LA MURALLA"
                                              : "HABEIS PASADO BAJO LA REJA QUEMADA, CON EL AGUA AL PECHO";
            hud?.ShowBanner("AL OTRO LADO DE LA MURALLA", sub, new Color(0.75f, 0.8f, 1f));
            yield return new WaitForSeconds(3.5f);
            hud?.HideBanner();
            yield return Talk("PANTITES", Thebes.Way == "boat"
                ? "LOS CINCO EN TIERRA, Y NI UN GUARDIA EN LA PLAYA. TEON SE HA GANADO SU PLATA."
                : "LOS CINCO AL OTRO LADO, Y EL CENTINELA SIGUE MIRANDO AL NORTE. NADIE NOS HA VISTO.");
            yield return Talk("PANTITES", "ESCUCHA: EN TEBAS TENEMOS UN CONTACTO, ISMENIAS, EL TABERNERO. EL NOS SACARA DE LA CIUDAD CUANDO LLEGUE EL MOMENTO.");
            yield return Talk("PANTITES", "NOS ESPERA EN SU TABERNA: NOS HA DEJADO ABIERTA LA POTERNA DEL NORESTE. AGACHADOS, Y LEJOS DE LAS ANTORCHAS.");
            hud?.ShowBanner("CAPITULO II:  TEBAS", "LLEGAD A LA TABERNA DE ISMENIAS SIN QUE OS VEA LA GUARDIA", new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 5f;
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f);
            ChapterTwoShown = true;
            if (pc != null) pc.enabled = true;
            InScene = false;
            Debug.Log($"[TEB] together over the wall by {Thebes.Way}: the group following; chapter II begins");
            yield return new WaitForSeconds(5.5f);
            if (!Hold) hud?.ShowMessage("DE PIE LA GUARDIA OS VE DE LEJOS: AGACHATE (" + InputBindings.Short(GameAction.Crouch) + ")", 4f);
            yield return new WaitForSeconds(4.3f);
            if (!Hold) hud?.ShowMessage("Y NO OS ACERQUEIS A LAS ANTORCHAS", 3.5f);
        }

        public int SlotOffset() { var n = Net; if (n == null) return 0; int s = n.SlotOf(n.LocalId); return s - (n.Players.Count - 1) / 2; }

        IEnumerator RopeScene()
        {
            if (Has("rope")) yield break;
            InScene = true;
            var pc = Freeze();
            yield return Talk("PANTITES", "¡AQUI ABAJO, ESPARTANO! ATALA A LA ALMENA Y DEJALA CAER. SUBIMOS UNO A UNO.");
            yield return Fade(1f, 1f);
            hud?.ShowBanner("LA SOGA", "PANTITES Y SUS TRES HOPLITAS SUBEN POR LA MURALLA, Y BAJAIS JUNTOS POR DENTRO", new Color(0.75f, 0.8f, 1f));
            facts.Add("rope");
            var M = ThebesCity.Marks;
            Vector3 foot = M["rope_foot"] + Vector3.right * SlotOffset() * 1.4f;
            Put(player, foot);
            player.SetFacing(Vector3.back);
            watch.PutGroup(M["rope_foot"], Vector3.right);
            watch.Mode = ThebesWatch.GroupMode.Follow;
            yield return new WaitForSeconds(2.4f);
            hud?.HideBanner();
            yield return Fade(0f, 0.8f);
            // over the wall, the five together: the contact in the city, and chapter II begins
            yield return Talk("PANTITES", "BIEN HECHO, ESPARTANO. ESCUCHA: EN TEBAS TENEMOS UN CONTACTO, ISMENIAS, EL TABERNERO. EL NOS SACARA DE LA CIUDAD CUANDO LLEGUE EL MOMENTO.");
            yield return Talk("PANTITES", "NOS ESPERA EN SU TABERNA: NOS HA DEJADO ABIERTA LA POTERNA DEL NORESTE. AGACHADOS, Y LEJOS DE LAS ANTORCHAS.");
            hud?.ShowBanner("CAPITULO II:  TEBAS", "LLEGAD A LA TABERNA DE ISMENIAS SIN QUE OS VEA LA GUARDIA", new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 5f;
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f);
            ChapterTwoShown = true;
            if (pc != null) pc.enabled = true;
            InScene = false;
            Debug.Log("[TEB] the rope: the group is over the wall, following; chapter II begins");
        }
        /// <summary>"MISION CUMPLIDA": Pantites reached the tavern.</summary>
        public bool MissionDone { get; private set; }
        /// <summary>The "CAPITULO II: TEBAS" title has been shown (the tests).</summary>
        public bool ChapterTwoShown { get; private set; }

        IEnumerator TavernScene()
        {
            if (Has("tavern")) yield break;
            InScene = true;
            facts.Add("tavern");
            var pc = Freeze();
            yield return Fade(1f, 0.8f);
            watch.Mode = ThebesWatch.GroupMode.Tavern;
            watch.SeatGroup();
            Put(player, ThebesCity.Marks["tavern_in"] + Vector3.right * SlotOffset() * 1.2f);
            player.SetFacing(Vector3.back);
            watch.Calm();
            yield return new WaitForSeconds(1.2f);
            yield return Fade(0f, 0.8f);
            // in sight again: the mission done
            hud?.ShowBanner("MISION CUMPLIDA", "PANTITES HA LLEGADO A LA TABERNA DE ISMENIAS SIN QUE OS VEA LA GUARDIA", new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 4.5f;
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f);
            MissionDone = true;
            Debug.Log("[TEB] mission done: Pantites in the tavern");
            yield return Talk("ISMENIAS, EL TABERNERO", "PASAD, PASAD. NADIE OS HA VISTO ENTRAR... AQUI ESTAIS A SALVO: LOS PERSAS BEBEN MI VINO, PERO NO MIRAN DEBAJO DE MIS MESAS.");
            yield return Talk("PANTITES", "DOS DIAS, ESPARTANO. ANTES DE LA TERCERA NOCHE LOS PERSAS CIERRAN LA CIUDAD. CON ESA ROPA PUEDES ANDAR POR LAS CALLES DE DIA.");
            yield return Talk("ISMENIAS, EL TABERNERO", "POR LA PUERTA ELECTRA, AL SUR, SALEN AL ALBA LOS CARROS DE LOS LABRADORES. PERO LOS PERSAS REVISAN A TODO EL QUE SALE: OS HACEN FALTA TRES COSAS.");
            yield return Talk("ISMENIAS, EL TABERNERO", "UN SALVOCONDUCTO CON EL SELLO DE LA CIUDAD: SE GUARDA EN LA SALA DEL CONSEJO, EN EL AGORA. DE NOCHE SOLO LA CUIDAN DOS CENTINELAS. O PREGUNTA EN EL FOSO DE LOS PUGILES: HAY UN ESCRIBA QUE APUESTA LO QUE NO ES SUYO.");
            yield return Talk("ISMENIAS, EL TABERNERO", "UN CARRO, Y UN LABRADOR QUE SEPA CALLAR: BUSCALO DE DIA EN EL MERCADO DEL AGORA.");
            yield return Talk("ISMENIAS, EL TABERNERO", "Y SABER CUANDO CAMBIA LA GUARDIA DE LA PUERTA. LOS SOLDADOS FRANCOS BEBEN EN LA TABERNA DEL TUERTO AL ANOCHECER: UN VINO AFLOJA CUALQUIER LENGUA. O ESCUCHA DE NOCHE JUNTO AL CUARTEL.");
            facts.Add("q_gate");
            yield return Talk("PANTITES", "TRES COSAS EN DOS DIAS. AHORA, A DORMIR.");
            yield return Fade(1f, 0.8f);
            if (Leads) { if (Thebes.Hour >= 12f) Thebes.Day++; Thebes.Hour = 7f; syncT = 0f; }
            Sleeps++;
            Save();
            yield return new WaitForSeconds(0.6f);
            hud?.ShowBanner("AMANECE EN TEBAS", "DIA " + Thebes.Day + ".  " + Thebes.Remaining(), new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 3.5f;
            yield return Fade(0f, 1f);
            if (pc != null) pc.enabled = true;
            InScene = false;
            Debug.Log($"[TEB] in the tavern: day {Thebes.Day} {Journey.Clock(Thebes.Hour)}, {Thebes.Remaining()}");
            hud?.ShowMessage("LA PUERTA ELECTRA TERMINA EL CAPITULO: ANTES, RECORRE LA CIUDAD", 5f);
        }

        IEnumerator Sleep()
        {
            InScene = true;
            var pc = Freeze();
            yield return Fade(1f, 0.8f);
            if (Leads) // (the others get his clock at once)
            {
                if (Thebes.Hour >= 19f || Thebes.Hour < 5f) { if (Thebes.Hour >= 19f) Thebes.Day++; Thebes.Hour = 7f; }
                else Thebes.Hour = 20.5f;
                if (Thebes.Clock > Thebes.Deadline - 0.5) Thebes.SetClock(Thebes.Deadline - 0.5);
                syncT = 0f;
            }
            Sleeps++;
            player.Health.Heal(player.Health.Max);
            Save();
            yield return new WaitForSeconds(0.8f);
            hud?.ShowBanner(Thebes.Night ? "ANOCHECE" : "AMANECE", "DIA " + Thebes.Day + ".  " + Thebes.Remaining(), new Color(1f, 0.8f, 0.25f));
            bannerOff = Time.time + 3f;
            yield return Fade(0f, 0.8f);
            if (pc != null) pc.enabled = true;
            InScene = false;
        }

        IEnumerator TimeUp()
        {
            InScene = true;
            TimeUps++;
            var pc = Freeze();
            hud?.ShowBanner("LOS PERSAS CIERRAN LA CIUDAD", "SE OS ACABO EL TIEMPO: VOLVEIS AL AMANECER DEL ULTIMO DIA, EN LA TABERNA", new Color(1f, 0.4f, 0.3f));
            yield return Fade(1f, 1.2f);
            Thebes.SetClock(Thebes.Deadline - 15.0); syncT = 0f; // the third day's dawn
            Put(player, ThebesCity.Marks["tavern_in"] + Vector3.right * SlotOffset() * 1.2f);
            watch.Calm();
            Save();
            yield return new WaitForSeconds(2f);
            yield return Fade(0f, 1f);
            hud?.HideBanner();
            if (pc != null) pc.enabled = true;
            InScene = false;
            Debug.Log($"[TEB] the time ran out: back to day {Thebes.Day} {Journey.Clock(Thebes.Hour)}");
        }

        IEnumerator Exit()
        {
            if (Leaving) yield break;
            Leaving = true; InScene = true;
            var pc = Freeze();
            if (hud != null) hud.PromptOverride = null;
            if (ThebesMain.Instance != null) yield return ThebesMain.Instance.ExitWords();
            yield return Fade(1f, 1f);
            hud?.ShowBanner("LA PUERTA ELECTRA", ThebesMain.Instance != null && ThebesMain.Instance.Ready
                ? "AL ALBA, ESCONDIDOS EN EL CARRO DE " + ThebesMain.CarterName.ToUpperInvariant() + " Y CON EL SELLO DE LA CIUDAD, PASAIS MIENTRAS CAMBIA LA GUARDIA"
                : "AL ALBA, ENTRE LOS CARROS DE LOS LABRADORES, PANTITES, SUS HOPLITAS Y TU SALIS DE TEBAS", new Color(1f, 0.8f, 0.25f));
            facts.Add("left");
            Save(); if (Net != null) Chapter3.Kit = Gladiator.Combat.Pack.Save(); // (the leader's game may take them on before this one is done)
            ChapterSave.Open(3);
            yield return new WaitForSeconds(3f);
            ScreenCard.Still("ch_end", "FIN DEL CAPITULO II", "TEBAS QUEDA ATRAS. DELANTE, EL CITERON", "");
            Debug.Log("[TEB] out by the Electra gate: the end of chapter II");
            yield return new WaitForSecondsRealtime(4f);
            Thebes.Active = false;
            var net = Net;
            if (net != null) { Chapter3.TogetherFromThebes(net, facts); yield break; } // the whole party, over Cithaeron
            Chapter3.FromThebes(facts); // alone: straight on, over Cithaeron
        }

        // ------------------------------------------------------------------ the save
        public void Save()
        {
            if (!Leads) return; // (a guest keeps his own things when the leader's game says it saved: TBSAVE)
            var s = new ChapterSave.Ch2 { Id = Thebes.Id, Way = Thebes.Way, Villager = Thebes.Villager, Day = Thebes.Day, Hour = Thebes.Hour };
            s.Facts.AddRange(facts);
            s.Found.AddRange(Found);
            s.Pack = Gladiator.Combat.Pack.Save();
            s.Drachmas = Chapter1Loot.Drachmas;
            ChapterSave.StoreChapter2(s);
            Net?.Send("TBSAVE", "1");
            Debug.Log($"[TEB] saved: {facts.Count} facts, day {Thebes.Day} {Journey.Clock(Thebes.Hour)}");
        }

        /// <summary>The pause's GUARDAR PARTIDA: only once in the tavern (null when saved, else why not).</summary>
        public string SaveHere()
        {
            if (!Has("tavern")) return "SOLO SE PUEDE GUARDAR UNA VEZ EN LA TABERNA";
            if (InScene) return "AHORA NO SE PUEDE GUARDAR";
            if (!Leads) return "LA PARTIDA LA GUARDA EL LIDER (Y CON ELLA LO TUYO)";
            Save();
            return null;
        }

        void OnNet(int from, string type, string payload)
        {
            if (type == "TBT") { var a = payload.Split('|'); if (a.Length == 2 && int.TryParse(a[0], out int d)) { Thebes.Day = d; Thebes.Hour = Gladiator.Net.NetSession.PF(a[1]); } }
            else if (type == "TBACT") Run(payload);
            else if (type == "TBSAVE") { if (!Leads) ChapterSave.StoreGuest(new ChapterSave.GuestKit { Id = Thebes.Id, Drachmas = Chapter1Loot.Drachmas, Pack = Gladiator.Combat.Pack.Save() }); }
            else if (type == "TBG") watch.OnAway(payload);
            else if (type == "TBTKD") watch.OnTakedown(from, payload);
            else if (type.StartsWith("TBPIT")) ThebesInnLife.Instance?.OnNet(from, type, payload);
            else if (type == "TBFGT" || type == "TBBUSY" || type == "TBCLM") ThebesMain.Instance?.OnNet(from, type, payload);
            else if (type == "TBSEEN" && !InScene) StartCoroutine(Reset("¡OS HAN DESCUBIERTO!", payload.ToUpperInvariant() + " DA LA VOZ DE ALARMA", false));
        }

        // ------------------------------------------------------------------ the tests
        public void DebugAct(string what) => Run(what);
        public void DebugFact(string f) => facts.Add(f);
        public void Learn(string f) => facts.Add(f);
        public string DebugFacts { get { var l = new List<string>(facts); l.Sort(System.StringComparer.Ordinal); return string.Join(",", l); } }
        public void BannerFor(float secs) => bannerOff = Time.time + secs;
        public void DebugForget(string f) => facts.Remove(f);
        public void DebugReset() => StartCoroutine(Reset("¡OS HAN DESCUBIERTO!", "PRUEBA", true));
    }

    // =====================================================================================================================
    /// <summary>"-ch2test": chapter II from the cart: the land and the city in pictures, the rope, the watch finding a
    /// man standing in its sight and not one crouching out of it, the way in by the postern, the tavern, sleeping, the
    /// time running out, the way out by the Electra gate. "-ch2map": the map open.</summary>
    public class ThebesAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ch2test") < 0) return;
            if (FindAnyObjectByType<ThebesAutoTest>() != null) return;
            var go = new GameObject("ThebesAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<ThebesAutoTest>();
        }

        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
        static void Log(string s) => Debug.Log("[CH2TEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_ch2_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        Fighter pl; ArenaCamera cam; ThebesDirector D; ThebesWatch Wt;

        static float msNow;
        IEnumerator Ms(float secs = 2f)
        {
            yield return Wait(0.6f);
            int n = 0; float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < secs) { n++; yield return null; }
            msNow = (Time.realtimeSinceStartup - t0) * 1000f / Mathf.Max(1, n);
        }

        /// <summary>"-ch2perf": the frame time with each part of the scene off in turn (what costs what).</summary>
        IEnumerator Perf()
        {
            // the parts by kind (all the land's "Ground" tiles together, all the olive trees together...)
            var byName = new Dictionary<string, List<GameObject>>();
            foreach (Transform root in new[] { ThebesLand.Root, ThebesCity.Root })
                if (root != null) foreach (Transform c in root)
                {
                    string k = root.name + "/" + c.name;
                    if (!byName.TryGetValue(k, out var l)) byName[k] = l = new List<GameObject>();
                    l.Add(c.gameObject);
                }
            var parts = new List<(string, GameObject[])>();
            foreach (var kv in byName) parts.Add((kv.Key + " x" + kv.Value.Count, kv.Value.ToArray()));
            parts.Add(("all the land", new[] { ThebesLand.Root.gameObject }));
            parts.Add(("all the city", new[] { ThebesCity.Root.gameObject }));
            var fighters = new List<GameObject>();
            foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (f != pl) fighters.Add(f.gameObject);
            int rends = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length, lights = FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            long tris = 0; foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
            Log($"perf: {rends} renderers, {lights} lights, {tris} triangles in mesh filters, {fighters.Count} fighters, {parts.Count} parts");
            {
                int gc0 = System.GC.CollectionCount(0);
                yield return Ms(); float all0 = msNow;
                Log($"perf roots: all on {all0:0.0} ms; GC runs in it {System.GC.CollectionCount(0) - gc0}; managed {System.GC.GetTotalMemory(false) / 1048576} MB, mono heap {UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() / 1048576} MB, used {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576} MB; gfx {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB; timeScale {Time.timeScale} fixed {Time.fixedDeltaTime} maxDelta {Time.maximumDeltaTime} target {Application.targetFrameRate} vsync {QualitySettings.vSyncCount}");
                FrameTimingManager.CaptureFrameTimings();
                var ft = new FrameTiming[4]; uint nft = FrameTimingManager.GetLatestTimings(4, ft);
                if (nft > 0) Log($"perf roots: frame timing cpu main {ft[0].cpuMainThreadFrameTime:0.0} render {ft[0].cpuRenderThreadFrameTime:0.0} gpu {ft[0].gpuFrameTime:0.0} ms");
                var sw = System.Diagnostics.Stopwatch.StartNew(); System.GC.Collect(); Log($"perf roots: a full GC takes {sw.ElapsedMilliseconds} ms");
                Physics.simulationMode = SimulationMode.Script; yield return Ms(1.2f); Log($"perf roots: physics off {msNow:0.0} ms"); Physics.simulationMode = SimulationMode.FixedUpdate;
                var camC = cam.GetComponent<Camera>();
                camC.enabled = false; yield return Ms(1.2f); Log($"perf roots: camera off {msNow:0.0} ms"); camC.enabled = true;
                foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (r == gameObject || r == cam.gameObject || !r.activeSelf) continue;
                    r.SetActive(false); yield return Ms(1.2f); Log($"perf roots: without {r.name} ({r.transform.childCount} children): {msNow:0.0} ms"); r.SetActive(true);
                }
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                {
                    if (mb == this || mb == null || !mb.enabled || mb is Fighter) continue;
                    string n = mb.GetType().Name;
                    if (n.StartsWith("Text") || n.StartsWith("Image") || n.StartsWith("Canvas") || n.StartsWith("Outline") || n.StartsWith("Shadow") || n.StartsWith("Graphic")) continue;
                    mb.enabled = false; yield return Ms(0.5f);
                    if (msNow < all0 * 0.85f) Log($"perf scripts: without {n} on {mb.gameObject.name}: {msNow:0.0} ms");
                    mb.enabled = true;
                }
                Log("perf scripts: done");
            }
            if (!Arg("-ch2perfall")) yield break;
            foreach (var spot in new[] { ("at the cart", pl.transform.position), ("in the tavern", ThebesCity.Marks["tavern_in"]) })
            {
                ThebesDirector.Put(pl, spot.Item2); cam.SnapToTarget();
                yield return Ms(); float all = msNow;
                Log($"perf {spot.Item1}: all on {all:0.0} ms");
                foreach (var p in parts)
                {
                    foreach (var g in p.Item2) g.SetActive(false);
                    yield return Ms(1.2f);
                    if (msNow < all * 0.93f) Log($"perf {spot.Item1}: without {p.Item1}: {msNow:0.0} ms");
                    foreach (var g in p.Item2) g.SetActive(true);
                }
                Log($"perf {spot.Item1}: (the other parts cost less than 7%)");
                foreach (var g in fighters) g.SetActive(false);
                Wt.enabled = false;
                yield return Ms(1.2f); Log($"perf {spot.Item1}: without the fighters and the watch: {msNow:0.0} ms");
                foreach (var g in fighters) g.SetActive(true);
                Wt.enabled = true;
                D.enabled = false; yield return Ms(1.2f); Log($"perf {spot.Item1}: without the director: {msNow:0.0} ms"); D.enabled = true;
                cam.GetComponent<Camera>().farClipPlane = 300f; yield return Ms(1.2f); Log($"perf {spot.Item1}: far clip 300: {msNow:0.0} ms"); cam.GetComponent<Camera>().farClipPlane = 4200f;
                var hud = FindAnyObjectByType<GameHUD>();
                if (hud != null) { hud.gameObject.SetActive(false); yield return Ms(1.2f); Log($"perf {spot.Item1}: without the hud: {msNow:0.0} ms"); hud.gameObject.SetActive(true); }
            }
        }

        IEnumerator View(string name, Vector3 at, Vector3 look, float hour = -1f)
        {
            float h0 = Thebes.Hour;
            ThebesDirector.Hold = true;
            if (hour >= 0f) { Thebes.Hour = hour; DayNightCycle.ForcedHour = hour; }
            { var hd = FindAnyObjectByType<GameHUD>(); if (hd != null) { hd.HideBanner(); hd.ShowMessage("", 0.01f); } } // the pictures without the opening's words over them
            cam.enabled = false;
            cam.transform.position = at; cam.transform.rotation = Quaternion.LookRotation(look - at);
            yield return Wait(1f);
            yield return Shot(name);
            cam.enabled = true;
            if (hour >= 0f) Thebes.Hour = h0;
            ThebesDirector.Hold = false;
        }

        static Vector3 P(float X, float Y, float up) => ThebesGen.At(X, Y, up);

        IEnumerator Walk(Vector3 to, float time, float near = 1f)
        {
            walked = false;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                Vector3 d = to - pl.transform.position; d.y = 0f;
                if (d.magnitude < near) { walked = true; break; }
                pl.Move(d.normalized); pl.SetFacing(d);
                yield return null;
            }
            pl.Move(Vector3.zero);
        }
        bool walked;

        /// <summary>"-ch2main": the main line: Ismenias's three things (the seal by night past the sentries, the carter
        /// in the agora by day, the soldier at the One-Eye's in the evening) and the gate that wants all three, at dawn.</summary>
        IEnumerator MainRun()
        {
            var M = ThebesCity.Marks; var MM = ThebesMain.Instance; var hud = FindAnyObjectByType<GameHUD>();
            ThebesDirector.Hold = true;
            D.DebugFact("rope"); D.DebugFact("tavern"); D.DebugFact("q_gate");
            Wt.Mode = ThebesWatch.GroupMode.Tavern; Wt.SeatGroup();
            void Hour(float h) { Thebes.Hour = h; DayNightCycle.ForcedHour = h; }
            System.Action Press(Vector3 at)
            {
                ThebesDirector.Put(pl, at);
                string want = null; System.Action act = null;
                MM.Offer(at, ref want, ref act);
                Log($"main: at {at} E says '{want}'");
                return act;
            }
            Chapter1Loot.Drachmas = 40;
            Log($"main: way {Thebes.Way}, carter {ThebesMain.CarterName}, {MM.Sentries.Count} sentries at {(MM.Sentries[0].transform.position - M["seal_post0"]).magnitude:0.0} m from their post; purse {Chapter1Loot.Drachmas}");
            // the seal by day: not now
            Hour(10f); yield return Wait(1f);
            Press(M["seal_box"] + Vector3.back * 0.9f)?.Invoke(); yield return Wait(0.6f);
            Log($"main: the seal by day taken={D.Has("seal")} (expected False); sentries out={MM.Sentries.FindAll(f => f.gameObject.activeSelf).Count} (expected 0)");
            yield return Shot("main_1_sello_de_dia");
            // the carter in the agora
            yield return Wait(0.5f);
            var c = MM.Carter; Log($"main: the carter there={c != null && c.gameObject.activeSelf}");
            Press(c.transform.position + c.transform.forward * 1.6f)?.Invoke();
            pl.SetFacing(c.transform.position - pl.transform.position); cam.SnapToTarget();
            yield return Wait(2f); yield return Shot("main_2_carro");
            for (float t = 0f; t < 20f && !D.Has("carter"); t += 0.5f) yield return Wait(0.5f);
            if (!D.Has("carter") && Gladiator.UI.ChoiceMenu.Instance != null && Gladiator.UI.ChoiceMenu.Instance.IsOpen)
            {
                Log("main: the carter's price: " + Gladiator.UI.ChoiceMenu.Instance.Describe());
                yield return Shot("main_2b_precio");
                Gladiator.UI.ChoiceMenu.Instance.ChooseLabel("PAGARLE"); yield return Wait(1f);
            }
            Log($"main: the cart={D.Has("carter")} (expected True); steps {MM.Count}/3");
            // the seal by night: seen standing at the porch, then taken
            Hour(23.5f); yield return Wait(1.2f);
            var s0 = MM.Sentries[0];
            ThebesDirector.Put(pl, s0.transform.position + s0.transform.forward * 6f); pl.SetFacing(-s0.transform.forward); cam.SnapToTarget();
            int a0 = ThebesAlarm.Instance != null ? ThebesAlarm.Instance.Alarms : 0;
            hud?.HideBanner(); hud?.Dialogue?.Hide();
            yield return Wait(0.4f); yield return Shot("main_3_centinelas");
            yield return Wait(2.5f);
            Log($"main: standing before the sentries: alarms {a0} -> {ThebesAlarm.Instance?.Alarms} (expected one more)");
            ThebesAlarm.Instance?.DebugEndQuiet(); ThebesAlarm.Instance?.Clear(); yield return Wait(1f);
            Press(M["seal_box"] + Vector3.back * 0.9f)?.Invoke(); yield return Wait(0.5f);
            cam.SnapToTarget(); yield return Shot("main_4_sello");
            Log($"main: the seal by night={D.Has("seal")} (expected True)");
            // the soldier at the One-Eye's
            Hour(15f);
            var opt = MM.Counter("inn_tuerto");
            Log($"main: the One-Eye's by day: {opt.Count} option, enabled={opt.Count > 0 && opt[0].Enabled} (expected False)");
            Hour(19.5f);
            opt = MM.Counter("inn_tuerto");
            Log($"main: the One-Eye's at dusk: '{(opt.Count > 0 ? opt[0].Label : "")}' enabled={opt.Count > 0 && opt[0].Enabled}");
            if (M.TryGetValue("inn_tuerto_door", out var td)) { ThebesDirector.Put(pl, td); cam.SnapToTarget(); }
            if (opt.Count > 0 && opt[0].Enabled) opt[0].OnChoose();
            yield return Wait(3f); yield return Shot("main_5_soldado");
            for (float t = 0f; t < 20f && !D.Has("guardchange"); t += 0.5f) yield return Wait(0.5f);
            Log($"main: the change of the guard={D.Has("guardchange")}; ready={MM.Ready}; purse {Chapter1Loot.Drachmas}");
            // the gate: by day, at dawn
            ThebesDirector.Hold = false;
            Hour(13f); ThebesDirector.Put(pl, M["electra_in"]); yield return Wait(1f);
            Log($"main: the gate at noon: E says '{hud?.PromptOverride}'");
            Hour(6f); yield return Wait(1f);
            Log($"main: the gate at dawn: E says '{hud?.PromptOverride}'");
            ThebesDirector.Hold = true;
            yield return Shot("main_6_puerta");
            var items = new List<KeyValuePair<string, string>>(); MM.Quests(items);
            Log($"main: the mission: {string.Join(" | ", items.ConvertAll(k => k.Key))}");
            D.Act("exit"); yield return Wait(4.5f);
            yield return Shot("main_7_salida");
            Log($"main: left={D.Has("left")}");
        }

        /// <summary>"-ch2uses": the player's E about Thebes: a bench, a fountain, the altar, a camp fire. At each: what
        /// E says, whether he does it (the activity, where the body is), its picture, the health back, then E again gets
        /// him up and he stands free.</summary>
        /// <summary>Where the body's joints are, over the ground under the fighter and along / across its facing.</summary>
        static string BodyAt(Fighter f)
        {
            var po = f.GetComponentInChildren<Gladiator.Character.HumanoidPoser>();
            if (po == null || po.Rig == null) return "-";
            var B = po.Rig.Bones; Vector3 o = f.transform.position, fw = f.transform.forward, rt = f.transform.right;
            string J(string n, int i) { Vector3 d = B[i].position - o; return $"{n}({Vector3.Dot(d, rt):0.00},{d.y:0.00},{Vector3.Dot(d, fw):0.00})"; }
            return J("hips", 0) + " " + J("head", 6) + " " + J("lhand", 13) + " " + J("lknee", 23) + " " + J("lfoot", 24) + " " + J("rfoot", 28) + " " + J("lelbow", 12);
        }

        /// <summary>"-ch2shows": the slave market in the agora (the slaves in their pen, one on the stone, the dealer) and the
        /// theatre (the two fighters at it with wooden swords, the bouts, the people seated watching), with pictures.</summary>
        IEnumerator ShowsRun()
        {
            var M = ThebesCity.Marks;
            foreach (var f in new[] { "rope", "tavern", "q_gate" }) D.DebugFact(f);
            Wt.Watching = false;
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false;
            Thebes.Day = 1; Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f;
            var MM = ThebesMain.Instance;
            Log($"shows: works {string.Join("; ", ThebesCity.Sites.ConvertAll(v => $"({v.x:0},{v.y:0}) yaw {v.z:0} in {ThebesDirector.Region(ThebesGen.At(v.x, v.y, 0f))}"))}; theatre={ThebesCity.HasTheater} seats {ThebesCity.TheaterSeats.Count}; slaves={ThebesCity.HasSlaves}{(ThebesCity.HasTheater && ThebesCity.HasSlaves ? "" : " FAIL")}");
            if (ThebesCity.HasSlaves)
            {
                var pc = ThebesCity.SlavePen; Vector3 c = ThebesGen.At(pc.x, pc.y, 0f);
                var q = Quaternion.Euler(0f, pc.z, 0f); Vector3 fw = q * Vector3.forward, rt = q * Vector3.right;
                ThebesDirector.Put(pl, c + fw * 9f + Vector3.up * 0.3f); pl.SetFacing(-fw);
                yield return Wait(14f);
                int inside = 0, onStone = 0, sat = 0, others = 0;
                var block = M["slave_block"];
                foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None))
                {
                    if (f.gameObject.activeInHierarchy && f != pl && f.DisplayName != "Esclavo" && f.DisplayName != "Esclava")
                    { var o2 = Quaternion.Inverse(q) * (f.transform.position - c); if (Mathf.Abs(o2.x) < ThebesCity.SlavePenHalf.x && Mathf.Abs(o2.z) < ThebesCity.SlavePenHalf.y) { others++; Log($"shows: in the pen and not a slave: {f.DisplayName}"); } }
                    if (!f.gameObject.activeInHierarchy || (f.DisplayName != "Esclavo" && f.DisplayName != "Esclava")) continue;
                    var o = Quaternion.Inverse(q) * (f.transform.position - c);
                    if (Mathf.Abs(o.x) < ThebesCity.SlavePenHalf.x + 0.5f && Mathf.Abs(o.z) < ThebesCity.SlavePenHalf.y + 0.5f) inside++;
                    Vector3 bd = f.transform.position - block; bd.y = 0f; if (bd.magnitude < 0.8f) onStone++;
                    if (f.InActivity) sat++;
                }
                Log($"shows: slaves {MM.Slaves}, shown {MM.SlavesShown}, inside the pen {inside}, on the stone {onStone}, sitting {sat}; others in it {others}{(inside != MM.SlavesShown || MM.SlavesShown == 0 || others > 0 ? " FAIL" : "")}");
                yield return View("esclavos_a", c + fw * 8f + rt * 5f + Vector3.up * 3.5f, c + Vector3.up * 0.8f, 11f);
                yield return View("esclavos_b", c - rt * 8f + fw * 2f + Vector3.up * 2.2f, c + Vector3.up * 1f, 11f);
            }
            if (ThebesCity.HasTheater)
            {
                Vector3 tc = M["theater"]; Vector3 back = ThebesCity.Faces["theater"]; back.y = 0f; back.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, back);
                ThebesDirector.Put(pl, tc + back * 13f + side * 4f + Vector3.up * 3f);
                yield return Wait(6f);
                int b0 = MM.Blows;
                yield return View("teatro_a", tc + back * 11f + Vector3.up * 5.5f, tc + Vector3.up * 0.8f, 11f);
                yield return View("teatro_c", tc - back * 9f + side * 9f + Vector3.up * 6f, tc + back * 3f, 11f);
                yield return Wait(10f);
                yield return View("teatro_b", tc + side * 3.2f + back * 0.6f + Vector3.up * 1.7f, tc + Vector3.up * 1f, 11f);
                yield return Wait(30f);
                Log($"shows: the theatre: watchers {MM.Watchers}, seated {MM.WatchersSeated}; blows {MM.Blows - b0} in 40 s, bouts {MM.Bouts}{(MM.WatchersSeated == 0 || MM.Blows - b0 < 5 ? " FAIL" : "")}");
                foreach (var f in MM.ShowFighters) Log($"shows: {f.DisplayName} at {(f.transform.position - tc).magnitude:0.0} m from the middle, state {f.State}, weapon {(f.CurrentWeapon != null ? f.CurrentWeapon.name : "-")}");
                yield return Wait(4f);
                yield return View("teatro_d", tc + back * 7f + side * 2f + Vector3.up * 2.4f, tc + Vector3.up * 1f, 11f);
            }
        }

        IEnumerator UsesRun()
        {
            var M = ThebesCity.Marks;
            foreach (var f in new[] { "rope", "tavern", "q_gate" }) D.DebugFact(f);
            Wt.Watching = false;
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false;
            Thebes.Day = 1; Thebes.Hour = 10f; DayNightCycle.ForcedHour = 10f;
            var crowd = ThebesCrowd.Instance;
            for (float t = 0f; t < 20f && (crowd == null || crowd.Spots == 0); t += 0.5f) { yield return Wait(0.5f); crowd = ThebesCrowd.Instance; }
            Log($"uses: places {crowd?.Spots}, camp fires {ThebesCity.Fires.Count}");
            var tries = new List<(string name, Vector3 near, float hour)>();
            if (crowd != null && crowd.NearestSeat(ThebesGen.At(745f, 800f, 0f), out var s0, out var sf0)) tries.Add(("banco", s0 - sf0 * 0.9f, 10f));
            if (crowd != null && crowd.NearestDrink(ThebesGen.At(745f, 800f, 0f), out var d0, out var df0)) tries.Add(("fuente", d0 - df0 * 0.6f, 11f));
            if (M.TryGetValue("altar", out var al)) { var af = ThebesCity.Faces.TryGetValue("altar", out var ff) ? ff : Vector3.right; af.y = 0f; tries.Add(("altar", al - af.normalized * 1.2f, 12f)); }
            Vector3 wc = ThebesGen.At(62f, 1051f, 0f); Vector3 bestF = Vector3.zero; float bfd = float.MaxValue;
            foreach (var fc in ThebesCity.Fires) { float d = (fc - wc).sqrMagnitude; if (d < bfd) { bfd = d; bestF = fc; } }
            if (bfd < float.MaxValue) tries.Add(("fuego", bestF + Vector3.right * 2f, 21.5f));
            // a wall: the first place near the agora where one standing finds one to lean on
            Vector3 wallP = Vector3.zero, wallF = Vector3.zero; bool wallGot = false;
            var wallFrom = new List<Vector3>();
            foreach (var mk in new[] { "carpenter", "armorer", "market", "jail", "tavern_door" }) if (M.TryGetValue(mk, out var mv)) wallFrom.Add(mv);
            foreach (var w0 in wallFrom)
            for (int r = 2; r < 24 && !wallGot; r += 1)
                for (int a = 0; a < 36 && !wallGot; a++)
                {
                    float ang = a * 10f * Mathf.Deg2Rad;
                    Vector3 q = ThebesGen.At(ThebesGen.PX(w0.x) + Mathf.Cos(ang) * r, ThebesGen.PY(w0.z) + Mathf.Sin(ang) * r, 0f);
                    if (ThebesCity.InTavern(q)) continue;
                    foreach (var fdir in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                        if (ThebesUses.WallAt(q, fdir, out var wa, out var wn) && !Physics.CheckCapsule(wa + Vector3.up * 0.5f, wa + Vector3.up * 1.5f, 0.2f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) { wallP = wa + wn * 0.3f; wallF = -wn; wallGot = true; break; }
                }
            Log($"uses: walls turned down: {string.Join(",", ThebesUses.WallWhy)}; hit: {string.Join("; ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(ThebesUses.HitNames, kv => kv.Value), 12), kv => kv.Key + " x" + kv.Value))}");
            { int lm = Ragdoll.GroundMask; string ls = ""; for (int i = 0; i < 32; i++) if ((lm & (1 << i)) != 0) ls += i + " "; Log("uses: ground mask layers " + ls); }
            Log($"uses: a wall to lean on by the workshops: {wallGot} at ({ThebesGen.PX(wallP.x):0},{ThebesGen.PY(wallP.z):0})");
            if (wallGot) tries.Add(("pared", wallP, 16f));
            foreach (var (name, near, hour) in tries)
            {
                Thebes.Hour = hour; DayNightCycle.ForcedHour = hour;
                ThebesDirector.Put(pl, near + Vector3.up * 0.2f);
                if (name == "pared") pl.SetFacing(wallF);
                yield return Wait(1.2f);
                ThebesUses.Still = 1f;
                pl.Health.TakeDamage(pl.Health.Max * 0.5f);
                float h0 = pl.Health.Current;
                Vector3 p = pl.transform.position;
                string want = null; System.Action act = null;
                ThebesUses.Offer(pl, null, p, ref want, ref act);
                Log($"uses: {name}: E says '{want}'");
                if (act == null) { Log($"uses: {name}: FAIL nothing to do there"); continue; }
                act();
                yield return Wait(4f);
                Vector3 bp = pl.transform.position;
                Log($"uses: {name} body: " + BodyAt(pl));
                Log($"uses: {name}: doing {ThebesUses.Doing}, activity {pl.InActivity} kind {pl.ActivityKind} ({Fighter.ActivityNames[pl.ActivityKind]}), on it {pl.OnFurniture}, moved {(bp - p).magnitude:0.0} m");
                Vector3 fw = pl.transform.forward, rt = pl.transform.right;
                yield return View("uso_" + name, bp + fw * 2.6f + rt * 1.6f + Vector3.up * 1.5f, bp + Vector3.up * 0.7f, hour);
                yield return View("uso_" + name + "_b", bp - fw * 1.8f + rt * 2.4f + Vector3.up * 1.9f, bp + Vector3.up * 0.7f, hour);
                yield return Wait(6f);
                Log($"uses: {name}: health {h0:0} -> {pl.Health.Current:0} of {pl.Health.Max:0}");
                want = null; act = null; ThebesUses.Offer(pl, null, pl.transform.position, ref want, ref act);
                Log($"uses: {name}: now E says '{want}'");
                act?.Invoke();
                yield return Wait(2.5f);
                Log($"uses: {name}: up={!pl.InActivity} doing {ThebesUses.Doing} controller {pl.Controller.enabled} stands {(pl.transform.position - bp).magnitude:0.0} m from where it sat{(ThebesUses.Doing != ThebesUses.Kind.None || pl.InActivity ? " FAIL" : "")}");
                pl.Health.Heal(999f);
            }
            Log($"uses: {ThebesUses.Uses} done of {tries.Count}{(ThebesUses.Uses != tries.Count ? " FAIL" : "")}");
            // resting on the ground (the action wheel's DESCANSAR), on the agora's paving
            {
                Thebes.Hour = 15f; DayNightCycle.ForcedHour = 15f;
                Vector3 rp = ThebesGen.At(745f, 812f, 0f);
                ThebesDirector.Put(pl, rp + Vector3.up * 0.2f); yield return Wait(1.2f);
                bool ok = pl.TryActivity(Fighter.ActRest);
                yield return Wait(4f);
                Vector3 bp = pl.transform.position, fw = pl.transform.forward, rt = pl.transform.right;
                Log($"uses: rest: started {ok} activity {pl.InActivity} kind {Fighter.ActivityNames[pl.ActivityKind]}{(ok && pl.ActivityKind == Fighter.ActRest ? "" : " FAIL")}");
                Log("uses: rest body: " + BodyAt(pl));
                yield return View("uso_descansar", bp + fw * 2.8f + rt * 1.4f + Vector3.up * 1.2f, bp + Vector3.up * 0.3f, 15f);
                yield return View("uso_descansar_b", bp + rt * 2.6f + Vector3.up * 1.0f, bp + Vector3.up * 0.3f + fw * 0.2f, 15f);
                yield return Wait(5f);
                yield return View("uso_descansar_c", bp + rt * 2.6f + Vector3.up * 1.0f, bp + Vector3.up * 0.3f + fw * 0.2f, 15f);
                pl.StopActivity(); yield return Wait(2.5f);
                Log($"uses: rest: up={!pl.InActivity}{(pl.InActivity ? " FAIL" : "")}");
            }
            // the townsfolk: leaning on the walls as one goes about the streets (by day)
            {
                Thebes.Hour = 10.5f; DayNightCycle.ForcedHour = 10.5f;
                int l0 = crowd.Leaned;
                Fighter seen = null;
                foreach (var mk in new[] { "carpenter", "armorer", "market", "jail", "tavern_door", "agora" })
                {
                    if (!M.TryGetValue(mk, out var mp)) continue;
                    ThebesDirector.Put(pl, mp + Vector3.up * 0.2f);
                    for (int t = 0; t < 12; t++)
                    {
                        yield return Wait(2f);
                        foreach (var f in Fighter.All) if (f != null && f != pl && f.gameObject.activeInHierarchy && f.InActivity && f.ActivityKind == Fighter.ActLean && !f.ActivityLeaving) { seen = f; break; }
                        if (seen != null) break;
                    }
                    Log($"uses: townsfolk by {mk}: walls found so far {crowd.LeanSpots}, leaning {crowd.Leaned - l0}; picked {crowd.LeanPicked} none-in-sight {crowd.LeanNone} gave up {crowd.LeanGaveUp} refused {crowd.LeanRefused}; heroes doing {crowd.DoingNow}");
                    if (seen != null) break;
                }
                Log($"uses: townsfolk leaning: {crowd.Leaned - l0}{(seen == null ? " FAIL none" : "")}");
                if (seen != null)
                {
                    yield return Wait(2f);
                    Vector3 sp = seen.transform.position, sf = seen.transform.forward, sr = seen.transform.right;
                    Log($"uses: {seen.DisplayName} leaning body: " + BodyAt(seen));
                    yield return View("gente_pared", sp + sf * 3.2f + sr * 1.8f + Vector3.up * 1.6f, sp + Vector3.up * 1f, 10.5f);
                }
            }
            // the outskirts: at night two by each camp fire warming their hands; at midday half the workers resting
            {
                var MM = ThebesMain.Instance;
                Log($"uses: the fire folk: {MM.FireFolk}");
                Thebes.Hour = 22f; DayNightCycle.ForcedHour = 22f;
                ThebesDirector.Put(pl, bestF + Vector3.right * 6f + Vector3.up * 0.3f);
                yield return Wait(4f);
                Log($"uses: warming at night by the woodcutters' fire: {MM.Warming}{(MM.Warming == 0 ? " FAIL" : "")}");
                yield return View("gente_fuego", bestF + new Vector3(4f, 2.6f, 3f), bestF + Vector3.up * 0.6f, 22f);
                Thebes.Hour = 13f; DayNightCycle.ForcedHour = 13f;
                ThebesDirector.Put(pl, M["q_work0"] + Vector3.right * 6f + Vector3.up * 0.3f);
                yield return Wait(6f);
                Log($"uses: resting at midday by the quarry: {MM.Napping}{(MM.Napping == 0 ? " FAIL" : "")}, warming {MM.Warming} (expected 0)");
                Fighter nap = MM.Napper;
                if (nap != null) { var np = nap.transform.position; var nf = nap.transform.forward; Log($"uses: {nap.DisplayName} resting body: " + BodyAt(nap)); yield return View("gente_siesta", np + nf * 3f + nap.transform.right * 2f + Vector3.up * 1.6f, np + Vector3.up * 0.3f, 13f); }
                Thebes.Hour = 15.5f; DayNightCycle.ForcedHour = 15.5f;
                yield return Wait(6f);
                Log($"uses: after midday: resting {MM.Napping} (expected 0)");
            }
        }

        /// <summary>"-ch2carts": the two new works (where they went, their builders), then each cart: its way, whether it
        /// runs into a house, who drives it, what it carries, a picture of it on its way.</summary>
        IEnumerator CartsRun()
        {
            var M = ThebesCity.Marks;
            foreach (var f in new[] { "rope", "tavern", "q_gate" }) D.DebugFact(f);
            Wt.Watching = false;
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false;
            Thebes.Day = 1; Thebes.Hour = 10f; DayNightCycle.ForcedHour = 10f;
            Log($"carts: the works and the theatre {ThebesCity.Sites.Count} (expected 3): {string.Join("; ", ThebesCity.Sites.ConvertAll(v => $"({v.x:0},{v.y:0}) yaw {v.z:0} in {ThebesDirector.Region(ThebesGen.At(v.x, v.y, 0f))}"))}");
            for (int i = 0; i < Mathf.Min(2, ThebesCity.Sites.Count); i++)   // (the third is the theatre)
            {
                var v = ThebesCity.Sites[i]; var q = Quaternion.Euler(0f, v.z, 0f);
                var fr = q * new Vector3(0f, 0f, 1f); var sd = q * new Vector3(1f, 0f, 0f);
                Vector3 c = ThebesGen.At(v.x, v.y, 0f);
                ThebesDirector.Put(pl, M["site" + i]); yield return Wait(2f);
                int shown = 0; foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (f.gameObject.activeInHierarchy && f.DisplayName != null && (f.DisplayName == "Cantero" || f.DisplayName == "Escultor" || f.DisplayName == "Albañil" || f.DisplayName == "Ladrillero" || f.DisplayName == "Peon de obra") && (f.transform.position - c).magnitude < 25f) shown++;
                Log($"carts: work {i}: builders there {shown}");
                ThebesDirector.Put(pl, c + fr * 30f + Vector3.up); yield return Wait(1f);
                yield return View("obra" + i + "_a", c + fr * 22f + sd * 12f + Vector3.up * 11f, c + Vector3.up * 1.5f, 10f);
                yield return View("obra" + i + "_b", c - fr * 20f - sd * 14f + Vector3.up * 9f, c + Vector3.up * 1.5f, 10f);
            }
            var T = ThebesTraffic.Instance;
            for (float t = 0f; t < 40f && (T == null || !T.Ready || T.Carts.Count == 0); t += 0.5f) yield return Wait(0.5f);
            yield return Wait(3f);
            Log($"carts: {T.Carts.Count} (expected 6); started={T.Started} tavern={D.Has("tavern")} night={Thebes.Night} hour={Thebes.Hour:0.0}");
            var half = new Vector3(0.7f, 0.6f, 0.7f);
            foreach (var c in T.Carts)
            {
                int hit = 0; string where = "";
                for (int i = 1; i < c.Path.Count; i++)
                {
                    float len = (c.Path[i] - c.Path[i - 1]).magnitude;
                    for (float s = 0f; s < len; s += 1f)
                    {
                        Vector3 p = Vector3.Lerp(c.Path[i - 1], c.Path[i], s / len);
                        float h = ThebesGen.HeightAt(p.x, p.z);
                        { var hs = Physics.OverlapBox(new Vector3(p.x, h + 1.4f, p.z), half, Quaternion.identity, Ragdoll.GroundMask & ~(1 << 2), QueryTriggerInteraction.Ignore); if (hs.Length > 0) { hit++; if (where.Length < 200) where += $" ({ThebesGen.PX(p.x):0},{ThebesGen.PY(p.z):0}) {hs[0].name}/{hs[0].transform.parent?.name};"; } }
                    }
                }
                Log($"carts: {c.Name} carrying '{c.Load}', {c.Length:0} m by {string.Join(" > ", c.StopNames)}; a round {c.Cycle / 60f:0} min; {hit} metres through something{where}; driver={(c.Driver != null)}, riders {c.Riders.Count}");
            }
            // the bays: where each unloads, how long it stands there; a picture of each with its cart in it
            foreach (var c in T.Carts)
                Log($"carts: {c.Name}: {(c.HasBay ? $"bay '{c.BayName}' at ({c.Bay.x:0},{c.Bay.y:0}) in {ThebesDirector.Region(ThebesGen.At(c.Bay.x, c.Bay.y, 0f))}, stands {ThebesTraffic.BayStand(c):0} s, back out to {c.StopNames[0]}" : "FAIL no bay")}");
            float FlatD(Vector3 d) { d.y = 0f; return d.magnitude; }
            foreach (var c in T.Carts)
            {
                if (!c.HasBay) continue;
                Vector3 bw = ThebesGen.At(c.Bay.x, c.Bay.y, 0f);
                ThebesDirector.Put(pl, ThebesGen.At(c.Bay.x - c.BayAxis.x * 14f, c.Bay.y - c.BayAxis.y * 14f, 0.3f));
                T.DebugAtBay(c, 40f);
                for (float t = 0f; t < 15f && (c.Root == null || !c.Root.gameObject.activeSelf); t += 0.5f) yield return Wait(0.5f);
                yield return Wait(1.5f);
                var rp = c.Root.position;
                Log($"carts: {c.Name} in its bay: {FlatD(rp - bw):0.0} m from its middle, standing={c.Where != ""} ('{c.Where}'), speed {c.Speed:0.0}");
                Vector3 fwb = new Vector3(c.BayAxis.x, 0f, -c.BayAxis.y), rtb = new Vector3(fwb.z, 0f, -fwb.x);
                yield return View("bahia_" + c.Name, bw - fwb * 4f - rtb * 5f + Vector3.up * 11f, bw + Vector3.up * 0.8f, 10f);
                // then it leaves: a while later it is on its way out
                T.DebugAtBay(c, ThebesTraffic.BayStand(c) + 6f);
                yield return Wait(1.5f);
                Log($"carts: {c.Name} after its stand: {FlatD(c.Root.position - bw):0.0} m from the bay, moving={c.Speed > 0.5f}");
            }
            // two hours of play: how often two moving carts come within 2.2 m of each other (their middles), down the middle of
            // the streets and each on its side
            {
                int mid = 0, lanes = 0, narrow = 0, movingSamples = 0;
                var where = new Dictionary<string, int>();
                for (float t = 0f; t < 7200f; t += 1f)
                    for (int i = 0; i < T.Carts.Count; i++)
                    {
                        var a0 = T.Sample(T.Carts[i], t, false, out bool ma); var a1 = T.Sample(T.Carts[i], t, true, out _);
                        if (ma) { movingSamples++; if ((a1 - a0).sqrMagnitude < 0.3f) narrow++; }
                        for (int j = i + 1; j < T.Carts.Count; j++)
                        {
                            var b0 = T.Sample(T.Carts[j], t, false, out bool mb); var b1 = T.Sample(T.Carts[j], t, true, out _);
                            if (!ma && !mb) continue;
                            if (Vector2.Distance(new Vector2(a0.x, a0.z), new Vector2(b0.x, b0.z)) < 2.2f) mid++;
                            if (Vector2.Distance(new Vector2(a1.x, a1.z), new Vector2(b1.x, b1.z)) < 2.2f) { lanes++; string key = $"({Mathf.Round(ThebesGen.PX(a1.x) / 10f) * 10f:0},{Mathf.Round(ThebesGen.PY(a1.z) / 10f) * 10f:0}) {T.Carts[i].Name}{(ma ? "" : " quieto")}/{T.Carts[j].Name}{(mb ? "" : " quieto")}"; where[key] = where.TryGetValue(key, out var wc) ? wc + 1 : 1; }
                        }
                    }
                Log($"carts: in two hours, seconds with two carts closer than 2.2 m: down the middle {mid}, each on its side {lanes}; moving where the street left no room for a side {100f * narrow / Mathf.Max(1, movingSamples):0}% of the time; most at: {string.Join("; ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(where, kv => kv.Value), 8), kv => kv.Key + " " + kv.Value))}");
            }
            // each one on its way: the player near it, a picture from its side
            foreach (var c in T.Carts)
            {
                { var wv = ThebesTraffic.Where(c); ThebesDirector.Put(pl, ThebesGen.At(ThebesGen.PX(wv.x) + 12f, ThebesGen.PY(wv.z), 0.3f)); }
                for (float t = 0f; t < 20f && (c.Root == null || !c.Root.gameObject.activeSelf); t += 0.5f) yield return Wait(0.5f);
                yield return Wait(1f);
                if (c.Root == null || !c.Root.gameObject.activeSelf) { var wv = ThebesTraffic.Where(c); Log($"carts: FAIL {c.Name} not shown near it (where ({ThebesGen.PX(wv.x):0},{ThebesGen.PY(wv.z):0}), the player at ({ThebesGen.PX(pl.transform.position.x):0},{ThebesGen.PY(pl.transform.position.z):0}) y {pl.transform.position.y:0.0}; traffic on={T.isActiveAndEnabled}; time {Time.timeScale})"); continue; }
                bool drv = c.Driver != null && c.Driver.gameObject.activeInHierarchy;
                Log($"carts: {c.Name} at ({ThebesGen.PX(c.Root.position.x):0},{ThebesGen.PY(c.Root.position.z):0}) {(c.Where != "" ? "at " + c.Where : "on its way")}, speed {c.Speed:0.0}; the driver seen={drv}, riders seen {c.Riders.FindAll(r => r.f != null && r.f.gameObject.activeInHierarchy).Count}");
                // the camera kept at its side as it goes
                cam.enabled = false;
                { var hd = FindAnyObjectByType<GameHUD>(); if (hd != null) { hd.HideBanner(); hd.ShowMessage("", 0.01f); } }
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    Vector3 p = c.Root.position;
                    cam.transform.position = p + c.Root.right * 5.5f + c.Root.forward * 2.5f + Vector3.up * 2.6f;
                    cam.transform.rotation = Quaternion.LookRotation(p + Vector3.up * 1.1f - cam.transform.position);
                    yield return null;
                }
                yield return Shot("carro_" + c.Name);
                // and from above, behind it: its side of the street
                for (float t = 0f; t < 0.6f; t += Time.deltaTime)
                {
                    Vector3 p = c.Root.position;
                    cam.transform.position = p - c.Root.forward * 9f + Vector3.up * 9f;
                    cam.transform.rotation = Quaternion.LookRotation(p + c.Root.forward * 4f - cam.transform.position);
                    yield return null;
                }
                { var rp = c.Root.position; var hs = Physics.OverlapBox(rp + Vector3.up * 1.5f, new Vector3(0.95f, 1.2f, 2.2f), c.Root.rotation, ~0, QueryTriggerInteraction.Ignore); var names = new List<string>(); foreach (var h in hs) if (!h.transform.root.name.StartsWith("Cart_") && h.GetComponentInParent<Fighter>() == null) names.Add(h.name + "/" + LayerMask.LayerToName(h.gameObject.layer) + " " + h.bounds.size.ToString("0.0"));
                  Log($"carts: {c.Name} keeps {c.Lane:0.00} m to the right of its way's middle, at ({ThebesGen.PX(rp.x):0},{ThebesGen.PY(rp.z):0}) y {rp.y - ThebesGen.HeightAt(rp.x, rp.z):0.0} over the land; in it: {string.Join(", ", names)}"); }
                yield return Shot("carril_" + c.Name);
                cam.enabled = true;
            }
        }

        /// <summary>"-ch2outskirts": a walk round the outskirts (each place reached on its ground, its people at work), the
        /// pictures of each, then the tomb: its robbers, the larnax, the stele.</summary>
        IEnumerator OutskirtsRun()
        {
            var M = ThebesCity.Marks; var MM = ThebesMain.Instance;
            foreach (var f in new[] { "rope", "tavern", "q_gate" }) D.DebugFact(f);
            Wt.Watching = false;
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false;
            void Hour(int d, float h) { Thebes.Day = d; Thebes.Hour = h; DayNightCycle.ForcedHour = h; }
            Vector3 A(float X, float Y, float up) => ThebesGen.At(X, Y, up);
            Hour(1, 10f);
            Log($"outskirts: the people {MM.OutWorkers}; quarry floor {ThebesCity.QuarryFloor:0.0}, tomb floor {ThebesCity.TholosFloor:0.0}");
            foreach (var id in new[] { "quarry", "citadel", "c_gate", "c_hearth", "tholos", "woodcut", "farm_ismenos", "farm_dirce", "farm_south", "farm_postern", "potters", "pc_pavilion", "pc_smith" })
            {
                if (!M.TryGetValue(id, out var at)) { Log($"FAIL outskirts: no mark {id}"); continue; }
                ThebesDirector.Hold = true; ThebesDirector.Put(pl, at); yield return Wait(1.5f);
                Log($"outskirts: {id}: the player {pl.transform.position.y - at.y:+0.00;-0.00} m off the mark, grounded={pl.IsGrounded}; place '{ThebesDirector.Region(pl.transform.position)}'; people shown {MM.OutWorkersShown}");
            }
            // the pictures (the player out of the way, near enough for the people to show)
            IEnumerator Pic(string name, Vector3 near, Vector3 eye, Vector3 look, float hour = 11f) { ThebesDirector.Put(pl, near + Vector3.down * 0f); yield return Wait(1f); yield return View(name, eye, look, hour); }
            yield return Pic("out_01_campamento", M["pc_pavilion"], A(275f, 985f, 55f), A(140f, 845f, 0f));
            yield return Pic("out_02_pabellon", M["pc_pavilion"], A(98f, 876f, 4.5f), A(72f, 868f, 2f));
            yield return Pic("out_03_caballos", M["pc_pavilion"], A(222f, 818f, 4f), A(220f, 798f, 1f));
            yield return Pic("out_04_campamento_noche", M["pc_pavilion"], A(200f, 900f, 22f), A(130f, 850f, 0f), 22.5f);
            yield return Pic("out_05_cantera", M["quarry"], A(565f, 1412f, 22f), A(565f, 1488f, 6f));
            yield return Pic("out_06_cantera_grua", M["quarry"], A(560f, 1450f, 3f), A(578f, 1474f, 5f));
            yield return Pic("out_07_ciudadela", M["citadel"], A(165f, 470f, 45f), A(55f, 428f, 8f));
            yield return Pic("out_08_puerta_leones", M["c_gate"], A(118f, 432f, 3.5f), A(98f, 430f, 4.5f));
            yield return Pic("out_09_circulo", M["citadel"], A(88f, 456f, 8f), A(72f, 442f, 0f));
            yield return Pic("out_10_palacio", M["citadel"], A(66f, 404f, 9f), A(40f, 422f, 0f));
            yield return Pic("out_11_tesoro", M["tholos_door"], A(82f, 512f, 6f), A(38f, 506f, 5f));
            { var t = M["tholos"]; yield return Pic("out_12_tesoro_dentro", t, t + new Vector3(5f, 1.8f, 0.5f), t + new Vector3(-6f, 2.5f, 0f), 14f); }
            yield return Pic("out_13_lenadores", M["woodcut"], A(70f, 1085f, 18f), A(25f, 1055f, 0f));
            yield return Pic("out_14_lenadores_cerca", M["woodcut"], A(38f, 1068f, 3f), A(20f, 1052f, 1f));
            yield return Pic("out_15_granja", M["farm_ismenos"], A(1295f, 735f, 25f), A(1335f, 770f, 0f));
            yield return Pic("out_16_granja_sur", M["farm_south"], A(780f, 1280f, 22f), A(815f, 1320f, 0f));
            yield return Pic("out_17_arrabal", M["pc_pavilion"], A(790f, 455f, 25f), A(735f, 500f, 0f));
            yield return Pic("out_18_tumbas", M["pc_pavilion"], A(765f, 1255f, 10f), A(730f, 1220f, 0f));
            yield return Pic("out_19_alfareros", M["potters"], A(1252f, 878f, 8f), A(1228f, 895f, 0f));
            // the tomb: the robbers come out at the one who nears it; down, the larnax opens
            ThebesDirector.Hold = false; Hour(1, 11f);
            ThebesDirector.Put(pl, M["tholos_door"]); yield return Wait(2f);
            Log($"outskirts: the robbers {MM.Robbers.Count} (expected 3)");
            var ch = M["tholos_chest"];
            { string want = null; System.Action act = null; ThebesDirector.Put(pl, ch); yield return Wait(0.6f); MM.Offer(pl.transform.position, ref want, ref act); Log($"outskirts: at the larnax with the robbers up: E says '{want}'"); act?.Invoke(); yield return Wait(0.5f); Log($"outskirts: found={D.Has("tholos_found")} (expected False)"); }
            foreach (var r in MM.Robbers) if (r != null) r.Health.TakeDamage(r.Health.Max * 10f);
            for (float t = 0f; t < 6f && !D.Has("robbers_done"); t += 0.5f) yield return Wait(0.5f);
            Log($"outskirts: the robbers done={D.Has("robbers_done")}");
            int p0 = Chapter1Loot.Drachmas;
            { string want = null; System.Action act = null; ThebesDirector.Put(pl, ch); yield return Wait(0.6f); MM.Offer(pl.transform.position, ref want, ref act); Log($"outskirts: at the larnax: E says '{want}'"); act?.Invoke(); }
            for (float t = 0f; t < 12f && !D.Has("tholos_found"); t += 0.5f) yield return Wait(0.5f);
            Log($"outskirts: the gold found={D.Has("tholos_found")}, purse {p0} -> {Chapter1Loot.Drachmas}");
            yield return Wait(1f);
            { string want = null; System.Action act = null; ThebesDirector.Put(pl, M["c_stele"]); yield return Wait(0.6f); MM.Offer(pl.transform.position, ref want, ref act); Log($"outskirts: at the stele: E says '{want}'"); }
            yield return Wait(1f);
        }

        /// <summary>"-ch2past -ch2way boat": chapter I heard of in Thebes. Damon at half price (the village rebuilt), Kleandros's
        /// men at the One-Eye's (the guard change for nothing), Atagino paying more (the Persians' side) and Kleandros's men
        /// gone then.</summary>
        IEnumerator PastRun()
        {
            var MM = ThebesMain.Instance; var CM = Gladiator.UI.ChoiceMenu.Ensure();
            ThebesDirector.Hold = true;
            foreach (var f in new[] { "rope", "tavern", "q_gate", "ch1_village", "ch1_kleandros" }) D.DebugFact(f);
            Wt.Mode = ThebesWatch.GroupMode.Tavern; Wt.SeatGroup(); Wt.Watching = false;
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false;
            void Hour(int d, float h) { Thebes.Day = d; Thebes.Hour = h; DayNightCycle.ForcedHour = h; }
            IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += 0.5f) yield return Wait(0.5f); }
            System.Action At(Vector3 p, Vector3 face) { ThebesDirector.Put(pl, p); pl.SetFacing(face); string want = null; System.Action act = null; MM.Offer(p, ref want, ref act); Log($"past: E says '{want}'"); return act; }
            Chapter1Loot.Drachmas = 15;
            Hour(1, 10f); yield return Wait(1.5f);
            var c = MM.Carter;
            Log($"past: carter {ThebesMain.CarterName} there={c.gameObject.activeSelf}");
            At(c.transform.position + c.transform.forward * 1.6f, -c.transform.forward)?.Invoke(); cam.SnapToTarget();
            yield return Until(() => CM.IsOpen, 15f);
            Log("past: " + CM.Describe()); yield return Shot("past_1_damon");
            CM.ChooseLabel("PAGARLE"); yield return Wait(1f);
            Log($"past: the cart={D.Has("carter")} purse {Chapter1Loot.Drachmas} (expected 5)");
            var M = ThebesCity.Marks;
            Hour(1, 20f); yield return Wait(1.5f);
            var me = MM.Mercs.Count > 0 ? MM.Mercs[0] : null;
            Log($"past: at the One-Eye's door: {MM.Mercs.Count} mercenaries shown={me != null && me.gameObject.activeSelf}; the soldier shown={MM.Soldier?.gameObject.activeSelf} sitting={MM.Soldier?.InActivity}");
            if (M.TryGetValue("inn_tuerto_in", out var tin)) { ThebesDirector.Put(pl, tin); pl.SetFacing(MM.Soldier.transform.position - tin); cam.SnapToTarget(); yield return Wait(1f); yield return Shot("past_2_soldado"); }
            var k = At(me.transform.position + me.transform.forward * 1.4f, -me.transform.forward); cam.SnapToTarget(); yield return Wait(0.5f);
            yield return Shot("past_3_mercenarios");
            k?.Invoke();
            yield return Until(() => D.Has("guardchange"), 20f);
            yield return Wait(1f);
            Log($"past: the guard change={D.Has("guardchange")}; the soldier shown={MM.Soldier?.gameObject.activeSelf} mercs shown={me.gameObject.activeSelf} (expected False False)");
            // the Persians' side: no Kleandros's men, Atagino pays more
            foreach (var f in new[] { "guardchange", "ch1_village" }) D.DebugForget(f);
            foreach (var f in new[] { "ch1_persians", "res_tablet_on" }) D.DebugFact(f);
            yield return Wait(1f);
            yield return Wait(1f);
            Log($"past: on the Persians' side: mercs shown={me.gameObject.activeSelf} (expected False); the soldier shown={MM.Soldier?.gameObject.activeSelf} (expected True)");
            Hour(1, 10f); yield return Wait(1f);
            var po = MM.Porter;
            At(po.transform.position + po.transform.forward * 1.6f, -po.transform.forward)?.Invoke();
            yield return Until(() => D.Has("at_met"), 15f); yield return Wait(15f);
            var ag = MM.Atagino;
            At(ag.transform.position + ag.transform.forward * 1.5f, -ag.transform.forward)?.Invoke(); yield return Wait(0.5f);
            Log("past: " + CM.Describe());
            CM.Close();
            yield return Wait(1f);
        }

        /// <summary>"-ch2atagino [refuse]": the porter's invitation, Atagino's offer, the two names sold (or refused), what
        /// changes (Hipias and Glauco gone, the seal, no ambush, Ismenias's work over) and Pantites's words at the gate.</summary>
        IEnumerator AtaginoRun()
        {
            var M = ThebesCity.Marks; var MM = ThebesMain.Instance; var CM = Gladiator.UI.ChoiceMenu.Ensure(); var hud = FindAnyObjectByType<GameHUD>();
            bool refuse = Arg("refuse");
            ThebesDirector.Hold = true;
            foreach (var f in new[] { "rope", "tavern", "q_gate", "res_tablet_on", "th_purse_on", "raid", "carter", "guardchange" }) D.DebugFact(f);
            Wt.Mode = ThebesWatch.GroupMode.Tavern; Wt.SeatGroup(); Wt.Watching = false;
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false;
            void Hour(int d, float h) { Thebes.Day = d; Thebes.Hour = h; DayNightCycle.ForcedHour = h; }
            IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += 0.5f) yield return Wait(0.5f); }
            System.Action At(Vector3 p, Vector3 face) { ThebesDirector.Put(pl, p); pl.SetFacing(face); string want = null; System.Action act = null; MM.Offer(p, ref want, ref act); Log($"atagino: E says '{want}'"); return act; }
            Chapter1Loot.Drachmas = 0;
            Hour(1, 10f); yield return Wait(1.5f);
            var po = MM.Porter;
            Log($"atagino: Hipias there={MM.Hipias?.gameObject.activeSelf}, Glauco there={MM.Glauco?.gameObject.activeSelf}, ambush due={MM.AmbushDue}");
            At(po.transform.position + po.transform.forward * 1.6f, -po.transform.forward)?.Invoke();
            yield return Until(() => D.Has("at_met"), 15f);
            yield return Wait(1f); cam.SnapToTarget(); yield return Shot("at_1_atagino");
            yield return Until(() => MM.Atagino.gameObject.activeSelf, 5f); yield return Wait(7f);
            Log($"atagino: met={D.Has("at_met")}; Atagino there={MM.Atagino.gameObject.activeSelf}");
            var ag = MM.Atagino;
            At(ag.transform.position + ag.transform.forward * 1.5f, -ag.transform.forward)?.Invoke(); yield return Wait(0.5f);
            Log("atagino: " + CM.Describe()); yield return Shot("at_2_oferta");
            if (refuse)
            {
                CM.ChooseLabel("NO SOY UN TRAIDOR"); yield return Until(() => D.Has("at_refused"), 15f); yield return Wait(1f);
                Log($"atagino: refused={D.Has("at_refused")}; Atagino there={ag.gameObject.activeSelf} (expected False); ambush due={MM.AmbushDue} (expected True)");
                At(po.transform.position + po.transform.forward * 1.6f, -po.transform.forward)?.Invoke(); yield return Wait(1f);
                Log($"atagino: the porter now: '{hud?.Dialogue?.Text}'");
                yield break;
            }
            CM.ChooseLabel("DARLE LOS NOMBRES"); yield return Until(() => D.Has("at_names"), 15f); yield return Wait(1.5f);
            yield return Shot("at_3_vendidos");
            Log($"atagino: names sold={D.Has("at_names")} seal={D.Has("seal")} purse {Chapter1Loot.Drachmas}; Hipias there={MM.Hipias?.gameObject.activeSelf} (expected False); ambush due={MM.AmbushDue} (expected False)");
            yield return Wait(3f);
            At(ag.transform.position + ag.transform.forward * 1.5f, -ag.transform.forward)?.Invoke(); yield return Wait(0.5f);
            Log("atagino: " + CM.Describe());
            CM.ChooseLabel("DARLE EL NOMBRE DEL LADRON"); yield return Until(() => D.Has("at_thief"), 15f); yield return Wait(1f);
            Log($"atagino: thief sold={D.Has("at_thief")} purse {Chapter1Loot.Drachmas}; Glauco there={MM.Glauco?.gameObject.activeSelf} (expected False)");
            // Ismenias has no more work
            var k = Wt.Keeper;
            At(k.transform.position + k.transform.forward * 1.4f, -k.transform.forward)?.Invoke(); yield return Wait(0.5f);
            Log($"atagino: Ismenias's work: menu open={CM.IsOpen} (expected False)");
            // the gate: no ambush, Pantites's words
            Hour(3, 6f); ThebesDirector.Put(pl, M["electra_in"]); yield return Wait(1f);
            Log($"atagino: ready={MM.Ready} ambush due={MM.AmbushDue}");
            D.Act(MM.AmbushDue ? "ambush" : "exit"); yield return Wait(2f);
            cam.SnapToTarget(); yield return Shot("at_4_pantites");
            yield return Until(() => D.Has("left"), 30f);
            Log($"atagino: left={D.Has("left")} ambush={D.Has("ambush_done")}");
            yield return Wait(4f);
        }

        /// <summary>"-ch2factions": Ismenias's three jobs (the tablet, the Phocian, the fodder) and Glauco's (the purse,
        /// the bundle, the round), then the gate's ambush with Fanocles beside them and fewer Persians.</summary>
        IEnumerator FactionsRun()
        {
            var M = ThebesCity.Marks; var MM = ThebesMain.Instance; var Al = ThebesAlarm.Instance;
            ThebesDirector.Hold = true;
            foreach (var f in new[] { "rope", "tavern", "q_gate" }) D.DebugFact(f);
            Wt.Mode = ThebesWatch.GroupMode.Tavern; Wt.SeatGroup(); Wt.Watching = false;
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false;
            void Hour(int d, float h) { Thebes.Day = d; Thebes.Hour = h; DayNightCycle.ForcedHour = h; }
            System.Action At(Vector3 p, Vector3? face = null)
            {
                ThebesDirector.Put(pl, p); if (face.HasValue) pl.SetFacing(face.Value);
                string want = null; System.Action act = null; MM.Offer(p, ref want, ref act);
                Log($"factions: E says '{want}'");
                return act;
            }
            IEnumerator Until(System.Func<bool> c, float max) { for (float t = 0f; t < max && !c(); t += 0.5f) yield return Wait(0.5f); }
            var CM = Gladiator.UI.ChoiceMenu.Ensure();
            Vector3 byKeeper = Wt.Keeper.transform.position + Wt.Keeper.transform.forward * 1.4f;
            Chapter1Loot.Drachmas = 0;
            Hour(1, 10f); yield return Wait(1f);
            // ---- Ismenias 1: the tablet
            At(byKeeper)?.Invoke(); yield return Wait(0.4f);
            Log("factions: " + CM.Describe()); yield return Shot("fa_1_ismenias");
            CM.ChooseLabel("UNA TABLILLA"); yield return Wait(1f);
            Log($"factions: the tablet taken={D.Has("res_tablet_on")}; Hipias there={MM.Hipias?.gameObject.activeSelf}");
            At(MM.Hipias.transform.position + MM.Hipias.transform.forward * 1.5f, -MM.Hipias.transform.forward)?.Invoke(); cam.SnapToTarget();
            yield return Wait(1.5f); yield return Shot("fa_2_hipias");
            yield return Until(() => D.Has("res_tablet"), 15f);
            Log($"factions: the tablet={D.Has("res_tablet")} purse {Chapter1Loot.Drachmas}");
            // ---- Ismenias 2: the Phocian, by night
            yield return Wait(2f);
            At(byKeeper)?.Invoke(); yield return Wait(0.4f); CM.ChooseLabel("UN FOCIO"); yield return Wait(0.5f);
            At(M["jail_bars"])?.Invoke(); yield return Wait(0.5f);
            Log($"factions: the cell by day: freed={D.Has("res_prisoner")} (expected False)");
            Hour(1, 23f); yield return Wait(1f);
            At(M["jail_bars"], M["jail_prisoner"] - M["jail_bars"])?.Invoke(); cam.SnapToTarget();
            yield return Wait(1.5f); yield return Shot("fa_3_celda");
            yield return Until(() => D.Has("res_prisoner"), 15f);
            yield return Wait(1f);
            Log($"factions: freed={D.Has("res_prisoner")}; Fanocles in the tavern={ThebesCity.InTavern(MM.Fanocles.transform.position)}; the kopis in the pack={Gladiator.Combat.Pack.Items.Contains(Gladiator.Combat.Pack.KeyOf(Gladiator.Combat.WeaponLibrary.Kopis))}");
            // ---- Ismenias 3: the fodder
            yield return Wait(2f);
            At(byKeeper)?.Invoke(); yield return Wait(0.4f); CM.ChooseLabel("EL FORRAJE"); yield return Wait(0.5f);
            int al0 = Al.Alarms;
            var hayAt = ThebesGen.At(198f, 826f, 0.1f);
            At(hayAt + Vector3.right * 2.5f, Vector3.left)?.Invoke(); yield return Wait(2f);
            cam.SnapToTarget(); yield return Shot("fa_4_forraje");
            Log($"factions: the fodder={D.Has("res_fodder")}; alarms {al0} -> {Al.Alarms}");
            Al.DebugEndQuiet(); Al.Clear(); yield return Wait(1f);
            // ---- Glauco 1: the purse
            Hour(1, 11f); yield return Wait(1f);
            Log($"factions: Glauco there={MM.Glauco?.gameObject.activeSelf}");
            At(MM.Glauco.transform.position + MM.Glauco.transform.forward * 1.5f, -MM.Glauco.transform.forward)?.Invoke(); cam.SnapToTarget();
            yield return Wait(1.5f); yield return Shot("fa_5_glauco");
            yield return Until(() => D.Has("th_purse_on"), 15f);
            var cr = MM.Cresilas; Log($"factions: Cresilas there={cr?.gameObject.activeSelf}");
            int a1 = Al.Alarms;
            pl.SetCrouch(false);
            At(cr.transform.position - cr.transform.forward * 1.1f, cr.transform.forward)?.Invoke(); yield return Wait(0.5f);
            Log($"factions: standing behind him: purse job={D.Has("th_purse")} alarms {a1} -> {Al.Alarms} (expected one more)");
            Al.DebugEndQuiet(); Al.Clear(); yield return Wait(0.5f);
            cr.SetFacing(Vector3.right); yield return Wait(0.3f); // (he looks back to his stall)
            var pick = At(cr.transform.position - cr.transform.forward * 1.1f, cr.transform.forward);
            pl.SetCrouch(true); yield return Wait(0.6f);
            Log($"factions: crouching={pl.Crouching}");
            pick?.Invoke(); yield return Wait(0.5f);
            pl.SetCrouch(false);
            Log($"factions: crouching behind him: the purse={D.Has("th_purse")} purse {Chapter1Loot.Drachmas}");
            // ---- Glauco 2: the bundle
            yield return Wait(2f);
            At(MM.Glauco.transform.position + MM.Glauco.transform.forward * 1.5f)?.Invoke(); yield return Until(() => D.Has("th_bundle_on"), 15f);
            var opts = MM.Counter("inn_tuerto");
            Log($"factions: the One-Eye's by day: '{(opts.Count > 0 ? opts[0].Label : "")}' enabled={(opts.Count > 0 && opts[0].Enabled)} (expected False)");
            Hour(1, 23f); opts = MM.Counter("inn_tuerto");
            if (opts.Count > 0 && opts[0].Enabled) opts[0].OnChoose();
            yield return Wait(1f);
            Log($"factions: the bundle={D.Has("th_bundle")} purse {Chapter1Loot.Drachmas}");
            // ---- Glauco 3: the round
            Hour(1, 11f); yield return Wait(2f);
            At(MM.Glauco.transform.position + MM.Glauco.transform.forward * 1.5f)?.Invoke(); yield return Until(() => D.Has("th_round_on"), 15f);
            Hour(1, 23f); yield return Wait(0.5f);
            At(ThebesGen.At(735f, 805f, 0.1f))?.Invoke(); yield return Wait(1.5f);
            Log($"factions: drawing={MM.Drawing} hunting={Al.Hunting}");
            Al.DebugEndQuiet(); yield return Wait(1.5f);
            Log($"factions: the round={D.Has("th_round")} purse {Chapter1Loot.Drachmas}");
            var items = new List<KeyValuePair<string, string>>(); MM.Quests(items);
            Log($"factions: the mission list: {string.Join(" | ", items.ConvertAll(k => k.Key))}");
            // ---- the gate's ambush: Fanocles with them, four Persians
            foreach (var f in new[] { "seal", "carter", "guardchange", "raid" }) D.DebugFact(f);
            Hour(3, 6f); ThebesDirector.Put(pl, M["electra_in"]); yield return Wait(1f);
            D.Act("ambush"); yield return Wait(2.5f);
            Log($"factions: the ambush: {MM.Foes.Count} Persians (expected 4); Fanocles at the gate={MM.Fanocles.gameObject.activeSelf} {(MM.Fanocles.transform.position - pl.transform.position).magnitude:0.0} m away");
            cam.SnapToTarget(); yield return Shot("fa_6_emboscada");
            foreach (var f in MM.Foes) if (f != null) f.Health.TakeDamage(f.Health.Max * 10f);
            yield return Until(() => D.Leaving, 20f);
            Log($"factions: left={D.Leaving}");
            yield return Wait(4f);
        }

        /// <summary>"-ch2traitor [wrong]": the raid on the second night (won), the purse, Atagino's porter, the
        /// accusation (Eudoro, or Eutimia with "wrong"), and the gate: clean, or the ambush (lost with "wrong": Alfeo stays).</summary>
        IEnumerator TraitorRun()
        {
            var M = ThebesCity.Marks; var MM = ThebesMain.Instance;
            bool wrong = Arg("wrong");
            ThebesDirector.Hold = true;
            foreach (var f in new[] { "rope", "tavern", "q_gate", "seal", "carter", "guardchange" }) D.DebugFact(f);
            Wt.Mode = ThebesWatch.GroupMode.Tavern; Wt.SeatGroup();
            Wt.Watching = false; // (held, the director does not turn the night's watch off for the tavern by itself)
            void Hour(int d, float h) { Thebes.Day = d; Thebes.Hour = h; DayNightCycle.ForcedHour = h; }
            Hour(2, 15f); ThebesDirector.Put(pl, M["tavern_in"]); yield return Wait(1.5f);
            Log($"traitor: day 2 15:00 in the tavern: raid due={MM.RaidDue} (expected False); Eutimia={MM.Eutimia?.gameObject.activeSelf} Eudoro={MM.Eudoro?.gameObject.activeSelf}");
            yield return Shot("tr_1_taberna");
            Hour(2, 21.5f); yield return Wait(2.5f);
            Log($"traitor: day 2 21:30: raiding={MM.Raiding} foes {MM.Foes.Count}");
            cam.SnapToTarget(); yield return Shot("tr_2_asalto");
            yield return Wait(2f); yield return Shot("tr_3_pelea");
            Log($"traitor: after 4.5 s of the raid the player at {pl.Health.Current:0}/{pl.Health.Max:0}");
            foreach (var f in MM.Foes) if (f != null) f.Health.TakeDamage(f.Health.Max * 10f);
            for (float t = 0f; t < 40f && !D.Has("q_traitor"); t += 0.5f) yield return Wait(0.5f);
            Log($"traitor: the raid won={D.Has("raid_won")} purse={D.Has("clue_purse")} asked={D.Has("q_traitor")} raiding={MM.Raiding}");
            // Atagino's porter by day
            Hour(3, 9f); yield return Wait(1f);
            var po = MM.Porter;
            ThebesDirector.Put(pl, po.transform.position + po.transform.forward * 1.6f); pl.SetFacing(-po.transform.forward); cam.SnapToTarget();
            string want = null; System.Action act = null; MM.Offer(pl.transform.position, ref want, ref act);
            Log($"traitor: by the porter E says '{want}'"); act?.Invoke();
            yield return Wait(2f); yield return Shot("tr_4_portero");
            for (float t = 0f; t < 25f && !D.Has("clue_house"); t += 0.5f) yield return Wait(0.5f);
            Log($"traitor: the porter's clue={D.Has("clue_house")}");
            yield return Wait(3f);
            // the accusation
            var k = Wt.Keeper;
            ThebesDirector.Put(pl, k.transform.position + k.transform.forward * 1.4f); yield return Wait(0.5f);
            want = null; act = null; MM.Offer(pl.transform.position, ref want, ref act);
            Log($"traitor: by Ismenias E says '{want}'"); act?.Invoke(); yield return Wait(0.5f);
            Log("traitor: " + Gladiator.UI.ChoiceMenu.Instance?.Describe());
            yield return Shot("tr_5_acusar");
            Gladiator.UI.ChoiceMenu.Instance?.ChooseLabel(wrong ? "FUE EUTIMIA" : "FUE EUDORO");
            for (float t = 0f; t < 30f && !D.Has("traitor_found") && !D.Has("traitor_wrong"); t += 0.5f) yield return Wait(0.5f);
            yield return Wait(1f);
            Log($"traitor: found={D.Has("traitor_found")} wrong={D.Has("traitor_wrong")}; Eudoro there={MM.Eudoro.gameObject.activeSelf}; purse {Chapter1Loot.Drachmas}; ambush due={MM.AmbushDue}");
            // the gate at dawn
            Hour(3, 6f); ThebesDirector.Put(pl, M["electra_in"]); yield return Wait(1f);
            D.Act(MM.AmbushDue ? "ambush" : "exit"); yield return Wait(2.5f);
            if (MM.Ambushing)
            {
                cam.SnapToTarget(); yield return Shot("tr_6_emboscada");
                if (wrong) pl.Health.TakeDamage(pl.Health.Max * 5f);
                else foreach (var f in MM.Foes) if (f != null) f.Health.TakeDamage(f.Health.Max * 10f);
                for (float t = 0f; t < 30f && !D.Leaving; t += 0.5f) yield return Wait(0.5f);
            }
            yield return Wait(4f);
            yield return Shot("tr_7_salida");
            Log($"traitor: left={D.Has("left")} ambush={D.Has("ambush_done")} alfeo dead={D.Has("alfeo_dead")}");
        }

        /// <summary>"-ch2main2": the second ways: the seal won in the pit (one fight lost first), the change of the
        /// guard heard at the barracks' drain by night (standing does not count).</summary>
        IEnumerator MainRun2()
        {
            var M = ThebesCity.Marks; var MM = ThebesMain.Instance; var L = ThebesInnLife.Instance; var hud = FindAnyObjectByType<GameHUD>();
            ThebesDirector.Hold = true;
            D.DebugFact("rope"); D.DebugFact("tavern"); D.DebugFact("q_gate");
            Wt.Mode = ThebesWatch.GroupMode.Tavern; Wt.SeatGroup();
            void Hour(float h) { Thebes.Hour = h; DayNightCycle.ForcedHour = h; }
            Hour(14f); yield return Wait(1f);
            // the pit: lost once, then won
            Log($"main2: the pit wants the seal={MM.WantsPitSeal}; champion {(L.Champion >= 0 ? L.Rivals[L.Champion].Name : "none")}");
            for (int round = 0; round < 2; round++)
            {
                ThebesDirector.Put(pl, M["ring_out"]); yield return Wait(0.5f);
                L.SealFight();
                yield return Wait(4f);
                cam.SnapToTarget();
                if (round == 1) yield return Shot("main2_1_foso");
                var champ = L.Rivals[L.Champion].F;
                if (round == 0) pl.Health.TakeDamage(pl.Health.Max * 0.85f); else champ.Health.TakeDamage(champ.Health.Max * 0.85f);
                for (float t = 0f; t < 10f && L.Bouts <= round; t += 0.5f) yield return Wait(0.5f);
                yield return Wait(4.5f);
                if (round == 1) yield return Shot("main2_2_escriba");
                for (float t = 0f; t < 15f && round == 1 && !D.Has("seal"); t += 0.5f) yield return Wait(0.5f);
                Log($"main2: fight {round + 1} {(L.Last != null && L.Last.Won ? "won" : "lost")}: the seal={D.Has("seal")} (expected {round == 1})");
                yield return Wait(round == 0 ? 6f : 1f);
                pl.Health.Heal(pl.Health.Max);
            }
            var pitOpts = MM.WantsPitSeal;
            Log($"main2: the pit still offers the seal={pitOpts} (expected False)");
            // the barracks' drain: by day no; by night standing no, crouched yes
            var at = M["barracks_listen"];
            ThebesDirector.Put(pl, at); yield return Wait(0.8f);
            string want = null; System.Action act = null; MM.Offer(at, ref want, ref act);
            Log($"main2: at the drain E says '{want}'");
            act?.Invoke(); yield return Wait(0.5f);
            Log($"main2: by day listening={MM.Listening} (expected False)");
            Hour(23f); yield return Wait(1f);
            pl.SetFacing(Vector3.forward); cam.SnapToTarget();
            want = null; act = null; MM.Offer(at, ref want, ref act); act?.Invoke();
            yield return Wait(3f);
            Log($"main2: standing, after 3 s: listening={MM.Listening} heard={D.Has("guardchange")} (expected True, False)");
            var pcx = pl.GetComponent<PlayerController>(); if (pcx != null) pcx.enabled = false; // (its input would stand him up)
            pl.SetCrouch(true);
            yield return Wait(2f); Log($"main2: crouching={pl.Crouching}"); yield return Shot("main2_3_reja");
            for (float t = 0f; t < 25f && !D.Has("guardchange"); t += 0.5f) { pl.SetCrouch(true); yield return Wait(0.5f); }
            Log($"main2: crouched: heard={D.Has("guardchange")} (expected True); steps {MM.Count}/3");
            pl.SetCrouch(false);
        }

        /// <summary>"-ch2way &lt;way&gt;": chapter II as chapter I's end leaves it by that way: who is with him, the title,
        /// a fall to the watch (back where they start) and the four still with him.</summary>
        IEnumerator WayRun()
        {
            var Wt = ThebesWatch.Instance;
            Log($"way {Thebes.Way}: together={Thebes.Together}");
            yield return Wait(2.2f);
            yield return Shot("way_" + Thebes.Way + "_1");
            for (float t = 0f; t < 25f && !D.ChapterTwoShown; t += 0.5f) yield return Wait(0.5f);
            int near = 0; foreach (var f in Wt.Group) if (f != null && f.gameObject.activeSelf && (f.transform.position - pl.transform.position).magnitude < 8f) near++;
            Log($"way {Thebes.Way}: rope={D.Has("rope")} title={D.ChapterTwoShown} the group near him={near}/{Wt.Group.Count} following={Wt.Mode}");
            yield return Wait(0.5f);
            yield return Shot("way_" + Thebes.Way + "_2");
            if (Thebes.Together)
            {
                // walk off a little, then the watch finds them: back where they came ashore, the four with him
                ThebesDirector.Put(pl, pl.transform.position + Thebes.StartFacing * 12f); yield return Wait(1f);
                D.DebugReset();
                yield return Wait(5f);
                near = 0; foreach (var f in Wt.Group) if (f != null && f.gameObject.activeSelf && (f.transform.position - pl.transform.position).magnitude < 8f) near++;
                Log($"way {Thebes.Way}: after a reset {(pl.transform.position - Thebes.StartPos).magnitude:0.0} m from the landing, the group near him={near}/{Wt.Group.Count}");
                yield return Shot("way_" + Thebes.Way + "_3");
            }
            yield return Wait(0.2f);
        }

        /// <summary>"-ch2wall": chapter II as the menu starts it: on the wall walk by the rope, the four up it and the title;
        /// a dagger in the pack; a sentry knocked out from behind (crouching, a tap of E) and another killed (E held),
        /// nobody raising the alarm; Pantites in the tavern: the mission done.</summary>
        IEnumerator WallRun()
        {
            var M = ThebesCity.Marks;
            Log($"wall: from the menu={Thebes.FromWall}; the player {(pl.transform.position - M["rope"]).magnitude:0.0} m from the rope; dagger={Takedown.HasDagger(pl)} pack [{string.Join(", ", Pack.Items)}] wearing {Pack.Wearing}");
            yield return Ms(2f); Log($"perf: at the start {msNow:0.0} ms a frame");
            float t0 = Time.realtimeSinceStartup;
            while (!D.ChapterTwoShown && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            yield return Wait(1f);
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            int with = 0; foreach (var f in Wt.Group) if (f != null && (f.transform.position - pl.transform.position).magnitude < 12f) with++;
            Log($"wall: the rope thrown={D.Has("rope")} the title shown={D.ChapterTwoShown}; the player {(pl.transform.position - M["rope_foot"]).magnitude:0.0} m from the rope's foot; {with} of {Wt.Group.Count} with him ({Wt.Mode}); first of the four: {(Wt.Group.Count > 0 ? Wt.Group[0].DisplayName : "-")}");
            cam.SnapToTarget();
            yield return Shot("w1_capitulo2_desde_el_menu");
            // the takedowns: on two sentries, from behind, crouching
            Thebes.Hour = 23f;
            int caught0 = D.Caught;
            var sentries = Wt.Guards.FindAll(g => g.Sentry && g.F != null && g.F.IsAlive && !Wt.Guards.Exists(o => o != g && o.F != null && (o.Post - g.Post).magnitude < 35f && (o.Sentry || o.Path != null && System.Array.Exists(o.Path, q => (q - g.Post).magnitude < 35f)))); // alone: no other guard in sight of the deed
            Log($"takedown: {sentries.Count} sentries");
            for (int k = 0; k < 2 && k < sentries.Count; k++)
            {
                var g = sentries[k == 0 ? 0 : sentries.Count - 1];
                bool kill = k == 1;
                pl.SetCrouch(true);
                ThebesDirector.Put(pl, g.F.transform.position - g.F.transform.forward * 15f); // out of his sight (7.5 m crouching at night)
                yield return Wait(1.2f); // awake (near), back at his post
                Vector3 fw = g.F.transform.forward; fw.y = 0f; fw.Normalize();
                ThebesDirector.Put(pl, g.F.transform.position - fw * 1.3f);
                pl.SetFacing(fw);
                pl.SetCrouch(true);
                yield return Wait(0.5f);
                var who = Takedown.Target(pl);
                var hud = FindAnyObjectByType<GameHUD>();
                Log($"takedown {k}: behind {g.F.DisplayName} ({g.Id}) at {(g.F.transform.position - pl.transform.position).magnitude:0.0} m, crouching={pl.Crouching}: the target {(who != null ? who.DisplayName : "none")} (expected him); his doubt {g.Suspicion:0.00}");
                FindAnyObjectByType<GameHUD>()?.HideBanner();
                caught0 = D.Caught;
                bool done = who == g.F && Takedown.Do(pl, who, kill);
                yield return Wait(0.3f);
                if (k == 0) { cam.SnapToTarget(); yield return Shot("w2_abatido"); }
                yield return Wait(1.5f);
                if (k == 1) { cam.SnapToTarget(); yield return Shot("w3_ejecutado"); }
                Log($"takedown {k} ({(kill ? "held: execute" : "tap: knock out")}): done={done} knocked out={g.F.KnockedOut} alive={g.F.IsAlive} (expected {(kill ? "dead" : "out cold")}); roused={g.Roused}; found by the watch {D.Caught - caught0} (expected 0)");
                // a standing man is not taken from behind; nor from the front
                if (k == 0)
                {
                    pl.SetCrouch(false);
                    yield return Wait(0.3f);
                    Log($"takedown: standing up, the target {(Takedown.Target(pl) != null ? "someone" : "none")} (expected none)");
                }
                pl.SetCrouch(false);
                yield return Wait(0.5f);
            }
            // nor without a dagger
            {
                var keep = new List<string>(Pack.Items);
                Pack.Items.Clear();
                Log($"takedown: without the dagger={!Takedown.HasDagger(pl)} (expected true)");
                Pack.Items.AddRange(keep);
            }
            // the tavern: the player in first, the mission not done; Pantites in: done
            Thebes.Hour = 23.5f;
            ThebesDirector.Put(pl, M["tavern_in"]);
            var pan = Wt.Group[0];
            ThebesWatch.Place(pan, M["poterna_in"]);
            yield return Wait(2f);
            Log($"tavern: the player inside, Pantites at the postern: done={D.MissionDone} (expected False)");
            ThebesWatch.Place(pan, M["tavern_in"] + Vector3.right * 1.5f);
            for (float t = 0f; t < 10f && !D.MissionDone; t += 0.25f) yield return Wait(0.25f);
            yield return Wait(0.6f);
            yield return Shot("w4_mision_cumplida");
            Log($"tavern: Pantites inside: mission done={D.MissionDone} the tavern={D.Has("tavern")} (expected True)");
            for (float t = 0f; t < 40f && D.InScene; t += 0.5f) yield return Wait(0.5f);
            Log($"tavern: after the scene day {Thebes.Day} {Journey.Clock(Thebes.Hour)}; saved={ChapterSave.HasChapter2}");
            yield return Ms(2f); Log($"perf: after the tavern (day {Thebes.Day} {Journey.Clock(Thebes.Hour)}) {msNow:0.0} ms a frame, the streets built={ThebesTraffic.Instance != null && ThebesTraffic.Instance.Ready}");
            // a comrade wakes the one knocked out: the pair outside the Proitide gate
            {
                var a = Wt.Guards.Find(g => g.Id == "g_proitide0");
                var b = Wt.Guards.Find(g => g.Id == "g_proitide1");
                if (a != null && b != null && a.F.IsAlive && b.F.IsAlive)
                {
                    pl.SetCrouch(true);
                    ThebesDirector.Put(pl, a.F.transform.position - a.Face * 15f);
                    yield return Wait(1.2f);
                    Vector3 fw = a.F.transform.forward; fw.y = 0f; fw.Normalize();
                    ThebesDirector.Put(pl, a.F.transform.position - fw * 1.3f);
                    pl.SetFacing(fw);
                    yield return Wait(0.5f);
                    int woken0 = TakedownWake.Woken;
                    bool done = Takedown.Target(pl) == a.F && Takedown.Do(pl, a.F, false);
                    // the player away (the helper would turn to him)
                    pl.SetCrouch(false);
                    ThebesDirector.Put(pl, M["tavern_in"]);
                    Fighter helper = null;
                    for (float t = 0f; t < 4f && (helper = TakedownWake.HelperOf(a.F)) == null; t += 0.25f) yield return Wait(0.25f);
                    for (float t = 0f; t < 20f && TakedownWake.Woken == woken0; t += 0.25f) yield return Wait(0.25f);
                    Log($"wake: {a.F.DisplayName} knocked out={done}; {(helper != null ? helper.DisplayName + " (" + (helper == b.F ? "his pair" : "another") + ")" : "nobody")} went to him; woken={TakedownWake.Woken > woken0} (expected True), on his feet={!a.F.KnockedOut && a.F.IsAlive}; the helper back to his wits={(helper != null && !Takedown.Helping(helper))}");
                }
                else Log("wake: FAIL no pair at the Proitide gate");
            }
            yield return Traffic();
            yield return AgoraTest();
            yield return Alarm();
        }

        /// <summary>The law of the city: the guards at the crossings (none in the people's quarter), a home walked into, a
        /// civilian struck (the guards come in three waves; lost by running 100 m), again (lost by beating them all), and
        /// beaten by a guard: 4 hours in the jail.</summary>
        /// <summary>"-ch2top": Thebes from straight above at noon (an orthographic picture of the walls and all inside),
        /// and where its places are in the picture (for the names written over it).</summary>
        IEnumerator TopView()
        {
            ThebesDirector.Hold = true;
            Thebes.Hour = 12f; DayNightCycle.ForcedHour = 12f;
            { var hd = FindAnyObjectByType<GameHUD>(); if (hd != null) hd.gameObject.SetActive(false); }
            yield return Wait(2f);
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            float shadow = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 1200f;
            const float X0 = 330f, X1 = 1170f, Y0 = 530f, Y1 = 1190f;
            int W = 4200, H = Mathf.RoundToInt(W * (Y1 - Y0) / (X1 - X0));
            var go = new GameObject("TopCam");
            var c = go.AddComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = (Y1 - Y0) * 0.5f;
            c.aspect = (X1 - X0) / (Y1 - Y0);
            c.nearClipPlane = 1f; c.farClipPlane = 1500f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.55f, 0.6f, 0.5f);
            go.transform.position = ThebesGen.Flat((X0 + X1) * 0.5f, (Y0 + Y1) * 0.5f) + Vector3.up * 600f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // north up
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            c.targetTexture = rt;
            yield return Wait(0.5f);
            c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            string dir = System.IO.Path.GetDirectoryName(Application.dataPath);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "autotest_ch2_tebas_desde_arriba.png"), tex.EncodeToPNG());
            // the names and where they go (pixels from the top left)
            var sb = new System.Text.StringBuilder();
            void L(string kind, string text, Vector3 w)
            {
                Vector3 s = c.WorldToScreenPoint(w);
                sb.AppendLine(kind + "|" + text + "|" + Mathf.RoundToInt(s.x * W / c.pixelWidth) + "|" + Mathf.RoundToInt(H - s.y * H / c.pixelHeight));
            }
            foreach (var l in ThebesGen.Lots) L("lot", l.Name, ThebesGen.At(l.C.x, l.C.y));
            foreach (var g in ThebesGen.Gates) L("gate", g.Name, ThebesGen.At(g.At.x, g.At.y));
            L("quarter", "BARRIO POPULAR", ThebesGen.At(1040f, 735f));
            L("quarter", "BARRIO NOBLE", ThebesGen.At(1000f, 1060f));
            if (ThebesAlarm.CornerGuardsOn) foreach (var x in ThebesAlarm.FindCrossings()) L("guard", "2 GUARDIAS", ThebesGen.At(x.x, x.y));
            foreach (var h in ThebesCity.Homes) if (h.Floor == 0 && h.Door != null) L("home", h.Lot.Large ? "L" : "S", h.Door.Center);
            foreach (var r in ThebesGen.Roads) if (r.Paved) { var m = r.Pts[r.Pts.Length / 2]; L("street", r.Id, ThebesGen.At(m.x, m.y)); }
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "autotest_ch2_tebas_desde_arriba.txt"), sb.ToString());
            Log($"top: {W}x{H} px, plan X {X0}-{X1}, Y {Y0}-{Y1} ({(X1 - X0) / W:0.000} m a pixel); {sb.ToString().Split('\n').Length - 1} names");
            c.targetTexture = null; Destroy(rt); Destroy(go); Destroy(tex);
            RenderSettings.fog = fog; QualitySettings.shadowDistance = shadow;
        }

        /// <summary>The left arm's angle from straight down (about 90: held out, a T).</summary>
        string Arm()
        {
            var rg = pl.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            if (rg == null) return "?";
            Vector3 a = rg.Bones[Gladiator.Character.SomaSkeleton.LeftForeArm].position - rg.Bones[Gladiator.Character.SomaSkeleton.LeftArm].position;
            return Vector3.Angle(a, Vector3.down).ToString("0");
        }


        /// <summary>"-ch2fix": a quick look at a few spots (the gates from inside and out, the houses on the steepest streets).</summary>
        IEnumerator FixShots()
        {
            yield return View("f01_electra_dentro", P(745, 1138, 3.2f), P(745, 1175, 4), 10f);
            yield return View("f07_electra_dentro_cerca", P(776, 1145, 3.2f), P(742, 1172, 4), 10f);
            yield return View("f08_electra_fuera_lado", P(735, 1196, 3.2f), P(750, 1168, 4), 10f);
            yield return View("f02_electra_fuera", P(752, 1192, 2.2f), P(745, 1172, 0.5f), 10f);
            yield return View("f09_electra_fuera_arriba", P(745, 1200, 22), P(745, 1174, 0), 10f);
            yield return View("f03_electra_arriba", P(745, 1140, 45), P(745, 1172, 0), 10f);
            yield return View("f04_proitide_dentro", P(740, 585, 3), P(745, 548, 4), 10f);
            yield return View("f30_cadmea_puerta", P(668, 950, 3.2f), P(659, 990, 4), 10f);
            yield return View("f31_cadmea_arriba", P(659, 958, 32), P(659, 990, 0), 10f);
            yield return View("f32_cadmea_dentro", P(664, 1012, 3.2f), P(658, 985, 4), 10f);
            yield return View("f05_neita_dentro", P(385, 865, 3), P(346, 860, 4), 10f);
            yield return View("f06_homoloide_dentro", P(1110, 840, 3), P(1149, 842, 4), 10f);
            int hn = 0;
            foreach (var h in ThebesCity.Homes)
            {
                if (h.Floor != 0 || h.Door == null || hn >= 3) continue;
                Vector3 dc = h.Door.Center, f = h.Lot.Front, sd = Vector3.Cross(Vector3.up, f);
                yield return View("f2" + hn + "_casa_que_se_abre", dc + f * 11f + sd * 5f + Vector3.up * 2.5f, dc + Vector3.up * 1.5f, 10f);
                if (hn == 0)
                {
                    yield return View("f25_casa_puerta_cerca", dc + f * 3.2f + sd * 1.6f + Vector3.up * 1.7f, dc + Vector3.up * 1.4f, 10f);
                    if (h.Upper != null) h.Upper.SetActive(false);
                    yield return View("f26_casa_por_dentro", h.Lot.Center + Vector3.up * 1.7f - f * 1.5f + sd * 1.5f, dc + Vector3.up * 1.6f + sd * 2.5f, 10f);
                    if (h.Upper != null) h.Upper.SetActive(true);
                }
                hn++;
            }
            for (int i = 0; i < ThebesCity.SteepList.Count && i < 4; i++)
            {
                var (dp, o, rise) = ThebesCity.SteepList[i];
                Log($"fix: steep door {i}: {rise:0.00} m over its street at plan ({ThebesGen.PX(dp.x):0},{ThebesGen.PY(dp.z):0})");
                Vector3 side = Vector3.Cross(Vector3.up, o);
                yield return View("f1" + i + "_casa_pendiente", dp + o * 8f + side * 4f + Vector3.up * 2.2f, dp + Vector3.up * 0.6f, 10f);
            }
        }

        IEnumerator AgoraTest()
        {
            // the aisles the people walk: clear of anything solid?
            int pts = 0, blocked = 0;
            foreach (var w in ThebesCity.AgoraWalks)
                for (int s = 0; s + 1 < w.Length; s++)
                {
                    float len = (w[s + 1] - w[s]).magnitude;
                    for (float t = 0f; t <= len; t += 1f)
                    {
                        Vector2 p = Vector2.Lerp(w[s], w[s + 1], len > 0f ? t / len : 0f);
                        Vector3 at = ThebesGen.At(p.x, p.y, 0f);
                        pts++;
                        if (Physics.CheckCapsule(at + Vector3.up * 0.6f, at + Vector3.up * 1.6f, 0.35f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) { blocked++; if (blocked <= 5) { var hc = Physics.OverlapCapsule(at + Vector3.up * 0.6f, at + Vector3.up * 1.6f, 0.35f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore); Log($"agora: an aisle blocked at plan ({p.x:0.0},{p.y:0.0}) by {(hc.Length > 0 ? hc[0].name + " < " + (hc[0].transform.parent != null ? hc[0].transform.parent.name : "") : "?")}"); } }
                    }
                }
            int keepers = 0; foreach (var kv in ThebesCity.Marks) if (kv.Key.StartsWith("astall")) keepers++;
            Log($"agora: {ThebesCity.AgoraStalls} stalls, {ThebesCity.AgoraWalks.Count} aisles walked, {blocked} of {pts} points blocked (expected 0); bema={ThebesCity.Marks.ContainsKey("bema")} krene={ThebesCity.Marks.ContainsKey("krene")}");
            cam.enabled = false;
            var shots = new[] { (new Vector2(700f, 800f), new Vector2(680f, 772f), "w12_agora_puestos"), (new Vector2(770f, 792f), new Vector2(792f, 774f), "w13_agora_altar"), (new Vector2(745f, 830f), new Vector2(771f, 856f), "w14_agora_fuente"), (new Vector2(735f, 900f), new Vector2(730f, 805f), "w15_agora_entera"), (new Vector2(705f, 838f), new Vector2(668f, 860f), "w16_agora_bouleuterion"), (new Vector2(770f, 836f), new Vector2(740f, 866f), "w17_agora_stoa_sur"), (new Vector2(733f, 752f), new Vector2(700f, 741f), "w18_agora_tiendas_stoa"), (new Vector2(730f, 830f), new Vector2(730f, 806f), "w18b_agora_plaza"), (new Vector2(652f, 812f), new Vector2(638f, 830f), "w18c_agora_stoa_oeste"), (new Vector2(790f, 822f), new Vector2(818f, 838f), "w18d_agora_taberna"), (new Vector2(748f, 822f), new Vector2(730f, 842f), "w18e_agora_templo_obra"), (new Vector2(712f, 852f), new Vector2(732f, 836f), "w18f_agora_obra_oeste"), (new Vector2(806f, 755f), new Vector2(817f, 742f), "w18g_agora_guardia"), (new Vector2(771f, 850f), new Vector2(771f, 860f), "w18h_agora_krene"), (new Vector2(872f, 760f), new Vector2(872f, 800f), "w19_mercado") };
            foreach (var (from, to, name) in shots)
            {
                Vector3 a = ThebesGen.At(from.x, from.y, name == "w15_agora_entera" ? 38f : 7f), b = ThebesGen.At(to.x, to.y, 1.2f);
                cam.transform.position = a; cam.transform.rotation = Quaternion.LookRotation(b - a);
                yield return Wait(0.8f);
                yield return Shot(name);
            }
            {
                Vector3 dp = ThebesCity.SteepDoor, a = dp + ThebesCity.SteepOut * 7f + Vector3.up * 2.5f;
                Log($"houses: the door highest over its street {ThebesCity.SteepRise:0.00} m (with its steps), at plan ({ThebesGen.PX(dp.x):0},{ThebesGen.PY(dp.z):0})");
                cam.transform.position = a; cam.transform.rotation = Quaternion.LookRotation(dp + Vector3.up * 1f - a);
                yield return Wait(0.8f);
                yield return Shot("w20_casa_en_pendiente");
            }
            cam.enabled = true;
        }
        IEnumerator Alarm()
        {
            var A = ThebesAlarm.Instance;
            if (A == null) { Log("alarm: FAIL no alarm"); yield break; }
            ThebesDirector.Hold = false;
            // the crossings
            int inPop = 0;
            foreach (var g in A.CornerGuards) if (ThebesAlarm.Popular(new Vector2(ThebesGen.PX(g.Post.x), ThebesGen.PY(g.Post.z)))) inPop++;
            int pairs = 0;
            foreach (var c in A.Crossings)
            {
                int at = A.CornerGuards.FindAll(g => (g.Post - c).magnitude < 14f).Count;
                if (at == 2) pairs++;
                Log($"crossings: plan ({ThebesGen.PX(c.x):0},{ThebesGen.PY(c.z):0}) {ThebesDirectorRegion(c)}: {at} guards");
            }
            Log($"crossings: {A.Crossings.Count} crossings, {A.CornerGuards.Count} guards, {pairs} with 2 (expected all); in the people's quarter {inPop} (expected 0)");
            if (A.Crossings.Count > 0)
            {
                var c = A.Crossings[A.Crossings.Count / 2];
                ThebesDirector.Put(pl, c + new Vector3(0f, 0.3f, -14f));
                yield return Wait(1.5f);
                cam.enabled = false;
                cam.transform.position = c + new Vector3(10f, 9f, -12f);
                cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position);
                yield return Wait(0.6f);
                yield return Shot("w8_guardias_esquina");
                cam.enabled = true;
            }
            Log($"arm: at the start of the alarm test {Arm()}");
            // a home walked into
            {
                var homes = ThebesCity.Homes;
                Gladiator.Town.HouseInterior pick = null;
                int ground = 0;
                foreach (var h in homes) if (h.Floor == 0) { ground++; if (pick == null || (!pick.Lot.Large && h.Lot.Large)) pick = h; }
                Log($"homes: {ground} homes to walk into in the city, {homes.Count} storeys");
                if (pick != null && pick.Door != null)
                {
                    Vector3 dc = pick.Door.Center, outw = pick.Lot.Front;
                    ThebesDirector.Put(pl, dc + outw * 3.5f + Vector3.up * 0.4f);
                    yield return Wait(1f);
                    yield return Walk(dc - outw * 2.5f, 7f, 0.5f);
                    yield return Wait(0.8f);
                    var names = new List<string>(); foreach (var r in pick.Rooms) names.Add(r.Name);
                    Log($"homes: walked in={walked} door open={pick.Door.IsOpen} inside={pick.Contains(pl.transform.position)} room {pick.RoomAt(pl.transform.position)} roof hidden={(pick.Upper != null && !pick.Upper.activeSelf)} large={pick.Lot.Large} rooms [{string.Join(", ", names)}] furniture {pick.Furniture.Count} in {ThebesDirectorRegion(dc)}");
                    cam.SnapToTarget();
                    yield return Wait(0.5f);
                    yield return Shot("w9_casa_dentro");
                    yield return Walk(dc + outw * 3.5f, 7f, 0.6f);
                    yield return Wait(0.5f);
                    Log($"homes: out again={walked} roof back={(pick.Upper == null || pick.Upper.activeSelf)}");
                }
                else Log("homes: FAIL none");
            }
            Fighter Civ(Vector3 near)
            {
                Fighter best = null; float bd = 60f;
                foreach (var f in Wt.Folk) if (f != null && f.gameObject.activeInHierarchy && f.Civilian) { float d = (f.transform.position - near).magnitude; if (d < bd) { bd = d; best = f; } }
                return best;
            }
            Vector3 spot = ThebesGen.At(700f, 820f, 0.3f);
            Log($"arm: after the home {Arm()}");
            // beaten by a guard: the jail
            {
                ThebesDirector.Put(pl, spot); yield return Wait(1f);
                var civ = Civ(spot);
                if (civ != null) { ThebesWatch.Place(civ, pl.transform.position + pl.transform.forward * 1.4f); yield return Wait(0.3f); civ.ReceiveHit(pl, 12f, AttackType.Light, pl.transform.forward); }
                yield return Wait(1f);
                var guard = A.CornerGuards.Find(g => g.F != null && g.F.IsAlive && !g.F.KnockedOut)?.F ?? Wt.Guards.Find(g => g.F != null && g.F.IsAlive && !g.F.KnockedOut)?.F;
                double c0 = Thebes.Clock; int j0 = D.Jailed;
                Log($"arm: before the blows {Arm()}");
                // blow after blow, as in a fight, till he is down
                for (float t = 0f; t < 12f && D.Jailed == j0 && !D.InScene; t += 0.25f)
                {
                    if (guard != null && pl.Health.Current > 1.01f) pl.ReceiveHit(guard, pl.Health.Max * 0.3f, AttackType.Light, -pl.transform.forward);
                    yield return Wait(0.25f);
                }
                for (float t = 0f; t < 12f && D.Jailed == j0; t += Time.deltaTime) yield return null;
                for (float t = 0f; t < 10f && D.InScene; t += Time.deltaTime) yield return null;
                yield return Wait(0.5f);
                Vector3 door = ThebesCity.Marks["jail"];
                Log($"jail: by {(guard != null ? guard.DisplayName : "nobody")}: jailed {D.Jailed - j0} (expected 1); {(Thebes.Clock - c0):0.0} hours passed (expected 4); {(pl.transform.position - door).magnitude:0.0} m from the jail's door; health {pl.Health.Current:0}/{pl.Health.Max:0}; hunting={A.Hunting} guards sent {A.Hunters.Count} (expected 0); day {Thebes.Day} {Journey.Clock(Thebes.Hour)}");
                var pcl = pl.GetComponent<PlayerController>();
                Log($"jail: the player state {pl.State} knocked out={pl.KnockedOut} ragdolled={pl.Ragdolled} controller={(pcl != null && pcl.enabled)} weapon {(pl.CurrentWeapon != null ? pl.CurrentWeapon.name : "none")}");
                cam.SnapToTarget();
                yield return Shot("w11_salida_carcel");
            }
            // a civilian struck: three waves, then lost by running
            {
                ThebesDirector.Put(pl, spot); yield return Wait(1f);
                var civ = Civ(spot);
                if (civ == null) { Log("alarm: FAIL no civilian near"); yield break; }
                ThebesWatch.Place(civ, pl.transform.position + pl.transform.forward * 1.4f);
                yield return Wait(0.3f);
                int al0 = A.Alarms, lr0 = A.LostRunning;
                civ.ReceiveHit(pl, 12f, AttackType.Light, pl.transform.forward);
                yield return Wait(0.5f);
                var cw = ThebesCrowd.Instance;
                if (cw != null)
                {
                    int sc0 = cw.ScaresRaised; yield return Wait(1f);
                    var af = cw.Afraid();
                    cam.SnapToTarget(); yield return Shot("w9b_la_gente_huye");
                    Log($"crowd at the blow: {cw.ScaresRaised} scares so far, {af.flee} running, {af.look} looking; the flee field {cw.ScareMs:0.00} ms, the worst crowd frame {cw.MaxSimMs:0.00} ms");
                    cw.MaxSimMs = 0f;
                }
                Log($"alarm: struck {civ.DisplayName}: hunting={A.Hunting} alarms {A.Alarms - al0} (expected 1); guards near on the trail {A.Pursuers.Count}; he runs={ThebesAlarm.Flee(civ) != Vector3.zero}; his health {civ.Health.Current:0}/{civ.Health.Max:0}");
                float t0 = A.HuntT;
                int[] expect = { 2, 4, 8 };
                for (int w = 0; w < 3; w++)
                {
                    float until = ThebesAlarm.WaveAt[w] + 1f;
                    while (A.Hunting && A.HuntT < until) { pl.Health.Heal(pl.Health.Max); yield return null; }
                    float nearest = 1e9f; foreach (var h in A.Hunters) if (h != null) nearest = Mathf.Min(nearest, (h.transform.position - pl.transform.position).magnitude);
                    Log($"alarm: at {A.HuntT:0} s {A.Hunters.Count} guards sent (expected {expect[w]}), the nearest {nearest:0} m off; hunting={A.Hunting}");
                    if (cw != null) { var af = cw.Afraid(); Log($"crowd in the hunt: {af.flee} running, {af.look} looking, {cw.Heroes} whole near the player, the worst crowd frame {cw.MaxSimMs:0.00} ms"); cw.MaxSimMs = 0f; }
                }
                for (float t = 0f; t < 4f; t += Time.deltaTime) { pl.Health.Heal(pl.Health.Max); yield return null; }
                cam.SnapToTarget();
                yield return Shot("w10_refuerzos");
                int close = 0; foreach (var h in A.Hunters) if (h != null && (h.transform.position - pl.transform.position).magnitude < 12f) close++;
                Log($"alarm: after 45 s {close} of {A.Hunters.Count} guards within 12 m of the player");
                Vector3 o = A.Origin;
                Log($"arm: at the end of the hunt {Arm()}, state {pl.State} knocked out={pl.KnockedOut} ragdolled={pl.Ragdolled}");
                if (pl.KnockedOut) pl.WakeUp(0f);
                yield return Wait(0.3f);
                Log($"arm: on his feet before running {Arm()}");
                ThebesDirector.Put(pl, ThebesGen.At(ThebesGen.PX(o.x), ThebesGen.PY(o.z) - 110f, 0.3f));
                yield return Wait(0.6f);
                Log($"alarm: ran {(pl.transform.position - o).magnitude:0} m: lost by running {A.LostRunning - lr0} (expected 1); hunting={A.Hunting} (expected False)");
                yield return Wait(3f);
            }
            Log($"arm: after the first hunt {Arm()}");
            // again, and every one of them beaten
            {
                ThebesDirector.Put(pl, spot); yield return Wait(1f);
                var civ = Civ(spot);
                int lb0 = A.LostBeating;
                if (civ != null)
                {
                    ThebesWatch.Place(civ, pl.transform.position + pl.transform.forward * 1.4f);
                    yield return Wait(0.3f);
                    civ.ReceiveHit(pl, 12f, AttackType.Light, pl.transform.forward);
                    while (A.Hunting && A.HuntT < ThebesAlarm.WaveAt[0] + 1f) { pl.Health.Heal(pl.Health.Max); yield return null; }
                    int n = 0;
                    foreach (var f in new List<Fighter>(A.Pursuers)) if (f != null && f.IsAlive && !f.KnockedOut) { f.NoKnockDown = false; if (f.KnockDown(f.transform.forward, 75f)) n++; }
                    yield return Wait(0.6f);
                    Log($"alarm: {n} on the trail knocked out: lost by beating {A.LostBeating - lb0} (expected 1); hunting={A.Hunting} (expected False); guards sent so far {A.Hunters.Count}");
                }
                else Log("alarm: FAIL no civilian for the second time");
                yield return Wait(2f);
            }
            Log($"arm: after the hunts {Arm()} (expected under 70: the arms not stuck out)");
        }


        /// <summary>The streets after the tavern: the horses, the carts by the gates and the stops, the people walking,
        /// one of them stepping out of a cart's way.</summary>
        IEnumerator Traffic()
        {
            var T = ThebesTraffic.Instance;
            if (T == null) { Log("traffic: FAIL no traffic"); yield break; }
            for (float t = 0f; t < 30f && (!T.Ready || T.Carts.Count == 0); t += 0.5f) yield return Wait(0.5f);
            Thebes.Hour = 10f;
            yield return Wait(2f);
            var M = ThebesCity.Marks;
            Log($"traffic: the plan {T.OpenCells} cells with room; horses {T.Horses.Count}, {T.ByTheTavern} by the tavern (expected 4); carts {T.Carts.Count} (expected 6); walkers {T.Walkers.Count}; A* searches {T.Searches}; day={!Thebes.Night}");
            // each cart: in and out by gates (its ends outside the wall), by every stop, through no house
            var half = new Vector3(0.7f, 0.6f, 0.7f);
            foreach (var c in T.Carts)
            {
                Vector3 a = c.Path[0], b = c.Path[c.Path.Count - 1];
                int hit = 0, samples = 0;
                for (int i = 1; i < c.Path.Count; i++)
                {
                    float len = (c.Path[i] - c.Path[i - 1]).magnitude;
                    for (float s = 0f; s < len; s += 1f)
                    {
                        Vector3 p = Vector3.Lerp(c.Path[i - 1], c.Path[i], s / len);
                        float h = ThebesGen.HeightAt(p.x, p.z);
                        samples++;
                        if (Physics.CheckBox(new Vector3(p.x, h + 1.4f, p.z), half, Quaternion.identity, Ragdoll.GroundMask & ~(1 << 2), QueryTriggerInteraction.Ignore))
                        {
                            bool own = false;
                            foreach (var col in Physics.OverlapBox(new Vector3(p.x, h + 1.4f, p.z), half, Quaternion.identity, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore))
                                if (col.transform.root.name.StartsWith("Cart_") || col.transform.root.name == "ThebesHorses") own = true;
                            if (!own) { hit++; if (hit <= 3) foreach (var col in Physics.OverlapBox(new Vector3(p.x, h + 1.4f, p.z), half, Quaternion.identity, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) Log($"traffic: {c.Name} touches {col.transform.parent?.name}/{col.name} at plan ({ThebesGen.PX(p.x):0},{ThebesGen.PY(p.z):0}) {ThebesDirector.Region(p)}"); }
                        }
                    }
                }
                Log($"traffic: {c.Name}: {c.Length:0} m, round {c.Cycle / 60f:0} min; starts outside the wall={ThebesGen.CityDepth(ThebesGen.PX(a.x), ThebesGen.PY(a.z)) < 0f} ends outside={ThebesGen.CityDepth(ThebesGen.PX(b.x), ThebesGen.PY(b.z)) < 0f}; stops [{string.Join(" > ", c.StopNames)}]; through something solid at {hit} of {samples} metres (expected 0)");
            }
            // the horses by the tavern
            {
                Vector3 door = M["tavern_door"];
                cam.enabled = false;
                cam.transform.position = door + new Vector3(-3f, 5f, 9f);
                cam.transform.rotation = Quaternion.LookRotation(door + new Vector3(8f, 0f, -3f) - cam.transform.position);
                yield return Wait(1f);
                yield return Shot("w5_caballos_taberna");
                cam.enabled = true;
            }
            // a cart on its way: a picture, and a man put before its horses steps aside
            ThebesTraffic.Cart moving = null;
            for (float t = 0f; t < 120f && moving == null && T.Carts.Count > 0; t += 0.5f)
            {
                foreach (var c in T.Carts) if (c.Root != null && c.Root.gameObject.activeSelf && c.Speed > 1f && ThebesGen.InCity(c.Root.position)) { moving = c; break; }
                if (moving == null)
                {
                    // near the next cart (they are shown near the player)
                    var c0 = T.Carts[(int)(t * 2f) % T.Carts.Count];
                    ThebesDirector.Put(pl, ThebesTraffic.Where(c0) + Vector3.up * 0.2f + Vector3.right * 6f);
                    yield return Wait(0.5f);
                }
            }
            if (moving == null) { Log("traffic: FAIL no cart moving in the city"); yield break; }
            Vector3 cp = moving.Root.position, cf = moving.Root.forward;
            ThebesDirector.Put(pl, cp - Vector3.Cross(Vector3.up, cf) * 7f + Vector3.up * 0.3f);
            yield return Wait(0.5f);
            cam.enabled = false;
            cam.transform.position = moving.Root.position + cf * 12f + Vector3.up * 4f + Vector3.Cross(Vector3.up, cf) * 5f;
            cam.transform.rotation = Quaternion.LookRotation(moving.Root.position + Vector3.up - cam.transform.position);
            yield return Wait(0.6f);
            yield return Shot("w6_carro_en_la_calle");
            cam.enabled = true;
            Log($"traffic: {moving.Name} moving at {moving.Speed:0.0} m/s in {ThebesDirectorRegion(moving.Root.position)}");
            ThebesTraffic.Walker wk = T.Walkers.Find(x => x.F != null && x.F.gameObject.activeSelf);
            if (wk != null)
            {
                Vector3 fw = moving.Root.forward; fw.y = 0f; fw.Normalize();
                ThebesWatch.Place(wk.F, moving.Root.position + fw * 7f);
                Vector3 side = Vector3.Cross(Vector3.up, fw);
                float s0 = moving.Speed;
                int stops0 = moving.Stops;
                yield return Wait(0.3f);
                float across0 = Mathf.Abs(Vector3.Dot(wk.F.transform.position - moving.Root.position, side));
                yield return Wait(2.5f);
                Vector3 to = wk.F.transform.position - moving.Root.position;
                float across = Mathf.Abs(Vector3.Dot(to, side));
                yield return Wait(4f);
                Log($"traffic: {wk.F.DisplayName} put before the horses ({across0:0.0} m off its line): after 2.5 s {across:0.0} m off (expected > 2); the cart at {moving.Speed:0.0} m/s again (was {s0:0.0}), stopped {moving.Stops - stops0} times");
            }
            // the people walking: how many moved in 15 s
            var was = new Dictionary<Fighter, Vector3>();
            ThebesDirector.Put(pl, ThebesGen.At(745f, 790f, 0.3f));
            yield return Wait(1f);
            foreach (var w in T.Walkers) if (w.F != null && w.F.gameObject.activeSelf) was[w.F] = w.F.transform.position;
            yield return Wait(15f);
            int moved = 0, near = 0;
            foreach (var kv in was) { if ((kv.Value - pl.transform.position).magnitude < 150f) near++; if ((kv.Key.transform.position - kv.Value).magnitude > 3f) moved++; }
            Log($"traffic: walkers out {was.Count}, within 150 m {near}, moved more than 3 m in 15 s: {moved}; folk in all {Wt.Folk.Count}; dodges so far {T.Dodges}; the longest walker search {T.WalkSearchMs:0.0} ms");
            cam.enabled = false;
            cam.transform.position = ThebesGen.At(700f, 760f, 16f);
            cam.transform.rotation = Quaternion.LookRotation(ThebesGen.At(745f, 810f, 0f) - cam.transform.position);
            yield return Wait(0.8f);
            yield return Shot("w7_gente_agora");
            cam.enabled = true;
            // what the streets cost a frame
            {
                yield return Ms(2f); float all = msNow;
                T.enabled = false; yield return Ms(2f); float noT = msNow; T.enabled = true;
                foreach (var w in T.Walkers) if (w.F != null) w.F.gameObject.SetActive(false);
                T.enabled = false; yield return Ms(2f); float noW = msNow; T.enabled = true;
                foreach (var c in T.Carts) if (c.Root != null) c.Root.gameObject.SetActive(false);
                T.enabled = false; yield return Ms(2f); float noC = msNow; T.enabled = true;
                foreach (var h in T.Horses) if (h != null) h.gameObject.SetActive(false);
                yield return Ms(2f); float noH = msNow;
                foreach (var h in T.Horses) if (h != null) h.gameObject.SetActive(true);
                Wt.enabled = false; yield return Ms(2f); float noWt = msNow; Wt.enabled = true;
                Log($"perf: all {all:0.0} ms a frame; the traffic script off {noT:0.0}; and the walkers hidden {noW:0.0}; and the carts {noC:0.0}; horses hidden {noH:0.0}; the watch off {noWt:0.0}");
                {
                    float h0 = Thebes.Hour;
                    Thebes.Hour = 23.5f; yield return Ms(2f); float night = msNow; Thebes.Hour = h0;
                    var others = new List<GameObject>();
                    foreach (var f in FindObjectsByType<Fighter>(FindObjectsSortMode.None)) if (f != pl && f.gameObject.activeSelf) { others.Add(f.gameObject); f.gameObject.SetActive(false); }
                    yield return Ms(2f); float alone = msNow;
                    foreach (var o in others) if (o != null) o.SetActive(true);
                    ThebesDirector.Put(pl, M["tavern_in"]); yield return Ms(2f); float inside = msNow;
                    ThebesDirector.Put(pl, ThebesGen.At(745f, 790f, 0.3f));
                    Log($"perf: at night {night:0.0} ms; without the {others.Count} other fighters {alone:0.0}; in the tavern {inside:0.0}");
                }
                if (Arg("-ch2perf2")) yield return Perf();
            }
            // the carts at their stops for a while (the log)
            foreach (var c in T.Carts) Log($"traffic: {c.Name} now at {(c.Where != "" ? c.Where : "on its way")} ({ThebesDirectorRegion(ThebesTraffic.Where(c))})");
        }

        static string ThebesDirectorRegion(Vector3 p) => ThebesDirector.Region(p);

        /// <summary>"-ch2free": the city metre by metre, written to free_grid.txt beside the exe, for laying out squares and yards
        /// in what is left: ' ' outside the walls (or within 4 m of them), 'L' a lot kept for a building, '#' something stands
        /// there (anything solid that does not move), '.' open ground. The first line: X0 Y0 width height.</summary>
        /// <summary>"-ch2climb": up the city wall's towers, walking: in by the door at the foot, up the stairs to the walk's
        /// floor, out onto the wall and along it, back and on up to the top (a tower along a side, a corner one, a gate's).</summary>
        /// <summary>"-ch2agora": the agora (its aisles clear, its stalls, the pictures) and the Owl: in at its door, up its stair,
        /// round the room above, out on the balcony.</summary>
        IEnumerator AgoraRun()
        {
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            D.DebugFact("rope"); D.DebugFact("tavern");
            Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f;
            var M = ThebesCity.Marks;
            if (!M.ContainsKey("inn_lechuza_door")) { Log("FAIL agora: no tavern"); yield break; }
            for (int tries = 0; tries < 45 && (pl.transform.position - M["inn_lechuza_door"]).magnitude > 2f; tries++) { ThebesDirector.Put(pl, M["inn_lechuza_door"]); yield return Wait(1f); }
            yield return Wait(1.5f);
            Vector3 door = M["inn_lechuza_door"], o = ThebesCity.Faces["inn_lechuza_door"];
            yield return View("t1_lechuza_fuera", door - o * 14f + Vector3.Cross(Vector3.up, o) * 9f + Vector3.up * 6f, door + o * 6f + Vector3.up * 3f, 11f);
            string trail = ""; bool good = true;
            foreach (var id in new[] { "inn_lechuza_in", "inn_lechuza_aisle0", "inn_lechuza_aisle1", "inn_lechuza_stair0", "inn_lechuza_stair1", "inn_lechuza_landing", "inn_lechuza_up", "inn_lechuza_balcony" })
            {
                yield return Walk(M[id], 10f, 0.5f); good &= walked;
                var pp = pl.transform.position; trail += $" {id.Substring(12)} {pp.y:0.00}/{M[id].y:0.00}{(walked ? "" : " STUCK")}";
            }
            Log((good ? "" : "FAIL ") + $"agora: the tavern walked in, up and out to the balcony={good}:{trail}");
            yield return View("t2_lechuza_salon", M["inn_lechuza_in"] + o * 1.5f + Vector3.up * 1.7f + Vector3.Cross(Vector3.up, o) * 2f, M["inn_lechuza_keeper"] + Vector3.up * 0.9f, 11f);
            yield return View("t3_lechuza_escalera", M["inn_lechuza_stair0"] + o * 1f + Vector3.Cross(Vector3.up, o) * 3.5f + Vector3.up * 1.7f, M["inn_lechuza_stair1"], 11f);
            yield return View("t4_lechuza_arriba", M["inn_lechuza_balcony"] + o * 3.5f + Vector3.up * 1.6f, M["inn_lechuza_stair1"] + Vector3.up * 0.5f + Vector3.Cross(Vector3.up, o) * -6f, 11f);
            yield return View("t5_lechuza_balcon", M["inn_lechuza_balcony"] + o * 1.2f + Vector3.up * 1.7f, ThebesGen.At(730f, 806f, 1f), 11f);
            cam.SnapToTarget(); yield return Wait(0.5f);
            yield return AgoraTest();
        }

        IEnumerator ClimbRun()
        {
            var cs = ThebesCity.Climbs;
            Log($"climb: {cs.Count} towers one goes up");
            if (cs.Count == 0) { Log("FAIL climb: no towers"); yield break; }
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            D.DebugFact("rope"); D.DebugFact("tavern"); // (the mission done: the watch does not send him back)
            Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f;
            // the doors at the foot: is anything (a house) in the way before them?
            { var hits = new Collider[8]; var shut = new List<string>(); foreach (var c in cs) { int nh = Physics.OverlapBoxNonAlloc(c.Out + Vector3.up * 1.2f, new Vector3(0.6f, 0.8f, 0.6f), hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore); int solid = 0; for (int h = 0; h < nh; h++) if (hits[h].attachedRigidbody == null && !(hits[h] is CharacterController) && !(hits[h] is TerrainCollider) && !(hits[h] is MeshCollider)) solid++; if (solid > 0) shut.Add($"({ThebesGen.PX(c.Out.x):0},{ThebesGen.PY(c.Out.z):0})"); }
              Log((shut.Count == 0 ? "" : "FAIL ") + $"climb: {cs.Count - shut.Count} of {cs.Count} doors clear; in the way: {string.Join(" ", shut)}"); }
            // which: the one nearest the start along a side (two ways out), a corner, the first of a gate's (the ones with a brazier aside)
            var picks = new List<(string n, ThebesCity.Climb c)>();
            ThebesCity.Climb Near(System.Predicate<ThebesCity.Climb> ok) { ThebesCity.Climb best = null; float bd = 1e9f; foreach (var c in cs) { if (!ok(c)) continue; float d = (c.Out - Thebes.StartPos).magnitude; if (d < bd) { bd = d; best = c; } } return best; }
            var side = Near(c => c.Ways.Count == 2 && Mathf.Abs(Vector3.Dot((c.Ways[0].wall - c.Ways[0].door).normalized, (c.Ways[1].wall - c.Ways[1].door).normalized) + 1f) < 0.05f);
            if (side != null) picks.Add(("lado", side));
            var corner = Near(c => c.Ways.Count == 2 && c != side && Mathf.Abs(Vector3.Dot((c.Ways[0].wall - c.Ways[0].door).normalized, (c.Ways[1].wall - c.Ways[1].door).normalized) + 1f) > 0.1f);
            if (corner != null) picks.Add(("esquina", corner));
            int k = 0, ok2 = 0;
            foreach (var (n, c) in picks)
            {
                k++;
                for (int tries = 0; tries < 45 && (pl.transform.position - c.Out).magnitude > 2f; tries++) { ThebesDirector.Put(pl, c.Out); yield return Wait(1f); } // (the cart that brings him may hold him a while)
                yield return Wait(1f);
                Vector3 o = c.Out, inn = c.Up[0];
                yield return View($"c{k}a_{n}_puerta", o + (o - inn).normalized * 9f + Vector3.up * 2.5f + Vector3.Cross(Vector3.up, (o - inn).normalized) * 4f, inn + Vector3.up * 4f, 11f);
                bool good = true; string trail = "";
                Log($"climb {n}: foot {c.Foot:0.00}, walk {c.Walk:0.00}, top {c.TopY:0.00}, {c.Flights} flights; out at {c.Out}, the player at {pl.transform.position}");
                foreach (var p in c.Up) { yield return Walk(p, 8f, 0.45f); good &= walked; var pp = pl.transform.position; trail += $" [{pp.y:0.0}/{p.y:0.0}{(walked ? "" : " stuck " + new Vector2(pp.x - p.x, pp.z - p.z).magnitude.ToString("0.0"))}]"; }
                yield return Walk(c.Floor, 5f, 0.6f);
                float onFloor = pl.transform.position.y;
                Log((good && Mathf.Abs(onFloor - c.Walk) < 0.5f ? "" : "FAIL ") + $"climb {n}: up the stairs={good}, heights over the door{trail}; on the walk's floor at {onFloor:0.00} (the walk {c.Walk:0.00})");
                { Vector3 wd = c.Ways[0].door; Vector3 back = c.Floor + (c.Floor - wd).normalized * 0.8f; back.y = c.Walk + 1.7f; yield return View($"c{k}b_{n}_piso_adarve", back, wd + Vector3.up * 0.9f, 11f); }
                { Vector3 e = c.Ways[0].door + (c.Floor - c.Ways[0].door) * 0.3f; e.y = c.Walk + 2.3f; Vector3 lk = c.Up[c.Up.Count - 4]; yield return View($"c{k}b2_{n}_escalera_abajo", e, lk, 11f); }
                // out onto the wall, along it a way, back
                var w = c.Ways[0];
                yield return Walk(w.door, 4f, 0.4f); yield return Walk(w.wall, 4f, 0.5f);
                Vector3 along = (w.wall - c.Floor); along.y = 0f; along.Normalize();
                yield return Walk(w.wall + along * 16f, 8f, 0.8f);
                Vector3 at = pl.transform.position;
                bool onWall = Mathf.Abs(at.y - c.Walk) < 1.2f && walked;
                Log((onWall ? "" : "FAIL ") + $"climb {n}: out on the wall={walked}, {16f:0} m along it at {at.y:0.00} (the walk {c.Walk:0.00})");
                cam.SnapToTarget(); yield return Wait(0.6f);
                yield return View($"c{k}c_{n}_adarve", at - along * 6f + Vector3.up * 3.2f, at + along * 10f + Vector3.up * 0.5f, 11f);
                yield return Walk(w.wall, 8f, 0.6f); yield return Walk(w.door, 4f, 0.4f); yield return Walk(c.Floor, 4f, 0.6f);
                // up to the top
                bool top = c.ToTop.Count > 0;
                foreach (var p in c.ToTop) { yield return Walk(p, 6f, 0.45f); top &= walked; }
                float ty = pl.transform.position.y;
                Log((top && Mathf.Abs(ty - c.TopY) < 0.5f ? "" : "FAIL ") + $"climb {n}: up to the top={top} at {ty:0.00} (the top {c.TopY:0.00})");
                yield return View($"c{k}d_{n}_arriba", c.Top + Vector3.up * 1.7f - along * 2f, c.Top + along * 30f - Vector3.up * 4f, 11f);
                if (good && onWall && top) ok2++;
            }
            Log($"climb: {ok2} of {picks.Count} towers gone up all the way");
        }

        /// <summary>"-ch2plaza [n]": the player by a square by day (the n-th with children running, knucklebones and neighbours),
        /// the people made, two pictures a little apart (the children moved?), one by night.</summary>
        IEnumerator PlazaRun()
        {
            var a = System.Environment.GetCommandLineArgs(); int k = System.Array.IndexOf(a, "-ch2plaza");
            int want = k >= 0 && k + 1 < a.Length && int.TryParse(a[k + 1], out int w) ? w : 0;
            Log($"squares: {ThebesCity.Plazas.Count}");
            ThebesCity.Square sq = null; int seen = 0;
            foreach (var s in ThebesCity.Plazas) if (s.Chase && s.Squat.Count > 0 && s.Seats.Count > 0 && seen++ == want) { sq = s; break; }
            if (sq == null) { Log("FAIL no square with all of it"); yield break; }
            ThebesDirector.Hold = true; // (by day before the tavern the director would send him back to the wall)
            Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f;
            Vector3 stand = sq.At + new Vector3(sq.Ring + 6f, 0f, 2f); stand.y = ThebesGen.HeightAt(stand.x, stand.z) + 0.2f;
            ThebesWatch.Place(pl, stand);
            yield return Wait(6f);
            Log($"square {sq.Id} at {ThebesGen.PX(sq.At.x):0} {ThebesGen.PY(sq.At.z):0}: ring {sq.Ring:0.0}, {sq.Seats.Count} seats, {sq.Squat.Count} squatting; {ThebesPlazaLife.Made} people made");
            Vector3 eye = sq.At + new Vector3(sq.Ring + 7f, 3.2f, sq.Ring + 5f), at = sq.At + Vector3.up * 0.8f;
            ThebesDirector.Hold = true;
            yield return View("plaza_1", eye, at, 11f); ThebesDirector.Hold = true;
            yield return Wait(2.5f);
            yield return View("plaza_2", eye, at, 11f); ThebesDirector.Hold = true;
            yield return View("plaza_3", sq.At + new Vector3(-sq.Ring - 5f, 2.2f, -2f), at, 11f); ThebesDirector.Hold = true;
            Thebes.Hour = 22f; DayNightCycle.ForcedHour = 22f;
            yield return Wait(1.5f);
            yield return View("plaza_noche", eye, at, 22f);
        }

        /// <summary>"-ch2adentro": inside the barracks' halls and the jail; what is new in the agora and the market.</summary>
        IEnumerator InsideRun()
        {
            ThebesDirector.Hold = true;
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            var M = ThebesCity.Marks;
            Log($"agora and market: {ThebesCity.CenterThings} things");
            foreach (var id in new[] { "v_dorm", "v_mess", "v_jail", "v_jail2" })
            {
                if (!M.ContainsKey(id + "_eye")) { Log("FAIL no " + id); continue; }
                ThebesWatch.Place(pl, M[id + "_look"]);
                yield return Wait(1.5f);
                yield return View("in_" + id, M[id + "_eye"], M[id + "_look"], 12f);
            }
            var outs = new (string n, Vector3 e, Vector3 l)[]
            {
                ("in_agora_exedra", P(775, 821, 5), P(796, 821, 1)),
                ("in_agora_fuente", P(752, 832, 6), P(730, 806, 0)),
                ("in_agora_cambistas", P(777, 788, 4), P(777, 798, 0.5f)),
                ("in_agora_estelas", P(778, 836, 3), P(778, 848, 1.5f)),
                ("in_mercado_este", P(876, 775, 6), P(900, 795, 0)),
                ("in_mercado_oeste", P(866, 820, 6), P(845, 795, 0)),
            };
            foreach (var v in outs) { ThebesWatch.Place(pl, v.l); yield return Wait(1f); yield return View(v.n, v.e, v.l, 12f); }
            // the roofs: rays from the sky over the city - how many land on a roof (tiles or flat) and not through it to the floor
            {
                var r = new System.Random(5); int roofs = 0, tiles = 0, n = 0;
                for (int i = 0; i < 4000; i++)
                {
                    float X = 300f + (float)r.NextDouble() * 900f, Y = 450f + (float)r.NextDouble() * 900f;
                    if (ThebesGen.CityDepth(X, Y) < 5f) continue;
                    Vector3 top = P(X, Y, 40f); n++;
                    if (!Physics.Raycast(top, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    float over = hit.point.y - ThebesGen.HeightAt(top.x, top.z);
                    if (over > 2.8f && over < 12f) { roofs++; if (Mathf.Abs(hit.normal.y) < 0.98f) tiles++; }
                }
                Log($"roofs: of {n} rays from the sky over the city, {roofs} land on a roof ({tiles} on sloping tiles)");
            }
            // the north hall's door from the yard; the stairs up to the roofs: one stands on the landing and on the roof
            { float dxw = ThebesCity.dormDoorX; ThebesWatch.Place(pl, P(dxw + 4f, 710f, 0f)); yield return Wait(1f); yield return View("in_puerta_dormitorio", P(dxw + 2f, 711f, 2.4f), P(dxw, 702f, 1.2f), 11f); }
            for (int i = 0; i < ThebesCity.StairSpots.Count && i < 2; i++)
            {
                var s = ThebesCity.StairSpots[i];
                Vector3 side = (s.landing - s.roof); side.y = 0f; side.Normalize();
                ThebesWatch.Place(pl, s.foot + Vector3.up * 0.1f);
                yield return Wait(1f);
                yield return View("in_escalera" + i, s.foot + side * 7f + (s.foot - s.landing).normalized * 4f + Vector3.up * 3f, (s.foot + s.landing) * 0.5f, 10f);
                // (while the player is down at the foot: what is solid under the landing, the step over to the roof and the roof)
                float Under(Vector3 p) => Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y - p.y : -9f;
                Vector3 edge = Vector3.Lerp(s.landing, new Vector3(s.roof.x, s.landing.y, s.roof.z), 0.15f);
                float ul = Under(s.landing), ue = Under(edge), ur = Under(s.roof);
                ThebesWatch.Place(pl, s.landing + Vector3.up * 0.3f); yield return Wait(1.5f);
                float yl = pl.transform.position.y - s.landing.y;
                ThebesWatch.Place(pl, s.roof + Vector3.up * 0.3f); yield return Wait(1.5f);
                float yr = pl.transform.position.y - s.roof.y;
                // (the player stands still here: what is solid under the landing, the step over to the roof and the roof)
                Log($"stair {i}: solid under the landing {ul:0.00}, at the roof's edge {ue:0.00}, on the roof {ur:0.00} m {(Mathf.Abs(ul) < 0.1f && Mathf.Abs(ue) < 0.1f && Mathf.Abs(ur) < 0.1f ? "ok" : "FAIL")}");
                yield return View("in_escalera_techo" + i, s.roof + side * 6f + Vector3.up * 4f, s.roof, 10f);
            }
        }

        /// <summary>"-ch2sonido": the city's sounds written out as WAV files, then a walk by day and by night through the
        /// places, with what is heard in each (the beds' volumes and the sounds played here and there).</summary>
        IEnumerator SoundRun()
        {
            ThebesDirector.Hold = true;
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            { var w = FindAnyObjectByType<ThebesWatch>(); if (w != null) w.Watching = false; } // (no guard gives the alarm on the walk)
            var amb = ThebesAmbience.Instance;
            if (amb == null) { Log("FAIL no ambience"); yield break; }
            amb.SaveAll(System.IO.Path.Combine(Application.dataPath, "..", "sonidos_tebas"));
            Vector3 L(string id, float dx = 0f, float dy = 0f) { var l = ThebesGen.LotOf(id); return P(l.C.x + dx, l.C.y + dy, 0f); }
            var stops = new (string n, Vector3 at, float hour)[]
            {
                ("agora", P(730, 790, 0), 11f), ("mercado", P(872, 800, 0), 11f), ("cuartel", L("barracks", 10f, 0f), 10f),
                ("herreria", L("armorer"), 10f), ("carpinteria", L("carpenter"), 10f), ("plaza", ThebesCity.Plazas.Count > 0 ? ThebesCity.Plazas[0].At : P(730, 790, 0), 11f),
                ("taberna", L("tavern"), 21f), ("calle_noche", L("baths", 0f, -40f), 23f), ("cuartel_noche", L("barracks", 10f, 0f), 23f),
            };
            foreach (var st in stops)
            {
                Thebes.Hour = st.hour; DayNightCycle.ForcedHour = st.hour;
                ThebesWatch.Place(pl, st.at + Vector3.up * 0.2f);
                ThebesAmbience.Played.Clear();
                yield return Wait(12f);
                var heard = new List<string>(); foreach (var kv in ThebesAmbience.Played) heard.Add(kv.Key + " " + kv.Value);
                Log($"sonido {st.n} {st.hour:0}h: hum {ThebesAmbience.HumVol:0.00} crowd {ThebesAmbience.CrowdVol:0.00} tavern {ThebesAmbience.TavernVol:0.00} crickets {ThebesAmbience.CricketVol:0.00} water {ThebesAmbience.WaterNear}; heard {string.Join(", ", heard)}");
            }
        }

        /// <summary>"-ch2vida": the city's small life by day - hens, a cart standing, washing in a yard, women at a well, the smoke.</summary>
        IEnumerator LifeRun()
        {
            ThebesDirector.Hold = true;
            Thebes.Hour = 10f; DayNightCycle.ForcedHour = 10f;
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            var shots = new List<(string n, Vector3 at)>();
            for (int i = 0; i < ThebesCity.Flocks.Count && i < 2; i++) shots.Add(("v_gallinas" + i, ThebesCity.Flocks[i].home));
            for (int i = 0; i < ThebesCity.WellSpots.Count && i < 2; i++) shots.Add(("v_pozo" + i, ThebesCity.WellSpots[i].at));
            int k = 0;
            foreach (var sh in shots)
            {
                Vector3 side = Quaternion.Euler(0f, k++ * 77f, 0f) * Vector3.forward;
                ThebesWatch.Place(pl, sh.at + side * 9f + Vector3.up * 0.2f);
                yield return Wait(2f);
                yield return View(sh.n + "_previa", sh.at + side * 6f + Vector3.up * 2.6f, sh.at + Vector3.up * 0.4f, 10f); // (by day: the hens and the women made)
                Log($"{sh.n}: {ThebesHens.Made} hens made ({ThebesHens.Moved} moving), {ThebesWellLife.Made} women, {ThebesSmoke.Lit} plumes");
                yield return View(sh.n, sh.at + side * 6f + Vector3.up * 2.6f, sh.at + Vector3.up * 0.4f, 10f);
            }
            // the roofs and their smoke from above
            Vector3 c0 = ThebesCity.Smokes.Count > 0 ? ThebesCity.Smokes[0].at : pl.transform.position;
            ThebesWatch.Place(pl, new Vector3(c0.x, ThebesGen.HeightAt(c0.x, c0.z) + 0.2f, c0.z));
            yield return Wait(2f);
            yield return View("v_humo_previa", c0 + new Vector3(30f, 14f, -30f), c0, 10f);
            yield return View("v_humo_previa2", c0 + new Vector3(30f, 14f, -30f), c0, 10f);
            Log($"smoke: {ThebesSmoke.Lit} plumes lit, {ThebesSmoke.Puffs} puffs in the air; shader {(Shader.Find("Gladiator/PS2_Smoke") != null)}");
            yield return View("v_humo", c0 + new Vector3(30f, 14f, -30f), c0, 10f);
            { Gladiator.Core.FramePerf.On = true; Gladiator.Core.FramePerf.Reset(); int fr = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3f) { fr++; yield return null; } Log($"life perf: poser {Gladiator.Core.FramePerf.Ms(Gladiator.Core.FramePerf.Slot.Poser) / fr:0.00} ms a frame"); Gladiator.Core.FramePerf.On = false; }
        }

        /// <summary>"-ch2cuartel": the player in the barracks' yard by day: the soldiers made, pictures a little apart, one by night.</summary>
        IEnumerator BarracksRun()
        {
            ThebesDirector.Hold = true;
            Thebes.Hour = 10f; DayNightCycle.ForcedHour = 10f;
            ThebesWatch.Place(pl, P(535, 742, 0.2f)); // (outside the gate: made, not shown)
            yield return Wait(8f);
            Log($"barracks from outside: {ThebesBarracksLife.Made} soldiers made, {ThebesBarracksLife.Shown} shown (expected 0)");
            ThebesWatch.Place(pl, P(472, 762, 0.2f));
            yield return Wait(2f);
            ThebesWatch.Place(pl, P(472, 762, 0.2f));
            Log($"barracks: {ThebesBarracksLife.Made} soldiers made, {ThebesBarracksLife.Shown} shown");
            { Camera.main.transform.position = P(505, 742, 6); Camera.main.transform.LookAt(P(445, 728, 1)); foreach (bool lod in new[] { true, false, true }) { Gladiator.Character.HumanoidPoser.Lod = lod; yield return Wait(0.5f); Gladiator.Core.FramePerf.On = true; Gladiator.Core.FramePerf.Reset(); int fr = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3f) { fr++; yield return null; } Log($"barracks (lod {lod}): {fr / 3f:0} fps, {ThebesBarracksLife.Shown} shown; ms a frame: poser {Gladiator.Core.FramePerf.Ms(Gladiator.Core.FramePerf.Slot.Poser) / fr:0.00}, fighter {Gladiator.Core.FramePerf.Ms(Gladiator.Core.FramePerf.Slot.Fighter) / fr:0.00}, ai {Gladiator.Core.FramePerf.Ms(Gladiator.Core.FramePerf.Slot.EnemyAI) / fr:0.00}"); Gladiator.Core.FramePerf.On = false; } }
            ThebesDirector.Hold = true;
            yield return View("cuartel_1", P(505, 742, 6), P(445, 728, 1), 10f); ThebesDirector.Hold = true;
            yield return Wait(2.2f);
            yield return View("cuartel_2", P(452, 718, 2.2f), P(440, 730, 1), 10f); ThebesDirector.Hold = true;
            yield return View("cuartel_3", P(497, 742, 2.4f), P(488, 751, 1), 10f); ThebesDirector.Hold = true;
            yield return View("cuartel_4", P(490, 726, 2.4f), P(488, 708, 1), 10f); ThebesDirector.Hold = true;
            yield return View("cuartel_5", P(470, 712, 3f), P(440, 750, 0.5f), 10f); ThebesDirector.Hold = true;
            Thebes.Hour = 22f; DayNightCycle.ForcedHour = 22f;
            yield return Wait(1.5f);
            Log($"barracks by night: {ThebesBarracksLife.Shown} shown (expected 0)");
        }

        IEnumerator FreeRun()
        {
            yield return Wait(1f);
            Physics.SyncTransforms();
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in ThebesGen.CityWall) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            int X0 = Mathf.FloorToInt(x0), Y0 = Mathf.FloorToInt(y0), nx = Mathf.CeilToInt(x1) - X0 + 1, ny = Mathf.CeilToInt(y1) - Y0 + 1;
            var sb = new System.Text.StringBuilder(); sb.Append($"{X0} {Y0} {nx} {ny}\n");
            var hits = new Collider[16]; int open = 0, solid = 0;
            for (int j = 0; j < ny; j++)
            {
                var row = new char[nx];
                for (int i = 0; i < nx; i++)
                {
                    float X = X0 + i + 0.5f, Y = Y0 + j + 0.5f;
                    char c = '.';
                    if (ThebesGen.CityDepth(X, Y) < 4f) c = ' ';
                    else
                    {
                        foreach (var l in ThebesGen.Lots)
                        {
                            float dx = (X - l.C.x) / l.Half.x, dy = (Y - l.C.y) / l.Half.y;
                            if (l.Round ? dx * dx + dy * dy < 1f : Mathf.Abs(dx) < 1f && Mathf.Abs(dy) < 1f) { c = 'L'; break; }
                        }
                        if (c == '.')
                        {
                            int n = Physics.OverlapBoxNonAlloc(ThebesGen.At(X, Y, 1.4f), new Vector3(0.5f, 1f, 0.5f), hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                            for (int h = 0; h < n; h++) { var col = hits[h]; if (col.attachedRigidbody == null && !(col is CharacterController)) { c = '#'; break; } }
                        }
                    }
                    if (c == '.') open++; else if (c == '#') solid++;
                    row[i] = c;
                }
                sb.Append(row).Append('\n');
                if (j % 64 == 63) yield return null;
            }
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "free_grid.txt");
            System.IO.File.WriteAllText(path, sb.ToString());
            Log($"free grid: {nx} x {ny} from ({X0}, {Y0}); open {open}, solid {solid} -> {path}");
        }

        /// <summary>"-ch2spot X Y size [hour]": the editor's view straight down on a spot, one shot (then the same in the game,
        /// from a little above to the south-east), to look at a place of the map.</summary>
        IEnumerator SpotRun()
        {
            var a = System.Environment.GetCommandLineArgs(); int k = System.Array.IndexOf(a, "-ch2spot");
            float F(int i, float d) => k >= 0 && k + i < a.Length && float.TryParse(a[k + i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : d;
            float X = F(1, 745f), Y = F(2, 860f), S = F(3, 40f), hr = F(4, 11f);
            var E = ThebesEditor.Instance;
            if (E == null) { Log("FAIL top: no editor"); yield break; }
            E.Open(); yield return Wait(0.5f);
            E.HousesTool();
            E.Cam.transform.position = ThebesGen.Flat(X, Y) + Vector3.up * 700f; E.Cam.orthographicSize = S;
            yield return Wait(0.6f); yield return Shot("top_plano");
            E.PropsTool(); yield return Wait(0.3f); yield return Shot("top_plano_cosas");
            E.Close(); yield return Wait(0.5f);
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            yield return View("top_juego", ThebesGen.At(X + S * 0.45f, Y + S * 0.6f, S * 0.45f), ThebesGen.At(X, Y, 0f), hr);
            yield return View("top_juego_noche", ThebesGen.At(X + S * 0.45f, Y + S * 0.6f, S * 0.45f), ThebesGen.At(X, Y, 0f), 21.5f);
            // at eye height: toward the north and toward the east, by day and by night
            Vector3 e1 = ThebesGen.At(X + S * 0.35f, Y + S * 0.3f, 1.8f), l1 = ThebesGen.At(X - S * 0.1f, Y - S * 0.5f, 2.4f);
            Vector3 e2 = ThebesGen.At(X - S * 0.4f, Y, 1.8f), l2 = ThebesGen.At(X + S * 0.8f, Y - S * 0.1f, 2.4f);
            yield return View("top_ojo1", e1, l1, hr); yield return View("top_ojo2", e2, l2, hr);
            yield return View("top_ojo1_noche", e1, l1, 21.5f); yield return View("top_ojo2_noche", e2, l2, 21.5f);
            // "-ch2eye EX EY LX LY [up]": one more shot from where one likes (eye up metres over the ground, 1.8 if not given)
            int ke = System.Array.IndexOf(a, "-ch2eye");
            float EA(int i, float d) => ke >= 0 && ke + i < a.Length && float.TryParse(a[ke + i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : d;
            if (ke >= 0) yield return View("top_eye", ThebesGen.At(EA(1, X), EA(2, Y), EA(5, 1.8f)), ThebesGen.At(EA(3, X), EA(4, Y), 1.5f), hr);
            // "-ch2act KIND X Y YAW": a townsman doing an activity at that spot, seen from the front and the side as it goes on
            int ka = System.Array.IndexOf(a, "-ch2act");
            if (ka >= 0)
            {
                float AA(int i, float d) => ka + i < a.Length && float.TryParse(a[ka + i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : d;
                int kind = (int)AA(1, 6f); Vector3 at = ThebesGen.At(AA(2, X), AA(3, Y), 0f); float yaw = AA(4, 0f);
                var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(77), false);
                look.Helmet = false; look.Outfit = 1; look.Shirt = 1;
                var npc = CharacterFactory.Create("Herrero", look, at, Quaternion.Euler(0f, yaw, 0f), 50, Gladiator.Character.ArmorSet.Empty);
                npc.Health.Unkillable = true; npc.Harmless = true; npc.Civilian = true;
                yield return Wait(1.5f);
                bool ok = npc.TryActivity(kind);
                Log((ok ? "" : "FAIL ") + $"act: {Fighter.ActivityNames[kind]} started={ok} at {npc.transform.position}");
                Vector3 fw = npc.transform.forward, rt = npc.transform.right, c = npc.transform.position + Vector3.up * 1.0f;
                yield return Wait(npc.ActivityInTime + 0.3f);
                for (int i = 0; i < 12; i++)
                {
                    bool side = i < 8;
                    Vector3 eye = c + (side ? rt * 2.6f + fw * 0.6f : fw * 2.4f + rt * 1.2f) + Vector3.up * 0.4f;
                    cam.enabled = false; cam.transform.position = eye; cam.transform.rotation = Quaternion.LookRotation(c - eye);
                    yield return Wait(0.09f);
                    yield return Shot($"act{kind}_{i}_{(side ? "lado" : "frente")}");
                    { var av = GameObject.Find("Anvil"); var hm = GameObject.Find("Hammer")?.transform; Log($"act shot {i}: state={npc.State} root={npc.transform.position} fwd={npc.transform.forward} hips={npc.GetComponentInChildren<Gladiator.Character.HumanoidPoser>().Rig.Bones[0].position} hand={npc.WeaponSocket.position} rhand={npc.GetComponentInChildren<Gladiator.Character.HumanoidPoser>().Rig.Bones[Gladiator.Character.SomaSkeleton.RightHand].position} anvil={(av != null ? av.transform.position : Vector3.zero)} head={(hm != null ? hm.TransformPoint(0f, 0f, 0.33f) : Vector3.zero)}"); }
                }
                cam.enabled = true;
            }
            // "-ch2smith": the smiths at their anvils by day (the player brought near so they are about)
            if (System.Array.IndexOf(a, "-ch2smith") >= 0 && ThebesCity.Marks.ContainsKey("smith0"))
            {
                ThebesDirector.Hold = true; Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f;
                ThebesDirector.Put(pl, ThebesGen.At(608f, 712f, 0f));
                yield return Wait(4f);
                foreach (var m in new[] { "smith0", "smith2" })
                {
                    Vector3 at = ThebesCity.Marks[m], fc = ThebesCity.Faces[m], rt = Vector3.Cross(Vector3.up, fc);
                    yield return View(m + "_frente", at + fc * 3.2f + rt * 1.4f + Vector3.up * 1.6f, at + fc * 0.5f + Vector3.up * 0.9f, 11f);
                    yield return View(m + "_lado", at + rt * 3f + fc * 0.6f + Vector3.up * 1.5f, at + fc * 0.5f + Vector3.up * 0.9f, 11f);
                }
                foreach (var f in Fighter.All) if (f != null && f.InActivity && f.ActivityKind == Fighter.ActHammer) Log($"smith: {f.name} hammering at {f.transform.position}");
                ThebesDirector.Hold = false;
            }
            // "-ch2crowd": the crowd (started with "-crowd"): its plan, the market and the agora full, what it costs
            var crowd = ThebesCrowd.Instance;
            if (System.Array.IndexOf(a, "-ch2crowd") >= 0 && crowd != null)
            {
                for (float t = 0f; t < 60f && !crowd.Ready; t += 0.5f) yield return Wait(0.5f);
                if (!crowd.Ready) { Log("FAIL crowd: the plan was not made in a minute"); yield break; }
                crowd.HourOverride = 11f; // (before the tavern the chapter keeps the night)
                D.DebugFact("rope"); D.DebugFact("tavern"); Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f; // (the mission done: the day goes on, no watch after him)
                ThebesDirector.Hold = true; Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f;
                var cviews = new (string n, Vector2 eye, Vector2 at, float up)[]
                {
                    ("c1_mercado", new Vector2(872f, 728f), new Vector2(872f, 790f), 6f), ("c2_mercado_alto", new Vector2(830f, 760f), new Vector2(872f, 800f), 22f),
                    ("c3_agora", new Vector2(660f, 760f), new Vector2(730f, 805f), 5f), ("c4_agora_alto", new Vector2(640f, 730f), new Vector2(730f, 810f), 35f),
                    ("c5_mercado_pasillo", new Vector2(872f, 752f), new Vector2(872f, 800f), 1.7f),
                };
                foreach (var v in cviews)
                {
                    ThebesDirector.Put(pl, ThebesGen.At(v.at.x, v.at.y, 0f));
                    yield return View(v.n, ThebesGen.At(v.eye.x, v.eye.y, v.up), ThebesGen.At(v.at.x, v.at.y, 1f), 11f);
                    Log($"crowd at {v.n}: {crowd.Active} out, {crowd.Drawn} drawn, sim {crowd.SimMs:0.00} ms, draw {crowd.DrawMs:0.00} ms");
                }
                // what drawing them costs, from the agora's view: three seconds drawn, three not
                {
                    var v = cviews[2];
                    cam.enabled = false; cam.transform.position = ThebesGen.At(v.eye.x, v.eye.y, v.up); cam.transform.rotation = Quaternion.LookRotation(ThebesGen.At(v.at.x, v.at.y, 1f) - cam.transform.position);

                    float[] ms = new float[2];
                    for (int pass = 0; pass < 2; pass++)
                    {
                        crowd.Hidden = pass == 1;
                        yield return Wait(1f);
                        float sum = 0f; int n = 0;
                        for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime) { sum += Time.unscaledDeltaTime; n++; yield return null; }
                        ms[pass] = sum / Mathf.Max(1, n) * 1000f;
                    }
                    crowd.Hidden = false; cam.enabled = true;
                    Log($"crowd: a frame at the agora {ms[0]:0.00} ms with them drawn, {ms[1]:0.00} ms without ({ms[0] - ms[1]:+0.00;-0.00} ms)");
                }
                // the player in the market: the nearest become whole fighters; he looks at them one after another
                {
                    ThebesDirector.Hold = true; Thebes.Hour = 11f; DayNightCycle.ForcedHour = 11f;
                    crowd.MaxSimMs = 0f;
                    ThebesDirector.Put(pl, ThebesGen.At(872f, 776f, 0f));
                    yield return Wait(2f);
                    for (int i = 0; i < 8; i++)
                    {
                        Fighter best = null; float bd = 1e9f;
                        foreach (var f in Fighter.All) { if (f == null || f == pl || !f.Civilian || !f.gameObject.activeInHierarchy) continue; float d = (f.transform.position - pl.transform.position).sqrMagnitude; if (d > 2f * 2f && d < 4.5f * 4.5f && d < bd && Random.value < 0.6f) { bd = d; best = f; } }
                        if (best != null) { Vector3 to = best.transform.position - pl.transform.position; to.y = 0f; pl.SetFacing(to); pl.transform.rotation = Quaternion.LookRotation(to); }
                        yield return Wait(1f);
                    }
                    Vector3 me = pl.transform.position, bk = -pl.transform.forward;
                    yield return View("c6_heroes", me + bk * 5f + Vector3.up * 2.6f + pl.transform.right * 2f, me + pl.transform.forward * 3f + Vector3.up * 1f, 11f);
                    float sum = 0f; int n = 0;
                    for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime) { sum += Time.unscaledDeltaTime; n++; yield return null; }
                    Log($"crowd heroes (hour {Thebes.Hour:0.0}, {crowd.Active} out): {crowd.Heroes} of {ThebesCrowd.HeroCount} taken near the player, {crowd.Rebuilt} bodies rebuilt, {crowd.Waves} waves, the worst frame of the crowd {crowd.MaxSimMs:0.00} ms; test player {pl.name} at plan ({ThebesGen.PX(pl.transform.position.x):0}, {ThebesGen.PY(pl.transform.position.z):0}); {crowd.HeroReport()}; a frame {sum / Mathf.Max(1, n) * 1000f:0.00} ms, sim+heroes {crowd.SimMs:0.00} ms");
                    cam.enabled = false;
                    float[] fm = new float[2];
                    for (int pass = 0; pass < 2; pass++)
                    {
                        crowd.NoHeroes = pass == 1; yield return Wait(1f);
                        float s2 = 0f; int n2 = 0;
                        for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime) { s2 += Time.unscaledDeltaTime; n2++; yield return null; }
                        fm[pass] = s2 / Mathf.Max(1, n2) * 1000f;
                    }
                    crowd.NoHeroes = false; cam.enabled = true;
                    Log($"crowd heroes: a frame in the market {fm[0]:0.00} ms with the {ThebesCrowd.HeroCount} heroes, {fm[1]:0.00} ms with none ({fm[0] - fm[1]:+0.00;-0.00} ms)");
                }
                // the near doing things: by the altar (benches, the altar), then among the market's stalls
                {
                    var places = new List<(string name, Vector3 at, Vector3 eye)>();
                    if (ThebesCity.Marks.TryGetValue("altar", out var alt)) { var af = ThebesCity.Faces["altar"]; places.Add(("c11_altar", alt - af * 7f, alt - af * 12f + Vector3.up * 3.5f)); }
                    Vector3 mk = ThebesGen.At(872f, 776f, 0f);
                    places.Add(("c12_puestos", mk, mk + new Vector3(-6f, 4f, -6f)));
                    if (crowd.NearestDrink(ThebesGen.At(745f, 800f, 0f), out var dr, out var df)) places.Add(("c14_fuente", dr - df * 6f, dr - df * 10f + Vector3.up * 3f));
                    if (crowd.NearestSeat(ThebesGen.At(745f, 800f, 0f), out var seat, out var sf)) places.Add(("c13_bancos", seat + sf * 5f, seat + sf * 9f + Vector3.up * 3f));
                    foreach (var (name, at, eye) in places)
                    {
                        if (name == "c14_fuente")
                        {
                            // sent there: one drinks (from the side, close)
                            ThebesDirector.Put(pl, at); yield return Wait(4f);
                            int us0 = crowd.Unstuck;
                            Fighter dk = null; for (float t = 0f; t < 25f && dk == null; t += 0.5f) { dk = crowd.SendToDrink(dr); if (dk == null) yield return Wait(0.5f); }
                            float dk0 = dk != null ? Vector3.Distance(dk.transform.position, dr) : -1f;
                            for (float t = 0f; t < 15f && dk != null && !dk.InActivity; t += 0.25f) yield return Wait(0.25f);
                            bool drinking = dk != null && dk.InActivity;
                            // where his hands come to at the top of a sip, against his jaw (his own frame: right, up, forward)
                            string hands = "";
                            var dpo = dk != null ? dk.GetComponentInChildren<Gladiator.Character.HumanoidPoser>() : null;
                            if (drinking && dpo != null && dpo.Rig != null)
                            {
                                yield return Wait(1.6f);
                                var bb = dpo.Rig.Bones; float best = -9f; Vector3 rel = Vector3.zero, grip0 = Vector3.zero;
                                for (float t = 0f; t < 4f; t += Time.deltaTime)
                                {
                                    Vector3 g = (Vector3.Lerp(bb[Gladiator.Character.SomaSkeleton.RightHand].position, bb[Gladiator.Character.SomaSkeleton.RightHandMiddleEnd].position, 0.45f)
                                               + Vector3.Lerp(bb[Gladiator.Character.SomaSkeleton.LeftHand].position, bb[Gladiator.Character.SomaSkeleton.LeftHandMiddleEnd].position, 0.45f)) * 0.5f;
                                    Vector3 rp = dk.transform.InverseTransformPoint(g);
                                    if (rp.y > best) { best = rp.y; rel = dk.transform.InverseTransformDirection(g - bb[Gladiator.Character.SomaSkeleton.Jaw].position); grip0 = rp; }
                                    yield return null;
                                }
                                Vector3 lowest = Vector3.one * 9f;
                                for (float t = 0f; t < 2.2f; t += Time.deltaTime)
                                {
                                    Vector3 g = Vector3.Lerp(bb[Gladiator.Character.SomaSkeleton.RightHand].position, bb[Gladiator.Character.SomaSkeleton.RightHandMiddleEnd].position, 0.45f);
                                    Vector3 rp = dk.transform.InverseTransformPoint(g); if (rp.y < lowest.y) lowest = rp;
                                    yield return null;
                                }
                                Vector3 jw = dk.transform.InverseTransformPoint(bb[Gladiator.Character.SomaSkeleton.Jaw].position);
                                hands = $"; at the top the hands at {grip0:F2} (from his feet), {rel:F2} from the jaw (jaw at {jw:F2}); at the bottom the right hand at {lowest:F2}";
                            }
                            cam.enabled = false;
                            for (int k3 = 0; k3 < 3; k3++)
                            {
                                Vector3 side = Vector3.Cross(Vector3.up, df);
                                Vector3 fp2 = dk != null ? dk.transform.position : dr;
                                cam.transform.position = fp2 + side * 2.4f - df * 0.6f + Vector3.up * 1.3f;
                                cam.transform.rotation = Quaternion.LookRotation(fp2 + df * 0.3f + Vector3.up * 0.75f - cam.transform.position);
                                yield return Wait(k3 == 0 ? 1.6f : 0.7f);
                                yield return Shot("c14_bebe" + k3);
                            }
                            cam.enabled = true;
                            Log($"crowd drink: {crowd.LastSendWhy}; sent {(dk != null ? dk.DisplayName : "nobody")}, drinking={drinking} ({(dk != null ? Fighter.ActivityNames[Mathf.Clamp(dk.ActivityKind, 0, Fighter.ActivityKinds - 1)] : "-")}), {(dk != null ? (dk.transform.position - dr).magnitude : -1f):0.00} m from the place (from {dk0:0.0} m; {crowd.Unstuck - us0} gave up stuck){hands}");
                            continue;
                        }
                        int s0 = crowd.Sat, b0 = crowd.Browsed, p0 = crowd.Prayed, d0 = crowd.Drank;
                        ThebesDirector.Put(pl, at);
                        yield return Wait(30f);
                        cam.enabled = false; cam.transform.position = eye; cam.transform.rotation = Quaternion.LookRotation(at + Vector3.up - eye);
                        yield return Wait(0.6f);
                        yield return Shot(name);
                        cam.enabled = true;
                        Log($"crowd doings at {name}: {crowd.Spots} places in all; in 30 s sat {crowd.Sat - s0}, looked at stalls {crowd.Browsed - b0}, prayed {crowd.Prayed - p0}, drank {crowd.Drank - d0}; now {crowd.DoingNow} at something of {crowd.Heroes} whole near");
                    }
                }
                // young and old in the market, at a man's eye height
                {
                    Vector3 mk2 = ThebesGen.At(872f, 776f, 0f);
                    ThebesDirector.Put(pl, mk2); yield return Wait(6f);
                    cam.enabled = false;
                    for (int ek = 0; ek < 2; ek++)
                    {
                        Vector3 from = mk2 + new Vector3(ek == 0 ? -9f : 9f, 1.6f, -9f);
                        cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(mk2 + Vector3.up * 0.8f - from);
                        yield return Wait(0.5f); yield return Shot("c17_edades" + ek);
                    }
                    // close: an old one and a child (the first found near), from in front
                    for (int ek = 0; ek < 2; ek++)
                    {
                        Fighter who = null; for (float t = 0f; t < 20f && who == null; t += 0.5f) { who = crowd.HeroOfAge(ek == 1); if (who == null) yield return Wait(0.5f); }
                        if (who == null) { Log($"crowd ages: no {(ek == 1 ? "child" : "old one")} near"); continue; }
                        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
                        {
                            Vector3 at = who.transform.position + Vector3.up * 0.9f, from = at + who.transform.forward * 2.6f + who.transform.right * 0.8f + Vector3.up * 0.3f;
                            cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(at - from); yield return null;
                        }
                        var wr = who.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
                        Log($"crowd ages: {(ek == 1 ? "a child" : "an old one")} {who.name}, {wr?.Height:0.00} m tall");
                        yield return Shot(ek == 1 ? "c18_nino" : "c18_viejo");
                    }
                    cam.enabled = true;
                    Log("crowd ages: " + crowd.Ages());
                }
                // walking through the market for a minute: how often one greets him, and nobody turning on the spot
                {
                    Vector3 a0 = ThebesGen.At(850f, 760f, 0f), a1 = ThebesGen.At(900f, 800f, 0f);
                    ThebesDirector.Put(pl, a0); yield return Wait(3f);
                    int w0 = crowd.Waves, spinMax = 0, spinSum = 0, checks = 0; float walked = 0f; Vector3 lastP = pl.transform.position;
                    var ppc = pl.GetComponent<Gladiator.Combat.PlayerController>(); if (ppc != null) ppc.enabled = false;
                    for (float t = 0f; t < 60f; t += Time.deltaTime)
                    {
                        Vector3 to = ((int)(t / 15f) % 2 == 0 ? a1 : a0) - pl.transform.position; to.y = 0f;
                        if (to.magnitude > 1f) { pl.WalkMode = true; pl.Move(to.normalized); pl.SetFacing(to); } else pl.Move(Vector3.zero);
                        Vector3 d = pl.transform.position - lastP; d.y = 0f; if (d.magnitude < 3f) walked += d.magnitude; lastP = pl.transform.position;
                        if ((int)((t + Time.deltaTime) / 1.5f) != (int)(t / 1.5f)) { int sN = crowd.Spinning(); spinMax = Mathf.Max(spinMax, sN); spinSum += sN; checks++; }
                        yield return null;
                    }
                    pl.Move(Vector3.zero); if (ppc != null) ppc.enabled = true;
                    Log($"crowd walk: {walked:0} m walked in the market in 60 s, {crowd.Waves - w0} greeted him (one each 30 m at most); turning on the spot: at worst {spinMax} at once, {spinSum} sightings in {checks} checks; {crowd.Heroes} whole near");
                }
                // by the tavern: nobody against its walls
                {
                    var tc = crowd.GoalCentre("tavern");
                    if (tc != null)
                    {
                        int u0 = crowd.Unstuck;
                        ThebesDirector.Put(pl, tc.Value);
                        yield return Wait(25f);
                        int walls = crowd.AgainstWalls(tc.Value, 25f);
                        cam.enabled = false; cam.transform.position = tc.Value + new Vector3(-10f, 12f, -10f); cam.transform.rotation = Quaternion.LookRotation(tc.Value - cam.transform.position);
                        yield return Wait(0.6f); yield return Shot("c16_taberna"); cam.enabled = true;
                        Log($"crowd by the walls: at the tavern {walls} within 25 cm of a wall (within 25 m), {crowd.Unstuck - u0} whole ones turned about when stuck; {crowd.EdgeCells} cells beside a wall in the plan; {crowd.Heroes} whole near");
                    }
                }
                // one with a jar on his shoulder, close (a whole fighter), and the jars far off (baked)
                {
                    ThebesDirector.Put(pl, ThebesGen.At(872f, 776f, 0f));
                    Fighter jf = null;
                    for (float t = 0f; t < 20f && jf == null; t += 0.5f)
                    {
                        foreach (var f in Fighter.All) { if (f == null || f == pl || !f.Civilian) continue; var j = f.transform.Find("jar_small"); if (j != null && j.gameObject.activeSelf) { jf = f; break; } }
                        if (jf == null) yield return Wait(0.5f);
                    }
                    if (jf != null)
                    {
                        cam.enabled = false;
                        for (int k2 = 0; k2 < 2; k2++)
                        {
                            Vector3 fp = jf.transform.position;
                            cam.transform.position = fp + jf.transform.forward * 2.6f + jf.transform.right * -1.4f + Vector3.up * 1.7f;
                            cam.transform.rotation = Quaternion.LookRotation(fp + Vector3.up * 1.3f - cam.transform.position);
                            yield return Wait(0.05f);
                            yield return Shot("c15_jarra" + k2);
                            yield return Wait(0.6f);
                        }
                        cam.enabled = true;
                    }
                    Log($"crowd jars: a whole fighter with one found={jf != null}");
                }
                // a scare in the market: who runs, who looks, and after a while all back to their ways
                {
                    crowd.MaxSimMs = 0f;
                    Vector3 at = ThebesGen.At(745f, 800f, 0f);
                    cam.enabled = false;
                    cam.transform.position = ThebesGen.At(712f, 768f, 16f); cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
                    yield return Wait(1f);
                    yield return Shot("c7_antes_del_susto");
                    var a0 = crowd.Afraid();
                    crowd.Scare(at, 8f);
                    yield return Wait(1.2f);
                    var a1 = crowd.Afraid();
                    yield return Shot("c8_huyen");
                    yield return Wait(2.5f);
                    var a2 = crowd.Afraid();
                    yield return Shot("c9_miran");
                    yield return Wait(20f);
                    var a3 = crowd.Afraid();
                    cam.enabled = true;
                    Log($"crowd scare: before {a0.flee} running/{a0.look} looking; at 1.2 s {a1.flee}/{a1.look}; at 3.7 s {a2.flee}/{a2.look}; at 24 s {a3.flee}/{a3.look}; the worst frame of the crowd {crowd.MaxSimMs:0.00} ms; the flee field made in {crowd.ScareMs:0.00} ms");
                }
                // far off they thin out (gone at ThebesSight.FadeTo); at dusk they go home only where unseen
                {
                    cam.enabled = false;
                    cam.transform.position = ThebesGen.At(640f, 800f, 2.5f); cam.transform.rotation = Quaternion.LookRotation(ThebesGen.At(760f, 800f, 1.2f) - cam.transform.position);
                    yield return Wait(1f);
                    yield return Shot("c10_lejos");
                    string dusk = "";
                    crowd.HourOverride = 21.5f;
                    for (int dk = 0; dk < 4; dk++) { dusk += $" [{dk * 2} s: should be out {crowd.Active}, moved {crowd.Simulated}, drawn {crowd.Drawn}]"; yield return Wait(2f); }
                    cam.transform.rotation = Quaternion.LookRotation(-cam.transform.forward);
                    yield return Wait(1f);
                    dusk += $" [turned away: moved {crowd.Simulated}, drawn {crowd.Drawn}]";
                    cam.transform.rotation = Quaternion.LookRotation(-cam.transform.forward);
                    yield return Wait(1f);
                    dusk += $" [looking again: moved {crowd.Simulated}, drawn {crowd.Drawn}]";
                    crowd.HourOverride = 11f;
                    yield return Wait(1f);
                    dusk += $" [day again: should be out {crowd.Active}, moved {crowd.Simulated}, drawn {crowd.Drawn}]";
                    cam.enabled = true;
                    Log($"crowd dusk (fade {ThebesSight.FadeFrom}-{ThebesSight.FadeTo} m):{dusk}");
                }
                float simMax = 0f, simSum = 0f; int frames = 0;
                for (float t = 0f; t < 5f; t += Time.unscaledDeltaTime) { simSum += crowd.SimMs; simMax = Mathf.Max(simMax, crowd.SimMs); frames++; yield return null; }
                Log($"crowd: {crowd.Count} people, plan {crowd.OpenCells} cells in {crowd.BuildSeconds:0.0} s, sim {simSum / Mathf.Max(1, frames):0.00} ms (max {simMax:0.00}), draw {crowd.DrawMs:0.00} ms, {1f / Mathf.Max(1e-4f, Time.smoothDeltaTime):0} fps");
                ThebesDirector.Hold = false;
            }
            if (System.Array.IndexOf(a, "-ch2torch") < 0) yield break;
            // the torches and Atagino's garden, at eye height by day and by night
            Log($"torches: {ThebesCity.DoorTorches} by the doors, {ThebesCity.RoadPosts.Count} on poles, {ThebesCity.Torches.Count} flames in all; {ThebesLamps.Spots.Count} spots for {ThebesLamps.Pool} lights");
            var views = new (string n, Vector3 eye, Vector3 at)[]
            {
                ("g1_jardin_entrada", ThebesGen.At(1045f, 1031f, 4.5f), ThebesGen.At(1045f, 1060f, 1.5f)),
                ("g2_jardin_fuente", ThebesGen.At(1022f, 1041f, 4f), ThebesGen.At(1006f, 1054f, 1f)),
                ("g3_jardin_olivar", ThebesGen.At(994f, 1122f, 4f), ThebesGen.At(1018f, 1088f, 1f)),
                ("g4_jardin_alto", ThebesGen.At(1000f, 1015f, 50f), ThebesGen.At(1045f, 1080f, 0f)),
                ("g5_detras_casa", ThebesGen.At(1060f, 1113f, 7f), ThebesGen.At(1046f, 1088f, 1f)),
                ("g6_puerta_atagino", ThebesGen.At(1045f, 1061.5f, 2.2f), ThebesGen.At(1045f, 1067f, 2f)),
                ("g7_casa_esquina", ThebesGen.At(1084f, 1043f, 3f), ThebesGen.At(1104f, 1050f, 2f)),
            };
            foreach (var v in views) yield return View(v.n, v.eye, v.at, 12f);
            foreach (var v in views) { yield return View(v.n + "_noche", v.eye, v.at, 21.5f); Log($"{v.n}: {ThebesLamps.Lit} torch lights on"); }
        }

        /// <summary>"-ch2ring": the two new taverns (wine at a counter) and the boxers' pit: a fight lost (the player does
        /// nothing), one won, a bet on two of the pit's men; the pit closed at night.</summary>
        IEnumerator RingRun()
        {
            var M = ThebesCity.Marks; var F = ThebesCity.Faces; var L = ThebesInnLife.Instance;
            if (L == null || !M.ContainsKey("ring_boss") || !M.ContainsKey("inn_parra_keeper") || !M.ContainsKey("inn_tuerto_keeper")) { Log("FAIL ring: the taverns or the pit are missing"); yield break; }
            D.DebugFact("rope"); D.DebugFact("tavern");
            Thebes.Hour = 15f; DayNightCycle.ForcedHour = 15f;
            Chapter1Loot.Drachmas = 60;
            var hud = FindAnyObjectByType<GameHUD>();
            // the Vine: outside, inside; a cup of wine
            ThebesDirector.Put(pl, M["inn_parra_door"]); yield return Wait(2.5f);
            { Vector3 d = M["inn_parra_door"], o = -F["inn_parra_door"]; Vector3 rt = Vector3.Cross(Vector3.up, o); yield return View("r1_taberna_parra_fuera", d + o * 12f + rt * 7f + Vector3.up * 10f, d - o * 7f, 15f); }
            { Vector3 a = M["inn_parra_in"]; yield return View("r2_taberna_parra_dentro", a + new Vector3(5.5f, 2.3f, -0.5f), M["inn_parra_keeper"] + Vector3.up * 0.8f, 15f); }
            { Vector3 d = M["inn_parra_door"], o = -F["inn_parra_door"]; Vector3 rt = Vector3.Cross(Vector3.up, o); yield return View("r2b_patio_parra", d - o * 9.8f + rt * 3.5f + Vector3.up * 2.4f, d - o * 3f - rt * 2f + Vector3.up * 0.6f, 15f); }
            pl.Health.TakeDamage(pl.Health.Max * 0.5f);
            float h0 = pl.Health.Current;
            bool wine = L.Order(0, 2, 0.25f);
            Log((wine && Chapter1Loot.Drachmas == 58 && pl.Health.Current > h0 ? "" : "FAIL ") + $"inns: wine at the Vine: paid={wine}, purse {Chapter1Loot.Drachmas} (expected 58), health {h0:0} -> {pl.Health.Current:0}");
            // the One-Eyed's
            ThebesDirector.Put(pl, M["inn_tuerto_door"]); yield return Wait(2.5f);
            yield return View("r3_taberna_tuerto_fuera", ThebesGen.At(968f, 924f, 4f), ThebesGen.At(984f, 918f, 1.5f), 15f);
            { Vector3 a = M["inn_tuerto_in"]; yield return View("r4_taberna_tuerto_dentro", a + F["inn_tuerto_in"] * -1.2f + Vector3.up * 2f + Vector3.Cross(Vector3.up, F["inn_tuerto_in"]) * 1.5f, M["inn_tuerto_keeper"] + Vector3.up * 0.8f, 15f); }
            // the pit: E at Lisandro
            ThebesDirector.Put(pl, M["ring_boss"] + F["ring_boss"] * 1.8f); yield return Wait(2.5f);
            string said = hud != null ? hud.PromptOverride : null;
            Log((said != null && said.Contains("HIPODAMO") ? "" : "FAIL ") + $"pit: by Lisandro E says '{said}'; {L.Rivals.Count} boxers (expected 4)");
            yield return View("r5_foso", ThebesGen.At(550f, 908f, 9f), ThebesGen.At(570f, 920f, 0f), 15f);
            // a fight lost: the player does nothing against the Bull
            int d0 = Chapter1Loot.Drachmas;
            L.StartFight(3, 10);
            for (float t = 0f; t < 8f; t += 0.5f) yield return Wait(0.5f);
            { Vector3 c = M["ring_center"]; yield return View("r6_pelea", c + new Vector3(-7f, 3.5f, -5f), c + Vector3.up, 15f); }
            for (float t = 0f; t < 170f && ThebesInnLife.Busy; t += 0.5f) yield return Wait(0.5f);
            var b1 = L.Last;
            Log((b1 != null && !b1.Won && Chapter1Loot.Drachmas == d0 - 10 ? "" : "FAIL ") + $"pit: against Brias doing nothing: '{b1?.Result}' won={b1?.Won} in {b1?.T:0} s; purse {d0} -> {Chapter1Loot.Drachmas} (expected -10); health {pl.Health.Normalized:0.00}");
            yield return Wait(4.5f);
            // a fight won: Damon worn out (the blows given here by hand)
            d0 = Chapter1Loot.Drachmas;
            L.StartFight(0, 10);
            yield return Wait(3f);
            var dm = L.Rivals[0].F; dm.Health.TakeDamage(dm.Health.Max * 0.85f);
            for (float t = 0f; t < 10f && ThebesInnLife.Busy; t += 0.5f) yield return Wait(0.5f);
            var b2 = L.Last;
            Log((b2 != null && b2.Won && Chapter1Loot.Drachmas == d0 - 10 + 15 ? "" : "FAIL ") + $"pit: against Damon, worn out: '{b2?.Result}' won={b2?.Won}; purse {d0} -> {Chapter1Loot.Drachmas} (expected +5)");
            yield return Wait(4.5f);
            // a bet on two of them: the Bull against Damon, 10 on the Bull
            d0 = Chapter1Loot.Drachmas;
            var (oa, ob) = ThebesInnLife.OddsOf(L.Rivals[0], L.Rivals[3]);
            L.StartBet(0, 3, 3, 10);
            for (float t = 0f; t < 10f; t += 0.5f) yield return Wait(0.5f);
            { Vector3 c = M["ring_center"]; yield return View("r7_apuesta", c + new Vector3(6f, 3f, 6f), c + Vector3.up, 15f); }
            for (float t = 0f; t < 140f && ThebesInnLife.Busy; t += 0.5f) yield return Wait(0.5f);
            var b3 = L.Last;
            int want = b3 != null && b3.Won ? d0 - 10 + Mathf.RoundToInt(10 * ob) : d0 - 10;
            Log((b3 != null && b3 != b2 && Chapter1Loot.Drachmas == want ? "" : "FAIL ") + $"pit: 10 on Brias against Damon (odds x{oa:0.0} / x{ob:0.0}): '{b3?.Result}' in {b3?.T:0} s; purse {d0} -> {Chapter1Loot.Drachmas} (expected {want})");
            yield return Wait(4.5f);
            // at night the pit closes
            Thebes.Hour = 23.5f; DayNightCycle.ForcedHour = 23.5f;
            yield return Wait(1.5f);
            string w2 = null; System.Action a2 = null; L.Offer(L.Boss != null ? L.Boss.transform.position : pl.transform.position, ref w2, ref a2);
            Log((L.Boss != null && !L.Boss.gameObject.activeSelf && w2 == null ? "" : "FAIL ") + $"pit: at night closed: Lisandro there={(L.Boss != null && L.Boss.gameObject.activeSelf)}, E offers '{w2}'");
        }

        /// <summary>"-ch2edit": the map editor (F2): a road drawn, moved, its kind changed, undone and redone, saved to a test
        /// file and applied (Thebes built again from it); the file then goes.</summary>
        IEnumerator EditRun()
        {
            var E = ThebesEditor.Instance;
            if (E == null) { Log("FAIL edit: no editor"); yield break; }
            Log($"edit: map from file={ThebesMapFile.FromFile}, {ThebesGen.Roads.Length} roads");
            E.Open();
            yield return Wait(0.5f);
            void Look(float X, float Y, float size) { E.Cam.transform.position = ThebesGen.Flat(X, Y) + Vector3.up * 700f; E.Cam.orthographicSize = size; }
            Look(745f, 860f, 330f);
            yield return Wait(0.6f); yield return Shot("edit_01_tebas");
            int n0 = E.RoadCount;
            int i = E.AddRoad("tierra", new[] { new Vector2(600f, 420f), new Vector2(660f, 445f), new Vector2(720f, 430f) });
            string id = E.RoadAt(i).id;
            E.MovePoint(i, 1, new Vector2(660f, 470f));
            E.SetKind(i, "calle");
            bool ok = E.RoadCount == n0 + 1 && E.RoadAt(i).kind == "calle" && Mathf.Approximately(E.RoadAt(i).width, 5f) && E.RoadAt(i).pts[1].y > 465f;
            E.Undo();
            ok &= E.RoadAt(i).kind == "tierra";
            E.Undo();
            ok &= E.RoadAt(i).pts[1].y < 450f;
            E.Redo(); E.Redo();
            ok &= E.RoadAt(i).kind == "calle" && E.RoadAt(i).pts[1].y > 465f;
            E.InsertPoint(i, 0, new Vector2(630f, 470f));
            ok &= E.RoadAt(i).pts.Count == 4;
            E.DeletePoint(i, 1);
            ok &= E.RoadAt(i).pts.Count == 3;
            int s = E.IndexOf("s_ring"); if (s < 0) s = 0;
            E.DeleteRoad(s); ok &= E.RoadCount == n0;
            E.Undo(); ok &= E.RoadCount == n0 + 1 && E.IndexOf("s_ring") >= 0;
            i = E.IndexOf(id);
            Log((ok ? "" : "FAIL ") + $"edit: road {id} added, moved, kind changed, undone and redone, a point in and out, a road out and back: {E.RoadCount} roads");
            Look(670f, 450f, 70f);
            yield return Wait(0.5f); yield return Shot("edit_02_camino_nuevo");
            // the houses: fixed, one moved and turned, one gone, a noble one added (out on the plain by the new road)
            int placed = ThebesCity.Placed.Count, homes0 = ThebesCity.Placed.FindAll(h => h.kind == "entrable").Count;
            E.FixHouses();
            bool okh = E.HousesFixed && E.HouseCount == placed;
            var h0 = E.HouseAt(0); Vector2 to0 = new Vector2(h0.x + 4f, h0.y); float yaw0 = h0.yaw;
            E.MoveHouse(0, to0); E.TurnHouse(0, 15f);
            int gone = E.HouseAt(1).kind == "entrable" ? 2 : 1; E.DeleteHouse(gone);
            int nh = E.AddHouse("noble", new Vector2(640f, 500f), 90f);
            okh &= E.HouseCount == placed && E.HouseAt(nh).kind == "noble" && Mathf.Approximately(E.HouseAt(0).x, Mathf.Round(to0.x * 2f) / 2f);
            Log((okh ? "" : "FAIL ") + $"edit: {placed} houses fixed ({homes0} to walk into); the first moved 4 m and turned, one taken away, a noble one added: {E.HouseCount}");
            Look(h0.x, h0.y, 40f); E.HousesTool();
            yield return Wait(0.5f); yield return Shot("edit_02b_casas");
            // trees and things: a row of olives, a brazier, a statue, one moved, one taken away
            int p0 = E.PropCount;
            for (int t = 0; t < 5; t++) E.AddProp("olive_tree", new Vector2(600f + t * 5f, 470f), 0f);
            E.AddProp("cypress_tree", new Vector2(630f, 470f), 0f);
            int br = E.AddProp("brasero", new Vector2(612f, 478f), 0f);
            int st = E.AddProp("statue_athena", new Vector2(620f, 480f), 180f);
            E.MoveProp(st, new Vector2(622f, 482f)); E.TurnProp(st, 15f);
            E.DeleteProp(0);
            bool okp = E.PropCount == p0 + 7 && Mathf.Abs(E.PropAt(E.PropCount - 1).x - 622f) < 0.01f;
            Log((okp ? "" : "FAIL ") + $"edit: trees and things: {E.PropCount - p0} put (5 olives, a cypress, a brazier, a statue; one taken away)");
            // one of each new model, on the open field south of the wall (fences and the hedge three pieces in a row)
            int ps = E.PropCount; Vector3 wallTorch = Vector3.zero, wallLook = Vector3.forward;
            {
                string[] r1 = { "fountain_big", "fountain_mid", "fountain_small", "well_small", "well_big", "well_roof", "bucket" };
                float[] x1 = { 594f, 603f, 609f, 614f, 619f, 625f, 629f };
                for (int t = 0; t < r1.Length; t++) E.AddProp(r1[t], new Vector2(x1[t], 492f), 180f);
                E.AddProp("oak_tree", new Vector2(580f, 494f), 0f);
                string[] fs = { "fence_stone", "fence_wood", "fence_iron", "hedge" };
                for (int f = 0; f < fs.Length; f++) for (int t = 0; t < 3; t++) E.AddProp(fs[f], new Vector2(591f + f * 7.5f + t * 2f, 500f), 0f);
                string[] bs = { "bench_stone", "bench_wood", "bench_mix" };
                for (int t = 0; t < bs.Length; t++) E.AddProp(bs[t], new Vector2(624f + t * 3f, 502f), 180f);
                string[] r3 = { "flowerbed", "flowers", "grass_tuft", "planter_round", "planter_square", "pot_plant", "pot_flowers", "pot_big", "jar_small", "jar_big", "greek_amphora" };
                float[] x3 = { 592f, 595f, 597f, 601f, 606f, 609f, 610.5f, 612f, 614f, 615.5f, 617.3f };
                for (int t = 0; t < r3.Length; t++) E.AddProp(r3[t], new Vector2(x3[t], 507f), 180f);
                // the two squares, whole
                E.PutSet("set_plazuela", new Vector2(612f, 534f), 0f);
                E.PutSet("set_plazuela_fuente", new Vector2(642f, 534f), 0f);
                // lights round the fountain's square; a wall torch on the first house's front
                E.AddProp("fountain_small", new Vector2(670f, 512f), 180f);
                E.AddProp("torch_ground", new Vector2(667.5f, 525f), 0f); E.AddProp("torch_ground", new Vector2(672.5f, 525f), 0f);
                E.AddProp("lamp_post", new Vector2(665f, 507f), 90f); E.AddProp("lamp_bronze", new Vector2(675f, 507f), 0f);
            }
            {
                var h = E.HouseAt(0); var q = Quaternion.Euler(0f, h.yaw, 0f);
                Vector3 fw = ThebesGen.Flat(h.x, h.y) + q * new Vector3(1f, 0f, h.d * 0.5f + 0.8f);
                bool snapped = E.WallSnap(new Vector2(ThebesGen.PX(fw.x), ThebesGen.PY(fw.z)), out var wat, out float wyaw);
                Vector3 onWall = ThebesGen.Flat(wat.x, wat.y), front = ThebesGen.Flat(h.x, h.y) + q * new Vector3(1f, 0f, h.d * 0.5f);
                bool okw = snapped && Mathf.Abs(Mathf.DeltaAngle(wyaw, h.yaw)) < 1f && (onWall - front).magnitude < 0.2f;
                Log((okw ? "" : "FAIL ") + $"edit: a wall torch by a house's front: on its wall={snapped}, looking {wyaw:0} (the house {h.yaw:0}), {(onWall - front).magnitude:0.00} m from the wall");
                E.AddProp("torch_wall", wat, wyaw);
                wallTorch = onWall + Vector3.up * ThebesGen.HeightAt(onWall.x, onWall.z); wallLook = q * Vector3.forward;
            }
            // painted floors: flagstones from the south to the fountain, cobbles round it, beaten earth to the other square; a spot erased
            int s0 = E.StrokeCount;
            {
                E.PaintStroke("lajas", 1.25f, new[] { new Vector2(670f, 533f), new Vector2(670f, 515.5f) });
                var ring = new List<Vector2>(); for (int a = 0; a <= 24; a++) { float r = a / 24f * Mathf.PI * 2f; ring.Add(new Vector2(670f + Mathf.Sin(r) * 2.7f, 512f - Mathf.Cos(r) * 2.7f)); }
                E.PaintStroke("empedrado", 0.9f, ring);
                E.PaintStroke("tierra", 1f, new[] { new Vector2(667f, 512f), new Vector2(660f, 513f), new Vector2(652f, 512f) });
                E.PaintStroke("borrar", 0.8f, new[] { new Vector2(656f, 512.5f) });
                Log((E.StrokeCount == s0 + 4 ? "" : "FAIL ") + $"edit: floors painted: {E.StrokeCount - s0} strokes (expected 4)");
            }
            {
            }
            int nShow = E.PropCount - ps;
            Look(612f, 498f, 22f); E.PropsTool();
            yield return Wait(0.5f); yield return Shot("edit_02d_modelos");
            Look(627f, 534f, 22f); E.PropsTool();
            yield return Wait(0.5f); yield return Shot("edit_02e_plazas");
            Look(664f, 520f, 18f); E.PaintTool();
            yield return Wait(0.5f); yield return Shot("edit_02f_pisos_pincel");
            Look(615f, 476f, 25f); E.PropsTool();
            yield return Wait(0.5f); yield return Shot("edit_02c_arboles");
            var before = ThebesDirector.Instance;
            E.Apply();
            float t0 = Time.realtimeSinceStartup;
            while ((ThebesDirector.Instance == null || ThebesDirector.Instance == before || !ThebesEditor.IsOpen) && Time.realtimeSinceStartup - t0 < 90f) yield return null;
            yield return Wait(3f);
            E = ThebesEditor.Instance;
            ThebesGen.Line nl = null; foreach (var l in ThebesGen.Roads) if (l.Id == id) nl = l;
            bool ok2 = ThebesMapFile.FromFile && E != null && ThebesEditor.IsOpen && nl != null && nl.Paved && nl.Rank == 1 && nl.Pts.Length == 3;
            {
                var fx = ThebesMapFile.FixedHouses;
                int ground = 0; foreach (var hm in ThebesCity.Homes) if (hm.Floor == 0) ground++;
                bool moved = fx != null && fx.Count > 0 && Mathf.Abs(fx[0].x - Mathf.Round(to0.x * 2f) / 2f) < 0.01f && Mathf.Abs(Mathf.DeltaAngle(fx[0].yaw, yaw0 + 15f)) < 0.1f;
                bool okh2 = fx != null && fx.Count == placed && ThebesCity.Placed.Count == placed && moved && fx.Exists(h => h.kind == "noble" && Mathf.Abs(h.x - 640f) < 0.01f) && ground == homes0;
                var pr = ThebesMapFile.Props;
                bool okp2 = pr != null && pr.Count == p0 + 7 + nShow && pr.Exists(p => p.kind == "statue_athena" && Mathf.Abs(p.x - 622f) < 0.01f) && pr.Exists(p => p.kind == "brasero");
                Log((okp2 ? "" : "FAIL ") + $"edit: trees and things from the map: {(pr != null ? pr.Count : 0)} (expected {p0 + 7 + nShow})");
                Log((okh2 ? "" : "FAIL ") + $"edit: houses from the map: {(fx != null ? fx.Count : 0)} fixed, {ThebesCity.Placed.Count} raised, the first where it was moved={moved}; {ground} homes to walk into (expected {homes0})");
            }
            {
                var fl = ThebesMapFile.Strokes;
                var cells = ThebesCity.RasterFloors(fl);
                long Key(float X, float Y) => ((long)Mathf.FloorToInt(X / ThebesCity.FloorCell) << 32) | (uint)Mathf.FloorToInt(Y / ThebesCity.FloorCell);
                cells.TryGetValue(Key(670.1f, 528.1f), out byte kLaja); cells.TryGetValue(Key(662.1f, 512.8f), out byte kTierra);
                bool erased = !cells.ContainsKey(Key(656.1f, 512.6f));
                int lit = 0; foreach (var p in ThebesMapFile.Props) if (ThebesProps.Lit(p.kind, out _, out _, out _, out _)) lit++;
                bool okf = fl != null && fl.Count == E.StrokeCount && cells.Count > 500 && kLaja == 1 && kTierra == 3 && erased && GameObject.Find("PaintedFloors") != null && lit >= 5;
                Log((okf ? "" : "FAIL ") + $"edit: floors from the map: {(fl != null ? fl.Count : 0)} strokes, {cells.Count} cells; flagstones on the way in={kLaja == 1}, earth to the olive={kTierra == 3}, the spot erased={erased}; {lit} torches and lamps");
            }
            Log((ok2 ? "" : "FAIL ") + $"edit: applied, Thebes again from the file: from file={ThebesMapFile.FromFile}, {ThebesGen.Roads.Length} roads, {id} {(nl != null ? (nl.Paved ? "paved rank " + nl.Rank : "dirt") : "missing")}; editor open again={ThebesEditor.IsOpen}; {ThebesCity.Houses} houses");
            if (E != null && E.Cam != null)
            {
                yield return Wait(0.5f); yield return Shot("edit_03_aplicado");
                E.Close();
                cam = FindAnyObjectByType<ArenaCamera>(); D = ThebesDirector.Instance; pl = FindAnyObjectByType<ArenaBootstrap>()?.Player;
                foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
                yield return View("edit_04_camino_en_el_juego", ThebesGen.At(640f, 500f, 25f), ThebesGen.At(660f, 455f, 0f), 11f);
                yield return View("edit_05_arboles_en_el_juego", ThebesGen.At(612f, 497f, 6f), ThebesGen.At(615f, 474f, 1.5f), 11f);
                yield return View("edit_06_modelos_agua", ThebesGen.At(611f, 504f, 5f), ThebesGen.At(611f, 492f, 0.5f), 11f);
                yield return View("edit_07_modelos_cercas", ThebesGen.At(608f, 512f, 3.5f), ThebesGen.At(608f, 501f, 0.3f), 11f);
                yield return View("edit_08_modelos_jardin", ThebesGen.At(604f, 514f, 2.6f), ThebesGen.At(604f, 507f, 0f), 11f);
                yield return View("edit_09_roble_cantero", ThebesGen.At(580f, 506f, 4f), ThebesGen.At(580f, 494f, 2f), 11f);
                yield return View("edit_10_pozos_cerca", ThebesGen.At(621f, 498f, 2.6f), ThebesGen.At(621f, 492f, 0.6f), 11f);
                yield return View("edit_11_macetas_jarrones", ThebesGen.At(613.5f, 510.5f, 1.6f), ThebesGen.At(613.5f, 507f, 0.4f), 11f);
                yield return View("edit_12_plazuela", ThebesGen.At(612f, 515f, 13f), ThebesGen.At(612f, 536f, 0f), 11f);
                yield return View("edit_13_plazuela_cerca", ThebesGen.At(622f, 544f, 2.2f), ThebesGen.At(610f, 532f, 1.2f), 11f);
                yield return View("edit_14_plazuela_fuente", ThebesGen.At(642f, 515f, 13f), ThebesGen.At(642f, 536f, 0f), 11f);
                yield return View("edit_15_pisos", ThebesGen.At(682f, 538f, 9f), ThebesGen.At(667f, 514f, 0f), 11f);
                yield return View("edit_16_pisos_cerca", ThebesGen.At(673f, 532f, 2f), ThebesGen.At(669f, 517f, 0.2f), 11f);
                yield return View("edit_17_luces_noche", ThebesGen.At(682f, 538f, 6f), ThebesGen.At(669f, 514f, 1f), 21.5f);
                yield return View("edit_18_antorcha_pared", wallTorch + wallLook * 5f + Vector3.up * 2.4f + Vector3.Cross(Vector3.up, wallLook) * 2f, wallTorch + Vector3.up * 2f, 21.5f);
                yield return View("edit_19_faroles_noche", ThebesGen.At(670f, 499f, 2.5f), ThebesGen.At(670f, 508f, 1.2f), 21.5f);
            }
            if (System.IO.File.Exists(ThebesMapFile.FilePath)) System.IO.File.Delete(ThebesMapFile.FilePath);
            ThebesMapFile.PathOverride = null;
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            ChapterSave.ClearTest();
            if (Arg("-ch2edit"))
            {
                ThebesMapFile.PathOverride = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "mapas", "tebas_prueba.json");
                if (System.IO.File.Exists(ThebesMapFile.PathOverride)) System.IO.File.Delete(ThebesMapFile.PathOverride);
            }
            float t0 = Time.realtimeSinceStartup;
            var wa = System.Environment.GetCommandLineArgs(); int wk = System.Array.IndexOf(wa, "-ch2way");
            if (Arg("-ch2wall")) Thebes.FromMenu(); else Thebes.StartOffline(wk >= 0 && wk + 1 < wa.Length ? wa[wk + 1] : "cart");
            while (ThebesDirector.Instance == null && Time.realtimeSinceStartup - t0 < 90f) yield return null;
            yield return Wait(3f);
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            pl = boot != null ? boot.Player : null;
            cam = FindAnyObjectByType<ArenaCamera>();
            D = ThebesDirector.Instance; Wt = ThebesWatch.Instance;
            if (pl == null || cam == null || D == null) { Log("FAIL no player"); Application.Quit(1); yield break; }
            Log($"loaded in {Time.realtimeSinceStartup - t0:0.0} s; player at {pl.transform.position} ground {ThebesGen.HeightAt(pl.transform.position.x, pl.transform.position.z):0.00} grounded={pl.IsGrounded}; {ThebesCity.Houses} houses, {ThebesCity.Towers} towers, {ThebesLand.Trees} trees, {Wt.Guards.Count} guards; day {Thebes.Day} {Journey.Clock(Thebes.Hour)} night={Thebes.Night}");
            if (Arg("-ch2wall")) { yield return WallRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2carts")) { yield return CartsRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2uses")) { yield return UsesRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2shows")) { yield return ShowsRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2outskirts")) { yield return OutskirtsRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2past")) { yield return PastRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2atagino")) { yield return AtaginoRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2factions")) { yield return FactionsRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2traitor")) { yield return TraitorRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2main2")) { yield return MainRun2(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2main")) { yield return MainRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2way")) { yield return WayRun(); Log("DONE"); Application.Quit(0); yield break; }
            yield return Wait(4f);
            Log($"after a while: at {pl.transform.position} grounded={pl.IsGrounded}; {Region()}");
            yield return Shot("01_llegada_carro");
            foreach (var c in FindObjectsByType<PlayerController>(FindObjectsSortMode.None)) c.enabled = false;
            if (Arg("-ch2perf")) { yield return Perf(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2top")) { yield return TopView(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2fix")) { yield return FixShots(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2edit")) { yield return EditRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2ring")) { yield return RingRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2spot")) { yield return SpotRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2agora")) { yield return AgoraRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2climb")) { yield return ClimbRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2free")) { yield return FreeRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2plaza")) { yield return PlazaRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2sonido")) { yield return SoundRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2adentro")) { yield return InsideRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2vida")) { yield return LifeRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2cuartel")) { yield return BarracksRun(); Log("DONE"); Application.Quit(0); yield break; }
            if (Arg("-ch2map")) { ThebesMap.Force = true; yield return Wait(1.5f); yield return Shot("mapa"); ThebesMap.Force = false; yield return Wait(0.5f); Log("DONE"); Application.Quit(0); yield break; }
            var M = ThebesCity.Marks;
            // the pictures, by day
            yield return View("02_tebas_desde_el_norte", P(745, 380, 60), P(745, 860, 0), 11f);
            yield return View("03_muralla_beocia_sur", P(930, 130, 10), P(950, 80, 6), 11f);
            yield return View("04_escalera", P(960, 100, 4), P(995, 82, 5), 11f);
            yield return View("05_puerta_proitide", P(745, 500, 6), P(745, 550, 6), 11f);
            yield return View("06_agora", P(700, 760, 12), P(760, 830, 2), 11f);
            yield return View("07_mercado", P(850, 760, 6), P(880, 810, 1), 11f);
            yield return View("08_cadmea", P(640, 930, 25), P(640, 1060, 8), 11f);
            yield return View("09_barrio_popular", P(1000, 700, 14), P(1060, 760, 2), 11f);
            yield return View("10_barrio_noble", P(950, 990, 16), P(1010, 1060, 2), 11f);
            yield return View("11_campamento_persa", P(260, 850, 10), P(150, 850, 1), 11f);
            yield return View("12_puesto_persa", P(1060, 210, 7), P(1090, 245, 1), 11f);
            yield return View("13_templo_apolo", P(1285, 1070, 8), P(1285, 1135, 4), 11f);
            yield return View("14_granja", P(400, 280, 10), P(345, 240, 2), 11f);
            yield return View("15_ruinas", P(240, 470, 9), P(175, 435, 1), 11f);
            yield return View("16_taberna_fuera", P(950, 625, 5), P(915, 612, 2), 11f);
            { Vector3 ti = M["tavern_in"]; yield return View("17_taberna_dentro", ti + new Vector3(6f, 2.4f, 4f), ti + new Vector3(-6f, 0f, -3f), 11f); }
            yield return View("18_tebas_noche", P(745, 470, 30), P(745, 800, 0), 23f);
            yield return View("19_puerta_electra", P(745, 1130, 6), P(745, 1172, 4), 11f);
            // the watch: a man standing before a sentry (found), one crouching behind another (not)
            Thebes.Hour = 23f;
            var sentry = Wt.Guards.Find(g => g.Id == "g_proitide0");
            if (sentry != null)
            {
                Vector3 sp = sentry.F.transform.position, sf = sentry.Face;
                int c0 = D.Caught;
                ThebesDirector.Put(pl, sp + sf * 9f);
                pl.SetCrouch(false);
                for (float t = 0f; t < 6f && D.Caught == c0; t += 0.2f) yield return Wait(0.2f);
                Log($"watch: standing 9 m before {sentry.F.DisplayName}: found={D.Caught > c0} (expected yes); back at {pl.transform.position} (start {Thebes.StartPos})");
                yield return Wait(4f);
                c0 = D.Caught;
                ThebesDirector.Put(pl, sp - sf * 5f);
                pl.SetCrouch(true);
                for (float t = 0f; t < 4f; t += 0.2f) yield return Wait(0.2f);
                Log($"watch: crouching 5 m behind him: found={D.Caught > c0} (expected no), his doubt {sentry.Suspicion:0.00}");
                pl.SetCrouch(false);
            }
            // up the steps to the rope
            ThebesDirector.Put(pl, M["stair_foot"]);
            yield return Wait(1f);
            Vector3 top = W(ThebesGen.StairTopX + 1f, 83.2f), rope = M["rope"];
            yield return Walk(top, 25f, 1.2f);
            Log($"steps: walked up={walked}, at {pl.transform.position} (the walk at {rope.y:0.0})");
            yield return Walk(new Vector3(top.x, 0f, ThebesGen.WZ(ThebesGen.BoeotiaY)), 6f, 0.8f);
            yield return Walk(rope, 50f, 1.5f);
            Log($"the walk: at the rope={walked}, at {pl.transform.position}, height {pl.transform.position.y - rope.y:0.0}; E says '{FindAnyObjectByType<GameHUD>()?.PromptOverride}'");
            yield return View("20_soga_desde_la_muralla", rope + new Vector3(-6f, 3f, -5f), rope + new Vector3(0f, -5f, 30f), 23f);
            if (!walked) ThebesDirector.Put(pl, rope);
            D.Act("rope");
            for (float t = 0f; t < 16f && !D.Has("rope"); t += 0.5f) yield return Wait(0.5f);
            yield return Wait(10f);
            int behind = 0; foreach (var f in Wt.Group) if (f != null && (f.transform.position - pl.transform.position).magnitude < 12f) behind++;
            Log($"rope: thrown={D.Has("rope")} the group following {Wt.Mode}, {behind} of {Wt.Group.Count} close behind; the player at {pl.transform.position}");
            cam.SnapToTarget();
            yield return Shot("21_grupo_tras_la_soga");
            // they follow him along (crouching)
            pl.SetCrouch(true);
            yield return Walk(P(890, 140, 0), 30f, 1.5f);
            pl.SetCrouch(false);
            behind = 0; int crouching = 0; foreach (var f in Wt.Group) if (f != null) { if ((f.transform.position - pl.transform.position).magnitude < 12f) behind++; if (f.Crouching) crouching++; }
            Log($"follow: walked={walked} {behind} close behind, {crouching} crouching (they were with him)");
            yield return Shot("22_grupo_agachado");
            // to the postern and the tavern (put there: the way itself is the player's)
            ThebesDirector.Put(pl, M["poterna_out"]);
            Wt.PutGroup(M["poterna_out"], (M["poterna_out"] - M["poterna_in"]).normalized);
            yield return Wait(1f);
            yield return Walk(M["poterna_in"], 20f, 1.2f);
            Log($"postern: through={walked} in the city={ThebesGen.InCity(pl.transform.position)} at {pl.transform.position}");
            yield return View("23_poterna", M["poterna_in"] + new Vector3(4f, 3f, -6f), M["poterna_out"], 11f);
            Thebes.Hour = 23.5f;
            ThebesDirector.Put(pl, M["tavern_door"]);
            Wt.PutGroup(M["tavern_door"], Vector3.right);
            yield return Wait(0.6f);
            yield return Walk(M["tavern_in"], 15f, 1f);
            for (float t = 0f; t < 30f && !D.Has("tavern"); t += 0.5f) yield return Wait(0.5f);
            yield return Wait(22f);
            int seated = 0; foreach (var f in Wt.Group) if (f != null && f.InActivity) seated++;
            Log($"tavern: reached={D.Has("tavern")} walked in={walked} the four seated {seated}; day {Thebes.Day} {Journey.Clock(Thebes.Hour)} {Thebes.Remaining()}; saved={ChapterSave.HasChapter2}");
            cam.SnapToTarget();
            yield return Shot("24_en_la_taberna");
            yield return Wait(2f);
            Log($"by day: the people out {Wt.Folk.Count}, active {Wt.Folk.FindAll(f => f != null && f.gameObject.activeSelf).Count}; the watch looking={Wt.Watching}");
            ThebesDirector.Put(pl, M["agora"]);
            yield return Wait(4f);
            cam.SnapToTarget();
            yield return Shot("25_agora_de_dia");
            // sleeping: to the night, to the morning
            ThebesDirector.Put(pl, M["tavern_sleep"]);
            yield return Wait(0.6f);
            int d0 = Thebes.Day; float h0 = Thebes.Hour;
            D.DebugAct("sleep"); yield return Wait(4f);
            Log($"sleep: day {d0} {Journey.Clock(h0)} -> day {Thebes.Day} {Journey.Clock(Thebes.Hour)}");
            // the time running out
            Thebes.SetClock(Thebes.Deadline - 0.02);
            yield return Wait(8f);
            Log($"time up: {D.TimeUps} (expected 1); day {Thebes.Day} {Journey.Clock(Thebes.Hour)} {Thebes.Remaining()}; in the tavern={ThebesCity.InTavern(pl.transform.position)}");
            // out by the Electra gate
            ThebesDirector.Put(pl, M["electra_in"]);
            yield return Wait(1f);
            Log($"at the Electra gate: E says '{FindAnyObjectByType<GameHUD>()?.PromptOverride}'");
            D.Act("exit");
            yield return Wait(5f);
            Log($"exit: leaving={D.Leaving} left={D.Has("left")} chapter III open={ChapterSave.Opened >= 3}");
            yield return Shot("26_fin");
            Log("DONE");
            Application.Quit(0);
        }

        static Vector3 W(float X, float Y) => ThebesGen.At(X, Y, 0.2f);
        string Region() => ThebesDirector.Region(pl.transform.position);
    }
}
