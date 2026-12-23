using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Chapter II's main line: out by the Electra gate at dawn among the farmers' carts. Ismenias says what it takes:
    /// the city's seal on a pass (kept in the council's hall in the agora, two sentries at its porch by night), a cart
    /// and a farmer who keeps his mouth shut (in the agora's market by day; Cleon himself, if he brought him over the
    /// wall), and the hour the gate's watch changes (an off-duty soldier drinking at the One-Eye's in the evening).
    /// With the three the gate lets them by; without them it does not.
    /// </summary>
    public partial class ThebesMain : MonoBehaviour
    {
        public static ThebesMain Instance { get; private set; }
        Fighter player; GameHUD hud; ThebesDirector D; ArenaBootstrap boot;
        public readonly List<Fighter> Sentries = new List<Fighter>();
        public Fighter Carter { get; private set; }
        Transform props;
        float seen;
        bool talking;

        public const int CarterPrice = 20, WinePrice = 6;
        public static readonly string[] Steps = { "seal", "carter", "guardchange" };

        public static ThebesMain Attach(GameObject host, Fighter p, GameHUD h, ThebesDirector d, ArenaBootstrap b)
        {
            var m = host.GetComponent<ThebesMain>() ?? host.AddComponent<ThebesMain>();
            m.player = p; m.hud = h; m.D = d; m.boot = b;
            Instance = m;
            m.Build();
            return m;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        bool Has(string f) => D != null && D.Has(f);
        public bool Given => Has("q_gate");
        public bool Ready { get { foreach (var s in Steps) if (!Has(s)) return false; return true; } }
        public int Count { get { int n = 0; foreach (var s in Steps) if (Has(s)) n++; return n; } }
        public static bool ByCleon => Thebes.Way == "cart";
        /// <summary>Damon's price: half for the man who rebuilt Nicias's village (chapter I).</summary>
        int Price => Has("ch1_village") ? CarterPrice / 2 : CarterPrice;
        public static string CarterName => ByCleon ? "Cleon" : "Damon el labrador";
        /// <summary>The soldier's evening at the One-Eye's.</summary>
        public static bool Evening => Thebes.Hour >= 18f || Thebes.Hour < 1.5f;
        static bool MarketHours => Thebes.Hour >= 7f && Thebes.Hour < 17.5f;

        // ------------------------------------------------------------------ the people and the things
        void Build()
        {
            var M = ThebesCity.Marks;
            props = new GameObject("ThebesMain").transform;
            // the seal: a chest on the speaker's stone in the council's hall
            if (M.TryGetValue("seal_box", out var sb))
            {
                var wood = Gladiator.PS2Style.PS2Materials.Get("wood", Gladiator.PS2Style.PS2Textures.Wood, Color.white);
                var bronze = Gladiator.PS2Style.PS2Materials.Get("bronze_trim", Gladiator.PS2Style.PS2Textures.Metal, new Color(0.75f, 0.55f, 0.25f));
                var c = Gladiator.PS2Style.PS2Spawn.Box(props, "SealChest", new Vector3(0.7f, 0.4f, 0.45f), sb + Vector3.up * 0.2f, wood);
                Gladiator.PS2Style.PS2Spawn.Box(props, "SealBand", new Vector3(0.72f, 0.06f, 0.47f), sb + Vector3.up * 0.3f, bronze);
                foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
            }
            // the two sentries at the hall's porch (by night)
            if (M.TryGetValue("seal_post0", out var s0) && M.TryGetValue("seal_post1", out var s1) && boot != null)
            {
                Vector3 face = ThebesCity.Faces.TryGetValue("seal_post0", out var fc) ? fc : Vector3.forward;
                int k = 0;
                foreach (var at in new[] { s0, s1 })
                {
                    var f = boot.SpawnGreekFoe(at, 180 + k++, 2);
                    if (f == null) continue;
                    ThebesWatch.Tame(f, "Centinela del consejo");
                    ThebesDirector.Put(f, at); // (spawned at the sea's height: up onto the porch)
                    f.SetFacing(face);
                    Sentries.Add(f);
                }
            }
            // the farmer in the market (Cleon, if he brought him over)
            Vector3 ca = ThebesGen.At(690f, 772f, 0.1f);
            var look = Gladiator.Character.CharacterAppearance.Random(new System.Random(ByCleon ? 7310 : 7377), false);
            look.Name = CarterName; look.Helmet = false; look.Femininity = 0f; look.Outfit = 1; look.Beard = 2;
            look.ClothOverride = ByCleon ? new Color(0.5f, 0.42f, 0.3f) : new Color(0.55f, 0.47f, 0.34f);
            Carter = CharacterFactory.Create(CarterName, look, ca, Quaternion.LookRotation(Vector3.back), player.TeamId, Gladiator.Character.ArmorSet.Empty);
            if (Carter != null)
            {
                Carter.Health.Unkillable = true; Carter.Harmless = true; Carter.Spectator = true;
                Portraits.Tag(Carter, "Aldeano");
            }
            BuildTraitor();
            BuildFactions();
            BuildAtagino();
            BuildTuerto();
            BuildOutskirtsLife();
            BuildShows();
            Debug.Log($"[TEB] the main line: {Sentries.Count} sentries at the council, the carter {CarterName} in the agora");
        }

        void Update()
        {
            if (player == null || D == null) return;
            bool night = Thebes.Night;
            for (int k = 0; k < Sentries.Count; k++) { var f = Sentries[k]; bool on = night && !ThebesWatch.Instance.SentryAway(k); if (f != null && f.gameObject.activeSelf != on) f.gameObject.SetActive(on); }
            if (Carter != null)
            {
                bool there = MarketHours && Given && !Has("carter");
                if (Carter.gameObject.activeSelf != there) Carter.gameObject.SetActive(there);
            }
            OutskirtsUpdate(Time.deltaTime);
            ShowsUpdate(Time.deltaTime);
            if (!Has("tavern") && Has("rope") && !Given) return;
            if (Has("tavern") && !Given) D.Learn("q_gate"); // a game saved before Ismenias told it
            TraitorPeople();
            FactionUpdate();
            AtaginoPeople();
            TuertoPeople();
            TellBusy();
            CheckRaid();
            Watch(Time.deltaTime);
        }

        /// <summary>The sentries at the council: one standing in front is seen at once, one crouching only close; behind
        /// them, nobody. Seen: the alarm, the guards come.</summary>
        void Watch(float dt)
        {
            if (!Thebes.Night || Has("seal") || D.InScene || Sentries.Count == 0) { seen = 0f; return; }
            Vector3 p = player.transform.position;
            float best = 0f;
            foreach (var f in Sentries)
            {
                if (f == null || !f.gameObject.activeSelf || !f.IsAlive || f.KnockedOut) continue;
                Vector3 to = p - f.transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d > 14f) continue;
                float ang = Vector3.Angle(f.transform.forward, to);
                float range = player.Crouching ? 3.2f : 11f;
                if (d < 1.4f || ang < 75f && d < range) best = Mathf.Max(best, d < 4f ? 2.5f : 1.2f);
            }
            if (best <= 0f) { seen = Mathf.Max(0f, seen - dt); return; }
            seen += best * dt;
            if (seen < 1f) return;
            seen = 0f;
            hud?.ShowMessage("¡UN CENTINELA DEL CONSEJO TE HA VISTO!", 2.5f);
            if (ThebesAlarm.Instance != null) ThebesAlarm.Instance.Raise(p, "the council's sentries");
            Debug.Log("[TEB] seen by the council's sentries");
        }

        // ------------------------------------------------------------------ what E does
        public void Offer(Vector3 p, ref string want, ref System.Action act)
        {
            if (!Given || talking || Raiding || Ambushing) return;
            var M = ThebesCity.Marks;
            if (AtaginoOffer(p, ref want, ref act)) return;
            if (TuertoOffer(p, ref want, ref act)) return;
            if (OutskirtsOffer(p, ref want, ref act)) return;
            if (Porter != null && Porter.gameObject.activeSelf && Flat(p - Porter.transform.position) < 2.8f)
            { want = "HABLAR CON EL PORTERO DE ATAGINO"; act = () => StartCoroutine(PorterTalk()); return; }
            var keeper = ThebesWatch.Instance != null ? ThebesWatch.Instance.Keeper : null;
            if (Has("q_traitor") && !Has("traitor_found") && !Has("traitor_wrong") && keeper != null && Flat(p - keeper.transform.position) < 3.2f && Mathf.Abs(p.y - keeper.transform.position.y) < 1.5f)
            { want = "DECIRLE A ISMENIAS QUIEN OS HA VENDIDO"; act = Accuse; return; }
            if (keeper != null && Has("tavern") && Flat(p - keeper.transform.position) < 3.2f && Mathf.Abs(p.y - keeper.transform.position.y) < 1.5f)
            { want = "HABLAR CON ISMENIAS (TRABAJOS)"; act = ResistanceMenu; return; }
            if (FactionOffer(p, ref want, ref act)) return;
            if (!Has("seal") && M.TryGetValue("seal_box", out var sb) && Flat(p - sb) < 2.2f && Mathf.Abs(p.y - sb.y) < 2f)
            {
                want = "TOMAR EL SALVOCONDUCTO SELLADO";
                act = () =>
                {
                    if (!Thebes.Night) { hud?.ShowMessage("DE DIA EL CONSEJO ESTA LLENO DE ESCRIBAS: VUELVE DE NOCHE", 3.5f); return; }
                    D.Act("m_seal");
                };
                return;
            }
            if (!Has("guardchange") && M.TryGetValue("barracks_listen", out var bl) && Flat(p - bl) < 2.4f && Mathf.Abs(p.y - bl.y) < 2f)
            {
                want = "ESCUCHAR POR LA REJA DEL DESAGUE DEL CUARTEL";
                act = () =>
                {
                    if (!Thebes.Night) { hud?.ShowMessage("DE DIA EL PATIO ESTA LLENO DE GRITOS Y GOLPES: VUELVE DE NOCHE, CUANDO HABLAN LOS DE LA GUARDIA", 4f); return; }
                    StartCoroutine(Listen());
                };
                return;
            }
            if (Carter != null && Carter.gameObject.activeSelf && Flat(p - Carter.transform.position) < 2.8f)
            {
                want = "HABLAR CON " + CarterName.ToUpperInvariant();
                act = () => StartCoroutine(CarterTalk());
            }
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
        static int Purse { get => Chapter1Loot.Drachmas; set => Chapter1Loot.Drachmas = value; }

        IEnumerator Say(string who, string line)
        {
            float secs = Mathf.Clamp(line.Length * 0.055f, 3f, 7f);
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say(who, line, secs, true); else hud?.ShowMessage(who + ": " + line, secs);
            yield return DialogueBox.Wait(hud != null ? hud.Dialogue : null, secs);
        }

        IEnumerator CarterTalk()
        {
            talking = true;
            if (Carter != null) Carter.SetFacing(player.transform.position - Carter.transform.position);
            string who = CarterName.ToUpperInvariant();
            if (ByCleon)
            {
                yield return Say(who, "¡POR ZEUS, EL ESPARTANO! CALLA, CALLA... VENDO EL TRIGO A LA GUARNICION, COMO LE DIJE AL GUARDIA DE LAS PUERTAS.");
                yield return Say(who, "¿SALIR DE TEBAS? TE SAQUE UNA VEZ ESCONDIDO EN LA PAJA, TE SACO DOS. AL ALBA ESTARE CON EL CARRO EN LA PUERTA ELECTRA. GRATIS: SE LO DEBO A LA ALDEA.");
                hud?.Dialogue?.Hide();
                talking = false;
                D.Act("m_carter");
                yield break;
            }
            if (Has("ch1_village"))
                yield return Say(who, "¿SACAR GENTE DE LA CIUDAD EN MI CARRO? ... ESPERA. ¿TU ERES EL ESPARTANO QUE LEVANTO LA ALDEA DE NICIAS? MI HERMANA VIVE ALLI. TE LO DEJO A MITAD DE PRECIO.");
            else
                yield return Say(who, "¿SACAR GENTE DE LA CIUDAD EN MI CARRO, CON LOS PERSAS EN LA PUERTA? ESO CUESTA, FORASTERO.");
            hud?.Dialogue?.Hide();
            var m = ChoiceMenu.Ensure();
            m.Open(who, new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "PAGARLE  (" + Price + " DRACMAS)", Blurb = "Al alba os espera en la puerta Electra con el carro, y no ha visto a nadie.", Enabled = Purse >= Price,
                    OnChoose = () => { if (Has("carter")) { TooLate(); return; } Purse -= Price; hud?.ShowMessage("PAGAS " + Price + " DRACMAS  (TE QUEDAN " + Purse + ")", 3f); D.Act("m_carter"); } },
                new ChoiceMenu.Option { Label = "AHORA NO", Blurb = "Las peleas del foso, las tabernas, lo que se vende: en Tebas hay dracmas que ganar.", OnChoose = () => { } },
            }, null, Price + " DRACMAS, Y YO NO HE VISTO A NADIE.  (TIENES " + Purse + " DRACMAS)");
            talking = false;
        }

        /// <summary>The One-Eye's counter: a cup for the soldier in the corner (in the evening).</summary>
        public List<ChoiceMenu.Option> Counter(string innId)
        {
            var l = new List<ChoiceMenu.Option>();
            ThiefCounter(innId, l);
            if (innId != "inn_tuerto" || !Given || Has("guardchange")) return l;
            bool on = Evening;
            l.Add(new ChoiceMenu.Option
            {
                Label = "INVITAR UN VINO AL SOLDADO DEL RINCON  (" + WinePrice + " DRACMAS)",
                Blurb = on ? "Un soldado de la guarnicion, franco de servicio. Ya lleva unos cuantos." : "Los soldados francos vienen al anochecer.",
                Enabled = on && Purse >= WinePrice,
                OnChoose = () => { Purse -= WinePrice; StartCoroutine(SoldierTalk()); },
            });
            return l;
        }

        IEnumerator MercsTalk()
        {
            talking = true;
            foreach (var m in Mercs) if (m != null) m.SetFacing(player.transform.position - m.transform.position);
            yield return Say("MERCENARIO", "¡EL ESPARTANO DEL CAMPAMENTO PERSA! KLEANDROS AUN HABLA DE LAS TIENDAS EN LLAMAS. AHORA LOS PERSAS NOS PAGAN POR GUARDAR SUS PUERTAS, QUE COSAS.");
            yield return Say("MERCENARIO", "¿LA ELECTRA? AL ALBA, CUANDO SALEN LOS CARROS, LOS DE LA NOCHE SE VAN ANTES DE QUE LLEGUEN LOS DE LA MAÑANA. NOSOTROS NO MIRAREMOS. POR LOS VIEJOS TIEMPOS.");
            hud?.Dialogue?.Hide();
            talking = false;
            D.Act("m_guardchange");
        }

        IEnumerator SoldierTalk()
        {
            talking = true;
            if (Soldier != null && Soldier.gameObject.activeSelf && !Soldier.InActivity) Soldier.SetFacing(player.transform.position - Soldier.transform.position);
            yield return Say("TEBANO", "¡UN AMIGO DE VERDAD! A LA SALUD DEL REY... DEL QUE SEA. ¿LA PUERTA ELECTRA? AY, LA PUERTA ELECTRA...");
            yield return Say("TEBANO", "LOS DE LA NOCHE SE VAN CUANDO SALEN LOS CARROS DEL ALBA, Y LOS DE LA MAÑANA LLEGAN TARDE. UN RATO NADIE MIRA NADA... NO SE LO DIGAS AL CAPITAN.");
            hud?.Dialogue?.Hide();
            talking = false;
            D.Act("m_guardchange");
        }

        // ================================================================== the traitor
        // The second night the Persians come for them in Ismenias's tavern: somebody sold them. Ismenias: only three knew,
        // his wife Eutimia, the cellar boy Eudoro, and he. A purse on the raid's officer ("for E., for the Spartans") and
        // Atagino's porter ("the boy from Ismenias's comes every night") point at Eudoro. Unmasked, he is tied up in the
        // cellar; not unmasked (or Eutimia blamed), he sells them again: Persians waiting at the Electra gate.
        public Fighter Eutimia { get; private set; }
        public Fighter Eudoro { get; private set; }
        public Fighter Porter { get; private set; }
        public readonly List<Fighter> Foes = new List<Fighter>();
        public bool Raiding { get; private set; }
        public bool Ambushing { get; private set; }
        public int RaidsLost { get; private set; }
        Fighter officer;
        float aimT;

        static Vector3 InTavern(float X, float Y) => new Vector3(ThebesGen.WX(X), ThebesCity.TavernFloor + 0.1f, ThebesGen.WZ(Y));

        Fighter Civil(string name, int seed, Vector3 at, Vector3 face, bool woman, Color cloth, string kind, int outfit = -1)
        {
            var a = Gladiator.Character.CharacterAppearance.Random(new System.Random(seed), false);
            a.Name = name; a.Helmet = false; a.Femininity = woman ? 1f : 0f; a.Outfit = outfit >= 0 ? outfit : woman ? 2 : 1; a.ClothOverride = cloth;
            if (!woman) a.Beard = seed % 2 == 0 ? 0 : 2;
            var f = CharacterFactory.Create(name, a, at, Quaternion.LookRotation(face), player.TeamId, Gladiator.Character.ArmorSet.Empty);
            if (f == null) return null;
            f.Health.Unkillable = true; f.Harmless = true; f.Spectator = true;
            if (boot != null) boot.BotLooks[f] = a;
            Portraits.Tag(f, kind);
            return f;
        }

        void BuildTraitor()
        {
            Eutimia = Civil("Eutimia", 7411, InTavern(905f, 604.2f), Vector3.back, true, new Color(0.5f, 0.3f, 0.3f), "Aldeana");
            Eudoro = Civil("Eudoro", 7422, InTavern(899.5f, 619.5f), Vector3.right, false, new Color(0.45f, 0.42f, 0.36f), "Aldeano");
            if (ThebesCity.Marks.TryGetValue("atagino", out var ag))
                Porter = Civil("Portero de Atagino", 7433, ag, ThebesCity.Faces.TryGetValue("atagino", out var af) ? af : Vector3.back, false, new Color(0.3f, 0.25f, 0.45f), "Aldeano");
        }

        void TraitorPeople()
        {
            bool inn = Has("tavern") && !Raiding;
            if (Eutimia != null && Eutimia.gameObject.activeSelf != inn) Eutimia.gameObject.SetActive(inn);
            bool boy = inn && !Has("traitor_found");
            if (Eudoro != null && Eudoro.gameObject.activeSelf != boy) Eudoro.gameObject.SetActive(boy);
            bool door = Thebes.Hour >= 7f && Thebes.Hour < 20f;
            if (Porter != null && Porter.gameObject.activeSelf != door) Porter.gameObject.SetActive(door);
        }

        /// <summary>The second night has come and they are still in the city: the Persians come to the tavern.</summary>
        public bool RaidDue => Has("tavern") && !Has("raid") && (Thebes.Day > 2 || Thebes.Day == 2 && Thebes.Hour >= 21f) && Thebes.Clock < Thebes.Deadline - 1.0;

        void CheckRaid()
        {
            if (!RaidDue || Raiding || D.InScene || D.Leaving || talking || ThebesInnLife.Busy || OtherBusy) return;
            if (ThebesAlarm.Instance != null && ThebesAlarm.Instance.Hunting) return;
            var M = ThebesCity.Marks;
            if (!ThebesCity.InTavern(player.transform.position) && (!M.TryGetValue("tavern_door", out var door) || Flat(player.transform.position - door) > 25f)) return;
            D.Act("raid");
        }

        // ---- the two fights online: the leader's game runs the Persians and Pantites's men (as NetArena's rivals); the
        // others hide their own four, see copies, and wait for the leader's word ("TBFGT": which|won|purse).
        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        static bool Leads { get { var n = Net; return n == null || n.IsHost; } }
        public bool Fighting => Raiding || Ambushing;
        /// <summary>From the start of a fight until its outcome is known: falling in it does not send one to bed or to jail.</summary>
        public bool InFight { get; private set; }
        string word; // the leader's, on the other games
        readonly HashSet<int> busy = new HashSet<int>();
        bool toldBusy;

        /// <summary>A companion in a bout of the pit: the Persians wait for him to finish.</summary>
        bool OtherBusy { get { var n = Net; if (n != null) foreach (var p in n.Players) if (p.Id != n.LocalId && busy.Contains(p.Id)) return true; return false; } }

        void TellBusy()
        {
            var n = Net;
            if (n == null || ThebesInnLife.Busy == toldBusy) return;
            toldBusy = ThebesInnLife.Busy;
            n.Send("TBBUSY", toldBusy ? "1" : "0");
        }

        public void OnNet(int from, string type, string payload)
        {
            if (type == "TBFGT") word = payload;
            else if (type == "TBCLM") claims[payload] = (from, Time.time);
            else if (type == "TBBUSY") { if (payload == "1") busy.Add(from); else busy.Remove(from); }
        }

        // ---- a talk that pays, or that decides something, is one player's: he says so as he begins ("TBCLM"). If two begin at
        // the same moment, the one with the lower number has it, in both games alike.
        readonly Dictionary<string, (int who, float at)> claims = new Dictionary<string, (int, float)>();
        bool Claimed(string step, out int who) { who = 0; if (Net == null || !claims.TryGetValue(step, out var c) || Time.time > c.at + 40f || Net.Get(c.who) == null) return false; who = c.who; return true; }
        /// <summary>May this player begin it? (And tells the others.)</summary>
        bool Claim(string step)
        {
            if (Has(step) || Claimed(step, out _)) { hud?.ShowMessage("TU COMPAÑERO SE ESTA OCUPANDO DE ESO", 3f); return false; }
            Net?.Send("TBCLM", step);
            return true;
        }
        /// <summary>Somebody else has done it meanwhile.</summary>
        bool Taken(string step) => Has(step) || Claimed(step, out int who) && who < Net.LocalId;
        void TooLate() { hud?.Dialogue?.Hide(); talking = false; hud?.ShowMessage("TU COMPAÑERO SE TE HA ADELANTADO", 3f); }

        /// <summary>One more Persian for each companion.</summary>
        static int Companions { get { var n = Net; return n != null ? Mathf.Max(0, n.Players.Count - 1) : 0; } }

        /// <summary>The fight itself, until one side is down. The leader decides and tells the others.</summary>
        IEnumerator Fight(string which, List<Fighter> ours)
        {
            InFight = true;
            won = purse = false;
            var alarm = ThebesAlarm.Instance;
            if (Leads)
            {
                if (Net != null) { var all = new List<Fighter>(Foes); all.AddRange(ours); Gladiator.Net.NetArena.Instance?.AddBots(all); }
                float t = 0f;
                while (!AllDown && t < 240f)
                {
                    if (PlayerDown) { if (Companions == 0 || alarm == null) break; alarm.Fall(); }
                    if (alarm != null && alarm.Down && alarm.EverybodyDown) break;
                    t += Time.deltaTime; Aim(Time.deltaTime);
                    yield return null;
                }
                won = AllDown;
                purse = won && officer != null;
                Net?.Send("TBFGT", which + "|" + (won ? 1 : 0) + "|" + (purse ? 1 : 0));
            }
            else
            {
                foreach (var f in ours) if (f != null) f.gameObject.SetActive(false);
                float t = 0f;
                while ((word == null || !word.StartsWith(which + "|")) && t < 260f) { if (PlayerDown) alarm?.Fall(); t += Time.deltaTime; yield return null; }
                var a = (word ?? "").Split('|');
                won = a.Length > 2 && a[1] == "1"; purse = a.Length > 2 && a[2] == "1";
                foreach (var f in ours) if (f != null) f.gameObject.SetActive(true);
            }
            foreach (var f in ours) Disarm(f);
            if (Net != null && Leads) Gladiator.Net.NetArena.Instance?.RemoveBots(ours);
            // the fight won, whoever lies there is helped up
            if (won) { if (alarm != null && alarm.Down) alarm.GetUp(); else if (PlayerDown) { player.WakeUp(0.6f); player.Health.Heal(player.Health.Max * 0.3f); } }
            Debug.Log($"[TEB] the {which}: won={won} purse={purse} (decided {(Leads ? "here" : "by the leader")})");
        }
        bool won, purse;

        /// <summary>Run in every game of the party (the director's "raid" / "ambush").</summary>
        public void RunScene(string what)
        {
            if (!Fighting) word = null;
            if (what == "raid" && !Raiding && !Has("raid")) StartCoroutine(Raid());
            else if (what == "ambush" && !Ambushing) StartCoroutine(Ambush());
        }

        void Arm(Fighter f)
        {
            if (f == null) return;
            if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
            f.StopActivity(); f.SetCrouch(false);
            f.Harmless = false; f.Spectator = false;
            var ai = f.GetComponent<EnemyAI>();
            if (ai == null) { ai = f.gameObject.AddComponent<EnemyAI>(); ai.Aggression = 0.9f; ai.BlockChance = 0.4f; ai.DodgeChance = 0.15f; ai.NoKicks = true; }
            ai.enabled = false;
        }

        void Disarm(Fighter f)
        {
            if (f == null) return;
            var ai = f.GetComponent<EnemyAI>(); if (ai != null) { ai.OnlyTarget = null; ai.enabled = false; }
            if (f.KnockedOut) f.WakeUp(0f);
            f.Move(Vector3.zero); f.SetBlock(false);
            f.Harmless = true; f.Spectator = true;
            f.Health.Heal(f.Health.Max);
        }

        /// <summary>Pantites and his three take the nearest Persian each.</summary>
        void Aim(float dt)
        {
            if ((aimT -= dt) > 0f) return;
            aimT = 0.5f;
            var group = ThebesWatch.Instance != null ? new List<Fighter>(ThebesWatch.Instance.Group) : null;
            if (group == null) return;
            if (Ambushing && Has("res_prisoner") && Fanocles != null) group.Add(Fanocles);
            foreach (var f in group)
            {
                if (f == null || !f.gameObject.activeSelf || f.KnockedOut) continue;
                Fighter best = null; float bd = 1e9f; // (each to the nearest)
                foreach (var e in Foes) if (e != null && e.IsAlive && !e.KnockedOut) { float d = (e.transform.position - f.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = e; } }
                var ai = f.GetComponent<EnemyAI>(); if (ai == null) continue;
                ai.OnlyTarget = best; ai.enabled = best != null;
                if (best == null) f.Move(Vector3.zero);
            }
        }

        void SpawnFoes(Vector3 at, Vector3 spread, int n, string officerName)
        {
            ClearFoes();
            for (int i = 0; i < n; i++)
            {
                Vector3 p = at + spread * ((i % 3) - 1) * 1.3f - Vector3.Cross(Vector3.up, spread) * (i / 3) * 1.4f;
                var f = boot.SpawnPersian(p, 2, 300 + i, i == 0);
                if (f == null) continue;
                ThebesDirector.Put(f, p);
                if (i == 0) { f.DisplayName = officerName; officer = f; }
                Foes.Add(f);
            }
        }

        void ClearFoes()
        {
            if (Net != null && Leads && Foes.Count > 0) Gladiator.Net.NetArena.Instance?.RemoveBots(new List<Fighter>(Foes));
            foreach (var f in Foes) if (f != null) { boot?.Enemies.Remove(f); Destroy(f.gameObject); }
            Foes.Clear();
        }

        bool AllDown { get { foreach (var f in Foes) if (f != null && f.IsAlive && !f.KnockedOut) return false; return true; } }
        bool PlayerDown => player.KnockedOut || !player.IsAlive || player.Health.Current <= 1.01f;

        IEnumerator Raid()
        {
            Raiding = true;
            D.Learn("raid");
            var M = ThebesCity.Marks;
            var group = ThebesWatch.Instance.Group;
            // all inside, on their feet; the Persians at the door
            if (!ThebesCity.InTavern(player.transform.position)) ThebesDirector.Put(player, M["tavern_in"] + Vector3.right * D.SlotOffset() * 1.2f);
            ThebesWatch.Instance.Mode = ThebesWatch.GroupMode.Tavern;
            foreach (var f in group) Arm(f);
            Vector3 door = InTavern(921.5f, 611.4f);
            if (Leads) SpawnFoes(door, Vector3.forward, Mathf.Min(6, 4 + Companions), "Oxatres, oficial persa");
            hud?.ShowBanner("¡LOS PERSAS EN LA TABERNA!", "ALGUIEN OS HA VENDIDO", new Color(1f, 0.4f, 0.3f));
            D.BannerFor(3.5f);
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.4f);
            if (hud != null && hud.Dialogue != null) hud.Dialogue.Say("PANTITES", "¡ARRIBA, ESPARTANOS! ¡QUE NO SALGA NI UNO!", 3f);
            Debug.Log($"[TEB] the raid: {Foes.Count} Persians at Ismenias's door, day {Thebes.Day} {Journey.Clock(Thebes.Hour)}");
            yield return Fight("raid", group);
            yield return new WaitForSeconds(won ? 1.5f : 0.2f);
            ClearFoes();
            Raiding = InFight = false;
            ThebesWatch.Instance.SeatGroup();
            if (!won)
            {
                RaidsLost++;
                D.Learn("q_traitor");
                Debug.Log("[TEB] the raid lost: to the jail");
                D.ToJail();
                yield return new WaitForSeconds(8f);
                hud?.ShowMessage("ISMENIAS OS ESPERA EN LA TABERNA: ALGUIEN OS HA VENDIDO", 5f);
                yield break;
            }
            D.Learn("raid_won");
            if (purse) D.Learn("clue_purse");
            talking = true;
            hud?.ShowBanner("LA TABERNA ES VUESTRA", purse ? "EN EL CINTO DEL OFICIAL: UNA BOLSA CON EL SELLO DE ATAGINO" : "", new Color(1f, 0.8f, 0.25f));
            D.BannerFor(4f);
            if (purse) yield return Say("PANTITES", "MIRA ESTO: DARICOS, CON EL SELLO DE ATAGINO. Y UNA TABLILLA: \"PARA E., POR LOS ESPARTANOS DE ISMENIAS\".");
            yield return Say("ISMENIAS, EL TABERNERO", "SOLO TRES PERSONAS SABIAN QUE ESTABAIS AQUI: MI MUJER EUTIMIA, EUDORO, EL MUCHACHO DE LA BODEGA... Y YO.");
            yield return Say("ISMENIAS, EL TABERNERO", "NO PUEDO CREERLO DE NINGUNO. AVERIGUA QUIEN FUE, ESPARTANO, ANTES DE QUE OS VENDA OTRA VEZ. ATAGINO VIVE EN EL BARRIO NOBLE.");
            hud?.Dialogue?.Hide();
            talking = false;
            D.Learn("q_traitor");
            D.Save();
            Debug.Log($"[TEB] the raid won: the purse={purse}");
        }

        /// <summary>Not unmasked: Eudoro has sold them again, the Persians wait at the Electra gate.</summary>
        public bool AmbushDue => Has("raid") && !Has("traitor_found") && !Has("ambush_done") && !Has("at_names"); // (Atagino's man calls Eudoro off)

        IEnumerator Ambush()
        {
            Ambushing = true;
            var M = ThebesCity.Marks;
            var group = ThebesWatch.Instance.Group;
            Vector3 gate = M["electra_in"];
            Vector3 fw = ThebesCity.Faces.TryGetValue("electra_in", out var ef) ? ef : Vector3.back;
            ThebesWatch.Instance.Mode = ThebesWatch.GroupMode.Follow;
            // online: whoever is not at the gate comes to it with the rest
            Vector3 side = Vector3.Cross(Vector3.up, fw);
            if (Net != null && Flat(player.transform.position - gate) > 10f) { ThebesDirector.Put(player, gate + side * D.SlotOffset() * 1.3f); player.SetFacing(fw); }
            ThebesWatch.Instance.PutGroup(player.transform.position, side);
            foreach (var f in group) Arm(f);
            if (Has("res_prisoner") && Fanocles != null) { Fanocles.gameObject.SetActive(true); Fanocles.StopActivity(); ThebesDirector.Put(Fanocles, player.transform.position - fw * 1.5f); if (Fanocles.CurrentWeapon == null) Fanocles.Equip(WeaponFactory.Create(WeaponLibrary.Kopis)); Arm(Fanocles); }
            // the fodder burnt: half the camp still out after the horses
            if (Leads) SpawnFoes(gate + fw * 9f, side, Mathf.Min(9, (Has("res_fodder") ? 4 : 6) + Companions), "Oxatres, oficial persa");
            hud?.ShowBanner("¡UNA EMBOSCADA EN LA PUERTA!", Has("traitor_wrong") ? "EUDORO OS HA VENDIDO OTRA VEZ: NO ERA EUTIMIA" : "EL TRAIDOR OS HA VENDIDO OTRA VEZ", new Color(1f, 0.4f, 0.3f));
            D.BannerFor(4f);
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.4f);
            Debug.Log($"[TEB] the ambush at the Electra gate: {Foes.Count} Persians");
            var ours = new List<Fighter>(group);
            if (Fanocles != null && Has("res_prisoner")) ours.Add(Fanocles);
            yield return Fight("ambush", ours);
            D.Learn("ambush_done");
            if (!won) D.Learn("alfeo_dead");
            yield return new WaitForSeconds(1.2f);
            ClearFoes();
            if (!won)
            {
                // Pantites drags him through the gate; Alfeo stays behind to hold them
                hud?.HideBanner();
                ThebesAlarm.Instance?.Clear();
                if (player.KnockedOut || player.Health.Current <= 1.01f) player.WakeUp(0f);
                player.Health.Heal(player.Health.Max * 0.5f);
                if (group.Count > 2 && group[2] != null) group[2].gameObject.SetActive(false);
                talking = true;
                yield return Say("PANTITES", "¡ARRIBA, ESPARTANO, ARRIBA! ALFEO LOS DETIENE EN LA PUERTA... ¡NO MIRES ATRAS!");
                hud?.Dialogue?.Hide();
                talking = false;
                Debug.Log("[TEB] the ambush lost: Alfeo stays behind");
            }
            else Debug.Log("[TEB] the ambush won");
            InFight = false;
            if (!Leads) yield break; // the leader's game takes everybody out ("exit")
            Ambushing = false;
            D.Act("exit");
        }

        // ------------------------------------------------------------------ the clues, the accusation
        IEnumerator PorterTalk()
        {
            talking = true;
            if (Porter != null) Porter.SetFacing(player.transform.position - Porter.transform.position);
            if (!Has("q_traitor") || Has("clue_house"))
            {
                if (!Given) yield return Say("PORTERO DE ATAGINO", "EL AMO NO RECIBE A NADIE. Y MENOS A FORASTEROS SIN NOMBRE. SIGUE TU CAMINO.");
                else yield return PorterInvite();
            }
            else
            {
                yield return Say("PORTERO DE ATAGINO", "¿EL MUCHACHO DE LA TABERNA DE ISMENIAS? VIENE TODAS LAS NOCHES DESDE QUE LLEGARON LOS PERSAS. EL AMO LE PAGA BIEN.");
                yield return Say("PORTERO DE ATAGINO", "¿Y A TI QUE TE IMPORTA? ... ANDA, VETE, QUE NO TE HE DICHO NADA.");
                if (!Has("clue_house")) D.Act("m_clue_house");
            }
            hud?.Dialogue?.Hide();
            talking = false;
        }

        void Accuse()
        {
            var m = ChoiceMenu.Ensure();
            string clues = (Has("clue_purse") ? "La bolsa del oficial: \"para E.\". " : "") + (Has("clue_house") ? "El portero de Atagino: el muchacho de la taberna va cada noche." : "");
            if (clues == "") clues = "Todavia no tienes ninguna prueba.";
            m.Open("ISMENIAS, EL TABERNERO", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "FUE EUDORO, EL MUCHACHO DE LA BODEGA", Blurb = clues, OnChoose = () => StartCoroutine(Blame(true)) },
                new ChoiceMenu.Option { Label = "FUE EUTIMIA, TU MUJER", Blurb = clues, OnChoose = () => StartCoroutine(Blame(false)) },
                new ChoiceMenu.Option { Label = "TODAVIA NO LO SE", Blurb = "Atagino vive en el barrio noble. Alguien de su casa sabra algo.", OnChoose = () => { } },
            }, null, "¿QUIEN NOS HA VENDIDO, ESPARTANO?");
        }

        IEnumerator Blame(bool eudoro)
        {
            if (Has("traitor_found") || Has("traitor_wrong") || !Claim("traitor")) yield break;
            talking = true;
            if (eudoro)
            {
                bool sure = Has("clue_purse") || Has("clue_house");
                yield return Say("EUDORO", sure ? "¡NO, NO! ¡ME OBLIGARON! ATAGINO DIJO QUE ME HARIA COLGAR SI NO... ¡Y PAGABA TAN BIEN!" : "¿YO? ¿Y QUE PRUEBA TIENES? ... ESTA BIEN, ESTA BIEN, FUI YO. ¡PERO NO ME HAGAIS DAÑO!");
                yield return Say("PANTITES", "LO DEJAREMOS ATADO EN LA BODEGA HASTA QUE ESTEMOS LEJOS. NADIE MAS SABRA POR DONDE SALIMOS.");
                yield return Say("ISMENIAS, EL TABERNERO", "LE DI DE COMER COMO A UN HIJO... TOMA, ESPARTANO: ES LO QUE ATAGINO LE PAGO. QUE SIRVA PARA SACAROS DE AQUI.");
                if (Taken("traitor")) { TooLate(); yield break; }
                hud?.Dialogue?.Hide();
                talking = false;
                Purse += 30;
                hud?.ShowMessage("ISMENIAS TE DA LOS DARICOS DE ATAGINO  (+30 DRACMAS, TIENES " + Purse + ")", 4f);
                D.Act("m_traitor_found");
            }
            else
            {
                yield return Say("EUTIMIA", "¿YO? ¿DESPUES DE ESCONDEROS EN MI PROPIA CASA?");
                yield return Say("ISMENIAS, EL TABERNERO", "¿MI MUJER? ... CALLA, ESPARTANO. NO QUIERO OIR UNA PALABRA MAS. COGED LO VUESTRO Y MARCHAOS CUANTO ANTES.");
                if (Taken("traitor")) { TooLate(); yield break; }
                hud?.Dialogue?.Hide();
                talking = false;
                D.Act("m_traitor_wrong");
            }
        }

        // ------------------------------------------------------------------ the second ways
        /// <summary>The pit: the scribe's bet is on (the seal not got yet).</summary>
        public bool WantsPitSeal => Given && !Has("seal");

        /// <summary>The fight for the scribe's seal is over.</summary>
        public void PitDone(bool won) => StartCoroutine(PitAfter(won));
        IEnumerator PitAfter(bool won)
        {
            yield return new WaitForSeconds(3.8f);
            talking = true;
            if (won)
            {
                yield return Say("FILOCLES, ESCRIBA DEL CONSEJO", "¡POR TODOS LOS DIOSES! ¿Y AHORA QUE LE DIGO AL ARCONTE? ... TOMA, TOMA, ES TUYO. Y NO ME HAS VISTO NUNCA.");
                hud?.Dialogue?.Hide();
                talking = false;
                D.Act("m_seal");
            }
            else
            {
                yield return Say("FILOCLES, ESCRIBA DEL CONSEJO", "¡JA! EL SELLO SE QUEDA CONMIGO. VUELVE CUANDO SEPAS PELEAR, FORASTERO.");
                hud?.Dialogue?.Hide();
                talking = false;
            }
        }

        /// <summary>The drain's grate behind the barracks: crouched and still by night, one hears the soldiers talk.</summary>
        IEnumerator Listen()
        {
            talking = true;
            var M = ThebesCity.Marks;
            Vector3 at = M["barracks_listen"];
            float need = 8f, t = 0f;
            Listening = true;
            hud?.ShowMessage("TE QUEDAS QUIETO JUNTO A LA REJA, AGACHADO, Y ESCUCHAS...", 3f);
            while (t < need)
            {
                if (Flat(player.transform.position - at) > 2.6f) { hud?.ShowMessage("TE HAS ALEJADO DE LA REJA", 2.5f); break; }
                if (!player.Crouching) { hud?.ShowMessage("DE PIE TE VERIAN DESDE EL PATIO: AGACHATE", 2.5f); t = Mathf.Max(0f, t - Time.deltaTime * 2f); }
                else t += Time.deltaTime;
                yield return null;
            }
            Listening = false;
            if (t < need) { talking = false; yield break; }
            yield return Say("TEBANO", "...Y MAÑANA OTRA VEZ LA PUERTA ELECTRA. TODA LA NOCHE DE PIE, Y LOS DE LA MAÑANA SIEMPRE LLEGAN TARDE.");
            yield return Say("TEBANO", "PUES NOSOTROS NOS VAMOS CUANDO SALEN LOS CARROS DEL ALBA, Y QUE MIRE EL PERSA. QUE LOS PAGUE EL REY, SI QUIERE OJOS.");
            hud?.Dialogue?.Hide();
            talking = false;
            D.Act("m_guardchange");
        }
        public bool Listening { get; private set; }

        // ------------------------------------------------------------------ a step done (in every game of the party)
        public void Done(string step)
        {
            if (Has(step)) return;
            if (System.Array.IndexOf(Steps, step) < 0)
            {
                D.Learn(step);
                if (!step.EndsWith("_on") && (System.Array.IndexOf(ResJobs, step) >= 0 || System.Array.IndexOf(ThiefJobs, step) >= 0))
                {
                    bool res = System.Array.IndexOf(ResJobs, step) >= 0;
                    int jn = 0; foreach (var j in res ? ResJobs : ThiefJobs) if (Has(j)) jn++;
                    hud?.ShowBanner("TRABAJO CUMPLIDO  (" + jn + "/3)", res ? "PARA ISMENIAS Y LOS QUE RESISTEN" : "PARA GLAUCO EL ZORRO", new Color(1f, 0.8f, 0.25f));
                    D.BannerFor(3.5f);
                    Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.3f);
                }
                AtaginoDone(step);
                if (step == "clue_house") hud?.ShowMessage("PISTA: EL MUCHACHO DE LA TABERNA VA CADA NOCHE A CASA DE ATAGINO", 4.5f);
                if (step == "traitor_found") { hud?.ShowBanner("EL TRAIDOR", "EUDORO QUEDA ATADO EN LA BODEGA: NADIE SABRA POR DONDE SALIS", new Color(1f, 0.8f, 0.25f)); D.BannerFor(4f); }
                if (step == "traitor_wrong") { hud?.ShowBanner("EL TRAIDOR", "ISMENIAS NO QUIERE OIR MAS. ¿Y SI NO ERA ELLA?", new Color(0.85f, 0.5f, 0.35f)); D.BannerFor(4f); }
                D.Save();
                Debug.Log($"[TEB] the traitor: {step}");
                return;
            }
            D.Learn(step);
            int n = Count;
            string title = step == "seal" ? "EL SALVOCONDUCTO" : step == "carter" ? "EL CARRO" : "EL CAMBIO DE GUARDIA";
            string sub = step == "seal" ? "UN SALVOCONDUCTO CON EL SELLO DE TEBAS"
                       : step == "carter" ? (ByCleon ? "CLEON OS ESPERA AL ALBA EN LA PUERTA ELECTRA" : "DAMON OS ESPERA AL ALBA EN LA PUERTA ELECTRA")
                       : "AL ALBA, CUANDO SALEN LOS CARROS, NADIE MIRA LA PUERTA ELECTRA";
            hud?.ShowBanner(title + "  (" + n + "/3)", n == 3 ? "TODO LISTO: AL ALBA, A LA PUERTA ELECTRA" : sub, new Color(1f, 0.8f, 0.25f));
            D.BannerFor(4f);
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.3f);
            D.Save();
            Debug.Log($"[TEB] the main line: {step} done ({n}/3)");
        }

        /// <summary>What the gate lacks, said as Ismenias would.</summary>
        public string Missing()
        {
            var l = new List<string>();
            if (!Has("seal")) l.Add("EL SALVOCONDUCTO SELLADO");
            if (!Has("carter")) l.Add("UN CARRO");
            if (!Has("guardchange")) l.Add("SABER CUANDO CAMBIA LA GUARDIA");
            return string.Join(", ", l);
        }

        /// <summary>The gate opens to them only at dawn, with the carts.</summary>
        public static bool Dawn => Thebes.Hour >= 5f && Thebes.Hour < 9.5f;

        /// <summary>Where the compass points: the step that suits the hour, else the next one, else the gate.</summary>
        public bool Target(out Vector3 at, out string name)
        {
            var M = ThebesCity.Marks;
            at = Vector3.zero; name = null;
            if (!Given) return false;
            if (Ready) { if (M.TryGetValue("electra_in", out at)) { name = "PUERTA ELECTRA"; return true; } return false; }
            string pick = null;
            if (Thebes.Night && !Has("seal")) pick = "seal";
            else if (Evening && !Has("guardchange")) pick = "guardchange";
            else if (MarketHours && !Has("carter")) pick = "carter";
            if (pick == null) foreach (var s in Steps) if (!Has(s)) { pick = s; break; }
            switch (pick)
            {
                case "seal": name = "EL CONSEJO"; return M.TryGetValue("seal_post0", out at);
                case "guardchange": name = "EL TUERTO"; return M.TryGetValue("inn_tuerto_door", out at);
                default: name = ByCleon ? "CLEON" : "EL LABRADOR"; at = ThebesGen.At(690f, 772f, 0.1f); return true;
            }
        }

        /// <summary>The inventory's MISION.</summary>
        public void Quests(List<KeyValuePair<string, string>> l)
        {
            if (!Given) return;
            l.Add(new KeyValuePair<string, string>("Salir por la puerta Electra" + (Ready ? "  (LISTO)" : "  (" + Count + "/3)"),
                Ready ? "Tienes lo que hace falta. Al alba, con los carros, a la puerta Electra, al sur de la ciudad."
                      : "Ismenias dice que para pasar la puerta al alba hace falta: " + Missing().ToLowerInvariant() + "."));
            if (Has("q_traitor") && !Has("traitor_found") && !Has("traitor_wrong"))
                l.Add(new KeyValuePair<string, string>("El traidor", "Alguien os vendio a los persas. Solo lo sabian Ismenias, su mujer Eutimia y Eudoro, el muchacho de la bodega."
                    + (Has("clue_purse") ? " El oficial persa llevaba una bolsa de Atagino \"para E.\"." : "") + (Has("clue_house") ? " El portero de Atagino dice que el muchacho de la taberna va cada noche." : " Atagino vive en el barrio noble: su portero sabra algo.")
                    + " Cuando lo sepas, diselo a Ismenias."));
            FactionQuests(l);
            if (!Has("seal")) l.Add(new KeyValuePair<string, string>("El salvoconducto", "En la sala del consejo, en el agora. De dia esta lleno de escribas; de noche lo cuidan dos centinelas en el portico. Agachado y por detras no te ven. O en el foso de los pugiles: un escriba del consejo apuesta lo que no es suyo."));
            if (!Has("carter")) l.Add(new KeyValuePair<string, string>("El carro", "Un labrador que sepa callar, en el mercado del agora, de dia."));
            if (!Has("guardchange")) l.Add(new KeyValuePair<string, string>("El cambio de guardia", "Los soldados francos beben en la taberna del Tuerto al anochecer: un vino afloja cualquier lengua. O, de noche, escuchar agachado junto a la reja del desague del cuartel, en su muro norte."));
        }
    }
}
