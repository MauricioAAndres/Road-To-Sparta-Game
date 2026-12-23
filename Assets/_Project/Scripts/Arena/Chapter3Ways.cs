using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.PS2Style;
using Gladiator.UI;
using UnityEngine;
using G3 = Gladiator.Arena.Chapter3Gen;

namespace Gladiator.Arena
{
    /// <summary>
    /// What each way over Cithaeron has of its own, and what comes after them from Thebes. THE PASS: a Persian lookout on
    /// Actaeon's rock with a beacon ready (silenced, slipped past with the torches out, or left to give the alarm), and the
    /// next day a family fled from burnt Thespiae. THE WOODS: a fir felled across the road before the bandits' ambush (seen
    /// in time it gives them away) and their den, where the charcoal burner's boy is held. THE SHEPHERDS' PATH: goats
    /// astray round the folds, and the cloud on the ledges, where three cairns must be lit for the column to follow.
    /// FROM CHAPTER II: Glauco, not sold, warns of the ambush; one of those who resisted, if they were sold, walks with the
    /// column and knows who did it; the traitor unmasked keeps Artembares looking in Thebes; Alfeo's death weighs on Pantites.
    /// </summary>
    public partial class Chapter3Main
    {
        /// <summary>The column stands and waits for what is to be done here (what: for the compass and the tests).</summary>
        public bool Held { get; private set; }
        public string HeldBy { get; private set; }
        /// <summary>Hours held so on the second day: not counted against the head start.</summary>
        float heldH;
        bool scene, ambushed; // (somebody talks on the road; the ambush, till its last word)
        void Hold(string by) { Held = true; HeldBy = by; }

        // ------------------------------------------------------------------ from Thebes
        bool Sold => Has("ch2_at_names");
        /// <summary>Glauco the thief: worked with, and not sold.</summary>
        bool FoxOwes => !Has("ch2_at_thief") && (Has("ch2_th_purse") || Has("ch2_th_round") || Has("ch2_th_bundle"));
        bool Unmasked => Has("ch2_traitor_found");
        /// <summary>The hour the riders come with torches: later, if Eudoro did not live to tell which way they went.</summary>
        public float Nightfall => Unmasked ? 23f : Dusk;
        public const string Damon = "Damon de la Cadmea";
        bool DamonKnown => Has("damon_told") || Has("damon_paid");

        /// <summary>Those who joined the column on the way, or came to it from Thebes.</summary>
        void Joined()
        {
            if (Sold) Column.Join(Damon, 4860, false);
            if (Has("hys_in")) { Column.Join("Nicandro de Hisias", 4930, false); Column.Join("Doris de Hisias", 4937, true); }
            if (Has("thes_in")) Thespians(true);
            if (Has("den_won")) Column.Join("Iolao, hijo del carbonero", 4874, false);
        }
        void Thespians(bool join)
        {
            string[] n = { "Eufron de Tespias", "Nausica", "Crito" };
            for (int k = 0; k < 3; k++) if (join) Column.Join(n[k], 4880 + k * 6, k == 1);
        }

        IEnumerator Fox()
        {
            scene = talking = true; Learn("fox_warned"); Vector3 p = Column.At(Column.S + 9f, 2.5f);
            var f = Chapter3Column.Person("Glauco, el Zorro", 4850, p, false, player.TeamId); Chapter3Director.Put(f, p + Vector3.up * 0.15f); f.SetFacing(player.transform.position - p); Share(f);
            yield return new WaitForSeconds(0.6f);
            yield return Say("GLAUCO", "CHIST. ESPARTANO. NO ME MIRES ASI: UN LADRON TAMBIEN SABE IRSE DE UNA CIUDAD.");
            yield return Say("GLAUCO", (Way == "woods" ? "AHI DELANTE HAY GENTE ENTRE LOS ABETOS, CON HACHAS." : Way == "shepherds" ? "AHI DELANTE HAY LOBOS, Y TIENEN HAMBRE." : "AHI DELANTE, EN LA CURVA, HAY JINETES CON LAS ANTORCHAS TAPADAS.") + " LOS HE CONTADO MIENTRAS NO ME VEIAN.");
            yield return Say("GLAUCO", "EN TEBAS PUDISTE VENDERME Y NO LO HICISTE. YA ESTAMOS EN PAZ.");
            Hush(); talking = scene = false; Learn("warned"); Tell("SABES DONDE ESPERAN: LA COLUMNA SE QUEDARA ATRAS, A CUBIERTO", 4f); Save();
            for (float t = 0f; t < 5f && f != null; t += Time.deltaTime) { Vector3 off = f.transform.position - Column.At(Column.S); off.y = 0f; f.Move(off.normalized); f.SetFacing(off); yield return null; }
            Bury(f, 0f);
        }

        /// <summary>The one from the Cadmea, round the fire: he knows a Spartan was paid.</summary>
        IEnumerator DamonTalk()
        {
            talking = true;
            yield return Say("DAMON DE LA CADMEA", "YO ERA DE LOS DE HIPIAS. ME ESCAPE POR UN TEJADO MIENTRAS SE LOS LLEVABAN.");
            yield return Say("DAMON DE LA CADMEA", "EL GUARDIA SE REIA. DECIA QUE NOS HABIA VENDIDO UN ESPARTANO. EN TEBAS NO HABIA TANTOS, ¿VERDAD?");
            Hush(); string did = null; bool can = Chapter1Loot.Drachmas >= 40;
            ChoiceMenu.Ensure().Open("DAMON DE LA CADMEA", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "FUI YO", Blurb = "Lo oiran todos los que estan en el fuego.", OnChoose = () => did = "damon_told" },
                new ChoiceMenu.Option { Label = "TOMA. ES LO QUE ME PAGARON  (40 DRACMAS)", Blurb = can ? "No arregla nada. Pero no es tuyo." : "Ya no lo tienes.", Enabled = can, OnChoose = () => did = "damon_paid" },
                new ChoiceMenu.Option { Label = "TE EQUIVOCAS DE HOMBRE", Blurb = "Quiza te crea. Quiza no.", OnChoose = () => did = "damon_lied" },
            }, () => did = did ?? "damon_lied", "¿FUISTE TU?");
            while (did == null) yield return null;
            Learn(did);
            if (did == "damon_told") { Cheer(-6f, "he owned to it"); yield return Say("DAMON DE LA CADMEA", "...AL MENOS LO DICES A LA CARA. NO TE PERDONO. PERO ESTA GENTE NO TIENE LA CULPA: SI HAY QUE PELEAR POR ELLOS, ESTARE."); }
            else if (did == "damon_paid") { Chapter1Loot.Drachmas -= 40; Cheer(-2f, "he gave the money back"); yield return Say("DAMON DE LA CADMEA", "CUARENTA. ESO VALIAMOS. SERA PARA SUS VIUDAS, SI QUEDA ALGUNA."); }
            else yield return Say("DAMON DE LA CADMEA", "PUEDE. YA PREGUNTARE A TUS COMPAÑEROS. LA NOCHE ES LARGA.");
            Hush(); talking = false;
        }
        /// <summary>By dawn everybody has heard it, if he did not say it himself.</summary>
        string Exposed(string news)
        {
            if (!Sold || DamonKnown) return news; Learn("exposed"); Cheer(-15f, "they know who sold the Cadmea's men"); return "DAMON LO HA CONTADO: YA SABEN QUIEN VENDIO A LOS DE LA CADMEA";
        }

        // ------------------------------------------------------------------ every frame, on the road
        void WayStep(float dt)
        {
            Held = false; HeldBy = null; NestStep(dt); if (Column == null) return;
            if (scene || ambushed) { Hold("talk"); return; }
            float S = Column.S; bool free = Leads && !talking && !Fighting && !InScene;
            if (!Has("ambush") && FoxOwes && !Has("fox_warned") && S >= Column.AmbushS - 80f) { Hold("fox"); if (free) StartCoroutine(Wide(Fox())); return; }
            if (Way == "pass") PassStep(S, free); else if (Way == "woods") WoodsStep(S, free); else LedgeStep(S, free, dt);
            if (Held && Has("camped")) heldH += dt * Chapter3.MinutesPerSecond / 60f;
        }

        /// <summary>What E does here.</summary>
        bool WayWhat(Vector3 p, bool byChief, ref string want, ref System.Action act)
        {
            if (scene) return false;
            if (byChief && HeldBy == "post") { want = "HABLAR CON ARIMNESTO"; act = PostMenu; return true; }
            if (thes != null && !Has("thes_met") && Flat(p - thes.transform.position) < 2.8f) { want = "HABLAR CON EUFRON DE TESPIAS"; act = () => StartCoroutine(ThesTalk()); return true; }
            if (log != null && Flat(p - Column.At(LogS)) < 5f)
            {
                if (!Has("ambush")) { if (Has("log_seen")) return false; want = "MIRAR EL TRONCO"; act = () => StartCoroutine(LogSeen()); }
                else { want = "APARTAR EL TRONCO  (" + pulled + "/3)"; act = () => StartCoroutine(LogPull()); }
                return true;
            }
            if (Way == "shepherds" && Foggy) for (int k = 0; k < 3; k++) if (!Has("cairn" + k) && Flat(p - CairnAt(k)) < 3f) { int i = k; want = "ENCENDER LA SEÑAL  (" + Cairns + "/3)"; act = () => StartCoroutine(Light(i)); return true; }
            return false;
        }

        bool WayTarget(out Vector3 at, out string name)
        {
            at = Vector3.zero; name = null;
            if (HeldBy == "post" || HeldBy == "den" && Has("den_go")) { at = HeldBy == "post" ? PostAt : DenAt; name = HeldBy == "post" ? "EL PUESTO PERSA" : "LA GUARIDA"; return true; }
            if (thes != null && !Has("thes_met")) { at = thes.transform.position; name = "GENTE EN EL CAMINO"; return true; }
            if (HeldBy == "log" && log != null) { at = log.position; name = "EL TRONCO"; return true; }
            if (Foggy) for (int k = 0; k < 3; k++) if (!Has("cairn" + k)) { at = CairnAt(k); name = "LA SEÑAL"; return true; }
            return false;
        }

        void WayQuests(System.Action<string, string> Q)
        {
            if (HeldBy == "post") Q("El puesto de la peña", "Tres vigias persas y una hoguera preparada. Acercate agachado y acaba con ellos antes de que la enciendan, o habla con Arimnesto para pasar a oscuras.");
            if (HeldBy == "log") Q("El tronco", "Un abeto cruzado en el camino. El carro no pasa: hay que apartarlo.");
            if (thes != null && !Has("thes_met")) Q("Gente en el camino", "Una familia con el carro roto. Habla con ellos.");
            if (Has("den_known") && !DenOver) Q("El hijo del carbonero", Has("den_go") ? "Entra en la guarida y sacalo. Agachado te veran mas tarde." : "Los bandidos lo tienen en su guarida, al este del camino, mas arriba de los carboneros.");
            if (Foggy && Cairns < 3) Q("La nube  (" + Cairns + "/3)", "No se ve el borde. Adelantate y enciende las señales de los pastores: la columna ira de una a otra.");
            if (Sold && !DamonKnown && !Has("damon_lied")) Q("El que te mira", "Un superviviente de la Cadmea va en la columna. Te buscara junto al fuego.");
        }

        // ------------------------------------------------------------------ men who watch: the lookout, the den
        class Nest
        {
            public string Id; public Vector3 At; public readonly List<Fighter> Men = new List<Fighter>(); public System.Action<Nest> Fill;
            public Fighter Lighter; public bool Awake, Done, Fell; public float Sus, LitT, Alone;
        }
        Nest nest; float nestWarn;
        /// <summary>The tests.</summary>
        public List<Fighter> NestMen => nest != null ? nest.Men : null; public bool NestAwake => nest != null && nest.Awake; public Vector3 NestAt => nest != null ? nest.At : Vector3.zero; public float NestAlert => nest != null ? nest.Sus : 0f;

        public bool WayTargetTest(out Vector3 at) => WayTarget(out at, out _); public bool DamonStood { get; private set; }
        void NestMake(string id, Vector3 at, System.Action<Nest> fill) { if (!Leads) return; NestClear(); nest = new Nest { Id = id, At = at, Fill = fill }; fill(nest); foreach (var f in nest.Men) Calm(f); Share(nest.Men); if (!Chapter3Land.Instance.Others.Contains(props)) Chapter3Land.Instance.Others.Add(props); props.position = at; }
        static void Calm(Fighter f) { var ai = f.GetComponent<EnemyAI>(); if (ai != null) ai.enabled = false; f.Move(Vector3.zero); }
        void NestClear() { if (nest == null) return; Unshare(nest.Men); foreach (var f in nest.Men) if (f != null) { boot.Enemies.Remove(f); Foes.Remove(f); Destroy(f.gameObject); } nest = null; }
        void NestMan(Nest n, Fighter f, Vector3 at, Vector3 face, string name) { if (f == null) return; Chapter3Director.Put(f, at + Vector3.up * 0.15f); face.y = 0f; f.SetFacing(face); f.transform.rotation = Quaternion.LookRotation(face); f.DisplayName = name; n.Men.Add(f); }

        void NestStep(float dt)
        {
            var n = nest; if (n == null || n.Done) return; var party = Standing;
            if (Net != null && n.Awake) { bool by = false; foreach (var q in party) if (Flat(q.transform.position - n.At) < 130f) by = true; n.Alone = by ? 0f : n.Alone + dt; if (n.Alone > 4f) n.Fell = true; } // (nobody of the party left there)
            if (n.Fell) { bool woke = n.Awake; if (woke) { Fighting = false; hud?.ResetEnemies(new List<Fighter>()); } if (woke && Has("signal") && n.Id == "post") { NestClear(); return; } NestMake(n.Id, n.At, n.Fill); return; }
            int up = 0; foreach (var f in n.Men) if (Stands(f)) up++;
            if (up == 0) { n.Done = true; bool quiet = !n.Awake; if (n.Awake) { Fighting = false; hud?.ResetEnemies(new List<Fighter>()); } foreach (var f in n.Men) Foes.Remove(f); if (n.Id == "post") PostWon(quiet); else if (n.Id == "horses") HorsesWon(quiet); else StartCoroutine(Wide(DenWon(quiet))); return; }
            if (n.Awake)
            {
                if (n.Lighter != null && !Has("signal") && Stands(n.Lighter) && !n.Lighter.KnockedOut && (n.LitT += dt) > 7f) Signal();
                return;
            }
            float best = 0f; bool night = Chapter3.Hour > 20f || Chapter3.Hour < 5.8f; bool struck = false; Fighter seen = null;
            foreach (var f in n.Men)
            {
                if (f == null || !f.IsAlive || f.KnockedOut) continue; f.Move(Vector3.zero); if (f.Health.Current < f.Health.Max - 0.5f) struck = true;
                foreach (var q in party)
                {
                    float r = (q.Crouching ? 11f : 27f) * (night ? 0.8f : 1f); Vector3 to = q.transform.position - f.transform.position; to.y = 0f; float d = to.magnitude; if (d > r || d > 2.2f && Vector3.Angle(f.transform.forward, to) > 80f) continue;
                    float k = 0.25f + 1.6f * (1f - d / r); if (k > best) { best = k; seen = q; }
                }
            }
            n.Sus = struck ? 1f : Mathf.Clamp01(n.Sus + (best > 0f ? best : -0.25f) * dt);
            if (n.Sus > 0.25f && (nestWarn -= dt) <= 0f) { nestWarn = 0.8f; Warn(seen, "¡CUIDADO! TE ESTAN VIENDO  (" + Mathf.RoundToInt(n.Sus * 100f) + "%)", 0.9f); }
            if (n.Sus < 1f || InScene) return;
            n.Awake = true; Fighting = true; Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.35f); Tell(n.Lighter != null && Stands(n.Lighter) ? "¡TE HAN VISTO!  QUE NO ENCIENDAN LA HOGUERA" : "¡TE HAN VISTO!", 3f);
            foreach (var f in n.Men) if (f != null && f.IsAlive) { Foes.Add(f); if (f != n.Lighter) Chapter3Cavalry.Send(f, true); }
            hud?.ResetEnemies(n.Men.FindAll(f => f != null && f.IsAlive)); Debug.Log($"[CH3] the {n.Id} have seen him: {up} men");
        }

        // ------------------------------------------------------------------ the pass
        float PostS => Column.SAt(320f, 422f);
        Vector3 PostAt => Chapter3Land.At(300f, 433.5f);
        bool PostOver => Has("post_quiet") || Has("post_dark") || Has("signal");
        Transform pile;
        Fighter thes; readonly List<Fighter> thesAll = new List<Fighter>(); float ThesS => Column.SAt(366f, 462f);

        void PassStep(float S, bool free)
        {
            if (Has("ambush") && !Has("camped"))
            {
                if (!PostOver)
                {
                    if (S >= PostS - 70f && nest == null) { Pile(); NestMake("post", PostAt, FillPost); }
                    if (S >= PostS) { Hold("post"); if (!Has("post_met") && free) StartCoroutine(Wide(PostSeen())); }
                }
                else if (nest != null && nest.Awake) Hold("post");
                if (Has("post_dark") && S < PostS + 130f) Column.Pace *= 0.6f;
            }
            else if (nest != null && nest.Id == "post") NestClear();
            if (Has("camped") && !Has("thes_met"))
            {
                if (S >= ThesS - 90f && thes == null) ThesMake();
                if (S >= ThesS - 6f) { Hold("thes"); }
            }
        }
        void Pile()
        {
            if (pile != null) return; pile = new GameObject("Beacon").transform; pile.SetParent(props, false); var m = PS2Materials.Get("wood", PS2Textures.Wood, Color.white); Vector3 c = PostAt;
            Chapter3Land.Instance.Prepare(c);
            for (int k = 0; k < 10; k++) { var b = PS2Spawn.Box(pile, "Beam", new Vector3(0.24f, 0.24f, 2.4f - k / 2 * 0.25f), c + Vector3.up * (0.15f + k / 2 * 0.25f) + Quaternion.Euler(0f, k / 2 % 2 * 90f, 0f) * new Vector3(k % 2 == 0 ? 0.6f : -0.6f, 0f, 0f), m); b.transform.rotation = Quaternion.Euler(0f, k / 2 % 2 * 90f, 0f); }
            Ch1Blaze.Make(pile, c + new Vector3(-3.2f, 0.25f, 2.6f), 0.55f, true); // (the watch's own little fire)
        }
        void FillPost(Nest n)
        {
            Vector3 c = PostAt, road = Column.At(Column.SAt(309f, 434f)) - c; road.y = 0f; road.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, road);
            Vector3[] at = { c + side * 1.9f, c + road * 5f - side * 2f, c + road * 3.5f + side * 5f }; Vector3[] face = { road, road, Quaternion.Euler(0f, 60f, 0f) * road };
            for (int k = 0; k < 3; k++) { at[k].y = Chapter3Land.HeightAt(at[k].x, at[k].z); Chapter3Land.Instance.Prepare(at[k]); NestMan(n, boot.SpawnPersian(at[k], 1, 700 + k), at[k], face[k], "Vigia persa"); }
            if (n.Men.Count > 0) n.Lighter = n.Men[0];
        }
        IEnumerator PostSeen()
        {
            scene = talking = true; Learn("post_met"); RestAt(player.transform.position);
            yield return Say("MARON", "QUIETOS. ¿VEIS ESA LUZ, EN LA PEÑA DE ACTEON? UN PUESTO PERSA. Y ESO DE AL LADO ES UNA HOGUERA SIN ENCENDER.");
            yield return Say("PANTITES", "SI PRENDE, ARTEMBARES SABRA POR DONDE VAMOS. O LOS CALLAMOS, O PASAMOS A OSCURAS. ARIMNESTO ESPERA TU ORDEN.");
            Hush(); talking = scene = false; Banner("EL PUESTO DE LA PEÑA", "ACERCATE AGACHADO Y CALLALOS, O HABLA CON ARIMNESTO", 4.5f);
        }
        void PostMenu()
        {
            ChoiceMenu.Ensure().Open("ARIMNESTO", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "ANTORCHAS FUERA. PASAD A OSCURAS", Blurb = "Despacio y en silencio. Nadie os vera, pero a oscuras, junto al barranco, el miedo cansa.", OnChoose = () => { Learn("post_dark"); Cheer(-9f, "past the lookout in the dark"); hud?.ShowMessage("NI UNA LUZ. SE COGEN DE LA MANO PARA NO PERDERSE", 3.5f); } },
                new ChoiceMenu.Option { Label = "SEGUID, AUNQUE NOS VEAN", Blurb = "Encenderan la hoguera: Artembares traera mas hombres al paso.", OnChoose = Signal },
                new ChoiceMenu.Option { Label = "ESPERAD. YO ME ENCARGO", Blurb = "Tres hombres. Agachado y por detras, ni se enteraran.", OnChoose = () => { } },
            }, null, "¿QUE HACEMOS CON ESOS?");
        }
        void Signal()
        {
            if (Has("signal")) return; Learn("signal"); Beacon();
            Banner("LA HOGUERA ARDE", "ARTEMBARES YA SABE POR DONDE VAIS: VENDRA CON MAS HOMBRES", 4f, Red);
        }
        void Beacon()
        {
            Pile(); Ch1Blaze.Make(pile, PostAt + Vector3.up * 1f, 3.4f, true); Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.45f); if (nest != null && nest.Lighter != null && nest.Awake) Chapter3Cavalry.Send(nest.Lighter, true);
        }
        void PostWon(bool quiet)
        {
            foreach (var f in nest.Men) { boot.Enemies.Remove(f); Bury(f, 40f); } nest = null; Pay(6, 0, "");
            if (!Has("signal")) { Learn("post_quiet"); Cheer(6f, "the lookout silenced"); Done("EL PUESTO CALLA", quiet ? "NI UN GRITO. LA COLUMNA PASA POR DEBAJO  (+6 DRACMAS)" : "LA HOGUERA SIGUE APAGADA  (+6 DRACMAS)"); }
            else Save();
        }

        void ThesMake()
        {
            float s = ThesS; Vector3 c = Column.At(s + 5f, 6.5f); Chapter3Land.Instance.Prepare(c); Vector3 dir; Column.At(s, out dir);
            var cart = ModelProps.Spawn(props, "supply_cart", c + Vector3.up * 0.1f, 1.7f, Quaternion.LookRotation(dir).eulerAngles.y + 35f); if (cart != null) cart.transform.rotation *= Quaternion.Euler(0f, 0f, 13f);
            ModelProps.Spawn(props, "greek_amphora", Column.At(s + 1.5f, 7.5f), 0.7f, 20f); ModelProps.Spawn(props, "crates_sacks", Column.At(s + 8.5f, 5f), 0.7f, 70f);
            string[] n = { "Eufron de Tespias", "Nausica", "Crito" };
            for (int k = 0; k < 3; k++) { Vector3 p = Column.At(s + 1f + k * 1.7f, k == 0 ? 3.6f : 4.6f); var f = Chapter3Column.Person(n[k], 4880 + k * 6, p, k == 1, player.TeamId); Chapter3Director.Put(f, p + Vector3.up * 0.15f); f.SetFacing(Column.At(s - 8f) - p); thesAll.Add(f); }
            thes = thesAll[0]; thesAll[1].TryActivity(Fighter.ActSitGround);
        }
        IEnumerator ThesTalk()
        {
            scene = talking = true;
            yield return Say("EUFRON DE TESPIAS", "¿GRIEGOS? GRACIAS A LOS DIOSES. SOMOS DE TESPIAS. LOS PERSAS LA QUEMARON HACE DOS NOCHES.");
            yield return Say("EUFRON DE TESPIAS", "MI HERMANO SE QUEDO EN LAS TERMOPILAS, CON LOS VUESTROS. SETECIENTOS FUERON, Y NADIE HABLA DE ELLOS. SE NOS HA PARTIDO EL EJE Y HAY UN ENFERMO DENTRO.");
            Hush(); string did = null; const int bread = 8;
            ChoiceMenu.Ensure().Open("EUFRON DE TESPIAS", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "SUBID CON NOSOTROS  (+4 PERSONAS)", Blurb = "Cuatro bocas mas. Quedan " + Food + " raciones.", OnChoose = () => did = "in" },
                new ChoiceMenu.Option { Label = "TOMAD PAN, Y SEGUID CUANDO PODAIS  (" + bread + " RACIONES)", Blurb = Food >= bread ? "Artembares viene detras. Lo saben." : "No hay bastante.", Enabled = Food >= bread, OnChoose = () => did = "bread" },
                new ChoiceMenu.Option { Label = "NO PODEMOS PARAR", Blurb = "Los de la columna lo estan oyendo.", OnChoose = () => did = "no" },
            }, () => did = did ?? "no", "NO OS PEDIMOS NADA. SOLO DECID CUANTO QUEDA.");
            while (did == null) yield return null;
            Learn("thes_met");
            if (did == "in") { Learn("thes_in"); Grow(4); Cheer(5f, "the Thespians taken in"); yield return Say("ARIMNESTO", "TESPIAS Y PLATEA, POR EL MISMO CAMINO. EL ENFERMO, AL CARRO. ¡HACED SITIO!"); foreach (var f in thesAll) if (f != null) Destroy(f.gameObject); thesAll.Clear(); Thespians(true); }
            else if (did == "bread") { Stock(-bread); Cheer(1f, "bread for the Thespians"); yield return Say("EUFRON DE TESPIAS", "PAN DE PLATEA. LO DIRE, SI LLEGO A ALGUN SITIO."); }
            else { Cheer(-9f, "the Thespians left behind"); yield return Say("EUFRON DE TESPIAS", "...YA. SETECIENTOS SE QUEDARON CON VUESTRO REY, ESPARTANO. NO PASA NADA. SEGUID."); }
            Hush(); talking = scene = false; Save();
        }

        // ------------------------------------------------------------------ the woods
        Transform log; int pulled; float LogS => Column.AmbushS + 13f;
        bool DenOver => Has("den_won") || Has("den_left");
        float DenS => Column.SAt(494f, 488f); Vector3 DenAt { get { var p = G3.Of("den"); return Chapter3Land.At(p.X, p.Y); } }
        void WoodsStep(float S, bool free)
        {
            if (!Has("log_clear") && !Has("camped"))
            {
                if (log == null && S >= LogS - 170f) LogMake();
                if (Has("ambush") && S >= Column.AmbushS - 1f) { Hold("log"); if (!Has("log_told") && free) StartCoroutine(Wide(LogTold())); }
            }
            if (!Has("camped") || !Has("den_known") || DenOver) return;
            if (S >= DenS - 60f && nest == null) NestMake("den", DenAt, FillDen);
            if (S >= DenS) { Hold("den"); if (!Has("den_go") && free) StartCoroutine(Wide(DenAsk())); }
        }
        void LogMake()
        {
            Vector3 c = Column.At(LogS, out var dir); Chapter3Land.Instance.Prepare(c); log = new GameObject("FelledFir").transform; log.SetParent(props, false); log.position = c; var side = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir));
            var bark = PS2Materials.Get("ch3_bark", PS2Textures.Wood, new Color(0.5f, 0.36f, 0.25f)); var leaf = PS2Materials.Get("ch3_fir", PS2Textures.Wood, new Color(0.2f, 0.34f, 0.2f)); var cut = PS2Materials.Get("ch3_cut", PS2Textures.Wood, new Color(0.95f, 0.8f, 0.55f));
            GameObject B(string n, Vector3 size, Vector3 off, Material m, Vector3 turn) { var b = PS2Spawn.Box(log, n, size, side * off, m); b.transform.rotation = side * Quaternion.Euler(turn); return b; }
            B("Trunk", new Vector3(0.75f, 0.75f, 11f), new Vector3(0f, 0.5f, 0f), bark, new Vector3(0f, 0f, 20f)); B("Cut", new Vector3(0.7f, 0.7f, 0.08f), new Vector3(0f, 0.5f, -5.53f), cut, new Vector3(0f, 0f, 20f));
            for (int k = 0; k < 14; k++) { var b = B("Branch", new Vector3(0.16f, 1.9f - k * 0.05f, 0.5f), new Vector3((k % 2 == 0 ? 0.6f : -0.6f), 0.8f + k % 3 * 0.15f, 0.4f + k * 0.38f), leaf, new Vector3(30f, k * 23f, k % 2 == 0 ? -58f : 58f)); foreach (var q in b.GetComponentsInChildren<Collider>()) Destroy(q); }
        }
        IEnumerator LogSeen()
        {
            scene = talking = true; Learn("log_seen"); yield return Say("MARON", "ESTO NO LO TIRO EL VIENTO. ESTA CORTADO A HACHA, Y LA SAVIA AUN PEGA."); yield return Say("PANTITES", "ENTONCES ESTAN AHI, ESPERANDO A QUE EL CARRO SE PARE. BIEN VISTO: QUE LA COLUMNA SE QUEDE ATRAS.");
            Hush(); talking = scene = false; Learn("warned"); Tell("SABES DONDE ESPERAN: LA COLUMNA SE QUEDARA ATRAS, A CUBIERTO", 3.5f);
        }
        IEnumerator LogTold() { scene = talking = true; Learn("log_told"); yield return Say("ARIMNESTO", "CON ESE TRONCO EN MEDIO EL CARRO NO PASA. ¡ESPARTANO, ECHANOS UNA MANO!"); Hush(); talking = scene = false; }
        IEnumerator LogPull() { hud?.ShowMessage("¡TODOS A UNA!...", 2f); Act("pull"); StartCoroutine(Kneel(2.4f)); yield return LogMove(); }
        /// <summary>Pulled once more, in every game.</summary>
        IEnumerator LogMove()
        {
            if (log == null) yield break; Vector3 a = log.position, d = Vector3.Cross(Vector3.up, log.position - Column.At(LogS - 6f)); d.y = 0f; d.Normalize();
            for (float t = 0f; t < 2.4f; t += Time.deltaTime) { Vector3 p = a + d * (t / 2.4f * 2.6f); p.y = Chapter3Land.HeightAt(p.x, p.z); if (log != null) log.position = p; yield return null; }
            if (++pulled < 3) yield break; Learn("log_clear"); if (log != null) { log.position += d * 2f; foreach (var q in log.GetComponentsInChildren<Collider>()) Destroy(q); } log = null; Tell("EL CAMINO ESTA LIBRE", 2.5f);
        }

        void FillDen(Nest n)
        {
            Vector3 c = DenAt, way = Column.At(DenS) - c; way.y = 0f; way.Normalize(); Vector3 Clear(float ang, float r) { for (int k = 0; k < 14; k++) { Vector3 p = c + Quaternion.Euler(0f, ang + k * 25f, 0f) * way * r; p.y = Chapter3Land.HeightAt(p.x, p.z); Chapter3Land.Instance.Prepare(p); if (Free(p)) return p; } return c; }
            Vector3[] at = { Clear(20f, 4f), Clear(-25f, 9f), Clear(110f, 7f), Clear(210f, 6f) };
            for (int k = 0; k < 4; k++) { var f = k == 0 ? boot.SpawnBanditChief(at[k]) : boot.SpawnBandit(at[k], 11 + k, 2); NestMan(n, f, at[k], k == 1 ? way : k == 0 ? Vector3.Cross(Vector3.up, way) : c - at[k], k == 0 ? "Ctesias, el de la Guarida" : f.DisplayName); }
        }
        IEnumerator BurnerTalk()
        {
            talking = true; yield return Say("FRIXO EL CARBONERO", "COMED TRANQUILOS. A MI YA NO ME QUEDA NADA QUE ROBAR. SE LLEVARON LA HARINA, Y A MI IOLAO PARA QUE LES GUARDE LOS CABALLOS.");
            yield return Say("FRIXO EL CARBONERO", "LA GUARIDA ESTA MAS ARRIBA, AL ESTE DEL CAMINO. DIEZ AÑOS TIENE... SON CUATRO, Y BEBEN HASTA TARDE.");
            Hush(); talking = false; Learn("den_known"); hud?.ShowMessage("MAÑANA PASAREIS JUNTO A LA GUARIDA", 3f);
        }
        IEnumerator DenAsk()
        {
            scene = talking = true; yield return Say("ARIMNESTO", "HUMO ENTRE LOS ARBOLES. SERA LA GUARIDA QUE DIJO EL CARBONERO. EL CHICO ESTARA AHI... TU DIRAS, ESPARTANO."); Hush(); string did = null;
            ChoiceMenu.Ensure().Open("LA GUARIDA", new List<ChoiceMenu.Option>
            {
                new ChoiceMenu.Option { Label = "ESPERAD AQUI. VOY A POR EL CHICO", Blurb = "Cuatro bandidos, y la harina que han ido robando.", OnChoose = () => did = "den_go" },
                new ChoiceMenu.Option { Label = "NO ES ASUNTO NUESTRO", Blurb = "Todos saben lo que pidio el carbonero.", OnChoose = () => did = "den_left" },
            }, () => did = did ?? "den_left", "ESTA CERCA. NO LLEVARIA MUCHO.");
            while (did == null) yield return null; Learn(did); talking = scene = false;
            if (did == "den_left") { Cheer(-7f, "the boy left in the den"); NestClear(); Save(); } else { RestAt(player.transform.position); Tell("AGACHADO TE VERAN MAS TARDE", 3f); }
        }
        IEnumerator DenWon(bool quiet)
        {
            scene = talking = true; foreach (var f in nest.Men) if (f != null) { boot.Enemies.Remove(f); Bury(f, 40f); } nest = null; int food = 20 + (Has("robbed") ? 20 : 0); Food += food; Pay(30, 120, "la guarida");
            Learn("den_won"); People++; Column.Join("Iolao, hijo del carbonero", 4874, false); Cheer(9f, "the boy out of the den" + (quiet ? ", without a cry" : ""));
            yield return Say("IOLAO", "¿TE MANDA MI PADRE? ¡AHI ESTA LA HARINA! YO LA LLEVO. SE LLEVAR CABALLOS, Y SE CALLARME."); Hush(); talking = scene = false; Done("EL CHICO ESTA LIBRE", "+" + food + " RACIONES" + (Has("robbed") ? ", CON LAS QUE OS ROBARON" : "") + "  Y 30 DRACMAS");
        }

        // ------------------------------------------------------------------ the shepherds' path
        static readonly Vector2[] CairnPx = { new Vector2(150f, 522f), new Vector2(188f, 541f), new Vector2(236f, 529f) };
        readonly Transform[] cairn = new Transform[3]; bool cloud;
        public Vector3 CairnAt(int k) => Column.At(Column.SAt(CairnPx[k].x, CairnPx[k].y), 3.2f);
        public int Cairns { get { int n = 0; for (int k = 0; k < 3; k++) if (Has("cairn" + k)) n++; return n; } }
        bool Foggy => Way == "shepherds" && Has("camped") && cloud && Cairns < 3;
        /// <summary>How thick the cloud is round them (0..1): the director's mist.</summary>
        public float Fog { get; private set; }
        void LedgeStep(float S, bool free, float dt)
        {
            float a = Column.SAt(158f, 506f) - 30f, b = Column.SAt(258f, 534f); cloud = Has("camped") && S >= a && S < b;
            Fog = Mathf.MoveTowards(Fog, !cloud ? 0f : Cairns < 3 ? 1f : 0.55f, dt * 0.2f); if (!cloud) return;
            for (int k = 0; k < 3; k++) if (cairn[k] == null) CairnMake(k);
            if (!Has("cloud_met")) { Hold("cloud"); if (free) StartCoroutine(Wide(Cloud())); return; }
            for (int k = 0; k < 3; k++) if (!Has("cairn" + k)) { if (S >= Column.SAt(CairnPx[k].x, CairnPx[k].y) - 40f) Hold("cairn"); break; }
        }
        void CairnMake(int k)
        {
            Vector3 c = CairnAt(k); Chapter3Land.Instance.Prepare(c); cairn[k] = new GameObject("Cairn" + k).transform; cairn[k].SetParent(props, false); var m = PS2Materials.Get("ch3_cairn", PS2Textures.Sand, new Color(0.5f, 0.49f, 0.46f));
            for (int i = 0; i < 6; i++) { float w = 1.5f - i * 0.17f; var b = PS2Spawn.Box(cairn[k], "Stone", new Vector3(w, 0.36f, w * 0.9f), c + Vector3.up * (0.15f + i * 0.33f), m); b.transform.rotation = Quaternion.Euler(i * 3f, i * 41f, i % 2 * 4f); }
            if (Has("cairn" + k)) Ch1Blaze.Make(cairn[k], c + Vector3.up * 1.95f, 0.45f, true);
        }
        IEnumerator Cloud()
        {
            scene = talking = true; Learn("cloud_met"); RestAt(player.transform.position); bool lacon = Has("elder"), foc = Has("ch2_res_prisoner");
            yield return Say(lacon ? "LACON EL VIEJO" : "FANOCLES", "ALTO TODOS. LA NUBE. AQUI SE HA DESPEÑADO MAS DE UN PASTOR POR NO ESPERAR.");
            yield return Say(lacon ? "LACON EL VIEJO" : "FANOCLES", "HAY TRES MONTONES DE PIEDRAS JUNTO AL SENDERO. QUE ALGUIEN SE ADELANTE Y LOS ENCIENDA: NOSOTROS IREMOS DE LUZ EN LUZ.");
            if (foc) { yield return Say("FANOCLES", "EN LA FOCIDA HACEMOS LO MISMO. EL PRIMERO LO ENCIENDO YO, ESPARTANO. ME SACASTE DE UN SITIO MAS OSCURO QUE ESTE."); Lit(0); }
            Hush(); talking = scene = false; Save(); Banner("LA NUBE", "ADELANTATE Y ENCIENDE LAS SEÑALES DE LOS PASTORES  (" + Cairns + "/3)", 4.5f);
        }
        void Lit(int k) { if (Has("cairn" + k)) return; Learn("cairn" + k); if (cairn[k] != null) Flame(k); }
        void Flame(int k) { Ch1Blaze.Make(cairn[k], CairnAt(k) + Vector3.up * 1.95f, 0.45f, true); Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.2f); }
        IEnumerator Light(int k)
        {
            scene = true; yield return Kneel(1.8f); Lit(k); scene = false; Tell(Cairns == 3 ? "LAS TRES SEÑALES ARDEN: LA COLUMNA YA VE EL SENDERO" : "SEÑALES ENCENDIDAS: " + Cairns + "/3", 3f);
            if (k == 1 && Leads) yield return Wide(CloudWolves()); else Save(); // (a guest's: the leader's game hears of it)
        }
        IEnumerator CloudWolves()
        {
            if (!Has("cloud_wolves"))
            {
                Learn("cloud_wolves"); yield return new WaitForSeconds(1.2f); Vector3 c = CairnAt(1); RestAt(c + new Vector3(1.5f, 0f, 0f)); Banner("ALGO SE MUEVE EN LA NUBE", "LOBOS: PONTE DE ESPALDAS AL FUEGO", 3f, Red);
                yield return Fight(() => Raiders(3 + Companions, i => { Vector3 p = Column.At(Column.SAt(CairnPx[1].x, CairnPx[1].y) + (i % 2 == 1 ? -16f - i : 15f + i * 2f), i == 0 ? 2f : -1.5f); return p; }, c), 0f, c + new Vector3(1.5f, 0f, 0f)); Cheer(3f, "the wolves of the cloud");
            }
            Save();
        }

        // ------------------------------------------------------------------ at the camps
        /// <summary>What each way's camp has besides, and who looks for him there.</summary>
        void CampExtras(System.Action<string, Vector3, System.Func<string>, System.Func<bool>, System.Action> add)
        {
            if (Has("camped")) return;
            var d = Sold ? Column.People.Find(f => f != null && f.DisplayName == Damon) : null;
            if (d != null) add("damon", d.transform.position, () => "SENTARTE FRENTE AL QUE TE MIRA", () => fed && !DamonKnown && !Has("damon_lied"), () => StartCoroutine(DamonTalk()));
            if (Way == "woods")
            {
                Vector3 p = Round(290f, 7.5f); var f = Chapter3Column.Person("Frixo el carbonero", 4870, p, false, player.TeamId, true); Chapter3Director.Put(f, p + Vector3.up * 0.15f); f.transform.SetParent(campProps, true); f.SetFacing(CampFire - p); f.TryActivity(Fighter.ActSitGround);
                add("burner", p, () => "HABLAR CON FRIXO EL CARBONERO", () => !Has("den_known"), () => StartCoroutine(BurnerTalk()));
            }
            if (Way == "shepherds") for (int k = 0; k < 3; k++) StartCoroutine(Goat(k, add));
        }
        const int Milk = 5;
        /// <summary>One astray: it runs from a man who comes standing, not from one who comes crouching.</summary>
        IEnumerator Goat(int k, System.Action<string, Vector3, System.Func<string>, System.Func<bool>, System.Action> add)
        {
            Vector3 fire = CampFire, at = Round(200f + k * 55f, 15f + k * 2f); var go = ModelProps.Spawn(campProps, "goat", at, 0.85f, k * 120f); if (go == null) yield break;
            var life = AnimalLife.Add(go, "goat", AnimalLife.Kind.Mount); bool caught = false; string gone = "tmp_goat" + k; Spot s = null; Vector3 dir = Quaternion.Euler(0f, k * 120f, 0f) * Vector3.forward; float turn = 1f;
            add("goat", at, () => "COGER LA CABRA  (LECHE: +" + Milk + " RACIONES)", () => !caught && !Has(gone), () => StartCoroutine(Catch())); s = Spots[Spots.Count - 1];
            IEnumerator Catch() { caught = true; yield return Kneel(1.2f); Learn(gone); Stock(Milk); Cheer(1.5f, "a goat"); hud?.ShowMessage("LA LLEVAS AL REDIL. LECHE PARA LOS NIÑOS: +" + Milk + " RACIONES  (HAY " + Food + ")", 3f); if (go != null) Destroy(go); }
            while (go != null && AtCamp && !caught && !Has(gone))
            {
                float dt = Time.deltaTime; Vector3 away = go.transform.position - player.transform.position; away.y = 0f; float d = away.magnitude, sp = 0f;
                if (d < 7f && !player.Crouching) { sp = 4.6f; dir = away.normalized; } else if ((turn -= dt) < 0f) { if (turn < -3f) { turn = 3f + k; dir = Quaternion.Euler(0f, 70f + k * 40f, 0f) * dir; } sp = d < 5f ? 0f : 0.6f; }
                Vector3 p = go.transform.position + dir * sp * dt, off = p - fire; off.y = 0f;
                if (off.magnitude > 25f || off.magnitude < 9f || sp > 0f && !Free(p + dir * 0.6f)) { dir = Vector3.Cross(Vector3.up, off.normalized) * (k % 2 == 0 ? 1f : -1f) + (off.magnitude > 24f ? -off.normalized : off.magnitude < 9.5f ? off.normalized : Vector3.zero) * 0.7f; dir.Normalize(); p = go.transform.position + dir * sp * dt; }
                p.y = Chapter3Land.HeightAt(p.x, p.z); go.transform.position = p; go.transform.rotation = Quaternion.Slerp(go.transform.rotation, Quaternion.LookRotation(-dir), 8f * dt); if (life != null) life.Drive(sp, dt); s.At = p; yield return null;
            }
            if (!caught && go != null && Has(gone)) Destroy(go); // (a companion's)
        }
    }
}
