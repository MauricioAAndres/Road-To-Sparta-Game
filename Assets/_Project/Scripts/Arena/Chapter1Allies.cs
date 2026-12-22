using System.Collections;
using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gladiator.Arena
{
    /// <summary>
    /// The camps of the Greek allies in chapter I (the Phocians by the mountain path, the Corinthians on the coast road, the
    /// Locrians near the wall). Each captain has two simple jobs, one after the other, for drachmas: a band to finish off, or
    /// what bandits stole from them to bring back (its guards first). The band and the guards are made when the job is
    /// taken, and only while it is to do (online: by the host, as its fighters). And in each camp, and in Kleandros's, a
    /// strong man arm-wrestles whoever sits at his barrel: left and right click in turn to push the bar over (1 or 2
    /// drachmas a win, once a day each; each one pulls in his own way).
    /// </summary>
    public class Chapter1Allies : MonoBehaviour
    {
        public static Chapter1Allies Instance { get; private set; }
        Fighter player; GameHUD hud; ArenaBootstrap boot;

        // ------------------------------------------------------------------ the camps and their people
        public class Camp { public string Id, Name, Captain, Wrestler, Lore; }
        public static readonly Camp[] Camps =
        {
            new Camp { Id = "focios", Name = "EL CAMPAMENTO FOCIO", Captain = "Alcmeon", Wrestler = "Lampon",
                Lore = "SOMOS MIL FOCIOS. LEONIDAS NOS PUSO A GUARDAR EL SENDERO DE LA MONTAÑA, PERO NOS MANDO BAJAR CUANDO LOS PERSAS LO ENCONTRARON. AHORA CUIDAMOS QUE NADIE MAS SUBA POR AQUI." },
            new Camp { Id = "corintios", Name = "EL CAMPAMENTO CORINTIO", Captain = "Aristeas", Wrestler = "Polidamante",
                Lore = "CUATROCIENTOS CORINTIOS VOLVEMOS A CASA POR LA COSTA. LEONIDAS NOS DEJO IR. NO NOS GUSTO IRNOS, ESPARTANO, QUE LO SEPAS." },
            new Camp { Id = "locrios", Name = "EL CAMPAMENTO LOCRIO", Captain = "Menon", Wrestler = "Ctesifonte",
                Lore = "LOS LOCRIOS DE OPUNTE ESPERAMOS AQUI, CERCA DE LA MURALLA, A QUE LOS TEBANOS NOS DEJEN PASAR. NO PARECEN TENER PRISA." },
        };
        public static Camp CampOf(string kind) { foreach (var c in Camps) if ("ally_" + c.Id == kind) return c; return null; }

        /// <summary>Each city's colours: the cloth, the crest, the shield.</summary>
        public static (Color cloth, Color crest, Color shield) Colours(string kind)
        {
            switch (kind)
            {
                case "ally_focios": return (new Color(0.26f, 0.4f, 0.22f), new Color(0.9f, 0.88f, 0.8f), new Color(0.24f, 0.38f, 0.2f));
                case "ally_corintios": return (new Color(0.86f, 0.82f, 0.7f), new Color(0.12f, 0.1f, 0.09f), new Color(0.7f, 0.52f, 0.24f));
                case "ally_locrios": return (new Color(0.72f, 0.52f, 0.18f), new Color(0.55f, 0.15f, 0.1f), new Color(0.62f, 0.45f, 0.16f));
                default: return (new Color(0.32f, 0.3f, 0.29f), new Color(0.2f, 0.2f, 0.2f), new Color(0.3f, 0.3f, 0.3f)); // a Thracian sellsword
            }
        }

        // ------------------------------------------------------------------ the jobs
        public class Job
        {
            public string Id, Camp, Title, Foe, Item, ItemDesc, Ask, Thanks, Step1;
            public bool Kill;          // to finish a band off (else: to bring back what its guards keep)
            public int N, Level, Reward, Xp;
            public float Px, Py;       // where (pixels of the map)
        }
        public static readonly Job[] Jobs =
        {
            new Job { Id = "f_bandits", Camp = "focios", Title = "BANDIDOS EN LAS COLINAS", Kill = true, Foe = "bandit", N = 4, Level = 2, Px = 470, Py = 410, Reward = 30, Xp = 60,
                Ask = "UNA BANDA DE BANDIDOS ACAMPA EN LAS COLINAS, AL SURESTE DE AQUI. YA ROBARON DOS MULAS NUESTRAS. ACABA CON ELLOS Y TE PAGARE TREINTA DRACMAS.",
                Step1 = "ACABA CON LOS CUATRO BANDIDOS DE LAS COLINAS, AL SURESTE DEL CAMPAMENTO FOCIO",
                Thanks = "¿LOS CUATRO? NI MIS HOMBRES LO HUBIERAN HECHO MEJOR. AQUI TIENES LO PROMETIDO." },
            new Job { Id = "f_shields", Camp = "focios", Title = "LOS ESCUDOS FOCIOS", Kill = false, Foe = "bandit", N = 3, Level = 3, Px = 376, Py = 305, Reward = 40, Xp = 70,
                Item = "Escudos focios", ItemDesc = "Una pila de escudos robados al campamento focio. Devuelveselos a Alcmeon.",
                Ask = "ANOCHE NOS ROBARON UNA CARRETA CON ESCUDOS. LOS LADRONES SUBIERON AL NOROESTE, HACIA LOS PINOS. TRAEMELOS Y SON CUARENTA DRACMAS.",
                Step1 = "RECUPERA LOS ESCUDOS ROBADOS: LOS TIENEN TRES BANDIDOS EN LOS PINOS, AL NOROESTE DEL CAMPAMENTO FOCIO",
                Thanks = "¡NUESTROS ESCUDOS! CON EL BUHO DE FOCIDE PINTADO Y TODO. TOMA TUS CUARENTA DRACMAS, TE LAS GANASTE." },
            new Job { Id = "c_scouts", Camp = "corintios", Title = "OJOS PERSAS", Kill = true, Foe = "persian", N = 4, Level = 1, Px = 870, Py = 180, Reward = 35, Xp = 70,
                Ask = "HAY EXPLORADORES PERSAS EN LAS LOMAS DEL NORESTE, VIGILANDO EL CAMINO DE LA COSTA. SI NOS SIGUEN, NOS CAERAN ENCIMA DE NOCHE. ACABA CON ELLOS: TREINTA Y CINCO DRACMAS.",
                Step1 = "ACABA CON LOS CUATRO EXPLORADORES PERSAS DE LAS LOMAS, AL NORESTE DEL CAMPAMENTO CORINTIO",
                Thanks = "SIN OJOS EL PERSA ANDA A CIEGAS. BIEN HECHO, ESPARTANO. CORINTO PAGA LO QUE DEBE." },
            new Job { Id = "c_spears", Camp = "corintios", Title = "LANZAS DE CORINTO", Kill = false, Foe = "bandit", N = 4, Level = 3, Px = 742, Py = 205, Reward = 45, Xp = 80,
                Item = "Lanzas corintias", ItemDesc = "Un haz de lanzas de fresno con puntas de bronce. Son de los corintios: devuelveselas a Aristeas.",
                Ask = "UNOS BANDIDOS NOS ROBARON UN HAZ DE LANZAS MIENTRAS DORMIAMOS. LAS TIENEN AL OESTE, JUNTO AL CAMINO, ENTRE LOS ARBOLES. SON CUATRO. CUARENTA Y CINCO DRACMAS SI LAS TRAES.",
                Step1 = "RECUPERA LAS LANZAS ROBADAS: LAS GUARDAN CUATRO BANDIDOS AL OESTE DEL CAMPAMENTO CORINTIO",
                Thanks = "¡LAS LANZAS! CONTALAS... ESTAN TODAS. TOMA, CUARENTA Y CINCO DRACMAS DE PLATA CORINTIA." },
            new Job { Id = "l_bandits", Camp = "locrios", Title = "LADRONES JUNTO A LA MURALLA", Kill = true, Foe = "bandit", N = 5, Level = 3, Px = 795, Py = 598, Reward = 40, Xp = 80,
                Ask = "CINCO BANDIDOS ASALTAN A LOS QUE ESPERAN JUNTO A LA MURALLA, AL ESTE DE AQUI. MIS HOMBRES NO PUEDEN DEJAR EL CAMPAMENTO. ACABA CON ELLOS: CUARENTA DRACMAS.",
                Step1 = "ACABA CON LOS CINCO BANDIDOS JUNTO A LA MURALLA, AL ESTE DEL CAMPAMENTO LOCRIO",
                Thanks = "LOS QUE ESPERAN EN LA MURALLA DORMIRAN TRANQUILOS. AQUI TIENES TUS DRACMAS, ESPARTANO." },
            new Job { Id = "l_arrows", Camp = "locrios", Title = "LAS FLECHAS ROBADAS", Kill = false, Foe = "bandit", N = 3, Level = 2, Px = 686, Py = 546, Reward = 30, Xp = 60,
                Item = "Haces de flechas", ItemDesc = "Las flechas de los arqueros locrios, robadas por bandidos. Devuelveselas a Menon.",
                Ask = "NUESTROS ARQUEROS SE QUEDARON SIN FLECHAS: SE LAS LLEVARON TRES BANDIDOS AL NOROESTE, CAMINO DE LA ALDEA. TRAELAS Y SON TREINTA DRACMAS.",
                Step1 = "RECUPERA LAS FLECHAS ROBADAS: LAS GUARDAN TRES BANDIDOS AL NOROESTE DEL CAMPAMENTO LOCRIO",
                Thanks = "¡FLECHAS! MIS ARQUEROS TE BESARIAN LOS PIES. TOMA TUS TREINTA DRACMAS." },
        };
        public static Job JobById(string id) { foreach (var j in Jobs) if (j.Id == id) return j; return null; }
        static string Done(Job j) => j.Id + (j.Kill ? "_done" : "_got");
        static string Paid(Job j) => j.Id + "_paid";
        static string Given(Job j) => "q_" + j.Id;

        /// <summary>The jobs as quests (for Chapter1Quests.All).</summary>
        public static Chapter1Quests.Quest[] Quests()
        {
            var l = new List<Chapter1Quests.Quest>();
            foreach (var j in Jobs)
            {
                var c = CampById(j.Camp);
                l.Add(new Chapter1Quests.Quest
                {
                    Id = j.Id, Title = j.Title, Given = Given(j), Ordered = true,
                    Steps = new[] { j.Step1, "VUELVE CON " + c.Captain.ToUpperInvariant() + " EN " + c.Name },
                    Facts = new[] { Done(j), Paid(j) }, Where = new[] { j.Id + "_spot", j.Camp + "_captain" }, Kill = new[] { 40f, 0f },
                });
            }
            return l.ToArray();
        }
        static Camp CampById(string id) { foreach (var c in Camps) if (c.Id == id) return c; return null; }

        /// <summary>The things of the jobs carried (the inventory's MISION).</summary>
        public static void Carried(Chapter1Quests q, List<KeyValuePair<string, string>> l)
        {
            foreach (var j in Jobs) if (!j.Kill && q.Has(Done(j)) && !q.Has(Paid(j))) l.Add(new KeyValuePair<string, string>(j.Item, j.ItemDesc));
        }

        // ------------------------------------------------------------------ making it
        class Band { public readonly List<Fighter> Foes = new List<Fighter>(); public readonly List<GameObject> Props = new List<GameObject>(); public Ch1Thing Loot; public bool Made; }
        readonly Dictionary<string, Band> bands = new Dictionary<string, Band>();
        Transform propRoot;

        public static Chapter1Allies Attach(GameObject host, Fighter p, GameHUD h, ArenaBootstrap b)
        {
            var c = host.AddComponent<Chapter1Allies>();
            c.player = p; c.hud = h; c.boot = b;
            Instance = c;
            c.propRoot = new GameObject("Ch1AllyJobs").transform;
            foreach (var j in Jobs)
            {
                Vector3 at = Spot(j);
                Chapter1Places.Marks[j.Id + "_spot"] = at;
                var band = new Band();
                c.bands[j.Id] = band;
                if (!j.Kill)
                {
                    band.Loot = new Ch1Thing { Kind = "allyloot", Where = j.Id, Pos = at + new Vector3(1.4f, 0f, 0.8f), Key = j.Id };
                    Chapter1Places.Things.Add(band.Loot);
                }
            }
            Debug.Log($"[ALLY] {Camps.Length} allied camps, {Jobs.Length} jobs, {Wrestlers.Length} arm-wrestlers");
            return c;
        }

        static Vector3 Spot(Job j)
        {
            float x = Chapter1Gen.WorldX(j.Px), z = Chapter1Gen.WorldZ(j.Py);
            return new Vector3(x, Chapter1Land.HeightAt(x, z), z);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var b in bands.Values) { foreach (var f in b.Foes) if (f != null) Destroy(f.gameObject); }
            if (propRoot != null) Destroy(propRoot.gameObject);
            ui?.Destroy();
        }

        static Gladiator.Net.NetSession Net { get { var n = Gladiator.Net.NetSession.Instance; return n != null && n.InGame ? n : null; } }
        static bool Host => Net == null || Net.IsHost;

        float tick;
        void Update()
        {
            if (Wrestling) return;
            if ((tick -= Time.deltaTime) > 0f) return;
            tick = 0.5f;
            var Q = Chapter1Quests.Instance;
            if (Q == null || player == null) return;
            foreach (var j in Jobs)
            {
                var b = bands[j.Id];
                bool todo = Q.Has(Given(j)) && !Q.Has(Done(j));
                Vector3 at = Spot(j);
                float d = Flat(player.transform.position - at);
                if (SplitScreen.Second != null) d = Mathf.Min(d, Flat(SplitScreen.Second.transform.position - at));
                if (todo && !b.Made && Host && d < 210f) MakeBand(j, b);
                if (b.Made)
                {
                    int alive = 0; foreach (var f in b.Foes) if (f != null && f.IsAlive) alive++;
                    if (alive == 0 && j.Kill && !Q.Has(Done(j))) { Q.Set(Done(j)); hud?.ShowMessage("¡NO QUEDA NINGUNO! VUELVE CON " + CampById(j.Camp).Captain.ToUpperInvariant() + " A COBRAR", 4f); Debug.Log($"[ALLY] {j.Id}: the band is down"); }
                    if (!todo && Q.Has(Done(j)) && d > 120f) Unmake(b, false); // (done and gone: the bodies and the camp away)
                    else if (todo && d > 380f && alive == b.Foes.Count) Unmake(b, true); // (left alone: made again on the way back)
                }
            }
        }
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        /// <summary>The band of a job (the tests).</summary>
        public List<Fighter> FoesOf(string id) => bands.TryGetValue(id, out var b) ? b.Foes : null;

        void MakeBand(Job j, Band b)
        {
            b.Made = true;
            Vector3 c = Spot(j);
            // their camp: a fire and their things; what they stole beside it
            var fire = ModelProps.Spawn(propRoot, "campfire", c, 0.6f, 0f);
            if (fire != null) b.Props.Add(fire);
            var crate = ModelProps.Spawn(propRoot, "crates_sacks", c + new Vector3(-2.2f, 0f, -1.5f), 1f, Random.Range(0f, 360f));
            if (crate != null) b.Props.Add(crate);
            if (!j.Kill)
            {
                var loot = ModelProps.Spawn(propRoot, j.Id == "f_shields" ? "crates_sacks" : "weapon_rack", b.Loot.Pos, j.Id == "f_shields" ? 0.9f : 1.6f, 25f);
                if (loot != null) { loot.name = "Loot_" + j.Id; b.Props.Add(loot); }
            }
            var fresh = new List<Fighter>();
            for (int k = 0; k < j.N; k++)
            {
                float a = k * Mathf.PI * 2f / j.N + 0.4f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (3.5f + (k % 2) * 1.2f);
                p.y = Chapter1Land.HeightAt(p.x, p.z) + 0.3f;
                Fighter f = j.Foe == "persian" ? boot.SpawnPersian(p, 1, 80 + k) : boot.SpawnBandit(p, 90 + k + (j.Id.GetHashCode() & 15), j.Level);
                if (f == null) continue;
                Chapter1Director.Put(f, p);
                if (j.Foe == "persian") f.DisplayName = "Explorador persa";
                b.Foes.Add(f); fresh.Add(f);
            }
            if (Net != null) Gladiator.Net.NetArena.Instance?.AddBots(fresh);
            Debug.Log($"[ALLY] {j.Id}: {b.Foes.Count} {j.Foe}s made at {c}");
        }

        void Unmake(Band b, bool again)
        {
            var gone = new List<Fighter>();
            foreach (var f in b.Foes) if (f != null) { gone.Add(f); boot.Enemies.Remove(f); Destroy(f.gameObject); }
            if (Net != null && gone.Count > 0) Gladiator.Net.NetArena.Instance?.RemoveBots(gone);
            foreach (var g in b.Props) if (g != null) Destroy(g);
            b.Foes.Clear(); b.Props.Clear();
            b.Made = !again && b.Made;
            if (again) b.Made = false;
        }

        /// <summary>The stolen goods can be taken: the job taken, not yet done, and no guard on his feet.</summary>
        public bool Takeable(Ch1Thing t)
        {
            var j = JobById(t.Key); var Q = Chapter1Quests.Instance;
            if (j == null || Q == null || !Q.Has(Given(j)) || Q.Has(Done(j))) return false;
            var b = bands[j.Id];
            if (!b.Made && Host) return false;
            foreach (var f in b.Foes) if (f != null && f.IsAlive) return false;
            return true;
        }
        public string TakeLabel(Ch1Thing t) { var j = JobById(t.Key); return j == null ? "COGERLO" : "COGER " + j.Item.ToUpperInvariant(); }
        public void Take(Ch1Thing t)
        {
            var j = JobById(t.Key); var Q = Chapter1Quests.Instance;
            if (j == null || Q == null || !Takeable(t)) return;
            Q.Set(Done(j));
            foreach (var g in bands[j.Id].Props) if (g != null && g.name.StartsWith("Loot_")) g.SetActive(false);
            Gladiator.Audio.AudioManager.Flat2D("ui_select", 0.6f);
            hud?.ShowMessage("COGES: " + j.Item.ToUpperInvariant() + ". LLEVASELOS A " + CampById(j.Camp).Captain.ToUpperInvariant(), 4f);
            Debug.Log($"[ALLY] {j.Id}: the stolen goods taken");
        }

        // ------------------------------------------------------------------ the talk
        bool IsCaptain(Fighter man, Camp c) => c != null && man.DisplayName.StartsWith(c.Captain);
        static Wrestler WrestlerOf(Fighter man) { foreach (var w in Wrestlers) if (man.DisplayName.StartsWith(w.Name)) return w; return null; }

        public bool Greet(Fighter man, string kind, out string hello)
        {
            hello = null;
            if (kind == null || !kind.StartsWith("ally_")) return false;
            var c = CampOf(kind); var w = WrestlerOf(man);
            if (w != null) hello = w.Hello;
            else if (IsCaptain(man, c)) hello = "SALUD, ESPARTANO. SOY " + man.DisplayName.ToUpperInvariant() + ". AQUI MANDO YO.";
            else hello = Random.value < 0.5f ? "SALUD, ESPARTANO. ¿TRAES NOTICIAS DEL PASO?" : "UN ESPARTANO... DICEN QUE LEONIDAS SE QUEDO ARRIBA. QUE LOS DIOSES LO GUARDEN.";
            return true;
        }

        /// <summary>The menu with an ally (the captain's jobs, the strong man's barrel, the men's talk): handled here?</summary>
        public bool Converse(Fighter man, string kind, string said)
        {
            if (kind == null || !kind.StartsWith("ally_")) return false;
            var T = Chapter1Things.Instance; var Q = Chapter1Quests.Instance;
            var c = CampOf(kind); var w = WrestlerOf(man);
            var opts = new List<ChoiceMenu.Option>();
            if (w != null)
            {
                opts.Add(new ChoiceMenu.Option { Label = "¿UNA PULSEADA? (" + w.Prize + (w.Prize == 1 ? " DRACMA)" : " DRACMAS)"), OnChoose = () =>
                {
                    if (BeatenToday(w)) { T?.Converse(man, w.Again); return; }
                    ChoiceMenu.Instance?.Close();
                    StartCoroutine(Wrestle(man, w));
                } });
                opts.Add(new ChoiceMenu.Option { Label = "¿QUIEN ES EL MAS FUERTE AQUI?", OnChoose = () => T?.Converse(man, w.Boast) });
            }
            else if (IsCaptain(man, c) && Q != null)
            {
                Job active = null, next = null;
                foreach (var j in Jobs) if (j.Camp == c.Id)
                    {
                        if (Q.Has(Given(j)) && !Q.Has(Paid(j))) { active = j; break; }
                        if (!Q.Has(Given(j))) { next = j; break; }
                    }
                if (active != null && Q.Has(Done(active)))
                    opts.Add(new ChoiceMenu.Option { Label = active.Kill ? "YA ESTA: NO QUEDA NINGUNO." : "AQUI TIENES LO QUE TE ROBARON.", OnChoose = () => T?.Converse(man, Pay(active)) });
                else if (active != null)
                    opts.Add(new ChoiceMenu.Option { Label = "¿DONDE ERA LO DE " + active.Title + "?", OnChoose = () => T?.Converse(man, active.Ask) });
                else if (next != null)
                    opts.Add(new ChoiceMenu.Option { Label = "¿NECESITAN AYUDA?", OnChoose = () => Offer(man, next) });
                else
                    opts.Add(new ChoiceMenu.Option { Label = "¿COMO VAN LAS COSAS?", OnChoose = () => T?.Converse(man, "GRACIAS A TI, MEJOR. SI PASAS POR CORINTO, POR FOCIDE O POR OPUNTE, DI QUE ERES AMIGO NUESTRO.") });
                opts.Add(new ChoiceMenu.Option { Label = "¿QUE HACEN AQUI?", OnChoose = () => T?.Converse(man, c.Lore) });
            }
            else
            {
                opts.Add(new ChoiceMenu.Option { Label = "¿QUE HACEN AQUI?", OnChoose = () => T?.Converse(man, c != null ? c.Lore : "BEBER Y ESPERAR, COMO TODOS.") });
                if (c != null) opts.Add(new ChoiceMenu.Option { Label = "¿QUIEN MANDA AQUI?", OnChoose = () => T?.Converse(man, c.Captain.ToUpperInvariant() + ", JUNTO AL ESTANDARTE. SI BUSCAS TRABAJO, HABLA CON EL. Y SI TE SOBRA FUERZA, " + c.Wrestler.ToUpperInvariant() + " TE ESPERA EN SU BARRIL.") });
            }
            opts.Add(new ChoiceMenu.Option { Label = "ADIOS.", OnChoose = () => { } });
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant(), opts, () => { }, said);
            return true;
        }

        void Offer(Fighter man, Job j)
        {
            var T = Chapter1Things.Instance;
            var opts = new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "CUENTA CONMIGO.", OnChoose = () => { Chapter1Quests.Instance?.Set(Given(j)); Debug.Log($"[ALLY] {j.Id} taken"); T?.Converse(man, "BIEN. TE MARCO EL SITIO EN EL MAPA. VUELVE CUANDO ESTE HECHO."); } },
                new ChoiceMenu.Option { Label = "AHORA NO PUEDO.", OnChoose = () => T?.Converse(man, "COMO QUIERAS. EL TRABAJO NO SE VA A IR A NINGUN LADO.") },
            };
            ChoiceMenu.Ensure().Open(man.DisplayName.ToUpperInvariant(), opts, () => T?.Converse(man, null), j.Ask);
        }

        string Pay(Job j)
        {
            var Q = Chapter1Quests.Instance;
            if (Q == null || Q.Has(Paid(j))) return "YA TE PAGUE, ESPARTANO.";
            Q.Set(Paid(j));
            Chapter1Loot.Drachmas += j.Reward;
            Gladiator.Progression.Experience.Gain(j.Xp, "trabajo de los aliados: " + j.Id);
            hud?.ShowMessage("+" + j.Reward + " DRACMAS (TIENES " + Chapter1Loot.Drachmas + ")", 3.5f);
            Gladiator.Audio.AudioManager.Flat2D("ui_select", 0.7f);
            Chapter1Saver.Instance?.Save();
            Debug.Log($"[ALLY] {j.Id} paid: +{j.Reward} drachmas, +{j.Xp} xp");
            return j.Thanks;
        }

        // ------------------------------------------------------------------ arm-wrestling
        public class Wrestler
        {
            public string Name, Camp, Hello, Boast, Again, Win, Lose, Style;
            public int Prize;
            public float Base;      // how hard he pulls (the bar a second)
        }
        public static readonly Wrestler[] Wrestlers =
        {
            new Wrestler { Name = "Lampon", Camp = "focios", Prize = 1, Base = 0.15f, Style = "steady",
                Hello = "¿UN ESPARTANO? ¡SIENTATE AL BARRIL! A VER SI LOS DE LACONIA TENEIS BRAZOS O SOLO ESCUDOS.",
                Boast = "YO, LAMPON. DE CHICO CARGABA TERNEROS MONTAÑA ARRIBA. LOS FOCIOS NO SE ME SIENTAN ENFRENTE YA.",
                Again = "¡OTRA VEZ NO! YA ME GANASTE HOY, Y EL BRAZO TODAVIA ME DUELE. MAÑANA LA REVANCHA.",
                Win = "¡AY! ¡QUE BRAZO! TOMA, TE LO GANASTE.", Lose = "¡JA! LOS PASTORES DE FOCIDE TAMBIEN SABEMOS LO NUESTRO." },
            new Wrestler { Name = "Ctesifonte", Camp = "locrios", Prize = 2, Base = 0.19f, Style = "surges",
                Hello = "ESPARTANO. ¿PULSEAS? CUIDADO: TIRO A TIROS, Y CUANDO NO LO ESPERAS.",
                Boast = "CTESIFONTE DE OPUNTE. NO SOY EL MAS GRANDE, PERO SE CUANDO APRETAR.",
                Again = "HOY YA ME GANASTE. UNO NO SE DEJA HUMILLAR DOS VECES EN UN DIA.",
                Win = "BIEN TIRADO. AGUANTASTE MIS TIRONES. TOMA, DOS DRACMAS.", Lose = "¿VISTE? DE A TIRONES. LA PROXIMA FIJATE MEJOR." },
            new Wrestler { Name = "Polidamante", Camp = "corintios", Prize = 1, Base = 0.46f, Style = "tires",
                Hello = "SIENTATE, ESPARTANO. EN CORINTO NADIE ME HA DOBLADO EL BRAZO. NADIE.",
                Boast = "POLIDAMANTE. LEVANTO UN BUEY. EL PROBLEMA ES CUANTO RATO, JA.",
                Again = "UNA VEZ AL DIA ES SUFICIENTE VERGUENZA PARA UN CORINTIO. VUELVE MAÑANA.",
                Win = "¡POR POSEIDON! AGUANTASTE MI EMPUJE... Y ME CANSASTE. TOMA TU DRACMA.", Lose = "¡AL BARRIL! COMO TODOS. MI PRIMER EMPUJON NO LO AGUANTA NADIE." },
            new Wrestler { Name = "Bulis", Camp = "mercs", Prize = 2, Base = 0.28f, Style = "feints",
                Hello = "¿QUIERES PERDER UNA PULSEADA CON BULIS, ESPARTANO? SIENTATE.",
                Boast = "BULIS, DE TRACIA. AQUI TODOS ME DEBEN DRACMAS. ADIVINA POR QUE.",
                Again = "YA ME GANASTE HOY, Y NO ME GUSTA. VUELVE MAÑANA, SI TE ATREVES.",
                Win = "...NADIE ME GANA DOS VECES. TOMA. Y NO LO CUENTES.", Lose = "AFLOJO, Y CUANDO TE CONFIAS... ¡ZAS! ASI SE PULSEA EN TRACIA." },
        };
        /// <summary>How a wrestler pulls through a match, each in his own way.</summary>
        public class Puller
        {
            readonly Wrestler w; readonly System.Random rng; float surge, nextSurge = 2.5f;
            public Puller(Wrestler wrestler, int seed) { w = wrestler; rng = new System.Random(seed); }
            /// <summary>What the bar goes back by in this frame (<paramref name="t"/>: seconds into the match).</summary>
            public float Pull(float t, float dt)
            {
                float pull = w.Base;
                switch (w.Style)
                {
                    case "surges": if (t >= nextSurge) { surge = 1.1f; nextSurge = t + 3f + (float)rng.NextDouble() * 1.5f; } if (surge > 0f) { surge -= dt; pull += 0.28f; } break;
                    case "tires": pull = Mathf.Lerp(0.12f, w.Base, Mathf.Exp(-t / 5f)); break;
                    case "feints":
                        if (t >= nextSurge) { surge = 1.6f; nextSurge = t + 2.4f + (float)rng.NextDouble() * 2f; }
                        if (surge > 0.6f) { surge -= dt; pull = 0.06f; } // (he lets go a little...)
                        else if (surge > 0f) { surge -= dt; pull += 0.38f; } // (...and slams)
                        break;
                }
                return pull * dt;
            }
        }
        public static Wrestler WrestlerByName(string n) { foreach (var w in Wrestlers) if (w.Name == n) return w; return null; }

        readonly Dictionary<string, int> beatenOn = new Dictionary<string, int>();
        public bool BeatenToday(Wrestler w) => beatenOn.TryGetValue(w.Name, out int d) && d == Chapter1.Day;
        public bool Wrestling { get; private set; }
        /// <summary>The last match: did he win, how long it lasted, the bar at the end.</summary>
        public bool LastWon { get; private set; }
        public float LastSeconds { get; private set; }
        public int Wins { get; private set; }
        /// <summary>The tests: presses a second the player makes by himself (in turn), 0 = the real buttons.</summary>
        public float BotRate;
        /// <summary>The bar now (0 lost, 1 won), for the tests.</summary>
        public float Bar { get; private set; }

        WrestleBar ui;
        // (alternating 6 a second beats Lampon, 7 Polidamante, 8 Ctesifonte, 9 Bulis: the same button again hardly counts)
        const float Push = 0.035f, Same = 0.006f, Limit = 25f;

        IEnumerator Wrestle(Fighter man, Wrestler w)
        {
            if (Wrestling) yield break;
            string tableId = w.Camp + "_table";
            if (!Chapter1Places.Marks.TryGetValue(tableId, out var table)) yield break;
            Vector3 dir = Chapter1Places.Marks.TryGetValue(tableId + "_dir", out var dd) ? dd : Vector3.right;
            dir.y = 0f; dir.Normalize();
            Wrestling = true;
            var pc = player.GetComponent<PlayerController>();
            bool pcWas = pc != null && pc.enabled;
            if (pc != null) pc.enabled = false;
            player.Move(Vector3.zero);
            // the two at the barrel, face to face
            Vector3 groundAt(Vector3 p) { p.y = Chapter1Land.HeightAt(p.x, p.z) + 0.05f; return p; }
            Vector3 mine = groundAt(Stand(table, dir)), his = groundAt(Stand(table, -dir));
            var pp = player.GetComponent<Gladiator.Character.HumanoidPoser>(); var pm = man.GetComponent<Gladiator.Character.HumanoidPoser>();
            void pose(float to) { Grip(player, pp, table, to); Grip(man, pm, table, 1f - to); }
            Vector3 hisWas = man.transform.position; Quaternion hisRot = man.transform.rotation;
            Chapter1Director.Put(player, mine); player.SetFacing(dir);
            man.transform.position = his; man.SetFacing(-dir);
            var wp = player.CurrentWeapon; var wm = man.CurrentWeapon;
            if (wp != null) wp.gameObject.SetActive(false);
            if (wm != null) wm.gameObject.SetActive(false);
            var sp = player.EquippedShield; var sm = man.EquippedShield;
            if (sp != null && sp.Visual != null) sp.Visual.gameObject.SetActive(false);
            if (sm != null && sm.Visual != null) sm.Visual.gameObject.SetActive(false);
            player.ExternalArmControl = true; man.ExternalArmControl = true;
            // the camera from the side
            ArenaCamera cam = Camera.main != null ? Camera.main.GetComponent<ArenaCamera>() : null;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            if (cam != null)
            {
                cam.enabled = false;
                Vector3 mid = table + Vector3.up * 0.12f;
                cam.transform.position = mid + side * 2.7f + Vector3.up * 0.5f - dir * 0.3f;
                cam.transform.rotation = Quaternion.LookRotation(mid - Vector3.up * 0.4f - cam.transform.position); // (the barrel high on the screen, the bar below)
            }
            if (ui == null || !ui.Alive) ui = new WrestleBar(hud != null && hud.Compass != null ? hud.Compass.transform.parent : null);
            ui.Show("PULSEADA CON " + man.DisplayName.ToUpperInvariant());
            Debug.Log($"[WRESTLE] with {w.Name} ({w.Style}, pulls {w.Base:0.00}/s): table {table} me {player.transform.position} him {man.transform.position} camera {(cam != null ? cam.transform.position.ToString() : "none")}; my body seen: {Seen(player)} of {player.GetComponentsInChildren<Renderer>(true).Length}, active {player.gameObject.activeInHierarchy}");
            // the count
            for (int i = 3; i > 0; i--) { ui.Count(i.ToString()); pose(0.5f); yield return new WaitForSeconds(0.55f); }
            ui.Count("¡YA!");
            float v = 0.5f, t = 0f, botAcc = 0f;
            int last = -1; bool won = false, decided = false;
            var puller = new Puller(w, w.Name.GetHashCode() ^ Chapter1.Day);
            while (t < Limit)
            {
                float dt = Time.deltaTime; t += dt;
                if (t > 0.6f) ui.Count("");
                // the player: left and right, in turn
                int press = -1;
                if (BotRate > 0f) { botAcc += dt * BotRate; if (botAcc >= 1f) { botAcc -= 1f; press = last == 0 ? 1 : 0; } }
                else if (GameInput.LightAttackPressed) press = 0;
                else if (GameInput.HeavyAttackPressed) press = 1;
                if (press >= 0) { v += press != last ? Push : Same; last = press; }
                v -= puller.Pull(t, dt); // him: each pulls in his own way
                v = Mathf.Clamp01(v);
                Bar = v;
                ui.Set(v);
                pose(v);
                if (pp != null && pm != null) LastHands = Vector3.Distance(pp.Rig.Bones[Gladiator.Character.SomaSkeleton.RightHand].position, pm.Rig.Bones[Gladiator.Character.SomaSkeleton.RightHand].position);
                if (v >= 1f) { won = true; decided = true; break; }
                if (v <= 0f) { won = false; decided = true; break; }
                yield return null;
            }
            if (!decided) won = v > 0.5f;
            LastWon = won; LastSeconds = t;
            Gladiator.Audio.AudioManager.At3D(won ? "hit_heavy" : "block", table, 0.5f);
            ArenaCamera.Shake(0.15f);
            pose(won ? 1f : 0f);
            ui.Result(won ? 1 : -1);
            Debug.Log($"[WRESTLE] {(won ? "won" : "lost")} against {w.Name} in {t:0.0} s (bar {v:0.00})");
            yield return new WaitForSeconds(1.4f);
            // back as they were
            ui.Hide();
            player.ExternalArmControl = false; man.ExternalArmControl = false;
            if (pp != null) pp.FistAt = null;
            if (pm != null) pm.FistAt = null;
            if (wp != null) wp.gameObject.SetActive(true);
            if (wm != null) wm.gameObject.SetActive(true);
            if (sp != null && sp.Visual != null) sp.Visual.gameObject.SetActive(true);
            if (sm != null && sm.Visual != null) sm.Visual.gameObject.SetActive(true);
            man.transform.SetPositionAndRotation(hisWas, hisRot);
            if (cam != null) cam.enabled = true;
            if (pc != null) pc.enabled = pcWas;
            Wrestling = false;
            string said = won ? w.Win : w.Lose;
            if (won)
            {
                Wins++;
                beatenOn[w.Name] = Chapter1.Day;
                Chapter1Loot.Drachmas += w.Prize;
                hud?.ShowMessage("+" + w.Prize + (w.Prize == 1 ? " DRACMA" : " DRACMAS") + " (TIENES " + Chapter1Loot.Drachmas + ")", 3f);
            }
            Chapter1Things.Instance?.Converse(man, said);
        }

        static int Seen(Fighter f) { int n = 0; foreach (var r in f.GetComponentsInChildren<Renderer>(true)) if (r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff) n++; return n; }

        /// <summary>Where one stands to wrestle over a barrel, looking along <paramref name="dir"/>: close to it, his right shoulder before the grip.</summary>
        public static Vector3 Stand(Vector3 table, Vector3 dir) => table - dir * 0.5f - Vector3.Cross(Vector3.up, dir) * 0.13f;

        /// <summary>His right hand in the one grip the two share over the barrel (<paramref name="top"/>: the middle of its lid),
        /// which goes down to the side of who is losing (v: 1 he wins, to his left).</summary>
        public static void Grip(Fighter f, Gladiator.Character.HumanoidPoser poser, Vector3 top, float v)
        {
            if (f == null || f.ArmPivot == null || poser == null) return;
            Vector3 dir = f.transform.forward; dir.y = 0f; dir.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            float lean = (v - 0.5f) * 2f, shake = Mathf.Abs(lean) > 0.001f ? Mathf.Sin(Time.time * 37f) * 0.006f : 0f;
            float a = lean * 72f * Mathf.Deg2Rad;
            Vector3 up = Vector3.up * Mathf.Cos(a) - right * Mathf.Sin(a);
            Vector3 grip = top + up * 0.24f + Vector3.up * (0.02f + shake);
            f.ArmPivot.rotation = Quaternion.LookRotation(up + dir * 0.35f, -dir);
            poser.FistAt = grip + Vector3.Cross(up, dir) * 0.02f - dir * 0.045f;
        }
        /// <summary>Tests: how far apart the wrists of the last two were in the middle of the match.</summary>
        public float LastHands { get; private set; }
    }

    /// <summary>The arm-wrestling's bar on the screen (chapter I's camps and the online room's yard).</summary>
    public class WrestleBar
    {
        readonly RectTransform ui, knot; readonly Image fillL; readonly Text title, help, count;
        readonly GameObject own;
        public bool Alive => ui != null;

        /// <summary>Under <paramref name="root"/>, or on a canvas of its own (null).</summary>
        public WrestleBar(Transform root)
        {
            if (root == null)
            {
                own = new GameObject("WrestleCanvas"); var cv = own.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 60;
                var sc = own.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280f, 720f); sc.matchWidthOrHeight = 1f;
                root = own.transform;
            }
            ui = PS2UI.Anchored(PS2UI.Rect(root, "Wrestle", new Color(0.08f, 0.05f, 0.03f, 0.82f)), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(560f, 110f));
            title = PS2UI.Text(ui, "", 20, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(540f, 26f), PS2UI.Gold);
            help = PS2UI.Text(ui, "", 13, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(540f, 18f), PS2UI.Parchment);
            var frame = PS2UI.Anchored(PS2UI.Rect(ui, "Frame", new Color(0.02f, 0.01f, 0.01f)), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(504f, 26f));
            var bg = PS2UI.Rect(frame, "Him", new Color(0.6f, 0.16f, 0.12f)); PS2UI.Stretch(bg, 2f);
            var fl = PS2UI.Rect(bg, "You", new Color(0.9f, 0.7f, 0.25f));
            fl.anchorMin = Vector2.zero; fl.anchorMax = new Vector2(0.5f, 1f); fl.offsetMin = fl.offsetMax = Vector2.zero;
            fillL = fl.GetComponent<Image>();
            var mid = PS2UI.Rect(bg, "Middle", new Color(1f, 1f, 1f, 0.35f)); mid.anchorMin = new Vector2(0.5f, 0f); mid.anchorMax = new Vector2(0.5f, 1f); mid.sizeDelta = new Vector2(2f, 0f);
            knot = PS2UI.Rect(bg, "Hands", Color.white); knot.anchorMin = knot.anchorMax = new Vector2(0.5f, 0.5f); knot.sizeDelta = new Vector2(8f, 30f);
            PS2UI.Text(ui, "TU", 13, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(34f, 12f), new Vector2(60f, 16f), PS2UI.Parchment);
            PS2UI.Text(ui, "EL", 13, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-34f, 12f), new Vector2(60f, 16f), PS2UI.Parchment);
            count = PS2UI.Text(root, "", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(500f, 50f), Color.white);
            count.transform.SetParent(ui, true);
            ui.gameObject.SetActive(false);
        }

        public void Show(string name)
        {
            ui.gameObject.SetActive(true);
            title.text = name;
            help.text = GameInput.UsingGamepad ? "ALTERNA X E Y LO MAS RAPIDO QUE PUEDAS" : "ALTERNA CLIC IZQUIERDO Y CLIC DERECHO LO MAS RAPIDO QUE PUEDAS";
            count.color = Color.white; count.text = "";
            Set(0.5f);
        }
        /// <summary>The bar (1: you win).</summary>
        public void Set(float v) { fillL.rectTransform.anchorMax = new Vector2(v, 1f); knot.anchorMin = knot.anchorMax = new Vector2(v, 0.5f); }
        public void Count(string s) { if (count.text != s) count.text = s; }
        /// <summary>1 won, -1 lost, 0 a draw.</summary>
        public void Result(int r)
        {
            count.text = r > 0 ? "¡GANASTE!" : r < 0 ? "¡PERDISTE!" : "EMPATE";
            count.color = r > 0 ? new Color(1f, 0.85f, 0.3f) : r < 0 ? new Color(0.9f, 0.35f, 0.3f) : Color.white;
        }
        public void Hide() { if (ui != null) ui.gameObject.SetActive(false); }
        public void Destroy() { if (own != null) Object.Destroy(own); else if (ui != null) Object.Destroy(ui.gameObject); }
    }
}
