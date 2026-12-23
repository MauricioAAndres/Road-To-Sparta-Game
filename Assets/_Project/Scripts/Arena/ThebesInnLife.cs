using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The people of the two new taverns and of the boxers' pit, and what one does with them once in the city: wine
    /// and food at the counters; at the pit, fights with the fists against its men (a bet on yourself, or none) and
    /// bets on their fights with each other, with Lisandro, who keeps the money. The drachmas are the purse of the
    /// whole game (<see cref="Chapter1Loot.Drachmas"/>).
    /// </summary>
    public partial class ThebesInnLife : MonoBehaviour
    {
        public static ThebesInnLife Instance { get; private set; }
        /// <summary>A fight on in the pit (the director lets the player's fall be the fight's, not a reset).</summary>
        public static bool Busy => Instance != null && Instance.bout != null;

        Fighter player; GameHUD hud; ThebesDirector D;

        class Inn
        {
            public string Id, Name, KeeperName; public Fighter Keeper; public Vector3 At;
            public readonly List<(Fighter f, string seat)> Folk = new List<(Fighter, string)>();
            public bool Shown = true;
        }
        readonly List<Inn> inns = new List<Inn>();

        public class Rival
        {
            public string Name, Blurb; public float Hp, Dmg, Agg, Block, Odds; public Fighter F; public EnemyAI Ai; public int Won, Lost, Slot;
            public float Power => Hp * Dmg * (0.6f + Agg * 0.4f);
        }
        public readonly List<Rival> Rivals = new List<Rival>();
        public Fighter Boss { get; private set; }
        readonly List<(Fighter f, string seat)> crowd = new List<(Fighter, string)>();
        bool ringShown = true;
        Vector3 ringAt;
        float checkT;
        int pairNext;

        public class Bout
        {
            public Fighter A, B; public Rival Ra, Rb; public bool PlayerIn, ForSeal; public Rival Pick; public int Bet; public float Odds; public float T;
            public string Result; public bool Won;
        }
        Bout bout;
        public Bout Last { get; private set; }
        public int Bouts { get; private set; }

        /// <summary>The pit is open from the morning to late at night.</summary>
        public static bool RingOpen => Thebes.Hour >= 8f && Thebes.Hour < 23f;

        public static ThebesInnLife Attach(GameObject host, Fighter p, GameHUD h, ThebesDirector d)
        {
            var l = host.AddComponent<ThebesInnLife>();
            l.player = p; l.hud = h; l.D = d;
            Instance = l;
            l.Spawn();
            Fighter.AnyAttackStarted += l.OnBoxerAttack; Fighter.AnyMove += l.OnBoxerMove;
            return l;
        }

        void OnDestroy() { Fighter.AnyAttackStarted -= OnBoxerAttack; Fighter.AnyMove -= OnBoxerMove; if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ the people
        static readonly Color[] Cloth = { new Color(0.8f, 0.76f, 0.66f), new Color(0.6f, 0.5f, 0.36f), new Color(0.5f, 0.56f, 0.6f), new Color(0.7f, 0.45f, 0.3f), new Color(0.75f, 0.7f, 0.5f), new Color(0.55f, 0.6f, 0.45f) };

        Fighter Man(string name, int seed, Vector3 at, Vector3 face, int team, bool woman = false, int shirt = -1, Color? cloth = null)
        {
            var look = CharacterAppearance.Random(new System.Random(seed), woman);
            look.Name = name; look.Helmet = false; look.Outfit = 1; look.Shirt = shirt >= 0 ? shirt : 1 + seed % 3;
            look.ClothOverride = cloth ?? Cloth[seed % Cloth.Length];
            var f = CharacterFactory.Create(name, look, at + Vector3.up * 0.1f, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward), team, ArmorSet.Empty);
            if (f == null) return null;
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            f.Health.Unkillable = true;
            f.SetFacing(face);
            return f;
        }

        Fighter Folk(string name, int seed, string mark, bool woman = false)
        {
            var M = ThebesCity.Marks;
            if (!M.TryGetValue(mark, out var at)) return null;
            var face = ThebesCity.Faces.TryGetValue(mark, out var fc) ? fc : Vector3.forward;
            var f = Man(name, seed, at, face, 50, woman);
            if (f == null) return null;
            f.Harmless = true; f.Civilian = true; // (whoever strikes one has the watch on him)
            ThebesWatch.Instance?.Folk.Add(f);
            return f;
        }

        void Spawn()
        {
            var M = ThebesCity.Marks;
            // the keepers behind their counters, a few drinking at the tables
            var defs = new[]
            {
                ("inn_parra", "LA TABERNA DE LA PARRA", "Filon, el tabernero", 9101, new[] { 0, 3, 5, 8, 11 }),
                ("inn_tuerto", "LA TABERNA DEL TUERTO", "Polidoro el Tuerto", 9202, new[] { 0, 2, 3 }),
                ("inn_lechuza", "LA TABERNA DE LA LECHUZA", "Eufranor, el tabernero", 9404, new[] { 0, 3, 6, 9, 12, 14, 16 }),
            };
            string[] drinkers = { "Alfarero", "Arriero", "Ciudadano", "Mercader", "Pescador", "Curtidor", "Ciudadana", "Esclavo" };
            int n = 0;
            foreach (var (id, name, keeper, seed, seats) in defs)
            {
                var inn = new Inn { Id = id, Name = name, KeeperName = keeper };
                if (M.TryGetValue(id + "_keeper", out var kp))
                {
                    var look = CharacterAppearance.Random(new System.Random(seed), false);
                    inn.Keeper = Man(keeper, seed, kp, ThebesCity.Faces[id + "_keeper"], player.TeamId, false, 2, new Color(0.55f, 0.45f, 0.3f));
                    if (inn.Keeper != null) { inn.Keeper.Harmless = true; inn.Keeper.Spectator = true; }
                    inn.At = kp;
                }
                foreach (int s in seats)
                {
                    string mark = id + "_seat" + s;
                    var f = Folk(drinkers[n % drinkers.Length], 9300 + n * 31, mark, n % 5 == 4);
                    n++;
                    if (f != null) inn.Folk.Add((f, mark));
                }
                inns.Add(inn);
            }
            // the masons at the temple being built in the agora
            foreach (var (mark, who, seed) in new[] { ("work0", "Cantero", 9601), ("work1", "Albañil", 9602), ("work2", "Cantero", 9603) }) Folk(who, seed, mark);
            foreach (var (mark, who, seed) in new[] { ("smith0", "Herrero", 9611), ("smith1", "Aprendiz del herrero", 9612), ("smith2", "Herrero", 9613), ("carp0", "Carpintero", 9621), ("carp1", "Aprendiz del carpintero", 9622), ("build0", "Albañil", 9631), ("build1", "Peon de obra", 9632), ("carter0", "Carretero", 9641) }) if (ThebesCity.Marks.ContainsKey(mark)) { var f = Folk(who, seed, mark); if (f != null && (mark == "smith0" || mark == "smith2")) smiths.Add((f, mark)); }
            // the builders at the two works in the middle of the city (they work while the forges do)
            foreach (var (mark, who, seed) in new[] { ("site0_0", "Cantero", 9651), ("site0_1", "Cantero", 9652), ("site0_2", "Escultor", 9653), ("site0_3", "Peon de obra", 9654), ("site1_0", "Albañil", 9661), ("site1_1", "Ladrillero", 9662), ("site1_2", "Peon de obra", 9663) })
                if (ThebesCity.Marks.ContainsKey(mark)) { var f = Folk(who, seed, mark); if (f != null && mark != "site0_3") smiths.Add((f, mark)); }
            // the pit: Lisandro at his table, the four who fight there, the crowd (some on the benches, some at the fence)
            if (M.TryGetValue("ring_boss", out var bp))
            {
                ringAt = M["ring_center"];
                Boss = Man("Hipodamo, el de las apuestas", 9500, bp, ThebesCity.Faces["ring_boss"], player.TeamId, false, 3, new Color(0.42f, 0.22f, 0.2f));
                if (Boss != null) { Boss.Harmless = true; Boss.Spectator = true; }
                var rivals = new[]
                {
                    ("Damon el herrero", "Brazos de herrero, pero lento. Para empezar.", 70f, 0.8f, 0.7f, 0.25f, 1.5f),
                    ("Calias de Platea", "Rapido de pies; pega poco, pega mucho.", 90f, 0.95f, 0.9f, 0.4f, 2f),
                    ("Nicon el cretense", "Pelea sucio y aguanta.", 110f, 1.05f, 1f, 0.45f, 2.5f),
                    ("Brias el Toro", "Nadie le ha ganado este verano.", 135f, 1.25f, 1.1f, 0.5f, 3f),
                };
                for (int i = 0; i < rivals.Length; i++)
                {
                    var (name, blurb, hp, dmg, agg, block, odds) = rivals[i];
                    if (!M.TryGetValue("ring_wait" + i, out var wp)) continue;
                    var f = Man(name, 9600 + i * 13, wp, ThebesCity.Faces["ring_wait" + i], 60 + i, false, 0, new Color(0.5f, 0.4f, 0.3f));
                    if (f == null) continue;
                    f.Health.SetMax(hp, true);
                    f.DamageMultiplier = dmg; f.MoveSpeed = 4.2f;
                    var ai = f.gameObject.AddComponent<EnemyAI>();
                    ai.Aggression = agg; ai.BlockChance = block; ai.WeaponSearchRadius = 0f; ai.enabled = false;
                    Rivals.Add(new Rival { Name = name, Blurb = blurb, Hp = hp, Dmg = dmg, Agg = agg, Block = block, Odds = odds, F = f, Ai = ai, Slot = i });
                }
                string[] watchers = { "Ciudadano", "Mercader", "Arriero", "Herrero", "Esclavo", "Pescador", "Soldado tebano", "Ciudadana", "Alfarero", "Panadero" };
                for (int i = 0; i < 20; i++)
                {
                    string mark = i < 9 ? "ring_seat" + i : "ring_crowd" + (i - 9);
                    if (!M.ContainsKey(mark)) continue;
                    var f = Folk(watchers[i % watchers.Length], 9700 + i * 23, mark, i % 7 == 6);
                    if (f != null) crowd.Add((f, i < 9 ? mark : null));
                }
            }
            Debug.Log($"[TEB] inns and the pit: {inns.Count} taverns ({inns.Sum(i => i.Folk.Count)} drinking), {Rivals.Count} boxers, {crowd.Count} watching");
        }

        /// <summary>Sits a man on his bench (once he stands on the ground).</summary>
        static void Seat(Fighter f, string mark)
        {
            if (f == null || mark == null || f.InActivity || !f.IsGrounded) return;
            var at = ThebesCity.Marks[mark]; var face = ThebesCity.Faces[mark];
            f.TryActivityAt(Fighter.ActChair, new Pose(at, Quaternion.LookRotation(face)), at - face * 0.7f, true);
        }

        readonly List<(Fighter f, string mark)> smiths = new List<(Fighter, string)>();
        public static bool ForgeHours => Thebes.Hour >= 7f && Thebes.Hour < 18.5f;

        /// <summary>The smiths hammer at their anvils while the forge works (the hammer's ring: <see cref="ThebesAmbience"/>).</summary>
        void Smiths()
        {
            foreach (var (f, mark) in smiths)
            {
                if (f == null || !f.gameObject.activeInHierarchy || !f.IsAlive) continue;
                bool work = ForgeHours;
                if (work && !f.InActivity && f.State == FighterState.Idle && f.IsGrounded)
                {
                    var at = ThebesCity.Marks[mark]; var face = ThebesCity.Faces[mark];
                    if ((f.transform.position - at).sqrMagnitude < 1.5f * 1.5f)
                        f.TryActivityAt(Fighter.ActHammer, new Pose(at, Quaternion.LookRotation(face)), at, false);
                }
                else if (!work && f.InActivity && f.ActivityKind == Fighter.ActHammer) f.StopActivity();
            }
        }

        void Show(Fighter f, bool on) { if (f != null && f.gameObject.activeSelf != on) f.gameObject.SetActive(on); }

        void Update()
        {
            if (player == null) return;
            if (bout != null) Fight(Time.deltaTime);
            NetUpdate(Time.deltaTime);
            if ((checkT -= Time.deltaTime) > 0f) return;
            checkT = 0.5f;
            Smiths();
            Vector3 p = player.transform.position;
            // only near: the people come and go with the player (and the pit's only while it is open)
            foreach (var inn in inns)
            {
                bool near = ThebesSight.Show(inn.Shown, ThebesSight.Eye(player), inn.At, 14f);
                if (near != inn.Shown) { inn.Shown = near; Show(inn.Keeper, near); foreach (var (f, _) in inn.Folk) Show(f, near); }
                if (near) foreach (var (f, s) in inn.Folk) Seat(f, s);
            }
            bool ring = bout != null || ((ringAt - p).sqrMagnitude < 90f * 90f && (RingOpen || seenBout != null));
            if (ring != ringShown)
            {
                ringShown = ring;
                Show(Boss, ring); foreach (var r in Rivals) Show(r.F, ring); foreach (var (f, _) in crowd) Show(f, ring);
            }
            if (ring)
            {
                foreach (var (f, s) in crowd) if (s != null) Seat(f, s); else if (f != null && f.gameObject.activeSelf) f.SetFacing(Flat(ringAt - f.transform.position));
                if (bout == null && seenBout == null) foreach (var r in Rivals) if (r.F != null && !r.F.KnockedOut && Flat(r.F.transform.position - ThebesCity.Marks["ring_wait" + r.Slot]).magnitude > 1.5f) Back(r);
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Back(Rival r)
        {
            ThebesWatch.Place(r.F, ThebesCity.Marks["ring_wait" + r.Slot]);
            r.F.SetFacing(ThebesCity.Faces["ring_wait" + r.Slot]);
        }

        // ------------------------------------------------------------------ what E does here
        /// <summary>The director asks: what E would do here (talking to a keeper, to Lisandro).</summary>
        public void Offer(Vector3 p, ref string want, ref System.Action act)
        {
            if (bout != null || ChoiceMenu.Instance != null && ChoiceMenu.Instance.IsOpen) return;
            foreach (var inn in inns)
            {
                if (inn.Keeper == null || !inn.Shown) continue;
                Vector3 k = inn.Keeper.transform.position;
                if (Flat(p - k).magnitude < 3.2f && Mathf.Abs(p.y - k.y) < 1.5f) { var i = inn; want = "HABLAR CON " + inn.KeeperName.ToUpperInvariant(); act = () => Counter(i); return; }
            }
            if (Boss != null && ringShown && Boss.gameObject.activeSelf && Flat(p - Boss.transform.position).magnitude < 3f)
            {
                if (seenBout != null) { want = "HIPODAMO"; act = () => hud?.ShowMessage("HIPODAMO: ESPERA A QUE TERMINE ESTA PELEA", 2.5f); }
                else { want = "HABLAR CON HIPODAMO (PELEAS Y APUESTAS)"; act = Pit; }
            }
        }

        static int Purse { get => Chapter1Loot.Drachmas; set => Chapter1Loot.Drachmas = value; }

        void Counter(Inn inn)
        {
            var m = ChoiceMenu.Ensure();
            string hello = inn.Id == "inn_tuerto" ? "Aqui no se pregunta de donde viene nadie. ¿Que va a ser?"
                : inn.Id == "inn_lechuza" ? "Bienvenido a la Lechuza. Arriba se bebe recostado, como los señores; aqui abajo, como se pueda."
                : "Bienvenido a la Parra, forastero. El vino de Beocia es el mejor de Grecia.";
            var opts = new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "VINO AGUADO  (2 DRACMAS)", Blurb = "Recuperas un poco de fuerzas.", Enabled = Purse >= 2, OnChoose = () => Order(inn, 2, 0.25f, "BEBES UN VASO DE VINO AGUADO") },
                new ChoiceMenu.Option { Label = "PAN, QUESO Y ACEITUNAS  (4 DRACMAS)", Blurb = "Recuperas buena parte de tus fuerzas.", Enabled = Purse >= 4, OnChoose = () => Order(inn, 4, 0.6f, "COMES PAN, QUESO Y ACEITUNAS") },
                new ChoiceMenu.Option { Label = "PREGUNTAR POR LAS PELEAS", Blurb = "Dicen que en la ciudad se pelea a puño limpio por dinero.", OnChoose = () => m.Open(inn.Name, new List<ChoiceMenu.Option> { new ChoiceMenu.Option { Label = "GRACIAS", OnChoose = () => { } } }, null,
                    "En el foso de los pugiles, al oeste, junto al barrio de los carpinteros. Hipodamo lleva las apuestas: si sabes usar los puños, ahi se gana dinero. Y se pierde.") },
                new ChoiceMenu.Option { Label = "NADA, GRACIAS", OnChoose = () => { } },
            };
            if (ThebesMain.Instance != null) opts.InsertRange(2, ThebesMain.Instance.Counter(inn.Id)); // the main line: the soldier at the One-Eye's
            m.Open(inn.Name, opts, null, hello + "  (TIENES " + Purse + " DRACMAS)");
        }

        /// <summary>Buys at a counter: the drachmas go, the strength comes back (a share of the most).</summary>
        public bool Order(int innIndex, int price, float heal) => innIndex >= 0 && innIndex < inns.Count && Order(inns[innIndex], price, heal, "PAGAS");
        bool Order(Inn inn, int price, float heal, string line)
        {
            if (Purse < price) { hud?.ShowMessage("NO TE ALCANZA", 2f); return false; }
            Purse -= price;
            player.Health.Heal(player.Health.Max * heal);
            hud?.ShowMessage(line + "  (-" + price + " DRACMAS, TE QUEDAN " + Purse + ")", 3f);
            Debug.Log($"[TEB] at {inn.Name}: {price} drachmas, health {player.Health.Current:0}/{player.Health.Max:0}, purse {Purse}");
            return true;
        }

        void Pit()
        {
            var m = ChoiceMenu.Ensure();
            if (!RingOpen) { hud?.ShowMessage("EL FOSO ESTA CERRADO HASTA LA MAÑANA", 2.5f); return; }
            var pit = new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "PELEAR", Blurb = "Sin armas: si sacas un arma, pierdes. Gana el que deja al otro sin fuerzas.", OnChoose = PickRival },
                new ChoiceMenu.Option { Label = "PELEAR POR EL SELLO DEL ESCRIBA", Blurb = "Filocles, escriba del consejo, apuesta un salvoconducto sellado a que nadie tumba al campeon del foso.", Enabled = Rivals.Count > 0,
                    OnChoose = SealFight },
                new ChoiceMenu.Option { Label = "APOSTAR EN UNA PELEA", Blurb = "Dos de los mios, y tu dinero a uno de ellos.", Enabled = Rivals.Count >= 2, OnChoose = PickPair },
                new ChoiceMenu.Option { Label = "IRSE", OnChoose = () => { } },
            };
            if (ThebesMain.Instance == null || !ThebesMain.Instance.WantsPitSeal) pit.RemoveAt(1);
            m.Open("EL FOSO DE LOS PUGILES", pit, null, "A puño limpio y sin armas. ¿Peleas o apuestas?  (TIENES " + Purse + " DRACMAS)");
        }

        /// <summary>The main line: the champion of the pit for the scribe's seal (no money down).</summary>
        public int Champion { get { int best = -1; for (int i = 0; i < Rivals.Count; i++) if (best < 0 || Rivals[i].Power > Rivals[best].Power) best = i; return best; } }
        public void SealFight()
        {
            int c = Champion;
            if (c < 0) return;
            if (StartFight(c, 0)) { bout.ForSeal = true; hud?.ShowMessage("FILOCLES PONE EL SALVOCONDUCTO SOBRE LA MESA DE HIPODAMO: CONTRA " + Rivals[c].Name.ToUpperInvariant(), 4f); }
        }

        void PickRival()
        {
            var opts = new List<ChoiceMenu.Option>();
            foreach (var r in Rivals)
            {
                var rr = r;
                opts.Add(new ChoiceMenu.Option { Label = r.Name.ToUpperInvariant() + "  (PAGA x" + r.Odds.ToString("0.0") + ")", Blurb = r.Blurb + "  Gano " + r.Won + ", perdio " + r.Lost + ".", OnChoose = () => PickBet(b => StartFight(Rivals.IndexOf(rr), b), "CONTRA " + rr.Name.ToUpperInvariant(), true) });
            }
            opts.Add(new ChoiceMenu.Option { Label = "VOLVER", OnChoose = Pit });
            ChoiceMenu.Ensure().Open("¿CONTRA QUIEN?", opts, Pit, "Cuanto mas duro el rival, mas paga tu apuesta.");
        }

        void PickPair()
        {
            int a = pairNext % Rivals.Count, b = (pairNext + 1 + pairNext / Rivals.Count) % Rivals.Count;
            if (b == a) b = (a + 1) % Rivals.Count;
            var (oa, ob) = OddsOf(Rivals[a], Rivals[b]);
            ChoiceMenu.Ensure().Open("LA PROXIMA PELEA", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = Rivals[a].Name.ToUpperInvariant() + "  (PAGA x" + oa.ToString("0.0") + ")", Blurb = Rivals[a].Blurb, OnChoose = () => PickBet(bt => StartBet(a, b, a, bt), "A " + Rivals[a].Name.ToUpperInvariant(), false) },
                new ChoiceMenu.Option { Label = Rivals[b].Name.ToUpperInvariant() + "  (PAGA x" + ob.ToString("0.0") + ")", Blurb = Rivals[b].Blurb, OnChoose = () => PickBet(bt => StartBet(a, b, b, bt), "A " + Rivals[b].Name.ToUpperInvariant(), false) },
                new ChoiceMenu.Option { Label = "VOLVER", OnChoose = Pit },
            }, Pit, Rivals[a].Name + " contra " + Rivals[b].Name + ". ¿A quien le pones tu dinero?");
        }

        void PickBet(System.Action<int> go, string what, bool canNone)
        {
            var opts = new List<ChoiceMenu.Option>();
            if (canNone) opts.Add(new ChoiceMenu.Option { Label = "SIN APOSTAR", Blurb = "Por el honor (y unas monedas que tira el publico si ganas).", OnChoose = () => go(0) });
            foreach (int v in new[] { 5, 10, 25, 50 }) { int b = v; opts.Add(new ChoiceMenu.Option { Label = b + " DRACMAS", Enabled = Purse >= b, OnChoose = () => go(b) }); }
            opts.Add(new ChoiceMenu.Option { Label = "VOLVER", OnChoose = Pit });
            ChoiceMenu.Ensure().Open("¿CUANTO APUESTAS " + what + "?", opts, Pit, "Tienes " + Purse + " dracmas.");
        }

        /// <summary>The odds Lisandro gives on each of two (by their strength, a tenth for the house).</summary>
        public static (float a, float b) OddsOf(Rival a, Rival b)
        {
            float pa = a.Power / (a.Power + b.Power);
            float O(float p) => Mathf.Max(1.1f, Mathf.Round(0.9f / Mathf.Max(0.05f, p) * 10f) / 10f);
            return (O(pa), O(1f - pa));
        }

        // ------------------------------------------------------------------ the fights
        /// <summary>The player against one of the pit's men (bet 0: none).</summary>
        public bool StartFight(int rival, int bet)
        {
            if (bout != null || rival < 0 || rival >= Rivals.Count || bet > Purse || Taken()) return false;
            var r = Rivals[rival];
            Purse -= bet;
            bout = new Bout { A = player, B = r.F, Rb = r, PlayerIn = true, Bet = bet, Odds = r.Odds };
            TellStart(bout);
            StartCoroutine(Begin(bout));
            return true;
        }

        /// <summary>A bet on a fight of two of the pit's men.</summary>
        public bool StartBet(int a, int b, int pick, int bet)
        {
            if (bout != null || a == b || bet > Purse || bet <= 0 || Taken()) return false;
            var (oa, ob) = OddsOf(Rivals[a], Rivals[b]);
            Purse -= bet;
            bout = new Bout { A = Rivals[a].F, B = Rivals[b].F, Ra = Rivals[a], Rb = Rivals[b], Pick = Rivals[pick], Bet = bet, Odds = pick == a ? oa : ob };
            pairNext++;
            TellStart(bout);
            StartCoroutine(Begin(bout));
            return true;
        }

        bool savedDraw;
        IEnumerator Begin(Bout b)
        {
            var M = ThebesCity.Marks; var F = ThebesCity.Faces;
            ringShown = false; // (shown again below, all of them)
            Show(Boss, true); foreach (var r in Rivals) Show(r.F, true); foreach (var (f, _) in crowd) Show(f, true);
            ringShown = true;
            void Into(Fighter f, string mark)
            {
                if (f == player) ThebesDirector.Put(f, M[mark]); else ThebesWatch.Place(f, M[mark]);
                f.SetFacing(F[mark]);
                f.Health.SetMax(f.Health.Max, true);
            }
            if (b.PlayerIn)
            {
                savedDraw = player.AutoDraw; player.AutoDraw = false;
                player.SetSheathed(true, true);
                Into(player, "ring_a"); Into(b.B, "ring_b");
                hud?.ShowBanner("¡A PUÑO LIMPIO!", b.Rb.Name.ToUpperInvariant() + (b.Bet > 0 ? "   -   APUESTAS " + b.Bet + " DRACMAS A TI MISMO (x" + b.Odds.ToString("0.0") + ")" : "   -   SIN APUESTA"), new Color(1f, 0.75f, 0.3f));
            }
            else
            {
                ThebesDirector.Put(player, M["ring_watch"]); player.SetFacing(F["ring_watch"]);
                Into(b.A, "ring_a"); Into(b.B, "ring_b");
                hud?.ShowBanner(b.Ra.Name.ToUpperInvariant() + "  CONTRA  " + b.Rb.Name.ToUpperInvariant(), "APUESTAS " + b.Bet + " DRACMAS A " + b.Pick.Name.ToUpperInvariant() + " (x" + b.Odds.ToString("0.0") + ")", new Color(1f, 0.75f, 0.3f));
            }
            Debug.Log($"[TEB] pit: {(b.PlayerIn ? "the player" : b.Ra.Name)} against {b.Rb.Name}; bet {b.Bet} at x{b.Odds:0.0}{(b.Pick != null ? " on " + b.Pick.Name : "")}; purse now {Purse}");
            yield return new WaitForSeconds(2f);
            hud?.HideBanner();
            if (bout != b) yield break;
            Rouse(b.B, b.A);
            if (!b.PlayerIn) Rouse(b.A, b.B);
            b.T = 0.01f;
        }

        static void Rouse(Fighter f, Fighter against)
        {
            var ai = f.GetComponent<EnemyAI>(); if (ai == null) return;
            ai.OnlyTarget = against; ai.enabled = true;
        }
        static void Calm(Fighter f)
        {
            if (f == null) return;
            var ai = f.GetComponent<EnemyAI>(); if (ai != null) { ai.OnlyTarget = null; ai.enabled = false; }
            f.Move(Vector3.zero);
        }

        static readonly string[] Shouts = { "¡DALE!", "¡A LA CARA!", "¡NO TE QUEDES QUIETO!", "¡OTRA VEZ!", "¡CUBRETE!", "¡AHORA, AHORA!", "¡SANGRE!", "¡TUMBALO!" };
        float shoutT, outT;

        static bool Spent(Fighter f) => f == null || f.KnockedOut || f.Health.Normalized <= 0.2f;

        void Fight(float dt)
        {
            var b = bout;
            if (b.T <= 0f) { outT = 0f; return; }
            b.T += dt;
            if ((shoutT -= dt) <= 0f) { shoutT = Random.Range(3f, 5.5f); hud?.ShowMessage("EL PUBLICO: " + Shouts[Random.Range(0, Shouts.Length)], 1.6f); }
            if (b.PlayerIn)
            {
                Vector3 c = ThebesCity.Marks["ring_center"];
                if (player.WeaponInHand) { End(false, "HAS SACADO UN ARMA: PIERDES LA PELEA Y LA APUESTA", "drew a weapon"); return; }
                outT = Flat(player.transform.position - c).magnitude > 5.6f ? outT + dt : 0f; // (a blow that throws him out of the gap: he has a moment to come back)
                if (outT > 4f) { End(false, "TE HAS SALIDO DEL FOSO: PIERDES", "left the pit"); return; }
                if (Spent(player)) { End(false, b.Rb.Name.ToUpperInvariant() + " TE HA GANADO", "the player is spent"); return; }
                if (Spent(b.B)) { End(true, "¡HAS GANADO A " + b.Rb.Name.ToUpperInvariant() + "!", "the rival is spent"); return; }
                if (b.T > 150f) { bool w = player.Health.Normalized >= b.B.Health.Normalized; End(w, w ? "SE ACABA EL TIEMPO: HIPODAMO TE DA LA PELEA" : "SE ACABA EL TIEMPO: HIPODAMO SE LA DA A " + b.Rb.Name.ToUpperInvariant(), "time"); return; }
            }
            else
            {
                bool aOut = Spent(b.A), bOut = Spent(b.B);
                if (aOut || bOut || b.T > 120f)
                {
                    var winner = aOut ? b.Rb : bOut ? b.Ra : (b.A.Health.Normalized >= b.B.Health.Normalized ? b.Ra : b.Rb);
                    End(winner == b.Pick, "GANA " + winner.Name.ToUpperInvariant(), aOut || bOut ? "one is spent" : "time");
                }
            }
        }

        void End(bool won, string line, string why)
        {
            var b = bout; if (b == null) return;
            b.Won = won; b.Result = line;
            Calm(b.A == player ? null : b.A); Calm(b.B);
            int gain = 0;
            if (b.PlayerIn)
            {
                if (won) { b.Rb.Lost++; gain = b.Bet > 0 ? Mathf.RoundToInt(b.Bet * b.Odds) : 3; }
                else b.Rb.Won++;
                player.AutoDraw = savedDraw;
                if (player.Health.Normalized < 0.35f) player.Health.Heal(player.Health.Max * 0.35f - player.Health.Current);
            }
            else
            {
                var winner = won ? b.Pick : (b.Pick == b.Ra ? b.Rb : b.Ra);
                var loser = winner == b.Ra ? b.Rb : b.Ra;
                winner.Won++; loser.Lost++;
                if (won) gain = Mathf.RoundToInt(b.Bet * b.Odds);
            }
            Purse += gain;
            string money = b.PlayerIn && b.Bet == 0 ? (won ? "   EL PUBLICO TE TIRA 3 DRACMAS" : "") : won ? "   COBRAS " + gain + " DRACMAS" : "   PIERDES " + b.Bet + " DRACMAS";
            hud?.ShowBanner(line, money.Trim() + "   (TIENES " + Purse + ")", won ? new Color(1f, 0.85f, 0.3f) : new Color(0.85f, 0.4f, 0.3f));
            Debug.Log($"[TEB] pit: {line} ({why}, {b.T:0} s); {(won ? "won" : "lost")} {(won ? gain : b.Bet)}; purse {Purse}");
            Last = b; Bouts++;
            bout = null;
            TellEnd(b);
            if (b.PlayerIn && b.ForSeal) ThebesMain.Instance?.PitDone(won);
            StartCoroutine(After(b));
        }

        IEnumerator After(Bout b)
        {
            yield return new WaitForSeconds(3.5f);
            hud?.HideBanner();
            foreach (var r in Rivals) if (r.F == b.A || r.F == b.B) { r.F.Health.SetMax(r.F.Health.Max, true); Back(r); }
            if (b.PlayerIn && Flat(player.transform.position - ThebesCity.Marks["ring_center"]).magnitude < 6f) ThebesDirector.Put(player, ThebesCity.Marks["ring_out"]);
        }
    }
}
